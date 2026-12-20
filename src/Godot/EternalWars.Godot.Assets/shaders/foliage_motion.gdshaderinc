// The height in the mesh where the sway starts and how tall the piece is, in the mesh's own units; how far its top moves, in its heights.
uniform float sway_base = 0.0;
uniform float sway_height = 1.0;
uniform float sway = 0.05;

#ifdef TREE_WIND
#include "meadow_wind.gdshaderinc"
uniform float stem_rate = 1.0;
uniform bool floating_plant = false;
global uniform sampler2D tree_wind : filter_nearest, repeat_disable;
global uniform bool use_tree_wind;

// Both depth and colour passes must move each vertex by exactly the same amount.
vec3 bend_tree(vec3 vertex, mat4 model, float h, vec4 slot) {
	// Only tree draws with ordinary stems carry a negative custom.w sentinel.
	if (use_tree_wind && slot.w == -1.0 && !floating_plant && stem_rate == 1.0) {
		vec3 bend = texelFetch(tree_wind, ivec2(slot.xy), 0).xyz;
		return vertex + bend * (sway * sway_height * h * h);
	}
	vec3 place = model[3].xyz;
	float phase = place.x * 0.73 + place.z * 0.91;
	if (floating_plant) {
		float tide = phase + TIME * 1.56;
		// Move the entire pad at the waterline, including vertices at its base.
		vec3 ripple = vec3(0.009 * sin(tide), 0.003 * (1.0 + cos(tide)), 0.007 * cos(tide * 1.27));
		return vertex + inverse(mat3(model)) * ripple * wind_strength;
	}
	if (sway != 0.0) {
		float gust = 0.24 + 0.76 * gust_at(place.xz, TIME);
		float beat = TIME * stem_rate;
		float bend = (sin(beat * 1.7 + phase) * 0.7 + sin(beat * 2.9 + phase * 1.31) * 0.3) * gust;
		vec3 world_offset = vec3(BREEZE.x, 0.0, BREEZE.y) * bend * sway * h * h * wind_strength;
		world_offset.xz += brush_past(place) * sway * h * h * 1.8;
		mat3 basis = mat3(model);
		float scale = max(length(basis[1]), 0.0001);
		vertex += inverse(basis) * (world_offset * sway_height * scale);
	}
	return vertex;
}
#endif
