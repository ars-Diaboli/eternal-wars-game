// The adventure map's ground (ADR-011, ADR-183, ADR-212, ADR-573): one mesh a level, splat-shaded.
//
// Which terrain a tile has comes from a map-sized texture (one texel a tile, the terrain's number); the terrains' pictures are the layers
// of one texture array. Biomes run into each other along wandering lines that do not follow the tile grid:
//  - each terrain's "influence" at a pixel is the share of its tiles in a small square round the pixel, so it rises from 0 to 1 over a
//    band `blend_width` tiles to each side of a tile edge (nearly half a tile on each side) and a pixel
//    further inside a tile is that tile's terrain alone;
//  - the place the picture is read at is pushed about by a slow noise, so the lines wander;
//  - where influences are close the terrains mix by height (height-based splat blending): each layer's alpha is its ground's height
//    (stone tops high, the sand between them low); a terrain stands at its height plus its influence, and only the terrains within
//    `blend_depth` of the highest show, weighted by how far they rise above that line. So stones poke out of the sand and the sand fills
//    the gaps between them before it covers their tops, instead of the two cross-fading.
// One terrain's picture repeats every 8 tiles; to hide the repeat the ground is cut into cells `variation_cell` tiles wide (along the same
// wandering lines), each showing the picture shifted by its own random amount, and neighbouring cells meet with the same height blend over
// the same band, so no straight seam and no regular pattern shows. Low varies the coordinates continuously instead.
// The cost (ADR-534): the band is under half a tile, so a pixel reads its own tile and the three toward its nearest corner, not a 3 × 3
// square, and a pixel wholly inside one terrain and one cell reads one picture; the steps are written out without arrays indexed in loops,
// which the GPU cannot keep in registers.
// Steep ground (cliffs) is textured from the side as well (triplanar), and past `cliff_start` it turns to the cliff picture (ADR-478: a
// layer of its own, `cliff_layer`, with its detail `cliff_detail`), read from all three sides with its normal map turned to each side, and
// mixed with the ground's by height, so rock breaks through the grass on a steep bank before it covers it.
// A terrain with detail maps (a layer of `detail_layers`: normal XY, roughness, ambient occlusion) bends the light by its normal map, read
// from above only (the sides stay flat), and gives its roughness and occlusion; the others are flat, 0.95 rough and unoccluded.
// A terrain with a glow map (a layer of `glow_layers`, lava's cracks) gives off that light, from above only, mixed as its detail is.
// Land has terrain-specific colour patches (ADR-589). Low banks near water receive a wet shingle band (ADR-573).
// The waterline (ADR-478) is where the ground meets the water's surface (`sea_y`), not a tile's edge: above it the water terrains' bed gives
// way to the land round it, and under it the land gives way to the bed, wherever both are near.
// The tile grid is an overlay drawn here: thin anti-aliased lines along the tile edges, on when `grid` is.
// The other level can show faintly through this one (ADR-287): with `ghost` above 0 each tile mixes in that share of the flat colour of
// the terrain `ghost_map` (the other level's terrain map) has there.
const int MAX_TERRAINS = 32;

// TerrainNeighborhood packs four terrain IDs and the 3x3 shoreline mask.
uniform sampler2D terrain_map : filter_nearest, repeat_disable;
uniform sampler2D fog_reach : hint_default_white, filter_nearest, repeat_disable;
uniform bool has_air = false;
#include "precipitation.gdshaderinc"
uniform sampler2D air_map : filter_linear_mipmap, repeat_disable;
uniform vec2 map_size = vec2(1.0);
uniform float tile_size = 1.0;

// RGB = the picture, A = the ground's height (bright = raised).
uniform sampler2DArray albedo_layers : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
// Per terrain number: its layer and the colour multiplied into it.
uniform int layer_of[MAX_TERRAINS];
uniform vec4 tint_of[MAX_TERRAINS] : source_color;
uniform int grass_id;
uniform sampler2D object_ground : filter_linear, repeat_disable;
uniform sampler2D yard_tracks : filter_linear, repeat_disable;
uniform bool has_tracks = false;
uniform int dirt_id;
uniform int patch_palette[MAX_TERRAINS];
uniform vec4 deposit_of[MAX_TERRAINS];
// RG = the normal map's XY (OpenGL: green is up the picture), B = roughness, A = ambient occlusion. Slot 0 is unused (flat).
uniform sampler2DArray detail_layers : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
// Per terrain number: its detail layer, 0 for none.
uniform int detail_of[MAX_TERRAINS];
// How strongly the normal maps bend the light (1 = as painted).
uniform float normal_strength : hint_range(0.0, 4.0) = 1.0;
// The occlusion map raised to this power: above 1 deepens the crevices.
uniform float occlusion_power : hint_range(0.5, 4.0) = 1.0;
// How much the occlusion darkens direct (sun) light, 0 to 1; Godot's default 0 leaves only ambient light occluded.
uniform float occlusion_light_affect : hint_range(0.0, 1.0) = 1.0;
// RGB = the light a ground gives off (lava's cracks). Slot 0 is black.
uniform sampler2DArray glow_layers : source_color, hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
// Per terrain number: its glow layer, 0 for none.
uniform int glow_of[MAX_TERRAINS];
// How bright the glow is.
uniform float glow_energy : hint_range(0.0, 8.0) = 1.0;
// How much lighter and darker the broad patches make the ground (0.06 = 6 % either way).
uniform float patch_strength : hint_range(0.0, 0.3) = 0.06;
// Texture repeats per world unit.
uniform float uv_scale = 0.125;

// How far a border's blend reaches to each side of it, in tiles (at most 0.5).
uniform float blend_width : hint_range(0.02, 0.5) = 0.49;
// Keep the narrower seam for shifted copies of the same picture and the original cliff blend.
const float CELL_BLEND = 0.33;
const float MATERIAL_DEPTH = 0.2;
// How much a ground's relief counts against its influence (0 to 1): the wider, the further one ground's high parts reach into the other.
uniform float height_relief : hint_range(0.0, 1.0) = 1.0;
// How soft the line between the grounds is, in the same units: small = crisp outlines around each stone, large = a cross-fade.
uniform float blend_depth : hint_range(0.01, 0.5) = 0.45;
// How far the noise moves the borders, in tiles.
uniform float edge_noise : hint_range(0.0, 0.5) = 0.3;
// The side of a cell showing one shift of a picture, in tiles.
uniform float variation_cell : hint_range(2.0, 32.0) = 7.0;

// The other level's terrain map (as `terrain_map`), how much of its colours shows, and each terrain's flat colour.
uniform sampler2D ghost_map : filter_nearest, repeat_disable;
uniform float ghost : hint_range(0.0, 1.0) = 0.0;
uniform vec4 ghost_color_of[MAX_TERRAINS] : source_color;

// The cliff picture's layer and detail layer (0: none); where it starts to show (the normal's height, cos of the slope: 0.77 ≈ 40°) and
// where it is all cliff (0.5 = 60°); how much the faces are darkened (crevices facing away from the sky).
uniform int cliff_layer = 0;
uniform int cliff_detail = 0;
uniform float cliff_start : hint_range(0.0, 1.0) = 0.77;
uniform float cliff_full : hint_range(0.0, 1.0) = 0.5;
uniform float cliff_shade : hint_range(0.0, 1.0) = 0.2;

// The water terrains' numbers (deep, shallow) and the water's surface in the mesh's height; how far either side of it the bed and the land trade.
uniform ivec2 water_terrains = ivec2(-1);
uniform float sea_y = 0.0;
uniform float shore_band = 0.04;

uniform float grid : hint_range(0.0, 1.0) = 0.0;
uniform vec4 grid_color : source_color = vec4(0.0, 0.0, 0.0, 0.4);

