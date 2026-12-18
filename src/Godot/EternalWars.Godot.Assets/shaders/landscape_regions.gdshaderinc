// A continuous exposure field, shared across every contributor at a terrain boundary.
// Cool sheltered hollows and wind-scoured heights span several terrain texture repeats.
float land_exposure(vec2 at, vec3 up, float height, float damp, vec2 bend) {
	vec2 field = vec2(dot(at, vec2(0.062, 0.038)), dot(at, vec2(-0.049, 0.091)));
	float weather = soft_noise(field + 0.14 * bend + vec2(7.31, 15.18));
	float wind = dot(up.xz, vec2(-0.58, -0.81));
	float rise = smoothstep(0.14, 2.4, height);
	return smoothstep(0.27, 0.74, weather + 0.21 * (rise - 0.4) + wind * 0.34 - damp * 0.23);
}

// Keep each region in the terrain's own colour family. The material pattern breaks
// the edge of a dry spell along hummocks, rock plates or crests instead of tile edges.
vec3 regional_tint(int id, float exposure, float patch_value) {
	float wind = smoothstep(0.05, 0.95, exposure + (patch_value - 0.5) * 0.27);
	if (id == grass_id) {
		return mix(vec3(0.68, 0.98, 1.15), vec3(1.48, 1.06, 0.74), wind);
	}
	if (id == FOREST_FLOOR) {
		return mix(vec3(0.68, 1.17, 1.06), vec3(1.40, 0.89, 0.69), wind);
	}
	if (id == HIGHLANDS || id == TUNDRA) {
		return mix(vec3(0.82, 1.06, 0.90), vec3(1.21, 0.88, 1.25), wind);
	}
	if (id == SWAMP) {
		return mix(vec3(0.64, 0.84, 0.98), vec3(1.29, 1.15, 0.81), wind);
	}
	if (id == SNOW || id == ICE || id == STONE_CIRCLES) {
		return mix(vec3(0.79, 0.91, 1.04), vec3(1.10, 1.06, 0.97), wind);
	}
	if (id == SAND || id == BEACH) {
		return mix(vec3(0.96, 0.76, 0.63), vec3(1.09, 1.11, 1.14), wind);
	}
	if (id == ROUGH || id == WASTELAND || id == DIRT || id == ROCKY_GROUND) {
		return mix(vec3(0.90, 0.96, 1.08), vec3(1.28, 0.92, 0.70), wind);
	}
	if (id == SUBTERRANEAN || id == COAL_MINE || id == CURSED_LANDS) {
		return mix(vec3(0.74, 1.07, 1.13), vec3(1.23, 0.91, 1.01), wind);
	}
	if (id == LAVA) {
		return mix(vec3(0.78, 0.94, 1.16), vec3(1.25, 1.08, 0.92), wind);
	}
	return vec3(1.0);
}

// A compacted yard takes its aggregate from the surroundings. Use the same mix
// for the path to its gate, keeping the lighter tread readable over charcoal or peat.
vec3 yard_material(int id, vec3 loam, vec3 ground, float exposure) {
	if (id == SNOW || id == ICE || id == STONE_CIRCLES) {
		return mix(loam * vec3(0.90, 1.04, 1.28), ground, 0.26);
	}
	if (id == SUBTERRANEAN || id == LAVA || id == CURSED_LANDS || id == COAL_MINE) {
		return loam * vec3(0.63, 0.77, 1.02);
	}
	if (id == SWAMP || id == FOREST_FLOOR) {
		return loam * mix(vec3(0.68, 0.79, 0.64), vec3(1.06, 0.95, 0.78), exposure);
	}
	if (id == SAND || id == BEACH || id == WASTELAND || id == ROUGH) {
		return mix(loam * vec3(1.26, 1.04, 0.86), ground, 0.20);
	}
	return loam;
}
