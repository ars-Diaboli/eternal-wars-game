// Beyond the last houses, dissolve the roads into town_sky's painted hills.
shader_type spatial;
render_mode depth_prepass_alpha;
uniform sampler2D gravel : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D lanes : filter_linear, repeat_disable;
uniform vec4 lane_uv;
uniform vec2 paving = vec2(0.0);
uniform vec3 soil : source_color;
uniform vec3 track : source_color;
uniform bool coast;
uniform bool river;
uniform bool frozen;
uniform bool marsh;
uniform bool lava;
varying vec3 world;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// Stone courses follow the keep's orientation. Break the paving up towards the grassy verge.
float setts(vec2 p, float grain) {
    vec2 blocks = vec2(dot(p, paving), dot(p, vec2(-paving.y, paving.x))) * vec2(1.17, 1.86);
    blocks += (grain - .22) * .19;
    blocks.x += mod(floor(blocks.y), 2.0) * .5;
    vec2 edge = abs(fract(blocks) - .5);
    float joint = max(edge.x, edge.y);
    float blur = clamp(fwidth(joint), .025, .24);
    return 1.04 - .38 * smoothstep(.44 - blur, .44 + blur, joint);
}

void fragment() {
    vec2 p = world.xz;
    // Match the 500 m flanks and the 50 m rise of the rear arc in the town plans.
    float half_rear = 250.0;
    float across = (p.x - 3.0) / half_rear;
    float rear = 36.0 - sqrt(219375.0) - 50.0 * (1.0 - across * across);
    float side_slope = 175.0 / sqrt(219375.0);
    vec2 bends = vec2(sin(p.y * .83), sin(p.x * .57)) * .39;
    float grain = texture(gravel, p / 11.0).g;
    float wear = texture(gravel, p / 38.0 + bends * .011).g;
    vec2 q = p + bends + vec2(grain - .25, wear - .25);
    // Red measures wear along the lane. Green softens the transition into each building's foot.
    vec2 plot = texture(lanes, mix(p, q, .34) * lane_uv.xy + lane_uv.zw).rg;
    float traffic = plot.r + smoothstep(.0, .24, plot.r) * (.39 * (grain - .22) + .29 * (wear - .22));
    float lane = smoothstep(.14, .57, traffic);
    // Offset the repeat with broad mineral bands across the longer slopes.
    vec2 strata = texture(gravel, p / 91.0).rg - vec2(.23);
    vec3 ground = texture(earth, (p + .18 * bends + 3.5 * strata) / 24.0).rgb;
    // Break up the flat soil between buildings with broad patches of exposed stone,
    // then lay the fine aggregate across their edges and into the road.
    vec3 chips = texture(gravel, p * .18 + bends * .036, 1.35).rgb;
    float broken = smoothstep(.19, .45, wear * .72 + grain * .46 + .25 * chips.r + .5 * strata.r);
    vec3 surface = mix(soil, ground, frozen ? .72 : .49);
    surface *= clamp(.42 + .92 * grain + 1.6 * wear, .39, 1.53);
    surface = mix(surface, (soil + .12) * chips * 2.1, broken * (frozen ? .1 : .35));
    vec3 path = track * clamp(.46 + 1.75 * grain + .79 * wear, .43, 1.6);
    if (dot(paving, paving) > .5) {
        path *= mix(1.0, setts(p, grain), smoothstep(.25, .65, traffic));
    } else {
        // Two lighter wheel marks and a narrow, darker verge on the earthen ways.
        float rut = 1.0 - smoothstep(.02, .17, abs(traffic - .76));
        path *= .87 + .26 * rut;
    }
    float verge = 1.0 - smoothstep(.02, .23, abs(traffic - .2));
    surface = mix(surface, path, lane) * (1.0 - .26 * verge);
    surface *= clamp(.88 + chips.g * .62, .83, 1.18);
    surface *= 1.0 - plot.g * (.32 - .1 * lane);
    float dry = clamp(.97 - .18 * lane - .21 * wear, .59, .98);
    float wet = 0.0;
    if (coast || river) {
        // Harbor mouth by the market, then the pine-covered headland. Match TownLanes.BanksAt.
        float point = 12.0 + 30.0 * (1.0 - smoothstep(-21.0, 17.0, p.y)) + 159.0 * (1.0 - smoothstep(-430.0, -20.0, p.y));
        float bank = q.x + 31.0 + point - 2.3 * sin((p.y - 17.0) * .16) - 1.4 * sin((p.y - 17.0) * .06) + 2.0 * wear;
        if (river) {
            // Sylvan's river narrows at the bridge, with a stony bank on each side.
            float along = min(q.y, 0.0) + 154.0;
            // Cubing the bend keeps the stream parallel to the side where it crosses the bridge.
            float bend = sin(.07 * along);
            float centre = -116.0 + side_slope * along + 3.0 * bend * bend * bend;
            bank = abs(q.x - centre) - 6.0 - 4.0 * smoothstep(0.0, 24.0, abs(along)) + wear * 3.0;
        }
        float ripple = texture(gravel, p * vec2(.048, .32)).r;
        vec3 shallows = frozen ? vec3(.32, .53, .68) : vec3(.038, .122, .138);
        vec3 lake = shallows * (.44 + .65 * smoothstep(-9.0, .0, bank) + 1.4 * ripple);
        float crest = sin(p.y * 6.0 + 1.9 * sin(p.x * 1.62) + 17.0 * ripple);
        lake += .13 * smoothstep(.82, 1.0, crest) * smoothstep(.18, .39, wear + ripple);
        if (!frozen) {
            float shoal = smoothstep(-3.8, .0, bank + (wear-.2)*2.0);
            lake = mix(lake, chips * vec3(.36,.51,.37), .58*shoal);
        }
        surface = mix(lake, surface, smoothstep(-.4, .45, bank));
        surface += .16 * (1.0 - smoothstep(.0, .46, abs(bank)));
        wet = 1.0 - smoothstep(-1.0, .0, bank);
    }
    if (marsh || lava) {
        // The side channels diverge toward the far corners of the wider upper town.
        float spread = clamp((36.0 - q.y) * side_slope, 0.0, 175.0);
        float channel = min(abs(q.x + 75.0 + spread + 4.5 * sin(.11 * q.y)), abs(q.x - 87.0 - spread + 5.0 * sin(.08 * q.y)));
        channel = min(channel, abs(q.y - rear + 7.0 + 4.0 * sin(.085 * q.x)));
        if (marsh) {
            channel = min(channel, abs(q.y - 43.0 + 4.2 * sin(.125 * q.x)) + 12.0 * (1.0 - smoothstep(.0, 12.0, p.x)));
        }
        // Allow a rocky apron beneath a building or a causeway near a channel.
        float edge = channel * .5 + wear * 2.0 + grain + 3.2 * max(plot.g, lane);
        float water = 1.0 - smoothstep(1.7, 2.6, edge);
        surface = mix(surface, vec3(.02, .09, .09) * (.8 + grain), water);
        wet = water;
        if (lava) {
            EMISSION = vec3(2.4, .27, .025) * water * (.35 + 1.6 * grain + smoothstep(.6, 1.9, edge));
        }
    }
    // Let the sky itself show through at the rim. Keep the centre opaque in the depth prepass.
    vec3 rocks = texture(relief, p / 11.0).rgb;
    rocks.xy += .22 * (texture(relief, p * .18, 1.35).xy - .5);
    NORMAL_MAP = mix(rocks, texture(relief, p * vec2(.035,.18), 1.25).rgb, wet);
    NORMAL_MAP_DEPTH = mix(.76 - .18 * lane, frozen ? .055 : .13, wet);
    ROUGHNESS = mix(dry, frozen ? .42 : .29, wet);
    SPECULAR = .2 + .2 * wet;
    ALBEDO = surface;
    // Begin the fade beyond the last terraces and the channel following their curve.
    float rim = max(abs(p.x - 3.0) - half_rear, rear - p.y);
    ALPHA = 1.0 - smoothstep(16.0, 100.0, rim + wear * 6.0);
}
