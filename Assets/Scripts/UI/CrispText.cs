// [v0.8] Keskin yazı: uGUI Text glifleri yalnızca Canvas.scaleFactor ile rasterize eder; ebeveyn panellerin
// localScale'ını (0.72–0.93 küçültülmüş kâğıtlar, damgalar) ve küçük eğimlerini (kâğıt tilt'i) hesaba katmaz.
// Sonuç: 15 pt rasterize edilen glif ekranda 12 px'e bilinear küçültülür / döndürülür → bulanık daktilo yazısı.
// CrispText, gerçek ekran ölçeğini (lossyScale / kök tuval) bulup glifleri NİHAİ piksel boyutunda üretir ve
// küçük eğimleri (≤ 4°) yazı için geri alır (yazı ekranda eksene hizalı → piksel ızgarasına oturur).
// Yerleşim birimleri (rect, preferredWidth, efektler) Text ile birebir aynıdır.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [AddComponentMenu("UI/Crisp Text (Fener)")]
    public class CrispText : Text
    {
        [Tooltip("Bu açıdan (derece) küçük toplam eğimde yazı ekranda düz tutulur (kâğıt eğik kalır)")]
        public float straightenBelow = 4f;

        readonly UIVertex[] m_Quad = new UIVertex[4];

        /// <summary>Kök tuvale göre gerçek ölçek (yazının kendi ve ebeveynlerinin localScale çarpımı).</summary>
        float ExtraScale(out float tiltDeg)
        {
            tiltDeg = 0f;
            var c = canvas;
            if (c == null) return 1f;
            var root = c.rootCanvas;
            if (root == null || root.renderMode == RenderMode.WorldSpace) return 1f;
            Transform rt = root.transform;
            float rs = Mathf.Abs(rt.lossyScale.x);
            if (rs < 1e-6f) return 1f;
            float k = Mathf.Abs(transform.lossyScale.x) / rs;
            float z = (Quaternion.Inverse(rt.rotation) * transform.rotation).eulerAngles.z;
            if (z > 180f) z -= 360f;
            tiltDeg = z;
            if (k < 0.05f || k > 20f) return 1f;
            return k;
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null) return;
            float k = ExtraScale(out float tilt);
            bool straighten = Mathf.Abs(tilt) > 0.01f && Mathf.Abs(tilt) <= straightenBelow;
            if (Mathf.Abs(k - 1f) < 0.01f && !straighten) { base.OnPopulateMesh(toFill); return; }
            if (!font.dynamic) k = 1f;

            m_DisableFontTextureRebuiltCallback = true;
            Vector2 extents = rectTransform.rect.size;
            var settings = GetGenerationSettings(extents);
            float ppu = pixelsPerUnit * k;
            settings.scaleFactor = ppu;
            cachedTextGenerator.PopulateWithErrors(text, settings, gameObject);

            IList<UIVertex> verts = cachedTextGenerator.verts;
            float upp = 1f / ppu;
            int n = verts.Count;
            toFill.Clear();
            if (n <= 0) { m_DisableFontTextureRebuiltCallback = false; return; }

            // küçük eğimi geri al (pivot = yerel 0,0 etrafında)
            float a = straighten ? -tilt * Mathf.Deg2Rad : 0f;
            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            Vector2 first = new Vector2(verts[0].position.x, verts[0].position.y) * upp;
            if (straighten) first = new Vector2(first.x * cs - first.y * sn, first.x * sn + first.y * cs);
            Vector2 round = PixelAdjustPoint(first) - first;
            for (int i = 0; i < n; ++i)
            {
                int qi = i & 3;
                var v = verts[i];
                Vector3 p = v.position * upp;
                if (straighten) p = new Vector3(p.x * cs - p.y * sn, p.x * sn + p.y * cs, p.z);
                p.x += round.x; p.y += round.y;
                v.position = p;
                m_Quad[qi] = v;
                if (qi == 3) toFill.AddUIVertexQuad(m_Quad);
            }
            m_DisableFontTextureRebuiltCallback = false;
        }

        // Ebeveyn ölçeği/eğimi değişince (HUD boyutu, açılış animasyonu) glifleri doğru boyutta yeniden üret.
        float m_LastK = -1f, m_LastTilt;
        void LateUpdate()
        {
            if (((Time.frameCount + (GetInstanceID() & 3)) & 3) != 0) return; // 4 karede bir yoklama
            float k = ExtraScale(out float t);
            if (Mathf.Abs(k - m_LastK) > 0.02f || Mathf.Abs(t - m_LastTilt) > 0.2f)
            {
                bool first = m_LastK < 0f;
                m_LastK = k; m_LastTilt = t;
                if (!first) SetVerticesDirty();
            }
        }
    }
}
