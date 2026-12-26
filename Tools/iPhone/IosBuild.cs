using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Makes the iPhone version of the game, up to the point where a Mac has to go on. Tools/build-iphone.ps1 puts this file
// into its own copy of the project, so nothing here changes the project itself or the other versions.
public static class IosBuild {
    static string Setting(string name, string otherwise = "") => Environment.GetEnvironmentVariable("CARDGAME_" + name) is { Length: > 0 } value ? value : otherwise;

    public static void Run() {
        var ios = NamedBuildTarget.iOS;
        string version = Setting("VERSION", PlayerSettings.bundleVersion);
        PlayerSettings.bundleVersion = version;
        PlayerSettings.iOS.buildNumber = version;
        PlayerSettings.productName = "Card Game";
        PlayerSettings.companyName = "TotiVasilev";
        PlayerSettings.SetApplicationIdentifier(ios, "com.totivasilev.cardgame");

        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        // The app is signed later, by the program that puts it on the iPhone.
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.iOS.requiresFullScreen = true;
        PlayerSettings.statusBarHidden = true;
        // The hand lies at the bottom, where a swipe would leave the game. This way it takes two swipes.
        PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;

        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Android icon.png");
        if (picture) foreach (var kind in PlayerSettings.GetSupportedIconKinds(ios)) {
            var icons = PlayerSettings.GetPlatformIcons(ios, kind);
            foreach (var one in icons) one.SetTexture(picture);
            PlayerSettings.SetPlatformIcons(ios, kind, icons);
        }

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, Setting("OUT", "iPhone"), BuildTarget.iOS, BuildOptions.CompressWithLz4HC);
        Debug.Log("IPHONE BUILD " + report.summary.result + ", errors " + report.summary.totalErrors);
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
