// Kurulum teşhisi: model sınırlarını (bounds) ve önemli prefab yapılarını günlüğe döker. Sadece bilgi amaçlı, hiçbir şeyi değiştirmez.
// Batch: tools/unity-run.ps1 -Method Fener.EditorTools.Build.BuildDiagnostics.DumpBatch
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Build
{
    public static class BuildDiagnostics
    {
        [MenuItem("Fener/Kur/Teşhis: Model Ölçülerini Yaz")]
        public static void Dump()
        {
            var sb = new StringBuilder("[FENER] BuildDiagnostics\n");
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Game/Models" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (o is Mesh m)
                    {
                        var b = m.bounds;
                        sb.AppendLine($"MESH {m.name} c={b.center.ToString("F2")} s={b.size.ToString("F2")} sub={m.subMeshCount} v={m.vertexCount}");
                    }
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                sb.AppendLine("PREFAB " + path);
                DumpTree(go.transform, sb, 1, 3);
            }
            Debug.Log(sb.ToString());
        }

        static void DumpTree(Transform t, StringBuilder sb, int depth, int maxDepth)
        {
            var comps = t.GetComponents<Component>();
            var names = new StringBuilder();
            foreach (var c in comps) if (c != null && !(c is Transform)) names.Append(c.GetType().Name).Append(',');
            sb.AppendLine(new string(' ', depth * 2) + t.name + $" lp={t.localPosition.ToString("F2")} le={t.localEulerAngles.ToString("F0")} ls={t.localScale.ToString("F2")} L{t.gameObject.layer} [{names}]");
            if (depth >= maxDepth) return;
            foreach (Transform c in t) DumpTree(c, sb, depth + 1, maxDepth);
        }

        public static void DumpBatch()
        {
            int code = 0;
            try { Dump(); } catch (System.Exception e) { Debug.LogError("[FENER] Diag failed " + e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
