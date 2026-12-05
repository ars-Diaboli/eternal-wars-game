// The glow of things a hero picks up on the adventure map (ADR-484): piles, chests, artifacts, loot and Pandora's Boxes, so they read at a
// glance among the scenery. Two uses of the one shader, both added onto what lies under them and pulsing slowly, each instance in its own
// phase (from its place):
//  - on the model, as its material overlay: a warm rim where the surface turns away from the eye;
//  - with `halo`, on a flat square on the ground under it: a soft round light fading out from the middle.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled;

uniform vec4 colour : source_color = vec4(1.0, 0.84, 0.48, 1.0);
uniform float strength = 0.5;
uniform bool halo = false;

varying float phase;

void vertex() {
	phase = MODEL_MATRIX[3].x * 1.7 + MODEL_MATRIX[3].z * 2.3;
}

void fragment() {
	float pulse = 0.82 + 0.18 * sin(TIME * 2.2 + phase);
	float glow;
	if (halo) {
		float r = clamp(length(UV - 0.5) * 2.0, 0.0, 1.0);
		glow = (1.0 - r) * (1.0 - r);
	} else {
		glow = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
	}

	ALBEDO = colour.rgb * glow * strength * pulse;
}
