shader_type spatial;
render_mode unshaded;

uniform sampler2D stone : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D garden : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
varying vec2 yard;

void vertex() {
    yard = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

float lane(vec2 p, vec2 a, vec2 b) {
    vec2 v = b - a;
    return length(p - a - v * clamp(dot(p - a, v) / dot(v, v), 0.0, 1.0));
}

float band(float d, float radius, float width, float aa) {
    return 1.0 - smoothstep(width, width + aa, abs(d - radius));
}

void fragment() {
    // Paths meet the actual gate, market, central court and outlying exits.
    vec2 p = yard;
    vec2 q = vec2(abs(p.x), p.y);
    float aa = max(0.012, length(fwidth(p)) * 0.50);
    float gate = length(p - vec2(0.0, -15.0));
    float square = length(p - vec2(0.0, 1.0));
    float d = lane(p, vec2(0.0, -21.0), vec2(0.0, 14.0)) - 2.25;
    d = min(d, min(gate - 4.55, square - 5.8));
    d = min(d, lane(q, vec2(0.0, -8.0), vec2(20.0, -8.0)) - 1.86);
    d = min(d, lane(q, vec2(0.0, 2.0), vec2(20.0, 4.0)) - 1.65);
    d = min(d, lane(q, vec2(0.0, 9.0), vec2(14.0, 16.0)) - 1.68);
    d = min(d, lane(p, vec2(3.0, -15.0), vec2(12.0, -18.0)) - 1.38);
    d = min(d, length(p - vec2(-7.5, -6.5)) - 3.08);
    d = min(d, length(p - vec2(7.0, -8.5)) - 2.65);
    vec3 rock = texture(stone, p / 5.3).rgb;
    vec3 turf = texture(garden, p / 8.0).rgb;
    // A planted border deepens the edge where the paving meets the lawn.
    float fleck = texture(garden, p.yx / 3.4).r;
    float shade = smoothstep(0.45, 1.65, d + 0.4 * fleck);
    turf = mix(vec3(0.12, 0.24, 0.12), turf, 0.65 + 0.35 * shade);
    // Cool the turf under the canopy and leave the middle of the avenue sunlit.
    turf = mix(turf, vec3(0.16, 0.34, 0.21), 0.55) * vec3(1.01, 0.90, 0.98);
    turf *= 0.69 + 0.31 * smoothstep(0.0, 0.8, d);
    vec3 paving = mix(rock, vec3(0.57, 0.53, 0.43), 0.34);
    vec3 jade = vec3(0.105, 0.235, 0.24);
    vec3 brass = vec3(0.85, 0.60, 0.27);
    paving = mix(paving, jade, 0.78 * band(d, -0.16, 0.15, aa));
    paving = mix(paving, brass, 0.86 * band(d, -0.25, 0.028, aa));
    vec3 color = mix(paving, turf, smoothstep(-aa, aa, d));
    // Inlaid roundel at the spawn. The center stays quiet behind the player.
    float r = min(gate, square);
    float rings = max(band(r, 3.86, 0.054, aa), band(r, 3.55, 0.038, aa));
    vec2 center = p - vec2(0.0, gate < square ? -15.0 : 1.0);
    float rays = cos(8.0 * atan(center.y, center.x + 0.0001));
    float lotus = band(r, 2.32 + 0.60 * rays, 0.040, aa);
    color = mix(color, jade, 0.63 * max(lotus, rings));
    color = mix(color, brass, 0.74 * band(r, 3.71, 0.057, aa));
    float light = sin(0.57*p.x + 0.22*p.y) * sin(0.72*p.y - 0.2*p.x);
    float margin = length((p - vec2(0.0, -15.0)) * vec2(0.075, 0.125));
    float canopy = smoothstep(0.50, 1.25, margin) * (1.0 - smoothstep(-12.0, -7.0, p.y));
    float dapple = smoothstep(.18, .62, texture(garden, p * .20).g);
    color *= 1.0 - canopy * (0.24 + 0.13 * dapple);
    float brick = abs(fract(atan(center.y,center.x + 0.0001) * 7.63944) - 0.5);
    color = mix(color, jade, band(r, 3.71, 0.14, aa) * smoothstep(.41,.48,brick) * .52);
    color *= 0.91 + 0.08 * light + 0.09 * (1.0 - smoothstep(1.0, 5.0, r));
    ALBEDO = color;
}
