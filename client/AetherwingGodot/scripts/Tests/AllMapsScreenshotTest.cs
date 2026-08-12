using System.Collections.Generic;
using System.Linq;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段2 批量截图验收：登录后循环 maps.json 全部地图，逐张在本节点下搭建 → 1.2 秒 → 截图 →
    /// 拆除 → 下一张。产物 user://allmaps/{mapId}.png（拼图后人工/AI 抽查）。
    /// 运行：godot --path . scenes/AllMapsScreenshotTest.tscn （非 headless，需后端在 5000）
    /// TSM_MAPS 环境变量可指定逗号分隔子集。
    /// </summary>
    public partial class AllMapsScreenshotTest : Node3D
    {
        private readonly Queue<string> _pending = new Queue<string>();
        private Node3D _current;
        private string _currentId;
        private double _t;
        private int _done, _total;

        public override async void _Ready()
        {
            GD.Print("[AllMaps] 登录…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;
            await session.RefreshAll();

            DirAccess.MakeDirRecursiveAbsolute("user://allmaps");

            string filter = OS.GetEnvironment("TSM_MAPS");
            var ids = string.IsNullOrEmpty(filter)
                ? ConfigLoader.Maps.Keys.OrderBy(k => k).ToList()
                : filter.Split(',').Select(s => s.Trim()).ToList();
            foreach (var id in ids) _pending.Enqueue(id);
            _total = _pending.Count;
            GD.Print($"[AllMaps] 共 {_total} 张地图");
            NextMap();
        }

        private void NextMap()
        {
            _current?.QueueFree();
            _current = null;
            if (_pending.Count == 0)
            {
                GD.Print($"[AllMaps] 完成 {_done}/{_total}，产物目录: " +
                         ProjectSettings.GlobalizePath("user://allmaps"));
                GetTree().Quit(0);
                return;
            }
            _currentId = _pending.Dequeue();
            _t = 0;
            var root = new Node3D { Name = "Map_" + _currentId };
            AddChild(root);
            root.AddChild(new MapBootstrap { MapId = _currentId });
            _current = root;
        }

        public override void _Process(double delta)
        {
            if (_current == null) return;
            _t += delta;
            if (_t < 1.2) return;

            var img = GetViewport().GetTexture().GetImage();
            var err = img.SavePng($"user://allmaps/{_currentId}.png");
            _done++;
            GD.Print($"[AllMaps] {_done}/{_total} {_currentId} (err={err})");
            NextMap();
        }
    }
}
