// UV.y follows the centreline. Banks stay in place as the current travels (ADR-598).
shader_type spatial;
render_mode cull_disabled, depth_draw_never;
#include "map_grading.gdshaderinc"

uniform sampler2D channel : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform int kind;
uniform bool joint;
const int ICE = 2;
const int MUD = 3;
const int LAVA = 4;
const float shallows = 0.5;

float hash_at(vec2 p) {
    vec3 v = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
    v += dot(v, v.yzx + 33.33);
    return fract((v.x + v.y) * v.z);
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.0), vec2(1.0), fract(p));
    return mix(mix(hash_at(i), hash_at(i + vec2(1, 0)), t.x),
               mix(hash_at(i + vec2(0, 1)), hash_at(i + vec2(1)), t.x), t.y);
}

// Two extra profiles share the joint material. The sheet runs from lip to landing in UV.y.
// Its crest breaks into vertical threads. The foam below expands outwards and frays into eddies.
vec4 spill(vec2 uv, vec2 profile, float seed, float seconds) {
    bool frozen = kind == ICE;
    bool muddy = kind == MUD;
    float force = profile.y;
    float t = seconds * (frozen ? 0.39 : 1.0);
    vec3 clear = muddy ? vec3(0.27, 0.148, 0.054) : (frozen ? vec3(0.058, 0.23, 0.34) : vec3(0.024, 0.215, 0.236));
    vec3 white = muddy ? vec3(0.79, 0.61, 0.37) : (frozen ? vec3(0.72, 0.90, 1.0) : vec3(0.7, 0.88, 0.9));
    if (profile.x > 3.5) {
        float life = fract(seconds * (1.3 + seed * 0.92) + seed * 3.21);
        float spray = (1.0 - smoothstep(0.22, 0.49, length(uv - 0.5))) * sin(PI * life);
        return vec4(white, 0.74 * spray);
    }
    if (profile.x > 2.5) {
        vec2 d = 2.0 * uv - 1.0;
        float z = noise_at(d * 4.2 + seed + t * 0.42);
        float r = length(d) + (z - 0.5) * 0.23;
        vec2 motion = d - normalize(d + vec2(0.0001)) * (0.069 * sin(t * 3.2 + z + 3.5 * r));
        float lace = noise_at(16.0 * motion + t * 0.74) * 0.69 + noise_at(motion * 7.0 - t * 0.84) * 0.31;
        float ring = smoothstep(0.28, 0.97, sin(24.0 * r - 5.2 * t + z * 3.7));
        float inner = 1.0 - smoothstep(0.17, 0.63, r);
        float surf = smoothstep(0.37, 0.81, lace + 0.17 * ring + inner * 0.26);
        float alpha = (1.0 - smoothstep(0.27, 0.95, r)) * (0.24 + surf + 0.31 * inner);
        float ripple = smoothstep(0.42, 0.59, r) * (1.0 - smoothstep(0.66, 0.9, r)) * ring;
        return vec4(mix(clear, white, min(1.0, surf + 0.29 * ripple)), min(1.0, alpha + 0.37 * ripple) * (0.32 + 0.57 * force));
    }
    float y = uv.y;
    float x = uv.x + 0.013 * sin(y * 6.7 + seed * 9.0);
    float edge = 2.0 * abs(x - 0.5);
    float band = noise_at(vec2(13.5 * x + 7.3 * seed, 1.34 * y));
    float stone = noise_at(vec2(32.0 * x, 3.1 * y + seed));
    float time_of_fall = sqrt(y + 0.05);
    float sheets = noise_at(vec2(x * 31.0 + band, time_of_fall * 8.0 - 4.2 * t));
    float streak = noise_at(vec2(x * 56.0 - 1.7 * band, time_of_fall * 15.0 - 7.6 * t));
    float froth = smoothstep(0.22, 0.9, sheets * 0.51 + streak * 0.41 + 0.29 * band);
    float spray = smoothstep(0.77, 1.0, y) + 0.26 * (1.0 - smoothstep(0.23, 0.49, y));
    float veil = (0.08 + 0.68 * force) * froth * froth + spray * 0.18 + 0.16 * band;
    float lip = smoothstep(0.04, 0.53, y);
    clear *= mix(0.43, 1.0, lip);
    veil *= mix(0.3, 1.0, lip);
    vec3 colour = mix(clear * (0.67 + 0.61 * stone), white, min(veil, 1.0));
    if (frozen) {
        // Fixed ice curtains hang from the lip, separated by running water.
        float shell = smoothstep(0.43, 0.64, edge * 0.58 + 0.32 * stone + band * 0.17);
        float tooth = noise_at(vec2(floor(x * 43.0), seed * 31.0));
        shell = max(shell, smoothstep(0.51, 0.68, band) * (1.0 - smoothstep(0.27, 0.36, y - tooth * 0.47)));
        colour = mix(colour, mix(vec3(0.24, 0.51, 0.67), white, stone), shell);
    }
    float feather = 1.0 - smoothstep(0.52, 0.98, edge + 0.38 * (0.5 - band) + 0.18 * (0.5 - streak));
    float strands = smoothstep(0.17, 0.46, band * 0.55 + stone * 0.35 + sheets * 0.3);
    float body = mix(1.0, 0.14 + 0.86 * strands, force * smoothstep(0.18, 0.63, y));
    if (frozen) {
        body = max(body, 0.88);
    }
    float shallows_fade = 1.0 - smoothstep(0.46, 1.0, y) * (1.0 - force) * 0.91;
    shallows_fade *= 1.0 - 0.77 * smoothstep(0.92, 1.0, y);
    return vec4(colour, feather * smoothstep(0.0, 0.16, y) * body * shallows_fade);
}

