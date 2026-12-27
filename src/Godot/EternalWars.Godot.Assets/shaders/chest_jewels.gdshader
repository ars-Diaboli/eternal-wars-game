// Only the cut stones in the open chest. Keep each reflection on a visible facet.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

varying float phase;

void vertex() {
	phase = site_time(TIME, MODEL_MATRIX[3].xz) + 2.8 * VERTEX.x;
}

void fragment() {
	vec3 reflected = reflect(-VIEW, NORMAL);
	// The dark lid cuts across the sky. A little warm light returns from the coins below.
	float sky = smoothstep(0.06, 0.68, reflected.y);
	float gold = 1.0 - smoothstep(-0.82, -0.25, reflected.y);
	float sweep = mod(phase, 4.0) - 2.0;
	float glint = 1.0 - smoothstep(0.0, 0.10, abs(sweep + 0.46 * reflected.x));
	ALBEDO = COLOR.rgb * (0.65 + 0.26 * sky);
	ROUGHNESS = 0.16;
	SPECULAR = 0.67;
	EMISSION = COLOR.rgb * (0.12 + 0.42 * sky)
		+ vec3(1.0, 0.6, 0.24) * (0.04 * gold)
		+ vec3(0.88, 0.95, 1.0) * glint * (0.08 + 1.05 * sky);
}
