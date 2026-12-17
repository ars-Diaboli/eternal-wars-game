// The cloth is pinned at its upper edge. Keep fabric motion in the same gusts as the treetops.
shader_type spatial;
render_mode cull_disabled;
#include "meadow_wind.gdshaderinc"
varying float fold;

void vertex() {
	vec3 place = MODEL_MATRIX[3].xyz;
	float phase = dot(place.xz, vec2(0.73, 0.91));
	float gust = gust_at(place.xz, TIME);
	float breeze = min(1.0, wind_strength * (0.32 + gust));
	float billow = sin(TIME * 3.1 + phase * 2.7 - 3.8 * UV.y + UV.x * 2.1);
	float hem = sin(TIME * 5.3 + phase - UV.y * 6.7 + UV.x * 4.0);
	float free_edge = UV.y * UV.y;
	fold = sin(UV.x * 16.0 + phase + UV.y * 0.9 + breeze * billow);
	float push = (0.095 + 0.083 * billow + 0.035 * hem) * free_edge * breeze;
	vec3 wind = vec3(BREEZE.x, 0.0, BREEZE.y);
	VERTEX.x += push * dot(wind, MODEL_MATRIX[0].xyz);
	VERTEX.z += push * dot(wind, MODEL_MATRIX[2].xyz) + 0.016 * fold * UV.y;
	VERTEX.y += push * push + 0.008 * free_edge * fold;
}

void fragment() {
	float band = 1.0 - smoothstep(0.017, 0.047, abs(UV.y - 0.87));
	ALBEDO = pow(COLOR.rgb, vec3(2.2)) * (0.94 + 0.12 * fold) * (1.0 - 0.48 * band);
	BACKLIGHT = ALBEDO * 0.41;
	ROUGHNESS = 0.93;
}
