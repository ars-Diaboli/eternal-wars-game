// The dye and the charge (instance RGB and layer in A) move together on the cloth (ADR-211, ADR-489).
shader_type spatial;
render_mode cull_disabled;

global uniform float wind_strength;

uniform sampler2DArray charges : source_color, filter_linear_mipmap, repeat_disable;
uniform float flap = 0.05;

void vertex() {
	float free_end = UV.x; // 0 at the pole, 1 at the free end
	// Twist the cloth towards the sky so its face reads from above. Keep the hoist vertical.
	float twist = smoothstep(0.0, 0.28, free_end) * 0.82;
	VERTEX.z -= VERTEX.y * sin(twist);
	VERTEX.y *= cos(twist);
	NORMAL = vec3(0.0, sin(twist), cos(twist));
	float phase = MODEL_MATRIX[3].x * 1.3 + MODEL_MATRIX[3].z * 0.7;
	float wave = sin(TIME * 5.0 - free_end * 7.0 + phase) * 0.7 + sin(TIME * 8.3 - free_end * 11.0 + phase * 1.7) * 0.3;
	float strength = max(wind_strength, 0.25); // a banner never hangs dead
	VERTEX.z += wave * flap * free_end * strength;
	VERTEX.y -= free_end * free_end * 0.02 * (1.0 - strength * 0.5);
}

void fragment() {
	vec2 mark_uv = (UV - vec2(0.53, 0.5)) * vec2(1.7, 1.18) + 0.5;
	vec4 mark = texture(charges, vec3(mark_uv, COLOR.a));
	float mask = smoothstep(0.08, 0.9, mark.a) * step(max(abs(mark_uv.x - 0.5), abs(mark_uv.y - 0.5)), 0.5);
	// At overview distance restore the owner's colour before the figure becomes a grey spot.
	float pixel = max(length(dFdx(mark_uv)), length(dFdy(mark_uv)));
	mask *= 1.0 - smoothstep(0.125, 0.25, pixel);
	// Light thread on dark dye, dark thread on light dye. Keep detail from the engraved icon.
	float light = dot(COLOR.rgb, vec3(0.2126, 0.7152, 0.0722));
	vec3 thread = light > 0.3 ? vec3(0.035, 0.025, 0.02) : vec3(0.82, 0.8, 0.74) + mark.rgb * 0.18;
	float fold = 0.88 + 0.12 * sin(UV.x * 12.0 + TIME * 5.0);
	vec2 edge = min(UV, 1.0 - UV);
	float hem = smoothstep(0.0, 0.055, min(edge.x * 1.44, edge.y));
	ALBEDO = mix(COLOR.rgb * mix(0.45, 1.0, hem), thread, mask) * fold;
	ROUGHNESS = 0.85;
}
