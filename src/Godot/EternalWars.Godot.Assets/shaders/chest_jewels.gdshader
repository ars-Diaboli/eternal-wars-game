// Only the cut stones in the open chest. Keep each reflection on a visible facet.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

varying float phase;

void vertex() {
	phase = site_time(TIME, MODEL_MATRIX[3].xz) + 2.8 * VERTEX.x;
}

void fragment() {
	vec3 reflected = reflect(-VIEW, NORMAL);
	float sky = smoothstep(-0.25, 0.75, reflected.y);
	float sweep = mod(phase, 4.0) - 2.0;
	float glint = 1.0 - smoothstep(0.0, 0.15, abs(sweep + 0.32 * reflected.x));
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 0.14;
	SPECULAR = 0.75;
	EMISSION = COLOR.rgb * (0.32 + 0.54 * sky) + vec3(1.0, 0.95, 0.84) * glint * (0.12 + 1.6 * sky);
}
