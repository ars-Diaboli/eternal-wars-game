// A soft lens of hot air over the sulfur kiln. Fade to zero at the edges.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "map_grading.gdshaderinc"
#include "mine_cycles.gdshaderinc"

uniform sampler2D opaque_map : hint_screen_texture, filter_linear, repeat_disable;
varying float phase;
varying float visibility;

#include "smoke_visibility.gdshaderinc"

void vertex() {
	vec2 corner = UV - 0.5;
	vec3 center = VERTEX - vec3(corner.x, 0.0, corner.y) * 0.14;
	vec4 point = MODELVIEW_MATRIX * vec4(center, 1.0);
	point.xy += corner * vec2(0.43, 0.54);
	POSITION = PROJECTION_MATRIX * point;
	visibility = COLOR.a * clear_air((MODEL_MATRIX * vec4(center, 1.0)).xz);
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
}

void fragment() {
	float ripple = sin(18.0 * UV.y - 7.0 * phase + sin(11.0 * UV.x + 3.0 * phase));
	vec2 offset = vec2(ripple, 0.47 * cos(13.0 * UV.x + phase * 4.0));
	vec2 uv = SCREEN_UV + 1.35 * offset / VIEWPORT_SIZE;
	vec3 scene = textureLod(opaque_map, uv, 0.0).rgb;
	ALBEDO = grade_screen(scene, uv, textureLod(fog_depth, uv, 0.0).r, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
	ALPHA = visibility * clear_background(SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX)
		* 0.67 * (1.0 - smoothstep(0.11, 0.5, length(UV - 0.5)));
}
