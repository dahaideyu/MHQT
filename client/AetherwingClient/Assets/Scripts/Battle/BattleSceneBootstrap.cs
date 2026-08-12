using UnityEngine;

namespace Aetherwing.Client.Battle
{
    /// <summary>Battle 场景唯一入口：战斗相机 + 地台 + BattleDirector。</summary>
    public class BattleSceneBootstrap : MonoBehaviour
    {
        private Camera _battleCamera;

        private void Awake()
        {
            // 战斗用独立相机，盖在地图相机之上
            var camGo = new GameObject("BattleCamera");
            _battleCamera = camGo.AddComponent<Camera>();
            _battleCamera.depth = 10;
            _battleCamera.clearFlags = CameraClearFlags.SolidColor;
            _battleCamera.backgroundColor = new Color(0.08f, 0.05f, 0.12f);
            camGo.transform.position = new Vector3(0, 7.5f, -9.5f);
            camGo.transform.rotation = Quaternion.Euler(32, 0, 0);
            camGo.tag = "MainCamera";

            // 战斗地台
            var stage = GameObject.CreatePrimitive(PrimitiveType.Plane);
            stage.name = "BattleStage";
            stage.transform.localScale = new Vector3(2.5f, 1, 1.5f);
            stage.GetComponent<Renderer>().material.color = new Color(0.2f, 0.18f, 0.3f);

            var lightGo = new GameObject("BattleLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(60, -20, 0);

            // 战斗场地背景幕布
            Data.SpriteLoader.CreateCameraBackdrop(_battleCamera,
                Data.SpriteLoader.Load("Scenes", "scene_battle_arena"), 18f);

            gameObject.AddComponent<BattleDirector>();
        }

        private void OnDestroy()
        {
            if (_battleCamera != null) Destroy(_battleCamera.gameObject);
        }
    }
}
