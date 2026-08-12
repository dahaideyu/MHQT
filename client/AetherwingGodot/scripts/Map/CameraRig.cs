using Godot;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 45° 俯视跟随相机（对应 Unity 版 CameraFollow）。
    /// 平滑跟随 target，并始终看向其稍上方。
    /// </summary>
    public partial class CameraRig : Camera3D
    {
        public Node3D Target;
        public Vector3 Offset = new Vector3(0, 12, 9); // Godot 相机看向 -Z，玩家在 -Z 侧，故 +Z 偏后

        private bool _snapped;

        public override void _Process(double delta)
        {
            if (Target == null) return;

            var desired = Target.GlobalPosition + Offset;
            if (!_snapped) { GlobalPosition = desired; _snapped = true; }
            else GlobalPosition = GlobalPosition.Lerp(desired, (float)delta * 5f);

            LookAt(Target.GlobalPosition + Vector3.Up * 1.2f, Vector3.Up);
        }
    }
}
