// Editörde oynatma modu testi (batch): Island sahnesini açar, oynatma moduna girer (NetworkBootstrap tek başına başlatır),
// AutoPlaytest senaryosunu çalıştırır ve bitince editörden çıkar. Ekran görüntüsü için -Graphics ile çalıştırın.
// tools/unity-run.ps1 -Method Fener.EditorTools.Build.PlaytestRunner.RunIsland -Graphics   (MainMenu için RunMainMenu)
using System;
using Fener.DebugTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools.Build
{
    [InitializeOnLoad]
    public static class PlaytestRunner
    {
        const string Key = "Fener.PlaytestRunner.Active";
        const string StartKey = "Fener.PlaytestRunner.Start";
        const string MenuKey = "Fener.PlaytestRunner.Menu";

        static PlaytestRunner()
        {
            if (!SessionState.GetBool(Key, false)) return;
            Environment.SetEnvironmentVariable("FENER_AUTOTEST", "1");
            EditorApplication.update += Tick;
        }

        public static void RunIsland() => Run(ProjectSetup.IslandScene, false);

        /// <summary>MainMenu'den: sadece menünün hatasız açıldığını ve tek başına başlatmanın adaya geçtiğini sınar.</summary>
        public static void RunMainMenu() => Run(ProjectSetup.MainMenuScene, true);

        static void Run(string scene, bool fromMenu)
        {
            SessionState.SetBool(Key, true);
            SessionState.SetBool(MenuKey, fromMenu); SessionState.SetBool("Fener.PlaytestRunner.Solo", false);
            SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
            Environment.SetEnvironmentVariable("FENER_AUTOTEST", "1");
            EditorSceneManager.OpenScene(scene);
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static bool s_SoloRequested;

        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            double el = EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
            if (EditorApplication.isPlaying && SessionState.GetBool(MenuKey, false) && !SessionState.GetBool("Fener.PlaytestRunner.Solo", false) && el > 6)
            {
                // Ana menüden "Tek Başına" yolunu sına (UI yoksa doğrudan ConnectionManager ile)
                SessionState.SetBool("Fener.PlaytestRunner.Solo", true);
                var cm = Fener.Network.ConnectionManager.Instance;
                Debug.Log("[FENER] PlaytestRunner: MainMenu → StartSolo " + (cm != null));
                if (cm != null) cm.StartSolo();
            }
            if (EditorApplication.isPlaying && AutoPlaytest.IsFinished)
            {
                int code = AutoPlaytest.Failures.Count == 0 && AutoPlaytest.ErrorCount == 0 ? 0 : 1;
                Finish(code);
            }
            else if (el > 420) { Debug.LogError("[FENER] PlaytestRunner: zaman aşımı"); Finish(2); }
        }

        static void Finish(int code)
        {
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
            Debug.Log($"[FENER] PlaytestRunner bitti: kod {code}, hata {AutoPlaytest.ErrorCount}, başarısız {AutoPlaytest.Failures.Count}");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
