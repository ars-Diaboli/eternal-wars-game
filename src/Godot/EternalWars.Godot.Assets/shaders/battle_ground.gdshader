// The play surface stays on the picking plane. One material continues under the whole surround.
shader_type spatial;
#include "ground_deposit.gdshaderinc"
uniform sampler2D deposits : hint_default_black, filter_linear, repeat_disable;
uniform float margin;
uniform vec4 contact;
uniform bool forest;
uniform bool cold;
uniform bool cursed;
uniform bool sand;
uniform bool grit;
uniform bool breeze;
uniform bool haven;
uniform bool inferno;
uniform bool sylvan;
uniform bool academy;
uniform bool necropolis;
uniform bool dungeon;
uniform bool stronghold;
uniform bool bestiary;
uniform sampler2D ground : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D soil : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ground_relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D soil_relief : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D stones : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise_field : filter_linear, repeat_enable;
uniform sampler2D occlusion : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D roughness_map : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D lava_light : source_color, hint_default_black, filter_linear_mipmap, repeat_enable;
uniform vec4 ground_colour : source_color = vec4(1.0);
uniform vec4 yard_colour : source_color;
uniform bool unpaved;
uniform bool meadow;
uniform bool lava;
uniform bool ice;
uniform bool marsh;
uniform bool shallows;
uniform bool coast;
uniform bool cavern;
uniform bool coal;
uniform vec2 extent;
uniform float variation;
uniform float wall;
uniform bool keep;
varying vec2 point;
varying float bank;
varying float distance_fade;

void vertex() {
    point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
    bank = smoothstep(0.02, 0.26, 1.0 - NORMAL.y + VERTEX.y * 0.07);
    vec2 outside = max(abs(point - extent * 0.5) - extent * 0.5, vec2(0.0));
    distance_fade = smoothstep(3.0, 17.0, length(outside));
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    return texture(noise_field, (i + f*f*(3.0 - 2.0*f) + 0.5) / 256.0).r;
}

