// Fine blades stay opaque. Bend their tips with the same gust that crosses the ground.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, world_vertex_coords;

#include "meadow_wind.gdshaderinc"

uniform bool runner = false;

void vertex() {
	if (!runner) {
		vec3 root = MODEL_MATRIX[3].xyz;
		float reach = UV.x * UV.x;
		float gust = gust_at(VERTEX.xz, TIME);
		float sway = sin(dot(VERTEX.xz, vec2(3.1, 2.4)) + TIME * 2.7);
		VERTEX.xz += BREEZE * (0.008 + 0.035 * gust + 0.011 * sway) * reach * wind_strength;
		// Collapse each tuft onto its own roots as the terrain takes over at distance.
		VERTEX = mix(VERTEX, root, smoothstep(17.0, 25.0, distance(CAMERA_POSITION_WORLD, root)));
		COLOR.rgb = mix(COLOR.rgb, vec3(0.45, 0.33, 0.106), UV.y);
		COLOR.rgb *= 1.0 + reach * gust * 0.22 * min(wind_strength, 1.0);
	}
}

void fragment() {
	// Upward-facing normals give thin ribbons soft, two-sided lighting.
	NORMAL = FRONT_FACING ? NORMAL : -NORMAL;
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 0.91;
	BACKLIGHT = COLOR.rgb * 0.14;
}
