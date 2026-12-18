// One stone palette from the terrain-covered crest to the exposed wall (ADR-630).
vec3 cliff_basalt(float grain, float fissure, float shade, float iron, float joint, float cap) {
	vec3 basalt = mix(vec3(0.019, 0.021, 0.031), vec3(0.129, 0.134, 0.15), grain);
	vec3 face = mix(basalt, vec3(0.24, 0.096, 0.026), iron);
	face *= (0.53 + 1.55 * fissure) * (1.0 - 0.76 * joint);
	float occlusion = smoothstep(0.035, 0.25, fissure) * 0.58 + 0.42;
	return face * shade * occlusion + vec3(0.048, 0.038, 0.029) * cap;
}
