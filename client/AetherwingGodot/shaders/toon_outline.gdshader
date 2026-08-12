shader_type spatial;
render_mode unshaded, cull_front, depth_draw_always, shadows_disabled;

// 背面挤出描边（Inverted Hull Outline）：沿法线外扩顶点，只渲染背面，纯色填充。
// 挤出量按视距缩放，避免透视下近处描边过粗 / 远处消失。
uniform float outline_width : hint_range(0.0, 0.05) = 0.0018;
uniform vec4 outline_color : source_color = vec4(0.05, 0.04, 0.08, 1.0);

// 项目里多数装饰材质用 AlphaScissor 挖出树叶/器物轮廓（大矩形面片+透明底）。
// 描边 pass 必须按同一张贴图的 alpha 做同样的裁剪，否则会把整个矩形背面涂黑。
uniform bool use_alpha_test = false;
uniform sampler2D albedo_tex : source_color, filter_linear;
uniform float alpha_threshold : hint_range(0.0, 1.0) = 0.5;

void vertex() {
	vec3 n = normalize(NORMAL);
	vec4 view_pos = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	float dist_scale = clamp(-view_pos.z, 1.0, 8.0);
	VERTEX += n * outline_width * dist_scale;
}

void fragment() {
	if (use_alpha_test && texture(albedo_tex, UV).a < alpha_threshold) discard;
	ALBEDO = outline_color.rgb;
	// 项目里很多材质是双面渲染（CullMode.Disabled，历史遗留给树叶/花草用），
	// 其背面三角形本来就在正常渲染中可见，跟这里"只画背面"的描边 pass 深度几乎重合，
	// 会 z-fighting 出破碎黑斑。直接改写片段深度让描边稳定"赢得"深度测试，比在
	// vertex 阶段猜测 clip-space 偏移量级更可控（DEPTH 是 [0,1] 标准化设备坐标深度）。
	DEPTH = FRAGCOORD.z - 0.00004;
}
