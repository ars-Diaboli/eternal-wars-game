// The arch carries arc distance and spectrum position, independent of site rotation.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "map_grading.gdshaderinc"
#include "smoke_visibility.gdshaderinc"

varying float visible;

void vertex() {
	visible = clear_air((MODEL_MATRIX * vec4(VERTEX, 1.0)).xz) * COLOR.a;
}

void fragment() {
	float band = UV.y;
	vec3 light = 0.53 + 0.47 * cos(TAU * (vec3(0.0, -0.34, -0.67) + band * 0.78));
	float arch = smoothstep(0.0, 0.22, min(UV.x, 1.0 - UV.x));
	float mist = smoothstep(0.0, 0.25, min(band, 1.0 - band));
	float drift = 0.91 + 0.09 * sin(13.0 * UV.x + TIME * 0.73);
	ALBEDO = grade_colour(light * vec3(1.0, 0.86, 1.04) + vec3(0.16, 0.18, 0.21));
	ALBEDO = mix(ALBEDO, aerial_light.rgb, map_veil(ALBEDO, VERTEX, INV_VIEW_MATRIX));
	ALPHA = 0.68 * arch * mist * drift * visible * clear_background(SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
}
