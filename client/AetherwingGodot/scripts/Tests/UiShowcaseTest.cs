using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 补验之前未亲眼截图的 UI：对话框 / 宠物面板 / 变身面板。
    /// 依次打开各 UI 并截图到 user://ui_*.png。运行：godot --path . scenes/UiShowcaseTest.tscn
    /// </summary>
    public partial class UiShowcaseTest : Node3D
    {
        private bool _ready;
        private int _stage;
        private double _t;

        public override async void _Ready()
        {
            ApiClient.BaseUrl = "http://localhost:5000";
            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败"); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;
            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var s = GameManager.Instance.Session;
            s.UserId = login.data.userId; s.Character = detail.data;
            await s.RefreshAll();

            AddChild(new MapBootstrap { MapId = detail.data.currentMapId });
            _ready = true;
        }

        public override void _Process(double delta)
        {
            if (!_ready) return;
            _t += delta;

            // 每 1.3s 推进一个阶段：开 UI → 下一帧截图 → 关 UI
            if (_t < 1.0) return;
            _t = 0;

            switch (_stage)
            {
                case 0: // 对话框
                    var npc = new List<NpcConfig>(ConfigLoader.Npcs.Values)[0];
                    DialoguePanel.Show(npc.name, npc.defaultDialogue ?? new List<string> { "你好，旅人。" }, null);
                    break;
                case 1: Shot("dialogue"); break;
                case 2: PetPanel.Toggle(); break;          // 对话框还在底层，宠物面板在上层
                case 3: Shot("pet"); break;
                case 4: PetPanel.Toggle(); MorphPanel.Toggle(); break;
                case 5: Shot("morph"); break;
                case 6: MorphPanel.Toggle(); QuestPanel.Toggle(); break;
                case 7: Shot("quest"); break;
                case 8: GetTree().Quit(0); break;
            }
            _stage++;
        }

        private void Shot(string tag)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng($"user://ui_{tag}.png");
            GD.Print($"[UiShot] {tag} 已截图");
        }
    }
}
