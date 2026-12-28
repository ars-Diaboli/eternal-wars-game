// Simulate trapped light within each facet. Opaque depth keeps the overlapping
// shards stable in the instanced map batch and avoids transparent sorting seams.
shader_type spatial;
#include "mine_cycles.gdshaderinc"

uniform bool loose_pile = false;
varying float phase;

varying vec3 local;

void vertex() {
	local = VERTEX;
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
	if (round(UV2.x) == float(BASKET)) {
		float clock = machinery_time(phase, COLOR.a);
		VERTEX = crane_position(VERTEX, BASKET, clock);
		NORMAL.xz = turn(crane_angle(mod(clock, 15.0))) * NORMAL.xz;
	}
}

void fragment() {
	vec3 r = reflect(-VIEW, NORMAL);
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	vec3 ray = refract(-VIEW, NORMAL, 0.66);
	float fold = dot(local, vec3(7.5, 6.0, -4.0)) + dot(ray, vec3(2.4, -3.1, 0.9));
	fold += 0.81 * sin(phase * 0.93 + local.x * 2.7) + 0.48 * sin(phase * 1.21 - local.z * 3.1);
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
	if (loose_pile) {
		// Bent fracture planes just below the surface. Keep their edges steady
		// as the light moves, then fade the fine veins at travel distance.
		vec3 p = local + 0.023 * ray;
		float fleck = abs(fract(dot(p, vec3(8.7, -3.2, 8.3))) - 0.5);
		float split = abs(fract(dot(p, vec3(3.2, -7.3, -4.1)) + 0.67 * fleck) - 0.5);
		float sheet = dot(p, vec3(-2.3, 5.2, 1.8)) + 0.34 * split;
		float fault = abs(fract(sheet) - 0.5);
		float cloud = 1.0 - smoothstep(0.01, 0.36, fault);
		float vein = (1.0 - smoothstep(0.0, 0.049, fault)) * (1.0 - smoothstep(0.04, 0.19, fwidth(sheet)));
		float clear = smoothstep(0.046, 0.23, local.y);
		ALBEDO = vec3(0.046 + 0.48 * COLOR.r, 0.001, 0.008) * (0.36 + 0.64 * clear) * (1.0 - 0.41 * cloud);
		ROUGHNESS = 0.12 + 0.27 * (1.0 - clear) + 0.1 * cloud;
		EMISSION *= (0.15 + 0.81 * clear) * (1.0 - 0.33 * cloud);
		EMISSION += vec3(0.41, 0.13, 0.08) * vein * fleck * clear;
	}
}
