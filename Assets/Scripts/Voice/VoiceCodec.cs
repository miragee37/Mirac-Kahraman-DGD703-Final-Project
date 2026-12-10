// Ses kodeği (3. parti yok): 16 kHz mono → 8 kHz (alçak geçiren ortalama ile yarıya örnekleme) → G.711 μ-law 8-bit.
// 20 ms çerçeve = 160 bayt ≈ 64 kbps. Çözme: μ-law → float (8 kHz). Ayrıca doğrusal yeniden örnekleme ve RMS yardımcıları.
using UnityEngine;

namespace Fener.Voice
{
    public static class VoiceCodec
    {
        const int Bias = 0x84;
        const int Clip = 32635;
        static readonly float[] s_DecodeTable = BuildDecodeTable();

        static float[] BuildDecodeTable()
        {
            var t = new float[256];
            for (int i = 0; i < 256; i++) t[i] = MuLawDecode((byte)i) / 32768f;
            return t;
        }

        /// <summary>16-bit PCM → μ-law (G.711).</summary>
        public static byte MuLawEncode(short pcm)
        {
            int sample = pcm;
            int sign = (sample >> 8) & 0x80;
            if (sign != 0) sample = -sample;
            if (sample > Clip) sample = Clip;
            sample += Bias;
            int exponent = 7;
            for (int mask = 0x4000; (sample & mask) == 0 && exponent > 0; exponent--, mask >>= 1) { }
            int mantissa = (sample >> (exponent + 3)) & 0x0F;
            return (byte)~(sign | (exponent << 4) | mantissa);
        }

        /// <summary>μ-law → 16-bit PCM.</summary>
        public static short MuLawDecode(byte mu)
        {
            int u = ~mu & 0xFF;
            int sign = u & 0x80;
            int exponent = (u >> 4) & 0x07;
            int mantissa = u & 0x0F;
            int sample = ((mantissa << 3) + Bias) << exponent;
            sample -= Bias;
            return (short)(sign != 0 ? -sample : sample);
        }

        public static byte EncodeSample(float f)
        {
            int s = Mathf.RoundToInt(Mathf.Clamp(f, -1f, 1f) * 32767f);
            return MuLawEncode((short)s);
        }

        public static float DecodeSample(byte b) => s_DecodeTable[b];

        /// <summary>
        /// Kodlar. srcRate/dstRate tam sayı oranı ise (ör. 16000→8000) ortalama alarak örnek seyreltir, değilse doğrusal yeniden örnekler.
        /// Dönen: yazılan bayt sayısı.
        /// </summary>
        public static int Encode(float[] src, int count, int srcRate, int dstRate, byte[] dst)
        {
            if (count <= 0) return 0;
            if (srcRate == dstRate)
            {
                int n = Mathf.Min(count, dst.Length);
                for (int i = 0; i < n; i++) dst[i] = EncodeSample(src[i]);
                return n;
            }
            if (srcRate % dstRate == 0)
            {
                int factor = srcRate / dstRate;
                int n = Mathf.Min(count / factor, dst.Length);
                float inv = 1f / factor;
                for (int i = 0; i < n; i++)
                {
                    float acc = 0f;
                    int b = i * factor;
                    for (int k = 0; k < factor; k++) acc += src[b + k];
                    dst[i] = EncodeSample(acc * inv);
                }
                return n;
            }
            int outCount = Mathf.Min(Mathf.FloorToInt(count * (float)dstRate / srcRate), dst.Length);
            float step = (float)srcRate / dstRate;
            for (int i = 0; i < outCount; i++)
            {
                float p = i * step;
                int i0 = (int)p; int i1 = Mathf.Min(i0 + 1, count - 1);
                float f = p - i0;
                dst[i] = EncodeSample(Mathf.Lerp(src[i0], src[i1], f));
            }
            return outCount;
        }

        /// <summary>μ-law baytları → float. Dönen: yazılan örnek sayısı.</summary>
        public static int Decode(byte[] src, int offset, int count, float[] dst, int dstOffset = 0)
        {
            int n = Mathf.Min(count, dst.Length - dstOffset);
            for (int i = 0; i < n; i++) dst[dstOffset + i] = s_DecodeTable[src[offset + i]];
            return n;
        }

        /// <summary>Doğrusal yeniden örnekleme. Dönen: yazılan örnek sayısı.</summary>
        public static int Resample(float[] src, int count, int srcRate, int dstRate, float[] dst)
        {
            if (count <= 0) return 0;
            if (srcRate == dstRate) { int m = Mathf.Min(count, dst.Length); System.Array.Copy(src, dst, m); return m; }
            int outCount = Mathf.Min(Mathf.FloorToInt(count * (float)dstRate / srcRate), dst.Length);
            float step = (float)srcRate / dstRate;
            for (int i = 0; i < outCount; i++)
            {
                float p = i * step;
                int i0 = (int)p; int i1 = Mathf.Min(i0 + 1, count - 1);
                dst[i] = Mathf.Lerp(src[i0], src[i1], p - i0);
            }
            return outCount;
        }

        public static float Rms(float[] data, int offset, int count)
        {
            if (count <= 0) return 0f;
            double acc = 0;
            for (int i = 0; i < count; i++) { float v = data[offset + i]; acc += v * v; }
            return Mathf.Sqrt((float)(acc / count));
        }
    }
}
