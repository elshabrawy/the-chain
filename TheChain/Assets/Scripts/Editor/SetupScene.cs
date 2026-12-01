using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheChain.EditorTools
{
    // Creates Assets/Scenes/Main.unity and registers it in Build Settings.
    // The game builds itself at runtime (GameManager bootstrap), so the scene can stay empty.
    public static class SetupScene
    {
        [MenuItem("The Chain/Setup Main Scene")]
        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

            // Make sure the Standard shader ships in player builds (materials are created from code).
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            var std = Shader.Find("Standard");
            bool has = false;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == std) has = true;
            if (!has && std != null)
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = std;
                so.ApplyModifiedProperties();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[TheChain] Main scene ready.");
        }
    }
}

