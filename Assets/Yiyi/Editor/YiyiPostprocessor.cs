using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lcsay.Yiyi.EditorTools
{
    /// <summary>导入 yiyi.fbx 时固定导入设置，并把平滑法线写进切线给描边用（硬边处不开裂）。</summary>
    class YiyiPostprocessor : AssetPostprocessor
    {
        bool Mine => assetPath.EndsWith("/yiyi.fbx");

        // 有版本号，Unity 才会在这个脚本编译好之后把先一步导入的 FBX 重导一遍
        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            mi.importAnimation = false;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.bakeAxisConversion = true;
            mi.importTangents = ModelImporterTangents.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.optimizeGameObjects = false;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!Mine) return;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Smooth(smr.sharedMesh);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) Smooth(mf.sharedMesh);
        }

        static void Smooth(Mesh mesh)
        {
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 20000f);
            for (var i = 0; i < verts.Length; i++)
            {
                var k = Key(verts[i]);
                sum.TryGetValue(k, out var n);
                sum[k] = n + normals[i];
            }
            var tangents = new Vector4[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                var n = sum[Key(verts[i])].normalized;
                tangents[i] = new Vector4(n.x, n.y, n.z, 1);
            }
            mesh.tangents = tangents;
        }
    }
}
