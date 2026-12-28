// Iron and silver on sites and loose piles keep the pickup's rough stone base and normal map.
shader_type spatial;
#include "mine_cycles.gdshaderinc"
uniform sampler2D stone : source_color;
uniform sampler2D relief : hint_normal;
uniform bool loose_flask = false;
uniform bool loose_ore = false;
uniform bool ore_matrix = false;
varying vec3 local;
varying float phase;

void vertex() {
	int part = int(round(UV2.x));
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
	local = VERTEX;
	if (part == CART) {
		VERTEX.z += cart_run(machinery_time(phase, COLOR.a));
	} else if (part == LIQUID || (loose_flask && COLOR.b > COLOR.r)) {
		// On the loose flask the brass meridians share this surface with the silver.
		float level = loose_flask ? 0.334 : UV2.y;
		float wave = sin(phase * 2.3 + local.x * 17.0 + local.z * 12.0);
		float surface = smoothstep(0.0, 0.04, local.y - level);
		VERTEX.y += wave * (loose_flask ? 0.005 : 0.009) * surface;
		NORMAL.x += wave * 0.065 * (loose_flask ? surface : 1.0);
	}
}

void fragment() {
	vec3 grain = texture(stone, UV).rgb;
	ALBEDO = COLOR.rgb * grain;
	NORMAL_MAP = texture(relief, UV).rgb;
	NORMAL_MAP_DEPTH = ore_matrix ? 0.44 : 0.24;
	ROUGHNESS = ore_matrix ? 0.76 : 0.26;
	METALLIC = ore_matrix ? 0.02 : 0.56;
	vec3 r = reflect(-VIEW, NORMAL);
	float silver = smoothstep(0.19, 0.52, COLOR.b);
	float band = r.x + 0.38 * r.y + dot(local, vec3(2.7, 0.77, -1.6));
	float gleam = smoothstep(0.949, 1.0, sin(band * 4.0 + 1.31 * phase));
	float facing = smoothstep(-0.3, 0.88, r.y + r.z * 0.53);
	// Only cool iron inclusions catch the moving light. Leave rusty stone matte.
	float reflectance = ore_matrix ? 0.32 * smoothstep(0.005, 0.047, COLOR.b - COLOR.r) : 0.14 + silver * 0.49;
	EMISSION = vec3(0.87, 0.929, 1.0) * reflectance * facing * gleam;
	if (loose_ore) {
		// Fold the lode over the broken crown in model space. Rock grain
		// interrupts the iron and exposes an oxidised edge along the cut.
		float fracture = dot(local, vec3(1.0, 0.29, -0.36)) - 0.025;
		fracture += 0.021 * sin(dot(local, vec3(5.0, 22.0, 29.0))) + 0.074 * (grain.r - 0.57);
		float width = clamp(fwidth(fracture), 0.009, 0.033);
		float flake = smoothstep(0.26, 0.73, grain.r);
		float iron = smoothstep(0.09, 0.35, COLOR.b);
		float seam = 1.0 - smoothstep(0.011, 0.031 + width, abs(fracture));
		float oxide = 1.0 - smoothstep(0.043, 0.089 + width, abs(fracture + 0.019));
		float fresh = max(iron * 0.32, seam) * (0.60 + 0.40 * flake);
		vec3 bed = mix(min(COLOR.rgb, vec3(0.21)) * 0.7, vec3(0.52, 0.12, 0.037), oxide * 0.92);
		ALBEDO = grain * mix(bed, vec3(0.65, 0.76, 0.84), fresh);
		NORMAL_MAP_DEPTH = mix(0.82, 0.66, fresh);
		ROUGHNESS = mix(0.87, 0.47, fresh);
		METALLIC = mix(0.04, 0.61, fresh);
		EMISSION = vec3(0.68, 0.80, 0.93) * fresh * (0.065 + 0.125 * facing + 0.28 * gleam * flake);
	}
	if (loose_flask && COLOR.b > COLOR.r) {
		// Reflected ground and sky meet in the dark roll of the meniscus.
		float meniscus = smoothstep(0.312, 0.356, local.y) * (1.0 - smoothstep(0.356, 0.382, local.y));
		float sky = smoothstep(0.015, 0.39, r.y + r.z * 0.28);
		float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
		NORMAL_MAP_DEPTH = 0.0;
		ROUGHNESS = 0.13;
		METALLIC = 0.87;
		ALBEDO = mix(vec3(0.26, 0.33, 0.42) + vec3(0.36) * sky, vec3(0.038, 0.061, 0.094), meniscus);
		EMISSION = vec3(0.76, 0.86, 0.97) * ((0.066 + sky * 0.43) * (1.0 - meniscus) + rim * 0.49)
			+ vec3(0.87, 0.95, 1.0) * gleam * facing * 0.23;
	}
}
