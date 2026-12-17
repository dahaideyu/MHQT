using Godot;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 生态外观表：biome → 地面贴图/回退色/远景幕布。
    /// 消灭 MapBootstrap 按 mapId 的 switch 硬编码——新增一张野外图的成本 ≈ maps.json 一条配置。
    /// </summary>
    public static class BiomeLibrary
    {
        /// <summary>
        /// 地面贴图名（MapDecorator.LoadTexture 可加载的名字；null=用纯色）。
        /// 全部指向 art/ground/ 下的原创 Q 版无缝贴图（2026-07-23 接线修复 bug-185：
        /// village/forest/city 此前一直用 tsm 写实草地/石板 caodi11 等，snow/cave/desert
        /// 虽然填了 ground_xxx 名字，但 LoadTexture 按 tsm 路径+.tga 后缀去找，
        /// 找不到直接回退纯色——这批原创贴图从生成起就从没真正显示过）。
        /// </summary>
        public static string GroundTexture(string biome) => biome switch
        {
            "village" => "ground_grass",
            "forest" => "ground_grass2",
            "city" => "ground_stone",
            "snow" => "ground_snow",
            "cave" => "ground_cave",
            "desert" => "ground_desert",
            _ => "ground_grass2",
        };

        /// <summary>地面贴图缺失时的回退纯色。</summary>
        public static Color GroundColor(string biome) => biome switch
        {
            "village" => new Color(0.45f, 0.62f, 0.35f), // 草绿
            "forest" => new Color(0.55f, 0.58f, 0.32f),  // 原野黄绿
            "city" => new Color(0.55f, 0.55f, 0.6f),     // 城市石灰
            "snow" => new Color(0.85f, 0.88f, 0.93f),    // 雪白泛蓝
            "cave" => new Color(0.33f, 0.31f, 0.36f),    // 洞窟暗岩
            "desert" => new Color(0.8f, 0.7f, 0.48f),    // 沙黄
            _ => new Color(0.5f, 0.58f, 0.35f),
        };

        /// <summary>特定地图的专属幕布图（阶段3 Q版重生成新增的 5 城 + 2 野外概念图），优先于生态默认图。</summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> MapBackdropOverrides = new()
        {
            ["map_maincity"] = "scene_chengnan", // Shared city wall beyond the south gate.
            ["map_chengnan"] = "scene_chengnan",
            ["map_luoxia"] = "scene_luoxia",
            ["map_qingwu"] = "scene_qingwu",
            ["map_yanming"] = "scene_yanming",
            ["map_baitie"] = "scene_baitie",
            ["map_xuanshui"] = "scene_xuanshui",
        };

        /// <summary>远景幕布场景图名（art/Scenes/；null=不挂幕布露背景色）。mapId 命中专属图优先，否则按生态取默认图。</summary>
        public static string Backdrop(string mapId, string biome)
        {
            if (mapId != null && MapBackdropOverrides.TryGetValue(mapId, out var scene)) return scene;
            return biome switch
            {
                "village" => "scene_starter_village",
                "city" => "scene_maincity",
                "cave" => null, // 洞窟直接露幽暗背景色
                _ => "scene_wildfield",
            };
        }

        /// <summary>取地图生态（缺省按 forest 处理）。</summary>
        public static string Of(MapConfig map) =>
            string.IsNullOrEmpty(map?.biome) ? "forest" : map.biome;
    }
}
