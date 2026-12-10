// [POLISH] Fotoğraf modu → [LEFTOVERS] ÖZÇEKİM: P ile ön kamera açılır (karakterin ~1.6 m önünde, hafif alttan, sana ve arkandaki
// sahneye bakar; fare biraz döndürür), arayüz gizlenir, karakter yerinde durur ama Z/X/C mimikleri çalışır, diğerleri kadraja girebilir.
// LMB ya da tekrar P: deklanşör (beyaz flaş + ses) → %USERPROFILE%\Pictures\Beacon Keepers\BeaconKeepers_yyyyMMdd_HHmmss_fff.png.
// Esc: çık (mola menüsü açılmaz). Hayaletken / yerel oyuncu yokken (menü) eski düz ekran görüntüsü alınır.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Fener.UI
{
    public class PhotoMode : MonoBehaviour
    {
        static PhotoMode s_Instance;
        Image m_Flash;
        Text m_Hint;
        float m_FlashA;
        bool m_Busy;

        // özçekim durumu
        static bool s_Selfie;
        static int s_EscFrame = -10;
        Camera m_Cam;
        PlayerController m_Player;
        float m_Yaw, m_Pitch;
        // fare tekerleği yakınlaştırma: hedef mesafe + yumuşatılmış mesafe (m)
        float m_Dist = 1.6f, m_DistSmooth = 1.6f;
        const float MinDist = 0.6f, MaxDist = 6f;
        readonly List<Canvas> m_Hidden = new List<Canvas>();
        readonly List<Renderer> m_Shown = new List<Renderer>();

        /// <summary>Özçekim açık (PlayerInventory LMB'yi yutmasın, hareket kilitli).</summary>
        public static bool SelfieActive => s_Selfie;
        /// <summary>Bu kare Esc özçekimden çıkış içindi (mola menüsü açılmasın).</summary>
        public static bool ConsumedEscapeThisFrame => s_Selfie || s_EscFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (s_Instance != null || Application.isBatchMode) return;
            var go = new GameObject("PhotoMode");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<PhotoMode>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Selfie = false; s_EscFrame = -10; }

        void Awake()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 32000;
            var fl = new GameObject("Flash", typeof(RectTransform), typeof(Image));
            fl.transform.SetParent(transform, false);
            var rt = (RectTransform)fl.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            m_Flash = fl.GetComponent<Image>(); m_Flash.color = new Color(1f, 1f, 1f, 0f); m_Flash.raycastTarget = false;
            fl.SetActive(false);
        }

        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Beacon Keepers");
        public const string FilePrefix = "BeaconKeepers_";

        void Update()
        {
            if (m_FlashA > 0f)
            {
                m_FlashA = Mathf.MoveTowards(m_FlashA, 0f, Time.unscaledDeltaTime * 3.2f);
                m_Flash.color = new Color(1f, 1f, 1f, m_FlashA * 0.8f);
                if (m_FlashA <= 0f) m_Flash.gameObject.SetActive(false);
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (s_Selfie)
            {
                if (m_Player == null || !m_Player.IsSpawned || m_Player.IsGhost || (m_Player.Ragdoll != null && m_Player.Ragdoll.IsDown)) { ExitSelfie(); return; }
                if (kb.escapeKey.wasPressedThisFrame) { s_EscFrame = Time.frameCount; ExitSelfie(); return; }
                var ms = Mouse.current;
                if (!m_Busy && (kb.pKey.wasPressedThisFrame || (ms != null && ms.leftButton.wasPressedThisFrame))) { StartCoroutine(Capture()); return; }
                if (ms != null && Application.isFocused)
                {
                    Vector2 d = ms.delta.ReadValue() * 0.08f;
                    m_Yaw = Mathf.Clamp(m_Yaw + d.x, -45f, 45f);
                    m_Pitch = Mathf.Clamp(m_Pitch - d.y, -12f, 18f);
                    // tekerlek: yukarı = yaklaş, aşağı = uzaklaş (Windows'ta tık başına ~120)
                    float scroll = ms.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > 0.01f)
                        m_Dist = Mathf.Clamp(m_Dist * Mathf.Pow(0.88f, Mathf.Sign(scroll) * Mathf.Max(1f, Mathf.Abs(scroll) / 120f)), MinDist, MaxDist);
                }
                m_DistSmooth = Mathf.Lerp(m_DistSmooth, m_Dist, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                return;
            }
            if (m_Busy || !kb.pKey.wasPressedThisFrame) return;
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (sel != null && sel.GetComponent<InputField>() != null && sel.GetComponent<InputField>().isFocused) return;
            if (InputBlocker.IsBlocked) return;
            var lp = PlayerController.Local;
            if (lp != null && lp.IsSpawned && !lp.IsGhost) EnterSelfie(lp);
            else StartCoroutine(Capture());
        }

        void LateUpdate()
        {
            if (!s_Selfie || m_Cam == null || m_Player == null) return;
            HideAllOtherCanvases(m_Hidden); // [B05-4] sonradan açılan ipucu/slot/kart tuvalleri de gizli kalsın
            // karakterin önünde (gövde yönü), hafif alttan; fare ile sınırlı yörünge
            Transform p = m_Player.transform;
            Vector3 head = p.position + Vector3.up * 1.45f;
            Quaternion orbit = Quaternion.Euler(-6f + m_Pitch, p.eulerAngles.y + 180f + m_Yaw, 0f);
            Vector3 want = head - orbit * Vector3.forward * m_DistSmooth;
            want.y = Mathf.Max(want.y, p.position.y + 1.05f);
            // duvara gömülmesin
            Vector3 d = want - head;
            if (Physics.SphereCast(head, 0.18f, d.normalized, out var hit, d.magnitude, Layers.CameraObstacleMask, QueryTriggerInteraction.Ignore))
                want = head + d.normalized * Mathf.Max(0.45f, hit.distance - 0.05f);
            m_Cam.transform.position = want;
            var emo = m_Player.GetComponent<Fener.Player.PlayerEmotes>(); if (emo != null) emo.SetSelfieTargetOwner(want); // [B05-6] kafa kameraya
            m_Cam.transform.rotation = Quaternion.LookRotation((head + Vector3.up * 0.05f) - want, Vector3.up);
        }

        void EnterSelfie(PlayerController lp)
        {
            var ec = lp.GetComponent<EmoteCamera>(); if (ec != null) ec.CancelNow(); // [İFADE KAMERASI] gövde gizleme durumu karışmasın
            m_Player = lp; s_Selfie = true; m_Yaw = 0f; m_Pitch = 0f; m_Dist = m_DistSmooth = 1.6f;
            lp.MovementLocked = true;
            var src = lp.Look != null ? lp.Look.Camera : Camera.main;
            if (m_Cam == null)
            {
                var go = new GameObject("SelfieCam");
                DontDestroyOnLoad(go);
                m_Cam = go.AddComponent<Camera>();
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            m_Cam.gameObject.SetActive(true);
            m_Cam.fieldOfView = 62f; m_Cam.nearClipPlane = 0.05f; m_Cam.farClipPlane = src != null ? src.farClipPlane : 1000f;
            m_Cam.allowHDR = true; m_Cam.depth = (src != null ? src.depth : 0f) + 5f;
            if (src != null) { m_Cam.clearFlags = src.clearFlags; m_Cam.backgroundColor = src.backgroundColor; m_Cam.cullingMask = src.cullingMask; src.enabled = false; }
            // birinci şahıs için gizlenen kendi gövdesi görünsün
            m_Shown.Clear();
            foreach (var r in lp.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; m_Shown.Add(r); }
            // arayüzü gizle (kendi flaş/ipucu tuvalimiz hariç)
            m_Hidden.Clear();
            HideAllOtherCanvases(m_Hidden);
            ShowHint(true);
            Sfx.PlayUI("ui_click");
            LateUpdate();
        }

        /// <summary>[B05-4] Kendi (flaş/ipucu) tuvalimiz dışındaki tüm etkin tuvalleri (iç içe olanlar dahil) kapatır, listeye ekler.</summary>
        void HideAllOtherCanvases(List<Canvas> into)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.enabled && !c.transform.IsChildOf(transform)) { c.enabled = false; if (!into.Contains(c)) into.Add(c); }
        }

        void ExitSelfie()
        {
            s_Selfie = false;
            if (m_Cam != null) m_Cam.gameObject.SetActive(false);
            if (m_Player != null)
            {
                var emo = m_Player.GetComponent<Fener.Player.PlayerEmotes>(); if (emo != null) emo.SetSelfieTargetOwner(null);
                m_Player.MovementLocked = false;
                var src = m_Player.Look != null ? m_Player.Look.Camera : null;
                if (src != null && m_Player.IsOwner) src.enabled = true;
            }
            foreach (var r in m_Shown) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            m_Shown.Clear();
            foreach (var c in m_Hidden) if (c != null) c.enabled = true;
            m_Hidden.Clear();
            ShowHint(false);
            m_Player = null;
        }

        void ShowHint(bool on)
        {
            if (m_Hint == null)
            {
                var go = new GameObject("SelfieHint", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 26f); rt.sizeDelta = new Vector2(900f, 30f);
                m_Hint = go.GetComponent<Text>();
                m_Hint.font = Font.CreateDynamicFontFromOSFont("Arial", 18); m_Hint.fontSize = 18; m_Hint.alignment = TextAnchor.MiddleCenter;
                m_Hint.color = new Color(1f, 0.96f, 0.86f, 0.85f); m_Hint.raycastTarget = false;
                var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.7f);
            }
            m_Hint.text = Loc.T("photo.selfieHint2"); // [B05-4] tekerlek ipucu
            m_Hint.gameObject.SetActive(on);
        }

        IEnumerator Capture()
        {
            m_Busy = true;
            var hidden = new List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.isRootCanvas && c.gameObject != gameObject) { c.enabled = false; hidden.Add(c); }
            bool hintWas = m_Hint != null && m_Hint.gameObject.activeSelf;
            if (m_Hint != null) m_Hint.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            string path = null; bool ok = false;
            try
            {
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(Folder);
                path = Path.Combine(Folder, FilePrefix +DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png"); // ms: aynı saniyede iki çekim üst üste yazmasın
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Destroy(tex);
                ok = true;
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Fotoğraf kaydedilemedi: " + e.Message); }
            foreach (var c in hidden) if (c != null) c.enabled = true;
            if (m_Hint != null && hintWas && s_Selfie) m_Hint.gameObject.SetActive(true);
            if (ok)
            {
                Sfx.PlayUI("photo_shutter");
                m_Flash.gameObject.SetActive(true); m_FlashA = 1f;
                if (!s_Selfie) GameplayEvents.RaiseToast(Loc.T("photo.saved"), ToastKind.Good);
                Debug.Log("[FENER] Fotoğraf: " + path);
            }
            else GameplayEvents.RaiseToast(Loc.T("photo.failed"), ToastKind.Warning);
            yield return new WaitForSecondsRealtime(0.4f);
            m_Busy = false;
        }
    }
}
