// Harf aralığı efekti (eski Text için): damga, telgraf ve başlık yazıları için harfleri açar. Hizalamaya uyar.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Text))]
    [AddComponentMenu("Fener/UI/Letter Spacing")]
    public class LetterSpacing : BaseMeshEffect
    {
        [Tooltip("Harf aralığı (font boyutunun yüzdesi değil, piksel)")]
        public float spacing = 4f;

        static readonly List<UIVertex> s_Verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Mathf.Approximately(spacing, 0f)) return;
            var text = GetComponent<Text>();
            if (text == null) return;
            string s = text.text;
            if (string.IsNullOrEmpty(s)) return;
            s_Verts.Clear();
            vh.GetUIVertexStream(s_Verts);
            int quadCount = s_Verts.Count / 6;
            if (quadCount == 0) return;

            var gen = text.cachedTextGenerator;
            var lines = gen.lines;
            float scale = text.pixelsPerUnit > 0f ? 1f / text.pixelsPerUnit : 1f;
            float sp = spacing;

            // her satır: başlangıç karakteri ve uzunluğu
            int lineCount = lines.Count;
            int quad = 0;
            int stringLen = Mathf.Min(s.Length, gen.characterCountVisible + 64);
            for (int li = 0; li < lineCount; li++)
            {
                int start = lines[li].startCharIdx;
                int end = li + 1 < lineCount ? lines[li + 1].startCharIdx : s.Length;
                end = Mathf.Min(end, s.Length);
                // satırın görünür uzunluğu (sondaki boşluk/satır sonu hariç)
                int lastVisible = end - 1;
                while (lastVisible >= start && (s[lastVisible] == '\n' || s[lastVisible] == ' ' || s[lastVisible] == '\r')) lastVisible--;
                int span = Mathf.Max(0, lastVisible - start);
                float total = sp * span;
                float shift = 0f;
                switch (text.alignment)
                {
                    case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: shift = -total * 0.5f; break;
                    case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: shift = -total; break;
                }
                for (int ci = start; ci < end && quad < quadCount; ci++)
                {
                    char c = s[ci];
                    if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;
                    float off = shift + sp * (ci - start);
                    for (int v = 0; v < 6; v++)
                    {
                        int idx = quad * 6 + v;
                        var uv = s_Verts[idx];
                        uv.position.x += off;
                        s_Verts[idx] = uv;
                    }
                    quad++;
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(s_Verts);
        }
    }
}
