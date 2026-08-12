// 战斗地台：平铺地面贴图 + 远景空气雾 + 椭圆软淡出。
//
// 为什么需要它：旧版战斗地台是一张 25x15 的 PlaneMesh 直接贴草地纹理，
// 在俯视相机下就是"天空背景板上贴了一块硬边绿色长方形"——远边一条死直线、四角出直角，
// 是战斗画面最扎眼的丑点。两步解决：
//   ① 空气雾：按到相机的距离把地面色推向天色，远处地面自然"化"进背景；
//   ② alpha 椭圆淡出：真正的网格边界在雾已经吃满之后才到，永远看不见硬边。
// 注意雾色必须偏天色而不是压暗——试过暗色渐隐，远端反而在浅色幕布上勒出一条更明显的暗边。
//
// UV 直接来自 PlaneMesh(0..1)，椭圆长短轴自动跟随地台长宽比；length(VERTEX) 是视空间
// 坐标长度，即该片元到相机的真实距离（不受地台朝向/尺寸影响）。
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform vec2 tile = vec2(4.0, 2.8);
uniform vec4 tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);

// 空气雾（米）：haze_start 之外开始上色，haze_end 处吃满
uniform vec4 haze_color : source_color = vec4(0.75, 0.83, 0.92, 1.0);
uniform float haze_start = 11.0;
uniform float haze_end = 24.0;
uniform float haze_strength = 0.88;

// 淡出：归一化半径 fade_inner 处开始透明，fade_outer 处彻底消失（<1.0 保证四角先没）
uniform float fade_inner = 0.50;
uniform float fade_outer = 0.98;

void fragment() {
    vec2 d = (UV - vec2(0.5)) * 2.0;
    float r = length(d);

    vec3 tex = texture(albedo_tex, UV * tile).rgb * tint.rgb;
    float haze = smoothstep(haze_start, haze_end, length(VERTEX)) * haze_strength;

    ALBEDO = mix(tex, haze_color.rgb, haze);
    ALPHA = tint.a * (1.0 - smoothstep(fade_inner, fade_outer, r));
}
