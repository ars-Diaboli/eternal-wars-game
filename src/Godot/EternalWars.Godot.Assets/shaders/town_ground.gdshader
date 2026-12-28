// Beyond the last houses, dissolve the roads into town_sky's painted hills.
shader_type spatial;
render_mode depth_prepass_alpha;
uniform sampler2D gravel : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 soil : source_color;
uniform vec3 track : source_color;
uniform bool coast;
uniform bool frozen;
uniform bool marsh;
uniform bool lava;
varying vec3 world;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float lane(vec2 p, vec2 a, vec2 b) {
    vec2 ab = b - a;
    return length(p - a - ab * clamp(dot(p - a, ab) / dot(ab, ab), 0.0, 1.0));
}

void fragment() {
    vec2 p = world.xz;
    vec2 bends = vec2(sin(p.y * .83), sin(p.x * .57)) * .39;
    float grain = texture(gravel, p / 8.0).g;
    float wear = texture(gravel, p / 38.0 + bends * .011).g;
    vec2 q = p + bends + vec2(grain - .25, wear - .25);
    vec2 junction = vec2(3.0, 4.0);
    float d = min(lane(q, vec2(-2.0, 23.0), junction), lane(q, junction, vec2(16.0, -3.0)));
    d = min(d, lane(q, vec2(-18.0, 12.0), vec2(2.0, 14.0)));
    d = min(d, lane(q, vec2(2.0, 14.0), vec2(33.0, 8.0)));
    d = min(d, lane(q, junction, vec2(-6.0, -13.0)));
    d = min(d, lane(q, vec2(-5.0, 1.0), vec2(5.0, -1.0)));
    d = min(d, lane(q, vec2(-6.0, -13.0), vec2(-23.0, -15.0)));
    d = min(d, lane(q, vec2(31.0, 8.0), vec2(53.0, 1.0)));
    d = min(d, lane(q, vec2(-13.0, -14.0), vec2(-11.0, 10.0)));
    vec3 surface = mix(soil, track, 1.0 - smoothstep(.62, 1.65, d + wear * .5));
    surface *= clamp(.39 + grain * 1.4 + wear, .35, 1.68);
    ROUGHNESS = .91;
    if (coast) {
        // Harbor mouth by the market, then the pine-covered headland.
        float point = 13.0 * (1.0 - smoothstep(-11.0, 6.0, p.y)) + 15.0 * (1.0 - smoothstep(-45.0, -28.0, p.y));
        float bank = q.x + 19.0 + point + 1.7 * sin(p.y * .32) + 1.25 * sin(p.y * .11) + 2.0 * wear;
        float ripple = texture(gravel, p * vec2(.048, .32)).r;
        vec3 shallows = frozen ? vec3(.32, .53, .68) : vec3(.037, .16, .225);
        vec3 lake = shallows * (.44 + .65 * smoothstep(-9.0, .0, bank) + 1.4 * ripple);
        float crest = sin(p.y * 6.0 + 1.9 * sin(p.x * 1.62) + 17.0 * ripple);
        lake += .16 * smoothstep(.82, 1.0, crest) * smoothstep(.18, .39, wear + ripple);
        surface = mix(lake, surface, smoothstep(-.4, .45, bank));
        surface += .16 * (1.0 - smoothstep(.0, .46, abs(bank)));
        ROUGHNESS = mix(.38, .91, smoothstep(-1.0, .0, bank));
    }
    if (marsh || lava) {
        float channel = min(abs(q.x + 27.0 + 2.8 * sin(.22 * q.y)), abs(q.x - 45.0 + 3.2 * sin(.16 * q.y)));
        channel = min(channel, abs(q.y + 38.0 + 3.5 * sin(.17 * q.x)));
        if (marsh) {
            channel = min(channel, abs(q.y - 20.0 + 2.1 * sin(.25 * q.x)) + 6.0 * (1.0 - smoothstep(.0, 6.0, p.x)));
        }
        float edge = channel + wear * 2.0 + grain;
        float water = 1.0 - smoothstep(1.7, 2.6, edge);
        surface = mix(surface, vec3(.02, .09, .09) * (.8 + grain), water);
        ROUGHNESS = mix(.91, .27, water);
        if (lava) {
            EMISSION = vec3(2.4, .27, .025) * water * (.35 + 1.6 * grain + smoothstep(.6, 1.9, edge));
        }
    }
    // Let the sky itself show through at the rim. Keep the centre opaque in the depth prepass.
    ALBEDO = surface;
    ALPHA = 1.0 - smoothstep(44.0, 102.0, length(p) + wear * 8.0);
}
