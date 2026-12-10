// Bir Text'in font rolünü belirtir (Başlık/Defter/Sayı/Daktilo/El yazısı/Damga). Çalışma anında işletim sistemi fontu atanır.
// Prefab'da yedek olarak yerleşik font kayıtlıdır; görünüm daima sistem fontuyla gelir.
// [POLISH] Yerelleştirme: prefab'a gömülü metin tabloda (herhangi bir dilde) birebir varsa seçili dile çevrilir;
// dil değişince (Loc.OnChanged) yeniden çevrilir. Koddan biçimlendirilen metinler tabloyla eşleşmez, onları kod yeniler.
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public class UIFont : MonoBehaviour
    {
        [Tooltip("Font rolü: Heading=Georgia, Body=Georgia, Numbers=Bahnschrift, Typewriter=Courier New, Hand=Segoe Print, Stamp=Bahnschrift kalın")]
        public FontRole role = FontRole.Body;
        [Tooltip("Metni yerelleştirme tablosuna göre çevirme (oyuncu adı, kod gibi serbest metinler)")]
        public bool noTranslate;

        bool m_Hooked;

        void Awake()
        {
            Apply();
            Relocalize();
            if (!m_Hooked) { m_Hooked = true; Loc.OnChanged += Relocalize; }
        }

        void OnDestroy() { if (m_Hooked) Loc.OnChanged -= Relocalize; }

        public void Apply()
        {
            var t = GetComponent<Text>();
            if (t == null) return;
            var f = FontProvider.Get(role);
            if (f != null && t.font != f) t.font = f;
        }

        /// <summary>Metin tabloda birebir varsa seçili dile çevirir.</summary>
        public void Relocalize()
        {
            if (noTranslate || this == null) return;
            var t = GetComponent<Text>();
            if (t == null || string.IsNullOrEmpty(t.text)) return;
            string tr = Loc.Translate(t.text);
            if (tr != null && tr != t.text) t.text = tr;
        }

        /// <summary>Kökün altındaki (pasifler dahil) tüm metinleri seçili dile çevirir (edit modu önizleme + dil değişimi).</summary>
        public static void RelocalizeAll(GameObject root)
        {
            if (root == null) return;
            foreach (var f in root.GetComponentsInChildren<UIFont>(true)) f.Relocalize();
        }
    }
}
