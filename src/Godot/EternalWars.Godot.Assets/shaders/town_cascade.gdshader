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
        float cloud = noise_at(q) + .4 * noise_at(q * 3.8);
        ALBEDO = lava ? vec3(1., .17, .01) : vec3(.79, .93, 1.);
        ALPHA = .47 * cloud * (1. - smoothstep(.0, 1., dot(p, p)));
    } else {
        float speed = lava ? 4. : 17.;
        vec2 p = vec2(UV.x * 11., (UV.y - TIME * speed) * .13);
        float stream = noise_at(p + noise_at(p * .61) * .63);
        float streak = noise_at(vec2(p.x * 3., p.y * 1.7));
        float flow = .74 * stream + .26 * streak;
        float core = smoothstep(.06, .38, flow);
        float edge = smoothstep(.0, .14, min(UV.x, 1. - UV.x) + .11 * (flow - .5));
        if (lava) {
            ALBEDO = mix(vec3(.33, .009, .001), vec3(1., .34, .018), smoothstep(.1, .7, flow));
            EMISSION = vec3(1., .39, .012) * (flow * flow * 2.3);
        } else {
            ALBEDO = mix(vec3(.034, .21, .24), vec3(.95, .99, 1.), smoothstep(.17, .88, flow + .22 * COLOR.r));
        }
        ALPHA = edge * core * (lava ? 1. : .87) * (1. - smoothstep(.1, 1., COLOR.b));
    }
}
