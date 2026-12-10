// Split from GameBuilder.cs (one type per file).
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools.Build
{
    /// <summary>Proje ilk açıldığında boş sahne açıksa MainMenu'yü açar (bir kez, sahneleri değiştirmez).</summary>
    [InitializeOnLoad]
    static class OpenMainMenuOnFirstLoad
    {
        static OpenMainMenuOnFirstLoad()
        {
            if (Application.isBatchMode || SessionState.GetBool("Fener.OpenedMainMenu", false)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.SetBool("Fener.OpenedMainMenu", true);
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var s = EditorSceneManager.GetActiveScene();
                if (EditorSceneManager.sceneCount == 1 && string.IsNullOrEmpty(s.path) && !s.isDirty && File.Exists(ProjectSetup.MainMenuScene))
                    EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            };
        }
    }
}
