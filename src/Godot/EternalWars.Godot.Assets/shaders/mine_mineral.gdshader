// Iron and silver on sites and loose piles keep the pickup's rough stone base and normal map.
shader_type spatial;
#include "mine_cycles.gdshaderinc"
#include "model_mip.gdshaderinc"
uniform sampler2D stone : source_color;
uniform sampler2D relief : hint_normal;
uniform bool loose_flask = false;
uniform bool ore_matrix = false;
varying vec3 local;
varying float phase;

void vertex() {
	int part = int(round(UV2.x));
	phase = site_time(TIME, MODEL_MATRIX[3].xz);
	local = VERTEX;
	if (part == CART) {
		VERTEX.z += cart_run(phase);
	} else if (part == LIQUID || (loose_flask && COLOR.b > COLOR.r)) {
		// On the loose flask the brass meridians share this surface with the silver.
		float level = loose_flask ? 0.26 : UV2.y;
		float wave = sin(phase * 2.3 + local.x * 17.0 + local.z * 12.0);
		VERTEX.y += wave * 0.009 * smoothstep(0.0, 0.04, local.y - level);
		NORMAL.x += wave * 0.065;
	}
}

void fragment() {
	ALBEDO = COLOR.rgb * sample_scenery_texture(stone, UV).rgb;
	NORMAL_MAP = sample_scenery_texture(relief, UV).rgb;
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
}
