// Trees, bushes and ground clutter that bend in the wind (ADR-489): the plain material of a model (its colour, texture, vertex colours,
// roughness, metalness and alpha cut-out) with its top swaying. The sway grows with the square of the height in the model, each piece in its
// own phase (from where it stands), in slow gusts; `wind_strength` (a global the atmosphere sets, 0 with the atmosphere off) scales it.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

#include "meadow_wind.gdshaderinc"

#define TREE_SIGHT
#include "foliage_surface.gdshaderinc"

void vertex() {
	// No cutout in the sun's orthographic shadow pass or on non-tree vegetation.
	rider_view = vec3(0.0);
	if (tree_canopy && hero_sight.w > 0.0 && PROJECTION_MATRIX[3][3] == 0.0) {
		rider_view = (VIEW_MATRIX * vec4(hero_sight.xyz, 1.0)).xyz;
	}
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	// Sample before bending so the snow stays attached to the branches.
	if (snow_covered || winter_batch || region_finish != 0) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	vec3 place = MODEL_MATRIX[3].xyz;
	float phase = place.x * 0.73 + place.z * 0.91;
	if (sway != 0.0) {
		float gust = 0.24 + 0.76 * gust_at(place.xz, TIME);
		float bend = (sin(TIME * 1.7 + phase) * 0.7 + sin(TIME * 2.9 + phase * 1.31) * 0.3) * gust;
		vec3 world_offset = vec3(BREEZE.x, 0.0, BREEZE.y) * bend * sway * h * h * wind_strength;
		world_offset.xz += brush_past(place) * sway * h * h * 1.8;
		mat3 basis = mat3(MODEL_MATRIX);
		float scale = max(length(basis[1]), 0.0001);
		VERTEX += inverse(basis) * (world_offset * sway_height * scale);
	}
	UV = UV * uv_scale.xy + uv_offset.xy;
}
