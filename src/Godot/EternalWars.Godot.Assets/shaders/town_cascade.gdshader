shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform bool lava;

float grain(vec2 p) {
    vec3 q = fract(vec3(p.xyx) * .1031);
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 w = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(grain(i), grain(i + vec2(1., 0.)), w.x),
               mix(grain(i + vec2(0., 1.)), grain(i + vec2(1.)), w.x), w.y);
}

void fragment() {
    // Spray quads use ordinary UVs. On ribbons V is the distance from the spring.
    if (COLOR.g > .5) {
        vec2 p = UV * 2. - 1.;
        vec2 q = p * 2.4 + vec2(COLOR.b * 13. - TIME * .3, -TIME * .6);
        float cloud = noise_at(q + .34 * noise_at(q * 1.8)) + .4 * noise_at(q * 3.8);
        float haze = smoothstep(.26, 1.12, cloud) * (1. - smoothstep(.0, .94, dot(p, p)));
        float glints = smoothstep(.86, .98, noise_at(q * 8.));
        ALBEDO = lava ? mix(vec3(.94, .096, .008), vec3(.27, .16, .14), UV.y)
                      : mix(vec3(.36, .51, .6), vec3(.73, .86, .96), cloud);
        ALPHA = (.28 + glints * .66) * haze;
    } else {
        float speed = lava ? 4. : 17.;
        vec2 p = vec2(UV.x * 11., (UV.y - TIME * speed) * .13);
        float stream = noise_at(p + noise_at(p * .61) * .63);
        float streak = noise_at(vec2(p.x * 2.2, p.y * 1.7));
        // Split over the crest into persistent strands and transient rivulets.
        float split = noise_at(vec2(p.x * .91, UV.y * .022 + TIME * .28));
        float flow = .53 * stream + .28 * streak + .19 * split;
        float core = smoothstep(.05, .43, mix(flow, split, COLOR.r * .57));
        float edge = smoothstep(.0, .18, min(UV.x, 1. - UV.x) + .21 * (flow - .5));
        if (lava) {
            float heat = smoothstep(.29, .72, flow + .07 * COLOR.r);
            ALBEDO = mix(vec3(.22, .006, .001), vec3(1., .055, .004), heat);
            EMISSION = vec3(1., .065, .004) * heat * heat * 1.92;
        } else {
            float froth = smoothstep(.21, .92, flow + .12 * COLOR.r);
            ALBEDO = mix(vec3(.018, .112, .155), vec3(.66, .8, .89), froth);
            ALBEDO += vec3(.21) * smoothstep(.69, .89, streak);
        }
        ALPHA = edge * core * (lava ? 1. : .87) * (1. - smoothstep(.1, 1., COLOR.b));
    }
}
