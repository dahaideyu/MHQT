using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.Battle
{
    /// <summary>
    /// 战斗单位表现：按 appearanceId 加载的世界空间 Sprite 立绘（公告板）+ 头顶血条 + 飘字挂点。
    /// 美术经 SpriteLoader 加载，单位/血条仍全程序化生成；换美术只需替换 Assets/Art 下对应文件。
    /// </summary>
    public class BattleUnitView : MonoBehaviour
    {
        public string UnitId { get; private set; }
        public string UnitName { get; private set; }
        public int Team { get; private set; }

        private int _hp, _maxHp;
        private Slider _hpBar;
        private Text _nameLabel;
        private Transform _body;
        private SpriteRenderer _bodyRenderer;
        private Data.SpriteBillboard _billboard;
        private Vector3 _basePos;

        public static BattleUnitView Create(ReportUnit data, int slotIndex)
        {
            var go = new GameObject($"Unit_{data.unitId}");
            var view = go.AddComponent<BattleUnitView>();
            view.UnitId = data.unitId;
            view.UnitName = data.name;
            view.Team = data.team;
            view._hp = data.hp;
            view._maxHp = Mathf.Max(1, data.maxHp);

            // 站位：我方左列，敌方右列，纵向错开
            float xSide = data.team == 0 ? -4f : 4f;
            go.transform.position = new Vector3(xSide, 0, (slotIndex - 1) * 2.2f);
            view._basePos = go.transform.position;

            // 正式美术：按 appearanceId 加载立绘/怪物图，做成世界空间 Sprite 公告板。
            // 敌方水平翻转，朝向我方一侧。
            var sprite = Data.SpriteLoader.LoadAppearance(data.appearanceId);
            var body = Data.SpriteLoader.CreateWorldSprite(go.transform, sprite,
                worldHeight: 2.6f, billboard: true, flipX: data.team == 1);
            body.name = "Body";
            body.transform.localPosition = new Vector3(0, 1.3f, 0);
            view._body = body.transform;
            view._bodyRenderer = body.GetComponent<SpriteRenderer>();
            view._billboard = body.GetComponent<Data.SpriteBillboard>();

            view.CreateOverheadUi();
            return view;
        }

        private void CreateOverheadUi()
        {
            var canvasGo = new GameObject("Overhead");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0, 2.4f, 0);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.transform.localScale = Vector3.one * 0.01f;
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(200, 60);

            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(canvasGo.transform, false);
            _nameLabel = nameGo.AddComponent<Text>();
            _nameLabel.text = UnitName;
            _nameLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _nameLabel.fontSize = 24;
            _nameLabel.alignment = TextAnchor.MiddleCenter;
            _nameLabel.color = Color.white;
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchoredPosition = new Vector2(0, 18);
            nameRt.sizeDelta = new Vector2(200, 30);

            // 简易血条：背景 + 填充
            var barBg = new GameObject("HpBg");
            barBg.transform.SetParent(canvasGo.transform, false);
            var bgImg = barBg.AddComponent<Image>();
            bgImg.color = new Color(0, 0, 0, 0.6f);
            var bgRt = (RectTransform)barBg.transform;
            bgRt.anchoredPosition = new Vector2(0, -8);
            bgRt.sizeDelta = new Vector2(160, 14);

            var barGo = new GameObject("HpBar");
            barGo.transform.SetParent(barBg.transform, false);
            _hpBar = barGo.AddComponent<Slider>();
            _hpBar.transition = Selectable.Transition.None;
            _hpBar.interactable = false;
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = Vector2.zero;
            barRt.anchorMax = Vector2.one;
            barRt.sizeDelta = Vector2.zero;

            var fillArea = new GameObject("Fill");
            fillArea.transform.SetParent(barGo.transform, false);
            var fillImg = fillArea.AddComponent<Image>();
            fillImg.color = Team == 0 ? new Color(0.3f, 0.9f, 0.4f) : new Color(0.95f, 0.5f, 0.2f);
            var fillRt = (RectTransform)fillArea.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;
            _hpBar.fillRect = fillRt;
            _hpBar.minValue = 0;
            _hpBar.maxValue = 1;
            _hpBar.value = (float)_hp / _maxHp;
        }

        // ── 表现接口 ──

        public void PlayAttackPose()
        {
            // 占位：朝敌方前倾一步
            float dir = Team == 0 ? 1f : -1f;
            transform.position = _basePos + new Vector3(dir * 0.8f, 0, 0);
        }

        public void ResetPose() => transform.position = _basePos;

        public void ApplyDamage(int amount, bool isCrit, bool isDot = false)
        {
            _hp = Mathf.Max(0, _hp - amount);
            _hpBar.value = (float)_hp / _maxHp;
            DamagePopup.Spawn(transform.position + Vector3.up * 2.2f,
                amount.ToString(),
                isCrit ? DamagePopup.Style.Crit : isDot ? DamagePopup.Style.Dot : DamagePopup.Style.Normal);
            StartCoroutine(HitShake());
        }

        public void ApplyHeal(int amount)
        {
            _hp = Mathf.Min(_maxHp, _hp + amount);
            _hpBar.value = (float)_hp / _maxHp;
            DamagePopup.Spawn(transform.position + Vector3.up * 2.2f,
                "+" + amount, DamagePopup.Style.Heal);
        }

        public void ShowBuffIcon(string buffId, bool applied)
        {
            // 占位：用状态文字代替图标
            ShowStatusText((applied ? "+" : "-") + ShortBuffName(buffId));
        }

        public void ShowStatusText(string text)
        {
            DamagePopup.Spawn(transform.position + Vector3.up * 2.6f, text, DamagePopup.Style.Status);
        }

        public IEnumerator PlayDeath()
        {
            // 倒地表现：解除公告板朝向锁定，原地缩小 + 淡出（Sprite 用透明度过渡更自然）。
            if (_billboard != null) _billboard.enabled = false;
            float t = 0;
            Vector3 startScale = _body.localScale;
            Color baseColor = _bodyRenderer != null ? _bodyRenderer.color : Color.white;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                float k = t / 0.4f;
                _body.localScale = Vector3.Lerp(startScale, startScale * 0.35f, k);
                if (_bodyRenderer != null)
                    _bodyRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b,
                        Mathf.Lerp(1f, 0f, k));
                yield return null;
            }
            _body.gameObject.SetActive(false);
        }

        private IEnumerator HitShake()
        {
            var origin = transform.position;
            for (int i = 0; i < 4; i++)
            {
                transform.position = origin + (Vector3)(Random.insideUnitCircle * 0.12f);
                yield return new WaitForSeconds(0.03f);
            }
            transform.position = origin;
        }

        private static string ShortBuffName(string buffId)
        {
            if (string.IsNullOrEmpty(buffId)) return "";
            if (buffId.Contains("atk")) return "攻击";
            if (buffId.Contains("def")) return "防御";
            if (buffId.Contains("speed")) return "速度";
            if (buffId.Contains("crit")) return "暴击";
            if (buffId.Contains("poison")) return "中毒";
            if (buffId.Contains("stun")) return "眩晕";
            return "状态";
        }
    }
}
