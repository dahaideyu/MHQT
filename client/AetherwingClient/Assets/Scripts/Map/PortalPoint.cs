using UnityEngine;

namespace Aetherwing.Client.Map
{
    /// <summary>地图间传送门。</summary>
    public class PortalPoint : MonoBehaviour
    {
        public string toMapId;

        public async void Travel()
        {
            var session = Core.GameManager.Instance.Session;
            var resp = await Network.GameApi.Move(session.CharacterId, toMapId, 0, 0, 0);
            if (!resp.Ok) return;

            session.Character.currentMapId = toMapId;
            Core.GameManager.Instance.EnterMap(toMapId);
        }
    }
}