// Normal XY 0.5 (flat), roughness, no occlusion.
const vec4 FLAT_DETAIL = vec4(0.5, 0.5, 0.95, 1.0);

#include "cloud_shadows.gdshaderinc"
#include "map_irradiance.gdshaderinc"
#include "meadow_wind.gdshaderinc"
#include "cliff_basalt.gdshaderinc"

varying vec3 local_position;
varying vec3 local_normal;

void vertex() {
	local_position = VERTEX;
	local_normal = NORMAL;
}

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

vec3 hash32(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yxz + 33.33);
	return fract((p3.xxy + p3.yzz) * p3.zyx);
}

uniform sampler2D noise_field : filter_linear, repeat_enable;

vec2 noise_pair(vec2 p) {
	vec2 f = fract(p);
	vec2 uv = (floor(p) + smoothstep(vec2(0.0), vec2(1.0), f) + 0.5) / 256.0;
	return textureLod(noise_field, uv, 0.0).ra;
}

float value_noise(vec2 p) {
	return noise_pair(p).x;
}

// Match the unwrapped CPU field in GroundCover.Grass even on the largest maps.
float grass_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x), mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x), u.y);
}

// Two octaves, in [0, 1].
float soft_noise(vec2 p) {
	return (value_noise(p) * 2.0 + value_noise(p * 2.13 + vec2(11.7, 3.1))) / 3.0;
}

ivec4 terrain_block(ivec2 nearest, ivec2 toward) {
	ivec2 origin = min(nearest, nearest + toward);
	ivec2 tile = clamp(origin, ivec2(0), ivec2(map_size) - 1);
	ivec4 ids = ivec4(texelFetch(terrain_map, tile, 0) * 255.0 + 0.5) & ivec4(31);
	// The last row/column already repeats. Extend the first into the apron.
	if (origin.x < 0) { ids = ids.xxzz; }
	if (origin.y < 0) { ids = ids.xyxy; }
	if (toward.x < 0) { ids = ids.yxwz; }
	if (toward.y < 0) { ids = ids.zwxy; }
	return ids;
}

// 0 well before an edge, 1 well past it, a smooth rise over `width` to each side; x is the distance past the edge.
float ramp(float x, float width) {
	return smoothstep(-width, width, x);
}

// A terrain's colour (RGB) and height (A) at p (texture space), from above and, where the ground is steep, from the sides; its detail
// from above only, flat on the sides. The gradients are passed in because this runs inside branches.
vec4 terrain_sample(int terrain, vec3 p, vec3 sides, vec3 dx, vec3 dy, out vec4 detail, out vec3 glow) {
	if (layer_of[terrain] == 0) {
		detail = FLAT_DETAIL;
		glow = vec3(0.0);
		return vec4(1.0, 1.0, 1.0, 0.5);
	}
	float layer = float(layer_of[terrain] - 1);
	vec4 texel = sides.y * textureGrad(albedo_layers, vec3(p.xz, layer), dx.xz, dy.xz);
	if (sides.x > 0.0) {
		texel += sides.x * textureGrad(albedo_layers, vec3(p.zy, layer), dx.zy, dy.zy);
	}
	if (sides.z > 0.0) {
		texel += sides.z * textureGrad(albedo_layers, vec3(p.xy, layer), dx.xy, dy.xy);
	}
	detail = FLAT_DETAIL;
	if (detail_of[terrain] > 0) {
		detail = mix(FLAT_DETAIL, textureGrad(detail_layers, vec3(p.xz, float(detail_of[terrain] - 1)), dx.xz, dy.xz), sides.y);
	}
	glow = vec3(0.0);
	if (glow_of[terrain] > 0) {
		// A coarser sample of the same fissure lights the crust beside it. Keep the
		// travelling heat anchored to the ground across texture rotations and blends.
		vec3 seam = vec3(p.xz, float(glow_of[terrain] - 1));
		if (has_air) {
			seam.x += 0.0012 * sin(230.0 * p.z - TIME * 3.8 + sin(p.x * 91.0));
		}
		vec3 hot = textureGrad(glow_layers, seam, dx.xz, dy.xz).rgb;
		float spread = max(0.0, log2(float(textureSize(glow_layers, 0).x)) - 4.7);
		vec3 bounce = textureLod(glow_layers, seam, spread).rgb;
		float heat = 0.5 + 0.5 * sin(dot(local_position.xz, vec2(1.7, -1.2)) - TIME * 1.15
				+ 1.6 * sin(dot(local_position.xz, vec2(2.4, 1.7)) + TIME * 0.79));
		glow = sides.y * (hot * (0.95 + 0.25 * heat) + bounce * vec3(0.46, 0.26, 0.17) * (0.6 + heat));
	}
	if (terrain == grass_id && layer_of[terrain] > 0) {
		// Dark moss in the hollows, warmer dry blades at the tips. Keep the PBR detail and blend height.
		float light = dot(texel.rgb, vec3(0.2126, 0.7152, 0.0722));
		vec3 moss = mix(vec3(0.30, 0.46, 0.26), vec3(0.55, 0.59, 0.24), smoothstep(0.22, 0.84, texel.a));
		vec3 muted = mix(texel.rgb * vec3(0.85, 0.41, 0.89), light * moss, 0.68);
		// Halfway in perceived brightness rather than linear energy.
		vec3 midpoint = 0.5 * (sqrt(texel.rgb) + sqrt(muted));
		texel.rgb = midpoint * midpoint;
	}
	return vec4(texel.rgb * tint_of[terrain].rgb, texel.a);
}

// The terrain's picture with the repeat hidden: the variation cells round `cell` (the read place in cells) each shift the picture by their
// own random amount, and where two or four meet they mix by height over the border's band, as two terrains do. RGB = colour, A = height;
// the detail mixes alike.
// Well inside a cell (most pixels) only that cell's shift is read.
vec4 varied_sample(int terrain, vec3 p, vec2 cell, vec3 sides, vec3 dx, vec3 dy, out vec4 detail, out vec3 glow) {
	if (cheap_ground) {
		// Low reads one pattern per terrain. Vary it smoothly in world space, slightly
		// out of step with the eight-tile repeat. All material channels move together.
		vec2 shift = (noise_pair(p.xz * 1.07) - 0.5) * 0.36;
		return terrain_sample(terrain, p + vec3(shift.x, 0.0, shift.y), sides, dx, dy, detail, glow);
	}
	ivec2 first = ivec2(floor(cell - 0.5));
	vec2 past = cell - vec2(first + 1); // how far past the line between the first cells and the next, -0.5 to 0.5
	vec2 next = vec2(ramp(past.x, CELL_BLEND / variation_cell), ramp(past.y, CELL_BLEND / variation_cell));
	float salt = float(layer_of[terrain]) * 17.31;
	// The cell the pixel is in, and the ones across the nearer lines when it is within their band.
	ivec2 own = ivec2(past.x > 0.0 ? 1 : 0, past.y > 0.0 ? 1 : 0);
	vec2 own_share = vec2(own.x == 1 ? next.x : 1.0 - next.x, own.y == 1 ? next.y : 1.0 - next.y);
	vec4 result = terrain_sample(terrain, p + hash32(vec2(first + own) + salt), sides, dx, dy, detail, glow);
	if (own_share.x >= 1.0 && own_share.y >= 1.0) {
		return result;
	}

	ivec2 across = ivec2(1) - own;
	float top = own_share.x * own_share.y + result.a * height_relief;
	float h0 = top;
	vec4 t1 = vec4(0.0); vec4 d1 = FLAT_DETAIL; vec3 g1 = vec3(0.0); float h1 = -1.0;
	vec4 t2 = vec4(0.0); vec4 d2 = FLAT_DETAIL; vec3 g2 = vec3(0.0); float h2 = -1.0;
	vec4 t3 = vec4(0.0); vec4 d3 = FLAT_DETAIL; vec3 g3 = vec3(0.0); float h3 = -1.0;
	float s1 = (1.0 - own_share.x) * own_share.y;
	float s2 = own_share.x * (1.0 - own_share.y);
	float s3 = (1.0 - own_share.x) * (1.0 - own_share.y);
	if (s1 > 0.0) {
		t1 = terrain_sample(terrain, p + hash32(vec2(first + ivec2(across.x, own.y)) + salt), sides, dx, dy, d1, g1);
		h1 = s1 + t1.a * height_relief;
		top = max(top, h1);
	}
	if (s2 > 0.0) {
		t2 = terrain_sample(terrain, p + hash32(vec2(first + ivec2(own.x, across.y)) + salt), sides, dx, dy, d2, g2);
		h2 = s2 + t2.a * height_relief;
		top = max(top, h2);
	}
	if (s3 > 0.0) {
		t3 = terrain_sample(terrain, p + hash32(vec2(first + across) + salt), sides, dx, dy, d3, g3);
		h3 = s3 + t3.a * height_relief;
		top = max(top, h3);
	}

	float line = top - MATERIAL_DEPTH;
	vec4 w = max(vec4(h0, h1, h2, h3) - line, 0.0);
	float total = w.x + w.y + w.z + w.w;
	detail = (detail * w.x + d1 * w.y + d2 * w.z + d3 * w.w) / total;
	glow = (glow * w.x + g1 * w.y + g2 * w.z + g3 * w.w) / total;
	return (result * w.x + t1 * w.y + t2 * w.z + t3 * w.w) / total;
}