// Coarse swathes guide both planting and colour. Break them up with the grain of
// the surface, and keep the tight contact shadow registered with the actual foot.
void terrain_patches(inout vec3 base, inout float gloss, inout vec3 glow, vec3 loam, float broad, float medium, float fleck) {
    vec2 shift = vec2(medium, broad) - 0.5;
    vec2 uv = (point + margin + shift * 0.26) / (extent + 2.0 * margin);
    vec3 patch = texture(deposits, uv).rgb;
    float grain = deposit_pattern(point);
    float breakup = (medium - 0.5) * 0.72 + (fleck - 0.5) * 0.46 + (grain - 0.5) * 0.37;
    float foot = smoothstep(0.10, 0.82, patch.r + 0.32 * breakup);
    float shelter = smoothstep(0.29, 0.89, patch.g + breakup + 0.24 * patch.r);
    float dry = smoothstep(0.36, 0.97, patch.b - breakup * 0.92);
    float value = dot(base, vec3(0.26, 0.60, 0.14));
    float scuff = smoothstep(0.02, 0.55, patch.r - 0.48 * breakup);
    float strength = 1.0;
    if (forest) {
        // Copper litter, deep leaf mould and mossy islands lit through the canopy.
        float shade = smoothstep(0.26, 0.80, 0.7 * broad + 0.3 * medium);
        base *= mix(vec3(0.52,0.61,0.68), vec3(1.48,1.14,0.72), shade);
        base = mix(base, loam * vec3(0.56,0.63,0.56), 0.48 * (1.0 - shade));
        base = mix(base, (0.024 + value) * vec3(0.53,0.86,0.20), shelter * 0.94);
        base = mix(base, (0.035 + value) * vec3(2.15,0.89,0.23), dry * 0.83);
    } else if (meadow) {
        // Short straw with a cooler, richer sward on the sheltered side.
        base *= mix(vec3(0.82,0.90,1.0), vec3(2.15,1.30,0.88), broad);
        base = mix(base, (0.038 + value) * vec3(0.32,1.07,0.26), shelter * 0.81);
        base = mix(base, (0.06 + value) * vec3(1.72,1.38,0.47), dry * 0.74);
    } else if (cold) {
        // Windward striations and the longer, paler drift in the lee of each rock.
        float scour = noise_at(point * vec2(0.9,8.0) + broad);
        float drift = shelter * (0.5 + 0.5 * scour);
        base *= 1.0 + drift * 0.32 - dry * (0.11 + 0.24 * scour);
        base = mix(base, loam, dry * 0.26);
        gloss = max(gloss, dry * 0.26);
        strength = 0.37;
    } else if (marsh || shallows || coast) {
        // Retain the water and its reflections through wet peat and broken wrack.
        float exposed = 1.0 - gloss;
        base *= 1.0 + shelter * 0.24 - dry * 0.23;
        base = mix(base, vec3(0.096,0.11,0.025), exposed * shelter * (marsh ? 0.58 : 0.15));
        float ripple = sin(patch.r * 15.0 - TIME * 1.8 + medium);
        base += vec3(0.09,0.12,0.12) * gloss * scuff * max(0.0, ripple);
        strength = 0.45 * exposed;
    } else if (lava || cavern || cursed) {
        // Cooled basalt, damp rock seams, and a worn trail below the ruined chapel.
        float crust = smoothstep(0.36, 0.88, shelter + 0.32 * grain);
        base *= 1.0 - 0.27 * crust + 0.19 * dry;
        glow *= 1.0 - 0.84 * max(crust, foot);
        if (cavern) gloss = 0.32 * crust;
        if (cursed || coal) {
            float trail = abs(point.y - extent.y * 0.41 + 0.84 * broad + 0.23 * medium);
            float worn = (1.0 - smoothstep(0.17,0.62,trail)) * (1.0 - smoothstep(-1.0,3.8,point.x));
            base = mix(base, loam, worn * (0.32 + 0.43 * fleck));
        }
        strength = 0.52;
    } else {
        // Broken scree follows the foot of the ridge. Sand takes a finer wind comb.
        float debris = smoothstep(0.45,0.83,0.45 * fleck + 0.55 * grain);
        if (sand) debris = noise_at(point * vec2(1.6,13.0) + medium);
        base *= 1.0 + 0.18 * dry - 0.28 * shelter;
        base = mix(base, loam, (0.12 + 0.42 * debris) * shelter);
        strength = 0.68;
    }
    base = mix(base, loam * 0.86, strength * scuff * (0.92 - 0.58 * shelter));
    float damp = ground_deposit(base, contact, grain, 1.0, 0.0, scuff * strength);
    base *= 1.0 - 0.58 * foot;
    gloss = max(gloss, 0.41 * damp + (forest || meadow ? 0.26 * shelter : 0.0));
}

// A service lane forks towards the inn and the lower terrace. Setts cross
// the worn wheel tracks, with grass in the damp joints at the wall foot.
void haven_street(inout vec3 court, inout float band, inout vec3 glow, float lane, float beyond,
        float medium, float fleck, float broad) {
    float z = point.y - extent.y * 0.5;
    float spur = beyond + 2.45 - (z < 0.0 ? 0.45 : 0.34) * abs(z) + (medium - 0.5) * 0.28;
    float branch = 1.0 - smoothstep(0.42, 0.75, abs(spur) + 0.18 * (fleck - 0.5));
    float street = max(lane, branch);
    vec2 course = point * vec2(3.2, 4.8);
    course.x += 0.5 * mod(floor(course.y), 2.0);
    float stone = noise_at(floor(course));
    vec2 edge = min(fract(course), 1.0 - fract(course));
    float joint = 1.0 - smoothstep(0.0, 0.17, min(edge.x, edge.y));
    float patina = smoothstep(0.29, 0.78, broad * 0.62 + medium * 0.38 + 0.20 * joint);
    float damp = (1.0 - smoothstep(0.38, 2.2, point.x - wall)) * (1.0 - lane);
    float moss = (1.0 - street) * patina * (damp + 0.50 * joint);
    court = mix(court * vec3(0.84,0.93,1.08), court * vec3(1.23,1.04,0.81), street);
    court *= (0.79 + 0.41 * stone) * (1.0 - mix(0.15, 0.32, smoothstep(0.0,1.0,beyond)) * joint);
    court = mix(court, vec3(0.034,0.051,0.019), min(0.85, moss));
    band += (1.0 - lane) * branch * 0.56 + 0.24 * (broad - 0.5);
    float verge = 1.0 - smoothstep(0.015, 0.085, abs(abs(spur) - 0.56));
    band += verge * (1.0 - lane) * 0.33;
    // Warm light on the two sills and under the lamps beside the gate.
    float threshold = length(vec2(beyond - 1.12, abs(z) - 3.48));
    float gate = length(vec2(point.x - wall - 0.27, abs(z) - 0.77));
    float lamp = 1.0 - smoothstep(0.02, 1.17, min(threshold, gate * 1.43));
    glow += vec3(0.15,0.063,0.012) * lamp * lamp * (0.73 + 0.42 * fleck);
}

