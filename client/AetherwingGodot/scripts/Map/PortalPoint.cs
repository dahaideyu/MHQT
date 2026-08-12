using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.Map
{
    /// <summary>地图间传送门（对应 Unity 版 PortalPoint）。</summary>
    public partial class PortalPoint : StaticBody3D
    {
        public string ToMapId;
        private bool _busy;

        public async void Travel()
        {
            if (_busy) return;
            _busy = true;

            var session = GameManager.Instance.Session;
            var resp = await GameApi.Move(session.CharacterId, ToMapId, 0, 0, 0);
            if (!resp.Ok) { _busy = false; return; }

            session.Character.currentMapId = ToMapId;
            GameManager.Instance.EnterMap(ToMapId);
        }
    }
}