// TerrainType values from the terrain map (ADR-591).
const int DIRT = 1;
const int ROUGH = 2;
const int HIGHLANDS = 3;
const int FOREST_FLOOR = 4;
const int WASTELAND = 5;
const int SNOW = 6;
const int LAVA = 7;
const int SUBTERRANEAN = 8;
const int SAND = 9;
const int SWAMP = 10;
const int ROCK = 12;
const int BEACH = 13;
const int ICE = 14;
const int CURSED_LANDS = 16;
const int ROCKY_GROUND = 17;
const int TUNDRA = 18;
const int STONE_CIRCLES = 19;
const int COAL_MINE = 20;

// Distances to the closest two jittered centres. Their difference falls to zero at a plate edge.
vec2 patch_cells(vec2 p) {
	vec2 nearest = vec2(9.0);
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 k = vec2(float(i), float(j));
			vec2 v = k + 0.12 + 0.76 * textureLod(noise_field, (floor(p) + k + 0.5) / 256.0, 0.0).gb - fract(p);
			float d = dot(v, v);
			nearest = vec2(min(nearest.x, d), min(nearest.y, max(nearest.x, d)));
		}
	}
	return sqrt(nearest);
}

#include "cover_soil.gdshaderinc"
#include "landscape_regions.gdshaderinc"
#include "ground_deposit.gdshaderinc"

// Positions are in tiles, independent of texture shifts and camera zoom.
float ground_pattern(vec2 p, int id, float exposure) {
	// Two prevailing directions for wind and strata.
	vec2 a = vec2(0.86 * p.x + 0.51 * p.y, 0.86 * p.y - 0.51 * p.x);
	vec2 b = vec2(0.94 * p.x - 0.34 * p.y, 0.94 * p.y + 0.34 * p.x);
	vec2 warp = vec2(soft_noise(p * 0.49), soft_noise(p * 0.54 + 11.2)) - 0.5;
	float grain = value_noise(p * 4.3) - 0.5;
	float mottle = soft_noise(p * 1.5 + 3.4) - 0.5;
	float n = 0.5;
	if (id == SAND) {
		// dune crests
		float phase = 2.7 * b.y + 3.8 * soft_noise(b * vec2(0.31, 0.26)) + 0.55 * sin(b.x * 1.3);
		float dunes = 0.49 + 0.136 * sin(phase) + 0.045 * sin(phase * 2.0) + 0.15 * warp.x;
		float bands = 0.44 + 0.11 * sin(5.8 * b.y + warp.x * 5.1) + 0.33 * mottle;
		n = mix(bands, dunes, 0.28 + 0.72 * exposure);
	} else if (id == BEACH) {
		float h = soft_noise(vec2(p.x * 0.15, p.y * 1.26 + warp.x * 0.88));
		n = 0.51 + 0.85 * (h - 0.5) + 0.26 * mottle;
	} else if (id == DIRT) {
		n = 0.50 + 0.83 * (soft_noise((p + warp) * 0.84 + 7.3) - 0.5) + 0.28 * mottle;
	} else if (id == ROUGH) {
		vec2 c = patch_cells(p * 1.35 + warp * 1.12);
		n = 0.40 + 0.19 * (1.0 - smoothstep(0.10, 0.52, c.x)) + 0.46 * mottle + 0.44 * warp.x;
	} else if (id == WASTELAND) {
		vec2 c = patch_cells(p * 0.43 + warp * (0.25 + 0.31 * exposure));
		n = 0.54 - 0.18 * (1.0 - smoothstep(0.0, 0.14, c.y - c.x)) * smoothstep(-0.25, 0.16, mottle + 0.08) + 0.44 * warp.y + 0.16 * mottle;
	} else if (id == HIGHLANDS) {
		n = 0.49 + 0.89 * (soft_noise(a * vec2(0.18, 0.85) + warp * 0.6) - 0.5) + 0.24 * mottle;
	} else if (id == FOREST_FLOOR) {
		vec2 c = patch_cells(p * 0.98 + warp * 0.88);
		n = 0.44 + 0.21 * (1.0 - smoothstep(0.07, 0.46, c.x)) + 0.56 * warp.y + (0.14 + 0.31 * exposure) * mottle;
	} else if (id == SWAMP) {
		float h = soft_noise((p + 1.4 * warp) * 0.45 + 17.0);
		n = 0.34 + 0.26 * smoothstep(0.025, 0.20 - 0.11 * exposure, abs(h - 0.5)) + 0.21 * mottle;
	} else if (id == TUNDRA) {
		n = 0.5 + 0.87 * (soft_noise(b * vec2(1.2, 0.48) + warp * 0.95) - 0.5) + 0.32 * warp.x;
	} else if (id == SNOW) {
		float drift = soft_noise(a * vec2(0.14, 1.22) + warp * 0.48 + 4.8);
		n = mix(0.53 + 0.42 * warp.x, drift, 0.38 + 0.58 * exposure) + 0.12 * mottle;
	} else if (id == ICE) {
		vec2 c = patch_cells(b * 0.58 + warp * 0.24);
		n = 0.46 + 0.22 * (1.0 - smoothstep(0.01, 0.095, c.y - c.x)) + 0.62 * warp.x;
	} else if (id == STONE_CIRCLES) {
		vec2 c = patch_cells(p * 0.62 + warp * 0.39);
		n = 0.55 - 0.21 * (1.0 - smoothstep(0.01, 0.12, abs(c.x - 0.33))) + 0.33 * mottle + 0.24 * warp.y;
	} else if (id == ROCKY_GROUND) {
		vec2 c = patch_cells(a * vec2(0.52, 1.02) + warp * 0.13);
		n = 0.39 + 0.24 * smoothstep(0.0, 0.29, c.y - c.x) + 0.38 * mottle;
	} else if (id == ROCK) {
		n = 0.50 + 0.84 * (soft_noise(b * vec2(1.78, 0.23) + warp * 0.39) - 0.5) + 0.28 * mottle;
	} else if (id == SUBTERRANEAN) {
		n = 0.51 + 0.13 * sin(21.0 * soft_noise(p * 0.34 + warp * 0.6)) + 0.21 * mottle;
	} else if (id == CURSED_LANDS) {
		float h = soft_noise(p * 0.54 + 1.12 * warp);
		n = 0.55 - 0.23 * (1.0 - smoothstep(0.0, 0.053, abs(h - 0.46))) * smoothstep(-0.36, 0.08, warp.y) + 0.37 * mottle;
	} else if (id == COAL_MINE) {
		n = 0.5 + 0.98 * (soft_noise(a * vec2(0.22, 2.4) + warp * 0.8) - 0.5) + 0.29 * warp.y;
	} else if (id == LAVA) {
		vec2 c = patch_cells(p * 0.72 + warp * 0.77);
		n = 0.41 + 0.23 * smoothstep(0.09, 0.49, c.x) + 0.23 * mottle;
	}
	return smoothstep(0.33, 0.66, n + 0.09 * grain);
}

