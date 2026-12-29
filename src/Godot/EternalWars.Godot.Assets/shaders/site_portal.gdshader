shader_type spatial;
render_mode cull_disabled, unshaded;

uniform bool town_gate = false;
varying vec2 disc;
varying float phase;

void vertex() {
	disc = town_gate ? (VERTEX.xy - vec2(0.0, 1.1)) / vec2(0.635, 0.8)
			: (VERTEX.xy - vec2(0.0, 0.79)) / vec2(0.305, 0.58);
	phase = dot(MODEL_MATRIX[3].xz, vec2(1.32, 3.39)) - 0.87 * TIME;
}

void fragment() {
	float radius = length(disc);
	// Layer slow, uneven currents around a dark centre so the gilt directions stay legible.
	float angle = atan(disc.y, disc.x + 0.0001);
	float curl = sin(5.0 * angle - phase - 7.0 * radius);
	float eddy = sin(3.0 * angle + phase - 9.0 * radius + 0.55 * curl);
	float current = 0.5 + 0.5 * eddy;
	float filament = smoothstep(0.84, 1.0, current) * smoothstep(0.27, 0.68, radius);
	if (town_gate) {
		// Blue currents coil into a deep opening. Keep light on the rim even when time is paused.
		float spiral = 3.0 * angle - phase - 14.0 * radius + 0.55 * eddy;
		float wave = 0.5 + 0.5 * sin(spiral);
		float braid = sin(3.0 * spiral + 1.5 * curl + phase);
		float streak = smoothstep(0.7, 1.0, wave) * (0.45 + 0.3 * current + 0.25 * braid);
		float throat = smoothstep(0.11, 0.70, radius);
		float lip = smoothstep(0.85, 0.99, radius + 0.025 * curl);
		vec3 depths = mix(vec3(0.003, 0.007, 0.036), vec3(0.014, 0.022, 0.13), throat);
		// Let the moving streaks fall behind the masonry. Pick out the top of the arch.
		float edge = lip * (0.48 + 0.10 * max(disc.y, 0.0));
		ALBEDO = depths + COLOR.rgb * (throat * (0.16 * wave + 0.60 * streak) + edge)
				+ vec3(0.55, 0.85, 1.0) * (0.50 * lip * lip + 0.16 * filament * wave);
	} else {
		float mist = smoothstep(0.08, 0.78, radius) * (0.23 + 0.54 * current);
		float rim = smoothstep(0.76, 0.99, radius + 0.035 * curl);
		ALBEDO = COLOR.rgb * (0.13 + mist + 0.35 * rim)
				+ vec3(0.24, 0.21, 0.36) * (rim + 0.49 * filament);
	}
}
