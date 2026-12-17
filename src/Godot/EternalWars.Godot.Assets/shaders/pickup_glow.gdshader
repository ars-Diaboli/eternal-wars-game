// Artifact rim only. Ground and reward silhouettes stay clear (ADR-587).
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled;

uniform vec4 accent;
varying float phase;

void vertex() {
	phase = MODEL_MATRIX[3].x * 1.7 + MODEL_MATRIX[3].z * 2.3;
}

void fragment() {
	float pulse = 0.83 + 0.17 * sin(TIME * 2.2 + phase);
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	ALBEDO = accent.rgb * (0.035 + 1.2 * rim) * pulse;
}
