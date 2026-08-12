using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.UI;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>登录/注册界面（对应 Unity 版 LoginPanel）。</summary>
    public partial class LoginPanel : Control
    {
        private LineEdit _username;
        private LineEdit _password;
        private Label _status;

        public static LoginPanel Create(Node parent)
        {
            var panel = new LoginPanel { Name = "LoginPanel" };
            // 铺满全屏
            panel.AnchorRight = 1; panel.AnchorBottom = 1;
            parent.AddChild(panel);
            panel.Build();
            return panel;
        }

        private void Build()
        {
            var box = UiFactory.CreateFramedPanel(this, "LoginBox", new Vector2(480, 460));

            var logo = Data.SpriteLoader.Load("UI", "logo_aetherwing");
            if (logo != null)
                UiFactory.CreateImage(box, logo, new Vector2(0, 150), new Vector2(320, 150));
            else
                UiFactory.CreateText(box, "星羽幻穹", 40, new Vector2(0, 150), new Vector2(360, 70));

            _username = UiFactory.CreateInput(box, "账号", new Vector2(0, 40), new Vector2(360, 52));
            _password = UiFactory.CreateInput(box, "密码", new Vector2(0, -30), new Vector2(360, 52), isPassword: true);

            UiFactory.CreateButton(box, "登 录", new Vector2(-95, -110), new Vector2(170, 54), OnLogin);
            UiFactory.CreateButton(box, "注 册", new Vector2(95, -110), new Vector2(170, 54), OnRegister,
                new Color(0.3f, 0.6f, 0.4f));

            _status = UiFactory.CreateText(box, "", 20, new Vector2(0, -180),
                new Vector2(420, 40), HorizontalAlignment.Center, new Color(1f, 0.6f, 0.6f));

            // 预填演示账号，方便快速验收
            _username.Text = "demo";
            _password.Text = "demo123";
        }

        private async void OnLogin()
        {
            _status.Text = "登录中…";
            var resp = await GameApi.Login(_username.Text.Trim(), _password.Text);
            if (!resp.Ok) { _status.Text = resp.message; return; }
            EnterCharacterSelect(resp.data);
        }

        private async void OnRegister()
        {
            _status.Text = "注册中…";
            var resp = await GameApi.Register(_username.Text.Trim(), _password.Text);
            if (!resp.Ok) { _status.Text = resp.message; return; }
            EnterCharacterSelect(resp.data);
        }

        private void EnterCharacterSelect(LoginResult login)
        {
            ApiClient.Token = login.token;
            GameManager.Instance.Session.UserId = login.userId;
            GameManager.Instance.SetState(GameState.CharacterSelect);
            CharacterSelectPanel.Create(GetParent());
            QueueFree();
        }
    }
}
