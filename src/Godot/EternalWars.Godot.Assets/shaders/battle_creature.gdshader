// One opaque, skinned surface. Vertex colours are linear. UV.x selects a finish.
shader_type spatial;
render_mode cull_disabled;
instance uniform float battle_flash = 0.0;
instance uniform vec3 heraldry = vec3(1.0);

void vertex() {
    float phase = TIME * 2.45 + dot(MODEL_MATRIX[3].xz, vec2(3.21, 1.53));
    float high = smoothstep(0.20, 0.80, VERTEX.y);
    VERTEX.y += high * (0.011 * sin(phase) + 0.005 * sin(phase + VERTEX.z * 6.0));
    VERTEX.x += high * 0.008 * cos(phase + VERTEX.z * 5.0);
}
// A row of overlapping scales. Fade the ridges before they become subpixel.
float scales(vec2 point) {
    vec2 p = point * vec2(13.0, 17.0);
    vec2 footprint = fwidth(p);
    float visibility = 1.0 - smoothstep(0.25, 0.65, max(footprint.x, footprint.y));
    p.x += 0.5 * mod(floor(p.y), 2.0);
    float edge = fract(p.y) - 0.26 * cos(p.x * 6.283185);
    float ridge = smoothstep(0.22, 0.55, edge) - smoothstep(0.55, 0.76, edge);
    float groove = smoothstep(0.60, 0.81, edge) - smoothstep(0.81, 1.00, edge);
    return visibility * (0.32 * ridge - 0.46 * groove);
}

void fragment() {
    if (!FRONT_FACING) NORMAL = -NORMAL;
    float rim = pow(1.0 - max(0.0, dot(NORMAL, VIEW)), 2.7);
    bool metal = UV.x > 0.5 && UV.x < 1.5;
    bool light = UV.x > 1.5 && UV.x < 2.5;
    bool fur = UV.x > 3.5;
    vec3 paint = UV.x > 2.5 && !fur ? heraldry : COLOR.rgb;
    float value = 0.68 + 0.38 * smoothstep(0.08, 0.64, UV2.y);
    // Keep fine paint away from the luminous eyes and the player's colours.
    float grain = sin(dot(UV2, vec2(39.0, 18.0))) * sin(dot(UV2, vec2(-21.0, 57.0)));
    if (UV.x < 0.5) {
        value *= 1.0 + 0.17 * grain + scales(UV2) * UV.y;
    } else if (fur) {
        // Slanted guard hairs follow the bind-space coat. Fade fine locks in packed ranks.
        float strand = dot(UV2, vec2(17.0, -8.0)) + 0.21 * sin(UV2.y * 19.0);
        float visible = 1.0 - smoothstep(0.24, 0.58, fwidth(strand));
        value *= 1.0 + 0.09 * grain + visible * 0.19 * sin(6.283185 * strand + 1.8 * grain);
    } else if (metal) {
        value *= 1.0 + 0.10 * grain;
    }
    vec3 base = paint * value;
    ALBEDO = base;
    ROUGHNESS = metal ? 0.36 : 0.76;
    METALLIC = metal ? 0.55 : 0.0;
    SPECULAR = metal ? 0.58 : 0.23;
    // Vertex alpha masks luminous feather tips on the opaque surface.
    EMISSION = base * (light ? 2.45 : 0.34 + 1.75 * (1.0 - COLOR.a)) + vec3(0.13,0.12,0.10) * rim
        + vec3(1.0,0.06,0.02) * battle_flash;
}
