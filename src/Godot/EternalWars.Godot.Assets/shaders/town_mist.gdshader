// Low banks, rising spray and sun shafts. INSTANCE_CUSTOM contains the patch
// dimensions in metres, its opacity and a stable starting phase.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, skip_vertex_transform;

uniform vec3 tint : source_color;
uniform float wind;
uniform vec3 sunward;
uniform vec3 sunlight : source_color;
uniform sampler2D scene_depth : hint_depth_texture, filter_nearest, repeat_disable;
varying flat vec4 patch_data;

float hash_at(vec2 cell) {
    vec3 n = fract(cell.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float noise_at(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(hash_at(i), hash_at(i + vec2(1., 0.)), t.x),
               mix(hash_at(i + vec2(0., 1.)), hash_at(i + vec2(1.)), t.x), t.y);
}

float billows(vec2 p) {
    float f = 0.;
    float gain = .53;
    for (int i = 0; i < 5; ++i) {
        f += gain * noise_at(p);
        p = mat2(vec2(1.73, 1.1), vec2(-1.1, 1.73)) * p + 3.4;
        gain *= .5;
    }
    return f;
}

void vertex() {
    patch_data = INSTANCE_CUSTOM;
    vec3 origin = MODEL_MATRIX[3].xyz;
    vec2 size = abs(patch_data.xy);
    float phase = patch_data.w * TAU;
    if (patch_data.y < 0.) {
        // A shaft spans real depth. Its far end recedes towards the bright
        // cloud break, so the rays still converge when the camera orbits.
        float along = 1. - UV.y;
        vec3 axis = normalize(cross(sunward, CAMERA_POSITION_WORLD - origin));
        vec3 at = origin + sunward * (along * size.y);
        at += axis * (UV.x - .5) * size.x * (1. - .31 * along);
        // Rasterize nearer than the beam axis, then integrate the visible
        // part of its thickness against scene depth in the fragment stage.
        VERTEX = (VIEW_MATRIX * vec4(at, 1.)).xyz * .25;
    } else {
        if (patch_data.x < 0.) {
            origin.y += .44 * size.y;
        } else {
            origin.x += wind * 1.9 * sin(.24 * TIME + phase);
            origin.y += size.y * .037 * sin(.68 * TIME + phase);
        }
        VERTEX = (VIEW_MATRIX * vec4(origin, 1.)).xyz;
        VERTEX.xy += vec2(UV.x - .5, .5 - UV.y) * size;
    }
}

void fragment() {
    vec2 p = vec2(UV.x - .5, 1. - UV.y);
    float seed = patch_data.w;
    float t = TIME + 53. * seed;
    vec3 radiance = tint;
    float density;
    if (patch_data.y < 0.) {
        float s = p.x + .019 * sin(t * .46);
        float slit = noise_at(vec2(s * 6., 11. * seed + .092 * TIME));
        slit += .33 * noise_at(vec2(s * 24., 7. * seed + .12 * TIME));
        float taper = smoothstep(.0, .21, p.y) * (1. - smoothstep(.48, 1., p.y));
        density = taper * (1. - smoothstep(.08, .5, abs(s))) * smoothstep(.29, .94, slit);
        radiance = sunlight * 1.16;
    } else {
        bool plume = patch_data.x < 0.;
        vec2 q = p;
        q.x -= plume ? p.y * (.12 + .086 * sin(6. * p.y - t * 1.23)) : 0.;
        vec2 drift = vec2(t * wind * .028, .037 * t);
        vec2 uv = q * vec2(5.2, 1.84) - drift;
        if (plume) uv = q * vec2(3.2, 4.) - vec2(.15 * t, t * 1.34);
        uv += vec2(17., 4.) * seed;
        float curl = noise_at(uv * .66 + .09 * t);
        float cloud = billows(uv + 1.15 * curl);
        q.y -= .46 + .41 * (curl - .5);
        if (plume) q.x *= 1.33 - .74 * p.y;
        float edge = 1. - smoothstep(.018, .25, dot(q, q));
        float ends = smoothstep(.0, .15, p.y) * (1. - smoothstep(.78, 1., p.y));
        ends *= 1. - smoothstep(.34, .5, abs(p.x));
        float texture_weight = plume ? smoothstep(.18, .79, cloud) : .08 + .81 * smoothstep(.31, .76, cloud);
        density = edge * ends * texture_weight * (.88 + .12 * sin(t * .74));
        radiance *= .74 + .48 * cloud;
    }
    // Fade against the opaque depth instead of clipping the mist at a hard line.
    float depth = textureLod(scene_depth, SCREEN_UV, 0.).r;
    vec4 hit = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2. - 1., depth, 1.);
    bool beam = patch_data.y < 0.;
    float view_z = VERTEX.z * (beam ? 4. : 1.);
    float gap = view_z - hit.z / max(.000001, hit.w);
    float soft;
    if (beam) {
        vec3 axis = mat3(VIEW_MATRIX) * sunward;
        float thickness = patch_data.x * .5 / max(.18, length(cross(axis, VIEW)));
        soft = smoothstep(-thickness, thickness, gap);
    } else {
        soft = smoothstep(0., min(8., .43 * patch_data.y), gap);
    }
    ALBEDO = radiance;
    ALPHA = density * soft * patch_data.z * smoothstep(25., 86., -view_z);
}
