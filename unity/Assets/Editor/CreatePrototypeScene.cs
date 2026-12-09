using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public static class CreatePrototypeScene
    {
        [MenuItem("Supermarket Rush/Create Mobile Prototype Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string folder = "Assets/Scenes";
            const string path = folder + "/MobilePrototype.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                EditorSceneManager.OpenScene(path);
            }
            else
            {
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("MobilePrototype", typeof(MobilePrototype));
                if (!EditorSceneManager.SaveScene(scene, path))
                {
                    Debug.LogError("Could not save the Mobile Prototype scene.");
                    return;
                }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.globalScenes);
            if (!scenes.Exists(scene => scene.path == path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.globalScenes = scenes.ToArray();
            }
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("Mobile Prototype ready. Use Active Input Handling = Both or Input Manager (Old). Press Play.");
        }
    }
}
