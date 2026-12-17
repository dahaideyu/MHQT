using System.Collections.Generic;
using Godot;

namespace Aetherwing.Godot.Data
{
    /// <summary>
    /// 按 appearanceId / itemDefId 从 res://art 加载正式美术 Texture2D（对应 Unity 版 SpriteLoader）。
    /// 命名规则(见 docs/art-manifest.json): 文件名 = 配置表 appearanceId；道具图标 = icon_{itemDefId}。
    /// 阶段2：仅 Load/LoadAppearance/LoadItemIcon（加载 logo 等）。
    /// 阶段3 再补世界空间公告板 / 背景幕布。
    /// </summary>
    public static class SpriteLoader
    {
        private static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        /// <summary>按 appearanceId 加载（前缀决定目录）。空/未知返回 null。</summary>
        public static Texture2D LoadAppearance(string appearanceId)
        {
            if (string.IsNullOrEmpty(appearanceId)) return null;
            string dir = DirForAppearance(appearanceId);
            return dir == null ? null : Load(dir, appearanceId);
        }

        /// <summary>依次尝试多个 appearanceId，返回第一个加载成功的纹理（时装美术缺失时回退职业立绘用）。</summary>
        public static Texture2D LoadFirstAppearance(params string[] appearanceIds)
        {
            foreach (var id in appearanceIds)
            {
                var tex = LoadAppearance(id);
                if (tex != null) return tex;
            }
            return null;
        }

        /// <summary>
        /// 动画 sprite sheet：art/&lt;Dir&gt;/&lt;appearanceId&gt;_&lt;anim&gt;.png（目录同立绘）。
        /// 命中返回整张平铺多帧纹理（由 SpriteAnimator 按 Hframes/Vframes 切帧播放），无则 null。
        /// </summary>
        public static Texture2D LoadAnimSheet(string appearanceId, string animName)
        {
            if (string.IsNullOrEmpty(appearanceId) || string.IsNullOrEmpty(animName)) return null;
            string dir = DirForAppearance(appearanceId);
            // 动画 sheet 是可选资源（多数 NPC / idle 无 sheet，设计如此走程序化起伏），
            // 缺失静默返回 null，不复用会 PushWarning 的 Load——否则每个 NPC 建图都刷一条警告。
            return dir == null ? null : Load(dir, appearanceId + "_" + animName, silent: true);
        }

        /// <summary>道具图标：Items/icon_{itemDefId}。</summary>
        public static Texture2D LoadItemIcon(string itemDefId)
        {
            if (string.IsNullOrEmpty(itemDefId)) return null;
            return Load("Items", "icon_" + itemDefId);
        }

        /// <summary>按目录 + 文件名(无扩展名)加载，结果缓存。找不到返回 null。</summary>
        public static Texture2D Load(string category, string name) => Load(category, name, silent: false);

        /// <summary>同上，但 silent=true 时不打印未找到警告（用于可选资源如动画 sheet）。</summary>
        public static Texture2D Load(string category, string name, bool silent)
        {
            string key = category + "/" + name;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            Texture2D tex = null;
            foreach (var ext in new[] { ".png", ".jpg" })
            {
                string path = $"res://art/{category}/{name}{ext}";
                if (ResourceLoader.Exists(path))
                {
                    tex = GD.Load<Texture2D>(path);
                    if (tex != null) break;
                }
            }

            if (tex == null && !silent) GD.PushWarning($"[SpriteLoader] 未找到美术资源: art/{key}");
            _cache[key] = tex;
            return tex;
        }

        // ─────────────────────────────────────────────────────────────────
        // 阶段3：世界空间立绘（Sprite3D 公告板）+ 远景幕布
        // 对应 Unity 版 CreateWorldSprite(BoxCollider 空根 + Sprite 子物体) /
        //          CreateCameraBackdrop(相机正前方铺满幕布)。
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// 世界空间立绘：全朝向相机公告板（Q 版 MMO 标准做法）。
        /// FixedY 直立版在 45° 俯视相机的画面近处/边缘会被垂直透视压扁（bug-160），
        /// 全 billboard 在任何屏幕位置都不变形。height = 期望的世界高度（米）。
        /// </summary>
        public static Sprite3D CreateWorldSprite(Node3D parent, Texture2D tex, float height)
        {
            var s = new Sprite3D
            {
                Texture = tex ?? Fallback(),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Shaded = false,
                DoubleSided = true,
                AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
            };
            parent.AddChild(s);
            var t = s.Texture;
            float texH = t != null ? t.GetHeight() : 0;
            s.PixelSize = texH > 0 ? height / texH : 0.01f;
            return s;
        }

        /// <summary>
        /// 远景幕布：作为相机子物体挂在正前方 distance 处、按 fov 缩放铺满视野的非公告板 Sprite3D。
        /// 因为是最远的物体，所有 3D 实体都会画在它前面（等价 Unity sortingOrder=-100）。
        /// </summary>
        public static Sprite3D CreateCameraBackdrop(Camera3D cam, Texture2D tex, float distance)
        {
            if (tex == null) return null;
            var s = new Sprite3D
            {
                Texture = tex,
                Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
                Shaded = false,
                DoubleSided = true,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
            };
            cam.AddChild(s);
            s.Position = new Vector3(0, 0, -distance); // 相机看向 -Z，放正前方
            float viewH = 2f * distance * Mathf.Tan(Mathf.DegToRad(cam.Fov) / 2f) * 1.15f; // 略过扫，避免露边
            float texH = tex.GetHeight();
            s.PixelSize = texH > 0 ? viewH / texH : 0.01f;
            return s;
        }

        private static Texture2D _fallback;
        internal static Texture2D Fallback()
        {
            if (_fallback != null) return _fallback;
            var img = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8);
            img.Fill(new Color(1f, 0f, 1f, 0.85f));
            _fallback = ImageTexture.CreateFromImage(img);
            return _fallback;
        }

        private static string DirForAppearance(string id)
        {
            if (id.StartsWith("app_class_")) return "Classes";
            if (id.StartsWith("app_pet_")) return "Pets";
            if (id.StartsWith("app_mob_") || id.StartsWith("app_sum_")) return "Monsters";
            if (id.StartsWith("app_morph_")) return "Morphs";
            if (id.StartsWith("app_npc_")) return "Npcs";
            if (id.StartsWith("app_fashion_")) return "Fashions";
            if (id.StartsWith("app_sect_")) return "Sects";
            return null;
        }
    }
}
