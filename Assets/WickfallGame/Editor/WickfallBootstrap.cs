#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Runs automatically when the project opens (and after scripts change):
/// builds MainMenu.unity (only if it does not exist) and Game.unity (the level + gameplay),
/// registers both in Build Settings and opens the MainMenu. Nothing to click.
/// You can still re-run everything from the Wickfall menu.
/// </summary>
[InitializeOnLoad]
public static class WickfallBootstrap
{
    const string Version = "3";                                   // bump to force a rebuild of Game.unity
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string TriedKey = "Wickfall.BootstrapTried";

    static WickfallBootstrap()
    {
        EditorApplication.delayCall += Tick;
    }

    static string MarkerPath
    {
        get { return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "WickfallBuild.txt"); }
    }

    static void Tick()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Tick;
            return;
        }
        if (SessionState.GetBool(TriedKey, false)) return;      // one automatic attempt per editor session

        bool upToDate = File.Exists(MarkerPath) && File.ReadAllText(MarkerPath).Trim() == Version
                        && File.Exists(GameScenePath) && File.Exists(MenuScenePath);
        if (upToDate) return;

        SessionState.SetBool(TriedKey, true);
        try
        {
            if (!File.Exists(MenuScenePath))
            {
                Debug.Log("Wickfall: building MainMenu scene (first open)...");
                WickfallMainMenuBuilder.Build();
            }

            Debug.Log("Wickfall: building Game scene (level, player, enemies, lighting, UI)...");
            bool ok = WickfallGameBuilder.BuildSilently();
            if (!ok)
            {
                Debug.LogError("Wickfall: Game scene build reported a problem. Open the Wickfall menu > Verify Game Scene, or Build Game Scene (Part 2) to see the report.");
                return;
            }

            File.WriteAllText(MarkerPath, Version);
            if (File.Exists(MenuScenePath)) EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Debug.Log("Wickfall: project ready. Press Play (the MainMenu scene is open).");
        }
        catch (Exception e)
        {
            Debug.LogError("Wickfall: automatic build failed: " + e);
        }
    }

    [MenuItem("Wickfall/Rebuild Everything (Menu + Game)")]
    public static void RebuildEverything()
    {
        WickfallMainMenuBuilder.Build();
        bool ok = WickfallGameBuilder.BuildSilently();
        if (ok)
        {
            File.WriteAllText(MarkerPath, Version);
            if (File.Exists(MenuScenePath)) EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        }
        EditorUtility.DisplayDialog("Wickfall", ok ? "MainMenu + Game rebuilt. Press Play." : "Game build reported a problem - see the Console.", "OK");
    }
}
#endif
