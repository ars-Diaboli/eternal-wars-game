// Instance colour carries kind (0, 0.5 or 1) and phase. All paths stay within their sight tile.
shader_type spatial;
render_mode unshaded, cull_disabled, world_vertex_coords;

#include "meadow_wind.gdshaderinc"

mat2 spin(float angle) {
	float c = cos(angle);
	float s = sin(angle);
	return mat2(vec2(c, s), vec2(-s, c));
}

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec3 wing = VERTEX - root;
	float phase = COLOR.g * TAU;
	float t = TIME + phase * 7.0;
	float size = 1.0 - smoothstep(13.0, 21.0, distance(CAMERA_POSITION_WORLD, root));
	float edge = smoothstep(0.036, 0.061, abs(wing.x));
	vec3 pigment;
	vec3 offset;
	if (COLOR.r < 0.25) {
		// A copper leaf drifts downwind, turns edge-on and settles before the next gust.
		float fall = fract(t * 0.128);
		float gust = gust_at(root.xz, TIME);
		size *= smoothstep(0.0, 0.06, fall) * (1.0 - smoothstep(0.58, 0.70, fall));
		wing.z *= 0.67;
		wing.xy = spin(2.2 * t + gust) * wing.xy;
		wing.xz = spin(t * 2.8) * wing.xz;
		offset = vec3(BREEZE.x, 0.0, BREEZE.y) * (fall - 0.32) * 0.83;
		offset.y = max(0.033, 0.83 - fall * 1.36) + 0.053 * gust;
		pigment = mix(vec3(0.26, 0.085, 0.022), vec3(0.52, 0.22, 0.037), edge);
	} else {
		bool midge = COLOR.r > 0.75;
		float orbit = t * (midge ? 3.9 : 1.52);
		float fold = 0.66 + 0.75 * sin(t * (midge ? 39.0 : 25.0));
		size *= midge ? 0.28 : 0.90;
		wing.y += abs(wing.x) * sin(fold);
		wing.x *= cos(fold);
		wing.xz = spin(orbit + sin(t * 1.8)) * wing.xz;
		float lift = midge ? 0.18 : 0.32;
		offset = vec3(0.17 * cos(orbit), lift + 0.074 * sin(orbit * 1.9), 0.15 * sin(orbit * 1.37));
		offset.xz += 0.055 * vec2(sin(t * 2.3), cos(t * 2.6));
		pigment = midge ? vec3(0.42, 0.46, 0.34) : mix(vec3(0.85, 0.52, 0.18), vec3(0.12, 0.052, 0.02), edge);
	}
	VERTEX = root + offset + wing * size;
	COLOR = vec4(pigment, 1.0);
}

void fragment() {
	ALBEDO = COLOR.rgb;
}