varying vec2 world;
varying vec2 course;

void vertex() {
    // Strips carry a direction bit. At a junction the same channel holds the
    // downstream heading. Rotate only the moving water, keeping the banks fixed.
    course = vec2(UV.x - 0.5, UV.y * 2.8);
    if (joint) {
        float angle = (COLOR.a - 0.5) * TAU;
        vec2 dir = vec2(cos(angle), sin(angle));
        course = vec2(dot(UV - 0.5, vec2(-dir.y, dir.x)), dot(UV - 0.5, dir));
    }
    if (joint && UV2.x > 3.5) {
        vec2 dir = COLOR.rb * 2.0 - 1.0;
        float seed = COLOR.g;
        float life = fract(TIME * (1.3 + seed * 0.92) + seed * 3.21);
        VERTEX.y += life * (1.0 - life) * (0.46 + seed * 0.61) * UV2.y;
        VERTEX.xz += life * (dir * 0.27 + vec2(dir.y, -dir.x) * sin(seed * 39.0) * 0.25);
    }
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    bool hot = kind == LAVA;
    bool ice = kind == ICE;
    bool mud = kind == MUD;
    vec2 p = course;
    float radius = UV2.x;
    float reach = noise_at(world * 1.45);
    float broken = noise_at(world * 9.0);
    float grit = noise_at(world * 39.0);
    float width = (ice ? 0.20 : 0.24) + 0.145 * (reach - 0.5)
        + 0.072 * (broken - 0.5) + 0.046 * (grit - 0.5);
    float inland = radius - width;
    float shelf = (ice ? 0.14 : 0.127) + 0.048 * shallows + 0.06 * (broken - 0.5);
    float edge = smoothstep(-0.027, 0.021, inland);
    float depth = smoothstep(0.0, 0.19, -inland);
    float ford = hot ? 0.0 : smoothstep(0.16, 0.90, COLOR.r);
    depth *= 1.0 - 0.84 * ford;
    // Keep the painted bed inside the channel. The outer shelf feathers into the terrain.
    vec3 bed = texture(channel, 0.5 + (UV - 0.5) * vec2(0.67, joint ? 0.67 : 1.0)).rgb;
    float stone = 0.36 * broken + 0.64 * grit;
    vec3 shore = ice ? vec3(0.45, 0.56, 0.62) : (hot ? vec3(0.047, 0.031, 0.026) :
        mix(vec3(0.087, 0.063, 0.036), vec3(0.27, 0.23, 0.17), shallows));
    shore *= (0.25 + 1.7 * stone * stone) * (0.46 + 0.7 * smoothstep(0.0, shelf, inland));
    vec3 gravel = mix(vec3(0.15, 0.12, 0.09), vec3(0.53, 0.45, 0.33), smoothstep(0.35, 0.74, stone));
    if (!ice && !hot) {
        float bar = smoothstep(0.45, 0.82, noise_at(world * 1.76 + 4.18) + 0.23 * broken);
        float damp = 1.0 - smoothstep(-0.02, 0.145, inland);
        vec3 silt = mud ? vec3(0.32, 0.18, 0.066) : gravel;
        shore = mix(shore, silt * (0.84 + 0.39 * grit), 0.63 * bar) * (1.0 - 0.36 * damp);
    }
    shore = mix(shore, gravel, 0.80 * ford);
    // Broken water around exposed stones and in constrictions, calm in the basins.
    float slope = COLOR.b;
    float rapid = max(UV2.y, (1.0 - smoothstep(0.12, 0.44, reach)) * (joint ? 0.0 : 0.45));
    rapid = max(rapid, slope * (0.49 + 0.51 * broken));
    float speed = hot ? 0.32 : (mud ? 0.51 : (ice ? 0.48 : 0.84));
    float t = TIME * speed * (joint ? 0.46 : (COLOR.a < 0.5 ? -1.0 : 1.0));
    float swirl = noise_at(p * vec2(9.0, 3.8) - vec2(0.0, t * 1.9)) - 0.5;
    vec2 flow = p + vec2(0.051 * swirl, -t + 0.09 * swirl - 0.065 * depth);
    if (joint) {
        flow = vec2(0.65 * p.x + 0.072 * swirl, 2.4 * p.y - t + 0.27 * swirl);
    }
    float wave = noise_at(flow * vec2(17.0, 4.5));
    float ripple = noise_at(flow * vec2(27.0, 12.0) + vec2(wave, t * 3.1));
    float crest = 0.56 * wave + 0.44 * ripple;
    if (hot) {
        float crust = smoothstep(0.52, 0.84, 0.65 * noise_at(flow * vec2(11.0, 5.0)) + 0.35 * crest + 0.11 * (1.0 - depth));
        vec3 molten = mix(vec3(0.38, 0.029, 0.002), vec3(1.0, 0.31, 0.016), wave);
        ALBEDO = mix(mix(bed * 0.55, shore, crust), shore, edge);
        EMISSION = molten * (1.0 - crust) * (1.0 - edge) * (0.19 + 0.52 * wave + 0.24 * ripple);
    } else {
        // Moving ribbons in the channel, slow eddies at the margins. The shelf and the
        // gravel stay fixed while the refracted highlights pass over them.
        float current = noise_at(vec2(32.0 * (p.x + 0.032 * swirl), 3.2 * (p.y - t * 0.67)));
        float thread = smoothstep(0.62, 0.91, current) * smoothstep(0.31, 0.76, ripple);
        float wash = 1.0 - smoothstep(0.005, 0.079, abs(inland + 0.018 + 0.024 * swirl));
        float pocket = smoothstep(0.38, 0.72, broken * 0.52 + reach * 0.48);
        float wake = COLOR.g * smoothstep(0.22, 0.72, current + 0.24 * ripple);
        shore *= 1.0 - 0.32 * wash;
        if (ice) {
            // Fractured, pale ice lips over darker water.
            shore = mix(shore, vec3(0.64, 0.77, 0.85), wash * (0.32 + 0.66 * pocket));
        }
        vec3 deep = mud ? vec3(0.096, 0.054, 0.022) :
            (ice ? vec3(0.021, 0.109, 0.205) : vec3(0.006, 0.098, 0.125));
        vec3 shallow = mud ? vec3(0.22, 0.145, 0.063) :
            (ice ? vec3(0.12, 0.34, 0.45) : vec3(0.056, 0.272, 0.229));
        vec3 water = mix(shallow, deep, depth * 0.77 + 0.22 * reach);
        water = mix(water, bed, 0.09) * (0.66 + 0.67 * crest);
        water = mix(water, gravel * shallow * 2.1, wash * (0.27 + 0.32 * pocket));
        water = mix(water, gravel, ford * (0.34 + 0.43 * smoothstep(0.44, 0.78, stone)));
        float glint = smoothstep(0.54, 0.85, crest) * (0.088 + 0.15 * shallows);
        glint += smoothstep(0.73, 0.92, ripple) * (0.043 + 0.19 * shallows * broken);
        glint *= 0.58 + 0.62 * rapid;
        float comb = noise_at(vec2(p.x * 9.0 + swirl, p.y * 19.0 - t * 6.3));
        float foam = rapid * smoothstep(0.32, 0.72, crest + 0.2 * (grit - 0.5) + slope * (comb - 0.31));
        float fringe = wash * smoothstep(0.48, 0.78, ripple + 0.27 * grit) * (0.16 + 0.5 * pocket);
        glint += (foam * 0.77 + wake + fringe) * (mud ? 0.23 : 0.53);
        glint += thread * (0.08 + 0.28 * depth) * (mud ? 0.38 : 1.0);
        vec3 sky = mud ? vec3(0.86, 0.77, 0.56) : vec3(0.72, 0.88, 1.0);
        if (ice) {
            float rim = smoothstep(-0.102, -0.076, inland + 0.089 * (broken - 0.5) + 0.03 * (grit - 0.5));
            float sheet = rim * smoothstep(0.23, 0.65, reach + 0.27 * stone) * (1.0 - ford);
            water = mix(water, mix(vec3(0.16, 0.36, 0.47), sky, 0.57 * stone), sheet);
            glint *= 1.0 - 0.89 * sheet;
        } else if (!joint && ford < 0.1 && rapid < 0.42) {
            // Chain length continues through bends. Signed time follows the current.
            float drift = p.y - t * 0.39;
            float seed = hash_at(vec2(floor(drift / 2.8), 3.0));
            vec2 d = vec2(p.x - 0.15 * (seed - 0.5) + 0.011 * swirl, mod(drift, 2.8) - 1.4);
            d.x += d.y * (0.32 * sin(t + seed * 20.0));
            bool twig = seed > 0.77;
            float debris = 1.0 - smoothstep(0.62, 1.1, length(d / (twig ? vec2(0.014, 0.14) : vec2(0.024, 0.051))));
            debris *= smoothstep(0.46, 0.62, seed) * smoothstep(0.0, 0.07, -inland);
            debris *= (1.0 - smoothstep(0.0, 0.1, ford)) * (1.0 - smoothstep(0.15, 0.42, rapid));
            water = mix(water, twig ? vec3(0.14, 0.073, 0.034) : vec3(0.41, 0.26, 0.045), 0.87 * debris);
            glint *= 1.0 - debris;
        }
        float eddy = sin(87.0 * inland - TIME * 3.2 + 4.0 * broken);
        glint += 0.16 * smoothstep(0.5, 1.0, eddy) * (wake + wash * ford * depth);
        ALBEDO = mix(water + sky * glint, shore, edge);
        EMISSION = (water * 0.26 + sky * glint * 0.51) * (1.0 - edge);
    }
    // The bed can change slope sharply at a tile edge. Keep specular highlights on ripples.
    vec3 surface_up = (VIEW_MATRIX * vec4(normalize(vec3(0.14 * swirl, 1.0, 0.14 * (wave - 0.5))), 0.0)).xyz;
    NORMAL = normalize(mix(surface_up, NORMAL, 0.28 * edge));
    SPECULAR = 0.19;
    ROUGHNESS = mix(0.54, 0.95, edge);
    float boundary = joint ? max(abs(UV.x - 0.5), abs(UV.y - 0.5)) : abs(p.x);
    ALPHA = (1.0 - smoothstep(shelf * 0.24, shelf, inland)) * (1.0 - smoothstep(0.409, 0.499, boundary));
    if (joint && UV2.x > 1.5) {
        vec4 fall = spill(UV, UV2, COLOR.g, TIME);
        ALBEDO = fall.rgb;
        EMISSION = fall.rgb * (ice ? 0.24 : 0.31);
        ROUGHNESS = 0.41;
        ALPHA = fall.a;
    }
    grade_surface(ALBEDO, EMISSION, VERTEX, INV_VIEW_MATRIX);
}
