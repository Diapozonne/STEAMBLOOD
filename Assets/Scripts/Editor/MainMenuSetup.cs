using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Steamblood.EditorTools
{
    public static class MainMenuSetup
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("STEAMBLOOD/Setup Menu")]
        public static void Setup()
        {
            var previous = EditorSceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.03f, 0.035f);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.transform.position = new Vector3(0f, 1.4f, -8f);
            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.35f;
            light.color = new Color(1f, 0.8f, 0.55f);
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            new GameObject("MainMenu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            if (previous.IsValid())
                EditorSceneManager.SetActiveScene(previous);
            AddToBuild(ScenePath);
            Debug.Log("STEAMBLOOD main menu saved.");
        }

        static void AddToBuild(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>();
            bool prototype = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == scenePath)
                    continue;
                if (scene.path == "Assets/Scenes/Prototype.unity")
                    prototype = true;
                list.Add(scene);
            }
            if (!prototype)
                list.Insert(0, new EditorBuildSettingsScene("Assets/Scenes/Prototype.unity", true));
            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
