// The play surface stays on the picking plane. One material continues under the whole surround.
shader_type spatial;
uniform sampler2D grass : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D soil : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grass_relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D soil_relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D stones : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_field : filter_linear, repeat_enable;
uniform vec2 extent;
uniform float variation;
uniform float wall;
varying vec2 point;

void vertex() {
    point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    return texture(noise_field, (i + f*f*(3.0 - 2.0*f) + 0.5) / 256.0).r;
}

void fragment() {
    vec2 q = point + variation;
    float broad = noise_at(q * 0.34);
    float medium = noise_at(q * 1.35);
    float fleck = noise_at(q * 8.0);
    float wear = 0.50*broad + 0.32*medium + 0.18*fleck;
    vec2 uv = point * 0.25 + vec2(broad, medium) * vec2(0.13, 0.025);
    vec2 edge = abs(point - extent * 0.5) - extent * 0.5;
    float border = max(edge.x, edge.y);
    float rim = smoothstep(-0.15, 2.2, border);
    float path = abs(point.y - extent.y*0.5 + (broad - 0.5) * 0.56);
    float dirt = smoothstep(0.52, 0.82, wear + 0.14*(1.0 - smoothstep(0.0, 0.55, abs(border))));
    if (wall > 0.0) {
        float track = smoothstep(wall - 9.0, wall - 1.2, point.x);
        dirt = max(dirt, track * (1.0 - smoothstep(0.50, 1.25, path + (medium - 0.5) * 0.46)));
    }
    vec3 turf = texture(grass, uv).rgb * mix(vec3(0.68,0.54,0.52), vec3(1.65,0.89,0.46), wear);
    vec3 loam = texture(soil, uv).rgb;
    vec3 base = mix(turf, loam, 0.145 + 0.82*dirt);
    vec3 normal = mix(texture(grass_relief, uv).rgb, texture(soil_relief, uv).rgb, dirt);
    if (wall > 0.0) {
        float yard = smoothstep(wall, wall + 0.46, point.x + (fleck - 0.5)*0.14);
        float lane = 1.0 - smoothstep(0.72, 1.32, path + (fleck - 0.5)*0.32);
        vec3 paving = texture(stones, vec2(0.27 + abs(fract(point.y * 0.28) - 0.5)*0.92, point.x * 0.22)).rgb;
        base = mix(base, mix(loam * 0.90, paving * vec3(1.32,1.22,1.07), 0.49 + lane*0.48), yard);
        normal = mix(normal, vec3(0.5, 0.5, 1.0), yard * 0.72);
    }
    float shade = mix(0.70, 1.20, medium * 0.4 + broad * 0.6);
    ALBEDO = base * shade * (1.0 - rim * 0.34);
    NORMAL_MAP = normal;
    NORMAL_MAP_DEPTH = 0.67;
    ROUGHNESS = 0.91;
    SPECULAR = 0.18;
}
