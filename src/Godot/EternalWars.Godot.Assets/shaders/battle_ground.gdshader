// The play surface stays on the picking plane. One material continues under the whole surround.
shader_type spatial;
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
    float wear_edge = 0.14*(1.0 - smoothstep(0.0, 0.55, abs(border)));
    float track = wall > 0.0 ? smoothstep(wall - 9.0, wall - 1.2, point.x) : 0.0;
    track *= 1.0 - smoothstep(0.50, 1.25, path + (medium - 0.5) * 0.46);
    float dirt = smoothstep(0.52, 0.82, wear + wear_edge);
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
    vec3 surface = texture(ground, uv).rgb * ground_colour.rgb;
    if (meadow) {
        surface *= mix(vec3(0.68,0.54,0.52), vec3(1.65,0.89,0.46), wear);
    }
    vec3 loam = texture(soil, point * 0.31 + vec2(medium, broad)*0.08).rgb;
    vec3 base = mix(surface, loam, blend);
    vec3 relief = mix(texture(ground_relief, uv).rgb, texture(soil_relief, point * 0.31 + vec2(medium,broad)*0.08).rgb, blend);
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
        base = mix(base, court * band * lit_edge, yard);
        float laid = max(track, yard);
        relief = mix(relief, vec3(0.5, 0.5, 1.0), laid * 0.72);
        gloss *= 1.0 - laid;
        glow *= 1.0 - laid;
    }
    float shade = mix(0.70, 1.20, medium * 0.4 + broad * 0.6);
    float falloff = 1.0 - rim * (cavern ? 0.59 : 0.34);
    vec3 distant = cavern ? vec3(0.016,0.015,0.030) : vec3(0.10,0.14,0.16);
    ALBEDO = mix(base * shade * falloff, distant, distance_fade * (cavern ? 0.67 : 0.31));
    EMISSION = glow * (1.0 - 0.65 * distance_fade);
    NORMAL_MAP = relief;
    NORMAL_MAP_DEPTH = 0.67;
    AO = mix(1.0, texture(occlusion, uv).r, 0.6*(1.0 - blend));
    ROUGHNESS = mix(0.62 + texture(roughness_map, uv).r*0.33, 0.35, gloss);
    SPECULAR = 0.18 + gloss*0.14;
}
