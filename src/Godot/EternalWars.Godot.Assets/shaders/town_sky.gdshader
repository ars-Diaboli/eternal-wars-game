// The same sky lights the reflection probe and the view. Terrain, trees and
// architecture belong to the 3D scene, including at the limits of a turn.
shader_type sky;

// Linear RGB from tools/town-clouds.glsl: opacity, direct light, sky fill.
// Both light terms are already premultiplied by the opacity.
uniform sampler2D weather : filter_linear, repeat_disable;
uniform vec3 zenith : source_color;
uniform vec3 haze : source_color;
uniform vec3 shade : source_color;
uniform vec3 radiance_tint : source_color;
uniform vec2 break_angle;
uniform float strength;
uniform bool clear_sun;
uniform bool volcanic;
uniform float azimuth;

vec3 bank(vec2 angles) {
    vec2 uv = vec2(angles.x / 2.4 + .5, (.36 - angles.y) / .45);
    float edge = max(abs(uv.x - .5), abs(uv.y - .5));
    return texture(weather, uv).rgb * (1. - smoothstep(.44, .5, edge));
}

float hash(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(hash(i), hash(i + vec2(1., 0.)), t.x),
               mix(hash(i + vec2(0., 1.)), hash(i + vec2(1.)), t.x), t.y);
}

// Wind shears ice crystals into fine high-altitude streaks. Keep these out
// of the low-resolution probe and away from the pole and azimuth seam.
float cirrus(vec2 p) {
    p *= vec2(10., 32.);
    p.y += noise_at(p * .31) * 2.8 + .35 * p.x;
    float f = 0.;
    float weight = .53;
    for (int i = 0; i < 6; ++i) {
        f += weight * noise_at(p);
        p = mat2(vec2(1.86, .86), vec2(-.86, 1.86)) * p + vec2(1., 3.2);
        weight *= .49;
    }
    return smoothstep(.34, .81, f);
}

void sky() {
    float turn = mod(atan(EYEDIR.x, -EYEDIR.z) - azimuth + PI, TAU) - PI;
    float altitude = asin(clamp(EYEDIR.y, -1., 1.));
    vec2 a = vec2(turn, altitude);
    vec2 delta = a - break_angle;
    float d2 = dot(delta, delta);
    float halo = exp(-d2 * 120.);
    float sunrise = exp(-d2 * 17.);
    vec3 sun = radiance_tint * strength;
    vec3 air = mix(zenith, haze, exp(-max(altitude, 0.) * 19.));
    vec3 result = air;
    if (altitude > -.09 && altitude < .36 && abs(turn) < 1.2) {
        // A high, thin veil behind the cumulus. Shear it across the view
        // to keep the smaller wisps separate from the main billows.
        vec3 high = bank(vec2(-a.x * 1.32, a.y * .79 + a.x * .035 - .035));
        vec3 cloud = bank(a);
        float fibre = AT_CUBEMAP_PASS ? .43 : cirrus(a);
        // Inferno's light comes up from the caldera. Only the torn lower
        // edges of the ash cloud catch it, leaving the high bank in shadow.
        if (volcanic) {
            float height = altitude + .039 * (high.r - .5) + .022 * (fibre - .5);
            sun *= 1.0 - .88 * smoothstep(.024, .17, height);
        }
        float opacity = cloud.r;
        float thin = (1. - opacity) * opacity;
        vec3 veil = shade * (.55 * high.r + high.b) + sun * high.g;
        result = mix(result, result * (1. - high.r) + veil, .65 * fibre);
        result += .146 * fibre * (zenith + .42 * sun);
        // The near bank blocks the bright core. Light leaks through its
        // thinner edges and strikes the upper faces of the cloud.
        float through = 1. - .94 * opacity;
        float glow = .081 * sunrise + .21 * halo + (clear_sun ? .88 : .43) * exp(-d2 * 1620.);
        float core = clear_sun ? 1. - smoothstep(.005, .006, sqrt(d2)) : 0.;
        vec3 body = shade * (.31 * opacity + .96 * cloud.b);
        body += sun * (.95 * cloud.g + .047 * cloud.b);
        body += sun * (.23 * sunrise + .58 * halo) * (thin + cloud.g);
        result = result * (1. - opacity) + body;
        result += sun * (glow + 2.5 * core * through) * through;
        // Project narrow openings in the cloud down toward the horizon.
        float slope = delta.x / max(.014, -delta.y + .014);
        float rays = .68 * noise_at(vec2(slope * 6., 4.)) + .32 * noise_at(vec2(slope * 28., 9.));
        float scatter = .29 * smoothstep(.012, .075, -delta.y) * exp(-slope * slope * .31);
        scatter *= .37 + .63 * smoothstep(.3, .92, rays);
        result += sun * scatter * sunrise * rays * (.42 + .58 * through);
        result = mix(air, result, smoothstep(-.047, .058, altitude)
            * (1. - smoothstep(.23, .36, altitude)) * (1. - smoothstep(1.05, 1.2, abs(turn))));
    }
    // The lower hemisphere only contributes to reflections below the ridges.
    COLOR = mix(shade * .19, result, smoothstep(-.32, .0, altitude));
}
