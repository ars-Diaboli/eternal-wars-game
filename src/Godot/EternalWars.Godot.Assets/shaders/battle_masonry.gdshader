// MultiMesh colours are linear. World-space courses continue around each separately targetable pier.
shader_type spatial;
uniform sampler2D noise_field : filter_linear, repeat_enable;
varying vec3 point;
varying vec3 tint;
varying float lit;

void vertex() {
    // Colour alpha selects a finish. The surface remains opaque.
    lit = COLOR.a < 0.35 ? 1.0 : 0.0;
    if (COLOR.a > 0.4 && COLOR.a < 0.6) {
        float weight = 0.5 - VERTEX.x;
        VERTEX.z += weight * 1.85 * sin(TIME * 2.4 + weight * 3.2);
        VERTEX.y -= weight * (0.12 + 0.10 * sin(TIME * 1.8));
    }
    point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    tint = COLOR.rgb;
}

void fragment() {
    vec3 n = abs((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
    vec2 uv = n.y > 0.65 ? point.xz : vec2(n.x > n.z ? point.z : point.x, point.y);
    bool stone = tint.b > tint.r * 0.39 && tint.b < tint.r;
    bool roof = tint.b > tint.r;
    vec2 block = uv * (roof ? vec2(8.0, 10.0) : vec2(3.2, 6.4));
    block.x += mod(floor(block.y), 2.0) * 0.5;
    float value = texture(noise_field, (floor(block) + 0.5) / 256.0).r;
    vec2 seam = min(fract(block), 1.0 - fract(block));
    vec2 aa = max(fwidth(uv) * vec2(3.2, 6.4), vec2(0.01));
    vec2 joint = smoothstep(vec2(0.0), aa + 0.045, seam);
    float course = min(joint.x, joint.y);
    float facing = (0.76 + 0.38*value) * (0.68 + 0.32*course);
    // Split timber, reed and hide into narrow lengths with a longer grain.
    // Use the gable's slope so the grain follows both faces of a pitched roof.
    vec2 fibre_uv = vec2(uv.x, point.y + 0.37 * point.z);
    float fibre = texture(noise_field, fibre_uv * vec2(0.13,0.019)).r;
    float wear = texture(noise_field, uv * 0.055).r;
    float timber = (0.69 + 0.53 * fibre) * (0.81 + 0.34 * wear);
    ALBEDO = tint * ((stone || roof) ? facing : timber);
    EMISSION = tint * lit * (0.71 + 0.38 * wear);
    ROUGHNESS = 0.84;
    SPECULAR = 0.22;
}
