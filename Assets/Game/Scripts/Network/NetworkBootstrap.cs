// Her sahneye (MainMenu, Island) konan küçük başlatıcı: NetworkManager yoksa "NetworkRoot" prefab'ını oluşturur.
// Böylece menüye dönüldüğünde ikinci bir NetworkManager oluşmaz. Island sahnesinde editör testi için otomatik "tek başına" başlatabilir.
using System.Collections;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Network
{
    [DefaultExecutionOrder(-1000)]
    public class NetworkBootstrap : MonoBehaviour
    {
        [Tooltip("NetworkManager + UnityTransport + ConnectionManager içeren prefab (Prefabs/Network/NetworkRoot)")]
        [SerializeField] GameObject networkRootPrefab;
        [Tooltip("Bu sahne doğrudan açıldıysa ve bağlantı yoksa otomatik tek başına oyun başlat (Island sahnesinde editör testi için)")]
        [SerializeField] bool autoStartSoloIfOffline = false;
        [Tooltip("Otomatik başlatma sadece editörde mi çalışsın?")]
        [SerializeField] bool autoStartOnlyInEditor = true;

        void Awake()
        {
            if (NetworkManager.Singleton == null && ConnectionManager.Instance == null)
            {
                if (networkRootPrefab == null) { Debug.LogError("[FENER] NetworkBootstrap: networkRootPrefab atanmamış."); return; }
                var go = Instantiate(networkRootPrefab);
                go.name = networkRootPrefab.name;
            }
        }

        IEnumerator Start()
        {
            if (!autoStartSoloIfOffline) yield break;
            if (autoStartOnlyInEditor && !Application.isEditor) yield break;
            if (FenerUtil.HasArg("-autohost") || FenerUtil.HasArg("-autojoin") || FenerUtil.HasArg("-autosolo")) yield break;
            yield return null;
            yield return null;
            var cm = ConnectionManager.Instance;
            var nm = NetworkManager.Singleton;
            if (cm != null && nm != null && !nm.IsListening && !nm.ShutdownInProgress && cm.State == ConnectionState.Offline)
            {
                Debug.Log("[FENER] Sahne doğrudan açıldı → tek başına oyun başlatılıyor (editör testi).");
                cm.StartSolo(false);
            }
        }
    }
}