// Run a second route out to the gallery and the workshops. Measure everything
// from the gate and the last column so the floor still fits a fort without a keep.
void town_street(inout vec3 court, inout float band, inout vec3 glow, inout float sheen,
        float road, float lane, float beyond, float medium, float fleck, float broad) {
    float z = point.y - extent.y * 0.5;
    float apron = point.x - wall;
    float grain = fleck - 0.5;
    // Keep fine texture in the unpaved parts, where the road texture is
    // mostly replaced by moss, silt or dust. Break the verge at two scales.
    float grit_value = texture(noise_field, point * 0.15).r - 0.5;
    float grit_mask = grit_value * 0.65 + grain * 0.35;
    float stain = 0.51 * broad + 0.32 * medium + 0.17 * fleck;
    float spur = beyond + 2.48 - abs(z) * (z < 0.0 ? 0.47 : 0.33);
    if (sylvan || stronghold) spur += 0.29 * sin(z * 1.48) + (medium - 0.5) * 0.34;
    float branch = 1.0 - smoothstep(0.38, 0.88, abs(spur) + grain * 0.23);
    float street = max(lane, branch);
    float margin_wear = 1.0 - smoothstep(0.3, 1.8, apron);
    float shade = (1.0 - street) * margin_wear;
    float gate = length(vec2(apron - 0.26, abs(z) - 0.77));
    float sill = length(vec2(beyond - 1.18, abs(z) - 3.52));
    float lamp = 1.0 - smoothstep(0.0, 1.18, min(gate * 1.5, sill));
    band += (1.0 - lane) * branch * 0.56;
    band *= 0.76 + 0.47 * stain + 0.22 * grit_value;
    vec3 light = vec3(0.12,0.048,0.009);

    if (sylvan || stronghold) {
        // The glade keeps islands of moss and leaf mould. Wheels cut through
        // the drier earth of the stockade, leaving crosswise drags in the dust.
        float wheel = min(abs(abs(road) - 0.43), abs(abs(spur) - 0.31));
        float cut = 1.0 - smoothstep(0.02, 0.16, wheel + 0.09 * grain);
        float patches = smoothstep(0.19, 0.81, stain + 0.16 * grain + shade * 0.23 + 0.34 * grit_mask);
        float fringe = smoothstep(-0.15, 1.20, street + (stain - 0.5) * 0.95 + 0.63 * grit_mask);
        if (sylvan) {
            vec3 moss = mix(vec3(0.032,0.060,0.042), vec3(0.13,0.205,0.044), patches);
            court = mix(moss, court * vec3(1.75,0.74,0.68), fringe);
            court += vec3(0.19,0.073,0.009) * smoothstep(0.26,0.48,grit_mask) * patches;
            sheen = 0.26 * patches;
        } else {
            float drag = noise_at(point * vec2(3.0, 10.0) + broad);
            court *= mix(vec3(0.66,0.48,0.39), vec3(1.38,1.26,0.95), 0.41 * patches + fringe * 0.59);
            court *= 0.89 + 0.22 * drag;
            band -= shade * 0.22;
        }
        court *= 1.0 + 0.36 * grit_value;
        band *= 1.0 - cut * (0.18 + 0.34 * medium);
    } else if (bestiary) {
        // Wet planks across peat. Boards turn at the intersection and
        // the gaps between them stay dark, including across the bridge.
        float axis = lane > 0.45 ? point.x : z + sign(z) * (z < 0.0 ? 0.47 : 0.33) * beyond;
        float across = lane > 0.45 ? road : spur;
        float plank = axis * 4.7;
        float board = noise_at(vec2(floor(plank), 9.0));
        float seam = smoothstep(0.0,0.15,0.5 - abs(fract(plank) - 0.5));
        float walk = smoothstep(0.26, 0.66, street + (board - 0.5) * 0.38);
        float brace = 1.0 - smoothstep(0.015,0.064,abs(abs(across) - (lane > 0.45 ? 0.78 : 0.46)));
        float fibre = texture(noise_field, vec2(axis * 0.21,across * 0.028)).r;
        vec3 wood = vec3(0.21,0.125,0.052) * (0.37 + 0.71 * board + 0.32 * fibre);
        vec3 peat = mix(vec3(0.013,0.041,0.037),vec3(0.112,0.14,0.046),smoothstep(0.29,0.70,stain + 0.35 * grit_mask));
        court = mix(peat, wood * mix(0.39 + 0.61 * seam, 0.42, brace), walk);
        sheen = 0.68 - walk * 0.48;
        light = vec3(0.015,0.12,0.11);
    } else {
        // Broad fitted stones and worn edges. Turn their seams away from the tactical grid.
        vec2 p = vec2(apron, z);
        vec2 course = vec2(p.x + p.y, p.x - p.y) * 1.24;
        if (inferno || necropolis) {
            course = (p + vec2(0.23 * p.y, -0.16 * p.x)) * vec2(1.47, 2.18);
            course.x += 0.5 * mod(floor(course.y), 2.0);
        }
        float stone = noise_at(floor(course));
        vec2 edge = 0.5 - abs(fract(course) - 0.5);
        float joint = 1.0 - smoothstep(0.0, 0.085, min(edge.x, edge.y) + 0.035 * grain);
        float trim = min(abs(abs(road) - 0.84) + branch, abs(abs(spur) - 0.52) + lane);
        float inlay = 1.0 - smoothstep(0.015,0.083,trim);
        court *= (0.74 + 0.52 * stone) * (1.0 - 0.47 * joint);
        if (academy) {
            vec3 marble = mix(vec3(0.53,0.75,0.99), vec3(0.90,0.98,1.04), street);
            court *= marble;
            court = mix(court, vec3(0.074,0.19,0.20), inlay * 0.83);
            court += vec3(0.25,0.14,0.035) * inlay * stone;
            sheen = 0.30;
            light = vec3(0.037,0.089,0.165);
        } else if (inferno) {
            // Soot settles at the parapet. Only a few hot joints remain by the foundry.
            float cinder = smoothstep(0.53,0.84,stain + 0.32 * grit_mask);
            court = mix(court, vec3(0.052,0.045,0.046) * (0.56 + stone), 0.76 - street * 0.38);
            band *= 1.0 - shade * (0.28 + 0.41 * medium) - 0.36 * inlay;
            glow += vec3(0.22,0.035,0.003) * joint * cinder * (1.0 - street);
            light = vec3(0.28,0.050,0.004);
        } else if (necropolis) {
            court *= mix(vec3(0.54,0.75,0.79), vec3(1.17,1.27,1.31), street);
            court += vec3(0.11,0.14,0.15) * inlay * (0.35 + fleck);
            sheen = 0.54 * (1.0 - street) * (1.0 - stain);
            light = vec3(0.012,0.13,0.15);
        } else if (dungeon) {
            court *= mix(vec3(0.59,0.63,0.84), vec3(1.26,1.12,1.40), street);
            court += vec3(0.13,0.097,0.18) * inlay * (0.16 + stone);
            sheen = 0.39 * (1.0 - joint);
            light = vec3(0.139,0.028,0.23);
        }
    }
    glow += light * lamp * lamp * (0.76 + 0.4 * fleck);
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
    float track = wall > 0.0 ? smoothstep(wall - 9.0, wall - 1.2, point.x) : 0.0;
    track *= 1.0 - smoothstep(0.50, 1.25, path + (medium - 0.5) * 0.46);
    float dirt = smoothstep(0.52, 0.82, wear);
    float blend = meadow ? 0.145 + 0.82*max(track, dirt) : 0.045 + 0.49*dirt;
    // Exposed soil on the steep faces. The central play surface has no bank.
    blend = mix(blend, 0.80, bank * smoothstep(0.23, 0.68, wear));
    // Two broken wheel marks fan out into the grass behind the attacking army.
    // Fade before the deployment cells so the marks cannot be mistaken for a route.
    if (meadow) {
        float approach = smoothstep(0.12, 1.65, -point.x) * (1.0 - smoothstep(6.0, 10.0, -point.x));
        float bend = 0.038 * point.x * point.x + 0.47 * (medium - 0.5) + 0.38 * (broad - 0.5);
        float lane = abs(point.y - extent.y * 0.49 + bend);
        float ruts = 1.0 - smoothstep(0.035, 0.22, abs(lane - 0.38) + 0.09 * fleck);
        float worn = 0.22 * (1.0 - smoothstep(0.52, 0.91, lane)) + 0.66 * ruts;
        blend = max(blend, approach * worn * (0.50 + 0.58 * medium));
    }
    if (coal) {
        float rut = abs(abs(point.y - extent.y*0.49 + broad*0.5) - 0.43);
        blend += (1.0 - smoothstep(0.06, 0.24, rut)) * 0.22;
    }
    // The grit in rough ground is the same size as the grid lines at normal zoom.
    float soften = grit ? 1.0 - smoothstep(-0.15, 1.8, border) : 0.0;
    vec3 surface = texture(ground, uv, 1.7 * soften).rgb * ground_colour.rgb;
    if (meadow) {
        surface *= mix(vec3(0.68,0.54,0.52), vec3(1.65,0.89,0.46), wear);
    }
    vec3 loam = texture(soil, point * 0.31 + vec2(medium, broad)*0.08).rgb;
    vec3 base = mix(surface, loam, blend);
    vec3 relief = mix(texture(ground_relief, uv, 1.7 * soften).rgb, texture(soil_relief, point * 0.31 + vec2(medium,broad)*0.08).rgb, blend);
    float gloss = 0.0;
    vec3 glow = vec3(0.0);
    if (coast || marsh || shallows) {
        // The beach recedes beyond the last rank. The shallow bed stays visible under broken highlights.
        float water = shallows ? 0.76 : smoothstep(0.55, 0.76, wear + 0.12*rim);
        if (coast) {
            float shore = point.y + 1.15 + (broad - 0.5)*2.7 + 0.22*medium;
            water = 1.0 - smoothstep(-1.25, 0.15, shore);
            float wash = 0.12 * sin(TIME * 0.58 + point.x * 0.67);
            float foam = 1.0 - smoothstep(0.02,0.27,abs(shore + 0.60 + wash + 0.15*fleck));
            base += vec3(0.34,0.46,0.42) * foam * (0.25 + fleck) * rim;
        }
        float wave = noise_at(point*vec2(2.0,14.0) + vec2(0.0, TIME * 0.29));
        vec3 pool = marsh ? vec3(0.028,0.065,0.045) : vec3(0.030,0.20,0.235);
        if (coast) {
            pool = mix(pool, vec3(0.016,0.064,0.104), smoothstep(1.0,7.0,-point.y + broad));
        }
        base = mix(base, pool*(0.78 + wave*0.42), water*(marsh ? 0.59 : 0.94));
        gloss = water * 0.65;
    }
    if (ice) {
        gloss = 0.48 * (1.0 - dirt);
    }
    if (lava) {
        glow = texture(lava_light, uv).rgb * (0.18 + 0.28*rim) * (1.0 - blend);
    }
    if (cavern || coal) {
        base += vec3(0.032, 0.039, 0.055) * (0.45 + medium * 0.55);
    }
    terrain_patches(base, gloss, glow, loam, broad, medium, fleck);
    if (breeze && border > 0.0) {
        // Keep the targeting area still. Light and shade travel through the outer vegetation only.
        float gust = noise_at(point * vec2(0.57, 1.3) - TIME * vec2(0.20, 0.09));
        float air = smoothstep(0.0, 1.65, border) * (gust - 0.5);
        base *= 1.0 + air * (forest ? 0.35 : 0.17);
        if (marsh || cavern) base += vec3(0.012,0.017,0.022) * rim * gust;
    }
    if (wall > 0.0) {
        float yard = smoothstep(wall, wall + 0.46, point.x + (fleck - 0.5)*0.14);
        // A worn route from the bridge that goes around the keep, then leaves through the houses.
        float beyond = point.x - extent.x;
        float sweep = smoothstep(-1.85, 0.45, beyond) * (1.0 - smoothstep(0.8, 3.65, beyond));
        float road = point.y - extent.y*0.5 + (keep ? 1.53 * sweep : 0.0)
                   - 0.85 * smoothstep(3.0, 7.0, beyond) + (broad - 0.5)*0.24;
        float span = abs(road) + (fleck - 0.5)*0.16;
        float lane = 1.0 - smoothstep(0.78, 1.10, span);
        // Sample the opaque middle of the road. Break up wheel tracks away from the gate.
        float crosswise = mix(point.y, road + extent.y * 0.5, lane) * 0.28;
        if (unpaved) {
            crosswise += (0.34*broad + 0.13*medium + 0.04*fleck) * (1.0 - lane);
        }
        vec3 paving = texture(stones, vec2(0.27 + abs(fract(crosswise) - 0.5)*0.92, point.x * 0.22)).rgb;
        // Preserve the mortar and worn seams under the faction's stone or packed earth.
        float value = dot(paving, vec3(0.30, 0.55, 0.15));
        vec3 court = mix(paving, yard_colour.rgb * (0.32 + value*4.5), 0.84);
        if (unpaved) {
            court = mix(court, yard_colour.rgb * (0.66 + 0.65*fleck + 0.48*medium), 0.62 - 0.32*lane);
        }
        float rut = 1.0 - smoothstep(0.03,0.15,abs(span - 0.43));
        float kerb = 1.0 - smoothstep(0.025,0.105,abs(span - 0.93));
        float drain = abs(point.x - wall - 0.82);
        float gutter = (1.0 - smoothstep(0.045,0.12,drain)) * (1.0 - lane);
        float lit_edge = 1.0 + 0.26 * (1.0 - smoothstep(0.55,1.66,point.x - wall));
        float wear_line = rut * (0.25 + 0.75 * medium);
        base = mix(base, mix(loam, court, 0.55) * (1.0 - 0.32 * wear_line), track * 0.84);
        float band = mix(0.72, 1.42, lane) - 0.32*gutter - 0.28*wear_line;
        band += kerb * (unpaved ? 0.09 : 0.42) * (0.5 + medium);
        glow *= 1.0 - max(track, yard);
        float sheen = 0.0;
        if (haven) {
            haven_street(court, band, glow, lane, beyond, medium, fleck, broad);
            float wheels = 1.0 - smoothstep(0.035, 0.14, abs(abs(road) - 0.43) + 0.044 * (fleck - 0.5));
            float traffic = smoothstep(wall - 9.0, wall - 1.0, point.x);
            base = mix(base, loam * vec3(1.35,1.22,0.81), wheels * traffic * (0.54 + 0.38 * medium));
            band *= 1.0 - 0.29 * wheels * (0.42 + 0.58 * broad);
        } else if (yard > 0.0 && (sylvan || academy || necropolis || inferno || dungeon || stronghold || bestiary)) {
            town_street(court, band, glow, sheen, road, lane, beyond, medium, fleck, broad);
        }
        base = mix(base, court * band * lit_edge, yard);
        float laid = max(track, yard);
        relief = mix(relief, vec3(0.5, 0.5, 1.0), laid * 0.72);
        gloss = gloss * (1.0 - laid) + sheen * yard;
    }
    float shade = mix(0.70, 1.20, medium * 0.4 + broad * 0.6);
    float falloff = 1.0 - rim * (cavern ? 0.59 : 0.34);
    vec3 distant = cavern ? vec3(0.016,0.015,0.030) : vec3(0.10,0.14,0.16);
    ALBEDO = mix(base * shade * falloff, distant, distance_fade * (cavern ? 0.67 : 0.31));
    EMISSION = glow * (1.0 - 0.65 * distance_fade);
    NORMAL_MAP = relief;
    NORMAL_MAP_DEPTH = 0.67 - 0.35 * soften;
    AO = mix(1.0, texture(occlusion, uv).r, 0.6*(1.0 - blend));
    ROUGHNESS = mix(0.62 + texture(roughness_map, uv).r*0.33, 0.35, gloss);
    SPECULAR = 0.18 + gloss*0.14;
}
