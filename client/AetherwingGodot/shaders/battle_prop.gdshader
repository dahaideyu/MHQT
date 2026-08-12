// 战斗场地布景（树/石/花草）：跟地台同一条空气透视曲线褪向天色。
//
// 布景是 billboard 立绘，本身不吃地台着色器的雾，直接摆上去会出现"地面已经化进远景、
// 树却还是锐利的深色剪影"的割裂感。这里按到相机的距离做同参数的雾，两者才是一个空间里的东西。
// 战斗相机固定在 +Z 正前方，所以省掉 billboard（Sprite3D 的四边形默认就朝 +Z），
// 换来可以直接用自定义材质。
shader_type spatial;
render_mode unshaded, cull_disabled, depth_prepass_alpha, blend_mix;

uniform sampler2D tex : source_color, filter_linear_mipmap;
uniform vec4 haze_color : source_color = vec4(0.75, 0.83, 0.92, 1.0);
uniform float haze_start = 11.0;
uniform float haze_end = 24.0;
uniform float haze_strength = 0.8;

void fragment() {
    vec4 c = texture(tex, UV);
    float haze = smoothstep(haze_start, haze_end, length(VERTEX)) * haze_strength;
    ALBEDO = mix(c.rgb, haze_color.rgb, haze);
    ALPHA = c.a;
}
