using Godot;

namespace Aetherwing.Godot.Core
{
    public enum GameState { Login, CharacterSelect, World, Battle }

    /// <summary>
    /// 全局状态机 + 会话持有者（Godot autoload 单例，对应 Unity 版 GameManager）。
    /// 在 project.godot 的 [autoload] 注册为 "GameManager"。
    /// </summary>
    public partial class GameManager : Node
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Login;
        public Data.PlayerSession Session { get; } = new Data.PlayerSession();

        // 后端地址（与 Unity 客户端、服务端 launchSettings 一致）
        public string ApiBaseUrl = "http://localhost:5000";

        public override void _Ready()
        {
            if (Instance != null) { QueueFree(); return; }
            Instance = this;
            Network.ApiClient.BaseUrl = ApiBaseUrl;
            Data.ConfigLoader.LoadAll();
            GD.Print("[GameManager] 就绪。后端地址: " + ApiBaseUrl);
        }

        public void SetState(GameState state) => State = state;

        /// <summary>进入地图场景：销毁当前场景，程序化搭建 mapId 对应地图（MapBootstrap）。</summary>
        public void EnterMap(string mapId)
        {
            SetState(GameState.World);
            // 延迟切换，避免在按钮/异步回调中途改 CurrentScene
            Callable.From(() => SwapScene(() =>
            {
                var root = new Node3D { Name = "Map" };
                root.AddChild(new Map.MapBootstrap { MapId = mapId });
                return root;
            })).CallDeferred();
        }

        /// <summary>进入战斗场景：切到 Battle 场景，BattleDirector 回放战报；结束后重建地图。</summary>
        public void EnterBattle(Network.BattleResult result, System.Action onFinished)
        {
            SetState(GameState.Battle);
            string mapId = Session.Character?.currentMapId;

            Battle.BattleContext.PendingReportJson = result?.reportJson;
            Battle.BattleContext.PendingReward = result?.reward;
            Battle.BattleContext.PendingCaptureOffer = result?.captureOffer;
            Battle.BattleContext.OnBattleFinished = () =>
            {
                onFinished?.Invoke();   // 刷新会话（经验/金币/掉落）
                EnterMap(mapId);        // 回放结束重建地图（SwapScene 会销毁战斗场景）
            };

            Callable.From(() => SwapScene(() =>
            {
                var root = new Node3D { Name = "Battle" };
                root.AddChild(new Battle.BattleSceneBootstrap());
                return root;
            })).CallDeferred();
        }

        /// <summary>进入交互式战斗场景：BattleDirector 逐回合指令+分段回放；结束后重建地图。</summary>
        public void EnterInteractiveBattle(Network.BattleSession session, System.Action onFinished)
        {
            SetState(GameState.Battle);
            string mapId = Session.Character?.currentMapId;

            Battle.BattleContext.PendingSession = session;
            Battle.BattleContext.OnBattleFinished = () =>
            {
                onFinished?.Invoke();   // 刷新会话（经验/金币/掉落）
                EnterMap(mapId);        // 结束后重建地图（SwapScene 会销毁战斗场景）
            };

            Callable.From(() => SwapScene(() =>
            {
                var root = new Node3D { Name = "Battle" };
                root.AddChild(new Battle.BattleSceneBootstrap());
                return root;
            })).CallDeferred();
        }

        /// <summary>销毁当前 CurrentScene，换成 factory() 产出的新根节点。</summary>
        private void SwapScene(System.Func<Node> factory)
        {
            var tree = GetTree();
            var old = tree.CurrentScene;
            var next = factory();
            tree.Root.AddChild(next);
            tree.CurrentScene = next;
            old?.QueueFree();
        }
    }
}
