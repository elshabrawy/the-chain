using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheChain.EditorTools
{
    // Menu: The Chain → Build Android APK / AAB (Google Play) / Build & Run on Phone, plus iOS Xcode export.
    // Batch mode: -executeMethod TheChain.EditorTools.AndroidBuild.BuildAab | BuildApk | BuildIos
    public static class AndroidBuild
    {
        public const string AppId = "com.shebotech.thechain";
        const string Version = "1.2.0";
        const string OutDir = "../Builds";
        // Signing file lives OUTSIDE the repo. CI can use env vars instead (see ApplySigning).
        const string SigningFile = "../../the-chain-signing/signing.json";
        const string IconPath = "Assets/Icon/icon.png";

        [MenuItem("The Chain/Build Android APK")]
        public static void BuildApk() => Build(false, false);

        [MenuItem("The Chain/Build Android AAB (Google Play)")]
        public static void BuildAab() => Build(false, true);

        [MenuItem("The Chain/Build && Run on Phone (USB)")]
        public static void BuildAndRun() => Build(true, false);

        static void Build(bool run, bool aab)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureScene();
            Configure();

            Directory.CreateDirectory(OutDir);
            EditorUserBuildSettings.buildAppBundle = aab;
            bool signed = ApplySigning();
            if (aab && !signed) { Fail("AAB needs a signing key: " + SigningFile + " not found."); return; }
            string apk = Path.GetFullPath(Path.Combine(OutDir, aab ? "TheChain.aab" : "TheChain.apk"));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[TheChain] Built v" + Version + " (" + PlayerSettings.Android.bundleVersionCode + ") " + (signed ? "signed" : "debug-signed") + ": " + apk + "  (" + report.summary.totalSize / (1024 * 1024) + " MB)");
                if (!run && !Application.isBatchMode) EditorUtility.RevealInFinder(apk);
            }
            else Fail("Android build failed: " + report.summary.result + " — see the Console for details.");
        }

        static void Fail(string msg)
        {
            Debug.LogError("[TheChain] " + msg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        [System.Serializable] class Signing { public string keystore, storePass, alias, aliasPass; }

        // Uses the local signing.json, or env vars ANDROID_KEYSTORE_PATH / ANDROID_KEYSTORE_PASS / ANDROID_KEY_ALIAS / ANDROID_KEY_PASS.
        static bool ApplySigning()
        {
            Signing s = null;
            var envPath = System.Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(envPath))
                s = new Signing
                {
                    keystore = envPath,
                    storePass = System.Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS"),
                    alias = System.Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS"),
                    aliasPass = System.Environment.GetEnvironmentVariable("ANDROID_KEY_PASS"),
                };
            else if (File.Exists(SigningFile))
                s = JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile));

            if (s == null || !File.Exists(s.keystore)) { PlayerSettings.Android.useCustomKeystore = false; return false; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = s.keystore;
            PlayerSettings.Android.keystorePass = s.storePass;
            PlayerSettings.Android.keyaliasName = s.alias;
            PlayerSettings.Android.keyaliasPass = s.aliasPass;
            return true;
        }

        // Always-increasing build number: minutes since 2026-01-01 (fits Play's and Apple's limits).
        static int BuildNumber() => (int)(System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalMinutes;

        // Windows desktop build, used to capture store screenshots.
        public static void BuildWindows()
        {
            EnsureScene();
            Configure();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = Path.GetFullPath(Path.Combine(OutDir, "Windows", "TheChain.exe")),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) Fail("Windows build failed");
        }

        // ---------- iOS: exports an Xcode project (archived + uploaded to TestFlight on a Mac / CI) ----------
        [MenuItem("The Chain/Export iOS Xcode Project")]
        public static void MakeIosIcons() { SetIosIcons(); }

        public static void BuildIos()
        {
            EnsureScene();
            Configure();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.iOS.buildNumber = BuildNumber().ToString();
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = false; // signing is done by xcodebuild on the Mac
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            SetIosIcons();

            string outPath = Path.GetFullPath(Path.Combine(OutDir, "iOS"));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outPath,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
            });
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                Debug.Log("[TheChain] Xcode project exported: " + outPath + " (build " + PlayerSettings.iOS.buildNumber + ")");
            else Fail("iOS export failed: " + report.summary.result);
        }

        const string IosIconPath = "Assets/Icon/icon_ios.png";

        // The App Store needs every iPhone/iPad icon size plus a 1024 px marketing icon, all fully opaque.
        static void SetIosIcons()
        {
            MakeIcon();
            if (!File.Exists(IosIconPath))
            {
                const int n = 1024;
                var src = new Texture2D(2, 2);
                src.LoadImage(File.ReadAllBytes(IconPath));
                var bg = src.GetPixel(0, 0);
                var t = new Texture2D(n, n, TextureFormat.RGB24, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var c = src.GetPixelBilinear((x + 0.5f) / n, (y + 0.5f) / n);
                        var o = Color.Lerp(new Color(bg.r, bg.g, bg.b), c, c.a); o.a = 1;
                        t.SetPixel(x, y, o);
                    }
                t.Apply();
                File.WriteAllBytes(IosIconPath, t.EncodeToPNG());
                AssetDatabase.ImportAsset(IosIconPath);
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IosIconPath);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (var pi in icons) pi.SetTextures(icon);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
            AssetDatabase.SaveAssets();
        }

        static void EnsureScene()
        {
            if (!File.Exists("Assets/Scenes/Main.unity")) SetupScene.Run();
        }

        static void Configure()
        {
            PlayerSettings.companyName = "TheChain";
            PlayerSettings.productName = "The Chain";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = BuildNumber();
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            EditorUserBuildSettings.buildAppBundle = false;

            // Materials are created from code, so these shaders must ship in the build.
            AlwaysInclude("Standard");
            AlwaysInclude("Legacy Shaders/Particles/Additive");
            AlwaysInclude("Sprites/Default");
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0x0F / 255f, 0x0E / 255f, 0x2A / 255f);

            var icon = MakeIcon();
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            SetAndroidIcons(icon);
            AssetDatabase.SaveAssets();
        }

        // Unity 6 ignores SetIcons for Android: every kind (legacy, round, adaptive) must be filled in.
        // Adaptive icons: the art fills the background layer, the foreground layer is left clear.
        // The Android icon type is looked up at runtime: the iOS CI image has no Android module, so naming it directly would not compile there.
        static void SetAndroidIcons(Texture2D icon)
        {
            System.Type kindType = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                if ((kindType = asm.GetType("UnityEditor.Android.AndroidPlatformIconKind")) != null) break;
            if (kindType == null) { Debug.LogWarning("[TheChain] Android module not found: adaptive icons not set."); return; }
            var prop = kindType.GetProperty("Adaptive");
            var adaptive = (PlatformIconKind)(prop != null ? prop.GetValue(null) : kindType.GetField("Adaptive").GetValue(null));

            const string ClearPath = "Assets/Icon/clear_fg.png";
            if (!File.Exists(ClearPath))
            {
                var c = new Texture2D(432, 432, TextureFormat.RGBA32, false);
                var px = new Color32[432 * 432];
                c.SetPixels32(px); c.Apply();
                File.WriteAllBytes(ClearPath, c.EncodeToPNG());
                AssetDatabase.ImportAsset(ClearPath);
            }
            var clear = AssetDatabase.LoadAssetAtPath<Texture2D>(ClearPath);
            var t = NamedBuildTarget.Android;
            var ad = PlayerSettings.GetPlatformIcons(t, adaptive);
            foreach (var pi in ad) pi.SetTextures(icon, clear);
            PlayerSettings.SetPlatformIcons(t, adaptive, ad);
        }

        public static void AlwaysInclude(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) return;
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }

        // App icon: the chain sigil in gold on deep blue, drawn procedurally.
        static Texture2D MakeIcon()
        {
            if (!File.Exists(IconPath))
            {
                const int n = 512;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var c = new Vector2(n / 2f, n / 2f);
                var gold = new Color(0.9f, 0.72f, 0.32f);
                Vector2[] nodes = { new Vector2(0, 120), new Vector2(120, 0), new Vector2(0, -120), new Vector2(-120, 0) };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2(x, y) - c;
                        float bgv = 1 - p.magnitude / (n * 0.75f);
                        Color col = new Color(0.04f, 0.07f, 0.16f) * (0.6f + bgv);
                        col.a = 1;
                        float ring = Mathf.Abs(p.magnitude - 120f);
                        if (ring < 9) col = Color.Lerp(gold, col, ring / 9f);
                        foreach (var nd in nodes)
                        {
                            float d = (p - nd).magnitude;
                            if (d < 46) col = d > 34 ? gold : new Color(0.06f, 0.09f, 0.2f);
                            if (d < 16) col = gold;
                        }
                        t.SetPixel(x, y, col);
                    }
                t.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
                File.WriteAllBytes(IconPath, t.EncodeToPNG());
                AssetDatabase.ImportAsset(IconPath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }
    }
}
