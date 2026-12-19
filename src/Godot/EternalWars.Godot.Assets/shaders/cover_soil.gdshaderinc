// The same patches that carry roots and debris colour the ground in the distance.
// R organic litter, G damp banks, B dry wear, A contact under the actual stems.
uniform sampler2DArray cover_field : filter_linear, repeat_disable;
uniform bool has_cover = false;

// Sparse pockets of trapped air, with a bright lip on one side and a darker hollow.
float ice_bubbles(vec2 p) {
	vec3 seed = hash32(floor(p));
	vec2 q = fract(p) - 0.25 - seed.xy * 0.5;
	float r = 0.058 + 0.126 * seed.z;
	float rim = length(q) / r;
	float bubble = 1.0 - smoothstep(0.78, 1.0, rim);
	return bubble * (0.32 + smoothstep(0.51, 0.89, rim) * (0.71 - q.y / r * 0.32));
}

void cover_soil(inout vec3 color, inout vec4 detail, vec2 at, vec2 wobble, vec2 flecks, float height,
		int terrain, float weight, float flatness) {
	vec2 uv = (at + 0.5 + wobble * 0.18 + flecks * 0.086) / map_size;
	// CoverSurface packs 32 tiles per layer, three samples per tile plus a border.
	vec2 pixel = clamp(uv * map_size * 3.0, vec2(0.5), map_size * 3.0 - 0.5);
	vec2 chunk = floor(pixel / 96.0);
	float layer = chunk.y * ceil(map_size.x / 32.0) + chunk.x;
	vec4 field = textureLod(cover_field, vec3((pixel - chunk * 96.0 + 1.0) / 98.0, layer), 0.0);
	float patch = 0.48 * wobble.x + 0.33 * flecks.y + 0.52 * (0.5 - height);
	float organic = smoothstep(0.09, 0.94, field.r * (1.0 + patch));
	float damp = smoothstep(0.12, 0.95, field.g * (1.0 + patch));
	float wear = smoothstep(0.05, 0.89, field.b * (1.0 - patch));
	float contact = smoothstep(0.06, 0.84, field.a);
	float grain = value_noise(at * 27.1);
	float dust = smoothstep(0.34, 0.79, grain + patch);
	float on_ground = flatness * smoothstep(0.47, 0.9, weight);
	vec3 bed = color;
	if (terrain == ICE) {
		vec2 fractures = patch_cells(at * 0.61 + wobble * 0.045 + flecks * 0.018);
		float seam = (1.0 - smoothstep(0.003, 0.017, fractures.y - fractures.x)) * (0.4 + dust);
		float bubbles = ice_bubbles(at * 5.8) + ice_bubbles(at * 10.2 + 3.2) * 0.66;
		bed += vec3(0.36, 0.55, 0.62) * (seam * 0.38 + bubbles * wear * 0.47);
		detail.z = mix(detail.z, 0.37, 0.47 * on_ground);
	} else if (terrain == SNOW) {
		// Melt round dark protrusions. Ridges of clean powder collect on the lee side.
		float drift = value_noise(vec2(at.x * 0.74, at.y * 3.1 - at.x * 1.15) + wobble * 0.45);
		bed *= 1.0 + (drift - 0.43) * (wear * 0.20 + organic * 0.45);
		bed = mix(bed, bed * vec3(0.45, 0.53, 0.65), contact * dust * 0.83);
	} else if (terrain == SAND || terrain == BEACH || terrain == WASTELAND) {
		float ripples = value_noise(vec2(at.x * 1.6, at.y * 12.0 - at.x * 4.7) + wobble * 0.84);
		bed *= 1.0 + 0.33 * (ripples - 0.5) * wear;
		// Exposed gravel and silt in old washes. The banks feather into existing sand.
		float silt = damp * wear * contact;
		bed = mix(bed, bed * vec3(0.61, 0.64, 0.72) + vec3(0.16, 0.12, 0.09) * dust, silt);
		if (terrain == WASTELAND) {
			float salt = smoothstep(0.66, 0.91, wear * 0.55 + dust * 0.31 + wobble.x * 0.53);
			bed = mix(bed, vec3(0.65, 0.52, 0.32), salt * 0.45);
		}
		if (terrain == BEACH) {
			bed *= 1.0 - 0.32 * damp;
		}
	} else if (terrain == LAVA || terrain == COAL_MINE) {
		float seam = value_noise(vec2(at.x * 0.84 + wobble.x, at.y * 3.7 + at.x * 1.68 + wobble.y * 0.39));
		float mineral = smoothstep(0.67, 1.0, seam * 0.8 + dust * 0.23 + contact * 0.23);
		vec3 oxide = terrain == LAVA ? vec3(0.19, 0.15, 0.13) : vec3(0.18, 0.075, 0.034);
		bed = mix(bed, oxide, mineral * 0.37);
	} else if (terrain == SUBTERRANEAN || terrain == CURSED_LANDS) {
		vec3 stain = terrain == SUBTERRANEAN ? vec3(0.045, 0.103, 0.071) : vec3(0.104, 0.047, 0.083);
		bed = mix(bed, stain, organic * (0.28 + 0.44 * dust));
		bed *= 1.0 - 0.18 * damp;
	} else {
		// Straw and loam on dry turf, lichen and ochre fines among stones, mud along wet banks.
		bool stony = terrain == ROCKY_GROUND || terrain == STONE_CIRCLES || terrain == ROUGH;
		vec3 straw = stony ? vec3(0.29, 0.235, 0.15) : vec3(0.265, 0.174, 0.046);
		vec3 moss = stony ? vec3(0.17, 0.17, 0.068) : vec3(0.056, 0.116, 0.024);
		bed = mix(bed, straw * (0.62 + grain * 0.55), wear * (0.17 + dust * 0.26));
		bed = mix(bed, moss * (0.55 + dust * 0.9), organic * 0.50);
		if (stony) {
			bed = mix(bed, moss, 0.42 * smoothstep(0.5, 0.86, dust * 0.47 + wobble.y + contact * 0.36));
		}
		bed = mix(bed, bed * 0.48 + vec3(0.048, 0.033, 0.014) * dust, damp * 0.78);
	}
	color = mix(color, bed, on_ground) * (1.0 - 0.23 * contact * flatness);
}
