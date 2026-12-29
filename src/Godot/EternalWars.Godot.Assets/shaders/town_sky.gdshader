// The town screen's sky (the town screen plan's step 3, task 2): a town type's painting (bg_town_<town>) spread over the part of the sky the
// hero shot sees. Its middle faces `azimuth` (radians, 0 toward -Z), it is `span` radians wide and as tall as its shape says, and its
// horizon (`horizon`, from the bottom) lies on the true horizon; above the painting the sky fades to `above`.
shader_type sky;

uniform sampler2D picture : source_color, filter_linear, repeat_disable;
uniform float azimuth = 0.0;
uniform float span = 2.1;
uniform float horizon = 0.35;
uniform vec3 above : source_color = vec3(0.3, 0.45, 0.7);
uniform vec2 break_angle;
uniform vec3 radiance_tint : source_color;
uniform float strength;
uniform vec3 zenith : source_color;
uniform float clarity;
uniform bool open_sky;

float cloud_seed(vec2 i) {
    vec3 n = fract(i.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float cloud(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(cloud_seed(i), cloud_seed(i + vec2(1., 0.)), t.x),
               mix(cloud_seed(i + vec2(0., 1.)), cloud_seed(i + vec2(1.)), t.x), t.y);
}

// Broken high cloud above the painted mountains. Rotate each octave to avoid
// stretching the small wisps in the same direction as the cloud banks.
float vapour(vec2 p) {
    float v = 0.;
    float weight = .53;
    for (int i = 0; i < 6; i++) {
        v += weight * cloud(p);
        p = mat2(vec2(1.71, 1.22), vec2(-1.22, 1.71)) * p + vec2(3.2, 1.1);
        weight *= .49;
    }
    return v;
}

void sky() {
	vec2 size = vec2(textureSize(picture, 0));
	float turn = mod(atan(EYEDIR.x, -EYEDIR.z) - azimuth + PI, TAU) - PI;
	float elevation = asin(clamp(EYEDIR.y, -1.0, 1.0));
	float u = 0.5 + turn / span;
	float v = horizon + elevation / (span * size.y / size.x);
	vec3 painted = texture(picture, vec2(clamp(u, 0.0, 1.0), 1.0 - clamp(v, 0.0, 1.0))).rgb;
    vec3 lit = mix(painted, above, smoothstep(0.97, 1.2, v));
    if (!AT_CUBEMAP_PASS && elevation > -.11) {
        vec2 a = vec2(turn + azimuth, elevation);
        vec2 q = a - break_angle;
        float distance_sq = dot(q, q);
        float outer = exp(-distance_sq * 23.);
        float halo = exp(-distance_sq * 292.);
        vec2 p = a * vec2(8., 21.) + vec2(5., 12.);
        float mist = vapour(p + 1.6 * cloud(p * .61));
        float mantle = smoothstep(.3, .72, mist);
        float gap = smoothstep(.045, .134, elevation) * clarity;
        // Reflect the sky colour through the cloud. Under a volcanic ash ceiling
        // only the red light from the vent can reach the lower folds.
        vec3 silver = min(vec3(.94), zenith * 2.45 + vec3(.19, .16, .14) * length(zenith));
        vec3 high_sky = mix(zenith, silver, .52 * smoothstep(.46, .71, mist));
        lit = mix(lit, high_sky, gap);
        float ray = cloud(vec2(atan(q.x, -q.y) * 13., .7));
        float beams = .34 * outer * ray * smoothstep(.02, .10, -q.y);
        float overcast = smoothstep(.048, .17, elevation) * (open_sky ? 1. : .14);
        vec3 cloud_light = mix(lit * .57, lit * 1.53, mantle);
        lit = mix(lit, cloud_light, overcast);
        float rim = smoothstep(.2, .54, mist) * (1. - smoothstep(.54, .69, mist));
        lit += radiance_tint * strength * ((.17 * outer + .84 * halo) * (1. - .86 * mantle)
            + .24 * rim * outer + .41 * beams);
    }
    COLOR = lit;
}
