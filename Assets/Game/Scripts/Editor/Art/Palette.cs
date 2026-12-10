// Fener Bekçileri ortak renk paleti (sRGB). Sıcak ahşap, kırmızı-beyaz fener, yosunlu yeşiller, soğuk gri-mavi kayalar, kum.
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class Pal
    {
        static Color H(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);

        // Ahşap
        public static readonly Color WoodLight = H(0xB07E52);
        public static readonly Color Wood = H(0x9C6B43);
        public static readonly Color WoodDark = H(0x7A5235);
        public static readonly Color WoodDeep = H(0x5A3B26);
        public static readonly Color WoodGrey = H(0x8E8274);   // yıpranmış (iskele, enkaz)
        public static readonly Color WoodGreyDark = H(0x645A50);
        public static readonly Color Bark = H(0x6A4A34);
        public static readonly Color BarkDark = H(0x4C3526);
        // Taş / kaya
        public static readonly Color Stone = H(0x8E939C);
        public static readonly Color StoneLight = H(0xB8BBC0);
        public static readonly Color StoneDark = H(0x5F6672);
        public static readonly Color RockBlue = H(0x808894);
        public static readonly Color RockBlueDark = H(0x5F6672);
        public static readonly Color RockWarm = H(0x8C847A);
        // Bitki
        public static readonly Color Moss = H(0x4F6B3A);
        public static readonly Color Grass = H(0x6E8A4B);
        public static readonly Color GrassLight = H(0x86A05A);
        public static readonly Color GrassDark = H(0x4F6B3A);
        public static readonly Color GrassDry = H(0xA4A257);
        public static readonly Color PineDark = H(0x24503D);
        public static readonly Color Pine = H(0x2F6847);
        public static readonly Color PineLight = H(0x44835A);
        public static readonly Color Leaf = H(0x4E8A3F);
        public static readonly Color LeafLight = H(0x6FA64A);
        public static readonly Color Berry = H(0xC0354A);
        public static readonly Color FlowerYellow = H(0xF2C84B);
        public static readonly Color FlowerWhite = H(0xEDEBE0);
        public static readonly Color FlowerPurple = H(0x9B6BC4);
        // Kum / toprak
        public static readonly Color Sand = H(0xC9B48A);
        public static readonly Color SandLight = H(0xE8D6A6);
        public static readonly Color SandWet = H(0xA89470);
        public static readonly Color SandDeep = H(0x6E6A5E);
        public static readonly Color Dirt = H(0x8A6B4A);
        public static readonly Color Gravel = H(0xA89C88);
        // Fener
        public static readonly Color LhWhite = H(0xEDE6D6);
        public static readonly Color LhRed = H(0xC8423A);
        public static readonly Color LhRedDark = H(0x8E2F2A);
        // Metaller
        public static readonly Color MetalDark = H(0x2E3138);
        public static readonly Color Iron = H(0x4C5058);
        public static readonly Color Steel = H(0x8A9098);
        public static readonly Color Brass = H(0xB88A3E);
        public static readonly Color Gold = H(0xF4C542);
        public static readonly Color Copper = H(0xB8703F);
        public static readonly Color Rust = H(0x8E4A2A);
        // Çatı
        public static readonly Color RoofTeal = H(0x3F6670);
        public static readonly Color RoofTealDark = H(0x2E4D56);
        public static readonly Color RoofRed = H(0x9C3E2E);
        public static readonly Color RoofRedDark = H(0x76301F);
        // Kumaş / diğer
        public static readonly Color Cream = H(0xF2E6C9);
        public static readonly Color Rope = H(0xC7A874);
        public static readonly Color ClothRed = H(0xB83A35);
        public static readonly Color ClothBlue = H(0x3B5E95);
        public static readonly Color ClothGreen = H(0x4F7A45);
        public static readonly Color Paper = H(0xEFE6CF);
        public static readonly Color Black = H(0x1C1D22);
        public static readonly Color White = H(0xF5F5F2);
        public static readonly Color Skin = H(0xF6C9A4);
        public static readonly Color Blush = H(0xF08F85);
        public static readonly Color Glow = H(0xFFC867);
        public static readonly Color GlowWarm = H(0xFF9E3D);
        public static readonly Color FuelRed = H(0xC4302A);
        public static readonly Color BarrelBlue = H(0x34557A);
        public static readonly Color Porcelain = H(0xF4F2EC);
        public static readonly Color PorcelainBlue = H(0x2F5DA8);
        public static readonly Color CrystalPurple = H(0xA58CF0);

        public static Color Mul(Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, c.a);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
    }
}
