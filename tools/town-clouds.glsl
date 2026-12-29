#version 450
// Bake opacity, direct sunlight and diffuse skylight. Keep the sky colour,
// forward scattering and the glow of the light shaft in the live sky shader.
layout(local_size_x = 8, local_size_y = 8) in;
layout(set = 0, binding = 0) uniform sampler3D lattice;
layout(std430, set = 0, binding = 1) writeonly buffer Image { uint rgba[]; };
layout(push_constant, std430) uniform Weather {
    float offset, cover, height, shear, side, width, rows, strip;
};

float noise3(vec3 p) {
    return textureLod(lattice, (p + .5) / 128., 0.).x - .5;
}

// Curl the fine edges around the lobes of the cloud. The shadow march can
// skip the small scales, which would already be lost within its step length.
float cloud(vec3 p, bool fine) {
    vec3 q = p;
    q.x += offset + shear * p.y;
    q.y /= height;
    q.z += offset * .81;
    float shape = noise3(q * .77);
    q += .56 * vec3(noise3(q * 1.57), noise3(q * 1.52 + 6.7), shape);
    // Smaller eddies fold the billows without breaking the broad weather front.
    q += .11 * vec3(noise3(q * 7.1), noise3(q * 6.9 + 1.4), noise3(q * 7.3 + .8));
    float d = shape * .82 + .5 * noise3(q * 1.87) + .24 * noise3(q * 4.1);
    d += .29 * (noise3(q * 8.6) * .63 + noise3(q * 17.5) * .38);
    if (fine) {
        d += .058 * noise3(q * 36.) + .041 * noise3(q * 74.) + .024 * noise3(q * 153.);
    }
    float vertical = (p.y - .82 * height) / height;
    d += cover - .53 - .178 * vertical * vertical - .10 * (p.z - 1.8) * (p.z - 1.8);
    return smoothstep(.034, .16, d);
}

void main() {
    ivec2 pixel = ivec2(gl_GlobalInvocationID.xy) + ivec2(0, int(strip));
    vec2 uv = (vec2(pixel) + .5) / vec2(width, rows);
    vec2 angle = vec2((uv.x - .5) * 2.4, .36 - .45 * uv.y);
    vec3 sun = normalize(vec3(side * .75, .66, .52));
    vec3 result = vec3(0.);
    float transmittance = 1.;
    const float step_size = 3.6 / 168.;
    for (int i = 0; i < 168; ++i) {
        float z = (float(i) + .5) * step_size;
        vec3 p = vec3(angle * vec2(10.2, 14.8) * (1. + .115 * z), z);
        float density = cloud(p, true);
        if (density < .001) continue;
        float shadow = 0.;
        float start = .0;
        float span = .023;
        for (int j = 0; j < 10; ++j) {
            shadow += span * cloud(p + sun * (start + span * .5), false);
            start += span;
            span *= 1.41;
        }
        float opacity = 1. - exp(-14. * step_size * density);
        float direct = .77 * exp(-9.0 * shadow) + .23 * exp(-1.6 * shadow);
        float top = smoothstep(-.24, 2.1, p.y / height);
        float fill = .23 + .66 * top - .17 * cloud(p + vec3(0., .33, .0), false);
        result += transmittance * opacity * vec3(1., direct, fill);
        transmittance *= 1. - opacity;
        if (transmittance < .001) break;
    }
    rgba[pixel.y * int(width) + pixel.x] = packUnorm4x8(vec4(result, 1.));
}
