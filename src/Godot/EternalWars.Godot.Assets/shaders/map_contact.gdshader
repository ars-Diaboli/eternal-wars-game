shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
#include "map_grading.gdshaderinc"

uniform sampler2D footprint;

void fragment() {
    vec3 shade = grade_colour(vec3(0.00193, 0.00124, 0.00077));
    ALBEDO = mix(shade, aerial_light.rgb, map_veil(shade, VERTEX, INV_VIEW_MATRIX));
    ALPHA = texture(footprint, UV).a * 0.65;
}
