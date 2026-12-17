using Godot;

namespace Aetherwing.Godot.Data
{
    // One ground-anchored pose for exploration and combat. Sheets use four columns
    // and two rows. Locomotion is driven by distance, idle by time and attacks by cue.
    public partial class SpriteAnimator : Sprite3D
    {
        private const int Columns = 4, Rows = 2, Count = Columns * Rows;
        private Texture2D _portrait, _walk, _idle;
        private string _appearance;
        private float _height;
        private double _phase;
        private string _state;
        private bool _sheet;
        private Vector2 _anchor;
        public bool FacingLeft { get; private set; }

        // Three authored sheets have one four-frame cycle per facing. The
        // others are frontal eight-frame cycles; never flip equipment mid-loop.
        private bool Directional => _appearance is "app_class_tiewufeng" or
            "app_class_yaoqingsuo" or "app_class_panlingyu";

        public void Face(bool left)
        {
            FacingLeft = left;
            if (_state == "walk" && _sheet)
            {
                FlipH = false;
                SetStep();
                return;
            }
            bool drawnLeft = !_sheet && _appearance is ("app_class_tiewufeng" or
                "app_class_panlingyu" or "app_class_haiguanlan" or "app_class_fentianjin" or
                "app_class_yanbudong" or "app_class_tianxuanji" or "app_class_luochaoyin");
            FlipH = left != drawnLeft;
        }

        private void SetStep()
        {
            if (!Directional)
            {
                Frame = (int)(_phase * Count);
                return;
            }
            bool firstRowLeft = _appearance == "app_class_tiewufeng";
            int row = FacingLeft == firstRowLeft ? 0 : 1;
            Frame = row * Columns + (int)(_phase * Columns);
        }

        public void Setup(string appearanceId, Texture2D fallbackTex, float height)
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
            Shaded = false;
            DoubleSided = true;
            AlphaCut = SpriteBase3D.AlphaCutMode.Discard;
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear;
            _appearance = appearanceId;
            _portrait = fallbackTex ?? SpriteLoader.LoadAppearance(appearanceId) ?? SpriteLoader.Fallback();
            _walk = SpriteLoader.LoadAnimSheet(appearanceId, "walk");
            _idle = SpriteLoader.LoadAnimSheet(appearanceId, "idle");
            _height = height;
            _state = null;
            Play("idle");
        }

        public void Play(string state)
        {
            if (state == _state) return;
            _state = state;
            _phase = 0;
            var sheet = state switch
            {
                "walk" => _walk,
                "attack" or "cast" or "hit" => SpriteLoader.LoadAnimSheet(_appearance, state),
                _ => _idle
            };
            _sheet = sheet != null;
            Frame = 0;
            Hframes = _sheet ? Columns : 1;
            Vframes = _sheet ? Rows : 1;
            Texture = sheet ?? _portrait;
            SpriteFootprint.Anchor(this, _height);
            _anchor = Offset;
            Face(FacingLeft);
        }

        public void AdvanceWalk(float metres)
        {
            if (_state != "walk") return;
            // A short final step advances only its own fraction.
            _phase = (_phase + metres / ((Directional ? 1.2f : 1.95f) * _height)) % 1.0;
            if (_sheet) SetStep();
            else Offset = _anchor + Vector2.Down * (0.024f * _height * Mathf.Abs(Mathf.Sin((float)_phase * Mathf.Tau)) / PixelSize);
        }

        internal bool PrepareStrike()
        {
            if (Directional && _walk != null && SpriteLoader.LoadAnimSheet(_appearance, "attack") == null)
            {
                Play("walk");
                _phase = 0.25;
                SetStep();
                return true;
            }
            Play("attack");
            return false;
        }

        public void SeekPose(float progress)
        {
            if (_sheet && _state is ("attack" or "cast" or "hit"))
                Frame = Mathf.Clamp((int)(progress * Count), 0, Count - 1);
        }

        public override void _Process(double delta)
        {
            if (_state != "idle") return;
            _phase = (_phase + delta * (_sheet ? 10.0 / Count : 0.34)) % 1.0;
            if (_sheet) Frame = (int)(_phase * Count);
            else Offset = _anchor + Vector2.Down * (0.006f * _height * Mathf.Sin((float)_phase * Mathf.Tau) / PixelSize);
        }
    }
}
