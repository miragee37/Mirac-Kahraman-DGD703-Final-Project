// Kurucu yardımcıları: klasör oluşturma, prefab yükleme/örnekleme, SerializedObject ile özel alan atama, collider'ı mesh'e oturtma.
// Sadece editörde, GameBuilder ve alt kurucular kullanır.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fener.EditorTools.Build
{
    public static class BuildUtil
    {
        public const string GameRoot = "Assets"; // [UI/UX] eski Assets/Game kökü dağıtıldı
        public const string MaterialsRoot = GameRoot + "/Art/Materials";
        public const string PrefabRoot = GameRoot + "/Prefabs";
        public const string EnvRoot = PrefabRoot + "/Environment";
        public const string VisualRoot = EnvRoot + "/Visual";
        public const string SettingsRoot = GameRoot + "/Settings/Game";
        public const string ScenesRoot = GameRoot + "/Scenes";

        // ------------------------------------------------------------------ klasör / varlık
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static GameObject LoadPrefab(string path)
        {
            if (!path.EndsWith(".prefab")) path += ".prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning("[FENER][Build] Prefab bulunamadı: " + path);
            return go;
        }

        public static GameObject Env(string rel) => LoadPrefab(EnvRoot + "/" + rel);
        public static GameObject VisualPrefab(string name) => LoadPrefab(VisualRoot + "/" + name);

        public static T LoadAsset<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogWarning("[FENER][Build] Varlık bulunamadı: " + path);
            return a;
        }

        /// <summary>ScriptableObject varlığını yükler; yoksa oluşturur (GUID korunur).</summary>
        public static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            EnsureFolder(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        /// <summary>Prefab bağlantısı korunarak örnekler (sanat yeniden üretilince güncellenir).</summary>
        public static GameObject Instance(GameObject prefab, Transform parent, Vector3 localPos = default, Quaternion? localRot = null, string name = null)
        {
            if (prefab == null) { var ph = new GameObject((name ?? "MISSING") + " (eksik prefab)"); if (parent) ph.transform.SetParent(parent, false); return ph; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            if (name != null) go.name = name;
            return go;
        }

        public static GameObject Child(Transform parent, string name, Vector3 localPos = default, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            return go;
        }

        /// <summary>Dünya konumunda çocuk (ebeveyn döndürülmüş/kaydırılmış olabilir).</summary>
        public static GameObject ChildAtWorld(Transform parent, string name, Vector3 worldPos, float worldYaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, worldYaw, 0f));
            return go;
        }

        public static Transform Find(Transform root, string path)
        {
            var t = root.Find(path);
            if (t == null) Debug.LogWarning($"[FENER][Build] '{root.name}' altında '{path}' yok");
            return t;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        public static void RemoveComponents<T>(GameObject root) where T : Component
        {
            foreach (var c in root.GetComponentsInChildren<T>(true)) Object.DestroyImmediate(c, true);
        }

        // ------------------------------------------------------------------ özel alan atama
        /// <summary>[SerializeField] özel alanı adla ayarlar (ObjectReference, dizi, sayı, bool, string, Vector3, Color, enum, LayerMask).</summary>
        public static void Set(Object target, string field, object value)
        {
            if (target == null) { Debug.LogError($"[FENER][Build] Set({field}): hedef null"); return; }
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[FENER][Build] {target.GetType().Name}.{field} alanı bulunamadı"); return; }
            Assign(p, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty p, object value)
        {
            if (p.isArray && p.propertyType != SerializedPropertyType.String)
            {
                var list = new List<object>();
                if (value is System.Collections.IEnumerable en) foreach (var v in en) list.Add(v);
                p.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++) Assign(p.GetArrayElementAtIndex(i), list[i]);
                return;
            }
            switch (p.propertyType)
            {
                case SerializedPropertyType.ObjectReference: p.objectReferenceValue = value as Object; break;
                case SerializedPropertyType.Float: p.floatValue = Convert.ToSingle(value); break;
                case SerializedPropertyType.Integer: p.intValue = Convert.ToInt32(value); break;
                case SerializedPropertyType.Boolean: p.boolValue = (bool)value; break;
                case SerializedPropertyType.String: p.stringValue = (string)value; break;
                case SerializedPropertyType.Vector3: p.vector3Value = (Vector3)value; break;
                case SerializedPropertyType.Vector2: p.vector2Value = (Vector2)value; break;
                case SerializedPropertyType.Color: p.colorValue = (Color)value; break;
                case SerializedPropertyType.Enum: p.intValue = Convert.ToInt32(value); break;
                case SerializedPropertyType.LayerMask: p.intValue = value is LayerMask lm ? lm.value : Convert.ToInt32(value); break;
                default: Debug.LogError($"[FENER][Build] Desteklenmeyen alan tipi {p.propertyType} ({p.propertyPath})"); break;
            }
        }

        // ------------------------------------------------------------------ collider'lar
        /// <summary>Bir alt ağacın tüm MeshFilter'larının kök yerel uzayındaki birleşik sınırı.</summary>
        public static Bounds LocalBounds(Transform root, bool includeInactive = false)
        {
            bool has = false; Bounds b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(includeInactive))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = m.MultiplyPoint3x4(c);
                    if (!has) { b = new Bounds(w, Vector3.zero); has = true; } else b.Encapsulate(w);
                }
            }
            return has ? b : new Bounds(Vector3.zero, Vector3.one * 0.3f);
        }

        public static BoxCollider FitBox(GameObject go, Transform boundsRoot = null, float shrink = 1f)
        {
            var b = LocalBounds(boundsRoot != null ? boundsRoot : go.transform);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = b.center; bc.size = b.size * shrink;
            return bc;
        }

        public static SphereCollider FitSphere(GameObject go, float shrink = 1f)
        {
            var b = LocalBounds(go.transform);
            var sc = go.AddComponent<SphereCollider>();
            sc.center = b.center; sc.radius = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * shrink;
            return sc;
        }

        public static CapsuleCollider FitCapsule(GameObject go, int axis, float shrink = 1f)
        {
            var b = LocalBounds(go.transform);
            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = b.center; cc.direction = axis;
            Vector3 s = b.size;
            float h = axis == 0 ? s.x : axis == 1 ? s.y : s.z;
            float r = axis == 0 ? Mathf.Max(s.y, s.z) : axis == 1 ? Mathf.Max(s.x, s.z) : Mathf.Max(s.x, s.y);
            cc.radius = r * 0.5f * shrink; cc.height = Mathf.Max(h, r);
            return cc;
        }

        /// <summary>Görsel mesh'ten convex MeshCollider (kök objeye; ölçeklenmiş alt mesh'te doğru çalışsın diye mesh'in olduğu objeye eklenir).</summary>
        public static MeshCollider ConvexOnMesh(GameObject meshObject)
        {
            var mf = meshObject.GetComponent<MeshFilter>();
            var mc = meshObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf != null ? mf.sharedMesh : null;
            mc.convex = true;
            return mc;
        }

        public static BoxCollider TriggerBox(Transform parent, string name, Vector3 worldCenter, Vector3 size, float worldYaw = 0f, int layer = 2)
        {
            var go = ChildAtWorld(parent, name, worldCenter, worldYaw);
            go.layer = layer;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = size;
            return bc;
        }

        // ------------------------------------------------------------------ prefab kayıt
        /// <summary>Bellekteki objeyi prefab olarak kaydeder (var olan yolun GUID'i korunur) ve sahneden siler.</summary>
        public static GameObject SavePrefab(GameObject go, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var p = PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
            Object.DestroyImmediate(go);
            if (!ok || p == null) Debug.LogError("[FENER][Build] Prefab kaydedilemedi: " + path);
            return p;
        }

        public static Vector3 Ground(float x, float z) => Fener.Visual.IslandAnchors.Ground(x, z);

        /// <summary>Fizik raycast ile zemin (sahne kurulduktan sonra; çevre collider'ları gerektirir).</summary>
        public static Vector3 PhysGround(Vector3 p, float up = 1.5f)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(p.x, p.y + up, p.z), Vector3.down, out var hit, up + 60f, (1 << 0) | (1 << 12), QueryTriggerInteraction.Ignore))
                return hit.point;
            return Ground(p.x, p.z);
        }

        public static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; d.y = 0f;
            return d.sqrMagnitude < 1e-6f ? 0f : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
    }
}

