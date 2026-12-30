// UV.x wraps the cap. UV.y runs from the foot through the gills to the crown.
// Each colony supplies a single bioluminescent colour in linear space.
shader_type spatial;

void fragment() {
    float angle = UV.x * TAU;
    float t = UV.y;
    float phase = angle * 24.0 + 1.8 * sin(5.0 * t + 3.0 * angle);
    float detail = 1.0 - smoothstep(1.0, 3.6, fwidth(phase));
    float ribs = cos(phase) * detail;
    float gills = smoothstep(0.22, 0.53, t) * (1.0 - smoothstep(0.59, 0.68, t));
    float lip = 1.0 - smoothstep(0.012, 0.053, abs(t - 0.61));
    float vein = detail * pow(max(0.0, cos(phase * 0.5)), 5.0) * smoothstep(0.66, 0.8, t);
    float mottling = detail * sin(7.0 * angle + 31.0 * t) * sin(11.0 * angle - 22.0 * t);
    float crown = smoothstep(0.64, 0.84, t);
    vec3 dye = COLOR.rgb;
    vec3 silk = mix(dye, vec3(0.88, 0.94, 1.0), 0.16 + 0.13 * ribs);
    vec3 skin = dye * (0.14 + 0.08 * mottling + 0.18 * vein);
    ALBEDO = mix(dye * (0.06 + 0.14 * t), skin, crown) + 0.14 * silk * gills;
    EMISSION = silk * (gills * (0.74 + 0.36 * ribs) + 0.86 * lip)
        + dye * (0.10 * t + 0.19 * vein + 0.1 * crown * mottling);
    ROUGHNESS = mix(0.76, 0.39, crown);
}
