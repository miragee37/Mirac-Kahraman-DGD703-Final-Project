// Renderer'a kalıcı (sahnede saklanan) renk tonu uygular: _BaseColor MaterialPropertyBlock ile. Aynı prefab'ın kopyaları
// birbirinin aynısı görünmesin diye IslandLayout ağaç/kaya örneklerine ekler.
using UnityEngine;

namespace Fener.Visual
{
    [ExecuteAlways, DisallowMultipleComponent]
    public class RendererTint : MonoBehaviour
    {
        [Tooltip("Malzeme rengiyle çarpılan ton")]
        [SerializeField] Color tint = Color.white;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Color Tint { get => tint; set { tint = value; Apply(); } }

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            var r = GetComponent<Renderer>();
            if (r == null) return;
            var mpb = new MaterialPropertyBlock();
            for (int i = 0; i < r.sharedMaterials.Length; i++)
            {
                var m = r.sharedMaterials[i];
                if (m == null || !m.HasProperty(BaseColorId)) continue;
                r.GetPropertyBlock(mpb, i);
                mpb.SetColor(BaseColorId, m.GetColor(BaseColorId) * tint);
                r.SetPropertyBlock(mpb, i);
            }
        }
    }
}
