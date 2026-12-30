// Beyond the last houses, dissolve the roads into town_sky's painted hills.
shader_type spatial;
render_mode depth_prepass_alpha;
uniform sampler2D gravel : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D lava_light : source_color, hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth_normal : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D earth_ao : filter_linear_mipmap, repeat_enable;
uniform sampler2D earth_roughness : filter_linear_mipmap, repeat_enable;
uniform sampler2D cliff : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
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
uniform bool cavern;
varying vec3 world;
varying float slope;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    slope = length(normalize(MODEL_NORMAL_MATRIX * NORMAL).xz);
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
    float cloud = patch_field(p / vec2(85.0, 48.0) + vec2(.15, .81));
    float basin = patch_field(strata / vec2(42.0, 24.0) + cloud);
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
    vec2 lane_coord = mix(p, q, .34) * lane_uv.xy + lane_uv.zw;
    vec2 plot = texture(lanes, lane_coord).rg;
    // Let wheel tracks wander inside the surveyed road. Feather loose gravel onto
    // the shoulders without moving foundations or changing the route along a bank.
    vec2 drift = vec2(outcrop - .5, basin - .5) * 1.6 + .25 * bends;
    drift *= lane_uv.xy * (1.0 - plot.g);
    float trail = texture(lanes, lane_coord + drift).r;
    float shoulder = max(plot.r, texture(lanes, lane_coord - drift).r);
    float traffic = mix(plot.r, trail, .76);
    traffic += smoothstep(.0, .22, traffic) * (.72 * (grain - .22) + .86 * (wear - .22));
    float lane = smoothstep(.08, .73, traffic);
    vec2 soil_uv = (p + bends + basin * 6.0) / 76.0;
    // The map's cooled plates and their fissures must share UVs, even on a steep bank.
    if (lava) {
        soil_uv = (p + .42 * bends + vec2(basin, cloud) * 5.0) / 118.0;
    }
    vec3 ground = texture(earth, soil_uv).rgb;
    float drainage = .51 * basin + .32 * outcrop + .17 * fleck;
    // Sample loose stones independently of the fine gravel. Projecting the cliff's
    // parallel beds across rolling soil leaves long stripes through grass and paths.
    vec2 rubble_uv = (vec2(-p.y, p.x) + .47 * bends + vec2(basin, outcrop)) / 96.0;
    float scree = texture(gravel, rubble_uv).g;
    float fracture = clamp((scree - .21) * (1.3 + .8 * detail)
        + .29 * (fleck - .5) + .16 * (outcrop - .5), -.62, .76);
    float ledge = smoothstep(.14, .38, slope + .12 * fracture + .14 * (fleck - .5));
    float debris = smoothstep(.56, .86, drainage + .16 * fracture + .65 * (grain - .22));
    float exposure = mix(debris * (frozen ? .16 : .58), 1.0, ledge);
    vec3 mineral = mix(soil, vec3(.23, .216, .19), frozen ? .48 : .34);
    if (lava) {
        mineral = vec3(.043, .033, .041);
        exposure = max(ledge, .45 * debris);
    }
    mineral *= clamp(.71 + .92 * fracture + 1.35 * grain, .34, 1.69);
    vec3 surface = mix(soil, ground, frozen ? .72 : .49);
    if (lava) {
        // Keep the dark ropes of solidified basalt visible between hot seams.
        surface = ground * vec3(1.59, .73, .71);
    }
    vec3 shade = mix(vec3(.54,.65,.76), vec3(1.46,1.27,1.04), smoothstep(.26,.76,drainage));
    surface *= mix(shade, vec3(1.0), frozen ? .52 : .0);
    surface *= clamp(.65 + 1.45 * grain, .62, 1.42);
    bool fertile = (coast && !frozen) || river || marsh;
    if (fertile) {
        // Moss catches in sheltered cracks, leaving bare stone along the crests.
        float moss = smoothstep(.14, .56, outcrop - .44 * fracture + .18 * fleck - slope);
        surface *= mix(vec3(1.13, .97, .87), vec3(.54, .71, .59), moss);
        mineral = mix(mineral, surface * .8, moss * .73);
    }
    surface = mix(surface, mineral, exposure);
    vec3 path = track * clamp(.39 + 1.15 * grain + .94 * wear + .31 * fracture, .39, 1.32);
    // The worn bed sits below its grassy shoulders. Compacted wheel ruts get
    // a second, narrower cut, while the crowns of the paving catch the light.
    float bed = -.085 * smoothstep(.06, .82, plot.r);
    float joint = .0;
    if (dot(paving, paving) > .5) {
        float blocks = mix(1.0, setts(p, grain), smoothstep(.25, .65, traffic));
        path *= blocks;
        joint = max(.0, 1.0 - blocks);
    } else {
        // Two lighter wheel marks and a narrow, darker verge on the earthen ways.
        float rut = 1.0 - smoothstep(.025, .18, abs(trail - .76 + .25 * (wear - .22)));
        path *= .83 + .45 * rut;
        bed -= .032 * rut;
    }
    float verge = (1.0 - lane) * smoothstep(.0, .38, shoulder);
    surface = mix(surface, mix(mineral, path, .52), verge * (.34 + .55 * fleck));
    surface = mix(surface, path, lane) * (1.0 - .24 * verge);
    // Broad breaks in cloud cover cross roads, grass and rock together.
    float sun = smoothstep(.25, .71, .7 * cloud + .24 * basin + .06 * outcrop);
    // Let the lower streets fall into cool shade at the feet of the hills.
    // Snow carries the blue of the overcast into sheltered areas.
    float flank = abs(p.x - 3.) / (75. + .37 * (36. - min(36., p.y)));
    float frame = smoothstep(.38, 1.14, flank + .28 * (basin - .5));
    float near_bank = smoothstep(-85., 56., p.y + 32. * (basin - .5));
    float open = (1. - .43 * frame) * (1. - .34 * near_bank);
    surface *= mix(vec3(.42,.52,.67), vec3(1.13,1.085,1.02), sun) * open;
    if (frozen) {
        float shade = 1. - smoothstep(.34, .78, cloud + .31 * (basin - .5));
        surface *= mix(vec3(.97,.96,1.), vec3(.28,.39,.61), shade);
    }
    if (fertile) {
        // Smaller breaks in the canopy inside the forest, open meadow at the lake.
        float shaft = smoothstep(.34, .72, .45 * outcrop + .39 * basin + .16 * fleck);
        surface *= mix(vec3(.64, .77, .87), vec3(1.28, 1.13, .97), shaft) * (coast ? 1.07 : 1.0);
    }
    float foot = smoothstep(.0, .94, plot.g + plot.g * (grain - .22));
    // Under an eave, reflected skylight is cooler than the exposed soil.
    surface *= mix(vec3(1.0), vec3(.56, .605, .68), foot * (1.0 - .28 * lane));
    float damp = fertile ? 1.0 - smoothstep(.21, .46, drainage) : .0;
    surface *= 1.0 - .22 * damp;
    float dry = clamp(.97 - .18 * lane - .21 * wear - .29 * damp, .38, .98);
    if (cavern) {
        // Water seeps into the joints and collects in the lower streets.
        // Keep the tops of the steps dry and the path legible.
        float seep = (1. - smoothstep(.18, .53, drainage + slope + .22 * fleck - .17 * joint))
            * (1. - smoothstep(1., 5., world.y));
        surface *= mix(vec3(.78, .82, .86), vec3(.32, .39, .49), seep);
        dry = mix(dry, .19, seep);
    }
    float wet = 0.0;
    vec2 current = p * vec2(.007, .026);
    if (!frozen) {
        current.y -= TIME * (river ? .015 : .005);
    }
    // At grazing angles more of the cloudy sky is reflected in open water.
    float grazing = 1.0 - clamp(dot(NORMAL, VIEW), .0, 1.0);
    float reflection = grazing * grazing * grazing * grazing * grazing;
    vec3 sky = mix(vec3(.085, .119, .151), vec3(.32, .43, .52), sun);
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
        float ripple = texture(gravel, current + .003 * bends).r;
        float shoal = smoothstep(-6.0, .0, bank + (wear-.2)*4.0 + .7 * fracture);
        vec3 lake = mix(vec3(.14,.28,.41), vec3(.51,.68,.77), shoal);
        lake *= .68 + .46 * basin + .45 * ripple + .16 * fracture;
        if (!frozen) {
            float chop = sin(p.y * 1.64 + 4.1 * fleck + p.x * .36 - TIME * 1.25);
            float crest = sin(p.y * 3.2 + 5.2 * fleck + 1.2 * chop - TIME * 1.6);
            float glint = smoothstep(.78, 1.0, crest) * smoothstep(.39, .65, wear + ripple);
            float open_water = smoothstep(.0, river ? 7.0 : 20.0, -bank);
            vec3 depths = river ? vec3(.006,.045,.048) : vec3(.009,.042,.076);
            lake = mix(depths, vec3(.026,.13,.115), shoal) * (.63 + .62 * basin);
            lake = mix(lake, chips * vec3(.32,.44,.28), .64 * shoal * shoal);
            float mirror = clamp(reflection + .33 * (ripple - .22) + .04 * chop, .0, .72);
            lake = mix(lake, sky, mirror * (.18 + .54 * open_water));
            lake += vec3(.39,.46,.54) * glint * detail * smoothstep(-.4,.85,chop);
            float foam = 1.0 - smoothstep(.0, .68, abs(bank + .58 + .28 * crest));
            lake += .19 * foam * smoothstep(.32, .61, ripple + grain);
        }
        // A damp strip of gravel above the waterline blends into the bank.
        float waterline = bank + .55 * fracture;
        surface = mix(surface, .42 * mineral + .16 * chips, 1.0 - smoothstep(.0, 4.2, waterline));
        surface = mix(lake, surface, smoothstep(-.4, .45, waterline));
        wet = 1.0 - smoothstep(-.4, .9, waterline);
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
        float edge = channel * .5 + wear * 2.0 + grain + 3.2 * max(plot.g, lane) + .32 * fracture;
        float water = 1.0 - smoothstep(1.7, 2.6, edge);
        float bank = 1.0 - smoothstep(2.1, 4.2, edge);
        surface *= 1.0 - .34 * bank;
        if (lava) {
            // The paving and the aprons around buildings sit on a cooled crust.
            float open_rock = (1.0 - smoothstep(.0, .48, max(shoulder, foot))) * (1.0 - exposure);
            float hot = smoothstep(.26, .71, .63 * basin + .37 * outcrop);
            vec3 seams = texture(lava_light, soil_uv).rgb * open_rock * (.28 + 1.49 * hot);
            // Slower, darker rafts near the banks, small orange cores in the current.
            float flow = texture(cliff, current.yx + bends * .014).g;
            float core = 1.0 - smoothstep(.65, 2.4, edge);
            float heat = smoothstep(.14, .56, flow + .28 * core + .26 * (fleck - .5));
            vec3 melt = mix(vec3(.25,.002,.001), vec3(2.4,.083,.005), heat);
            melt += vec3(.95,.24,.018) * smoothstep(.83, 1.0, heat);
            vec3 glow = vec3(.27,.005,.001) * bank;
            EMISSION = seams + (melt * water + glow) * mix(.35, 1.0, smoothstep(-400.0, -70.0, p.y));
        } else {
            float reeds = smoothstep(.6, 2.3, edge + wear);
            vec3 pool = mix(vec3(.012,.048,.057), vec3(.087,.127,.056), reeds);
            pool = mix(pool * (.48 + basin + grain), sky, .33 * reflection * (1.0 - reeds));
            surface = mix(surface, pool, water);
            wet = water;
        }
    }
    // Carry the local soil's normal, porosity and roughness into the verges.
    // Gravel takes over on worn paths and exposed slopes. Fade subpixel grit.
    float soil_weight = (1.0 - lane) * (1.0 - exposure);
    vec2 loam = texture(earth_normal, soil_uv).xy - vec2(.5);
    vec2 rocks = texture(relief, (strata + bends * .3) / 62.0).xy - vec2(.5);
    vec2 bump = mat2(vec2(.8,-.6), vec2(.6,.8)) * rocks;
    bump = mix(bump, loam, .84 * soil_weight) * (.28 + .72 * detail);
    float pore = (1.0 - texture(earth_ao, soil_uv).r) * soil_weight * detail;
    dry = mix(dry, texture(earth_roughness, soil_uv).r, .48 * soil_weight);
    // Cross the screen differentials to recover a world-space slope for the
    // road cut at any camera angle. Suppress unresolved ruts near the horizon.
    vec2 du = dFdx(p), dv = dFdy(p);
    float det = du.x * dv.y - du.y * dv.x;
    vec2 grad = dFdx(bed) * vec2(dv.y, -dv.x) + dFdy(bed) * vec2(-du.y, du.x);
    grad *= sign(det) / max(abs(det), .00001);
    bump += vec2(-grad.x, grad.y) * (.53 * detail / (1.0 + length(grad)));
    if (river || coast || marsh) {
        bump = mix(bump, texture(relief, current).xy - vec2(.5), wet);
    }
    float depth = mix((.32 + .44 * detail + .22 * ledge) * (1.0 - .24 * lane), frozen ? .035 : .075, wet);
    vec3 offset = (VIEW_MATRIX * vec4(bump.x, .0, -bump.y, .0)).xyz;
    NORMAL = normalize(NORMAL + (offset - NORMAL * dot(offset, NORMAL)) * (2.0 * depth));
    ROUGHNESS = mix(dry, frozen ? .42 : .29, wet);
    SPECULAR = .2 + .2 * wet;
    AO = 1.0 - (1.0 - wet) * min(.54, .38 * foot + .81 * pore + .56 * joint);
    AO_LIGHT_AFFECT = .34;
    ALBEDO = surface * mix(COLOR.rgb, vec3(1.), wet);
    // Begin the fade beyond the last terraces and the channel following their curve.
    float rim = max(abs(p.x - 3.0) - half_rear, rear - p.y);
    ALPHA = 1.0 - smoothstep(16.0, 100.0, rim + wear * 6.0);
}
