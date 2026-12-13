<h1 align="center">Yiyi 译译</h1>

<p align="center">
  <b>The LCSAY mascot as a VRChat avatar companion: it floats beside you and reacts while you speak and translate.</b><br>
  <a href="README_CN.md">中文</a> | <b>English</b>
</p>

<p align="center">
  <a href="https://github.com/lco117/LCSAY-Yiyi/actions/workflows/build.yml"><img src="https://github.com/lco117/LCSAY-Yiyi/actions/workflows/build.yml/badge.svg" alt="CI"></a>
  <a href="https://github.com/lco117/LCSAY-Yiyi/releases/latest"><img src="https://img.shields.io/github/v/release/lco117/LCSAY-Yiyi?label=release" alt="Latest release"></a>
  <a href="https://github.com/lco117/LCSAY-Yiyi/releases"><img src="https://img.shields.io/github/downloads/lco117/LCSAY-Yiyi/total?label=downloads" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Unity-2022.3%20%C2%B7%20VRChat-4da3ff" alt="Unity 2022.3, VRChat">
  <a href="LICENSE"><img src="https://img.shields.io/badge/code-MIT-4da3ff" alt="Code: MIT"></a>
  <a href="LICENSE-ASSETS"><img src="https://img.shields.io/badge/assets-CC%20BY--NC%204.0-4da3ff" alt="Assets: CC BY-NC 4.0"></a>
</p>

<p align="center"><img src="docs/turntable.gif" width="320" alt="Yiyi turning around"></p>

> **Status:** tested in the Unity editor's play mode only. It has not been uploaded to or
> verified inside VRChat yet. Please report what breaks in [Issues](https://github.com/lco117/LCSAY-Yiyi/issues).

## What it does

- Floats beside you and follows with a slight delay; can be hidden or told to stay put from the Expressions menu.
- A speech bubble over its head shows what [LCSAY](https://github.com/lco117/LCSAY) is doing.
- Reacts when someone pats it.
- 30 moods, each with its own animation and face.

<p align="center"><img src="docs/actions.gif" width="720" alt="Some of Yiyi's animations"></p>

## Install on an avatar

Requirements: Unity 2022.3, the VRChat Avatars SDK and
[Modular Avatar](https://modular-avatar.nadena.dev/). Install both **before** importing,
otherwise the editor scripts will not compile.

1. Download `Yiyi.unitypackage` from [Releases](https://github.com/lco117/LCSAY-Yiyi/releases/latest) and import it.
2. Select your avatar in the Hierarchy.
3. Run the menu **Yiyi → 装到选中的模型 (Install on selected avatar)**, then save the scene.

Running it again replaces the old `Yiyi` object. The default position was tuned for a
small avatar; move `Yiyi/Anchor` if it sits too high or too low. It uses 10 bits of synced
expression parameters (`Yiyi_Show`, `Yiyi_Stay`, `LCSAY_State`).

For a plain Unity project, drag `Assets/Yiyi/Prefabs/Yiyi.prefab` into a scene, or open
`Scenes/YiyiDemo.unity` and press Play. Details: [Assets/Yiyi/README.md](Assets/Yiyi/README.md) (Chinese).

## Connect it to LCSAY

Turn on **把翻译状态发给模型 / Send translation status to avatar** on LCSAY's Yiyi page, and
enable OSC in VRChat. This switch ships in the LCSAY release **after 1.5.0**. Without LCSAY,
Yiyi still floats, follows and reacts to pats.

| `LCSAY_State` | Meaning | Mood |
|---|---|---|
| 0 | idle | Idle |
| 1 | listening to you | Listening |
| 2 | translating | Translating |
| 3 | sent | Translated |
| 4 | reading aloud | Talk |
| 5 | heard someone else | Wink |
| 6 | failed | Again |
| 100–129 | picked by hand on LCSAY's Yiyi page (release after 1.5.3) | all 30 moods, in the order of `Acts` in `YiyiAvatarInstall.cs` |

The same parameter works with your own model: add an Int `LCSAY_State` and animate it however you like.

## License

- Code (`*.cs`, `*.shader`, scripts, CI): [MIT](LICENSE).
- Art (model, textures, materials, animations, controllers, prefabs, scene, previews):
  [CC BY-NC 4.0](LICENSE-ASSETS). Credit "Yiyi by lco117" with a link to this repository;
  no commercial use.
