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

// Low-frequency changes in drainage and exposed bedrock should cross texture seams.
float stone_hash(vec2 cell) {
    vec3 n = fract(cell.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float patch_field(vec2 p) {
    vec2 cell = floor(p);
    vec2 t = smoothstep(vec2(0.0), vec2(1.0), fract(p));
    return mix(mix(stone_hash(cell), stone_hash(cell + vec2(1.0, 0.0)), t.x),
               mix(stone_hash(cell + vec2(0.0, 1.0)), stone_hash(cell + vec2(1.0)), t.x), t.y);
}

// Stone courses follow the keep's orientation. Break the paving up towards the grassy verge.
float setts(vec2 p, float grain) {
    vec2 blocks = vec2(dot(p, paving), dot(p, vec2(-paving.y, paving.x))) * vec2(1.17, 1.86);
    float footprint = max(fwidth(blocks.x), fwidth(blocks.y));
    blocks += (grain - .22) * .19;
    blocks.x += mod(floor(blocks.y), 2.0) * .5;
    vec2 edge = abs(fract(blocks) - .5);
    float joint = max(edge.x, edge.y);
    float blur = clamp(fwidth(joint), .025, .24);
    float stone = .97 + .20 * stone_hash(floor(blocks));
    float mortar = .43 * smoothstep(.44 - blur, .44 + blur, joint);
    return mix(stone - mortar, .97, smoothstep(.36, 1.25, footprint));
}

void fragment() {
    vec2 p = world.xz;
    // Match the 500 m flanks and the 50 m rise of the rear arc in the town plans.
    float half_rear = 250.0;
    float across = (p.x - 3.0) / half_rear;
    float rear = 36.0 - sqrt(219375.0) - 50.0 * (1.0 - across * across);
    float side_slope = 175.0 / sqrt(219375.0);
    vec2 strata = vec2(.8 * p.x + .6 * p.y, -.6 * p.x + .8 * p.y);
    float basin = patch_field(strata / vec2(42.0, 24.0));
    float outcrop = patch_field(p / 9.0 + basin * 1.7);
    float fleck = patch_field(strata / 2.3 + outcrop);
    vec2 bends = vec2(outcrop - .5, fleck - .5) * 1.5;
    // Let coherent mineral bands take over once individual grains fall below a pixel.
    float detail = 1.0 - smoothstep(.26, 2.8, length(fwidth(p)));
    vec3 chips = texture(gravel, (strata + bends * .3) / 62.0).rgb;
    float grain = mix(.22, chips.g, .35 + .65 * detail);
    float wear = .22 + .24 * (outcrop - .5) + .17 * (fleck - .5);
    vec2 q = p + bends + vec2(grain - .25, wear - .25);
    // Red measures wear along the lane. Green softens the transition into each building's foot.
    vec2 plot = texture(lanes, mix(p, q, .34) * lane_uv.xy + lane_uv.zw).rg;
    float traffic = plot.r + smoothstep(.0, .24, plot.r) * (.51 * (grain - .22) + .64 * (wear - .22));
    float lane = smoothstep(.11, .56, traffic);
    vec3 ground = texture(earth, (p + bends + basin * 6.0) / 76.0).rgb;
    float drainage = .51 * basin + .32 * outcrop + .17 * fleck;
    float broken = smoothstep(.28, .52, wear * .8 + grain * .58 + (basin - .5) * .24);
    vec3 surface = mix(soil, ground, frozen ? .72 : .49);
    vec3 shade = mix(vec3(.54,.65,.76), vec3(1.46,1.27,1.04), smoothstep(.26,.76,drainage));
    surface *= mix(shade, vec3(1.0), frozen ? .52 : .0);
    surface *= clamp(.65 + 1.45 * grain, .62, 1.42);
    surface = mix(surface, (soil + .12) * chips * 2.1, broken * (frozen ? .12 : .4));
    vec3 path = track * clamp(.47 + 1.35 * grain + .95 * wear, .48, 1.5);
    if (dot(paving, paving) > .5) {
        path *= mix(1.0, setts(p, grain), smoothstep(.25, .65, traffic));
    } else {
        // Two lighter wheel marks and a narrow, darker verge on the earthen ways.
        float rut = 1.0 - smoothstep(.025, .16, abs(plot.r - .76 + .25 * (wear - .22)));
        path *= .82 + .39 * rut;
    }
    float verge = 1.0 - smoothstep(.02, .23, abs(traffic - .2));
    surface = mix(surface, path, lane) * (1.0 - .26 * verge);
    float foot = smoothstep(.0, .94, plot.g + plot.g * (grain - .22));
    surface *= 1.0 - foot * (.47 - .17 * lane);
    float damp = (marsh || river || coast) ? 1.0 - smoothstep(.21, .46, drainage) : .0;
    surface *= 1.0 - .22 * damp;
    float dry = clamp(.97 - .18 * lane - .21 * wear - .29 * damp, .38, .98);
    float wet = 0.0;
    vec2 current = p * vec2(.015, .068);
    if (!frozen) {
        current.y -= TIME * (river ? .04 : .01);
    }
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
        float ripple = texture(gravel, current).r;
        float shoal = smoothstep(-9.0, .0, bank + (wear-.2)*4.0);
        vec3 lake = frozen ? mix(vec3(.18,.34,.47), vec3(.49,.69,.78), shoal)
                           : mix(vec3(.012,.065,.132), vec3(.048,.205,.183), shoal);
        lake *= .61 + .55 * basin + .64 * ripple;
        if (!frozen) {
            float crest = sin(p.y * 3.2 + 6.4 * fleck + 1.4 * sin(p.x * .82) - TIME * 1.6);
            float glint = smoothstep(.75, 1.0, crest) * smoothstep(.29, .54, wear + ripple);
            lake += vec3(.11,.16,.21) * glint * detail * smoothstep(.17, .41, ripple);
            lake = mix(lake, chips * vec3(.36,.51,.37), .62 * shoal * shoal);
            float foam = 1.0 - smoothstep(.0, .63, abs(bank + .58 + .28 * crest));
            lake += .26 * foam * smoothstep(.16, .37, ripple + grain);
        }
        // A damp strip of gravel above the waterline blends into the bank.
        surface = mix(surface, (surface * .38 + chips * .24), 1.0 - smoothstep(.0, 3.2, bank));
        surface = mix(lake, surface, smoothstep(-.4, .45, bank));
        wet = 1.0 - smoothstep(-.4, .9, bank);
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
        float bank = 1.0 - smoothstep(2.1, 4.2, edge);
        surface *= 1.0 - .34 * bank;
        if (lava) {
            // Cooling rafts break up the flow. Keep the distant channel below the glow of the keep.
            float flow = texture(gravel, current.yx + bends * .014).g;
            float heat = smoothstep(.27, .58, flow + grain + .15 * (fleck - .5));
            vec3 melt = mix(vec3(.36,.024,.004), vec3(3.2,.62,.034), heat);
            EMISSION = (melt * water + vec3(.23,.018,.002) * bank) * mix(.35, 1.0, smoothstep(-400.0, -70.0, p.y));
        } else {
            vec3 pool = mix(vec3(.012,.048,.057), vec3(.087,.127,.056), smoothstep(.6, 2.3, edge + wear));
            surface = mix(surface, pool * (.48 + basin + grain), water);
            wet = water;
        }
    }
    // Let the sky itself show through at the rim. Keep the centre opaque in the depth prepass.
    vec3 rocks = texture(relief, (strata + bends * .3) / 62.0).rgb;
    rocks.xy = vec2(.5) + mat2(vec2(.8,.6), vec2(-.6,.8)) * (rocks.xy - vec2(.5));
    NORMAL_MAP = mix(rocks, texture(relief, current).rgb, wet);
    NORMAL_MAP_DEPTH = mix((.32 + .44 * detail) * (1.0 - .24 * lane), frozen ? .035 : .075, wet);
    ROUGHNESS = mix(dry, frozen ? .42 : .29, wet);
    SPECULAR = .2 + .2 * wet;
    ALBEDO = surface;
    // Begin the fade beyond the last terraces and the channel following their curve.
    float rim = max(abs(p.x - 3.0) - half_rear, rear - p.y);
    ALPHA = 1.0 - smoothstep(16.0, 100.0, rim + wear * 6.0);
}
