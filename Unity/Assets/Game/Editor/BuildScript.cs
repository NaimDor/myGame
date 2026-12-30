using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Creates the start scene and applies the settings and icon, then builds. Menu: Raccoon Rush.</summary>
public static class BuildScript
{
    const string Scene = "Assets/Game/Main.unity", Icon = "Assets/Game/Icon.png";

    [MenuItem("Raccoon Rush/Prepare project")]
    public static void Prepare()
    {
        // The icon is drawn by tools/ArtStudies/icon.py. The App Store wants 1024 pixels without transparency.
        if (AssetImporter.GetAtPath(Icon) is TextureImporter t && (t.maxTextureSize != 1024 || t.textureCompression != TextureImporterCompression.Uncompressed)) { t.maxTextureSize = 1024; t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.SaveAndReimport(); }
        if (!File.Exists(Scene)) EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Icon) }, IconKind.Any);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;   // light adds up as in real life, so colours stay rich instead of washing out
        PlayerSettings.bundleVersion = "0.4.0";
        AssetDatabase.SaveAssets();
    }

    /// <summary>CI entry point. Arguments: -customBuildPath, -bundleId, -buildNumber.</summary>
    public static void BuildIOS()
    {
        Prepare();
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Arg("-bundleId"));
        PlayerSettings.iOS.buildNumber = Arg("-buildNumber");
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, Arg("-customBuildPath"), BuildTarget.iOS, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
    }

    /// <summary>CI entry point for a desktop build that plays itself and takes pictures (see Tour.cs).</summary>
    public static void BuildTour()
    {
        Prepare(); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1334; PlayerSettings.defaultScreenHeight = 750;
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, Arg("-customBuildPath"), BuildTarget.StandaloneLinux64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
    }

    static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name);
        if (i < 0 || i + 1 >= a.Length) throw new ArgumentException("Missing argument " + name);
        return a[i + 1];
    }
}
