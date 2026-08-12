using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.Battle
{
    /// <summary>战斗HUD：回合横幅、技能横幅、连击计数、暴击闪屏、结算面板。全程序化UI。</summary>
    public class BattleHud : MonoBehaviour
    {
        private Text _turnBanner;
        private Text _skillBanner;
        private Text _comboCounter;
        private Image _critFlash;
        private GameObject _resultPanel;
        private Canvas _canvas;

        private int _comboShown;
        private float _comboResetAt;

        public static BattleHud Create()
        {
            var go = new GameObject("BattleHud");
            var hud = go.AddComponent<BattleHud>();
            hud.Build();
            return hud;
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            gameObject.AddComponent<GraphicRaycaster>();

            _turnBanner = MakeText("TurnBanner", new Vector2(0, 200), 40, new Color(1, 1, 1, 0));
            _skillBanner = MakeText("SkillBanner", new Vector2(0, 140), 32, new Color(0.9f, 0.85f, 0.4f, 0));
            _comboCounter = MakeText("Combo", new Vector2(320, 60), 48, new Color(1f, 0.55f, 0.1f, 0));

            var flashGo = new GameObject("CritFlash");
            flashGo.transform.SetParent(transform, false);
            _critFlash = flashGo.AddComponent<Image>();
            _critFlash.color = new Color(1, 1, 1, 0);
            _critFlash.raycastTarget = false;
            var rt = (RectTransform)flashGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
        }

        private Text MakeText(string name, Vector2 pos, int size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(600, 80);
            return text;
        }

        public void ShowTurn(int turn)
        {
            _turnBanner.text = $"— 第 {turn} 回合 —";
            StartCoroutine(FadeText(_turnBanner, 0.8f));
        }

        public void ShowSkillBanner(string unitName, string skillName)
        {
            _skillBanner.text = $"{unitName} · {skillName}";
            StartCoroutine(FadeText(_skillBanner, 0.7f));
        }

        public void ShowCombo(int hit)
        {
            _comboShown = hit;
            _comboCounter.text = $"{hit} 连击!";
            _comboCounter.color = new Color(1f, 0.55f, 0.1f, 1f);
            _comboCounter.transform.localScale = Vector3.one * 1.3f;
            _comboResetAt = Time.time + 1.2f;
        }

        public void FlashCrit()
        {
            StopCoroutine(nameof(CritFlashRoutine));
            StartCoroutine(nameof(CritFlashRoutine));
        }

        private IEnumerator CritFlashRoutine()
        {
            _critFlash.color = new Color(1, 1, 1, 0.25f);
            yield return new WaitForSeconds(0.08f);
            _critFlash.color = new Color(1, 1, 1, 0);
        }

        private void Update()
        {
            // 连击计数缓动回正 + 超时消失
            if (_comboCounter.color.a > 0)
            {
                _comboCounter.transform.localScale = Vector3.Lerp(
                    _comboCounter.transform.localScale, Vector3.one, Time.deltaTime * 8f);
                if (Time.time > _comboResetAt)
                {
                    var c = _comboCounter.color;
                    c.a -= Time.deltaTime * 3f;
                    _comboCounter.color = c;
                }
            }
        }

        private IEnumerator FadeText(Text text, float holdTime)
        {
            var c = text.color; c.a = 1; text.color = c;
            yield return new WaitForSeconds(holdTime);
            while (text.color.a > 0)
            {
                c = text.color;
                c.a -= Time.deltaTime * 2.5f;
                text.color = c;
                yield return null;
            }
        }

        public void ShowResult(bool victory, Network.BattleReward reward, Action onClose)
        {
            _resultPanel = new GameObject("ResultPanel");
            _resultPanel.transform.SetParent(transform, false);
            var bg = _resultPanel.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.75f);
            var rt = (RectTransform)_resultPanel.transform;
            rt.sizeDelta = new Vector2(500, 360);

            string body = victory ? "胜  利" : "战  败";
            if (victory && reward != null)
            {
                body += $"\n\n经验 +{reward.exp}    金币 +{reward.gold}";
                if (reward.petExp > 0) body += $"\n宠物经验 +{reward.petExp}";
                if (reward.leveledUp) body += $"\n\n等级提升 → Lv.{reward.newLevel}!";
                if (reward.petLeveledUp) body += "\n宠物升级了!";
                if (reward.items != null)
                    foreach (var item in reward.items)
                    {
                        string itemName = Data.ConfigLoader.Items.TryGetValue(item.itemId, out var def)
                            ? def.name : item.itemId;
                        body += $"\n获得 {itemName} ×{item.quantity}";
                    }
            }

            var textGo = new GameObject("Body");
            textGo.transform.SetParent(_resultPanel.transform, false);
            var text = textGo.AddComponent<Text>();
            text.text = body;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 26;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = victory ? new Color(1f, 0.9f, 0.5f) : new Color(0.8f, 0.8f, 0.8f);
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(460, 260);
            ((RectTransform)textGo.transform).anchoredPosition = new Vector2(0, 30);

            var btnGo = new GameObject("CloseBtn");
            btnGo.transform.SetParent(_resultPanel.transform, false);
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.25f, 0.5f, 0.9f);
            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(() => onClose?.Invoke());
            var btnRt = (RectTransform)btnGo.transform;
            btnRt.anchoredPosition = new Vector2(0, -140);
            btnRt.sizeDelta = new Vector2(180, 50);

            var btnTextGo = new GameObject("Label");
            btnTextGo.transform.SetParent(btnGo.transform, false);
            var btnText = btnTextGo.AddComponent<Text>();
            btnText.text = "确 定";
            btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnText.fontSize = 24;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;
            ((RectTransform)btnTextGo.transform).sizeDelta = new Vector2(180, 50);
        }
    }
}