// Tint each contributing ground before the height blend so patches follow the material at borders.
vec3 patch_tint(int terrain, float t, vec3 slope) {
	if (cheap_ground) { return vec3(1.0); }
	int palette = patch_palette[terrain];
	if (palette == 0) {
		return vec3(1.0);
	}
	if (palette == 1) {
		// Exposed flanks carry denser, bluer snow. Powder stays bright on the shoulders.
		float flank = 1.0 - smoothstep(0.84, 0.99, slope.y);
		return mix(vec3(0.60, 0.72, 0.87), vec3(1.25, 1.19, 1.12), t)
			* mix(vec3(1.09, 1.08, 1.06), vec3(0.79, 0.90, 1.0), flank);
	}
	if (palette == 2) {
		if (terrain == SWAMP) {
			// Peat in the drainage channels, cool moss at the margins and olive on the hummocks.
			vec3 moss = mix(vec3(1.40, 0.59, 0.47), vec3(0.74, 1.04, 1.17), smoothstep(0.06, 0.52, t));
			return mix(moss, vec3(1.79, 1.52, 1.06), smoothstep(0.48, 0.96, t));
		}
		return mix(vec3(0.40, 0.61, 0.76), vec3(1.53, 1.30, 1.04), t);
	}
	if (palette == 3 || palette == 4) {
		vec3 tone = mix(vec3(0.72, 0.60, 0.52), vec3(1.27, 1.30, 1.33), t);
		// Desert sand keeps the beach highlights and only 40% of its darkening.
		if (palette == 4) {
			float wind = dot(slope.xz, vec2(-0.58, -0.81));
			float crest = smoothstep(0.035, 0.26, wind);
			tone += 0.60 * max(vec3(1.0) - tone, vec3(0.0));
			tone *= 1.0 + vec3(0.13, 0.18, 0.24) * crest;
		}
		return tone;
	}
	return mix(vec3(0.56, 0.61, 0.70), vec3(1.38, 1.30, 1.18), t);
}

// Only low banks need these reads. The weight reaches zero before a neighbour leaves the search.
float shore_proximity(vec2 at) {
	ivec2 center = ivec2(floor(at + 0.5));
	ivec2 sample_at = clamp(center, ivec2(0), ivec2(map_size) - 1);
	ivec3 rows = ivec3(texelFetch(terrain_map, sample_at, 0).gba * 255.0 + 0.5) >> ivec3(5);
	// Beyond an edge all three neighbours clamp to the same tile. Only
	// the centre of those three can be nearest along that axis.
	if (sample_at.x != center.x) { rows &= ivec3(2); }
	if (sample_at.y != center.y) { rows = ivec3(0, rows.y, 0); }
	if (all(equal(rows, ivec3(0)))) { return 0.0; }
	float nearest_sq = 2.25;
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			ivec2 tile = center + ivec2(i, j);
			if ((rows[j + 1] & (1 << (i + 1))) != 0) {
				vec2 offset = at - vec2(tile);
				nearest_sq = min(nearest_sq, dot(offset, offset));
			}
		}
	}
	return 1.0 - smoothstep(0.81, 2.25, nearest_sq);
}

