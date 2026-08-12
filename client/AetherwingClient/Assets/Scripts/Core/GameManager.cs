using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherwing.Client.Core
{
    public enum GameState { Login, CharacterSelect, World, Battle }

    /// <summary>全局状态机 + 会话持有者。挂在 Login 场景的常驻对象上。</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Login;
        public Data.PlayerSession Session { get; } = new Data.PlayerSession();

        [Tooltip("后端地址")]
        public string apiBaseUrl = "http://localhost:5000";

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Network.ApiClient.BaseUrl = apiBaseUrl;
            Data.ConfigLoader.LoadAll();
        }

        public void SetState(GameState state) => State = state;

        /// <summary>进入地图场景（按配置表 sceneName）。</summary>
        public void EnterMap(string mapId)
        {
            var map = Data.ConfigLoader.Maps[mapId];
            SetState(GameState.World);
            SceneManager.LoadScene(map.sceneName);
        }

        /// <summary>叠加加载战斗场景，结束后卸载回地图。</summary>
        public void EnterBattle(string reportJson, System.Action onFinished)
        {
            SetState(GameState.Battle);
            Battle.BattleContext.PendingReportJson = reportJson;
            Battle.BattleContext.OnBattleFinished = () =>
            {
                SetState(GameState.World);
                SceneManager.UnloadSceneAsync("Battle");
                onFinished?.Invoke();
            };
            SceneManager.LoadScene("Battle", LoadSceneMode.Additive);
        }
    }
}
