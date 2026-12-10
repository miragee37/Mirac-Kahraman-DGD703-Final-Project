// Oynatma modu ağ duman testi (batchmode): geçici sahnede NetworkManager + oyuncu kurar, tek başına host başlatır,
// hareket/zemin, taşıma, fırlatma, hayalet/dirilme, el feneri ışığı, envanter ve ses tamponunu doğrular. Sonra editörden çıkar.
// Çalıştır: tools/unity-run.ps1 -Method Fener.EditorTools.NetSmokeTest.Run
using System;
using System.Collections.Generic;
using System.Reflection;
using Fener.Core;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Voice;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools
{
    [InitializeOnLoad]
    public static class NetSmokeTest
    {
        const string Key = "Fener.NetSmokeTest.Active";
        static int s_Step;
        static double s_StepStart;
        static readonly List<string> s_Fail = new List<string>();
        static PlayerController s_Player;
        static Grabbable s_Box;
        static Lantern s_Lantern;
        static Vector3 s_BoxStart;

        static NetSmokeTest()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Tick;
        }

        const string TempDir = "Assets/Game/Scripts/Editor/Core/_NetSmokeTemp";

        public static void Run()
        {
            SessionState.SetBool(Key, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NGO çalışma anında oluşturulan NetworkObject'leri desteklemez → geçici prefab varlıkları
            if (!AssetDatabase.IsValidFolder(TempDir)) AssetDatabase.CreateFolder("Assets/Game/Scripts/Editor/Core", "_NetSmokeTemp");
            SavePrefab(BuildPlayerTemplate(), "Player");
            SavePrefab(BuildBox(), "Box");
            SavePrefab(BuildLantern(), "Lantern");
            AssetDatabase.SaveAssets();
            Debug.Log("[FENER] NetSmokeTest: oynatma moduna giriliyor...");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode) { s_Step = 0; s_StepStart = EditorApplication.timeSinceStartup; }
        }

        static void Fail(string m) { s_Fail.Add(m); Debug.LogError("[FENER] NetSmokeTest HATA: " + m); }
        static double Elapsed => EditorApplication.timeSinceStartup - s_StepStart;
        static void Next() { s_Step++; s_StepStart = EditorApplication.timeSinceStartup; }

        static void Finish()
        {
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            bool ok = s_Fail.Count == 0;
            Debug.Log(ok ? "[FENER] NetSmokeTest OK" : $"[FENER] NetSmokeTest FAILED ({s_Fail.Count})");
            try { if (NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown(); } catch { }
            try { AssetDatabase.DeleteAsset(TempDir); } catch { }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying) { if (EditorApplication.timeSinceStartup - s_StepStart > 120) { Fail("Oynatma moduna girilemedi"); Finish(); } return; }
            try { Step(); }
            catch (Exception e) { Fail("İstisna: " + e); Finish(); }
        }

        static void Step()
        {
            switch (s_Step)
            {
                case 0: Setup(); Next(); break;
                case 1:
                    if (PlayerController.Local != null) { s_Player = PlayerController.Local; Debug.Log("[FENER] Oyuncu doğdu: " + s_Player.Nickname); Next(); }
                    else if (Elapsed > 10) { Fail("Yerel oyuncu doğmadı"); Finish(); }
                    break;
                case 2:
                    if (Elapsed < 1.5) break;
                    if (!s_Player.IsGrounded) Fail("Oyuncu zemine oturmadı. y=" + s_Player.transform.position.y);
                    if (s_Player.Look == null || s_Player.Look.Camera == null || !s_Player.Look.Camera.enabled) Fail("Sahip kamerası açık değil");
                    if (Cursor.lockState != CursorLockMode.Locked && Application.isFocused) Debug.Log("[FENER] (bilgi) imleç kilitli değil (odak yok olabilir)");
                    SpawnItems();
                    Next();
                    break;
                case 3:
                    if (Elapsed < 1.0) break;
                    s_BoxStart = s_Box.transform.position;
                    if (!s_Player.Carry.GrabServer(s_Box)) Fail("GrabServer başarısız (mesafe " + Vector3.Distance(s_Player.transform.position, s_Box.transform.position) + ")");
                    Next();
                    break;
                case 4:
                    if (Elapsed < 1.5) break;
                    if (s_Player.Carry.HeldItem != s_Box) Fail("Kutu tutulmuyor");
                    if (!s_Box.IsHeldBy(s_Player.OwnerClientId)) Fail("Holders listesinde oyuncu yok");
                    float rise = s_Box.transform.position.y - s_BoxStart.y;
                    Debug.Log($"[FENER] Tutulan kutu yükselmesi: {rise:F2} m, konum {s_Box.transform.position}");
                    if (rise < 0.4f) Fail("Kutu tutma hedefine kalkmadı (yükselme " + rise + ")");
                    s_BoxStart = s_Box.transform.position;
                    // Fırlat
                    s_Player.Carry.ReleaseServer(s_Player.transform.forward * 8f + Vector3.up * 2f);
                    Next();
                    break;
                case 5:
                    if (Elapsed < 0.6) break;
                    if (s_Player.Carry.IsCarrying) Fail("Fırlatma sonrası hâlâ tutuyor");
                    if (Vector3.Distance(s_Box.transform.position, s_BoxStart) < 1.5f) Fail("Kutu fırlamadı");
                    // Envanter + fener
                    if (!s_Player.Inventory.TryAddServer(s_Lantern)) Fail("Fener envantere eklenemedi");
                    Next();
                    break;
                case 6:
                    if (Elapsed < 0.3) break;
                    if (s_Player.Inventory.FindTool<Lantern>() != s_Lantern) Fail("FindTool<Lantern> bulamadı");
                    if (s_Player.Inventory.EquippedTool != s_Lantern) Fail("Fener otomatik seçilmedi (seçili=" + s_Player.Inventory.SelectedSlot + ")");
                    s_Lantern.SetOnServer(true);
                    Next();
                    break;
                case 7:
                    if (Elapsed < 0.3) break;
                    if (!s_Lantern.IsOn || !s_Lantern.Light.IsOn) Fail("Fener açılmadı");
                    Vector3 p = s_Player.Look.LookOrigin + s_Player.Look.LookDirection * 8f;
                    if (!LightSource.IsPointLit(p)) Fail("Fener önündeki nokta aydınlık değil");
                    if (LightSource.IsPointLit(s_Player.Look.LookOrigin - s_Player.Look.LookDirection * 8f)) Fail("Fener arkayı aydınlatıyor");
                    // Hayalet
                    s_Player.Life.KnockOutServer("test");
                    Next();
                    break;
                case 8:
                    if (Elapsed < 0.5) break;
                    if (!s_Player.IsGhost) Fail("Hayalet olmadı");
                    if (s_Player.gameObject.layer != Layers.Ghost) Fail("Hayalet katmanı uygulanmadı");
                    if (s_Lantern.IsHeld) Fail("Hayalet olunca fener düşmedi");
                    if (PlayerLife.GhostCount != 1 || !PlayerLife.AllGhosts) Fail("Hayalet sayacı hatalı");
                    s_Player.Life.ReviveServer(new Vector3(0f, 1.2f, 0f));
                    Next();
                    break;
                case 9:
                    if (Elapsed < 1.0) break;
                    if (s_Player.IsGhost) Fail("Dirilmedi");
                    if (Vector3.Distance(s_Player.transform.position, new Vector3(0f, 1.2f, 0f)) > 1.5f) Fail("Dirilince ışınlanmadı: " + s_Player.transform.position);
                    // Yere serilme
                    s_Player.Ragdoll.KnockdownServer(Vector3.forward * 3f, 0.5f);
                    Next();
                    break;
                case 10:
                    if (Elapsed < 0.3) break;
                    if (!s_Player.Ragdoll.IsDown) Fail("Yere serilmedi");
                    Next();
                    break;
                case 11:
                    if (s_Player.Ragdoll.IsDown && Elapsed < 6) break;
                    if (s_Player.Ragdoll.IsDown) Fail("Ayağa kalkmadı");
                    if (Vector3.Angle(s_Player.transform.up, Vector3.up) > 5f) Fail("Ayağa kalkınca dik değil");
                    TestVoiceBuffer();
                    Next();
                    break;
                default:
                    Finish();
                    break;
            }
        }

        static void Setup()
        {
            // Zemin
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_Sand";
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.layer = Layers.Environment;

            // Ağ kökü
            var root = new GameObject("NetworkRoot");
            root.SetActive(false);
            var nm = root.AddComponent<NetworkManager>();
            var utp = root.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig { NetworkTransport = utp };
            var cm = root.AddComponent<ConnectionManager>();

            var playerPrefab = LoadPrefab("Player");
            foreach (var p in new[] { playerPrefab, LoadPrefab("Box"), LoadPrefab("Lantern") })
                if (p == null) Fail("Geçici prefab yüklenemedi"); else nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = p });
            typeof(ConnectionManager).GetField("playerPrefab", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cm, playerPrefab.GetComponent<NetworkObject>());
            typeof(ConnectionManager).GetField("processCommandLine", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cm, false);
            root.SetActive(true);
            if (!cm.StartSolo(false)) { Fail("StartSolo başarısız"); Finish(); }
        }

        static GameObject BuildPlayerTemplate()
        {
            var go = new GameObject("PlayerTemplate");
            go.AddComponent<NetworkObject>();
            go.AddComponent<Rigidbody>();
            go.AddComponent<CapsuleCollider>();
            go.AddComponent<NetworkTransform>();
            var camRoot = new GameObject("CameraRoot").transform; camRoot.SetParent(go.transform, false); camRoot.localPosition = Vector3.up * 1.6f;
            var cam = new GameObject("Camera"); cam.transform.SetParent(camRoot, false); cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
            var hand = new GameObject("HandAnchor").transform; hand.SetParent(camRoot, false); hand.localPosition = new Vector3(0.28f, -0.32f, 0.5f);
            var voice = new GameObject("Voice"); voice.transform.SetParent(go.transform, false); voice.transform.localPosition = Vector3.up * 1.6f;
            voice.AddComponent<AudioSource>(); voice.AddComponent<VoicePlayback>();
            go.AddComponent<PlayerController>();
            go.AddComponent<PlayerLook>();
            go.AddComponent<PlayerInteractor>();
            go.AddComponent<PlayerCarry>();
            go.AddComponent<PlayerRagdoll>();
            go.AddComponent<PlayerLife>();
            go.AddComponent<GhostPowers>();
            go.AddComponent<PlayerInventory>();
            go.AddComponent<PlayerCosmetics>();
            go.AddComponent<PlayerEmotes>();
            go.AddComponent<VoiceCapture>();
            go.SetActive(true);
            return go;
        }

        static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{TempDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{TempDir}/{name}.prefab");

        static GameObject BuildBox()
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "TestCrate_Wood";
            box.transform.localScale = Vector3.one * 0.5f;
            box.AddComponent<Rigidbody>();
            box.AddComponent<NetworkObject>();
            box.AddComponent<NetworkTransform>();
            box.AddComponent<Grabbable>();
            box.AddComponent<ValuableItem>();
            return box;
        }

        static GameObject BuildLantern()
        {
            var lan = new GameObject("TestLantern");
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder); vis.transform.SetParent(lan.transform, false); vis.transform.localScale = new Vector3(0.15f, 0.12f, 0.15f);
            var lightGo = new GameObject("Spot"); lightGo.transform.SetParent(lan.transform, false);
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Spot;
            lan.AddComponent<Rigidbody>();
            lan.AddComponent<NetworkObject>();
            lan.AddComponent<NetworkTransform>();
            lan.AddComponent<Lantern>();
            return lan;
        }

        static void SpawnItems()
        {
            var pPos = s_Player.transform.position;
            var fwd = s_Player.transform.forward;
            var box = UnityEngine.Object.Instantiate(LoadPrefab("Box"), pPos + fwd * 1.5f + Vector3.up * 0.3f, Quaternion.identity);
            s_Box = box.GetComponent<Grabbable>();
            box.GetComponent<NetworkObject>().Spawn();
            var lan = UnityEngine.Object.Instantiate(LoadPrefab("Lantern"), pPos + s_Player.transform.right * 1f + Vector3.up * 0.5f, Quaternion.identity);
            s_Lantern = lan.GetComponent<Lantern>();
            lan.GetComponent<NetworkObject>().Spawn();
        }
        static void TestVoiceBuffer()
        {
            var pb = s_Player.GetComponentInChildren<VoicePlayback>();
            if (pb == null) { Fail("VoicePlayback yok"); return; }
            // Sahip kendi sesini çalmaz → PushEncoded erken döner; filtre okuma yolunu yansımayla sına
            var mi = typeof(VoicePlayback).GetMethod("OnAudioFilterRead", BindingFlags.NonPublic | BindingFlags.Instance);
            var data = new float[1024 * 2];
            for (int i = 0; i < data.Length; i++) data[i] = 1f;
            mi.Invoke(pb, new object[] { data, 2 });
            float sum = 0; foreach (var v in data) sum += Mathf.Abs(v);
            if (sum > 0.001f) Fail("Boş tamponda ses çıktı");
            if (VoiceNetwork.Instance == null) Fail("VoiceNetwork eklenmemiş");
            Debug.Log("[FENER] Ses tamponu testi tamam");
        }
    }
}
