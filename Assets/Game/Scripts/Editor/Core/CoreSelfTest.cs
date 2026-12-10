// Çekirdek öz-testi (batchmode): μ-law kodek gidiş-dönüş, GameBalance ölçekleme, LightSource, profil/bağlantı verisi.
// Çalıştır: tools/unity-run.ps1 -Method Fener.EditorTools.CoreSelfTest.Run  (menü: Fener/Test/Core Self Test)
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Network;
using Fener.Voice;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools
{
    public static class CoreSelfTest
    {
        static readonly List<string> s_Failures = new List<string>();

        [MenuItem("Fener/Test/Core Self Test")]
        public static void RunFromMenu() { Execute(); }

        /// <summary>Batchmode girişi: testleri çalıştırır ve editörden çıkar (0 = başarılı).</summary>
        public static void Run()
        {
            bool ok = false;
            try { ok = Execute(); }
            catch (Exception e) { Debug.LogError("[FENER] CoreSelfTest istisna: " + e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Execute()
        {
            s_Failures.Clear();
            TestMuLaw();
            TestCodecFrame();
            TestBalance();
            TestLightSource();
            TestPayload();
            TestTypes();
            if (s_Failures.Count == 0)
            {
                Debug.Log("[FENER] CoreSelfTest OK");
                return true;
            }
            foreach (var f in s_Failures) Debug.LogError("[FENER] CoreSelfTest HATA: " + f);
            Debug.LogError($"[FENER] CoreSelfTest FAILED ({s_Failures.Count})");
            return false;
        }

        static void Check(bool cond, string msg) { if (!cond) s_Failures.Add(msg); }

        static void TestMuLaw()
        {
            int worst = 0;
            for (int x = -32768; x <= 32767; x += 7)
            {
                short s = (short)x;
                short r = VoiceCodec.MuLawDecode(VoiceCodec.MuLawEncode(s));
                int err = Mathf.Abs(r - s);
                // μ-law niceleme hatası: küçük genlikte mutlak ≤ 8, büyükte göreli ≤ %3.5
                int allowed = Mathf.Max(16, Mathf.CeilToInt(Mathf.Abs((float)s) * 0.035f));
                if (Mathf.Abs((int)s) > 32635) allowed += 140; // kırpma bölgesi
                if (err > allowed) { s_Failures.Add($"μ-law {s} → {r} (hata {err})"); return; }
                worst = Mathf.Max(worst, err);
            }
            Check(VoiceCodec.MuLawDecode(VoiceCodec.MuLawEncode(0)) == 0, "μ-law sıfır");
            // Tüm 256 kod çözülüp tekrar kodlanınca aynı kalmalı (0x7F/0xFF iki sıfır hariç)
            for (int i = 0; i < 256; i++)
            {
                byte b = (byte)i;
                byte b2 = VoiceCodec.MuLawEncode(VoiceCodec.MuLawDecode(b));
                if (b2 != b && !((b == 0x7F && b2 == 0xFF) || (b == 0xFF && b2 == 0x7F))) { s_Failures.Add($"μ-law kod {b:X2} → {b2:X2}"); break; }
            }
            Debug.Log($"[FENER] μ-law en kötü hata: {worst}");
        }

        static void TestCodecFrame()
        {
            var bal = ScriptableObject.CreateInstance<GameBalance>();
            int capRate = bal.voiceCaptureRate, codecRate = bal.voiceCodecRate;
            int fs = bal.VoiceCaptureFrameSamples;
            Check(fs == 320, "16 kHz 20 ms çerçeve 320 örnek olmalı: " + fs);
            Check(bal.VoiceCodecFrameSamples == 160, "8 kHz 20 ms çerçeve 160 örnek olmalı");
            var src = new float[fs];
            for (int i = 0; i < fs; i++) src[i] = 0.5f * Mathf.Sin(2f * Mathf.PI * 440f * i / capRate);
            var enc = new byte[400];
            int n = VoiceCodec.Encode(src, fs, capRate, codecRate, enc);
            Check(n == 160, "Kodlanmış bayt 160 olmalı: " + n);
            var dec = new float[n];
            VoiceCodec.Decode(enc, 0, n, dec);
            double sig = 0, noise = 0;
            for (int i = 0; i < n; i++)
            {
                float expected = 0.5f * (Mathf.Sin(2f * Mathf.PI * 440f * (2 * i) / capRate) + Mathf.Sin(2f * Mathf.PI * 440f * (2 * i + 1) / capRate)) * 0.5f;
                sig += expected * expected; noise += (dec[i] - expected) * (dec[i] - expected);
            }
            double snr = 10.0 * Math.Log10(sig / Math.Max(noise, 1e-12));
            Debug.Log($"[FENER] Kodek SNR: {snr:F1} dB");
            Check(snr > 25.0, $"Kodek SNR çok düşük: {snr:F1} dB");
            // Yeniden örnekleme
            var rs = new float[2000];
            int rn = VoiceCodec.Resample(src, fs, 16000, 48000, rs);
            Check(rn == 960, "16k→48k 960 örnek olmalı: " + rn);
            Check(Mathf.Abs(VoiceCodec.Rms(src, 0, fs) - 0.3535f) < 0.02f, "RMS hatalı");
            UnityEngine.Object.DestroyImmediate(bal);
        }

        static void TestBalance()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            Check(Mathf.Approximately(b.GetFuelDrain(1), 0.20f), "Yakıt 1 oyuncu");
            Check(Mathf.Approximately(b.GetFuelDrain(2), 0.26f), "Yakıt 2 oyuncu");
            Check(Mathf.Approximately(b.GetFuelDrain(3), 0.32f), "Yakıt 3 oyuncu");
            Check(Mathf.Approximately(b.GetFuelDrain(4), 0.38f), "Yakıt 4 oyuncu");
            Check(Mathf.Approximately(b.GetFuelDrain(0), 0.20f), "Yakıt 0 → 1'e sıkıştırılmalı");
            Check(Mathf.Approximately(b.GetFuelDrain(9), 0.38f), "Yakıt 9 → 4'e sıkıştırılmalı");
            Check(Mathf.Approximately(b.GetQuotaMultiplier(1), 0.6f) && Mathf.Approximately(b.GetQuotaMultiplier(4), 1.7f), "Kota çarpanı");
            Check(b.GetWraithCountNight1(1) == 1 && b.GetWraithCountNight1(3) == 2, "Hortlak sayısı");
            Check(b.GetValuableCount(1) == 10 && b.GetValuableCount(4) == 22, "Değerli eşya sayısı");
            Check(b.GetFuelCanCount(2) == 10 && b.GetFuelCanCount(4) == 14, "Bidon sayısı");
            Check(b.IsKeeperBirdFree(1) && !b.IsKeeperBirdFree(2), "Bekçi Kuşu");
            Check(Mathf.Approximately(b.GetQuota(0, 2), 150f), "Kota gece0/2 oyuncu = 150: " + b.GetQuota(0, 2));
            Check(Mathf.Abs(b.GetQuota(1, 1) - 121.5f) < 0.01f, "Kota gece1/1 oyuncu = 121.5: " + b.GetQuota(1, 1));
            Check(Mathf.Approximately(b.GetImpactDamage(1f, 2f), 0f), "Kırılganlık güvenli hız");
            Check(Mathf.Approximately(b.GetImpactDamage(2f, 5f), 18f), "Kırılganlık 2*(5-2)^2=18");
            Check(GameBalance.Current != null, "GameBalance.Current null");
            UnityEngine.Object.DestroyImmediate(b);
        }

        static void TestLightSource()
        {
            var go = new GameObject("FenerTestLight");
            try
            {
                var ls = go.AddComponent<LightSource>();
                ls.shape = LightSourceShape.Cone; ls.range = 10f; ls.coneAngle = 30f; ls.requireLineOfSight = false; ls.IsOn = true;
                Check(ls.Illuminates(new Vector3(0, 0, 5)), "Koni önündeki noktayı aydınlatmalı");
                Check(!ls.Illuminates(new Vector3(5, 0, 5)), "Koni dışındaki (45°) noktayı aydınlatmamalı");
                Check(!ls.Illuminates(new Vector3(0, 0, 12)), "Menzil dışı aydınlatmamalı");
                ls.IsOn = false;
                Check(!ls.Illuminates(new Vector3(0, 0, 5)), "Kapalı ışık aydınlatmamalı");
                ls.IsOn = true; ls.shape = LightSourceShape.Sphere; ls.range = 9f;
                Check(ls.Illuminates(new Vector3(0, 0, -8)), "Küre arkayı da aydınlatmalı");
                Check(!ls.Illuminates(new Vector3(0, 0, -9.5f)), "Küre menzil dışı");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static void TestPayload()
        {
            var p = new ConnectionPayload { protocol = 1, nickname = "  Ayşe Çınar  ", colorIndex = 12, hatIndex = 3 };
            var back = ConnectionPayload.FromBytes(p.ToBytes());
            Check(back != null, "Payload çözülemedi");
            if (back != null)
            {
                Check(back.nickname == "Ayşe Çınar", "Payload takma ad: '" + back.nickname + "'");
                Check(back.colorIndex == 7, "Payload renk sıkıştırma");
                Check(back.hatIndex == 3, "Payload şapka");
            }
            Check(ConnectionPayload.FromBytes(new byte[] { 1, 2, 3 }) == null, "Bozuk payload null olmalı");
            Check(LocalProfile.SanitizeNickname("") == "Bekçi", "Boş takma ad");
            Check(LocalProfile.SanitizeNickname(new string('x', 40)).Length == LocalProfile.MaxNicknameLength, "Uzun takma ad kırpılmalı");
        }

        static void TestTypes()
        {
            // Ağ bileşen tiplerinin derlendiğini doğrula
            Check(typeof(Fener.Player.PlayerController).IsSubclassOf(typeof(Unity.Netcode.NetworkBehaviour)), "PlayerController");
            Check(typeof(Fener.Items.Grabbable).IsSubclassOf(typeof(Unity.Netcode.NetworkBehaviour)), "Grabbable");
            Check(typeof(IInteractable).IsAssignableFrom(typeof(Fener.Items.ToolItem)), "ToolItem IInteractable");
            Check(Fener.Player.PlayerCosmetics.Palette.Length == 8 && Fener.Player.PlayerCosmetics.HatNames.Length == 8, "Kozmetik 8/8");
            Check(Layers.Player == 6 && Layers.Environment == 12, "Katmanlar");
        }
    }
}
