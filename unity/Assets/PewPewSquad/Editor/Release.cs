// Release identity and the signed Android builds for Google Play.
//
// Edit the constants below to change the name, the store id or the version.
// The MVP only builds a debug-signed test APK (unity/build.ps1 android); a signed
// Google Play release can be added later the same way as in Breakitthru.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using Unity.Android.Types;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PewPewSquad.EditorTools
{
    public static class Release
    {
        public const string ProductName = "Pew Pew Squad";
        // The store id. It can't change once the app is on Google Play or the App Store.
        public const string BundleId = "tech.systemware.game.pewpewsquad";
        // The version people see; the build number comes from git (see BuildNumber)
        public const string Version = "0.1.0";

        private const string ArtFolder = "Assets/PewPewSquad/Art/";
        private static readonly Color Background = new Color(0x1b / 255f, 0x22 / 255f, 0x38 / 255f);

        private static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        public static string Name => $"{ProductName}-{Version}";

        [MenuItem("Pew Pew Squad/Apply Release Settings")]
        public static void Apply()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "PewPewSquad";
            foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone })
                PlayerSettings.SetApplicationIdentifier(t, BundleId);
            PlayerSettings.bundleVersion = Version;

            Icons();

            // No Unity splash (optional on Personal since Unity 6): the game opens on its own dark screen
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = Background;

            // Google Play wants 64-bit code, which on Android means IL2CPP
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = UnityEditor.AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            AssetDatabase.SaveAssets();
            Debug.Log($"[PewPewSquad] release settings applied: {ProductName} {Version} {BundleId}");
        }

        // The store build number: git's commit count, so it goes up with every commit.
        // Commit before a store upload; Play refuses a number it already has.
        public static int BuildNumber()
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("git", "rev-list --count HEAD")
                { WorkingDirectory = RepoRoot, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                string s = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                return Math.Max(1, int.Parse(s));
            }
            catch (Exception) { return 1; }
        }

        // icon.png for every size, and Android's adaptive icon from its two layers
        // (drawn from the chick by unity/Tools/make-icon.py)
        private static void Icons()
        {
            foreach (var f in new[] { "icon.png", "icon-foreground.png", "icon-background.png" })
            {
                if (!(AssetImporter.GetAtPath(ArtFolder + f) is TextureImporter imp)) continue;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = f == "icon-foreground.png";
                imp.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "icon.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "icon-foreground.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "icon-background.png");
            if (icon == null)
            {
                Debug.LogWarning("[PewPewSquad] no " + ArtFolder + "icon.png: commit the icons in Assets/PewPewSquad/Art");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var i in icons)
                {
                    if (kind == AndroidPlatformIconKind.Adaptive) i.SetTextures(bg, fg);
                    else i.SetTexture(icon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }
    }
}
