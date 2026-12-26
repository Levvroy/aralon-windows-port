// Taruh di Assets/Editor/. Jalankan dari menu Port > Build Shell, atau:
// Unity.exe -batchmode -quit -projectPath <proyek> -executeMethod BuildShell.Run
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildShell
{
    [MenuItem("Port/Build Shell")]
    public static void Run()
    {
        PlayerSettings.companyName = "Galoobeth Games";
        PlayerSettings.productName = "Aralon HD";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.defaultIsFullScreen = false;
        PlayerSettings.runInBackground = true;
        PlayerSettings.strippingLevel = StrippingLevel.Disabled;

        EditorApplication.NewScene();
        new GameObject("PortShell").AddComponent<PortShell>();
        EditorApplication.SaveScene("Assets/Shell.unity");

        Directory.CreateDirectory("Build");
        string err = BuildPipeline.BuildPlayer(new[] { "Assets/Shell.unity" },
            "Build/Shell.exe", BuildTarget.StandaloneWindows, BuildOptions.None);
        if (!string.IsNullOrEmpty(err)) throw new System.Exception(err);
    }
}
