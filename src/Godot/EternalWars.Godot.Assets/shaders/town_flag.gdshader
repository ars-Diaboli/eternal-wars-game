shader_type spatial;
render_mode cull_disabled, specular_disabled;

uniform vec4 dye : source_color;
uniform sampler2D charge : source_color, filter_linear_mipmap, repeat_disable, hint_default_transparent;

varying float fold;

void vertex() {
    // Keep the hoist taut. The two towers catch the same gust at different times.
    float u = UV.x;
    float phase = 10.0 * u - 2.8 * TIME + 1.4 * UV.y + MODEL_MATRIX[3].x * 0.07;
    float ripple = sin(phase) + 0.22 * sin(phase * 2.0);
    VERTEX.z += 0.25 * u * ripple;
    VERTEX.y += u * (-0.17 + 0.11 * sin(phase - 1.2));
    float slope = 0.08 * ripple + 0.8 * u * (cos(phase) + 0.44 * cos(phase * 2.0));
    NORMAL = normalize(vec3(-slope, 0.0, 1.0));
    fold = 0.80 + 0.20 * cos(phase);
}

void fragment() {
    // The emblem uses uncut cloth coordinates. Only the woven hem follows the fly.
    vec2 p = (UV - vec2(0.35, 0.5)) * vec2(1.72, 1.15) + 0.5;
    vec4 mark = texture(charge, p);
    float hem = min(1.55 * min(UV2.x, 1.0 - UV2.x), min(UV.y, 1.0 - UV.y));
    float border = 1.0 - smoothstep(0.012, 0.04, hem);
    vec3 fabric = mix(dye.rgb * 0.82, vec3(0.97, 0.64, 0.23), border);
    float ink = smoothstep(0.12, 0.48, mark.a);
    vec3 thread = mix(vec3(0.07, 0.035, 0.015), vec3(1.0, 0.92, 0.68), smoothstep(0.055, 0.64, mark.r));
    vec3 cloth = mix(fabric, thread, ink) * fold;
    ALBEDO = cloth * 0.78;
    EMISSION = cloth * 0.48;
    ROUGHNESS = 0.93;
}
