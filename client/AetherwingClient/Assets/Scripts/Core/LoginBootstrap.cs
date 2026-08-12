using UnityEngine;

namespace Aetherwing.Client.Core
{
    /// <summary>Login 场景唯一入口：创建 GameManager 常驻对象 + 登录UI + 背景。</summary>
    public class LoginBootstrap : MonoBehaviour
    {
        private void Start()
        {
            if (GameManager.Instance == null)
            {
                var gm = new GameObject("GameManager");
                gm.AddComponent<GameManager>();
            }

            // 背景占位：深蓝渐变天空
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.06f, 0.12f);
            }

            UI.LoginPanel.Create();
        }
    }
}
