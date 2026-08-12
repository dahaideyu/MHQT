// 远景幕布：高斯模糊 + 压暗去饱和，伪造景深。
//
// 战斗画面里所有东西都是 Unshaded 平涂（人物立绘、地台、幕布），锐利度完全一致，
// 结果是人物"糊"在背景里读不出主体。真实相机会把远景虚化，这里对幕布做一次 5x5 高斯
// 就能拿到同样的分离度——只对一个全屏四边形采样 25 次，开销可以忽略。
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;

uniform sampler2D tex : source_color, filter_linear_mipmap;
uniform float blur_px = 4.0;                                  // 以源图像素计的模糊半径
uniform vec4 tint : source_color = vec4(0.78, 0.80, 0.86, 1.0); // 压暗+微微偏冷，让前景暖色跳出
uniform float desaturate = 0.25;

void fragment() {
    vec2 texel = 1.0 / vec2(textureSize(tex, 0));
    vec3 sum = vec3(0.0);
    float wsum = 0.0;
    for (int y = -2; y <= 2; y++) {
        for (int x = -2; x <= 2; x++) {
            float w = exp(-float(x * x + y * y) / 4.0);
            sum += texture(tex, UV + vec2(float(x), float(y)) * texel * blur_px).rgb * w;
            wsum += w;
        }
    }
    vec3 c = sum / wsum;
    float lum = dot(c, vec3(0.2126, 0.7152, 0.0722));
    ALBEDO = mix(c, vec3(lum), desaturate) * tint.rgb;
    ALPHA = 1.0;
}