void ground_surface(vec2 coast_uv, vec2 cap_uv, out vec3 bent, out vec3 albedo, out vec3 emitted,
		out float specular, out float roughness, out float occlusion) {
	vec3 p = local_position * uv_scale;
	vec3 dx = dFdx(p);
	vec3 dy = dFdy(p);
	vec2 at = local_position.xz / tile_size;
	vec2 pixel = fwidth(at + 0.5);

	// Keep depth for the fog pass. Only the wholly hidden neighbourhood in the fading
	// mask is opaque in every fog style (ADR-530). Mixed and remembered land still shade.
	vec2 reach_uv = (clamp(at, vec2(0.0), map_size - 1.0) + 1.5) / (map_size + 2.0);
	if (int(round(textureLod(fog_reach, reach_uv, 0.0).r * 3.0)) == 1) {
		bent = local_normal;
		albedo = vec3(0.0);
		emitted = vec3(0.0);
		specular = 0.0;
		roughness = 1.0;
		occlusion = 1.0;
		return;
	}

	// Tiles are centred on whole numbers. The terrain is read at a place pushed about by noise: broad bends plus a little fine wobble.
	vec2 bend = vec2(soft_noise(at * 0.8), soft_noise(at * 0.8 + vec2(37.2, 17.9))) - 0.5;
	vec2 wobble = noise_pair(at * 3.3 + 5.5) - 0.5;
	vec2 flecks = noise_pair(at * 10.0) - 0.5;
	vec2 read_at = at + (bend * 2.2 + wobble * 1.24 + flecks * 0.64) * edge_noise;
	vec2 cell = read_at / variation_cell + vec2(0.37, 0.61); // the cells' borders off the tile edges

	// A border's band is narrower than half a tile, so only the nearest tile and the ones across its nearer edges (2 × 2) have a share.
	// Along each axis the nearest tile's share is the part of the band round the pixel (d from its centre, -0.5 to 0.5) that lies on it,
	// the rest the neighbour's: the shares add up to 1 and fall to 0 as a tile leaves the four, so no seam shows anywhere.
	ivec2 nearest = ivec2(floor(read_at + 0.5));
	vec2 d = read_at - vec2(nearest);
	ivec2 toward = ivec2(d.x < 0.0 ? -1 : 1, d.y < 0.0 ? -1 : 1);
	ivec4 terrains = terrain_block(nearest, toward);
	bool water_here = terrains.x == water_terrains.x || terrains.x == water_terrains.y;
	// A uniform neighbourhood has exactly one contributor. Summing four
	// rounded weights can otherwise send an interior pixel through the blend.
	vec4 influence = vec4(1.0, 0.0, 0.0, 0.0);
	if (any(notEqual(terrains, terrains.xxxx))) {
		vec2 own = vec2(ramp(d.x + 0.5, blend_width) - ramp(d.x - 0.5, blend_width), ramp(d.y + 0.5, blend_width) - ramp(d.y - 0.5, blend_width));
		vec2 other = 1.0 - own;

		// Each terrain's influence: the four tiles' shares, the same terrain on several tiles added up in its first slot.
		influence = vec4(own.x * own.y, other.x * own.y, own.x * other.y, other.x * other.y);
		if (terrains.y == terrains.x) { influence.x += influence.y; influence.y = 0.0; }
		if (terrains.z == terrains.x) { influence.x += influence.z; influence.z = 0.0; }
		else if (terrains.z == terrains.y && influence.y > 0.0) { influence.y += influence.z; influence.z = 0.0; }
		if (terrains.w == terrains.x) { influence.x += influence.w; influence.w = 0.0; }
		else if (terrains.w == terrains.y && influence.y > 0.0) { influence.y += influence.w; influence.w = 0.0; }
		else if (terrains.w == terrains.z && influence.z > 0.0) { influence.z += influence.w; influence.w = 0.0; }
		// At the waterline: above it the land's terrains, under it the water's bed, where both are among the four (ADR-478).
		bvec4 water = bvec4(
			water_here, terrains.y == water_terrains.x || terrains.y == water_terrains.y,
			terrains.z == water_terrains.x || terrains.z == water_terrains.y, terrains.w == water_terrains.x || terrains.w == water_terrains.y);
		vec4 wet_share = vec4(water);
		float wet = dot(influence, wet_share);
		float dry = dot(influence, 1.0 - wet_share);
		if (wet > 0.0 && dry > 0.0) {
			float above = smoothstep(sea_y - shore_band, sea_y + shore_band, local_position.y);
			influence *= mix(vec4(above), vec4(1.0 - above), wet_share);
		}
	}
	float strongest = max(max(influence.x, influence.y), max(influence.z, influence.w));

	// Sides only where the ground is steep: gentle slopes keep the plain top-down picture.
	vec3 up_normal = normalize(local_normal);
	// UV carries the water share and the height of the dry lip. Follow that
	// continuous contour across the coarse triangles of a cliff coast (ADR-622).
	// A negative lip marks the separate stone shelves projecting from the wall.
	bool shelf = coast_uv.y < -0.5;
	float coast = smoothstep(0.10, 0.38, coast_uv.y) * smoothstep(0.11, 0.25, coast_uv.x);
	float erosion = bend.y * 0.067 + wobble.y * 0.051 + flecks.x * 0.032;
	float drop = 1.0 - clamp((local_position.y - sea_y) / max(coast_uv.y, 0.13), 0.0, 1.0);
	float rim = smoothstep(0.22, 0.45, 0.92 * coast_uv.x + drop * 0.08 + erosion);
	if (coast > 0.0) {
		vec3 wall = normalize(vec3(up_normal.x, 0.13, up_normal.z));
		vec3 bank = mix(vec3(0.0, 1.0, 0.0), wall, smoothstep(0.14, 0.95, rim));
		up_normal = normalize(mix(up_normal, bank, coast * 0.88));
	}
	vec3 sides = pow(max(abs(up_normal) - 0.45, 0.0), vec3(2.0));
	sides /= sides.x + sides.y + sides.z;

	// Height-based blend: a terrain stands at its influence plus its ground's height there; the ones within blend_depth of the highest show,
	// each by how far it rises above that line. The strongest terrain stands at least at its influence, so one that cannot rise to within
	// blend_depth of that even at its highest is not read at all: well inside a terrain that is every other one.
	float reach = height_relief + blend_depth;
	vec3 color = vec3(0.0);
	vec4 detail = FLAT_DETAIL;
	vec3 glow = vec3(0.0);
	float ground_height = 0.0;
	float grass = float(terrains.x == grass_id);
	float woodland = float(terrains.x == FOREST_FLOOR);
	float soil = float(terrains.x != ICE);
	// Most pixels need one pattern. Only evaluate additional patterns inside the blend band.
	vec2 edge = at + 0.5;
	vec4 air = has_air ? textureLod(air_map, edge / map_size, 1.3) : vec4(0.0);
	float exposure = cheap_ground ? 0.5 : land_exposure(at, up_normal, local_position.y - sea_y, air.a, bend);
	vec4 patch_t = vec4(0.5);
	int count = cheap_ground ? 0 : (influence.x >= 1.0 ? 1 : 4);
	for (int i = 0; i < count; i++) {
		if (influence[i] > 0.0 && influence[i] + reach > strongest && patch_palette[terrains[i]] != 0) {
			patch_t[i] = ground_pattern(at, terrains[i], exposure);
		}
	}
	if (influence.x >= 1.0) {
		// Well inside a tile of one terrain (most pixels): that terrain alone.
		vec4 texel = varied_sample(terrains.x, p, cell, sides, dx, dy, detail, glow);
		color = texel.rgb * patch_tint(terrains.x, patch_t.x, up_normal) * regional_tint(terrains.x, exposure, patch_t.x);
		ground_height = texel.a * height_relief;
	} else {
		vec4 c0 = vec4(0.0); vec4 c1 = vec4(0.0); vec4 c2 = vec4(0.0); vec4 c3 = vec4(0.0);
		vec4 d0 = FLAT_DETAIL; vec4 d1 = FLAT_DETAIL; vec4 d2 = FLAT_DETAIL; vec4 d3 = FLAT_DETAIL;
		vec3 g0 = vec3(0.0); vec3 g1 = vec3(0.0); vec3 g2 = vec3(0.0); vec3 g3 = vec3(0.0);
		vec4 heights = vec4(-1.0);
		if (influence.x > 0.0 && influence.x + reach > strongest) {
			c0 = varied_sample(terrains.x, p, cell, sides, dx, dy, d0, g0);
			c0.rgb *= patch_tint(terrains.x, patch_t.x, up_normal) * regional_tint(terrains.x, exposure, patch_t.x);
			heights.x = influence.x + c0.a * height_relief;
		}
		if (influence.y > 0.0 && influence.y + reach > strongest) {
			c1 = varied_sample(terrains.y, p, cell, sides, dx, dy, d1, g1);
			c1.rgb *= patch_tint(terrains.y, patch_t.y, up_normal) * regional_tint(terrains.y, exposure, patch_t.y);
			heights.y = influence.y + c1.a * height_relief;
		}
		if (influence.z > 0.0 && influence.z + reach > strongest) {
			c2 = varied_sample(terrains.z, p, cell, sides, dx, dy, d2, g2);
			c2.rgb *= patch_tint(terrains.z, patch_t.z, up_normal) * regional_tint(terrains.z, exposure, patch_t.z);
			heights.z = influence.z + c2.a * height_relief;
		}
		if (influence.w > 0.0 && influence.w + reach > strongest) {
			c3 = varied_sample(terrains.w, p, cell, sides, dx, dy, d3, g3);
			c3.rgb *= patch_tint(terrains.w, patch_t.w, up_normal) * regional_tint(terrains.w, exposure, patch_t.w);
			heights.w = influence.w + c3.a * height_relief;
		}
		float top = max(max(max(heights.x, heights.y), max(heights.z, heights.w)), 0.0);
		vec4 share = max(heights - (top - blend_depth), 0.0);
		float total = share.x + share.y + share.z + share.w;
		color = (c0.rgb * share.x + c1.rgb * share.y + c2.rgb * share.z + c3.rgb * share.w) / total;
		detail = (d0 * share.x + d1 * share.y + d2 * share.z + d3 * share.w) / total;
		glow = (g0 * share.x + g1 * share.y + g2 * share.z + g3 * share.w) / total;
		ground_height = dot(heights - influence, share) / total;
		grass = dot(vec4(equal(terrains, ivec4(grass_id))), share) / total;
		woodland = dot(vec4(equal(terrains, ivec4(FOREST_FLOOR))), share) / total;
		soil = dot(vec4(notEqual(terrains, ivec4(ICE))), share) / total;
	}

	// The normal map read from above: its X along the map's x, its Y (up the picture) along -z.
	vec2 bend_xy = (detail.xy * 2.0 - 1.0) * normal_strength;
	vec3 light_bend = vec3(bend_xy.x, 0.0, -bend_xy.y);

	// Cliffs (ADR-478): past cliff_start the cliff picture rises through the ground's by height, all cliff by cliff_full.
	float steep = 1.0 - smoothstep(cliff_full - 0.08, cliff_start + 0.05, up_normal.y - erosion);
	steep = shelf ? 1.0 : mix(steep, rim, coast);
	if (steep > 0.0 && cliff_layer > 0) {
		vec3 faces = pow(abs(up_normal), vec3(4.0));
		faces /= faces.x + faces.y + faces.z;
		float cl = float(cliff_layer - 1);
		// The sides are read upright: the picture's v runs down it, so against the height (its top at the cliff's top, its green up).
		float bedding = -p.y + uv_scale * (0.17 * bend.x + 0.08 * wobble.y + 0.03 * flecks.y);
		vec2 side_x = vec2(p.z, bedding);
		vec2 side_z = vec2(p.x, bedding);
		vec2 dx_x = vec2(dx.z, -dx.y);
		vec2 dy_x = vec2(dy.z, -dy.y);
		vec2 dx_z = vec2(dx.x, -dx.y);
		vec2 dy_z = vec2(dy.x, -dy.y);
		vec4 rock = faces.y * textureGrad(albedo_layers, vec3(p.xz, cl), dx.xz, dy.xz)
			+ faces.x * textureGrad(albedo_layers, vec3(side_x, cl), dx_x, dy_x)
			+ faces.z * textureGrad(albedo_layers, vec3(side_z, cl), dx_z, dy_z);
		vec4 rock_detail = FLAT_DETAIL;
		vec3 rock_bend = vec3(0.0);
		if (cliff_detail > 0) {
			float cd = float(cliff_detail - 1);
			vec4 top_d = textureGrad(detail_layers, vec3(p.xz, cd), dx.xz, dy.xz);
			vec4 x_d = textureGrad(detail_layers, vec3(side_x, cd), dx_x, dy_x);
			vec4 z_d = textureGrad(detail_layers, vec3(side_z, cd), dx_z, dy_z);
			rock_detail = faces.y * top_d + faces.x * x_d + faces.z * z_d;
			// Each side's normal map bent in that side's plane: x faces across z and up, z faces across x and up.
			vec2 b_top = (top_d.xy * 2.0 - 1.0) * normal_strength;
			vec2 b_x = (x_d.xy * 2.0 - 1.0) * normal_strength;
			vec2 b_z = (z_d.xy * 2.0 - 1.0) * normal_strength;
			rock_bend = faces.y * vec3(b_top.x, 0.0, -b_top.y) + faces.x * vec3(0.0, b_x.y, b_x.x) + faces.z * vec3(b_z.x, b_z.y, 0.0);
		}
		// Inclined beds continue round corners. Break the seams with the same erosion as the
		// terrain borders and fade the thin lines as the camera pulls back.
		float bed = (local_position.y - sea_y) / tile_size + dot(at, vec2(0.074, -0.052))
			+ bend.x * 0.21 + wobble.y * 0.051 + flecks.x * 0.025;
		float seam = sin(bed * 18.0 + 1.35 * sin(bed * 6.4));
		float close = 1.0 - smoothstep(0.035, 0.14, max(abs(dx.y), abs(dy.y)) / uv_scale);
		float strata = 0.10 * sin(bed * 7.0) - 0.21 * smoothstep(0.57, 0.97, seam);
		// Split the beds along uneven, inclined joints. Their recessed sides stay
		// dark and the exposed facets catch the actual sun from either direction.
		vec2 fault_at = at * 2.45 + vec2(0.58, -0.37) * bed + 0.25 * wobble;
		float fault = value_noise(fault_at) - 0.51;
		float crack = 1.0 - smoothstep(0.012, 0.092, abs(fault));
		float split = smoothstep(-0.035, 0.045, fault) - 0.5;
		float stone = shelf ? 0.69 + 0.64 * coast_uv.x : 1.0;
		float wet_foot = 1.0 - smoothstep(0.03, 0.30, (local_position.y - sea_y) / tile_size + erosion);
		rock.rgb *= stone * (1.0 - cliff_shade * steep) * (1.0 - 0.43 * wet_foot);
		rock.rgb *= 1.0 + close * (strata + 0.28 * split - 0.47 * crack + 0.20 * wobble.x);
		// Blend the lithology across tile borders, including detached shelves.
		float sandstone = dot(influence, vec4(equal(terrains, ivec4(SAND))));
		float beds = sandstone + dot(influence, vec4(equal(terrains, ivec4(ROUGH))) + vec4(equal(terrains, ivec4(WASTELAND))));
		float basalt = dot(influence, vec4(equal(terrains, ivec4(LAVA))) + vec4(equal(terrains, ivec4(SUBTERRANEAN))));
		float glacier = dot(influence, vec4(equal(terrains, ivec4(ICE))) + 0.64 * vec4(equal(terrains, ivec4(SNOW))));
		float fold = sin(10.0 * bed + 1.8 * bend.y + wobble.x);
		float vein = smoothstep(0.62, 1.0, fold);
		rock.rgb *= 1.0 + sandstone * vec3(0.22, -0.035, -0.18) + basalt * vec3(-0.18, -0.15, -0.105);
		rock.rgb *= 1.0 + close * (beds * (0.12 * fold - 0.11 * vein) + basalt * (0.21 * split - 0.16 * crack - strata * 0.6));
		rock.rgb = mix(rock.rgb, vec3(0.37, 0.66, 0.83), glacier * (0.11 + close * (0.21 * vein + 0.13 * crack)));
		rock_bend.y += close * (0.16 * beds * fold + 0.13 * basalt * split - 0.11 * glacier * vein);
		float ledge = smoothstep(0.58, 0.96, up_normal.y) * smoothstep(0.0, 0.24, local_position.y - sea_y);
		float moss = smoothstep(0.46, 0.75, bend.x + wobble.y * 0.48 + 0.45);
		rock.rgb *= mix(vec3(1.0), vec3(0.72, 1.07, 0.55), grass * moss * ledge);
		rock_bend += close * (vec3(-up_normal.z, 0.0, up_normal.x) * (0.32 * split + 0.22 * wobble.x)
			+ vec3(0.0, 0.14 * seam, 0.0));
		float ground_stands = (1.0 - steep) + ground_height;
		float rock_stands = steep + rock.a * height_relief;
		float cliff_line = max(ground_stands, rock_stands) - mix(MATERIAL_DEPTH, 0.47, coast);
		float ground_share = max(ground_stands - cliff_line, 0.0);
		float rock_share = max(rock_stands - cliff_line, 0.0);
		float shares = ground_share + rock_share;
		color = (color * ground_share + rock.rgb * rock_share) / shares;
		detail = (detail * ground_share + rock_detail * rock_share) / shares;
		glow *= ground_share / shares;
		grass *= ground_share / shares;
		woodland *= ground_share / shares;
		soil *= ground_share / shares;
		light_bend = (light_bend * ground_share + rock_bend * rock_share) / shares;
	}

	// Broad patches a little lighter and darker, so a wide plain of one texture does not read as a tiled picture; faint, so the pictures'
	// own colours stay (the textures carry their own even variation, ADR-458).
	color *= 1.0 + patch_strength * (exposure - 0.5);

	// Leaf litter gathers in drifts. Moss shows through the lower, cooler gaps
	// with a ragged edge that follows the height of the actual leaves.
	if (!cheap_ground && woodland > 0.0) {
		float cover_depth = 0.55 * bend.y + 0.40 * wobble.x + 0.23 * flecks.y + 0.38 * (0.5 - ground_height);
		float moss = smoothstep(0.02, 0.29, cover_depth + 0.22 * (0.5 - exposure)) * woodland;
		vec3 bed = textureGrad(albedo_layers, vec3(p.xz * 0.74, float(layer_of[grass_id] - 1)), dx.xz * 0.74, dy.xz * 0.74).rgb;
		color = mix(color, bed * vec3(1.43, 0.45, 0.68), moss * 0.69);
	}
	// Break the uniform turf with exposed loam between the blade patches. The
	// same swathes as GroundCover.Grass continue into the distance. Keep the
	// meadow dominant even without geometry and leave road and yard masks on top.
	if (!cheap_ground && grass > 0.0) {
		float sweep = grass_noise(vec2(dot(at, vec2(0.63, 0.26)), dot(at, vec2(-0.35, 0.96))) + vec2(11.37, 7.19));
		float clump = grass_noise(vec2(dot(at, vec2(1.72, -0.93)), dot(at, vec2(0.51, 2.32))) + vec2(17.2, 15.7));
		float growth = 1.55 * sweep + 1.02 * clump - 0.90;
		float gaps = 1.0 - smoothstep(-0.49, 0.04, growth + 0.56 * flecks.y + 0.67 * (ground_height - 0.5) - 0.32 * (exposure - 0.5));
		float roots = smoothstep(0.41, 1.16, growth + flecks.x * 0.41);
		color *= mix(vec3(1.0), vec3(0.62, 0.79, 0.74), grass * roots);
		if (gaps > 0.0) {
			vec3 earth = textureGrad(albedo_layers, vec3(p.xz * 1.67, float(layer_of[dirt_id] - 1)), dx.xz * 1.67, dy.xz * 1.67).rgb;
			color = mix(color, earth * vec3(1.03, 1.15, 0.73), gaps * grass * 0.43);
		}
	}
	// Follow the actual grass contribution through splat transitions, including patches under rock.
	if (!cheap_ground && grass > 0.0) {
		float heath = soft_noise(at * 0.52 + vec2(23.5, 17.1)) * 0.57
			+ value_noise(at * 1.72) * 0.28 + value_noise(at * 6.4) * 0.15;
		float meadow = smoothstep(0.026, 0.12, color.g - color.r * 0.77) * grass;
		vec3 palette = mix(vec3(0.36, 0.63, 0.98), vec3(1.65, 1.22, 0.82), smoothstep(0.33, 0.63, heath));
		color = mix(color, color * palette, meadow);
		// The tilted tips pick up a little more sunlight as the gust passes.
		if (wind_strength > 0.0) {
			float gust = gust_at(at + flecks * 0.28, TIME);
			float tips = meadow * smoothstep(0.27, 0.62, heath) * min(wind_strength, 1.0);
			color *= 1.0 + vec3(0.13, 0.092, 0.045) * tips * (gust - 0.35);
		}
	}

	float elevation = local_position.y - sea_y;
	if (!cheap_ground && elevation > -0.2 && elevation < 0.84 && up_normal.y > 0.35) {
		float beach = shore_proximity(at + bend * 0.44 + wobble * 0.22 + flecks * 0.08)
			* smoothstep(-0.2, 0.0, elevation) * smoothstep(0.35, 0.82, up_normal.y);
		if (beach > 0.0) {
			float bank = elevation + (value_noise(at * 4.2) - 0.5) * 0.18 + (value_noise(at * 16.0) - 0.5) * 0.1;
			float sand = (1.0 - smoothstep(0.28, 0.69, bank)) * beach;
			float soaked = (1.0 - smoothstep(0.09, 0.33, bank)) * beach;
			vec3 shingle = vec3(0.29, 0.217, 0.148) * (0.52 + detail.w *
				(0.6 * value_noise(at * 22.0) + 0.87 * value_noise(at * 69.0)));
			color = mix(color, shingle, sand * 0.78);
			color *= 1.0 - 0.65 * soaked;
		}
	}

	// Only on the map's own tiles, not on the ground that continues past its edge under the fog.
	float on_map = step(0.0, min(min(edge.x, edge.y), min(map_size.x - edge.x, map_size.y - edge.y)));

	if (!cheap_ground && has_cover && on_map > 0.0 && steep < 1.0 && elevation > -0.05 && !water_here) {
		float cover = (1.0 - steep) * smoothstep(-0.05, 0.03, elevation);
		cover_soil(color, detail, at, wobble, flecks, ground_height, terrains.x, influence.x, cover);
	}

	// Viewer-owned footprint marks (ADR-605). Keep the underlying snow, sand and rock visible through wear.
	// Clamp to texel centres inside each page, especially at the north and south borders.
	vec2 mark_uv = clamp(edge + wobble * 0.18 + flecks * 0.11, vec2(0.5), map_size - 0.5) / map_size;
	mark_uv.y *= 0.5;
	vec4 footprint = textureLod(object_ground, mark_uv, 0.0);
	vec2 site = textureLod(object_ground, mark_uv + vec2(0.0, 0.5), 0.0).rg;
	vec3 marks = footprint.rgb;
	vec2 tracks = has_tracks ? textureLod(yard_tracks, (edge + flecks * 0.065) / map_size, 0.0).rg : vec2(0.0);
	float track = tracks.r;
	if (dot(marks, vec3(1.0)) + track > 0.055 && elevation > 0.0 && on_map > 0.0) {
		float grain = value_noise(at * 28.0);
		float broken = (grain - 0.5) * 0.22 + flecks.x * 0.19;
		float yard = smoothstep(0.04, 0.48, marks.r + broken * min(1.0, marks.r * 5.0) + marks.r * wobble.x * 0.65);
		float roots = smoothstep(0.16, 0.81, marks.g + broken);
		float rubble = smoothstep(0.09, 0.63, marks.b + broken * min(1.0, marks.b * 5.0));
		vec3 soil = textureGrad(albedo_layers, vec3(p.xz * 2.4, float(layer_of[dirt_id] - 1)), dx.xz * 2.4, dy.xz * 2.4).rgb;
		soil = mix(soil, yard_material(terrains.x, soil, color, exposure), smoothstep(0.5, 0.93, influence.x) * max(yard, track));
		float pale = smoothstep(0.21, 0.52, color.b);
		float wear = max(yard, track) * (1.0 - steep);
		// Compacted fill seals hot fissures under a building and along its approach.
		glow *= 1.0 - smoothstep(0.06, 0.79, wear);
		vec3 dust = mix(soil * vec3(1.55, 1.34, 1.12) + vec3(0.076, 0.047, 0.025), color * 0.69, pale);
		color = mix(color, dust * (0.73 + grain * 0.55), wear * 0.87);
		// A broken, compacted strip, pale over loam and wind-scoured over snow.
		float tread = smoothstep(0.06, 0.93, track + broken * track);
		vec3 pressed = mix(soil * vec3(1.81, 1.47, 1.14) + vec3(0.105, 0.07, 0.04), color * 0.72, pale);
		color = mix(color, pressed * (0.8 + grain * 0.55), tread * (1.0 - steep));
		color = mix(color, mix(color * 0.56, soil, 0.30 * (1.0 - pale)), roots * 0.83);
		float chips = smoothstep(0.58, 0.81, grain);
		color = mix(color, mix(color * 0.64, vec3(0.33, 0.28, 0.21), chips * 0.67), rubble * 0.86);
		color *= 1.0 - 0.22 * smoothstep(0.68, 0.99, max(max(marks.r, marks.g), marks.b));
	}

	// Only visible scenery writes alpha. Preserve roads, tracks, steep faces and water.
	float ground_damp = 0.0;
	if (footprint.a > 0.04 && on_map > 0.0 && elevation > 0.0 && !water_here && steep < 1.0) {
		vec4 amounts = deposit_of[terrains.x] * influence.x + deposit_of[terrains.y] * influence.y
			+ deposit_of[terrains.z] * influence.z + deposit_of[terrains.w] * influence.w;
		float pattern = deposit_pattern(at);
		float patchiness = 0.33 * (pattern - 0.5) + 0.20 * flecks.y + 0.17 * wobble.x;
		float apron = smoothstep(0.04, 0.74, footprint.a + patchiness) * (1.0 - track) * (1.0 - steep);
		ground_damp = ground_deposit(color, amounts, pattern, up_normal.y, 0.0, 0.74 * apron);
	}

	// Dry land can be exactly at sea level. The second page belongs only to
	// remembered sites and loose objects, so the existing scenery and dwellings keep their yards.
	if (site.r + site.g + tracks.g > 0.035 && on_map > 0.0 && !water_here && steep < 1.0) {
		vec4 amounts = deposit_of[terrains.x] * influence.x + deposit_of[terrains.y] * influence.y
			+ deposit_of[terrains.z] * influence.z + deposit_of[terrains.w] * influence.w;
		float grain = value_noise(at * 27.0);
		float patch = site_pattern(at, 0.0);
		float landing = smoothstep(0.055, 0.89, site.r * (0.73 + patch * 0.52));
		float loose = smoothstep(0.31, 0.88, site.g + (patch - 0.5) * 0.26);
		float apron = max(landing, 0.55 * loose) * (1.0 - steep) * (1.0 - track);
		vec3 mud = textureGrad(albedo_layers, vec3(p.xz * 2.4, float(layer_of[dirt_id] - 1)), dx.xz * 2.4, dy.xz * 2.4).rgb;
		color = mix(color, color * 0.37 + mud * 0.49, apron * (1.0 - 0.6 * amounts.w));
		ground_damp = max(ground_damp, ground_deposit(color, amounts, patch, up_normal.y, 0.0, apron));
		float tread = smoothstep(0.05, 0.99, tracks.g * (0.42 + 0.74 * patch + 0.45 * grain)) * (1.0 - steep);
		vec3 worn = (mud * vec3(1.25, 1.14, 0.89) + vec3(0.088, 0.058, 0.033)) * (0.62 + 0.62 * grain + 0.22 * patch);
		worn = mix(worn, vec3(0.36, 0.41, 0.44) * (0.64 + 0.58 * grain), amounts.w * 0.82);
		worn = mix(worn, vec3(0.257, 0.137, 0.057) * (0.73 + 0.42 * grain), amounts.y * 0.59);
		color = mix(color, worn * (1.0 - 0.42 * amounts.z), tread * 0.82);
	}

	// A soft local response remains visible on both sides of a boundary while the eye adapts.
	if (has_air) {
		color *= air.rgb * (255.0 / 200.0);
		// Damp soil darkens first in the low parts of the texture. Keep the pattern
		// anchored to the ground as the camera and sun move.
		float hollows = smoothstep(0.21, 0.75, 1.0 - ground_height + 0.31 * bend.x + 0.17 * flecks.y);
		color *= 1.0 - air.a * soil * (0.03 + 0.17 * hollows);
		glow *= 1.0 + max(0.0, air.r - air.b) * 2.0;
	}

	if (ghost > 0.0) {
		ivec2 tile = clamp(ivec2(floor(edge)), ivec2(0), ivec2(map_size) - 1);
		int other = clamp(int(texelFetch(ghost_map, tile, 0).r * 255.0 + 0.5), 0, MAX_TERRAINS - 1);
		color = mix(color, ghost_color_of[other].rgb, ghost * on_map);
	}

	if (grid > 0.0) {
		vec2 distance_to = abs(fract(edge + 0.5) - 0.5);
		vec2 lines = 1.0 - smoothstep(pixel * 0.5, pixel * 1.5, distance_to);
		// Zoomed far out the lines would fill the tiles: they fade away instead.
		float grid_line = max(lines.x, lines.y) * (1.0 - smoothstep(0.12, 0.35, max(pixel.x, pixel.y)));
		color = mix(color, grid_color.rgb, grid_line * grid_color.a * grid * on_map);
	}

	// Only the map-edge cap carries UV2 (ADR-630). Let the higher rock break
	// through first, with snow and soil lingering in the gaps. Match the top
	// projection and fissures of the wall at the crest.
	float exposed = 0.0;
	const float rim_width = 0.67;
	if (cap_uv.y > 0.0 && cap_uv.x < rim_width) {
		vec3 gx = dx / uv_scale;
		vec3 gy = dy / uv_scale;
		vec4 stone = textureGrad(albedo_layers, vec3(local_position.xz * 0.19, float(cliff_layer - 1)), gx.xz * 0.19, gy.xz * 0.19);
		vec2 cracks = local_position.xz * 0.58 + local_position.y * 0.032;
		float fissure = textureGrad(albedo_layers, vec3(cracks, float(cliff_layer - 1)),
			gx.xz * 0.58 + gx.y * 0.032, gy.xz * 0.58 + gy.y * 0.032).r;
		float grain = smoothstep(0.038, 0.35, stone.r);
		float wear = 0.34 * bend.x + 0.24 * wobble.y + 0.16 * flecks.x + 0.34 * (stone.a - ground_height);
		float inland = cap_uv.x / rim_width;
		exposed = 1.0 - smoothstep(0.0, 0.94, inland - 4.0 * inland * (1.0 - inland) * wear);
		color = mix(color, cliff_basalt(grain, fissure, cap_uv.y, 0.0, 0.0, 1.0), exposed);
		light_bend = mix(light_bend, vec3(0.35 * (grain - 0.5), 0.68 * (fissure - 0.2), 0.0), exposed);
		glow *= 1.0 - exposed;
	}

	// The normal maps' bend added to the mesh's normal.
	bent = normalize(up_normal + light_bend);

	if (cloud_shadow > 0.0) {
		color *= 1.0 - cloud_shadow * clouds_at(local_position.xz);
	}

	albedo = color;
	emitted = glow * glow_energy;
	// Matte ground blends into the original ice and cliff finishes along their actual contours.
	specular = mix(0.5 * (1.0 - soil), 0.16, exposed);
	roughness = mix(mix(detail.z, max(detail.z, 0.84), soil), 0.89, exposed);
	roughness = mix(roughness, min(roughness, 0.4), ground_damp);
	specular = mix(specular, 0.34, ground_damp);
	if (has_air && on_map > 0.0) {
		vec2 weather = weather_at(at);
		float band = front(at, TIME);
		float wet = weather.r * max(band, 0.74 * front(at, TIME - 4.0));
		albedo *= 1.0 - 0.067 * wet;
		roughness = mix(roughness, 0.39, 0.57 * wet);
		specular = mix(specular, 0.37, wet * 0.5);
		if (weather.g > 0.01) {
			vec2 lee_uv = clamp(edge - vec2(0.39, 0.13) + wobble * 0.15, vec2(0.5), map_size - 0.5) / map_size;
			vec3 windward = textureLod(object_ground, lee_uv * vec2(1.0, 0.5), 0.0).rgb;
			float lee = max(max(windward.r, windward.g), windward.b);
			float powder = smoothstep(0.15, 0.74, lee + flecks.x * 0.28 + 0.15 * band);
			albedo = mix(albedo, vec3(0.76, 0.83, 0.89), 0.29 * powder * weather.g * (1.0 - track));
		}
	}
	// The map is lit mostly by the sun, so the occlusion darkens direct light as well, not only the (faint) ambient light.
	occlusion = mix(pow(detail.w, occlusion_power), 1.0, exposed);
}

void fragment() {
	vec3 bent;
	ground_surface(UV, UV2, bent, ALBEDO, EMISSION, SPECULAR, ROUGHNESS, AO);
	NORMAL = normalize((VIEW_MATRIX * (MODEL_MATRIX * vec4(bent, 0.0))).xyz);
	AO_LIGHT_AFFECT = occlusion_light_affect;
	if (!cheap_ground && map_bounce.w > 0.0) {
		apply_map_irradiance(local_position.xz, bent.y, ALBEDO, EMISSION, AO, AO_LIGHT_AFFECT);
	}
}
