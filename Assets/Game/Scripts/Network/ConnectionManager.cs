// Bağlantı yöneticisi: Relay davet kodu (Multiplayer Services Session), IP ile host/katıl, tek başına oyun, ana menüye dönüş.
// NetworkManager ile aynı GameObject'te durur (DontDestroyOnLoad). Bağlantı onayı (en fazla 4), oyuncu objesi doğurma, at (kick), komut satırı.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fener.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Network
{
    public enum ConnectionState { Offline, Connecting, Host, Client, Solo, Disconnecting }
    public enum ConnectionMode { None, Relay, IP, Solo }

    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NetworkManager))]
    public class ConnectionManager : MonoBehaviour
    {
        public static ConnectionManager Instance { get; private set; }

        /// <summary>Ana menü açıldığında gösterilecek mesaj (ör. "Host oyunu kapattı"). Menü okuyup ConsumeMenuMessage() ile temizler.</summary>
        public static string PendingMenuMessage;
        public static string ConsumeMenuMessage() { var m = PendingMenuMessage; PendingMenuMessage = null; return m; }

        /// <summary>Gameplay oyuncu doğum noktasını belirleyebilir (sunucuda). null ise SpawnPoints/Players altındaki noktalar kullanılır.</summary>
        public static Func<ulong, Pose> SpawnPoseProvider;

        [Header("Sahneler")]
        [Tooltip("Host olunca NGO sahne yönetimiyle yüklenecek oyun sahnesi")]
        [SerializeField] string gameSceneName = "Island";
        [Tooltip("Bağlantı kopunca / çıkınca dönülecek menü sahnesi")]
        [SerializeField] string menuSceneName = "MainMenu";

        [Header("Ağ")]
        [Tooltip("IP ile host/katıl varsayılan portu")]
        [SerializeField] ushort defaultPort = 7777;
        [Tooltip("En fazla oyuncu (host dahil)")]
        [Range(1, 8)] [SerializeField] int maxPlayers = 4;
        [Tooltip("Protokol sürümü: farklı sürümlü istemciler reddedilir")]
        [SerializeField] int protocolVersion = 1;
        [Tooltip("IP ile bağlanırken zaman aşımı (sn)")]
        [SerializeField] float ipConnectTimeout = 12f;
        [Tooltip("Oyuncu prefab'ı (NetworkObject). Boşsa NetworkConfig.PlayerPrefab kullanılır. NGO'nun otomatik doğurması kapalıdır; sahne yüklenince bu bileşen doğurur.")]
        [SerializeField] NetworkObject playerPrefab;

        [Header("Diğer")]
        [Tooltip("Oyunun denge ayarları (GameBalance.asset). Atanırsa GameBalance.Current olur.")]
        [SerializeField] GameBalance balance;
        [Tooltip("Komut satırı argümanlarını işle: -autohost, -autojoin <ip>, -autosolo, -autojoincode <kod>, -nickname <ad>, -port <n>")]
        [SerializeField] bool processCommandLine = true;
        [Tooltip("Ayrıntılı ağ günlüğü")]
        [SerializeField] bool verboseLog = true;

        // ---------------------------------------------------------------- durum
        public ConnectionState State { get; private set; } = ConnectionState.Offline;
        public ConnectionMode Mode { get; private set; } = ConnectionMode.None;
        public bool IsSolo => Mode == ConnectionMode.Solo;
        public bool IsBusy => State == ConnectionState.Connecting || State == ConnectionState.Disconnecting;
        public bool IsInGame => State == ConnectionState.Host || State == ConnectionState.Client || State == ConnectionState.Solo;
        /// <summary>Relay davet kodu (yalnızca Relay host/istemci).</summary>
        public string JoinCode { get; private set; }
        public string LastStatus { get; private set; } = "";
        public string GameSceneName => gameSceneName;
        public string MenuSceneName => menuSceneName;
        public ushort DefaultPort => defaultPort;
        public int MaxPlayers => IsSolo ? 1 : maxPlayers;
        public NetworkManager Net => m_Net;

        /// <summary>Türkçe durum metni (UI'da gösterilir).</summary>
        public event Action<string> OnStatus;
        public event Action<ConnectionState> OnStateChanged;
        public event Action<string> OnJoinCode;
        /// <summary>SUNUCUDA: istemci bağlandı (onaylandı).</summary>
        public event Action<ulong> OnServerClientConnected;
        /// <summary>SUNUCUDA: istemci ayrıldı. (clientId, takma ad)</summary>
        public event Action<ulong, string> OnServerClientDisconnected;
        /// <summary>SUNUCUDA: oyuncu objesi doğuruldu.</summary>
        public event Action<ulong, NetworkObject> OnServerPlayerSpawned;

        NetworkManager m_Net;
        ISession m_Session;
        readonly Dictionary<ulong, ConnectionPayload> m_Payloads = new Dictionary<ulong, ConnectionPayload>();
        readonly Dictionary<ulong, float> m_ConnectTime = new Dictionary<ulong, float>();
        bool m_UserLeaving;
        bool m_WasConnected;
        bool m_SceneCallbacksHooked;
        Coroutine m_TimeoutRoutine;
        int m_SpawnRoundRobin;

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[FENER] İkinci ConnectionManager bulundu; devre dışı bırakılıyor. (NetworkBootstrap prefab yaklaşımını kullanın.)");
                enabled = false;
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            if (balance != null) GameBalance.Current = balance;
            Layers.ApplyCollisionMatrix();

            m_Net = GetComponent<NetworkManager>();
            if (GetComponent<UnityTransport>() == null) gameObject.AddComponent<UnityTransport>();
            if (m_Net.NetworkConfig.NetworkTransport == null) m_Net.NetworkConfig.NetworkTransport = GetComponent<UnityTransport>();
            // [POLISH] Kopan (süreci ölen) istemci sunucuda 30 sn değil ~10 sn sonra düşsün.
            var utp = GetComponent<UnityTransport>();
            if (utp != null) utp.DisconnectTimeoutMS = 10000;
            if (GetComponent<Fener.Voice.VoiceNetwork>() == null) gameObject.AddComponent<Fener.Voice.VoiceNetwork>();

            m_Net.NetworkConfig.ConnectionApproval = true;
            m_Net.NetworkConfig.EnableSceneManagement = true;
            m_Net.NetworkConfig.AutoSpawnPlayerPrefabClientSide = false;
            if (m_Net.ConnectionApprovalCallback == null) m_Net.ConnectionApprovalCallback = ApprovalCheck;

            m_Net.OnServerStarted += HandleServerStarted;
            m_Net.OnClientConnectedCallback += HandleClientConnected;
            m_Net.OnClientDisconnectCallback += HandleClientDisconnect;
            m_Net.OnClientStopped += HandleClientStopped;
            m_Net.OnServerStopped += HandleServerStopped;
            m_Net.OnTransportFailure += HandleTransportFailure;

            var nick = FenerUtil.GetArg("-nickname");
            if (!string.IsNullOrWhiteSpace(nick)) LocalProfile.SessionNicknameOverride = nick;
        }

        IEnumerator Start()
        {
            if (!processCommandLine || !enabled) yield break;
            yield return new WaitForSecondsRealtime(0.5f);
            ushort port = defaultPort;
            var portArg = FenerUtil.GetArg("-port");
            if (!string.IsNullOrEmpty(portArg) && ushort.TryParse(portArg, out var pp)) port = pp;

            if (FenerUtil.HasArg("-autohostrelay"))
            {
                // [QA] Relay testi: davet kodunu loga ve (-joincodefile <yol>) dosyaya yazar; run-2p-test.ps1 -Relay istemciye verir.
                Log("Komut satırı: -autohostrelay");
                var task = StartHostRelay();
                while (!task.IsCompleted) yield return null;
                string code = task.Status == TaskStatus.RanToCompletion ? task.Result : null;
                Debug.Log("[FENER][Net] JOINCODE=" + (string.IsNullOrEmpty(code) ? "YOK (" + LastStatus + ")" : code));
                string file = FenerUtil.GetArg("-joincodefile");
                if (!string.IsNullOrWhiteSpace(file))
                {
                    try { System.IO.File.WriteAllText(file, string.IsNullOrEmpty(code) ? "FAIL " + LastStatus : code); }
                    catch (Exception e) { Debug.LogWarning("[FENER] joincodefile yazılamadı: " + e.Message); }
                }
            }
            else if (FenerUtil.HasArg("-autohost")) { Log("Komut satırı: -autohost"); StartHostIP(port); }
            else if (FenerUtil.HasArg("-autosolo")) { Log("Komut satırı: -autosolo"); StartSolo(); }
            else if (FenerUtil.HasArg("-autojoin"))
            {
                string ip = FenerUtil.GetArg("-autojoin");
                if (string.IsNullOrWhiteSpace(ip) || ip.StartsWith("-")) ip = "127.0.0.1";
                Log("Komut satırı: -autojoin " + ip);
                JoinByIP(ip, port);
            }
            else if (FenerUtil.HasArg("-autojoincode"))
            {
                _ = JoinByCode(FenerUtil.GetArg("-autojoincode"));
            }
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (m_Net != null)
            {
                m_Net.OnServerStarted -= HandleServerStarted;
                m_Net.OnClientConnectedCallback -= HandleClientConnected;
                m_Net.OnClientDisconnectCallback -= HandleClientDisconnect;
                m_Net.OnClientStopped -= HandleClientStopped;
                m_Net.OnServerStopped -= HandleServerStopped;
                m_Net.OnTransportFailure -= HandleTransportFailure;
                if (m_Net.ConnectionApprovalCallback == (Action<NetworkManager.ConnectionApprovalRequest, NetworkManager.ConnectionApprovalResponse>)ApprovalCheck)
                    m_Net.ConnectionApprovalCallback = null;
            }
        }

        void Update()
        {
            // Yedek: senkronizasyonu tamamlandığı halde oyuncusu doğmamış istemciler (olay kaçırılırsa).
            if (m_Net == null || !m_Net.IsServer || !m_Net.IsListening) return;
            if (Time.frameCount % 30 != 0) return;
            if (!IsGameSceneActive()) return;
            foreach (var id in m_Net.ConnectedClientsIds)
            {
                if (m_ConnectTime.TryGetValue(id, out float t) && Time.unscaledTime - t > 20f)
                    EnsurePlayerSpawned(id);
            }
        }

        // ---------------------------------------------------------------- genel API
        /// <summary>Relay ile oda kurar ve davet kodunu döndürür (başarısızsa null). UI: await veya _ = ile çağırın.</summary>
        public async Task<string> StartHostRelay()
        {
            if (!CanStart()) return null;
            SetState(ConnectionState.Connecting); Mode = ConnectionMode.Relay; m_UserLeaving = false; m_WasConnected = false;
            Status(Loc.T("net.connectingServices"));
            if (!await EnsureServicesAsync()) { ResetToOffline(); return null; }
            try
            {
                Status(Loc.T("net.creatingRoom"));
                PrepareNetworkManager();
                var options = new SessionOptions { MaxPlayers = maxPlayers, IsPrivate = true, Name = "Fener_" + UnityEngine.Random.Range(1000, 9999) }.WithRelayNetwork();
                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                m_Session = session;
                JoinCode = session.Code;
                OnJoinCode?.Invoke(JoinCode);
                Status(Loc.F("net.roomReady", JoinCode));
                if (!m_Net.IsListening) { Status(Loc.T("net.hostFailed")); await LeaveSessionSafe(); ResetToOffline(); return null; }
                SetState(ConnectionState.Host);
                m_WasConnected = true;
                LoadGameScene();
                return JoinCode;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FENER] Relay host hatası: " + e);
                Status(MapServiceError(e, true));
                await LeaveSessionSafe();
                if (m_Net.IsListening) m_Net.Shutdown();
                ResetToOffline();
                return null;
            }
        }

        /// <summary>Davet kodu ile katılır. Başarılıysa true.</summary>
        public async Task<bool> JoinByCode(string code)
        {
            if (!CanStart()) return false;
            code = (code ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
            if (code.Length < 4 || code.Length > 12) { Status(Loc.T("net.codeInvalid")); return false; }
            SetState(ConnectionState.Connecting); Mode = ConnectionMode.Relay; m_UserLeaving = false; m_WasConnected = false;
            Status(Loc.T("net.connectingServices"));
            if (!await EnsureServicesAsync()) { ResetToOffline(); return false; }
            try
            {
                Status(Loc.T("net.connecting"));
                PrepareNetworkManager();
                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                m_Session = session;
                JoinCode = session.Code;
                if (!m_Net.IsListening)
                {
                    Status(MapDisconnectReason(m_Net.DisconnectReason, false));
                    await LeaveSessionSafe(); ResetToOffline(); return false;
                }
                SetState(ConnectionState.Client);
                Status(Loc.T("net.connected"));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FENER] Kodla katılma hatası: " + e);
                string reason = m_Net != null ? m_Net.DisconnectReason : null;
                Status(!string.IsNullOrEmpty(reason) ? MapDisconnectReason(reason, false) : MapServiceError(e, false));
                await LeaveSessionSafe();
                if (m_Net.IsListening) m_Net.Shutdown();
                ResetToOffline();
                return false;
            }
        }

        /// <summary>IP ile host olur (port varsayılan 7777) ve oyun sahnesini yükler.</summary>
        public bool StartHostIP(ushort port = 0)
        {
            if (!CanStart()) return false;
            if (port == 0) port = defaultPort;
            Mode = ConnectionMode.IP; m_UserLeaving = false; m_WasConnected = false;
            SetState(ConnectionState.Connecting);
            Status(Loc.F("net.startingServer", port));
            PrepareNetworkManager();
            Transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            bool ok = false;
            try { ok = m_Net.StartHost(); } catch (Exception e) { Debug.LogWarning("[FENER] StartHost: " + e.Message); }
            if (!ok) { Status(Loc.F("net.portBusy", port)); SafeShutdown(); ResetToOffline(); return false; }
            SetState(ConnectionState.Host);
            m_WasConnected = true;
            string ip = GetLocalIPv4();
            Status(Loc.F("net.hostIP", ip, port));
            LoadGameScene();
            return true;
        }

        /// <summary>IP ile katılır ("localhost" kabul edilir).</summary>
        public bool JoinByIP(string ip, ushort port = 0)
        {
            if (!CanStart()) return false;
            if (port == 0) port = defaultPort;
            ip = (ip ?? "").Trim();
            if (ip.Length == 0 || ip.Equals("localhost", StringComparison.OrdinalIgnoreCase)) ip = "127.0.0.1";
            if (!TryResolveIPv4(ip, out string resolved)) { Status(Loc.T("net.badIP")); return false; }
            Mode = ConnectionMode.IP; m_UserLeaving = false; m_WasConnected = false;
            SetState(ConnectionState.Connecting);
            Status(Loc.F("net.connectingTo", resolved, port));
            PrepareNetworkManager();
            Transport.SetConnectionData(resolved, port);
            bool ok = false;
            try { ok = m_Net.StartClient(); } catch (Exception e) { Debug.LogWarning("[FENER] StartClient: " + e.Message); }
            if (!ok) { Status(Loc.T("net.connectFailed")); SafeShutdown(); ResetToOffline(); return false; }
            if (m_TimeoutRoutine != null) StopCoroutine(m_TimeoutRoutine);
            m_TimeoutRoutine = StartCoroutine(ConnectTimeout(resolved, port));
            return true;
        }

        /// <summary>Tek başına oyun: host gibi çalışır ama yalnızca yerel (127.0.0.1) dinler, kimse katılamaz.</summary>
        public bool StartSolo(bool loadGameScene = true)
        {
            if (!CanStart()) return false;
            Mode = ConnectionMode.Solo; m_UserLeaving = false; m_WasConnected = false;
            SetState(ConnectionState.Connecting);
            Status(Loc.T("net.startingSolo"));
            PrepareNetworkManager();
            // Rastgele yüksek port: aynı makinede başka bir host ile çakışmasın.
            ushort port = (ushort)UnityEngine.Random.Range(20000, 60000);
            Transport.SetConnectionData("127.0.0.1", port, "127.0.0.1");
            bool ok = false;
            try { ok = m_Net.StartHost(); } catch (Exception e) { Debug.LogWarning("[FENER] StartHost(solo): " + e.Message); }
            if (!ok) { Status(Loc.T("net.soloFailed")); SafeShutdown(); ResetToOffline(); return false; }
            SetState(ConnectionState.Solo);
            m_WasConnected = true;
            if (loadGameScene && !IsGameSceneActive()) LoadGameScene();
            return true;
        }

        /// <summary>Bağlantıyı kapatır ve ana menüye döner. message: menüde gösterilecek metin (isteğe bağlı).</summary>
        public void LeaveToMenu(string message = null)
        {
            if (!string.IsNullOrEmpty(message)) PendingMenuMessage = message;
            StartCoroutine(LeaveRoutine(true));
        }

        /// <summary>Bağlantıyı kapatır (sahne değiştirmez).</summary>
        public void Shutdown() => StartCoroutine(LeaveRoutine(false));

        /// <summary>HOST: oyuncuyu atar.</summary>
        public bool Kick(ulong clientId)
        {
            if (m_Net == null || !m_Net.IsServer) return false;
            if (clientId == NetworkManager.ServerClientId) return false;
            if (!m_Net.ConnectedClients.ContainsKey(clientId)) return false;
            m_Net.DisconnectClient(clientId, Loc.Pack("net.kicked"));
            return true;
        }

        /// <summary>SUNUCUDA: istemcinin bağlanırken gönderdiği bilgi (yoksa null).</summary>
        public ConnectionPayload GetPayload(ulong clientId) => m_Payloads.TryGetValue(clientId, out var p) ? p : null;

        /// <summary>Bağlı oyuncu sayısı (sunucuda kesin; istemcide doğmuş oyuncu sayısı).</summary>
        public int PlayerCount
        {
            get
            {
                if (m_Net == null || !m_Net.IsListening) return 0;
                if (m_Net.IsServer) return m_Net.ConnectedClientsIds.Count;
                return Mathf.Max(1, Fener.Player.PlayerController.All.Count);
            }
        }

        public void CopyJoinCodeToClipboard()
        {
            if (!string.IsNullOrEmpty(JoinCode)) GUIUtility.systemCopyBuffer = JoinCode;
        }

        /// <summary>SUNUCUDA: oyuncu objesi yoksa doğurur (idempotent).</summary>
        public void EnsurePlayerSpawned(ulong clientId)
        {
            if (m_Net == null || !m_Net.IsServer || !m_Net.IsListening) return;
            if (!m_Net.ConnectedClients.TryGetValue(clientId, out var client)) return;
            if (client.PlayerObject != null) return;
            var prefab = playerPrefab;
            if (prefab == null && m_Net.NetworkConfig.PlayerPrefab != null) prefab = m_Net.NetworkConfig.PlayerPrefab.GetComponent<NetworkObject>();
            if (prefab == null) { Debug.LogError("[FENER] Oyuncu prefab'ı atanmamış (ConnectionManager.playerPrefab)."); return; }
            Pose pose = SpawnPoseProvider != null ? SpawnPoseProvider(clientId) : DefaultSpawnPose(clientId);
            var no = Instantiate(prefab, pose.position, pose.rotation);
            no.SpawnAsPlayerObject(clientId, true);
            Log($"Oyuncu doğdu: {clientId} @ {pose.position}");
            // [BUILDER FIX] Sahip-otoriter NetworkTransform: uzak istemcinin kendi oyuncusu (0,0,0)'da (denizde) başlıyordu
            // (NGO istemcide prefab'ı orijinde örnekler, sahip ilk durumu sunucudan almaz). Sahibe doğum noktasına ışınlanma gönder.
            if (clientId != NetworkManager.ServerClientId) StartCoroutine(EnsureSpawnPose(clientId, no, pose));
            OnServerPlayerSpawned?.Invoke(clientId, no);
        }

        // [BUILDER FIX] bkz. EnsurePlayerSpawned
        IEnumerator EnsureSpawnPose(ulong clientId, NetworkObject no, Pose pose)
        {
            for (int i = 0; i < 4; i++)
            {
                if (no == null || !no.IsSpawned) yield break;
                var pc = no.GetComponent<Fener.Player.PlayerController>();
                if (pc == null) yield break;
                if (i == 0 || Vector3.Distance(pc.transform.position, pose.position) > 3f) pc.TeleportServer(pose.position, pose.rotation);
                else yield break;
                yield return new WaitForSecondsRealtime(i == 0 ? 1.0f : 1.5f);
            }
        }

        // ---------------------------------------------------------------- iç işler
        UnityTransport Transport
        {
            get
            {
                var t = m_Net.NetworkConfig.NetworkTransport as UnityTransport;
                if (t == null) { t = GetComponent<UnityTransport>(); m_Net.NetworkConfig.NetworkTransport = t; }
                return t;
            }
        }

        bool CanStart()
        {
            if (m_Net == null) { Status(Loc.T("net.noNetManager")); return false; }
            if (IsBusy) { Status(Loc.T("net.busy")); return false; }
            if (m_Net.IsListening || m_Net.ShutdownInProgress) { Status(Loc.T("net.alreadyInGame")); return false; }
            return true;
        }

        void PrepareNetworkManager()
        {
            m_Payloads.Clear();
            m_ConnectTime.Clear();
            JoinCode = null;
            m_SceneCallbacksHooked = false;
            m_Net.NetworkConfig.ConnectionApproval = true;
            m_Net.NetworkConfig.EnableSceneManagement = true;
            m_Net.NetworkConfig.AutoSpawnPlayerPrefabClientSide = false;
            m_Net.NetworkConfig.ConnectionData = ConnectionPayload.FromLocalProfile(protocolVersion).ToBytes();
            if (m_Net.ConnectionApprovalCallback == null) m_Net.ConnectionApprovalCallback = ApprovalCheck;
        }

        void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Pending = false;
            var payload = ConnectionPayload.FromBytes(request.Payload);
            bool isHostSelf = request.ClientNetworkId == NetworkManager.ServerClientId;
            int limit = MaxPlayers;
            int count = m_Payloads.Count;
            if (!isHostSelf && count >= limit)
            {
                response.Approved = false;
                response.Reason = IsSolo ? Loc.Pack("net.soloOnly") : Loc.Pack("net.full", count, limit);
                return;
            }
            if (payload == null || payload.protocol != protocolVersion)
            {
                response.Approved = false;
                response.Reason = Loc.Pack("net.version");
                return;
            }
            m_Payloads[request.ClientNetworkId] = payload;
            m_ConnectTime[request.ClientNetworkId] = Time.unscaledTime;
            response.Approved = true;
        }

        void HandleServerStarted()
        {
            HookSceneCallbacks();
            if (IsGameSceneActive()) StartCoroutine(SpawnNextFrame(NetworkManager.ServerClientId));
        }

        void HookSceneCallbacks()
        {
            if (m_SceneCallbacksHooked || m_Net.SceneManager == null) return;
            m_SceneCallbacksHooked = true;
            m_Net.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
            m_Net.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
            m_Net.SceneManager.OnSynchronizeComplete -= HandleSynchronizeComplete;
            m_Net.SceneManager.OnSynchronizeComplete += HandleSynchronizeComplete;
        }

        IEnumerator SpawnNextFrame(ulong clientId)
        {
            yield return null;
            EnsurePlayerSpawned(clientId);
        }

        void HandleLoadEventCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (!m_Net.IsServer) return;
            if (sceneName != gameSceneName) return;
            Status(IsSolo ? "" : (JoinCode != null ? Loc.F("net.inviteCode", JoinCode) : Loc.T("net.islandReady")));
            foreach (var id in completed) EnsurePlayerSpawned(id);
        }

        void HandleSynchronizeComplete(ulong clientId)
        {
            if (!m_Net.IsServer) return;
            if (IsGameSceneActive()) EnsurePlayerSpawned(clientId);
        }

        void HandleClientConnected(ulong clientId)
        {
            if (m_Net.IsServer)
            {
                if (clientId != NetworkManager.ServerClientId)
                {
                    var p = GetPayload(clientId);
                    Log($"İstemci bağlandı: {clientId} ({p?.nickname})");
                }
                OnServerClientConnected?.Invoke(clientId);
                return;
            }
            if (clientId == m_Net.LocalClientId)
            {
                m_WasConnected = true;
                if (m_TimeoutRoutine != null) { StopCoroutine(m_TimeoutRoutine); m_TimeoutRoutine = null; }
                SetState(ConnectionState.Client);
                Status(Loc.T("net.connected"));
            }
        }

        void HandleClientDisconnect(ulong clientId)
        {
            if (m_Net.IsServer)
            {
                if (clientId == NetworkManager.ServerClientId) return;
                string nick = GetPayload(clientId)?.nickname ?? Loc.F("net.playerN", clientId);
                m_Payloads.Remove(clientId);
                m_ConnectTime.Remove(clientId);
                Log($"İstemci ayrıldı: {clientId} ({nick})");
                OnServerClientDisconnected?.Invoke(clientId, nick);
                return;
            }
            // İstemci tarafı: kendi bağlantımız koptu (veya reddedildik). Asıl temizlik HandleClientStopped'da.
            if (clientId == m_Net.LocalClientId || !m_Net.IsConnectedClient)
            {
                string reason = m_Net.DisconnectReason;
                if (!m_UserLeaving) Status(MapDisconnectReason(reason, m_WasConnected));
            }
        }

        void HandleClientStopped(bool wasHost)
        {
            if (wasHost) return; // host için HandleServerStopped
            OnNetworkStopped(false);
        }

        void HandleServerStopped(bool wasHost) => OnNetworkStopped(true);

        void OnNetworkStopped(bool wasServer)
        {
            if (m_TimeoutRoutine != null) { StopCoroutine(m_TimeoutRoutine); m_TimeoutRoutine = null; }
            m_Payloads.Clear();
            m_ConnectTime.Clear();
            m_SceneCallbacksHooked = false;
            if (m_UserLeaving || State == ConnectionState.Disconnecting) return; // LeaveRoutine halleder
            // Beklenmeyen kopuş
            string msg = MapDisconnectReason(m_Net.DisconnectReason, m_WasConnected);
            if (wasServer) msg = Loc.T("net.serverClosed");
            bool wasInGame = m_WasConnected;
            Status(msg);
            _ = LeaveSessionSafe();
            ResetToOffline();
            if (wasInGame)
            {
                PendingMenuMessage = msg;
                LoadMenuScene();
            }
        }

        void HandleTransportFailure()
        {
            Status(Loc.T("net.transportFail"));
        }

        IEnumerator ConnectTimeout(string ip, ushort port)
        {
            float t = 0f;
            while (t < ipConnectTimeout)
            {
                if (m_Net.IsConnectedClient) { m_TimeoutRoutine = null; yield break; }
                if (!m_Net.IsListening && !m_Net.ShutdownInProgress) { m_TimeoutRoutine = null; yield break; }
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            m_TimeoutRoutine = null;
            if (!m_Net.IsConnectedClient)
            {
                m_UserLeaving = true;
                SafeShutdown();
                Status(Loc.F("net.noResponse", ip, port));
                ResetToOffline();
            }
        }

        IEnumerator LeaveRoutine(bool toMenu)
        {
            if (State == ConnectionState.Disconnecting) yield break;
            m_UserLeaving = true;
            SetState(ConnectionState.Disconnecting);
            if (m_Session != null)
            {
                var task = LeaveSessionSafe();
                float t0 = Time.unscaledTime;
                while (!task.IsCompleted && Time.unscaledTime - t0 < 5f) yield return null;
            }
            SafeShutdown();
            float t1 = Time.unscaledTime;
            while (m_Net != null && (m_Net.IsListening || m_Net.ShutdownInProgress) && Time.unscaledTime - t1 < 5f) yield return null;
            ResetToOffline();
            InputBlocker.Clear();
            if (toMenu) LoadMenuScene();
        }

        void SafeShutdown()
        {
            try { if (m_Net != null && (m_Net.IsListening || m_Net.IsServer || m_Net.IsClient) && !m_Net.ShutdownInProgress) m_Net.Shutdown(); }
            catch (Exception e) { Debug.LogWarning("[FENER] Shutdown: " + e.Message); }
        }

        async Task LeaveSessionSafe()
        {
            var s = m_Session;
            m_Session = null;
            if (s == null) return;
            try { await s.LeaveAsync(); } catch (Exception e) { Log("Session ayrılma: " + e.Message); }
        }

        void ResetToOffline()
        {
            Mode = ConnectionMode.None;
            JoinCode = null;
            m_WasConnected = false;
            SetState(ConnectionState.Offline);
            m_UserLeaving = false;
        }

        void LoadGameScene()
        {
            if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                Status(Loc.F("net.sceneMissing", gameSceneName));
                Debug.LogError($"[FENER] '{gameSceneName}' sahnesi Build Settings'e eklenmemiş.");
                return;
            }
            Status(Mode == ConnectionMode.Relay && JoinCode != null ? Loc.F("net.loadingCode", JoinCode) : Loc.T("net.loading"));
            HookSceneCallbacks();
            var res = m_Net.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
            if (res != SceneEventProgressStatus.Started) Debug.LogWarning("[FENER] Sahne yükleme başlamadı: " + res);
        }

        void LoadMenuScene()
        {
            if (string.IsNullOrEmpty(menuSceneName)) return;
            if (SceneManager.GetActiveScene().name == menuSceneName) return;
            if (!Application.CanStreamedLevelBeLoaded(menuSceneName)) { Debug.LogWarning($"[FENER] '{menuSceneName}' sahnesi Build Settings'te yok."); return; }
            if (m_MenuLoadPending) return;
            // [BLOK1] 0xC0000005 (URP ScriptableRenderContext.Submit) önlemi: sahne değişmeden önce kameraları/RT'leri kapat, bir kare bekle.
            if (isActiveAndEnabled) { m_MenuLoadPending = true; StartCoroutine(SafeMenuLoad()); }
            else { QuiesceRendering(); SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single); }
        }

        bool m_MenuLoadPending;

        IEnumerator SafeMenuLoad()
        {
            try { QuiesceRendering(); } catch (Exception e) { Debug.LogWarning("[FENER] Kamera kapatma: " + e.Message); }
            yield return new WaitForEndOfFrame();
            yield return null;
            m_MenuLoadPending = false;
            if (SceneManager.GetActiveScene().name != menuSceneName) SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
            Debug.Log("[FENER] Ana menüye güvenli dönüş (kameralar/RT kapatıldı, 1 kare beklendi).");
        }

        /// <summary>[BLOK1] Tüm kameraları kapatır, hedef RenderTexture'ları ayırır ve bırakır; UI'daki RT referanslarını temizler.</summary>
        static void QuiesceRendering()
        {
            var rts = new HashSet<RenderTexture>();
            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam == null) continue;
                if (cam.targetTexture != null) { rts.Add(cam.targetTexture); cam.targetTexture = null; }
                cam.enabled = false;
            }
            foreach (var ri in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ri != null && ri.texture is RenderTexture rt) { rts.Add(rt); ri.texture = null; }
            foreach (var rt in rts) if (rt != null && rt.IsCreated()) rt.Release();
        }

        bool IsGameSceneActive()
        {
            var s = SceneManager.GetActiveScene();
            if (s.name == gameSceneName) return true;
            // Editörde başka adla test sahnesi: menü değilse oyun sahnesi say.
            return s.name != menuSceneName && Application.isEditor;
        }

        Pose DefaultSpawnPose(ulong clientId)
        {
            var points = new List<Transform>();
            var root = GameObject.Find("SpawnPoints/Players");
            if (root != null) foreach (Transform c in root.transform) points.Add(c);
            if (points.Count == 0)
            {
                try { foreach (var go in GameObject.FindGameObjectsWithTag("Respawn")) points.Add(go.transform); } catch { }
            }
            if (points.Count == 0) return new Pose(new Vector3(0f, 2f, 0f) + Vector3.right * (m_SpawnRoundRobin++ % 4), Quaternion.identity);
            // [QA FIX] Dolu noktaya (orada duran oyuncunun içine) doğurma: sıradaki boş noktayı seç.
            Transform p = null;
            for (int k = 0; k < points.Count; k++)
            {
                var cand = points[(m_SpawnRoundRobin + k) % points.Count];
                if (!Physics.CheckSphere(cand.position + Vector3.up * 0.9f, 0.65f, 1 << Layers.Player, QueryTriggerInteraction.Ignore)) { p = cand; m_SpawnRoundRobin += k; break; }
            }
            if (p == null) p = points[m_SpawnRoundRobin % points.Count];
            m_SpawnRoundRobin++;
            return new Pose(p.position + Vector3.up * 0.1f, Quaternion.Euler(0f, p.eulerAngles.y, 0f));
        }

        async Task<bool> EnsureServicesAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    var options = new InitializationOptions();
                    // Aynı bilgisayarda iki kopya test edilebilsin diye süreç başına ayrı anonim profil.
                    options.SetProfile("fener" + (System.Diagnostics.Process.GetCurrentProcess().Id % 100000));
                    await UnityServices.InitializeAsync(options);
                }
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                if (MultiplayerService.Instance == null) throw new Exception("MultiplayerService yok");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FENER] Unity Services başlatılamadı: " + e);
                Status(ServicesSetupHint(e) ?? Loc.T("net.offline"));
                return false;
            }
        }

        /// <summary>[QA] Relay/Lobby/Kimlik servisleri panelde açılmamışsa kullanıcıya ne yapacağını söyleyen Türkçe metin (yoksa null).</summary>
        static string ServicesSetupHint(Exception e)
        {
            string m = (e != null ? e.ToString() : "").ToLowerInvariant();
            if (m.Contains("not enabled") || m.Contains("is not enabled") || m.Contains("service is disabled") || m.Contains("project not found") || m.Contains("projectid")
                || m.Contains("cloud project") || m.Contains("environment") && m.Contains("not found"))
                return Loc.T("net.servicesDisabled");
            if (m.Contains("authentication") && (m.Contains("forbidden") || m.Contains("403") || m.Contains("401")))
                return Loc.T("net.authDenied");
            if (m.Contains("forbidden") || m.Contains("403"))
                return Loc.T("net.forbidden");
            if (m.Contains("no internet") || m.Contains("cannot resolve") || m.Contains("name or service not known") || m.Contains("network is unreachable"))
                return Loc.T("net.offline");
            return null;
        }

        static string MapServiceError(Exception e, bool hosting)
        {
            var hint = ServicesSetupHint(e);
            if (hint != null) return hint;
            if (e is SessionException se)
            {
                switch (se.Error)
                {
                    case SessionError.SessionNotFound:
                    case SessionError.InvalidParameter:
                    case SessionError.InvalidSessionIdentifier:
                    case SessionError.SessionDeleted:
                        return Loc.T("net.codeInvalid");
                    case SessionError.Forbidden:
                    case SessionError.NotAuthorized:
                        return hosting ? Loc.T("net.offline") : Loc.T("net.cantJoinRoom");
                    case SessionError.RateLimitExceeded:
                        return Loc.T("net.rateLimit");
                    case SessionError.NetworkManagerStartFailed:
                    case SessionError.NetworkSetupFailed:
                        return hosting ? Loc.T("net.hostFailed") : Loc.T("net.hostUnreachable");
                }
                return hosting ? Loc.T("net.roomFailed") : Loc.T("net.joinFailed");
            }
            if (e is RequestFailedException) return hosting ? Loc.T("net.offline") : Loc.T("net.codeInvalid");
            return hosting ? Loc.T("net.roomFailed") : Loc.T("net.joinFailed");
        }

        static string MapDisconnectReason(string reason, bool wasConnected)
        {
            if (!string.IsNullOrEmpty(reason))
            {
                string r = reason.ToLowerInvariant();
                if (Loc.IsPacked(reason)) return Loc.Resolve(reason);
                if (r.Contains("disconnected by server")) return Loc.T("net.kicked");
                if (r.Contains("timed out") || r.Contains("timeout")) return wasConnected ? Loc.T("net.timeout") : Loc.T("net.timeoutJoin");
                // Bizim Türkçe sebeplerimiz (oyun dolu, sürüm, kick) doğrudan gösterilir.
                bool ascii = true; foreach (char c in reason) if (c > 127) { ascii = false; break; }
                if (!ascii || reason.StartsWith("Oyun") || reason.StartsWith("Host") || reason.StartsWith("Bu ")) return Loc.Name(reason);
                return wasConnected ? Loc.T("net.lost") : Loc.T("net.connectFailed");
            }
            return wasConnected ? Loc.T("net.hostQuit") : Loc.T("net.noServer");
        }

        static bool TryResolveIPv4(string host, out string ip)
        {
            ip = null;
            if (System.Net.IPAddress.TryParse(host, out var addr))
            {
                if (addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) { ip = addr.ToString(); return true; }
                return false;
            }
            try
            {
                foreach (var a in System.Net.Dns.GetHostAddresses(host))
                    if (a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) { ip = a.ToString(); return true; }
            }
            catch { }
            return false;
        }

        /// <summary>Bu bilgisayarın yerel ağ IPv4 adresi (bulunamazsa 127.0.0.1).</summary>
        public static string GetLocalIPv4()
        {
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        if (ua.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) return ua.Address.ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }

        void SetState(ConnectionState s)
        {
            if (State == s) return;
            State = s;
            OnStateChanged?.Invoke(s);
        }

        void Status(string s)
        {
            LastStatus = s ?? "";
            if (!string.IsNullOrEmpty(s)) Log("Durum: " + s);
            OnStatus?.Invoke(LastStatus);
        }

        void Log(string s) { if (verboseLog) Debug.Log("[FENER][Net] " + s); }
    }
}
