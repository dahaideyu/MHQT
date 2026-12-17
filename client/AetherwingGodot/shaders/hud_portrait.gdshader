shader_type canvas_item;
render_mode unshaded;

// Use the head and shoulders of the current full-length skin.
uniform vec2 focus = vec2(0.5, 0.33);
void fragment() {
    vec2 p = UV - 0.5;
    float r = length(p);
    vec2 uv = focus + p * vec2(0.88, 0.88 * TEXTURE_PIXEL_SIZE.y / TEXTURE_PIXEL_SIZE.x);
    vec4 face = texture(TEXTURE, uv);
    vec3 bg = mix(vec3(.075,.22,.26), vec3(.22,.56,.54), UV.y);
    vec3 ink = mix(bg, face.rgb, face.a);
    ink = mix(ink, vec3(.98,.81,.45), smoothstep(.455,.468,r));
    COLOR = vec4(ink, 1.0 - smoothstep(.487,.5,r));
}
