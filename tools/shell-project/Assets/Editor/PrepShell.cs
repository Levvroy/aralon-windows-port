// Hanya menyiapkan setting. Build dilakukan pengguna lewat File > Build Settings (Unity Free).
using UnityEditor;
using UnityEngine;

public static class PrepShell
{
    public static void Run()
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Shell.unity", true) };
        EditorApplication.OpenScene("Assets/Shell.unity");
        Debug.Log("PREP target=" + EditorUserBuildSettings.activeBuildTarget
            + " scenes=" + EditorBuildSettings.scenes.Length
            + " obj=" + (GameObject.Find("PortShell") != null && GameObject.Find("PortShell").GetComponent<PortShell>() != null)
            + " product=" + PlayerSettings.productName
            + " size=" + PlayerSettings.defaultScreenWidth + "x" + PlayerSettings.defaultScreenHeight
            + " fullscreen=" + PlayerSettings.defaultIsFullScreen
            + " stripping=" + PlayerSettings.strippingLevel
            + " pro=" + UnityEditorInternal.InternalEditorUtility.HasPro());
        AssetDatabase.SaveAssets();
    }
}
