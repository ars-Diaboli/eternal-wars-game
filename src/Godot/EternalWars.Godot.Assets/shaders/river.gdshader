// UV.y follows the centreline. Banks stay in place as the current travels (ADR-598).
shader_type spatial;
render_mode cull_disabled, depth_draw_never;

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

varying vec2 world;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    bool hot = kind == LAVA;
    bool ice = kind == ICE;
    bool mud = kind == MUD;
    vec2 p = (UV - vec2(0.5, joint ? 0.5 : 0.0)) * vec2(1.0, joint ? 1.0 : 2.8);
    float radius = UV2.x;
    float reach = noise_at(world * 1.45);
    float broken = noise_at(world * 9.0);
    float grit = noise_at(world * 39.0);
    float width = (ice ? 0.20 : 0.24) + 0.145 * (reach - 0.5)
        + 0.072 * (broken - 0.5) + 0.046 * (grit - 0.5);
    float inland = radius - width;
    float shelf = (ice ? 0.14 : 0.095) + 0.048 * shallows + 0.06 * (broken - 0.5);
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
    shore = mix(shore, gravel, 0.80 * ford);
    // Broken water around exposed stones and in constrictions, calm in the basins.
    float rapid = max(UV2.y, (1.0 - smoothstep(0.12, 0.44, reach)) * (joint ? 0.0 : 0.83));
    float speed = hot ? 0.32 : (mud ? 0.51 : (ice ? 0.48 : 0.84));
    float t = TIME * speed * (joint ? 0.46 : 1.0);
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
        float foam = rapid * smoothstep(0.32, 0.72, crest + 0.2 * (grit - 0.5));
        float fringe = wash * smoothstep(0.48, 0.78, ripple + 0.27 * grit) * (0.16 + 0.5 * pocket);
        glint += (foam * 0.77 + wake + fringe) * (mud ? 0.23 : 0.53);
        glint += thread * (0.08 + 0.28 * depth) * (mud ? 0.38 : 1.0);
        vec3 sky = mud ? vec3(0.86, 0.77, 0.56) : vec3(0.72, 0.88, 1.0);
        ALBEDO = mix(water + sky * glint, shore, edge);
        EMISSION = (water * 0.26 + sky * glint * 0.51) * (1.0 - edge);
    }
    ROUGHNESS = mix(0.39, 0.95, edge);
    float boundary = joint ? max(abs(p.x), abs(p.y)) : abs(p.x);
    ALPHA = (1.0 - smoothstep(shelf * 0.24, shelf, inland)) * (1.0 - smoothstep(0.409, 0.499, boundary));
}
