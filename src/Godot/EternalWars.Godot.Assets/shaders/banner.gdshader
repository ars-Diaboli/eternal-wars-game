// A banner flapping on a pole (ADR-489): owned mines, towns, dwellings and providers fly their owner's colour (the instance's colour). The
// cloth (a quad from the pole, along +X) ripples in waves running away from the pole, more towards its free end, each banner in its own phase.
shader_type spatial;
render_mode cull_disabled;

global uniform float wind_strength;

uniform float flap = 0.05;

void vertex() {
	float free_end = UV.x; // 0 at the pole, 1 at the free end
	float phase = MODEL_MATRIX[3].x * 1.3 + MODEL_MATRIX[3].z * 0.7;
	float wave = sin(TIME * 5.0 - free_end * 7.0 + phase) * 0.7 + sin(TIME * 8.3 - free_end * 11.0 + phase * 1.7) * 0.3;
	float strength = max(wind_strength, 0.25); // a banner never hangs dead
	VERTEX.z += wave * flap * free_end * strength;
	VERTEX.y -= free_end * free_end * 0.02 * (1.0 - strength * 0.5);
}

void fragment() {
	float fold = 0.85 + 0.15 * sin(UV.x * 12.0 + TIME * 5.0);
	ALBEDO = COLOR.rgb * fold;
	ROUGHNESS = 0.85;
}
