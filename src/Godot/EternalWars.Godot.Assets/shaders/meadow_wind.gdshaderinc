// A passing gust shared by the meadow, stems, laundry and smoke (ADR-618).
// The atmosphere controls its strength. Compute the shape in map space so it crosses chunk seams.
global uniform float wind_strength;
const vec2 BREEZE = vec2(0.912, 0.410);

float gust_at(vec2 place, float seconds) {
	float across = dot(place, vec2(-BREEZE.y, BREEZE.x));
	float along = dot(place, BREEZE);
	float front = along * 0.92 - seconds * 1.57 + 0.83 * sin(across * 0.89 + seconds * 0.32);
	float wave = sin(front) + 0.46 * sin(front * 1.73 - across * 0.37);
	return smoothstep(-0.54, 1.29, wave);
}
