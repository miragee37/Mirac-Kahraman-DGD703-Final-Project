// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public static class UIColors
    {
        static Color H(int h, float a = 1f) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);
        public static readonly Color Paper = H(0xE9DFC7);
        public static readonly Color PaperWarm = H(0xEFE2BE);
        public static readonly Color PaperShade = H(0xCDBF9F);
        public static readonly Color Ink = H(0x2A2620);
        public static readonly Color InkSoft = H(0x3B352C);
        public static readonly Color InkFaded = H(0x6A6152);
        public static readonly Color InkBlue = H(0x26304F);
        public static readonly Color StampRed = H(0xB3362C);
        public static readonly Color StampRedDark = H(0x8E2420);
        public static readonly Color GoodInk = H(0x3C5A36);
        public static readonly Color Brass = H(0xB88A3E);
        public static readonly Color BrassLight = H(0xEBC97F);
        public static readonly Color BrassInk = H(0x2E1F0C);
        public static readonly Color Night = H(0x141A2E);
        public static readonly Color NightMid = H(0x26304F);
        public static readonly Color Warm = H(0xFFC867);
        public static readonly Color Orange = H(0xFF9E3D);
        public static readonly Color Ghost = H(0x7FE3E0);
        public static readonly Color Telegram = H(0xEADDB0);
        public static readonly Color Kraft = H(0xB18E5E);
        public static readonly Color Ruled = H(0x6F86A8);
        public static readonly Color Clear = new Color(1, 1, 1, 0);
        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
