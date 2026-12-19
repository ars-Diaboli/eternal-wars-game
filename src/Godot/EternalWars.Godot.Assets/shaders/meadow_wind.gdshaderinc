// A passing gust shared by the meadow, stems, laundry and smoke (ADR-618).
// The atmosphere controls its strength. Compute the shape in map space so it crosses chunk seams.
global uniform float wind_strength;
// One rider walks at a time. XYZ is the contact point including level height.
global uniform vec4 rider_sway;

vec2 brush_past(vec3 root) {
	if (rider_sway.w == 0.0) {
		return vec2(0.0);
	}
	vec3 gap = root - rider_sway.xyz;
	float weight = 1.0 - smoothstep(0.18, 1.18, dot(gap, gap));
	return gap.xz * weight * rider_sway.w;
}
const vec2 BREEZE = vec2(0.912, 0.410);

float gust_at(vec2 place, float seconds) {
	float across = dot(place, vec2(-BREEZE.y, BREEZE.x));
	float along = dot(place, BREEZE);
	float front = along * 0.92 - seconds * 1.57 + 0.83 * sin(across * 0.89 + seconds * 0.32);
	float wave = sin(front) + 0.46 * sin(front * 1.73 - across * 0.37);
	return smoothstep(-0.54, 1.29, wave);
}
