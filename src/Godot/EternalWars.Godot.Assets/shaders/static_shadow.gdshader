// Replay static sun depths into the native shadow map before filtering (ADR-718).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque;

uniform sampler2D static_depth : filter_nearest, repeat_disable;
uniform int tile_side = 512;

void fragment() {
    // Reconstruct sloping roof planes at the shadow sample, clamping taps
    // inside one caster and one level. Zero marks empty space.
    ivec2 size = textureSize(static_depth, 0);
    vec2 p = UV * vec2(size);
    ivec2 nearest = min(ivec2(p), size - 1);
    ivec2 origin = nearest / tile_side * tile_side;
    ivec2 base = ivec2(floor(p - 0.5));
    ivec2 lo = max(origin, base);
    ivec2 hi = min(origin + tile_side - 1, base + 1);
    vec4 depth = vec4(texelFetch(static_depth, lo, 0).r,
                      texelFetch(static_depth, ivec2(hi.x, lo.y), 0).r,
                      texelFetch(static_depth, ivec2(lo.x, hi.y), 0).r,
                      texelFetch(static_depth, hi, 0).r);
    vec2 t = fract(p - 0.5);
    vec4 weights = vec4(1.0 - t.x, t.x, 1.0 - t.x, t.x) * vec4(vec2(1.0 - t.y), vec2(t.y));
    weights *= sign(depth);
    if (dot(weights, vec4(1.0)) < 0.5) {
        discard;
    }
    // A ridge or eave can hide a wall metres below. Keep the surface
    // nearest the sample instead of interpolating through empty space.
    float centre = depth[(t.x >= 0.5 ? 1 : 0) + (t.y >= 0.5 ? 2 : 0)];
    if (centre == 0.0) {
        centre = max(max(depth.x, depth.y), max(depth.z, depth.w));
    }
    weights *= step(abs(depth - centre), vec4(0.06));
    float offset = dot(depth, weights) / max(dot(weights, vec4(1.0)), 0.00001);
    DEPTH = clamp(FRAGCOORD.z + offset * PROJECTION_MATRIX[2][2], 0.0, 1.0);
}
