// D1. One square of light per waypoint. Its coordinates below are in 1/40 cell units.
// INSTANCE_CUSTOM stores step number, opacity and RouteMarkers.Kind.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;

varying vec3 data;
varying float phase;
varying float pulse;

void vertex() {
    data = INSTANCE_CUSTOM.xyz;
    phase = TIME / 3.0;
    pulse = 0.5 + 0.5 * cos(phase * TAU - data.x * 0.92);
    vec3 origin = (MODELVIEW_MATRIX * vec4(0.0, 0.08, 0.0, 1.0)).xyz;
    VERTEX = origin + vec3(VERTEX.xy * 1.6 + vec2(0.0, 0.25), 0.0);
}

void fragment() {
    bool sign_marker = data.z > 1.5;
    bool destination = data.z > 0.5 && !sign_marker;
    vec2 p = (UV - 0.5) * 64.0 - vec2(0.0, 10.0);
    if (!sign_marker) {
        p += vec2(-0.96 * sin(phase * PI + data.x), 3.0 * (0.75 + pulse));
    }
    float r = length(p);
    float size = (destination ? 5.3 : 3.2) * (0.88 + 0.22 * pulse);
    float core = sign_marker ? 0.0 : 1.0 - smoothstep(size - 0.6, size + 0.6, r);
    float halo = length(p * vec2(1.0, 0.7) + vec2(0.0, 2.0));
    float glow = 1.0 - smoothstep(0.0, sign_marker ? 17.4 : 11.0 + 3.0 * pulse, halo);
    float spark = 0.0;
    for (int j = 0; j < 4; j++) {
        float age = fract(phase + data.x * 0.34 + float(j) * 0.25);
        vec2 offset = vec2(6.0 * sin(age * 4.0 + data.x + float(j)), -25.0 * age);
        float radius = 1.55 * (1.0 - age);
        spark = max(spark, 1.0 - smoothstep(radius - 0.5, radius + 0.5, length(p - offset)));
    }
    float hot = max(spark, core * (1.0 - smoothstep(size * 0.45, size * 0.8, r)));
    ALBEDO = COLOR.rgb * 1.25 + vec3(0.8) * hot;
    ALPHA = max(max(core, spark), glow * 0.67 * (0.36 + 0.18 * pulse)) * (sign_marker ? 1.0 : data.y);
    if (!sign_marker) {
        float rim = (1.0 - core) * (1.0 - smoothstep(size + 0.6, size + 1.8, r));
        ALBEDO = mix(ALBEDO, vec3(0.024, 0.017, 0.012), rim);
        ALPHA = max(ALPHA, rim * data.y * 0.85);
    }
}
