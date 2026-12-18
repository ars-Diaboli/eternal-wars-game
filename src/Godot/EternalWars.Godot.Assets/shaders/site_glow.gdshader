shader_type spatial;

varying float warmth;

void vertex() {
	float phase = dot(MODEL_MATRIX[3].xz, vec2(1.81, 3.13));
	warmth = 0.64 + 0.065 * sin(phase + TIME * 2.7) + 0.035 * sin(phase * 2.3 + TIME * 4.9);
}

void fragment() {
	ALBEDO = COLOR.rgb;
	EMISSION = COLOR.rgb * warmth;
	ROUGHNESS = 0.38;
}
