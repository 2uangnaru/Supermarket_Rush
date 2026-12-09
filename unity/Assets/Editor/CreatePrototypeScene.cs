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
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            const string folder="Assets/Scenes";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets","Scenes");
            const string path=folder+"/MobilePrototype.unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)
            {
                EditorSceneManager.OpenScene(path);
                Debug.Log("Existing scene opened; not overwritten.");return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("MobilePrototype",typeof(MobilePrototype));
            EditorSceneManager.SaveScene(scene,path);
            var list=new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if(!list.Exists(s=>s.path==path))list.Add(new EditorBuildSettingsScene(path,true));
            EditorBuildSettings.scenes=list.ToArray();
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            Debug.Log("Scene created. Use Active Input Handling = Both or Input Manager (Old). Press Play.");
        }
    }
}
