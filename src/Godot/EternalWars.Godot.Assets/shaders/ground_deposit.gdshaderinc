// Metre coordinates on both sides of the contact line. Leave the base texture
// visible through the broken fringe, including its cavities and wood grain.
float deposit_pattern(vec2 p) {
	vec2 q = vec2(dot(p, vec2(9.7, 5.3)), dot(p, vec2(-6.1, 13.2)));
	return 0.5 + 0.32 * sin(q.x + sin(q.y)) * cos(q.y) + 0.18 * sin(q.y * 2.67 - q.x * 1.83);
}

// Moss favours sheltered ledges. Fine particles settle lower and snow gathers
// on upward faces. Return the damp fraction for the material's own roughness.
float ground_deposit(inout vec3 base, vec4 amounts, float breakup, float up, float height, float strength) {
	float ledge = smoothstep(-0.15, 0.8, up);
	float fringe = strength * (1.0 - smoothstep(0.018, 0.105 + 0.245 * breakup, height));
	float moss = amounts.x * smoothstep(0.31, 0.79, breakup + ledge * 0.13) * fringe;
	float silt = amounts.y * (0.32 + 0.68 * ledge) * fringe * (1.0 - smoothstep(0.025, 0.155, height));
	float damp = amounts.z * (1.0 - smoothstep(0.0, 0.18, height)) * strength * (0.49 + 0.51 * breakup);
	float drift = amounts.w * fringe * smoothstep(0.26, 0.88, 0.47 * ledge + breakup);
	float value = dot(base, vec3(0.23, 0.67, 0.10));
	base = mix(base, (0.13 + value) * vec3(0.33, 0.46, 0.13), 0.74 * moss);
	base = mix(base, (0.12 + value) * vec3(1.02, 0.81, 0.56), 0.53 * silt);
	base *= 1.0 - 0.39 * damp;
	base = mix(base, (0.78 + 0.21 * value) * vec3(0.72, 0.82, 0.93), 0.85 * drift);
	return damp * (1.0 - drift);
}
