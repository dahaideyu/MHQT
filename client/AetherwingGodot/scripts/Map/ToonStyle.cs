using Godot;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 3D 场景卡通化：给现有 3D 环境模型（KayKit/tsm 装饰、建筑、地形）加背面挤出描边 +
    /// 全局提高饱和度/对比度，让写实质感的低模场景在观感上向 Q 版角色靠拢。
    /// 不重新出图、不换材质管线，只叠加一个描边 pass + 环境后期调色。
    /// </summary>
    public static class ToonStyle
    {
        private static Shader _shader;
        private static ShaderMaterial _outlineOpaque;

        private static Shader OutlineShader =>
            _shader ??= ResourceLoader.Load<Shader>("res://shaders/toon_outline.gdshader");

        /// <summary>不透明材质共用一个描边实例（不需要按材质区分参数）。</summary>
        private static ShaderMaterial OutlineOpaque =>
            _outlineOpaque ??= new ShaderMaterial { Shader = OutlineShader };

        /// <summary>
        /// 给 root 下所有 MeshInstance3D 的每个 surface 材质挂描边 NextPass（幂等，重复调用不叠加）。
        /// 项目里多数 tsm 装饰材质统一被 FixMaterials 设成 AlphaScissor+双面（历史遗留，连石头/
        /// 建筑这类实心物体也不例外，见 MapDecorator.FixMaterials）——描边 pass 必须按同一张贴图
        /// 的 alpha 做同样裁剪，否则会把整块矩形背面涂黑；没有贴图的纯色材质才直接跳过。
        /// </summary>
        public static void ApplyOutline(Node3D root)
        {
            foreach (var mi in EnumerateMeshes(root))
            {
                if (mi.Mesh == null) continue;
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                {
                    if (mi.GetActiveMaterial(i) is not BaseMaterial3D mat) continue;
                    if (mat.NextPass is ShaderMaterial existing && existing.Shader == OutlineShader) continue;

                    bool alphaTest = mat.Transparency != BaseMaterial3D.TransparencyEnum.Disabled;
                    if (!alphaTest)
                    {
                        mat.NextPass = OutlineOpaque;
                        continue;
                    }

                    if (mat.AlbedoTexture == null) continue; // 无贴图的透明材质没法判断形状，跳过
                    var sm = new ShaderMaterial { Shader = OutlineShader };
                    sm.SetShaderParameter("use_alpha_test", true);
                    sm.SetShaderParameter("albedo_tex", mat.AlbedoTexture);
                    sm.SetShaderParameter("alpha_threshold", mat.AlphaScissorThreshold);
                    mat.NextPass = sm;
                }
            }
        }

        private static System.Collections.Generic.IEnumerable<MeshInstance3D> EnumerateMeshes(Node node)
        {
            if (node is MeshInstance3D mi) yield return mi;
            foreach (var child in node.GetChildren())
                foreach (var m in EnumerateMeshes(child))
                    yield return m;
        }

        /// <summary>
        /// 给场景 Environment 加卡通向调色：提高饱和度/对比度，让写实贴图更接近 Q 版色调。
        /// 地面/2D装饰/老FBX回退全是 Unshaded，平行光/环境光基本照不到它们——真正全局生效的
        /// 是这里的后处理栈（Adjustment/Glow/Tonemap），所以"精致感"要从这里下手，而不是调光源。
        /// </summary>
        public static void ApplyAdjustments(global::Godot.Environment env, string biome = null)
        {
            env.AdjustmentEnabled = true;
            (float brightness, float contrast, float saturation) = biome switch
            {
                "city" => (1.05f, 1.15f, 1.30f), // 更暖更有冲击力，呼应城市 sunset 背景板
                _ => (1.03f, 1.12f, 1.35f),       // 其余生态暂沿用原值，未来逐个生态调
            };
            env.AdjustmentBrightness = brightness;
            env.AdjustmentContrast = contrast;
            env.AdjustmentSaturation = saturation;

            // Glow 暂时关闭：场景里绝大多数材质是 LDR Unshaded，浅灰石材/天空背景板本身
            // luminance 就接近 1.0，阈值稍微调低就会让全图起雾变白，而不是只让灯笼高光发光
            // （已实测确认，见 bug-201）。要做对需要先给灯笼类材质单独加 Emission，超出本轮范围。
            env.GlowEnabled = false;

            // Filmic tonemap 实测在本场景（大量浅色 Unshaded 石材+天空背景板）会把画面
            // 整体压成发白发雾的效果，而不是想要的"精致"（见 bug-201）；保持默认 Linear。
        }
    }
}
