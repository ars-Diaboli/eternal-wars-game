#[compute]
#version 450

// ADR-719. Integrate the cosine-weighted visible arcs in slices through the eye ray.
// Depth is Forward+ reverse Z. Normals are the raw view-space prepass normals.
layout(local_size_x = 8, local_size_y = 8) in;
layout(set = 0, binding = 0) uniform sampler2D depths;
layout(set = 0, binding = 1) uniform sampler2D normals;
layout(set = 0, binding = 2, rgba16f) uniform readonly image2D scene;
layout(set = 0, binding = 3) uniform sampler2D history;
layout(set = 0, binding = 4, rgba16f) uniform writeonly image2D result;
layout(set = 0, binding = 5, rg16f) uniform writeonly image2D attenuation;
layout(push_constant, std430) uniform Params {
    mat4 to_previous;
    vec4 lens; // projection scales and depth conversion coefficients
    vec4 frame; // inverse dimensions, perpendicular slice (+2 for legacy), history valid
    vec4 offsets; // current and previous GPU projection Z.xy including jitter
} p;

const float PI = 3.14159265;
const float RADIUS = 0.8;

vec3 position_at(ivec2 pixel) {
    float depth = texelFetch(depths, pixel, 0).r;
    float z = 1.0 / (depth * p.lens.z + p.lens.w);
    vec2 ndc = (vec2(pixel) + 0.5) * p.frame.xy * 2.0 - 1.0;
    return vec3((ndc + p.offsets.xy) / p.lens.xy, -1.0) * z;
}

float horizon(ivec2 pixel, vec3 point, vec3 eye, vec2 ray, float initial, float jitter) {
    float highest = initial;
    for (int i = 0; i < 4; ++i) {
        float step_size = (float(i) + 0.5 + jitter) * 0.25;
        ivec2 offset = ivec2(round(ray * step_size * step_size));
        ivec2 sample_pixel = pixel + offset;
        if (all(equal(offset, ivec2(0))) || any(lessThan(sample_pixel, ivec2(0))) ||
                any(greaterThanEqual(sample_pixel, textureSize(depths, 0)))) continue;
        vec3 delta = position_at(sample_pixel) - point;
        float d2 = dot(delta, delta);
        float falloff = clamp((1.0 - d2 / (RADIUS * RADIUS)) * 1.4, 0.0, 1.0);
        float angle = dot(eye, delta) * inversesqrt(max(d2, 1e-8)) - 0.045;
        highest = max(highest, mix(initial, angle, falloff));
    }
    return acos(clamp(highest, -1.0, 1.0));
}

float arc(float h, float angle, vec2 n) {
    return 0.25 * (n.x + 2.0 * h * n.y - cos(2.0 * h - angle));
}

vec2 obscurance(ivec2 pixel, vec3 point, vec3 normal, bool reuse, float noise, int slice) {
    vec3 eye = normalize(-point);
    float radius = clamp(0.5 * RADIUS * p.lens.x / (-point.z * p.frame.x), 2.0, 96.0);
    float phase = noise * PI * 0.5;
    vec2 first = vec2(cos(phase), sin(phase));
    vec2 blocked = vec2(0.0);
    // Alternate perpendicular slices. Newly uncovered surfaces use both immediately.
    for (int i = 0; i < (reuse ? 1 : 2); ++i) {
        vec2 dir = i == slice ? first : vec2(-first.y, first.x);
        vec3 axis = vec3(dir.x, -dir.y, 0.0);
        vec3 tangent = normalize(axis - eye * dot(eye, axis));
        vec2 n = vec2(max(0.001, dot(normal, eye)), dot(normal, tangent));
        float angle = atan(n.y, n.x);
        float tilt = sin(angle);
        float plus = horizon(pixel, point, eye, dir * radius, -tilt, noise);
        float minus = horizon(pixel, point, eye, -dir * radius, tilt, 1.0 - noise);
        float visible = arc(plus, angle, n) + arc(-minus, angle, n);
        float total = arc(angle + PI * 0.5, angle, n) + arc(angle - PI * 0.5, angle, n);
        blocked[i] = clamp(1.0 - visible / max(total, 0.001), 0.0, 1.0);
    }
    return blocked;
}

