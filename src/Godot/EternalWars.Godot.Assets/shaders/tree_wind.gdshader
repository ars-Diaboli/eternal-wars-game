// One HDR texel per tree, shared by every colour and shadow pass (ADR-729).
shader_type canvas_item;
render_mode unshaded, blend_disabled;

#include "meadow_wind.gdshaderinc"
uniform sampler2D roots : filter_nearest, repeat_disable;

void fragment() {
	ivec2 cell = ivec2(FRAGCOORD.xy) * ivec2(3, 1);
	vec4 place = texelFetch(roots, cell, 0);
	vec3 axis_x = texelFetch(roots, cell + ivec2(1, 0), 0).xyz;
	vec3 axis_z = texelFetch(roots, cell + ivec2(2, 0), 0).xyz;
	float gust = 0.24 + 0.76 * gust_at(place.xz, TIME);
	float bend = (sin(TIME * 1.7 + place.w) * 0.7 + sin(TIME * 2.9 + place.w * 1.31) * 0.3) * gust;
	vec2 offset = BREEZE * bend * wind_strength + brush_past(place.xyz) * 1.8;
	COLOR = vec4(axis_x * offset.x + axis_z * offset.y, 1.0);
}
