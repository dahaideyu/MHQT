using System.Collections.Generic;
using Godot;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 地图装饰摆放器。装饰来源两套管线，Place() 里按优先级选择：
    /// ① 2.5D Q 版贴图 → art/environment_q（跟角色/NPC 同一套 SpriteLoader.CreateWorldSprite
    ///    billboard 机制，2026-07-21 用户定调场景也要 2.5D 化后新增，优先命中）；
    /// ② 3D 模型回退 → art/tsm_placeholder（老 FBX，Unshaded+AlphaScissor 修正）或
    ///    `hex:` 前缀 → art/environment/kaykit_hex（KayKit CC0，gltf 受光材质）——
    ///    仅当某个装饰还没出 2D 图时兜底，出全后这条路径应逐渐停用。
    /// 摆放：3D 按 AABB 最大维度归一化到目标尺寸、2D 按贴图高度换算，底部都贴地；装饰不加碰撞体。
    /// </summary>
    public static class MapDecorator
    {
        private const string Dir = "res://art/tsm_placeholder/";
        private const string HexDir = "res://art/environment/kaykit_hex/";
        private const string Q2DDir = "res://art/environment_q/";

        // (模型文件名不含扩展, x, z, 目标最大尺寸, y旋转角)
        private static readonly (string m, float x, float z, float h, float r)[] StarterVillage =
        {
            // 村庄建筑群（避开 NPC(2,3)(-4,6)(18,1)、怪点(12,8)(16,-6)、传送门(20,0)）
            ("taoyuanzhen_cunzhangzhai_01", -2f, 13f, 7f, 180f),
            ("putongminju",                  8f,  9f, 6f, 200f),
            ("putongminju",                 -9f, -5f, 6f,  30f),
            ("taoyuanjiaowai_maocaowu_01", -13f,  7f, 5f, 150f),
            ("xiaotingzi",                   5f, -11f, 5.5f, 0f),
            ("taoyuanzhen_paifang",         22.5f, 0f, 7f, 90f),   // 村东门楼，正对传送小径
            ("taoyuanjiaowai_shuiche_002", -21f, 15f, 8f,  60f),
            // 小件装饰
            ("shibei_Forest_D01",            3.5f, 5.5f, 2.2f, 190f),
            ("mudeng_Forest_Z01",           -1f,  4.5f, 2.2f, 0f),
            ("mudeng_Forest_Z01",            6f,  6f,  2.2f, 0f),
            ("mudeng_Forest_Z01",           13f,  2f,  2.2f, 0f),
            ("shuigang_Forest_X01",          9.5f, 10.5f, 1.2f, 0f),
            ("jitan_01",                    -9f, 15f, 3f, 0f),
            ("shibei_Forest_D01",           17f,  4f, 2.5f, 160f),
            ("tanwei_01",                    6f, 11f, 2.5f, 210f),
            ("denglong",                    21f,  1.8f, 2.4f, 0f),
            ("denglong",                    21f, -1.8f, 2.4f, 0f),
            // 村外树木环带
            ("tys_dashu_01",               -16f, -11f, 12f, 0f),
            ("tys_dashu_01",               -20f,  8f, 11f, 40f),
            ("tys_dashu_01",                14f, 16f, 11f, 120f),
            ("taohuashu_jiaowai_D01",       -6f, 19f,  8f, 0f),
            ("taohuashu_jiaowai_D01",       20f, 12f,  8f, 70f),
            ("tyz_liushu",                  25f, -10f,  9f, 0f),
            ("tyz_liushu",                 -24f, -2f,  9f, 200f),
            ("taohuashu_jiaowai_D01",        8f, -17f,  8f, 90f),
            // 花草灌木
            ("guanmu_daguanshu",           -10f,  0f, 1.6f, 0f),
            ("guanmu_cao_01",                4f, -5f, 1.2f, 0f),
            ("huacao11",                     0f,  8f, 0.8f, 0f),
            ("huacao12",                    -6f,  2f, 0.8f, 0f),
            ("xiangrikui_Forest_X01",       10f, 13f, 1.6f, 0f),
            ("zisexiaohua_jiaowai_X01",    -14f, 12f, 0.8f, 0f),
            ("huacao11",                    15f, -3f, 0.8f, 0f),
            // 山石
            ("shanshi_zhongxing02",         18f, -12f, 2.5f, 0f),
            ("shanshi_zhongxing01",        -18f, 17f, 3f, 0f),
        };

        private static readonly (string m, float x, float z, float h, float r)[] Wildfield =
        {
            // 游侠营地（NPC ranger 在 (-14,2)）
            ("taoyuanjiaowai_maocaowu_01", -16f,  6f, 5f, 160f),
            ("tanwei_01",                  -12f, -2f, 2.5f, 180f),
            ("shibei_Forest_D01",          -20f, -3f, 2.5f, 0f),
            ("mudeng_Forest_Z01",          -14f,  4.5f, 2.2f, 0f),
            // 原野树木（避开怪点带 x=-8..34）
            ("tys_dashu_01",               -10f, -14f, 13f, 0f),
            ("shu_jiaowai_D01",             -2f, 16f, 11f, 0f),
            ("shu_jiaowai_D02",              6f, -16f, 11f, 60f),
            ("tyz_liushu",                  18f, 14f, 10f, 0f),
            ("taohuashu_jiaowai_D01",       26f, -18f,  8f, 0f),
            ("shu_jiaowai_D03",             36f,  8f, 11f, 150f),
            ("shu_jiaowai_D01",            -16f, 12f, 10f, 220f),
            // 山石
            ("shanshi_zhongxing01",          4f, 12f, 4f, 0f),
            ("shanshi_zhongxing02",         20f, -16f, 5f, 80f),
            ("shanshi_zhongxing01",         12f, -2f, 1.8f, 0f),
            ("shanshi_zhongxing02",         30f,  4f, 2.2f, 140f),
            // 灌木花草
            ("guanmu_daguanshu",            -6f, -6f, 1.8f, 0f),
            ("guanmu_daguanshu",            16f, 10f, 1.8f, 0f),
            ("guanmu_daguanshu",            26f,  6f, 1.8f, 0f),
            ("guanmu_cao_01",              -12f,  8f, 1.3f, 0f),
            ("guanmu_cao_01",                8f, -10f, 1.3f, 0f),
            ("huacao11",                    -4f,  6f, 0.9f, 0f),
            ("huacao12",                    12f, 12f, 0.9f, 0f),
            ("xiangrikui_Forest_X01",       -8f, 14f, 1.6f, 0f),
            ("zisexiaohua_jiaowai_X01",     24f, -6f, 0.9f, 0f),
            ("huacao12",                    32f, -10f, 0.9f, 0f),
        };

        private static readonly (string m, float x, float z, float h, float r)[] MainCity =
        {
            // 城邦主体（zhucheng 生态；NPC(3,-8)(-6,-5)(8,2)、传送门(0,-20)、出生(0,-15)）
            ("zhucheng/chengmen_zhucheng_01",        0f, -20.75f, 7.7f, 0f),   // 城门
            ("zhucheng/mzhudian_zhucheng",           0f,  13f, 13f, 180f), // 主殿
            ("zhucheng/tongyouminju_zhucheng_01",  -12f,   2f, 7f,  90f),
            ("zhucheng/tongyouminju_zhucheng_02",   12f,  -4f, 7f, 270f),
            ("zhucheng/tongyouminju_zhucheng_03",   13f,   7f, 7f, 250f),
            ("zhucheng/zahuopu_zhucheng_01",        -9.8f, -8.6f, 5.7f, 60f),  // 商人身后的杂货铺
            // Both sections meet behind the gate, leaving the portal point unchanged.
            ("chengtian_gallery",                   -7.20f, -21.9f, 4.04f, 0f),
            ("chengtian_gallery",                    7.20f, -21.9f, 4.04f, 0f),
            ("zhucheng/cao_zhucheng_01",           -4.8f, -19.6f, 1.08f, 0f),
            ("zhucheng/cao_zhucheng_01",            4.8f, -19.6f, 1.08f, 0f),
            ("guanmu_cao_01",                       -9.3f, -19.5f, 1.22f, 0f),
            ("guanmu_cao_01",                        9.3f, -19.5f, 1.22f, 0f),
            ("huacao11",                           -10.2f, -14.2f, 0.86f, 0f),
            ("huacao12",                             8.9f, -12.9f, 0.95f, 0f),
            ("guanmu_cao_01",                        9.8f, -12.1f, 1.18f, 0f),
            ("huacao11",                             5.8f, -11.4f, 0.62f, 0f),
            ("huacao12",                            -6.9f, -11.7f, 0.7f, 0f),
            // A canopy beyond the gate and low planters frame the central route.
            ("zhucheng/dashu_zhucheng_01_01",       -7f, -20.0f, 5.3f, 0f),
            ("zhucheng/dashu_zhucheng_01_01",        7f, -20.0f, 5.3f, 0f),
            ("taohuashu_jiaowai_D01",              -12f, -17.6f, 7.2f, 0f),
            ("taohuashu_jiaowai_D01",                11.8f, -12.5f, 5.6f, 0f),
            ("zhucheng/shuichi_zhucheng_01",         -8.25f, -13.6f, 3.4f, 0f),
            ("zhucheng/huatan_zhucheng_01",        -5.8f, -12.8f, 1.8f, 0f),
            ("zhucheng/huatan_zhucheng_01",         5.8f, -12.8f, 1.8f, 0f),
            ("taohuashu_jiaowai_D01",               -15f, -6.5f, 7.5f, 0f),
            ("zhucheng/huatan_zhucheng_01",         9.5f, -5f, 1.9f, 0f),
            // 广场与街道
            ("zhucheng/guangchangdiaoxiang_zhucheng_01", 0f, 1f, 5f, 180f), // 广场雕像
            ("zhucheng/zhuangshizhuzi_zhucheng_01", -4f, -16f, 5f, 0f),
            ("zhucheng/zhuangshizhuzi_zhucheng_01",  4f, -16f, 5f, 0f),
            ("zhucheng/denglong_zhucheng_01",       -3.6f, -11.1f, 2.5f, 0f),
            ("zhucheng/denglong_zhucheng_01",        3.6f, -11.1f, 2.5f, 0f),
            ("zhucheng/qizi_zhucheng_01",           -6.25f, -16.1f, 3.75f, 0f),
            ("zhucheng/qizi_zhucheng_01",            6.25f, -16.1f, 3.75f, 0f),
            ("zhucheng/wuqitan_zhucheng_01",         6f,  -9f, 3f, 200f),  // 队长旁的兵器摊
            ("zhucheng/zahuotansan_zhucheng_01",    -8.0f, -4.3f, 3.1f, 30f),
            ("zhucheng/xianglu_zhucheng_01",         0f,   8f, 2.5f, 0f),  // 主殿前香炉
            ("zhucheng/yuanxinghuatan_zhucheng_01", -6f,   3f, 3f, 0f),
            ("zhucheng/huatan_zhucheng_01",          7f,  -2f, 3f, 0f),
            ("zhucheng/shuichi_zhucheng_01",        10f,  10f, 5f, 0f),
            ("zhucheng/gonggaopai_zhucheng_01",      5f,  -6f, 2.6f, 180f),
            // 城内绿化
            ("zhucheng/rongshu_zhucheng_01",        15f, -10f, 9f, 0f),
            ("zhucheng/dashu_zhucheng_01_01",      -14f,  12f, 9f, 0f),
            ("zhucheng/cao_zhucheng_01",             6f,   5f, 1f, 0f),
            ("zhucheng/cao_zhucheng_01",            -8f,   0f, 1f, 0f),
        };

        // 个别模型的表面在 FBX 里没挂任何贴图引用或引用了丢失的 .dds(渲染成白面)，按道具名回填近似贴图
        private static readonly Dictionary<string, string> AlbedoFallback = new()
        {
            ["zhucheng/chengmen_zhucheng_01"] = "zhucheng/tongyouminju_zhucheng_01",
            ["zhucheng/mzhudian_zhucheng"] = "zhucheng/menpai_zhudian",
            // snow 系 FBX 引用 .dds 已在源项目丢失，同名 .tga 回填
            ["snow/jitan_snow_01"] = "snow/jitan_snow_01",
            ["snow/mogu_snow_02"] = "snow/mogu_snow_01",
            ["snow/mogu_snow_03"] = "snow/mogu_snow_01",
            ["snow/mogu_snow_05"] = "snow/mogu_snow_01",
            ["snow/mogu_snow_06"] = "snow/mogu_snow_01",
            ["snow/yiji_snow_01"] = "snow/yiji_snow_01",
            ["snow/yiji_snow_02"] = "snow/yiji_snow_02",
            ["snow/shuzhuang_snow_02"] = "snow/shuzhuang_snow_02",
            ["snow/shugan_snow_01"] = "snow/shugan_snow_01",
        };

        public static void Decorate(Node3D parent, string mapId)
        {
            // 手工布局表 = 精修覆盖（3 张老图）；其余地图走生态模板确定性散布
            var list = mapId switch
            {
                "map_starter" => StarterVillage,
                "map_wildfield" => Wildfield,
                "map_maincity" => MainCity,
                _ => null,
            };
            if (list == null)
            {
                DecorateFromTemplate(parent, mapId);
                return;
            }

            var cache = new Dictionary<string, PackedScene>();
            int placed = 0;
            foreach (var d in list)
                if (Place(parent, cache, d.m, d.x, d.z, d.h, d.r)) placed++;
            GD.Print($"[MapDecorator] {mapId} 装饰 {placed}/{list.Length}");
        }

        /// <summary>
        /// 生态模板散布：以 mapId 哈希为种子生成确定性布局（每次进图一致），
        /// 避让 NPC/怪点/传送门/出生点 3m。新增一张野外图的成本 ≈ maps.json 一条配置。
        /// </summary>
        private static void DecorateFromTemplate(Node3D parent, string mapId)
        {
            if (!Data.ConfigLoader.Maps.TryGetValue(mapId, out var map)) return;
            string biome = BiomeLibrary.Of(map);
            if (!Data.ConfigLoader.DecorTemplates.TryGetValue(biome, out var tpl) || tpl.scatter == null)
                return;

            // 避让点：NPC、怪点、传送门、出生点
            var avoid = new List<Vector2>();
            const float avoidRadius = 3f;
            if (map.npcs != null)
                foreach (var id in map.npcs)
                    if (Data.ConfigLoader.Npcs.TryGetValue(id, out var npc))
                        avoid.Add(new Vector2(npc.position.x, npc.position.z));
            if (map.monsterSpawns != null)
                foreach (var sp in map.monsterSpawns) avoid.Add(new Vector2(sp.x, sp.z));
            if (map.portals != null)
                foreach (var p in map.portals) avoid.Add(new Vector2(p.x, p.z));
            if (map.spawnPoint != null) avoid.Add(new Vector2(map.spawnPoint.x, map.spawnPoint.z));

            // 行走走廊：出生点 ↔ 各传送门连线两侧留空（玩家实际路径不被树冠遮挡）
            var corridors = new List<(Vector2 a, Vector2 b)>();
            if (map.spawnPoint != null && map.portals != null)
            {
                var spawn = new Vector2(map.spawnPoint.x, map.spawnPoint.z);
                foreach (var p in map.portals)
                    corridors.Add((spawn, new Vector2(p.x, p.z)));
            }

            // 确定性种子：mapId 稳定哈希（string.GetHashCode 跨运行不稳定，手写 FNV-1a）
            var rng = new System.Random(StableHash(mapId));
            var cache = new Dictionary<string, PackedScene>();
            var placedPts = new List<Vector2>();
            int placed = 0, total = 0;

            // 在 (targetX,targetZ) 附近 ±jitter 范围内重掷最多 24 次找合法点位并放置；hero/mirror 模式共用。
            // 次数比原版随机撒点的 12 次更多——hero 单点位没有"整块矩形"里挑地方的余地，全靠抖动碰运气。
            bool TryPlaceNear(float targetX, float targetZ, float jitter, string model, float size)
            {
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    float x = targetX + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                    float z = targetZ + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                    var pt = new Vector2(x, z);
                    float clearance = avoidRadius + size * 0.45f;
                    bool blocked = false;
                    foreach (var a in avoid)
                        if (pt.DistanceTo(a) < clearance) { blocked = true; break; }
                    if (!blocked)
                        foreach (var (ca, cb) in corridors)
                            if (DistToSegment(pt, ca, cb) < clearance) { blocked = true; break; }
                    if (!blocked)
                        foreach (var pp in placedPts)
                            if (pt.DistanceTo(pp) < 2f) { blocked = true; break; }
                    if (blocked) continue;

                    float rot = (float)(rng.NextDouble() * 360.0);
                    if (Place(parent, cache, model, x, z, size, rot))
                    {
                        placedPts.Add(pt);
                        return true;
                    }
                    return false;
                }
                return false;
            }

            foreach (var rule in tpl.scatter)
            {
                if (rule.models == null || rule.models.Count == 0) continue;

                if (rule.mode == "hero")
                {
                    // 单件"焦点"摆放：钉在 (heroX,heroZ) 附近一小圈内，不做整图随机撒点。
                    for (int i = 0; i < rule.count; i++)
                    {
                        total++;
                        float size = Mathf.Lerp(rule.sizeMin, rule.sizeMax, (float)rng.NextDouble());
                        string model = rule.models[rng.Next(rule.models.Count)];
                        // 抖动半径按物件尺寸放大一些：大件(桥/门)本身避让半径也大，±1.5m 太容易连续12次都撞线
                        float jitter = Mathf.Max(1.5f, size * 0.3f);
                        if (TryPlaceNear(rule.heroX, rule.heroZ, jitter, model, size)) placed++;
                    }
                    continue;
                }

                if (rule.mode == "mirror")
                {
                    // 沿世界 x=0 对称成对摆放：每对左右独立重试，一侧被挡不影响另一侧。
                    for (int i = 0; i < rule.count; i++)
                    {
                        float z = rule.mirrorZ + i * rule.mirrorSpacing;
                        string leftModel = rule.models[0];
                        string rightModel = rule.models.Count > 1 ? rule.models[1] : rule.models[0];

                        total++;
                        float sizeL = Mathf.Lerp(rule.sizeMin, rule.sizeMax, (float)rng.NextDouble());
                        if (TryPlaceNear(-rule.mirrorX, z, 1f, leftModel, sizeL)) placed++;

                        total++;
                        float sizeR = Mathf.Lerp(rule.sizeMin, rule.sizeMax, (float)rng.NextDouble());
                        if (TryPlaceNear(rule.mirrorX, z, 1f, rightModel, sizeR)) placed++;
                    }
                    continue;
                }

                // "random"（默认/留空）：原有纯随机撒点逻辑，逐字不变
                for (int i = 0; i < rule.count; i++)
                {
                    total++;
                    // 最多重掷 12 次找合法点位
                    for (int attempt = 0; attempt < 12; attempt++)
                    {
                        float x = Mathf.Lerp(rule.xMin, rule.xMax, (float)rng.NextDouble());
                        float z = Mathf.Lerp(rule.zMin, rule.zMax, (float)rng.NextDouble());
                        float size = Mathf.Lerp(rule.sizeMin, rule.sizeMax, (float)rng.NextDouble());
                        var pt = new Vector2(x, z);
                        // 大型物按自身尺寸放大避让半径（树冠会盖住出生点/NPC/道路）
                        float clearance = avoidRadius + size * 0.45f;
                        bool blocked = false;
                        foreach (var a in avoid)
                            if (pt.DistanceTo(a) < clearance) { blocked = true; break; }
                        if (!blocked)
                            foreach (var (ca, cb) in corridors)
                                if (DistToSegment(pt, ca, cb) < clearance) { blocked = true; break; }
                        if (!blocked)
                            foreach (var pp in placedPts)
                                if (pt.DistanceTo(pp) < 2f) { blocked = true; break; }
                        if (blocked) continue;

                        string model = rule.models[rng.Next(rule.models.Count)];
                        float rot = (float)(rng.NextDouble() * 360.0);
                        if (Place(parent, cache, model, x, z, size, rot))
                        {
                            placedPts.Add(pt);
                            placed++;
                        }
                        break;
                    }
                }
            }
            GD.Print($"[MapDecorator] {mapId} 生态模板({biome}) 散布 {placed}/{total}");
        }

        /// <summary>点到线段的最短距离（走廊避让用）。</summary>
        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.LengthSquared();
            if (len2 < 0.0001f) return p.DistanceTo(a);
            float t = Mathf.Clamp((p - a).Dot(ab) / len2, 0f, 1f);
            return p.DistanceTo(a + ab * t);
        }

        /// <summary>FNV-1a 稳定字符串哈希（确定性散布种子用）。</summary>
        private static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        /// <summary>给缺少反照率贴图的表面回填指定贴图（角色 FBX 引用 .fbm 路径丢失时用）。</summary>
        public static void ApplyAlbedo(Node3D root, Texture2D tex)
        {
            if (tex == null) return;
            foreach (var mi in EnumerateMeshes(root))
            {
                if (mi.Mesh == null) continue;
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    if (mi.GetActiveMaterial(i) is StandardMaterial3D mat && mat.AlbedoTexture == null)
                    {
                        mat.AlbedoTexture = tex;
                        // 角色皮肤贴图的 alpha 是遮罩而非镂空，切回不透明，否则被 AlphaScissor 剪碎
                        mat.Transparency = BaseMaterial3D.TransparencyEnum.Disabled;
                    }
            }
        }

        /// <summary>质检用：在指定位置摆一个模型（供 PropShowcaseTest 调用）。</summary>
        public static void DebugPlace(Node3D parent, string model, float x, float z, float size) =>
            Place(parent, new Dictionary<string, PackedScene>(), model, x, z, size, 0);

        // 老 tsm 贴图名 → 原创 art/ground/ 替换名，供尚未直接传原创名的调用方兜底。
        private static readonly Dictionary<string, string> TexReplacements = new()
        {
            ["caodi11"] = "ground_grass", ["caodi12"] = "ground_grass2", ["caoditext2"] = "ground_stone",
        };

        /// <summary>
        /// 加载贴图：art/ground/ 原创 Q 版贴图优先（name 本身就是"ground_xxx"时直接命中，
        /// bug-185 修复），其次查老名字重定向表，最后回退 tsm 占位。
        /// name 为 null 或都不存在时返回 null，调用方自行回退纯色。
        /// </summary>
        public static Texture2D LoadTexture(string name)
        {
            if (name == null) return null;
            string groundPath = $"res://art/ground/{name}.png";
            if (ResourceLoader.Exists(groundPath)) return ResourceLoader.Load<Texture2D>(groundPath);

            if (TexReplacements.TryGetValue(name, out var orig))
            {
                string p = $"res://art/ground/{orig}.png";
                if (ResourceLoader.Exists(p)) return ResourceLoader.Load<Texture2D>(p);
            }
            string path = $"{Dir}{name}.tga";
            return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        }

        private static bool Place(Node3D parent, Dictionary<string, PackedScene> cache,
            string model, float x, float z, float height, float rotDeg)
        {
            // 2.5D Q 版贴图优先：跟角色/NPC 同一套 billboard，找到就不走 3D 加载
            string flatKey = (model.StartsWith("hex:") ? model.Substring(4) : model).Replace("/", "_");
            string q2dPath = $"{Q2DDir}{flatKey}.png";
            if (ResourceLoader.Exists(q2dPath))
            {
                var tex = ResourceLoader.Load<Texture2D>(q2dPath);
                var sprite = Data.SpriteLoader.CreateWorldSprite(parent, tex, height);
                sprite.Position = new Vector3(x, 0, z);
                if (parent is MapBootstrap { MapId: "map_maincity" })
                {
                    sprite.FlipH = (model.Contains("denglong") && x < 0) ||
                        (model.Contains("taohuashu") && x > 0);
                    sprite.Modulate = new Color(0.94f, 0.95f, 0.96f);
                }
                float visibleHeight = height * 0.84f;
                float width = Data.SpriteFootprint.Anchor(sprite, visibleHeight);
                if (parent is MapBootstrap map)
                {
                    float footprint = Mathf.Clamp(width * 0.82f, height * 0.25f, height * 1.35f);
                    if (map.MapId == "map_maincity" && height > 1.2f && model != "chengtian_gallery")
                    {
                        // Cast a soft common shadow towards the lower right.
                        var offset = new Vector3(0.13f, -0.008f, 0.055f) * visibleHeight;
                        offset.Y = -0.008f;
                        Data.SpriteFootprint.AddContact(parent, sprite.Position + offset, footprint * 1.42f, 0.23f);
                    }
                    Data.SpriteFootprint.AddContact(parent, sprite.Position, footprint, 0.39f);
                    if (visibleHeight >= 1.5f) map.TrackForeground(sprite, width, visibleHeight);
                }
                return true;
            }

            bool isHex = model.StartsWith("hex:");
            if (!cache.TryGetValue(model, out var scene))
            {
                string path = isHex ? $"{HexDir}{model.Substring(4)}.gltf" : $"{Dir}{model}.FBX";
                scene = ResourceLoader.Exists(path) ? ResourceLoader.Load<PackedScene>(path) : null;
                cache[model] = scene;
                if (scene == null) GD.PushWarning($"[MapDecorator] 缺少装饰模型 {model}");
            }
            if (scene == null) return false;

            var inst = scene.Instantiate<Node3D>();
            parent.AddChild(inst);
            // KayKit gltf 保持受光材质（靠地图平行光）；tsm 老 FBX 才需要 Unshaded 修正
            if (!NormalizeAndGround(inst, x, z, height, fixMaterials: !isHex)) { inst.QueueFree(); return false; }
            inst.RotationDegrees = new Vector3(0, rotDeg, 0);
            if (AlbedoFallback.TryGetValue(model, out var texName))
                ApplyAlbedo(inst, LoadTexture(texName));
            ToonStyle.ApplyOutline(inst); // 3D 场景卡通化：描边贴近 Q 版角色调性
            return true;
        }

        /// <summary>
        /// 把已入树的模型按 AABB 最大维度归一化到目标尺寸、底部贴地，可选修正材质。
        /// 按最大维度归一化：扁平模型(祭坛/摊位)按直径缩放，避免"高度很小→横向巨大"(bug-046)。
        /// </summary>
        public static bool NormalizeAndGround(Node3D inst, float x, float z, float size, bool fixMaterials = true)
        {
            var aabb = ComputeAabb(inst);
            float maxDim = Mathf.Max(aabb.Size.Y, Mathf.Max(aabb.Size.X, aabb.Size.Z));
            if (maxDim < 0.0001f) return false;

            float scale = size / maxDim;
            inst.Scale = Vector3.One * scale;
            inst.Position = new Vector3(x, -aabb.Position.Y * scale, z); // 底部贴地
            if (fixMaterials) FixMaterials(inst);
            return true;
        }

        /// <summary>合并所有 MeshInstance3D 的包围盒（相对 root 局部空间）。</summary>
        private static Aabb ComputeAabb(Node3D root)
        {
            var inv = root.GlobalTransform.AffineInverse();
            Aabb result = default;
            bool first = true;
            foreach (var mi in EnumerateMeshes(root))
            {
                var box = (inv * mi.GlobalTransform) * mi.GetAabb();
                if (first) { result = box; first = false; }
                else result = result.Merge(box);
            }
            return result;
        }

        private static IEnumerable<MeshInstance3D> EnumerateMeshes(Node node)
        {
            if (node is MeshInstance3D mi) yield return mi;
            foreach (var child in node.GetChildren())
                foreach (var m in EnumerateMeshes(child))
                    yield return m;
        }

        private static void FixMaterials(Node3D root)
        {
            foreach (var mi in EnumerateMeshes(root))
            {
                if (mi.Mesh == null) continue;
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                {
                    if (mi.GetActiveMaterial(i) is not StandardMaterial3D mat) continue;
                    mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
                    mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
                    mat.AlphaScissorThreshold = 0.5f;
                    mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled; // 树叶/花草面片双面
                    // 个别老 FBX 材质 albedo 是纯黑（数据缺陷，Unshaded 下渲染成黑块）→ 重置为白让贴图显色
                    if (mat.AlbedoColor.Luminance < 0.05f)
                        mat.AlbedoColor = Colors.White;
                }
            }
        }
    }
}
