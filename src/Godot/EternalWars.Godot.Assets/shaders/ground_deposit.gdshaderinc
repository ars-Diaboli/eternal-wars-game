// Metre coordinates on both sides of the contact line. Leave the base texture
// visible through the broken fringe, including its cavities and wood grain.
float deposit_pattern(vec2 p) {
	vec2 q = vec2(dot(p, vec2(9.7, 5.3)), dot(p, vec2(-6.1, 13.2)));
	return 0.5 + 0.32 * sin(q.x + sin(q.y)) * cos(q.y) + 0.18 * sin(q.y * 2.67 - q.x * 1.83);
}

// Broad patches continue from paving onto the footing. Fine grain breaks up
// the high edge without weathering a whole wall or changing its silhouette.
float site_pattern(vec2 p, float height) {
	float patch = deposit_pattern(p * 0.41 + vec2(0.4, 1.3));
	float grain = deposit_pattern(p + vec2(0.31, -0.29) * height);
	float fleck = deposit_pattern(p * 2.6 + vec2(1.0, 1.9) * height);
	return 0.47 * patch + 0.38 * grain + 0.15 * fleck;
}

void site_deposit(inout vec3 base, inout float matte, vec3 soil, vec4 amounts,
		float pattern, float up, float height, float metal) {
	float ledge = smoothstep(-0.2, 0.84, up);
	float band = 1.0 - smoothstep(0.015, 0.15 + 0.46 * pattern, height);
	float cover = band * (1.0 - smoothstep(0.26, 0.55, metal));
	float moss = amounts.x * smoothstep(0.25, 0.74, pattern + 0.12 * ledge);
	float silt = amounts.y * (0.32 + 0.68 * ledge) * (1.0 - smoothstep(0.025, 0.12 + 0.37 * pattern, height));
	float damp = amounts.z * (0.48 + 0.52 * pattern);
	float drift = amounts.w * smoothstep(0.25, 0.84, pattern + 0.29 * ledge);
	float value = dot(base, vec3(0.23, 0.67, 0.10));
	vec3 worn = base * (0.61 + 0.15 * pattern) + soil * 0.19;
	worn = mix(worn, (0.14 + value) * vec3(0.24, 0.38, 0.083), 0.87 * moss);
	worn = mix(worn, (0.65 + value) * vec3(0.43, 0.26, 0.10), 0.89 * silt);
	worn *= 1.0 - 0.33 * damp;
	worn = mix(worn, vec3(0.68, 0.78, 0.88) * (0.8 + value * 0.19 + 0.16 * pattern), 0.76 * drift);
	base = mix(base, worn, cover);
	matte = mix(matte, clamp(matte + 0.18 * moss + 0.2 * silt + 0.16 * drift - 0.42 * damp, 0.33, 1.0), cover);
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
