shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D opaque_map : hint_screen_texture, filter_nearest, repeat_disable;
uniform sampler2D map_depth : hint_depth_texture, filter_nearest, repeat_disable;
#include "map_grading.gdshaderinc"

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
    vec3 scene = textureLod(opaque_map, SCREEN_UV, 0.0).rgb;
    float depth = textureLod(map_depth, SCREEN_UV, 0.0).r;
    ALBEDO = grade_screen(scene, SCREEN_UV, depth, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
    ALPHA = 1.0;
}
