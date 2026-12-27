// Cut stones in chests, the sealed eye and the supply crates. Keep the flash on a visible facet.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

uniform bool sealed_eye = false;
varying float phase;
varying vec2 iris;

void vertex() {
	phase = site_time(TIME, MODEL_MATRIX[3].xz) + 2.8 * VERTEX.x;
	iris = vec2(VERTEX.x, VERTEX.z + 0.0115) / vec2(0.139, 0.085);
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
	if (sealed_eye) {
		// Darken the rim inside the bezel. Radial fibres under the polished
		// stone merge into a single red iris at travel distance.
		float radius = length(iris);
		float angle = atan(iris.y, iris.x + 0.0001);
		float fibres = sin(27.0 * angle + 2.8 * sin(11.0 * angle) + 3.2 * radius);
		float detail = 1.0 - smoothstep(0.07, 0.26, fwidth(radius));
		float depth = (1.0 - smoothstep(0.36, 0.99, radius)) * (0.83 + detail * 0.17 * fibres);
		ALBEDO = mix(vec3(0.063, 0.002, 0.009), vec3(0.68, 0.046, 0.012), depth);
		EMISSION = vec3(0.48, 0.033, 0.006) * depth + vec3(0.64, 0.43, 0.33) * glint * sky;
	}
}
