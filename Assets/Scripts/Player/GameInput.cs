// Merkezi oyuncu girdisi (yeni Input System, Keyboard.current / Mouse.current). InputBlocker açıkken oyun girdileri sıfır döner.
// Tüm oyuncu bileşenleri girdiyi buradan okur; UI Esc/Tab'ı kendi okur.
using Fener.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.Player
{
    public static class GameInput
    {
        /// <summary>Fare pikseli başına derece (hassasiyet 1.0'da).</summary>
        public const float MouseDegreesPerPixel = 0.09f;

        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static bool Blocked => InputBlocker.IsBlocked;
        /// <summary>[İFADE ÇARKI] Çark açıkken (orta tuş basılı) bakış, sol/sağ tık ve tekerlek oyuna gitmez; hareket sürer.</summary>
        public static bool EmoteWheelOpen;
        /// <summary>[İDDİA] Mancınık iddia fişi açıkken 1/2/3 alet yuvasına gitmez (fiş okur).</summary>
        public static bool SlotKeysTaken;
        static bool MouseTaken => Blocked || EmoteWheelOpen;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { EmoteWheelOpen = false; SlotKeysTaken = false; }

        static bool Held(Key k) { var kb = K; return !Blocked && kb != null && kb[k].isPressed; }
        static bool Pressed(Key k) { var kb = K; return !Blocked && kb != null && kb[k].wasPressedThisFrame; }
        static bool Released(Key k) { var kb = K; return kb != null && kb[k].wasReleasedThisFrame; }

        /// <summary>WASD (x: sağ/sol, y: ileri/geri), normalize.</summary>
        public static Vector2 Move
        {
            get
            {
                if (Blocked || K == null) return Vector2.zero;
                var kb = K;
                float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        /// <summary>Bu kare fare bakış değişimi (derece, hassasiyet uygulanmış).</summary>
        public static Vector2 LookDelta
        {
            get
            {
                if (MouseTaken || M == null || !Application.isFocused) return Vector2.zero;
                Vector2 d = M.delta.ReadValue() * (MouseDegreesPerPixel * GameSettings.MouseSensitivity);
                if (GameSettings.InvertY) d.y = -d.y;
                return d;
            }
        }

        public static bool SprintHeld => Held(Key.LeftShift) || Held(Key.RightShift);
        public static bool JumpPressed => Pressed(Key.Space);
        public static bool JumpHeld => Held(Key.Space);
        public static bool CrouchHeld => Held(Key.LeftCtrl) || Held(Key.RightCtrl);
        public static bool InteractPressed => Pressed(Key.E);
        public static bool InteractHeld => Held(Key.E);
        public static bool InteractReleased => Released(Key.E);
        public static bool LanternPressed => Pressed(Key.F);
        /// <summary>[LEFTOVERS] Eldeki aleti fırlat (G basılı tut → şarj, bırak → fırlat).</summary>
        public static bool ThrowToolHeld => Held(Key.G);
        public static bool ThrowToolReleased => Released(Key.G);
        public static bool PingPressed => Pressed(Key.Q);
        public static bool EmoteWavePressed => Pressed(Key.Z);
        public static bool EmotePointPressed => Pressed(Key.X);
        public static bool EmoteDancePressed => Pressed(Key.C);
        public static bool Slot1Pressed => !SlotKeysTaken && Pressed(Key.Digit1);
        public static bool Slot2Pressed => !SlotKeysTaken && Pressed(Key.Digit2);
        public static bool Slot3Pressed => !SlotKeysTaken && Pressed(Key.Digit3);
        public static bool Slot4Pressed => !SlotKeysTaken && Pressed(Key.Digit4); // [CEP] 5 yuva
        public static bool Slot5Pressed => !SlotKeysTaken && Pressed(Key.Digit5);

        /// <summary>Bas-konuş (V). Arayüz açıkken de çalışır (pause menüsünde konuşabilmek için).</summary>
        public static bool PushToTalkHeld { get { var kb = K; return kb != null && kb.vKey.isPressed && Application.isFocused; } }

        public static bool PrimaryPressed { get { var m = M; return !MouseTaken && m != null && m.leftButton.wasPressedThisFrame; } }
        public static bool PrimaryHeld { get { var m = M; return !MouseTaken && m != null && m.leftButton.isPressed; } }
        public static bool PrimaryReleased { get { var m = M; return m != null && m.leftButton.wasReleasedThisFrame; } }
        public static bool SecondaryPressed { get { var m = M; return !MouseTaken && m != null && m.rightButton.wasPressedThisFrame; } }
        public static bool SecondaryHeld { get { var m = M; return !MouseTaken && m != null && m.rightButton.isPressed; } }

        /// <summary>[İFADE ÇARKI] Orta tuş (tekerlek tıkı) basılı / bırakıldı. Ham değer (çark kendi kapısını denetler).</summary>
        public static bool WheelButtonPressed { get { var m = M; return !Blocked && m != null && m.middleButton.wasPressedThisFrame; } }
        public static bool WheelButtonHeld { get { var m = M; return m != null && m.middleButton.isPressed; } }
        /// <summary>Ham fare hareketi (piksel), çark seçimi için.</summary>
        public static Vector2 RawMouseDelta { get { var m = M; return m != null && Application.isFocused ? m.delta.ReadValue() : Vector2.zero; } }

        /// <summary>Fare tekerleği: +1 yukarı, -1 aşağı, 0 yok.</summary>
        public static int ScrollStep
        {
            get
            {
                var m = M; if (MouseTaken || m == null) return 0;
                float y = m.scroll.ReadValue().y;
                return y > 0.01f ? 1 : (y < -0.01f ? -1 : 0);
            }
        }
    }
}
