// Tinted concentric shelves provide depth. Disturb the highlights without moving
// contact edges, so a cascade still meets its basin on mirrored and distant sites.
shader_type spatial;
render_mode cull_disabled;

uniform bool mana = false;
uniform bool cascade = false;

varying vec3 local;
varying float clock;

void vertex() {
	local = VERTEX;
	clock = TIME + dot(MODEL_MATRIX[3].xz, vec2(0.72, 1.79));
}

void fragment() {
	vec2 plane = local.xz;
	// Wind stretches the reflections into broken crests. Two crossed sine
	// waves of equal strength would leave a conspicuous grid of bright dots.
	float swell = sin(11.0 * plane.x + clock + 1.6 * cos(13.0 * plane.y - clock));
	float crest = 44.0 * plane.y - 2.3 * clock + 3.1 * swell + 5.0 * plane.x;
	float waves = sin(crest) + 0.41 * cos(19.0 * plane.x + 27.0 * plane.y + 1.6 * clock);
	float run = sin(48.0 * local.y + 7.0 * clock + 15.0 * (local.x + local.z));
	float glint = cascade ? 0.5 + 0.5 * run : smoothstep(0.84, 1.4, waves) * 0.62;
	vec3 tint = COLOR.rgb;
	ALBEDO = tint * (0.87 + glint * 0.24);
	ROUGHNESS = cascade ? 0.27 : 0.16;
	SPECULAR = 0.39;
	NORMAL = normalize(NORMAL + vec3(waves, run, 0.0) * 0.045);
	EMISSION = tint * (mana ? 0.51 + 0.1 * waves : 0.1)
			+ glint * (mana ? vec3(0.095, 0.047, 0.19) : vec3(0.055, 0.10, 0.12));
}
