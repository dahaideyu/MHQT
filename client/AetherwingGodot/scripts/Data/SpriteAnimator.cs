using Godot;

namespace Aetherwing.Godot.Data
{
    /// <summary>
    /// 世界空间动画立绘（解决 2D 静态立绘"只会平移滑动"的问题）。
    /// 混合策略：
    ///   - 移动(walk)：有 walk sprite sheet → 逐帧播放真实走路循环；无 → 程序化步幅起伏。
    ///   - 待机(idle)：有 idle sprite sheet → 逐帧；无 → 程序化呼吸起伏（NPC 静止时免费获得"活着"感）。
    /// 一个 SpriteAnimator 对应一个 appearanceId。
    ///
    /// 约定（与 finalize_sheet.py 一致）：
    ///   - 文件名 art/&lt;Dir&gt;/&lt;appearanceId&gt;_&lt;anim&gt;.png（目录同立绘）
    ///   - 每张 sheet = 4 列 × 2 行 = 8 帧；finalize 会把每帧角色归一化到等高、脚底对齐
    ///   - 10 fps 循环
    /// </summary>
    public partial class SpriteAnimator : Sprite3D
    {
        private const int HF = 4;       // 每行列数
        private const int VF = 2;       // 行数
        private const int FrameCount = HF * VF;
        private const float Fps = 10f;

        // 程序化起伏（无 sheet 或 idle 无 sheet 时）
        private const float IdleBobAmp = 0.015f;
        private const float IdleBobSpeed = 2.2f;
        private const float WalkBobAmp = 0.05f;
        private const float WalkBobSpeed = 9.0f;

        private Texture2D _staticTex;   // 静态立绘（程序化显示用）
        private Texture2D _idleTex;     // idle sheet（可选，通常无）
        private Texture2D _walkTex;     // walk sheet（玩家角色有）
        private float _height;
        private bool _hasWalk, _hasIdle;

        private bool _moving;
        private bool _frameMode;        // 当前是否在逐帧模式
        private int _frame;
        private double _frameT;
        private double _procT;

        public void Setup(string appearanceId, Texture2D fallbackTex, float height)
        {
            // 与静态 CreateWorldSprite 一致的公告板/光照/alpha 设置
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
            Shaded = false;
            DoubleSided = true;
            AlphaCut = SpriteBase3D.AlphaCutMode.Discard;
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear;

            _staticTex = fallbackTex ?? SpriteLoader.LoadAppearance(appearanceId);
            _walkTex = SpriteLoader.LoadAnimSheet(appearanceId, "walk");
            _idleTex = SpriteLoader.LoadAnimSheet(appearanceId, "idle");
            _hasWalk = _walkTex != null;
            _hasIdle = _idleTex != null;
            _height = height;

            GD.Print($"[SpriteAnimator] {appearanceId}: walk={_hasWalk} idle={_hasIdle}" +
                     (_hasWalk || _hasIdle ? "" : " (全程程序化起伏)"));
            Play("idle");
        }

        private void ApplyPixelSize(Texture2D tex, int vframes)
        {
            float texH = tex != null ? tex.GetHeight() : 0;
            // 显示高度 = PixelSize × (texH / vframes)；令其等于 _height
            PixelSize = texH > 0 ? _height * vframes / texH : 0.01f;
        }

        /// <summary>切换动画状态（"idle"/"walk"）。有对应 sheet 走逐帧，否则程序化起伏。</summary>
        public void Play(string animName)
        {
            bool moving = animName == "walk";
            _moving = moving;
            Texture2D sheet = moving ? _walkTex : _idleTex;
            bool useFrames = sheet != null;

            if (useFrames)
            {
                if (Texture != sheet || !_frameMode)
                {
                    Texture = sheet;
                    Hframes = HF;
                    Vframes = VF;
                    ApplyPixelSize(sheet, VF);
                    _frame = 0;
                    _frameT = 0;
                    Frame = 0;
                }
                _frameMode = true;
            }
            else
            {
                if (Texture != _staticTex || _frameMode)
                {
                    Texture = _staticTex;
                    Hframes = 1;
                    Vframes = 1;
                    ApplyPixelSize(_staticTex, 1);
                    Frame = 0;
                }
                _frameMode = false;
                _procT = 0; // 切状态重置相位，避免脚步突变
            }
        }

        public override void _Process(double delta)
        {
            if (_frameMode && Texture != null)
            {
                _frameT += delta * Fps;
                while (_frameT >= 1.0)
                {
                    _frameT -= 1.0;
                    _frame = (_frame + 1) % FrameCount;
                }
                if (Frame != _frame) Frame = _frame;
            }
            else
            {
                // 程序化起伏：sin 波控制 Position.Y
                _procT += delta;
                float amp = _moving ? WalkBobAmp : IdleBobAmp;
                float spd = _moving ? WalkBobSpeed : IdleBobSpeed;
                Position = new Vector3(Position.X, Mathf.Sin((float)_procT * spd) * amp, Position.Z);
            }
        }
    }
}
