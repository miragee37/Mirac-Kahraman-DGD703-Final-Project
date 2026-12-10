// [POLISH] Hafif yerelleştirme (paketsiz): Loc.T("anahtar") → seçili dildeki metin. Tablolar LocTable.cs'te (tr + en).
// Dil PlayerPrefs "fener.lang" (0 = Türkçe, 1 = English); ilk açılışta sistem dili Türkçe ise Türkçe, değilse İngilizce.
// Komut satırı: -lang tr | -lang en (kaydedilmez). Değişince Loc.OnChanged → açık Text'ler (UIFont) kendini yeniler.
//
// Ağ: sunucudan istemcilere giden metinler (bildirim, bağlantı reddi) Loc.Pack(key, args...) ile anahtar olarak gider,
// her istemci Loc.Resolve ile KENDİ dilinde biçimler. Argüman Loc.K("anahtar") ise o da istemcide çevrilir.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Fener.Core
{
    public enum GameLanguage : byte { Turkish = 0, English = 1 }

    public static partial class Loc
    {
        public const string PrefKey = "fener.lang";
        const char PackMark = '\u0001', ArgSep = '\u0002', KeyMark = '\u0003';

        static bool s_Init;
        static GameLanguage s_Lang = GameLanguage.Turkish;
        static readonly Dictionary<string, string[]> s_Table = new Dictionary<string, string[]>(1024);
        static Dictionary<string, KeyValuePair<string, bool>> s_Reverse;
        public static readonly CultureInfo TR = new CultureInfo("tr-TR");
        public static readonly CultureInfo EN = new CultureInfo("en-US");

        /// <summary>Dil değişti (UI metinleri yenilensin).</summary>
        public static event Action OnChanged;

        static Loc() { Fill(); }

        static void A(string key, string tr, string en) { s_Table[key] = new[] { tr, en }; }

        static void EnsureInit()
        {
            if (s_Init) return;
            s_Init = true;
            try
            {
                string arg = FenerUtil.GetArg("-lang");
                if (!string.IsNullOrEmpty(arg)) { s_Lang = arg.ToLowerInvariant().StartsWith("tr") ? GameLanguage.Turkish : GameLanguage.English; return; }
                int v = PlayerPrefs.GetInt(PrefKey, -1);
                if (v == 0 || v == 1) s_Lang = (GameLanguage)v;
                else s_Lang = Application.systemLanguage == SystemLanguage.Turkish ? GameLanguage.Turkish : GameLanguage.English;
            }
            catch { s_Lang = GameLanguage.Turkish; }
        }

        public static GameLanguage Language
        {
            get { EnsureInit(); return s_Lang; }
            set => Set(value, true);
        }

        /// <summary>Dili değiştirir. save=false: kaydetmeden (önizleme/test).</summary>
        public static void Set(GameLanguage lang, bool save = true)
        {
            EnsureInit();
            if (save) { try { PlayerPrefs.SetInt(PrefKey, (int)lang); PlayerPrefs.Save(); } catch { } }
            if (s_Lang == lang) return;
            s_Lang = lang;
            try { OnChanged?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        public static bool IsTurkish => Language == GameLanguage.Turkish;
        public static CultureInfo Culture => IsTurkish ? TR : EN;

        public static bool Has(string key) => key != null && s_Table.ContainsKey(key);

        /// <summary>Anahtarın seçili dildeki metni (yoksa anahtarın kendisi).</summary>
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (!s_Table.TryGetValue(key, out var v)) return key;
            int i = (int)Language;
            return !string.IsNullOrEmpty(v[i]) ? v[i] : v[0];
        }

        /// <summary>Belirli dildeki metin.</summary>
        public static string T(string key, GameLanguage lang)
        {
            if (string.IsNullOrEmpty(key) || !s_Table.TryGetValue(key, out var v)) return key ?? "";
            return !string.IsNullOrEmpty(v[(int)lang]) ? v[(int)lang] : v[0];
        }

        public static string F(string key, params object[] args) => Format(T(key), args);

        /// <summary>string.Format + çoğul eki: "{1|vote|votes}" → args[1] 1 ise "vote", değilse "votes" (EN metinleri için).</summary>
        public static string Format(string fmt, params object[] args)
        {
            if (string.IsNullOrEmpty(fmt)) return fmt ?? "";
            if (fmt.IndexOf('|') >= 0) fmt = s_Plural.Replace(fmt, m =>
            {
                int i = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                bool one = args != null && i < args.Length && IsOne(args[i]);
                return (one ? m.Groups[2].Value : m.Groups[3].Value).Replace("{", "{{").Replace("}", "}}");
            });
            try { return string.Format(Culture, fmt, args); } catch (FormatException) { return fmt; }
        }

        static readonly System.Text.RegularExpressions.Regex s_Plural = new System.Text.RegularExpressions.Regex(@"\{(\d+)\|([^|{}]*)\|([^|{}]*)\}");

        static bool IsOne(object a)
        {
            switch (a)
            {
                case null: return false;
                case int i: return i == 1;
                case long l: return l == 1;
                case float f: return Mathf.Approximately(f, 1f);
                case double d: return Math.Abs(d - 1d) < 1e-6;
                case string s: return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Abs(v - 1d) < 1e-6
                                    : double.TryParse(s, NumberStyles.Float, Culture, out v) && Math.Abs(v - 1d) < 1e-6;
                default:
                    try { return Math.Abs(Convert.ToDouble(a, CultureInfo.InvariantCulture) - 1d) < 1e-6; } catch { return false; }
            }
        }

        /// <summary>Çok satırlı metin ('\n' ile ayrılmış) → satırlar.</summary>
        public static string[] Lines(string key) => T(key).Split('\n');

        /// <summary>Dile uygun büyük harf (Türkçede i → İ, İngilizcede i → I).</summary>
        public static string Upper(string s) => string.IsNullOrEmpty(s) ? "" : s.ToUpper(Culture);
        public static string Lower(string s) => string.IsNullOrEmpty(s) ? "" : s.ToLower(Culture);

        // ------------------------------------------------------------------ ağ üzerinden anahtar
        /// <summary>İstemcide çevrilecek argüman (ör. değiştirici adı).</summary>
        public static string K(string key) => KeyMark + key;

        /// <summary>Ağ üzerinden gönderilecek dil bağımsız metin: istemci Resolve ile kendi dilinde biçimler.</summary>
        public static string Pack(string key, params object[] args)
        {
            var sb = new System.Text.StringBuilder(64);
            sb.Append(PackMark).Append(key);
            if (args != null)
                foreach (var a in args)
                {
                    sb.Append(ArgSep);
                    if (a is float f) sb.Append(f.ToString("0.#", CultureInfo.InvariantCulture));
                    else sb.Append(Convert.ToString(a, CultureInfo.InvariantCulture)?.Replace(ArgSep, ' '));
                }
            return sb.ToString();
        }

        public static bool IsPacked(string s) => !string.IsNullOrEmpty(s) && s[0] == PackMark;

        /// <summary>Paketlenmiş metni yerel dilde biçimler; düz metni aynen (ya da tabloda varsa çevirisini) döndürür.</summary>
        public static string Resolve(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            if (s[0] == KeyMark) return T(s.Substring(1));
            if (s[0] != PackMark) return Translate(s) ?? s;
            var parts = s.Substring(1).Split(ArgSep);
            if (parts.Length == 1) return T(parts[0]);
            var args = new object[parts.Length - 1];
            for (int i = 1; i < parts.Length; i++)
            {
                string a = parts[i];
                if (a.Length > 0 && a[0] == KeyMark) args[i - 1] = T(a.Substring(1));
                else if (int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) args[i - 1] = n;
                else args[i - 1] = a;
            }
            return F(parts[0], args);
        }

        // ------------------------------------------------------------------ ters arama
        /// <summary>Tablodaki herhangi bir dildeki (büyük harfli hali dahil) tam metni seçili dile çevirir; bulunamazsa null.
        /// Prefab'a gömülü metinler ve sahnede serileştirilmiş adlar (eşya, yer adı) için.</summary>
        public static string Translate(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (s_Reverse == null) BuildReverse();
            if (!s_Reverse.TryGetValue(text, out var hit)) return null;
            string t = T(hit.Key);
            return hit.Value ? Upper(t) : t;
        }

        /// <summary>Translate; bulunamazsa metnin kendisi.</summary>
        public static string Name(string text) => Translate(text) ?? text ?? "";

        static void BuildReverse()
        {
            var r = new Dictionary<string, KeyValuePair<string, bool>>(s_Table.Count * 4);
            foreach (var kv in s_Table)
            {
                // Biçim yer tutuculu ya da çok satırlı metinler ters aramaya girmez.
                for (int l = 0; l < 2; l++)
                {
                    string v = kv.Value[l];
                    if (string.IsNullOrEmpty(v) || v.IndexOf('{') >= 0) continue;
                    if (!r.ContainsKey(v)) r[v] = new KeyValuePair<string, bool>(kv.Key, false);
                    string up = v.ToUpper(l == 0 ? TR : EN);
                    if (up != v && !r.ContainsKey(up)) r[up] = new KeyValuePair<string, bool>(kv.Key, true);
                }
            }
            s_Reverse = r;
        }

        /// <summary>Tablodaki tüm anahtarlar (test/denetim).</summary>
        public static IEnumerable<string> Keys => s_Table.Keys;
    }
}
