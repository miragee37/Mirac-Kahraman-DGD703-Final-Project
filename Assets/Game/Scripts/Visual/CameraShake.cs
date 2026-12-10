// [v0.15.2 JUICE] Merkezi kamera sarsıntısı (travma sistemi) — YALNIZ YEREL görsel, oyun durumuna dokunmaz.
// Travma (0–1) eklenir, zamanla söner; sarsıntı = travma² × perlin gürültü (yumuşak, titrek değil). Üst sınır MaxTrauma.
// Ek olarak: yönlü "dürtme" (Punch: vuruşta kamera hafif aşağı/yana tepki verir, yayla geri gelir) ve kısa "hit-stop"
// (HitStop: gürültü zamanı + elde sallanan alet birkaç kare donar; Time.timeScale'e DOKUNULMAZ — çok oyunculu).
// Ayar: GameSettings.CameraShake (0 = kapalı … 1 = tam). Hayalet modda GhostScale ile azaltılır.
// PlayerLook (sahip) her kare Evaluate'i çağırıp sonucu CameraRoot'a uygular; eski PlayerLook.AddShake buraya yönlendirilir.
using Fener.Core;
using UnityEngine;

namespace Fener.Visual
{
    public static class CameraShake
    {
        // ---------------------------------------------------------------- ayarlanabilir değerler
        /// <summary>Travma üst sınırı (birden çok kaynak üst üste binse de).</summary>
        public static float MaxTrauma = 1f;
        /// <summary>Tam travmada en büyük açılar (derece) ve konum kayması (m).</summary>
        public static float MaxPitch = 6.5f, MaxYaw = 5.5f, MaxRoll = 4.5f, MaxOffset = 0.03f;
        /// <summary>Travma sönme hızı (birim/sn).</summary>
        public static float Decay = 2.1f;
        /// <summary>Gürültü frekansı (Hz benzeri; yüksek = daha titrek).</summary>
        public static float Frequency = 24f;
        /// <summary>Hayalet modda sarsıntı çarpanı.</summary>
        public static float GhostScale = 0.35f;
        /// <summary>Dürtme yayı (sertlik, sönüm) ve dürtme üst sınırı (derece).</summary>
        public static float PunchStiffness = 260f, PunchDamping = 22f, MaxPunch = 6f;
        /// <summary>Hit-stop en uzun süre (sn).</summary>
        public static float MaxHitStop = 0.09f;

        static float s_Trauma, s_Time, s_HitStopUntil = -1f;
        static Vector2 s_Punch, s_PunchVel;
        static Vector3 s_ListenerPos;
        static bool s_HasListener;

        /// <summary>Şu anki travma (0–1).</summary>
        public static float Trauma => s_Trauma;
        /// <summary>Hit-stop sürüyor mu (yerel görsel donma).</summary>
        public static bool InHitStop => Time.time < s_HitStopUntil;

        /// <summary>Travma ekle (0–1). Mevcut travmadan büyükse onu alır, küçükse azıcık üstüne ekler (üst üste vuruşlar hissedilsin).</summary>
        public static void AddTrauma(float amount)
        {
            if (amount <= 0f) return;
            float hi = Mathf.Max(s_Trauma, amount), lo = Mathf.Min(s_Trauma, amount);
            s_Trauma = Mathf.Min(MaxTrauma, hi + lo * 0.25f);
        }

        /// <summary>Dünyadaki bir noktadan travma: yerel kameraya uzaklıkla doğrusal azalır (radius dışında yok).</summary>
        public static void AddTraumaAt(Vector3 worldPos, float max, float radius)
        {
            if (!s_HasListener || radius <= 0f) return;
            float d = Vector3.Distance(worldPos, s_ListenerPos);
            if (d >= radius) return;
            AddTrauma(max * (1f - d / radius));
        }

        /// <summary>Yönlü dürtme (derece; + pitch = aşağı, + yaw = sağa). Yayla geri döner.</summary>
        public static void Punch(float pitchDeg, float yawDeg)
        {
            s_Punch += new Vector2(pitchDeg, yawDeg);
            s_Punch = Vector2.ClampMagnitude(s_Punch, MaxPunch);
        }

        /// <summary>Kısa yerel donma (sn). Gürültü ve sallanan alet bu süre durur.</summary>
        public static void HitStop(float seconds)
        {
            seconds = Mathf.Clamp(seconds, 0f, MaxHitStop);
            s_HitStopUntil = Mathf.Max(s_HitStopUntil, Time.time + seconds);
        }

        /// <summary>PlayerLook (sahip) göz konumunu bildirir (AddTraumaAt için).</summary>
        public static void SetListener(Vector3 eyePos) { s_ListenerPos = eyePos; s_HasListener = true; }

        /// <summary>Her kare bir kez (sahip PlayerLook.LateUpdate). Kameraya eklenecek dönüş (derece) ve yerel konum kayması döner.</summary>
        public static void Evaluate(float dt, bool ghost, out Vector3 euler, out Vector3 offset)
        {
            float setting = GameSettings.CameraShake;
            bool frozen = InHitStop;
            if (!frozen)
            {
                s_Time += dt;
                s_Trauma = Mathf.MoveTowards(s_Trauma, 0f, Decay * dt);
            }
            // dürtme yayı (hit-stop'ta da çalışır: vuruş anı hissedilsin)
            if (dt > 0f)
            {
                float h = Mathf.Min(dt, 1f / 30f);
                Vector2 acc = -PunchStiffness * s_Punch - PunchDamping * s_PunchVel;
                s_PunchVel += acc * h;
                s_Punch += s_PunchVel * h;
                if (s_Punch.sqrMagnitude < 1e-6f && s_PunchVel.sqrMagnitude < 1e-5f) { s_Punch = Vector2.zero; s_PunchVel = Vector2.zero; }
            }

            float scale = setting * (ghost ? GhostScale : 1f);
            if (scale <= 0.0001f) { euler = Vector3.zero; offset = Vector3.zero; return; }
            float k = s_Trauma * s_Trauma * scale;
            euler = new Vector3(s_Punch.x, s_Punch.y, 0f) * scale;
            offset = Vector3.zero;
            if (k > 0.00001f)
            {
                float t = s_Time * Frequency;
                euler.x += (Mathf.PerlinNoise(t, 0.31f) * 2f - 1f) * MaxPitch * k;
                euler.y += (Mathf.PerlinNoise(1.7f, t) * 2f - 1f) * MaxYaw * k;
                euler.z += (Mathf.PerlinNoise(t, 5.13f) * 2f - 1f) * MaxRoll * k;
                offset = new Vector3(Mathf.PerlinNoise(t * 0.8f, 9.4f) * 2f - 1f, Mathf.PerlinNoise(3.3f, t * 0.8f) * 2f - 1f, 0f) * (MaxOffset * k);
            }
        }

        /// <summary>Anında sıfırla (sahne değişimi, ölüm ekranı vb.).</summary>
        public static void Clear() { s_Trauma = 0f; s_Punch = Vector2.zero; s_PunchVel = Vector2.zero; s_HitStopUntil = -1f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Clear(); s_Time = 0f; s_HasListener = false; }
    }
}
