shader_type canvas_item;
render_mode unshaded, blend_disabled;

// Restore local contrast after temporal accumulation, before drawing the HUD.
uniform sampler2D resolved_map : hint_screen_texture, filter_linear, repeat_disable;

void fragment() {
    vec2 d = SCREEN_PIXEL_SIZE * 1.33;
    vec3 centre = textureLod(resolved_map, SCREEN_UV, 0.0).rgb;
    vec3 a = textureLod(resolved_map, SCREEN_UV + d, 0.0).rgb;
    vec3 b = textureLod(resolved_map, SCREEN_UV - d, 0.0).rgb;
    vec3 c = textureLod(resolved_map, SCREEN_UV + vec2(d.x, -d.y), 0.0).rgb;
    vec3 e = textureLod(resolved_map, SCREEN_UV + vec2(-d.x, d.y), 0.0).rgb;
    vec3 delta = centre - (a + b + c + e) * 0.25;
    // Keep high-contrast silhouettes, glows and deep shadows free of broad halos.
    vec3 limit = clamp(min(centre, 1.0 - centre) * 0.30, 0.0, 0.05);
    vec3 gain = clamp(delta * 0.67, -limit, limit);
    COLOR = vec4(centre + gain, 1.0);
}