// A small octahedral normal fits exactly in a positive half-float integer.
float encode_normal(vec3 n) {
    vec2 xy = n.xy / max(dot(abs(n), vec3(1)), 0.001);
    if (n.z < 0.0) xy = (1.0 - abs(xy.yx)) * sign(xy);
    vec2 code = round((xy + 1.0) * 15.5);
    return code.x + 32.0 * code.y;
}

void main() {
    ivec2 cell = ivec2(gl_GlobalInvocationID.xy);
    if (any(greaterThanEqual(cell, imageSize(result)))) return;
    ivec2 pixel = min(cell * 2 + 1, imageSize(scene) - 1);
    if (texelFetch(depths, pixel, 0).r <= 0.0) {
        imageStore(result, cell, vec4(0));
        imageStore(attenuation, cell, vec4(1, 0, 0, 0));
        return;
    }
    vec3 point = position_at(pixel);
    vec3 normal = normalize(texelFetch(normals, pixel, 0).xyz * 2.0 - 1.0);
    float light = max(dot(imageLoad(scene, pixel).rgb, vec3(0.2126, 0.7152, 0.0722)), 0.001);
    bool legacy = p.frame.z >= 2.0;
    int slice = int(p.frame.z) & 1;
    float noise = fract(52.982 * fract(dot(vec2(pixel), vec2(0.06711, 0.00584))));
    uint rotation = uint(noise * 16.0);
    bool reuse = false;
    float previous = light;
    if (p.frame.w > 0.0) {
        vec3 prev = (p.to_previous * vec4(point, 1.0)).xyz;
        vec2 uv = (prev.xy * p.lens.xy / max(-prev.z, 0.001) - p.offsets.zw + 1.0) * 0.5;
        ivec2 last = ivec2(floor((uv / p.frame.xy - 0.5) * 0.5));
        if (all(greaterThanEqual(last, ivec2(0))) && all(lessThan(last, textureSize(history, 0)))) {
            vec4 old = texelFetch(history, last, 0);
            float dz = abs(old.w + prev.z);
            float dl = abs(old.y - light) / light;
            uint code = packHalf2x16(vec2(old.z, 0.0)) - 0x0400u;
            float previous_normal = legacy ? old.z : float(code & 1023u);
            float expected = encode_normal(mat3(p.to_previous) * normal);
            // Jitter moves a receiver inside its pixel. Allow one adjacent normal
            // bin and small texture variations, keeping the depth test strict.
            bool jitter = !legacy && any(notEqual(p.offsets.xy, p.offsets.zw));
            vec2 diff = abs(vec2(mod(previous_normal, 32.0), floor(previous_normal / 32.0))
                          - vec2(mod(expected, 32.0), floor(expected / 32.0)));
            bool compatible = jitter ? max(diff.x, diff.y) <= 1.0 && dl < 0.12
                                     : previous_normal == expected && dl < 0.045;
            if (old.w > 0.0 && dz < max(0.012, -prev.z * 0.0025) && compatible) {
                reuse = true;
                previous = old.x / old.y;
                // Follow the reprojected surface's sampling pattern. A pan changes
                // its pixel hash, even when the surface and lighting are unchanged.
                if (!legacy) rotation = (code >> 10u) & 15u;
            }
        }
    }
    if (!legacy) noise = (float(rotation) + 0.5) / 16.0;
    vec2 shaded = 1.0 - obscurance(pixel, point, normal, reuse, noise, slice) * 0.31;
    // Keep one independent lighting sample. Both slices have equal
    // weight and no sample survives a second frame, even when the camera stops.
    // Both halves of a pair use the same precision, whichever one came from history.
    vec2 current = unpackHalf2x16(packHalf2x16(vec2(shaded.x * light, light)));
    float other = reuse ? clamp(previous, 0.69, 1.0) : shaded.y;
    float factor = (current.x / current.y + other) * 0.5;
    if (p.frame.w > 1.0) factor = reuse ? 0.0 : 1.0;
    imageStore(attenuation, cell, vec4(factor, -point.z, 0, 0));
    // Ten normal bits and four rotation bits occupy binary16 codes 0x0400–0x43ff.
    // All are finite normal values, including the code for rotation and normal zero.
    float packed_normal = encode_normal(normal);
    if (!legacy) packed_normal = unpackHalf2x16(0x0400u + (rotation << 10u) + uint(packed_normal)).x;
    imageStore(result, cell, vec4(current, packed_normal, -point.z));
}
