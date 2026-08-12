using System.Collections.Generic;
using UnityEngine;

namespace Aetherwing.Client.Data
{
    /// <summary>
    /// 按 appearanceId / itemDefId 从 Assets/Art 加载正式美术 Sprite。
    /// 命名规则(见 docs/art-manifest.json): 文件名 = 配置表 appearanceId；道具图标 = icon_{itemDefId}。
    /// 加载策略：编辑器内直接读 Assets/Art（无需 Resources 目录，便于美术热替换）；
    ///           打包后回退到 Resources/Art。统一走 Texture2D → Sprite.Create，
    ///           因此纹理保持默认导入(Texture2D)即可，不依赖 Sprite 导入设置。
    /// </summary>
    public static class SpriteLoader
    {
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        private static Sprite _placeholder;

        /// <summary>按 appearanceId 加载（前缀决定目录）。空/未知前缀返回占位图。</summary>
        public static Sprite LoadAppearance(string appearanceId)
        {
            if (string.IsNullOrEmpty(appearanceId)) return Placeholder();
            string dir = DirForAppearance(appearanceId);
            return dir == null ? Placeholder() : Load(dir, appearanceId);
        }

        /// <summary>道具图标：Items/icon_{itemDefId}。</summary>
        public static Sprite LoadItemIcon(string itemDefId)
        {
            if (string.IsNullOrEmpty(itemDefId)) return Placeholder();
            return Load("Items", "icon_" + itemDefId);
        }

        /// <summary>按目录 + 文件名(无扩展名)加载，结果缓存。</summary>
        public static Sprite Load(string category, string name)
        {
            string key = category + "/" + name;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            var tex = LoadTexture(category, name);
            var sprite = tex != null
                ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect)
                : Placeholder();

            if (tex == null) Debug.LogWarning($"[SpriteLoader] 未找到美术资源: Art/{key}");
            _cache[key] = sprite;
            return sprite;
        }

        private static Texture2D LoadTexture(string category, string name)
        {
#if UNITY_EDITOR
            foreach (var ext in new[] { ".png", ".jpg" })
            {
                var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                    $"Assets/Art/{category}/{name}{ext}");
                if (tex != null) return tex;
            }
#endif
            return Resources.Load<Texture2D>($"Art/{category}/{name}");
        }

        private static string DirForAppearance(string id)
        {
            if (id.StartsWith("app_class_")) return "Classes";
            if (id.StartsWith("app_pet_")) return "Pets";
            if (id.StartsWith("app_mob_") || id.StartsWith("app_sum_")) return "Monsters";
            if (id.StartsWith("app_morph_")) return "Morphs";
            if (id.StartsWith("app_npc_")) return "Npcs";
            return null;
        }

        private static Sprite Placeholder()
        {
            if (_placeholder != null) return _placeholder;
            var tex = new Texture2D(8, 8);
            var px = new Color[64];
            var fill = new Color(0.5f, 0.5f, 0.55f, 1f);
            for (int i = 0; i < px.Length; i++) px[i] = fill;
            tex.SetPixels(px);
            tex.Apply();
            _placeholder = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
            return _placeholder;
        }

        /// <summary>
        /// 生成一个世界空间 Sprite 子物体，按目标世界高度自动缩放（适配 512/1024/1536 等不同源尺寸）。
        /// </summary>
        public static GameObject CreateWorldSprite(Transform parent, Sprite sprite,
            float worldHeight, bool billboard = true, bool flipX = false)
        {
            var go = new GameObject("Sprite");
            if (parent != null) go.transform.SetParent(parent, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flipX;

            float h = sprite != null ? sprite.bounds.size.y : 0f;
            go.transform.localScale = Vector3.one * (h > 0.0001f ? worldHeight / h : 1f);

            if (billboard) go.AddComponent<SpriteBillboard>();
            return go;
        }

        /// <summary>给相机挂一张"贴相机前方、填满视野"的世界空间背景幕布（2.5D 远景）。</summary>
        public static GameObject CreateCameraBackdrop(Camera cam, Sprite sprite, float distance)
        {
            var go = new GameObject("Backdrop");
            go.transform.SetParent(cam.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -100;
            go.AddComponent<SceneBackdrop>().distance = distance;
            return go;
        }
    }

    /// <summary>让 Sprite 始终水平面向相机（仅绕 Y 轴，保持直立的 2.5D 立绘观感）。</summary>
    public class SpriteBillboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // 与场景里 TextMesh 公告板同约定：forward 对齐相机朝向；此处压平到水平保持直立。
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
        }
    }

    /// <summary>把背景 Sprite 贴在相机正前方 distance 处并缩放到铺满视野（cover）。</summary>
    public class SceneBackdrop : MonoBehaviour
    {
        public float distance = 20f;
        private Camera _cam;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _cam = GetComponentInParent<Camera>();
            if (_cam == null) _cam = Camera.main;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (_cam == null || _sr == null || _sr.sprite == null) return;
            transform.localPosition = new Vector3(0, 0, distance);
            transform.localRotation = Quaternion.identity;
            float h = 2f * distance * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float w = h * _cam.aspect;
            Vector3 b = _sr.sprite.bounds.size;
            if (b.x < 0.0001f || b.y < 0.0001f) return;
            float s = Mathf.Max(w / b.x, h / b.y);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
