// Sesli sohbet ağ katmanı: NGO CustomMessagingManager adlandırılmış mesajlar (UnreliableSequenced).
// İstemci → sunucu "FenerVoiceUp"; sunucu konuşanın yakınındaki diğer oyunculara "FenerVoiceDown" ile iletir (konuşana geri yollamaz).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Voice
{
    [DisallowMultipleComponent]
    public class VoiceNetwork : MonoBehaviour
    {
        public const string UpMessage = "FenerVoiceUp";
        public const string DownMessage = "FenerVoiceDown";
        const int MaxPayload = 480;

        public static VoiceNetwork Instance { get; private set; }
        /// <summary>Hata ayıklama: (konuşan clientId, bayt).</summary>
        public static event Action<ulong, int> OnFrameReceived;

        [Tooltip("Sunucu bu mesafeden (m) uzaktaki dinleyicilere hiç göndermez (bant genişliği). GameBalance.voiceMaxDistance + bu pay")]
        [SerializeField] float cullingSlack = 6f;

        NetworkManager m_Net;
        bool m_ServerRegistered, m_ClientRegistered;
        byte[] m_RecvBuffer = new byte[MaxPayload];
        readonly List<ulong> m_Targets = new List<ulong>();
        readonly Dictionary<ulong, VoicePlayback> m_PlaybackCache = new Dictionary<ulong, VoicePlayback>();

        public long BytesSent { get; private set; }
        public long BytesReceived { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { enabled = false; return; }
            Instance = this;
            m_Net = GetComponent<NetworkManager>();
            if (m_Net == null) m_Net = NetworkManager.Singleton;
        }

        void OnEnable()
        {
            if (m_Net == null) m_Net = NetworkManager.Singleton;
            if (m_Net == null) return;
            m_Net.OnServerStarted += Register;
            m_Net.OnClientStarted += Register;
            m_Net.OnServerStopped += HandleStopped;
            m_Net.OnClientStopped += HandleStopped;
        }

        void OnDisable()
        {
            if (m_Net == null) return;
            m_Net.OnServerStarted -= Register;
            m_Net.OnClientStarted -= Register;
            m_Net.OnServerStopped -= HandleStopped;
            m_Net.OnClientStopped -= HandleStopped;
            Unregister();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Register()
        {
            var cmm = m_Net != null ? m_Net.CustomMessagingManager : null;
            if (cmm == null) return;
            if (m_Net.IsServer && !m_ServerRegistered)
            {
                cmm.RegisterNamedMessageHandler(UpMessage, HandleUp);
                m_ServerRegistered = true;
            }
            if (m_Net.IsClient && !m_ClientRegistered && !m_Net.IsServer)
            {
                cmm.RegisterNamedMessageHandler(DownMessage, HandleDown);
                m_ClientRegistered = true;
            }
        }

        void HandleStopped(bool _) { Unregister(); m_PlaybackCache.Clear(); }

        void Unregister()
        {
            var cmm = m_Net != null ? m_Net.CustomMessagingManager : null;
            try
            {
                if (cmm != null)
                {
                    if (m_ServerRegistered) cmm.UnregisterNamedMessageHandler(UpMessage);
                    if (m_ClientRegistered) cmm.UnregisterNamedMessageHandler(DownMessage);
                }
            }
            catch { }
            m_ServerRegistered = m_ClientRegistered = false;
        }

        // ---------------------------------------------------------------- gönderim
        /// <summary>Yerel oyuncunun kodlanmış çerçevesini gönder (VoiceCapture çağırır).</summary>
        public static void SendLocalFrame(byte[] data, int count, ushort seq)
        {
            var inst = Instance;
            if (inst == null || inst.m_Net == null || !inst.m_Net.IsListening || count <= 0 || count > MaxPayload) return;
            var net = inst.m_Net;
            if (net.IsServer)
            {
                inst.Relay(net.LocalClientId, data, count, seq);
                return;
            }
            if (!net.IsConnectedClient) return;
            // Başka oyuncu yoksa gönderme
            if (PlayerController.All.Count <= 1) return;
            inst.Register();
            using (var w = new FastBufferWriter(count + 8, Allocator.Temp))
            {
                w.WriteValueSafe(seq);
                w.WriteValueSafe((ushort)count);
                w.WriteBytesSafe(data, count);
                try { net.CustomMessagingManager.SendNamedMessage(UpMessage, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced); inst.BytesSent += count + 8; }
                catch (Exception e) { Debug.LogWarning("[FENER] Ses gönderilemedi: " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- sunucu
        void HandleUp(ulong sender, FastBufferReader reader)
        {
            if (!m_Net.IsServer) return;
            if (!TryRead(reader, out ushort seq, out int count)) return;
            BytesReceived += count + 4;
            Relay(sender, m_RecvBuffer, count, seq);
        }

        void Relay(ulong speaker, byte[] data, int count, ushort seq)
        {
            var speakerPc = PlayerController.Get(speaker);
            if (speakerPc == null) return;
            float maxD = GameBalance.Current.voiceMaxDistance + cullingSlack;
            float maxSq = maxD * maxD;
            Vector3 sp = speakerPc.transform.position;

            m_Targets.Clear();
            bool deliverToHost = false;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc.OwnerClientId == speaker) continue;
                if ((pc.transform.position - sp).sqrMagnitude > maxSq) continue;
                if (pc.OwnerClientId == m_Net.LocalClientId) { deliverToHost = m_Net.IsHost; continue; }
                m_Targets.Add(pc.OwnerClientId);
            }

            if (deliverToHost) DeliverLocal(speaker, data, 0, count, seq);
            if (m_Targets.Count == 0) return;
            using (var w = new FastBufferWriter(count + 16, Allocator.Temp))
            {
                w.WriteValueSafe(speaker);
                w.WriteValueSafe(seq);
                w.WriteValueSafe((ushort)count);
                w.WriteBytesSafe(data, count);
                try { m_Net.CustomMessagingManager.SendNamedMessage(DownMessage, m_Targets, w, NetworkDelivery.UnreliableSequenced); BytesSent += (count + 16) * m_Targets.Count; }
                catch (Exception e) { Debug.LogWarning("[FENER] Ses iletilemedi: " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- istemci
        void HandleDown(ulong sender, FastBufferReader reader)
        {
            try
            {
                if (!reader.TryBeginRead(sizeof(ulong))) return;
                reader.ReadValueSafe(out ulong speaker);
                if (!TryRead(reader, out ushort seq, out int count)) return;
                BytesReceived += count + 12;
                if (speaker == m_Net.LocalClientId) return;
                DeliverLocal(speaker, m_RecvBuffer, 0, count, seq);
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Ses paketi okunamadı: " + e.Message); }
        }

        bool TryRead(FastBufferReader reader, out ushort seq, out int count)
        {
            seq = 0; count = 0;
            try
            {
                reader.ReadValueSafe(out seq);
                reader.ReadValueSafe(out ushort c);
                count = c;
                if (count <= 0 || count > MaxPayload) return false;
                if (reader.Length - reader.Position < count) return false;
                reader.ReadBytesSafe(ref m_RecvBuffer, count);
                return true;
            }
            catch { return false; }
        }

        void DeliverLocal(ulong speaker, byte[] data, int offset, int count, ushort seq)
        {
            // Kendi sesimiz hiçbir yoldan (sunucu yansıması dahil) yerelde çalınmaz
            if (m_Net != null && speaker == m_Net.LocalClientId) return;
            if (VoicePlayback.IsMuted(speaker)) return;
            if (!m_PlaybackCache.TryGetValue(speaker, out var pb) || pb == null)
            {
                var pc = PlayerController.Get(speaker);
                if (pc == null) return;
                pb = pc.GetComponentInChildren<VoicePlayback>(true);
                if (pb == null) return;
                m_PlaybackCache[speaker] = pb;
            }
            pb.PushEncoded(data, offset, count, seq);
            OnFrameReceived?.Invoke(speaker, count);
        }
    }
}
