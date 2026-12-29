using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Creates the start scene, placeholder material and icon, then builds. Menu: Raccoon Rush.</summary>
public static class BuildScript
{
    const string Scene = "Assets/Game/Main.unity", Mat = "Assets/Resources/Placeholder.mat", Icon = "Assets/Game/Icon.png";

    [MenuItem("Raccoon Rush/Prepare project")]
    public static void Prepare()
    {
        Directory.CreateDirectory("Assets/Resources");
        if (!File.Exists(Mat)) AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), Mat);   // keeps the shader in the build
        if (!File.Exists(Icon)) { File.WriteAllBytes(Icon, DrawIcon()); AssetDatabase.ImportAsset(Icon); }
        if (!File.Exists(Scene)) EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Icon) }, IconKind.Any);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;   // light adds up as in real life, so colours stay rich instead of washing out
        PlayerSettings.bundleVersion = "0.2.0";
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

    /// <summary>Raccoon face, 1024 px without transparency as the App Store requires.</summary>
    static byte[] DrawIcon()
    {
        const int n = 1024; var t = new Texture2D(n, n, TextureFormat.RGB24, false);
        bool In(float x, float y, float cx, float cy, float rx, float ry) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) < 1;
        Color night = new Color(0.12f, 0.15f, 0.36f), fur = new Color(0.62f, 0.63f, 0.70f), dark = new Color(0.15f, 0.15f, 0.20f);
        for (int py = 0; py < n; py++) for (int px = 0; px < n; px++)
        {
            float x = Mathf.Abs(px - 512f), y = py; Color c = night;
            if (In(x, y, 270, 760, 120, 140)) c = dark;
            if (In(x, y, 0, 480, 390, 340)) c = fur;
            if (In(x, y, 180, 520, 180, 110)) c = dark;
            if (In(x, y, 160, 530, 62, 62)) c = Color.white;
            if (In(x, y, 150, 525, 32, 38)) c = Color.black;
            if (In(x, y, 0, 340, 150, 115)) c = Color.white;
            if (In(x, y, 0, 390, 60, 42)) c = Color.black;
            t.SetPixel(px, py, c);
        }
        return t.EncodeToPNG();
    }
}
