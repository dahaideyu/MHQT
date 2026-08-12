using UnityEngine;

namespace Aetherwing.Client.UI
{
    /// <summary>登录/注册界面。挂在 Login 场景的 LoginBootstrap 上自动创建。</summary>
    public class LoginPanel : MonoBehaviour
    {
        private UnityEngine.UI.InputField _username;
        private UnityEngine.UI.InputField _password;
        private UnityEngine.UI.Text _status;

        public static LoginPanel Create()
        {
            var canvas = UiFactory.CreateCanvas("LoginCanvas");
            var panel = canvas.gameObject.AddComponent<LoginPanel>();
            panel.Build();
            return panel;
        }

        private void Build()
        {
            var box = UiFactory.CreatePanel(transform, "LoginBox", new Vector2(480, 460),
                new Color(0.06f, 0.08f, 0.14f, 0.95f));

            UiFactory.CreateImage(box, Data.SpriteLoader.Load("UI", "logo_aetherwing"),
                new Vector2(0, 150), new Vector2(320, 150));

            _username = UiFactory.CreateInput(box, "账号", new Vector2(0, 40), new Vector2(360, 52));
            _password = UiFactory.CreateInput(box, "密码", new Vector2(0, -30), new Vector2(360, 52), isPassword: true);

            UiFactory.CreateButton(box, "登 录", new Vector2(-95, -110), new Vector2(170, 54), OnLogin);
            UiFactory.CreateButton(box, "注 册", new Vector2(95, -110), new Vector2(170, 54), OnRegister,
                new Color(0.3f, 0.6f, 0.4f));

            _status = UiFactory.CreateText(box, "", 20, new Vector2(0, -180),
                new Vector2(420, 40), TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.6f));
        }

        private async void OnLogin()
        {
            _status.text = "登录中…";
            var resp = await Network.GameApi.Login(_username.text.Trim(), _password.text);
            if (!resp.Ok) { _status.text = resp.message; return; }
            EnterCharacterSelect(resp.data);
        }

        private async void OnRegister()
        {
            _status.text = "注册中…";
            var resp = await Network.GameApi.Register(_username.text.Trim(), _password.text);
            if (!resp.Ok) { _status.text = resp.message; return; }
            EnterCharacterSelect(resp.data);
        }

        private void EnterCharacterSelect(Network.LoginResult login)
        {
            Network.ApiClient.Token = login.token;
            Core.GameManager.Instance.Session.UserId = login.userId;
            Core.GameManager.Instance.SetState(Core.GameState.CharacterSelect);
            CharacterSelectPanel.Create();
            Destroy(gameObject);
        }
    }
}
