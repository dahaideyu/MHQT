using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

namespace Aetherwing.Client.Map
{
    /// <summary>点击寻路控制器。左键点地面移动，点NPC/怪/传送门交互。</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerController : MonoBehaviour
    {
        public float baseSpeed = 4.5f;
        public float mountSpeedMultiplier = 1.5f;
        public float mountHoverHeight = 0.8f;

        private NavMeshAgent _agent;
        private Transform _body;
        private Transform _mountVisual;
        private bool _mounted;
        private float _positionSyncTimer;

        public bool IsMounted => _mounted;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = baseSpeed;
            _body = transform.Find("Body");
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUi())
                HandleClick();

            // 每3秒把位置同步给服务端
            _positionSyncTimer += Time.deltaTime;
            if (_positionSyncTimer >= 3f)
            {
                _positionSyncTimer = 0;
                SyncPosition();
            }
        }

        private void HandleClick()
        {
            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out var hit, 200f)) return;

            var npc = hit.collider.GetComponentInParent<NpcInteractable>();
            if (npc != null) { MoveTo(hit.point, () => npc.Interact()); return; }

            var spawn = hit.collider.GetComponentInParent<MonsterSpawnPoint>();
            if (spawn != null) { MoveTo(hit.point, () => spawn.Engage()); return; }

            var portal = hit.collider.GetComponentInParent<PortalPoint>();
            if (portal != null) { MoveTo(hit.point, () => portal.Travel()); return; }

            MoveTo(hit.point, null);
        }

        private System.Action _onArrive;
        private bool _moving;

        private void MoveTo(Vector3 dest, System.Action onArrive)
        {
            _agent.SetDestination(dest);
            _onArrive = onArrive;
            _moving = true;
        }

        private void LateUpdate()
        {
            if (_moving && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 1.2f)
            {
                _moving = false;
                var cb = _onArrive;
                _onArrive = null;
                cb?.Invoke();
            }
        }

        /// <summary>骑乘/取消骑乘飞行宠物（纯表现 + 移速加成）。</summary>
        public void SetMounted(bool mounted, string petName = "")
        {
            _mounted = mounted;
            _agent.speed = mounted ? baseSpeed * mountSpeedMultiplier : baseSpeed;

            if (_body != null)
                _body.localPosition = new Vector3(0, mounted ? 1f + mountHoverHeight : 1f, 0);

            if (mounted && _mountVisual == null)
            {
                // 飞宠坐骑立绘：取出战飞行宠的 appearanceId，做成脚下漂浮的 Sprite
                string app = null;
                var pet = Core.GameManager.Instance.Session.Pets.Find(p => p.isActive && p.isFlying);
                if (pet != null && Data.ConfigLoader.Pets.TryGetValue(pet.petDefId, out var pc))
                    app = pc.appearanceId;

                var visual = Data.SpriteLoader.CreateWorldSprite(
                    transform, Data.SpriteLoader.LoadAppearance(app), 1.6f);
                visual.name = "MountVisual";
                visual.transform.localPosition = new Vector3(0, 0.5f, 0.25f);
                _mountVisual = visual.transform;
            }
            else if (!mounted && _mountVisual != null)
            {
                Object.Destroy(_mountVisual.gameObject);
                _mountVisual = null;
            }
        }

        private async void SyncPosition()
        {
            var session = Core.GameManager.Instance.Session;
            if (session.CharacterId == 0) return;
            var p = transform.position;
            await Network.GameApi.Move(session.CharacterId, session.Character.currentMapId, p.x, p.y, p.z);
        }

        private static bool IsPointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
