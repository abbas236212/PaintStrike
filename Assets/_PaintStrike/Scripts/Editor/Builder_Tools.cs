#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Extra editor menu items: unlock levels for testing/demo, reset progress, and build the Windows .exe.
/// </summary>
public static class PaintStrikeTools
{
    [MenuItem("Paint Strike/Unlock All Levels (demo)", priority = 20)]
    static void UnlockAll()
    {
        PlayerPrefs.SetInt("PS_UnlockedLevel", 5);
        PlayerPrefs.Save();
        Debug.Log("[Paint Strike] All 5 levels unlocked.");
    }

    [MenuItem("Paint Strike/Reset Progress", priority = 21)]
    static void ResetProgress()
    {
        PlayerPrefs.DeleteKey("PS_UnlockedLevel");
        PlayerPrefs.DeleteKey("PS_HighScore");
        PlayerPrefs.Save();
        Debug.Log("[Paint Strike] Progress reset.");
    }

    /// Zips Builds/Windows into Builds/PaintStrike_Windows.zip (without the "DontShip" backup folder)
    [MenuItem("Paint Strike/Zip Windows Build (to share)", priority = 41)]
    public static void ZipBuild()
    {
        string src = "Builds/Windows";
        string zip = "Builds/PaintStrike_Windows.zip";
        if (!System.IO.Directory.Exists(src)) { Debug.LogError("[Paint Strike] Build the EXE first."); return; }
        if (System.IO.File.Exists(zip)) System.IO.File.Delete(zip);
        using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
        {
            foreach (string file in System.IO.Directory.GetFiles(src, "*", System.IO.SearchOption.AllDirectories))
            {
                string rel = file.Substring(src.Length + 1).Replace("\\", "/");
                if (rel.Contains("DontShipItWithYourGame")) continue;
                System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(archive, file, "PaintStrike/" + rel, System.IO.Compression.CompressionLevel.Optimal);
            }
        }
        Debug.Log("<color=#3c3>[Paint Strike] Zip ready:</color> " + zip);
        EditorUtility.RevealInFinder(zip);
    }

    [MenuItem("Paint Strike/Build Windows EXE", priority = 40)]
    public static void BuildWindows()
    {
        string[] scenes = {
            PaintStrikeBuilder.Root + "/Scenes/MainMenu.unity",
            PaintStrikeBuilder.Root + "/Scenes/Gameplay.unity",
            PaintStrikeBuilder.Root + "/Scenes/GameOver.unity" };
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/Windows/PaintStrike.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        // Mono + no code stripping: the Unity Linker is not needed
        // (Windows Smart App Control blocks Unity.Linker.Api.dll on this laptop).
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("<color=#3c3>[Paint Strike] Windows build OK:</color> Builds/Windows/PaintStrike.exe  (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            EditorUtility.RevealInFinder("Builds/Windows/PaintStrike.exe");
        }
        else Debug.LogError("[Paint Strike] Build failed: " + report.summary.result);
    }
}
#endif
