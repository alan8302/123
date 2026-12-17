using UnityEditor;
using UnityEngine;

/// Unity Editor menu for iOS and Android build configuration.
public static class MobileBuildSetup
{
    [MenuItem("Tower Defense/Configure Android and iOS")]
    public static void Configure()
    {
        PlayerSettings.companyName = "Alan8302";
        PlayerSettings.productName = "Tiny Tower Defense";
        PlayerSettings.applicationIdentifier = BuildTarget.Android == EditorUserBuildSettings.activeBuildTarget
            ? "com.alan8302.tinytowerdefense"
            : "com.alan8302.tinytowerdefense";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.alan8302.tinytowerdefense");
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.targetOSVersionString = "13.0";
        AssetDatabase.SaveAssets();
        Debug.Log("Configured Android ARM64/IL2CPP and iOS 13+ build settings.");
    }
}
