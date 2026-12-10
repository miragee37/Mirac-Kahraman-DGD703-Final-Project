// QA: "-mute" komut satırı argümanı oyunun bütün sesini kapatır (tools/run-2p-test.ps1 otomatik testlerde kullanır,
// böylece arka planda koşan testlerin sesi kullanıcıya gelmez). Sesler yine çalınır (testler etkilenmez), sadece duyulmaz.
using UnityEngine;

namespace Fener.Core
{
    public static class MuteArg
    {
        public static bool IsMuted { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-mute") { IsMuted = true; break; }
            if (!IsMuted) return;
            AudioListener.volume = 0f;
            // Ayarlar/ses yöneticisi sonradan AudioListener.volume yazarsa diye her sahne yüklemesinde tekrar sıfırla.
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => AudioListener.volume = 0f;
            var go = new GameObject("[MuteArg]");
            Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<MuteKeeper>();
        }

        sealed class MuteKeeper : MonoBehaviour
        {
            void LateUpdate() { if (AudioListener.volume != 0f) AudioListener.volume = 0f; }
        }
    }
}
