// Simulate trapped light within each facet. Opaque depth keeps the overlapping
// shards stable in the instanced map batch and avoids transparent sorting seams.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

varying float phase;

varying vec3 local;

void vertex() {
	local = VERTEX;
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
	if (round(UV2.x) == float(BASKET)) {
		VERTEX = crane_position(VERTEX, BASKET, phase);
		NORMAL.xz = turn(crane_angle(mod(phase, 15.0))) * NORMAL.xz;
	}
}

void fragment() {
	vec3 r = reflect(-VIEW, NORMAL);
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	vec3 ray = refract(-VIEW, NORMAL, 0.66);
	float fold = dot(local, vec3(7.5, 6.0, -4.0)) + dot(ray, vec3(2.4, -3.1, 0.9));
	fold += step(0.5, UV2.x) * (0.81 * sin(phase * 0.93 + local.x * 2.7) + 0.48 * sin(phase * 1.21 - local.z * 3.1));
	float inner = pow(0.5 + 0.5 * sin(fold), 4.0);
	float fracture = abs(fract(fold * 0.46 + dot(local, vec3(1.0, -4.0, 3.0))) - 0.5);
	float caustic = 1.0 - smoothstep(0.0, max(0.022, fwidth(fold)), fracture);
	float body = smoothstep(0.0, 0.18, local.y) * (1.0 - smoothstep(0.44, 0.73, local.y));
	float reflection = smoothstep(0.72, 0.98, dot(r, normalize(vec3(-0.45, 0.86, 0.24))));
	float line = 1.0 - smoothstep(0.0, 0.085, abs(r.y - 0.8 * local.y - 0.31));
	ALBEDO = vec3(0.09 + 0.36 * COLOR.r, 0.001, 0.009);
	ROUGHNESS = 0.12;
	SPECULAR = 0.7;
	EMISSION = vec3(0.71, 0.005, 0.014) * (0.055 + body * (0.07 + 0.67 * inner))
		+ vec3(1.0, 0.63, 0.58) * (0.21 * rim + 0.75 * reflection + 0.38 * line)
		+ vec3(0.33, 0.036, 0.013) * caustic * inner * body;
}
