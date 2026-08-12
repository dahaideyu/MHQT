using System;
using System.Threading.Tasks;
using Godot;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段1 自验脚本：用 Godot headless 真连后端，验证网络层 + 配置加载。
    /// 运行：godot --headless --path . -s scripts/Tests/SmokeTest.cs
    /// 需要后端已在 http://localhost:5000 运行。
    /// </summary>
    public partial class SmokeTest : SceneTree
    {
        public override void _Initialize()
        {
            GD.Print("================ Godot 客户端阶段1自验 ================");
            RunAsync();
        }

        private async void RunAsync()
        {
            int pass = 0, fail = 0;
            void Check(bool ok, string name, string detail = "")
            {
                if (ok) { pass++; GD.Print($"[PASS] {name} {detail}"); }
                else { fail++; GD.PrintErr($"[FAIL] {name} {detail}"); }
            }

            try
            {
                // 1) 配置加载（res://configs）
                ConfigLoader.LoadAll();
                Check(ConfigLoader.Loaded, "配置加载",
                    $"职业{ConfigLoader.Classes.Count} 技能{ConfigLoader.Skills.Count} 任务{ConfigLoader.Quests.Count} 地图{ConfigLoader.Maps.Count}");
                Check(ConfigLoader.Classes.ContainsKey("warrior"), "配置含 warrior 职业",
                    ConfigLoader.Classes.TryGetValue("warrior", out var w) ? w.name : "");

                // 2) 登录 demo/demo123
                ApiClient.BaseUrl = "http://localhost:5000";
                var login = await GameApi.Login("demo", "demo123");
                Check(login.Ok, "登录 demo/demo123", $"code={login.code} userId={login.data?.userId}");
                Check(login.Ok && !string.IsNullOrEmpty(login.data?.token), "返回 JWT token",
                    $"len={login.data?.token?.Length}");

                if (login.Ok)
                {
                    ApiClient.Token = login.data.token;

                    // 3) 角色列表
                    var chars = await GameApi.ListCharacters();
                    Check(chars.Ok, "角色列表", $"code={chars.code} count={chars.data?.Count}");
                    if (chars.Ok && chars.data.Count > 0)
                    {
                        var c = chars.data[0];
                        Check(true, "首个角色", $"{c.name} {c.classId} Lv{c.level} @{c.currentMapId}");

                        // 4) 选角 → 角色详情
                        var detail = await GameApi.SelectCharacter(c.id);
                        Check(detail.Ok, "选角进入", $"HP={detail.data?.stats?.maxHp} 金币={detail.data?.gold}");

                        // 5) 飞宠列表
                        var pets = await GameApi.ListPets(c.id);
                        Check(pets.Ok, "飞宠列表", $"count={pets.data?.Count}");

                        // 6) 背包
                        var inv = await GameApi.GetInventory(c.id);
                        Check(inv.Ok, "背包查询", $"格数={inv.data?.Count}");
                    }
                }
            }
            catch (Exception ex)
            {
                fail++;
                GD.PrintErr($"[EXCEPTION] {ex.Message}\n{ex.StackTrace}");
            }

            GD.Print($"================ 自验结果: {pass} 通过 / {fail} 失败 ================");
            Quit(fail == 0 ? 0 : 1);
        }
    }
}
