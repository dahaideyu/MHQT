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
        internal bool UseBattleStance { get; init; }
        private bool _guard;
        internal bool UsesChain => _appearance == "app_class_yaoqingsuo";
        internal bool WeaponStrike => _sheet && _state == "attack" &&
            (_appearance == "app_class_tiewufeng" || UsesChain);
        internal bool SlimeRecoil => _sheet && _state == "hit" && _appearance == "app_mob_slimewing";
        internal int PoseIndex { get; private set; } = -1;

        // Horizontal body pivot and planted foot line, measured in tile fractions.
        // The arms and blade can leave the body silhouette without moving its root.
        private static readonly float[] SwordPivot = { .526f, .506f, .463f, .424f, .325f, .35f, .414f, .484f };
        private static readonly float[] SwordFloor = { .955f, .954f, .955f, .953f, .95f, .95f, .948f, .949f };

        private static readonly float[] ChainPivot = { .536f, .511f, .467f, .404f, .30f, .35f, .41f, .537f };
        private static readonly float[] ChainFloor = { .951f, .958f, .957f, .941f, .939f, .95f, .946f, .95f };
        private float Pivot(int frame) => (UsesChain ? ChainPivot : SwordPivot)[frame];
        private float Floor(int frame) => (UsesChain ? ChainFloor : SwordFloor)[frame];

        private void SampleTile(int index)
        {
            PoseIndex = index;
            float w = (float)Texture.GetWidth() / Columns;
            float h = (float)Texture.GetHeight() / Rows;
            bool blade = WeaponStrike || _guard;
            float inset = blade ? 1.5f : 7f;
            // The source is 1774 x 887. Compute fractional tile boundaries and
            // isolate the cell interior so filtering cannot sample a neighbour.
            RegionRect = new Rect2((index % Columns) * w + inset, (index / Columns) * h + inset,
                w - inset * 2, h - inset * 2);
            float floor = blade ? Floor(index) : (index < 4 ? .902f : .890f);
            float x = blade ? (0.5f - Pivot(index)) * w : 0;
            Offset = new Vector2(FlipH ? -x : x, (floor - 0.5f) * h);
            PixelSize = _height / (h * (blade ? .89f : .75f));
        }

        // Project artwork coordinates onto the billboard instead of aiming at
        // the centre of the victim. The same pivot is used by the animation.
        internal Vector3 BladePoint(Camera3D cam, int pose)
        {
            var tip = UsesChain ? pose switch
            {
                2 => new Vector2(.92f, .185f),
                3 => new Vector2(.98f, .165f),
                _ => new Vector2(.99f, .56f)
            } : pose switch
            {
                2 => new Vector2(.12f, .035f),
                3 => new Vector2(.941f, .041f),
                _ => new Vector2(.981f, .60f)
            };
            float x = (tip.X - Pivot(pose)) * Texture.GetWidth() / Columns * PixelSize;
            float y = (Floor(pose) - tip.Y) * Texture.GetHeight() / Rows * PixelSize;
            return GlobalPosition + cam.GlobalBasis.X * (FlipH ? -x : x) + cam.GlobalBasis.Y * y;
        }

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
            FlipH = left != (drawnLeft || _appearance == "app_mob_slimewing");
            if (PoseIndex >= 0) SampleTile(PoseIndex);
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
            if (state == _state)
            {
                if (state is "attack" or "cast" or "hit") SeekPose(0);
                return;
            }
            _state = state;
            _phase = 0;
            var sheet = state switch
            {
                "walk" => _walk,
                "attack" or "cast" or "hit" => SpriteLoader.LoadAnimSheet(_appearance, state),
                _ => _idle
            };
            // Keep the same costume, head size and weapon in guard and attack.
            // Exploration still uses the portrait. Never borrow another skin's blade.
            _guard = false;
            if (UseBattleStance && sheet == null && state is ("idle" or "hit" or "cast") &&
                (UsesChain || _appearance == "app_class_tiewufeng"))
            {
                sheet = SpriteLoader.LoadAnimSheet(_appearance, "attack");
                _guard = sheet != null;
            }
            _sheet = sheet != null;
            Frame = 0;
            PoseIndex = -1;
            RegionEnabled = WeaponStrike || SlimeRecoil || _guard;
            Hframes = _sheet && !RegionEnabled ? Columns : 1;
            Vframes = _sheet && !RegionEnabled ? Rows : 1;
            Texture = sheet ?? _portrait;
            if (RegionEnabled) SampleTile(_guard ? 7 : 0);
            else SpriteFootprint.Anchor(this, _height);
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

        internal void EndReaction()
        {
            if (_state == "hit") Play("idle");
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
            if (_guard || !_sheet || _state is not ("attack" or "cast" or "hit")) return;
            int index = Mathf.Clamp((int)(progress * Count), 0, Count - 1);
            if (RegionEnabled)
            {
                if (index != PoseIndex) SampleTile(index);
            }
            else Frame = index;
        }

        public override void _Process(double delta)
        {
            if (_state != "idle") return;
            bool loop = _sheet && !_guard;
            _phase = (_phase + delta * (loop ? 10.0 / Count : 0.34)) % 1.0;
            if (loop) Frame = (int)(_phase * Count);
            else Offset = _anchor + Vector2.Down * (0.006f * _height * Mathf.Sin((float)_phase * Mathf.Tau) / PixelSize);
        }
    }
}
