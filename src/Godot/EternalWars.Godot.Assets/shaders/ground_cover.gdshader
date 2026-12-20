// Fine blades stay opaque. Bend their tips with the same gust that crosses the ground.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, world_vertex_coords;

#include "meadow_wind.gdshaderinc"

uniform bool runner = false;
uniform sampler2D yard_tracks : filter_linear, repeat_disable;
uniform bool has_tracks = false;
uniform vec2 track_size;
global uniform vec4 rider_wake;

void vertex() {
	if (!runner) {
		vec3 root = MODEL_MATRIX[3].xyz;
		float reach = UV.x * UV.x;
		float gust = gust_at(VERTEX.xz, TIME);
		float sway = sin(dot(VERTEX.xz, vec2(3.1, 2.4)) + TIME * 2.7);
		VERTEX.xz += BREEZE * (0.008 + 0.035 * gust + 0.011 * sway) * reach * wind_strength;
		VERTEX.xz += brush_past(root) * reach * 0.21;
		if (rider_wake.w > 0.0) {
			vec3 gap = root - rider_wake.xyz;
			float wake = rider_wake.w * (1.0 - smoothstep(0.03, 0.58, dot(gap, gap)));
			VERTEX.xz += gap.xz * (wake * reach * 0.24);
			VERTEX.y -= max(0.0, VERTEX.y - root.y) * reach * wake * 0.49;
		}
		// Collapse each tuft onto its own roots as the terrain takes over at distance.
		float flatten = smoothstep(17.0, 25.0, distance(CAMERA_POSITION_WORLD, root));
		if (has_tracks) {
			float wear = textureLod(yard_tracks, (root.xz + 0.5) / track_size, 0.0).r;
			flatten = max(flatten, smoothstep(0.06, 0.52, wear));
		}
		VERTEX = mix(VERTEX, root, flatten);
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
