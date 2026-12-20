// Replay static sun depths into the native shadow map before filtering (ADR-718).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque;

uniform sampler2D static_depth : filter_nearest, repeat_disable;

void fragment() {
    float offset = textureLod(static_depth, UV, 0.0).r;
    if (offset == 0.0) {
        discard;
    }
    DEPTH = clamp(FRAGCOORD.z + offset * PROJECTION_MATRIX[2][2], 0.0, 1.0);
}
