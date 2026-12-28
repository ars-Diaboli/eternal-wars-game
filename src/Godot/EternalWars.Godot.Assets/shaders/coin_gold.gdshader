// Gold in the rock, washing pans and stamped coins shares the same reflected sky.
// Keep a dark horizon between the sky and ground so facets still read without a probe.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

uniform bool under_lid = false;
uniform bool loose_pile = false;

varying float phase;
varying vec3 local;

void vertex() {
	local = VERTEX;
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
	if (round(UV2.x) == float(BUCKET)) VERTEX.y += shaft_lift(machinery_time(phase, COLOR.a));
}

void fragment() {
	float luster = smoothstep(0.10, 0.53, COLOR.g);
	vec3 metal = mix(vec3(0.61, 0.245, 0.02), vec3(1.0, 0.567, 0.051), luster);
	ALBEDO = metal;
	METALLIC = 1.0;
	ROUGHNESS = mix(0.37, 0.205, luster);
	vec3 r = reflect(-VIEW, NORMAL);
	float sky = smoothstep(-0.16, 0.38, r.y);
	float ground = 1.0 - smoothstep(-0.78, -0.24, r.y);
	float band = r.x + 0.42 * r.y + dot(local, vec3(2.7, 0.35, -1.6));
	float glint = 1.0 - smoothstep(0.02, 0.18, abs(fract(band * 0.53) - 0.5));
	// The same narrow reflection travels across loose coins and mine stock.
	float sweep = mod(phase, 6.0) * 0.94 - 2.4;
	float focus = abs(local.x + local.z * 0.43 + 0.21 * r.y - sweep);
	float flash = 1.0 - smoothstep(0.0, 0.097, focus);
	float sun = pow(max(0.0, dot(r, normalize(vec3(-0.65, 0.63, 0.42)))), 24.0);
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0);
	EMISSION = metal * (0.105 + 0.34 * sky + 0.13 * ground + 0.14 * glint)
		+ vec3(1.0, 0.78, 0.33) * (flash * (0.25 + 1.24 * glint) + 1.38 * sun + 0.48 * glint * glint + 0.3 * edge) * luster;
	// The raised lid shades most of the sky, leaving a narrow travelling highlight.
	if (under_lid) {
		ALBEDO *= 0.36;
		ROUGHNESS = 0.42;
		EMISSION = metal * (0.22 + 0.11 * glint) * luster
			+ vec3(1.0, 0.77, 0.32) * flash * (0.28 + 0.91 * glint);
	} else if (loose_pile) {
		// The dark seams and stamped fields take their colour from the mesh.
		// Only the raised sun and worn lips catch the bright sky reflection.
		ALBEDO = COLOR.rgb * 0.63;
		ROUGHNESS = mix(0.55, 0.37, luster);
		EMISSION = COLOR.rgb * (0.13 + 0.18 * sky + 0.08 * ground + 0.10 * glint)
			+ vec3(1.0, 0.73, 0.25) * luster * (flash * (0.15 + 0.67 * glint)
				+ 0.38 * sun + 0.19 * glint * glint + 0.13 * edge);
	}
}
