// Kozmetik: tulum rengini gövde renderer'larına MaterialPropertyBlock (_BaseColor) ile uygular, şapka dizisinden seçileni açar.
// 8 renk paleti ve 8 şapka adı burada tanımlıdır (GDD 3). Değerler PlayerController ağ değişkenlerinden gelir.
using System;
using Fener.Core;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCosmetics : MonoBehaviour
    {
        /// <summary>8 tulum rengi. [QA FIX] Tek kaynak: PlayerModelInfo.OverallColors (sanat, gardırop ve oyun aynı paleti kullanır).</summary>
        public static Color[] Palette => Fener.Visual.PlayerModelInfo.OverallColors;
        public static string[] ColorNames => Fener.Visual.PlayerModelInfo.OverallColorNames;
        /// <summary>8 şapka (index 0-7). -1 = şapkasız.</summary>
        public static string[] HatNames => Fener.Visual.PlayerModelInfo.HatNames;

        public static Color GetColor(int index) => Palette[Mathf.Clamp(index, 0, Palette.Length - 1)];

        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_Color = Shader.PropertyToID("_Color");
        static MaterialPropertyBlock s_Block;

        [Tooltip("Tulum rengi uygulanacak renderer'lar (gövde, kollar). Eldiven/bot/göz gibi parçaları eklemeyin.")]
        [SerializeField] Renderer[] bodyRenderers;
        [Tooltip("Şapka nesneleri, HatNames sırasıyla (Kasket, Bere, Kovboy, Korsan, Tavşan Kulağı, Trafik Konisi, Kaptan, Silindir)")]
        [SerializeField] GameObject[] hats;
        [Tooltip("Hayalet görselindeki şapkalar (aynı sırada, isteğe bağlı)")]
        [SerializeField] GameObject[] ghostHats;
        [Tooltip("Hayalet görselinde renklendirilecek renderer'lar (isteğe bağlı; renk biraz soluk uygulanır)")]
        [SerializeField] Renderer[] ghostRenderers;

        PlayerController m_Controller;
        public Color CurrentColor { get; private set; } = Color.white;
        public event Action OnApplied;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            // [v0.15.2 JUICE] modelin prosedürel canlılık katmanı (adım, eğilme, squash-stretch, nefes) — yalnız görsel, ağ durumu yok
            if (GetComponent<Fener.Visual.PlayerBodyJuice>() == null) gameObject.AddComponent<Fener.Visual.PlayerBodyJuice>();
        }
        void OnEnable() { if (m_Controller != null) m_Controller.OnCosmeticsChanged += Apply; }
        void OnDisable() { if (m_Controller != null) m_Controller.OnCosmeticsChanged -= Apply; }
        void Start() { Apply(); }

        /// <summary>Ağ değerlerini uygular (otomatik çağrılır).</summary>
        public void Apply()
        {
            if (m_Controller == null) return;
            int c = m_Controller.IsSpawned ? m_Controller.ColorIndex : 0;
            int h = m_Controller.IsSpawned ? m_Controller.HatIndex : -1;
            CurrentColor = GetColor(c);
            ApplyColor(bodyRenderers, c);
            ApplyHat(hats, h);
            ApplyHat(ghostHats, h);
            if (ghostRenderers != null && ghostRenderers.Length > 0)
            {
                var gc = Color.Lerp(CurrentColor, Color.white, 0.5f); gc.a = 0.6f;
                ApplyColor(ghostRenderers, gc);
            }
            OnApplied?.Invoke();
        }

        public static void ApplyColor(Renderer[] renderers, int colorIndex) => ApplyColor(renderers, GetColor(colorIndex));

        public static void ApplyColor(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            if (s_Block == null) s_Block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                // [QA FIX] Çok malzemeli gövdede (tulum + çizgili gömlek) sadece tulum alt-mesh'ini boya; gömlek kendi rengini korur.
                var mats = r.sharedMaterials;
                if (mats != null && mats.Length > 1)
                {
                    int idx = Fener.Visual.PlayerModelInfo.BodyOverallsSubmesh;
                    r.SetPropertyBlock(null);
                    r.GetPropertyBlock(s_Block, idx);
                    s_Block.SetColor(s_BaseColor, color);
                    s_Block.SetColor(s_Color, color);
                    r.SetPropertyBlock(s_Block, idx);
                }
                else
                {
                    r.GetPropertyBlock(s_Block);
                    s_Block.SetColor(s_BaseColor, color);
                    s_Block.SetColor(s_Color, color);
                    r.SetPropertyBlock(s_Block);
                }
            }
        }

        public static void ApplyHat(GameObject[] hatObjects, int hatIndex)
        {
            if (hatObjects == null) return;
            for (int i = 0; i < hatObjects.Length; i++) if (hatObjects[i] != null) hatObjects[i].SetActive(i == hatIndex);
        }
    }
}
