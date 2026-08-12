using System.Collections.Generic;
using UnityEngine;

namespace Aetherwing.Client.UI
{
    /// <summary>角色选择 + 创建。</summary>
    public class CharacterSelectPanel : MonoBehaviour
    {
        private RectTransform _box;
        private UnityEngine.UI.InputField _nameInput;
        private string _selectedClassId = "warrior";
        private UnityEngine.UI.Text _status;
        private readonly List<GameObject> _entries = new List<GameObject>();

        public static CharacterSelectPanel Create()
        {
            var canvas = UiFactory.CreateCanvas("CharSelectCanvas");
            var panel = canvas.gameObject.AddComponent<CharacterSelectPanel>();
            panel.Build();
            return panel;
        }

        private async void Build()
        {
            _box = UiFactory.CreatePanel(transform, "Box", new Vector2(900, 620),
                new Color(0.06f, 0.08f, 0.14f, 0.95f));
            UiFactory.CreateText(_box, "选择角色", 36, new Vector2(0, 260), new Vector2(400, 50));
            _status = UiFactory.CreateText(_box, "加载中…", 20, new Vector2(0, -280),
                new Vector2(800, 36), TextAnchor.MiddleCenter, new Color(1f, 0.7f, 0.7f));

            await RefreshList();
            BuildCreateSection();
        }

        private async System.Threading.Tasks.Task RefreshList()
        {
            foreach (var e in _entries) Destroy(e);
            _entries.Clear();

            var resp = await Network.GameApi.ListCharacters();
            if (!resp.Ok) { _status.text = resp.message; return; }
            _status.text = "";

            for (int i = 0; i < resp.data.Count; i++)
            {
                var c = resp.data[i];
                string className = Data.ConfigLoader.Classes.TryGetValue(c.classId, out var cls)
                    ? cls.name : c.classId;
                var entry = UiFactory.CreatePanel(_box, "Char_" + c.id, new Vector2(800, 64),
                    new Color(0.12f, 0.16f, 0.26f));
                entry.anchoredPosition = new Vector2(0, 180 - i * 74);
                _entries.Add(entry.gameObject);

                UiFactory.CreateText(entry, $"{c.name}    {className}  Lv.{c.level}", 24,
                    new Vector2(-120, 0), new Vector2(500, 60), TextAnchor.MiddleLeft);

                int id = c.id;
                UiFactory.CreateButton(entry, "进入游戏", new Vector2(300, 0), new Vector2(140, 48),
                    () => EnterGame(id), new Color(0.85f, 0.6f, 0.2f));
            }
        }

        private void BuildCreateSection()
        {
            UiFactory.CreateText(_box, "—— 创建新角色 ——", 22, new Vector2(0, -60),
                new Vector2(400, 36), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));

            _nameInput = UiFactory.CreateInput(_box, "角色名", new Vector2(-250, -120), new Vector2(280, 48));

            // 职业选择按钮排
            var classes = new[] { "warrior", "mage", "priest", "assassin", "summoner" };
            for (int i = 0; i < classes.Length; i++)
            {
                string classId = classes[i];
                string label = Data.ConfigLoader.Classes.TryGetValue(classId, out var cls) ? cls.name : classId;
                UiFactory.CreateButton(_box, label, new Vector2(-160 + i * 130, -190), new Vector2(120, 44),
                    () =>
                    {
                        _selectedClassId = classId;
                        _status.text = $"已选职业: {label}";
                    }, new Color(0.2f, 0.3f, 0.5f));
            }

            UiFactory.CreateButton(_box, "创建角色", new Vector2(220, -120), new Vector2(160, 48), OnCreate,
                new Color(0.3f, 0.6f, 0.4f));
        }

        private async void OnCreate()
        {
            var resp = await Network.GameApi.CreateCharacter(_nameInput.text.Trim(), _selectedClassId);
            if (!resp.Ok) { _status.text = resp.message; return; }
            _status.text = $"角色「{resp.data.name}」创建成功";
            await RefreshList();
        }

        private async void EnterGame(int characterId)
        {
            var resp = await Network.GameApi.SelectCharacter(characterId);
            if (!resp.Ok) { _status.text = resp.message; return; }

            var session = Core.GameManager.Instance.Session;
            session.Character = resp.data;
            await session.RefreshAll();

            Destroy(gameObject);
            Core.GameManager.Instance.EnterMap(resp.data.currentMapId);
        }
    }
}
