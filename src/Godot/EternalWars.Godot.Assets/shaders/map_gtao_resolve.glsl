#[compute]
#version 450

// Bilateral upsampling before the map's colour grade and the transparent fog of war.
layout(local_size_x = 8, local_size_y = 8) in;
layout(set = 0, binding = 0) uniform sampler2D depths;
layout(set = 0, binding = 1) uniform sampler2D lighting;
layout(set = 0, binding = 2, rgba16f) uniform image2D scene;
layout(push_constant, std430) uniform Params {
    vec4 lens;
} p;

void main() {
    ivec2 pixel = ivec2(gl_GlobalInvocationID.xy);
    if (any(greaterThanEqual(pixel, imageSize(scene)))) return;
    float depth = texelFetch(depths, pixel, 0).r;
    if (depth <= 0.0) return;
    float z = 1.0 / (depth * p.lens.z + p.lens.w);
    ivec2 cell = pixel / 2;
    ivec2 step_dir = (pixel & 1) * 2 - 1;
    vec2 sum = vec2(0.0);
    for (int i = 0; i < 4; ++i) {
        ivec2 tap = cell + ivec2(i & 1, i >> 1) * step_dir;
        tap = clamp(tap, ivec2(0), textureSize(lighting, 0) - 1);
        vec4 sample_light = texelFetch(lighting, tap, 0);
        float dz = (sample_light.y - z) / max(0.018, 0.004 * z);
        float weight = (i == 0 ? 3.0 : 1.0) * exp2(-dz * dz);
        sum += vec2(sample_light.x, 1.0) * weight;
    }
    vec4 colour = imageLoad(scene, pixel);
    colour.rgb *= (sum.x + 0.01) / (sum.y + 0.01);
    imageStore(scene, pixel, colour);
}
