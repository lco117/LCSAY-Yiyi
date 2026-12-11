"""Build Yiyi.unitypackage from Assets/ without opening Unity: python scripts/pack.py [out]

A .unitypackage is a gzipped tar with one folder per asset, named by its GUID.
"""
from __future__ import annotations

import io
import re
import sys
import tarfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def main() -> None:
    out = Path(sys.argv[1] if len(sys.argv) > 1 else ROOT / "dist" / "Yiyi.unitypackage")
    out.parent.mkdir(parents=True, exist_ok=True)
    seen: dict[str, str] = {}
    missing = [p for p in (ROOT / "Assets").rglob("*")
               if p.suffix != ".meta" and not p.with_name(p.name + ".meta").exists()]
    if missing:
        sys.exit(f"no .meta for: {', '.join(str(p.relative_to(ROOT)) for p in missing)}")
    with tarfile.open(out, "w:gz") as tar:
        for meta in sorted((ROOT / "Assets").rglob("*.meta")):
            asset = meta.with_suffix("")
            if not asset.exists():
                sys.exit(f"orphan meta: {meta.relative_to(ROOT)}")
            guid = re.search(r"^guid: ([0-9a-f]{32})", meta.read_text("utf-8"), re.M).group(1)
            if guid in seen:
                sys.exit(f"duplicate guid {guid}: {seen[guid]} and {asset}")
            path = asset.relative_to(ROOT).as_posix()
            seen[guid] = path
            entries = {"asset.meta": meta.read_bytes(), "pathname": path.encode()}
            if asset.is_file():
                entries["asset"] = asset.read_bytes()
            for name, data in entries.items():
                info = tarfile.TarInfo(f"{guid}/{name}")
                info.size = len(data)
                tar.addfile(info, io.BytesIO(data))
    print(f"{out}: {len(seen)} assets, {out.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
