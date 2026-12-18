shader_type spatial;
render_mode cull_disabled, unshaded;

varying vec2 disc;
varying float phase;

void vertex() {
	disc = (VERTEX.xy - vec2(0.0, 0.79)) / vec2(0.305, 0.58);
	phase = dot(MODEL_MATRIX[3].xz, vec2(1.32, 3.39)) - 0.87 * TIME;
}

void fragment() {
	float radius = length(disc);
	float spiral = sin(atan(disc.y, disc.x + 0.0001) * 3.0 - radius * 9.0 + phase);
	float rim = smoothstep(0.70, 0.99, radius + 0.05 * spiral);
	float bands = smoothstep(0.32, 1.0, spiral) * smoothstep(0.05, 0.54, radius);
	ALBEDO = COLOR.rgb * (0.25 + 0.74 * radius + 0.48 * bands) + vec3(0.42, 0.28, 0.54) * rim;
}
