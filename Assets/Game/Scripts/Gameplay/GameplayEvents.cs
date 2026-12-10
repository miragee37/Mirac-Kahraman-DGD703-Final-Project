// Arayüz (HUD, bildirim, sonuç ekranı) ve görsel efektler için yerel olay merkezi. Her istemcide ayrı ayrı tetiklenir;
// sunucudan gelenler ilgili bileşenlerin RPC'leri üzerinden buraya düşer. Oyun mantığı bu olaylara bağlı değildir.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum ToastKind : byte { Info = 0, Good = 1, Warning = 2, Danger = 3 }

    /// <summary>Ekranın köşesinde beliren kısa bildirim ("Gemi selamladı! +40 akçe").</summary>
    public struct Toast
    {
        public string text;
        public ToastKind kind;
        public float time;     // Time.unscaledTime
    }

    public static class GameplayEvents
    {
        // ---------------------------------------------------------------- bildirimler
        /// <summary>Yeni bildirim. UI kâğıt fiş olarak gösterir.</summary>
        public static event Action<Toast> OnToast;
        static readonly List<Toast> s_Recent = new List<Toast>();
        /// <summary>Son 12 bildirim (yeni katılan UI için).</summary>
        public static IReadOnlyList<Toast> RecentToasts => s_Recent;

        public static void RaiseToast(string text, ToastKind kind = ToastKind.Info)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = Fener.Core.Loc.Resolve(text); // [POLISH] sunucudan anahtar olarak gelen metin bu istemcinin dilinde
            var t = new Toast { text = text, kind = kind, time = Time.unscaledTime };
            s_Recent.Add(t);
            if (s_Recent.Count > 12) s_Recent.RemoveAt(0);
            Invoke(OnToast, t);
        }

        // ---------------------------------------------------------------- dükkân / değiştirici
        /// <summary>Yerel oyuncu dükkân panosuyla etkileşti → UI dükkân panelini açsın.</summary>
        public static event Action<Shop> OnShopOpenRequested;
        /// <summary>Satın alma sonucu (yükseltme, başarılı mı, Türkçe mesaj). Sadece satın almayı isteyen istemcide.</summary>
        public static event Action<UpgradeType, bool, string> OnPurchaseResult;
        /// <summary>Değiştirici önerileri/oyları değişti.</summary>
        public static event Action OnModifierVoteChanged;
        /// <summary>Gece için değiştirici uygulandı (None = sıfırlandı). Görsel agent yağmur/sis için dinleyebilir.</summary>
        public static event Action<ModifierType> OnModifierApplied;

        // ---------------------------------------------------------------- dünya olayları (görsel/ses kancaları)
        public static event Action<Breakdown> OnBreakdownStarted;
        public static event Action<Breakdown> OnBreakdownRepaired;
        /// <summary>Gemi kontrol noktasına yaklaşıyor (kornayı çaldı).</summary>
        public static event Action<Ship> OnShipApproaching;
        /// <summary>Gemi selamladı (gemi, bonus akçe).</summary>
        public static event Action<Ship, int> OnShipSaluted;
        /// <summary>Gemi kayalara çarptı.</summary>
        public static event Action<Ship> OnShipCrashed;
        /// <summary>Teslim Sandığına eşya kondu (konum, akçe).</summary>
        public static event Action<Vector3, int> OnDelivered;
        /// <summary>Dev dalga uyarısı (köpüğün çıktığı ufuk noktası, dalganın ilerleme yönü, çarpmaya kalan sn).</summary>
        public static event Action<Vector3, Vector3, float> OnRogueWaveWarning;
        /// <summary>Dev dalga kıyıya çarptı (çarpma merkezi, yön).</summary>
        public static event Action<Vector3, Vector3> OnRogueWaveHit;
        /// <summary>Yerel oyuncu denize düştü ("Deniz çok soğuk!").</summary>
        public static event Action OnColdWater;
        /// <summary>Başarı açıldı (id, Türkçe başlık, açılan şapka indeksi; -1 = şapka yok).</summary>
        public static event Action<string, string, int> OnAchievementUnlocked;
        /// <summary>Fener yandı/söndü (tüm istemcilerde).</summary>
        public static event Action<bool> OnLampChanged;
        /// <summary>Gece kotası doldu.</summary>
        public static event Action OnQuotaReached;
        /// <summary>Gece yarısı oldu (hortlak +1).</summary>
        public static event Action OnMidnight;
        // [POLISH] İlk gece rehberi kancaları (her istemcide)
        /// <summary>Biri yakıt ağzına dökmeye başladı.</summary>
        public static event Action OnFuelPoured;
        /// <summary>Bir el feneri açıldı/kapandı (fener, açık mı).</summary>
        public static event Action<Fener.Items.Lantern, bool> OnLanternToggled;
        /// <summary>Bir hortlak ışıkta dondu.</summary>
        public static event Action<Component> OnWraithFrozen;
        /// <summary>Yerel oyuncu bir eşyayı kaldırdı.</summary>
        public static event Action<Fener.Items.Grabbable> OnLocalGrabbed;

        internal static void RaiseShopOpen(Shop s) => Invoke(OnShopOpenRequested, s);
        internal static void RaisePurchaseResult(UpgradeType u, bool ok, string msg) { try { OnPurchaseResult?.Invoke(u, ok, msg); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseModifierVoteChanged() { try { OnModifierVoteChanged?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseModifierApplied(ModifierType m) => Invoke(OnModifierApplied, m);
        internal static void RaiseBreakdownStarted(Breakdown b) => Invoke(OnBreakdownStarted, b);
        internal static void RaiseBreakdownRepaired(Breakdown b) => Invoke(OnBreakdownRepaired, b);
        internal static void RaiseShipApproaching(Ship s) => Invoke(OnShipApproaching, s);
        internal static void RaiseShipSaluted(Ship s, int bonus) { try { OnShipSaluted?.Invoke(s, bonus); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseShipCrashed(Ship s) => Invoke(OnShipCrashed, s);
        internal static void RaiseDelivered(Vector3 p, int v) { try { OnDelivered?.Invoke(p, v); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseRogueWaveWarning(Vector3 o, Vector3 d, float s) { try { OnRogueWaveWarning?.Invoke(o, d, s); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseRogueWaveHit(Vector3 o, Vector3 d) { try { OnRogueWaveHit?.Invoke(o, d); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseColdWater() { try { OnColdWater?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseAchievement(string id, string title, int hat) { try { OnAchievementUnlocked?.Invoke(id, title, hat); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseLampChanged(bool on) => Invoke(OnLampChanged, on);
        internal static void RaiseQuotaReached() { try { OnQuotaReached?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        internal static void RaiseMidnight() { try { OnMidnight?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        public static void RaiseFuelPoured() { try { OnFuelPoured?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        public static void RaiseLanternToggled(Fener.Items.Lantern l, bool on) { try { OnLanternToggled?.Invoke(l, on); } catch (Exception e) { Debug.LogException(e); } }
        public static void RaiseWraithFrozen(Component w) { try { OnWraithFrozen?.Invoke(w); } catch (Exception e) { Debug.LogException(e); } }
        public static void RaiseLocalGrabbed(Fener.Items.Grabbable g) { try { OnLocalGrabbed?.Invoke(g); } catch (Exception e) { Debug.LogException(e); } }

        static void Invoke<T>(Action<T> a, T v)
        {
            if (a == null) return;
            try { a(v); } catch (Exception e) { Debug.LogException(e); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Recent.Clear();
            OnToast = null; OnShopOpenRequested = null; OnPurchaseResult = null; OnModifierVoteChanged = null; OnModifierApplied = null;
            OnBreakdownStarted = null; OnBreakdownRepaired = null; OnShipApproaching = null; OnShipSaluted = null; OnShipCrashed = null;
            OnDelivered = null; OnRogueWaveWarning = null; OnRogueWaveHit = null; OnColdWater = null; OnAchievementUnlocked = null;
            OnLampChanged = null; OnQuotaReached = null; OnMidnight = null;
            OnFuelPoured = null; OnLanternToggled = null; OnWraithFrozen = null; OnLocalGrabbed = null;
        }
    }
}
