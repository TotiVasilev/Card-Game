using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

// Makes the Android version of the game. Tools/publish-android.ps1 puts this file into its own copy of the project, so
// nothing here changes the project itself or the Windows version. The pictures are prepared the same way for iPhones.
public class AndroidBuild : AssetPostprocessor {
    static string Setting(string name, string otherwise = "") => Environment.GetEnvironmentVariable("CARDGAME_" + name) is { Length: > 0 } value ? value : otherwise;

    public static void Run() {
        var android = NamedBuildTarget.Android;
        string version = Setting("VERSION", PlayerSettings.bundleVersion);
        var numbers = version.Split('.').Select(int.Parse).ToArray();
        PlayerSettings.bundleVersion = version;
        // Phones only accept an update with a higher number.
        PlayerSettings.Android.bundleVersionCode = numbers[0] * 1000000 + numbers[1] * 1000 + numbers[2];
        PlayerSettings.companyName = "TotiVasilev";
        PlayerSettings.SetApplicationIdentifier(android, "com.totivasilev.cardgame");

        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;

        // Every phone has this one, and it draws the game the same way everywhere.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // The picture fills the whole icon, and nothing lies in front of it. Phones cut out their own shape.
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Android icon.png");
        var nothing = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Android icon front.png");
        if (picture && nothing) {
            var icons = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
            foreach (var one in icons) one.SetTextures(picture, nothing);
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, icons);
        }

        // Every version has to be signed with the same key, otherwise phones refuse the update.
        string key = Setting("KEYSTORE");
        PlayerSettings.Android.useCustomKeystore = key != "";
        if (key != "") {
            PlayerSettings.Android.keystoreName = key;
            PlayerSettings.Android.keyaliasName = "cardgame";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = Setting("KEYPASS");
        }

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, Setting("OUT", "CardGame.apk"), BuildTarget.Android, BuildOptions.CompressWithLz4HC);
        Debug.Log("ANDROID BUILD " + report.summary.result + ", errors " + report.summary.totalErrors);
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    // Phones can't hold all pictures in the form the computer uses. This one looks the same and needs a quarter of the
    // memory. Small pictures and soft edges keep every bit, because that is where it could be seen.
    void OnPreprocessTexture() {
        var importer = (TextureImporter)assetImporter;
        if (!assetPath.StartsWith("Assets/") || importer.textureType == TextureImporterType.SingleChannel) return;
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        bool film = assetPath.Contains("/Living Pictures/");
        bool small = Exact(importer, width, height);
        foreach (string phone in new[] { "Android", "iPhone" }) {
            var settings = importer.GetPlatformTextureSettings(phone);
            settings.overridden = true;
            settings.maxTextureSize = importer.maxTextureSize;
            settings.format = film ? TextureImporterFormat.ASTC_5x5 : small || Uneven(importer, width, height) ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_4x4;
            settings.compressionQuality = 50;
            importer.SetPlatformTextureSettings(settings);
        }
    }

    // Unity doesn't compress pictures of any size that also keep smaller copies of themselves. Phones can show them, so
    // it is done here.
    void OnPostprocessTexture(Texture2D texture) {
        var importer = (TextureImporter)assetImporter;
        if (!assetPath.StartsWith("Assets/") || importer.textureType == TextureImporterType.SingleChannel) return;
        if (!Exact(importer, texture.width, texture.height) && Uneven(importer, texture.width, texture.height))
            EditorUtility.CompressTexture(texture, TextureFormat.ASTC_4x4, 50);
    }

    // Small pictures, and those with soft or transparent edges, where the pressing would leave dots.
    static bool Exact(TextureImporter importer, int width, int height) => width * height <= 512 * 512 || importer.DoesSourceTextureHaveAlpha();

    static bool Uneven(TextureImporter importer, int width, int height) => importer.mipmapEnabled && !(Mathf.IsPowerOfTwo(width) && Mathf.IsPowerOfTwo(height));

    public override uint GetVersion() => 3;
}
