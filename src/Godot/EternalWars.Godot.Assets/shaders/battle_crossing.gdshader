// The crossing occupies the same plane as the banks, below the tactical overlays.
shader_type spatial;
uniform bool bridge;
uniform sampler2D noise_field : filter_linear, repeat_enable;
varying vec2 point;

void vertex() {
    point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    vec2 edge = min(UV, 1.0 - UV);
    float grain = texture(noise_field, point * vec2(0.13, 0.035)).r;
    if (bridge) {
        float plank = fract(UV.x * 9.0);
        float bevel = smoothstep(0.0, 0.16, min(plank, 1.0 - plank));
        vec3 wood = vec3(0.39, 0.17, 0.060) * (0.50 + 0.62*grain) * (0.38 + 0.62*bevel);
        float rail = 1.0 - smoothstep(0.045, 0.060, edge.y);
        ALBEDO = mix(wood, vec3(0.065, 0.043, 0.032), rail);
        ROUGHNESS = 0.84;
    } else {
        vec2 drift = vec2(0.0, TIME * 0.25);
        float ripples = texture(noise_field, (point*vec2(12.0, 28.0) + drift)/256.0).r;
        float bank = min(edge.x, edge.y * 5.0) + (grain - 0.5)*0.024;
        vec3 water = mix(vec3(0.008,0.060,0.075), vec3(0.045,0.26,0.245), ripples);
        water += vec3(0.17,0.22,0.20) * (1.0 - smoothstep(0.0, 0.065, abs(bank-0.11))) * grain;
        vec3 lip = vec3(0.40,0.33,0.23) * (0.35 + grain) * (1.0 - smoothstep(0.024,0.074,bank));
        ALBEDO = mix(lip, water, smoothstep(0.066, 0.092, bank));
        ROUGHNESS = 0.41;
    }
}
