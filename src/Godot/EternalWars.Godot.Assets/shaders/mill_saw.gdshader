// The sash and the loose shavings share one surface in the working sawmill.
shader_type spatial;

void vertex() {
	// Each mill has its own phase even when drawn in the same MultiMesh.
	float cycles = TIME * 1.25 + 4.0 * fract(dot(MODEL_MATRIX[3].xz, vec2(0.347, 0.213)));
	if (COLOR.a < 0.5) {
		cycles = 0.0;
	}
	if (UV.x > -0.5) {
		VERTEX.y += 0.114 * cos(TAU * cycles);
	} else {
		// Each flake stores its landing point in UV. On every fourth downstroke
		// scatter it from the kerf, then let it rest in the pile until the next cut.
		float seed = fract(dot(UV, vec2(19.73, 37.61)));
		float age = mod(cycles, 4.0) - 0.23 - 0.22 * seed;
		if (age > 0.0) {
			float t = min(age / (0.55 + 0.21 * seed), 1.0);
			float tooth = UV.x < -1.006 ? -1.128 : -0.884;
			VERTEX.xz += (vec2(tooth, 0.626) - UV) * (1.0 - t);
			VERTEX.y += (1.0 - t) * (0.35 + t * (0.62 + 0.59 * seed));
		}
	}
}

void fragment() {
	float steel = step(0.5, UV.x);
	ALBEDO = COLOR.rgb;
	METALLIC = steel * 0.48;
	ROUGHNESS = mix(0.83, 0.32, steel);
	EMISSION = COLOR.rgb * (0.24 * steel + (UV.x < -0.5 ? 0.15 : 0.0));
}
