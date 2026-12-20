// Cloud shadows over ground and water (ADR-488, ADR-716). The atmosphere controls their strength.
global uniform float cloud_shadow;
uniform sampler2D cloud_field : filter_linear, repeat_enable;
uniform bool use_cloud_field = false;

// Keep the procedural path for standalone previews and matched comparisons.
float cloud_hash(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float cloud_value(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	if (use_cloud_field) {
		// Blend the same four lattice values in hardware using the cubic weights.
		vec2 sample_data = textureLod(cloud_field, (i + 0.5 + u) / vec2(textureSize(cloud_field, 0)), 0.0).rg;
		// If any contributing hash can wrap at an integer, evaluate this octave on the GPU.
		if (sample_data.g == 0.0) { return sample_data.r; }
	}
	return mix(mix(cloud_hash(i), cloud_hash(i + vec2(1.0, 0.0)), u.x), mix(cloud_hash(i + vec2(0.0, 1.0)), cloud_hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float clouds_at(vec2 xz) {
	vec2 p = xz * 0.045 + TIME * vec2(0.011, 0.004);
	float n = cloud_value(p) * 0.55 + cloud_value(p * 2.1 + 3.7) * 0.3 + cloud_value(p * 4.3 + 9.1) * 0.15;
	return smoothstep(0.48, 0.72, n);
}
