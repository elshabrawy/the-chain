using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheChain.EditorTools
{
    // Menu: The Chain → Build Android APK / Build & Run on Phone.
    public static class AndroidBuild
    {
        const string OutDir = "../Builds";
        const string IconPath = "Assets/Icon/icon.png";

        [MenuItem("The Chain/Build Android APK")]
        public static void BuildApk() => Build(false);

        [MenuItem("The Chain/Build && Run on Phone (USB)")]
        public static void BuildAndRun() => Build(true);

        static void Build(bool run)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureScene();
            Configure();

            Directory.CreateDirectory(OutDir);
            string apk = Path.GetFullPath(Path.Combine(OutDir, "TheChain.apk"));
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
                Debug.Log("[TheChain] APK built: " + apk + "  (" + report.summary.totalSize / (1024 * 1024) + " MB)");
                if (!run) EditorUtility.RevealInFinder(apk);
            }
            else Debug.LogError("[TheChain] Android build failed: " + report.summary.result + " — see the Console for details.");
        }

        static void EnsureScene()
        {
            if (!File.Exists("Assets/Scenes/Main.unity")) SetupScene.Run();
        }

        static void Configure()
        {
            PlayerSettings.companyName = "TheChain";
            PlayerSettings.productName = "The Chain";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thechain.game");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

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

            var icon = MakeIcon();
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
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
