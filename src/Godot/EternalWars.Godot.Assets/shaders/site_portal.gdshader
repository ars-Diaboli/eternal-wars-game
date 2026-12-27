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
	// Layer slow, uneven currents around a dark centre so the gilt directions stay legible.
	float angle = atan(disc.y, disc.x + 0.0001);
	float curl = sin(5.0 * angle - phase - 7.0 * radius);
	float eddy = sin(3.0 * angle + phase - 9.0 * radius + 0.55 * curl);
	float current = 0.5 + 0.5 * eddy;
	float mist = smoothstep(0.08, 0.78, radius) * (0.23 + 0.54 * current);
	float filament = smoothstep(0.84, 1.0, current) * smoothstep(0.27, 0.68, radius);
	float rim = smoothstep(0.76, 0.99, radius + 0.035 * curl);
	ALBEDO = COLOR.rgb * (0.13 + mist + 0.35 * rim)
			+ vec3(0.24, 0.21, 0.36) * (rim + 0.49 * filament);
}
