using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherwing.Client.EditorTools
{
    /// <summary>
    /// 一键生成全部场景并加入 Build Settings。
    /// 菜单: Aetherwing → Build All Scenes
    /// 每个场景只放一个 Bootstrap 空物体，其余内容全部运行时程序化生成。
    /// </summary>
    public static class SceneBuilder
    {
        private const string ScenesDir = "Assets/Scenes";

        [MenuItem("Aetherwing/Build All Scenes")]
        public static void BuildAllScenes()
        {
            if (!AssetDatabase.IsValidFolder(ScenesDir))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var scenePaths = new List<string>
            {
                CreateScene("Login", go => go.AddComponent<Core.LoginBootstrap>()),
                CreateScene("Map_StarterVillage", go =>
                    go.AddComponent<Map.MapBootstrap>().mapId = "map_starter"),
                CreateScene("Map_Wildfield", go =>
                    go.AddComponent<Map.MapBootstrap>().mapId = "map_wildfield"),
                CreateScene("Map_MainCity", go =>
                    go.AddComponent<Map.MapBootstrap>().mapId = "map_maincity"),
                CreateScene("Battle", go => go.AddComponent<Battle.BattleSceneBootstrap>())
            };

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (var path in scenePaths)
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            EditorSceneManager.OpenScene(scenePaths[0]);
            Debug.Log("[SceneBuilder] 5 个场景已生成并加入 Build Settings。直接点 Play 即可。");
        }

        private static string CreateScene(string name, System.Action<GameObject> setup)
        {
            string path = $"{ScenesDir}/{name}.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var bootstrap = new GameObject("Bootstrap");
            setup(bootstrap);

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }
    }
}
