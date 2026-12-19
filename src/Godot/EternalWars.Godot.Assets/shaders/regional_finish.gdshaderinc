// RegionalFinish in the domain selects a cached finish. Keep hue and value
// differences between faction roofs, masonry and wood under the deposits.
uniform int region_finish = 0;

vec3 weathered(vec3 base, vec3 point, float height, float up, inout float matte) {
	vec3 p = point * 15.0;
	float strata = sin(p.y * 1.8 + sin(p.x + p.z));
	float mottling = sin(p.x + sin(p.z * 1.7)) * cos(p.z + 0.6 * p.y);
	float grain = sin(dot(p, vec3(3.1, 4.7, -2.6)) + 2.0 * mottling);
	float patch = 0.5 + 0.29 * mottling + 0.14 * strata + 0.07 * grain;
	float foot = 1.0 - smoothstep(0.06, 0.39, height + 0.22 * (patch - 0.5));
	float roof = smoothstep(0.22, 0.88, up) * smoothstep(0.18, 0.7, height);
	float wall = 1.0 - smoothstep(0.2, 0.73, abs(up));
	float streak = sin(2.4 * (p.x + p.z) + 1.7 * sin(p.y * 0.61) + mottling);
	float chips = smoothstep(0.62, 0.84, patch);
	vec3 result = base;
	if (region_finish == 1) {
		float sand = (0.32 * foot + 0.23 * roof) * (0.42 + patch);
		result = mix(base * (1.0 + roof * 0.11), vec3(0.61, 0.39, 0.17), sand);
		matte = mix(matte, 0.95, sand);
	} else if (region_finish == 2 || region_finish == 3) {
		bool marsh = region_finish == 2;
		float runner = wall * smoothstep(0.71, 0.94, streak) * (1.0 - smoothstep(0.23, 0.78, height));
		float damp = marsh ? foot * 0.79 + runner * 0.21 : foot * 0.29;
		result *= 1.0 - damp * (0.27 + 0.15 * grain);
		matte = mix(matte, 0.36, damp);
		float moss = foot * smoothstep(0.31, 0.72, patch) + runner * 0.57 + chips * roof * 0.26;
		result = mix(result, marsh ? vec3(0.055, 0.086, 0.018) : vec3(0.088, 0.154, 0.035), min(0.58, moss * 0.55));
	} else if (region_finish == 4) {
		result = mix(base, vec3(0.26, 0.23, 0.19) * (0.81 + 0.33 * strata), 0.37 * foot + 0.15 * chips);
		result *= 1.0 + 0.08 * grain;
	} else if (region_finish == 5) {
		result *= 1.0 - 0.34 * foot - 0.16 * wall * patch;
		result = mix(result, vec3(0.225, 0.204, 0.201), roof * (0.11 + 0.27 * patch));
	} else if (region_finish == 6) {
		float split = 1.0 - smoothstep(0.01, 0.13, abs(streak + 0.23 * strata));
		result = mix(base, vec3(0.19, 0.052, 0.025), 0.32 * chips + 0.13 * foot);
		result *= 1.0 - wall * split * smoothstep(0.31, 0.57, patch) * 0.44;
	} else if (region_finish == 7) {
		matte = mix(matte, 0.32, 0.63 * foot + 0.27 * chips);
		result *= 1.0 - foot * 0.21;
		result = mix(result, vec3(0.13, 0.32, 0.37), chips * (0.26 + 0.34 * foot) * step(-0.15, grain));
	}
	return result;
}
