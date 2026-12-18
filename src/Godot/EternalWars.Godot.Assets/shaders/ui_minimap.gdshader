// MinimapChart supplies only the viewer's chart. Both textures contain data, with no colour-space conversion.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D ground : filter_nearest, repeat_disable;
uniform sampler2D detail : filter_nearest, repeat_disable;

float grain(vec2 p) {
	vec3 a = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	a += dot(a, a.yzx + 33.33);
	return fract((a.x + a.y) * a.z) - 0.5;
}

// Keep ink on the chart as it moves. Break up long straight terrain boundaries without moving the path network.
float wash(vec2 p) {
	vec2 i = floor(p);
	vec2 f = smoothstep(vec2(0.0), vec2(1.0), fract(p));
	return mix(mix(grain(i), grain(i + vec2(1, 0)), f.x),
			mix(grain(i + vec2(0, 1)), grain(i + vec2(1, 1)), f.x), f.y);
}

// A field of two-tone woodcuts. Broader, irregular peaks on cliffs, tiered canopies over woods.
vec3 relief(vec3 base, vec2 p, bool trees, float pixel) {
	float scale = max(trees ? 1.24 : 1.68, pixel * 6.0);
	vec2 grid = p / scale;
	grid.x += 0.5 * mod(floor(grid.y), 2.0);
	float seed = grain(floor(grid));
	vec2 v = fract(grid) - vec2(0.5, 0.0);
	v.y += seed * 0.16;
	float half_width = v.y * (trees ? 0.49 : 0.64);
	if (trees) {
		half_width -= 0.10 * fract(v.y * 3.0);
	}
	float aa = 0.55 * pixel / scale;
	float silhouette = 1.0 - smoothstep(-aa, aa, max(abs(v.x) - half_width, v.y - 0.92));
	float crest = v.x + (trees ? 0.04 : 0.15) * v.y + 0.055 * sin(v.y * 14.0 + seed);
	vec3 light = trees ? vec3(0.38, 0.49, 0.27) : vec3(0.77, 0.69, 0.55);
	vec3 shadow = trees ? vec3(0.075, 0.20, 0.16) : vec3(0.15, 0.14, 0.16);
	vec3 ink = mix(light, shadow, smoothstep(-aa, aa, crest));
	return mix(base, ink * (1.0 + seed * 0.20), silhouette);
}

// Distance to the nearest half-link, in tiles. The masks have PathLinks' clockwise order from north.
float path_distance(vec2 v, int links) {
	float d = length(v);
	for (int i = 0; i < 8; i++) {
		if ((links & (1 << i)) != 0) {
			vec2 dir = vec2(sin(float(i) * 0.78539816), -cos(float(i) * 0.78539816));
			d = min(d, length(v - dir * max(0.0, dot(v, dir))));
		}
	}
	return d;
}

vec3 stroke(vec3 base, vec3 ink, float d, float radius, float pixel) {
	return mix(ink, base, smoothstep(radius - pixel * 0.55, radius + pixel * 0.55, d));
}

// A diagonal from the horizontal neighbour to the vertical neighbour has two shoulders
// outside its own pair of tiles. Carry the stroke across that shared corner.
int diagonal(ivec2 cell, vec2 v, ivec2 last) {
	int x = v.x > 0.0 ? 1 : -1;
	ivec2 side = cell + ivec2(x, 0);
	if (side.x < 0 || side.x > last.x || abs(v.x) + abs(v.y) < 0.35) {
		return 0;
	}
	ivec4 other = ivec4(round(texelFetch(detail, side, 0) * 255.0));
	int link = x > 0 ? (v.y > 0.0 ? 32 : 128) : (v.y > 0.0 ? 8 : 2);
	int road = (other.r & link) != 0 ? other.a & 15 : 0;
	int river = (other.g & link) != 0 ? other.a & 240 : 0;
	return road | river;
}

vec3 paths(vec3 base, vec2 v, ivec4 data, int corner, float pixel) {
	float across = (1.0 - abs(v.x) - abs(v.y)) * 0.70710678;
	int road = data.a & 15;
	int river = data.a >> 4;
	if (river != 0 || (corner >> 4) != 0) {
		float d = river == 0 ? across : path_distance(v, data.g);
		int kind = river == 0 ? corner >> 4 : river;
		vec3 water = vec3(0.34, 0.75, 0.86);
		if (kind == 2) { water = vec3(0.73, 0.91, 0.94); }
		if (kind == 3) { water = vec3(0.48, 0.67, 0.67); }
		if (kind == 4) { water = vec3(1.0, 0.44, 0.14); }
		float width = clamp(pixel * 0.93, 0.095, 0.34);
		base = stroke(base, vec3(0.10, 0.18, 0.23), d, width + pixel * 0.9, pixel);
		base = stroke(base, water, d, width, pixel);
	}
	if (road != 0 || (corner & 15) != 0) {
		float d = road == 0 ? across : path_distance(v, data.r);
		int kind = road == 0 ? corner & 15 : road;
		vec3 track = kind == 1 ? vec3(0.87, 0.69, 0.42) : vec3(0.96, 0.84, 0.65);
		float width = clamp(pixel * 0.74, 0.075, 0.32);
		// The road crosses on top of the river. Give the deck rails, and planks where there is room.
		bool bridge = river != 0 && data.r != 0 && (data.r & data.g) == 0;
		if (bridge) {
			width += 0.09;
			track = vec3(1.0, 0.76, 0.43);
			float along = sqrt(max(0.0, dot(v, v) - d * d));
			track *= 1.0 - smoothstep(7.0, 12.0, 1.0 / pixel) * 0.36 * smoothstep(0.0, 0.8, cos(along * 32.0));
		}
		base = stroke(base, vec3(0.19, 0.12, 0.08), d, width + pixel * (bridge ? 1.3 : 0.85), pixel);
		base = stroke(base, track, d, width, pixel);
	}
	return base;
}

// Gather four tile centres and interpolate the land, coast and fog fields separately. Unknown tiles
// contribute no colour or features to the known side of the border.
vec3 chart(vec2 p, ivec2 last, float pixel) {
	float paper = wash(p * 0.68);
	float speck = grain(floor(p * 14.0));
	vec3 dark = vec3(0.060, 0.075, 0.104) + 0.035 * paper + 0.018 * speck;
	ivec2 cell = min(ivec2(p), last);
	if (texelFetch(ground, cell, 0).a == 0.0) {
		return dark;
	}

	vec2 q = p - 0.5 + 0.22 * vec2(paper, wash(p.yx * 0.91));
	vec2 t = mix(fract(q), smoothstep(vec2(0.03), vec2(0.97), fract(q)), 0.35);
	vec3 land = vec3(0.0);
	vec3 sea = vec3(0.0);
	float water = 0.0;
	float woods = 0.0;
	float rock = 0.0;
	float explored = 0.0;
	float remembered = 0.0;
	for (int n = 0; n < 4; n++) {
		ivec2 off = ivec2(n & 1, n >> 1);
		ivec2 at = clamp(ivec2(floor(q)) + off, ivec2(0), last);
		vec4 sample_ground = texelFetch(ground, at, 0);
		if (sample_ground.a > 0.0) {
			int motif = int(round(texelFetch(detail, at, 0).b * 255.0));
			float w = (off.x == 0 ? 1.0 - t.x : t.x) * (off.y == 0 ? 1.0 - t.y : t.y);
			explored += w;
			remembered += sample_ground.a < 0.75 ? w : 0.0;
			if (motif == 1) {
				water += w;
				sea += w * sample_ground.rgb;
			} else {
				land += w * sample_ground.rgb;
				rock += motif == 2 ? w : 0.0;
				woods += motif == 3 ? w : 0.0;
			}
		}
	}
	land /= max(0.001, explored - water);
	sea /= max(0.001, water);
	water /= max(0.001, explored);
	float coast = smoothstep(0.34, 0.64, water);
	vec3 ink = mix(land, sea, coast);
	if (water > 0.0 && water < 1.0) {
		ink = mix(ink, vec3(0.35, 0.68, 0.70), smoothstep(0.41, 0.66, water) * (1.0 - smoothstep(0.7, 1.0, water)) * 0.7);
		ink = mix(ink, vec3(0.97, 0.86, 0.65), 0.86 * (1.0 - smoothstep(0.01, 0.23, abs(water - 0.49))));
	}
	float print_weight = smoothstep(0.20, 0.65, max(rock, woods)) * (1.0 - smoothstep(0.31, 0.65, pixel));
	if (print_weight > 0.0) {
		ink = mix(ink, relief(ink, p, woods > rock, pixel), print_weight);
	}
	ink += 0.072 * paper + 0.041 * speck;
	ivec4 data = ivec4(round(texelFetch(detail, cell, 0) * 255.0));
	vec2 v = fract(p) - 0.5;
	ink = paths(ink, v, data, diagonal(cell, v, last), pixel);
	vec3 faded = vec3(dot(ink, vec3(0.25, 0.60, 0.15))) * vec3(0.72, 0.76, 0.83);
	ink = mix(ink, mix(faded, ink, 0.20), smoothstep(0.27, 0.73, remembered / max(explored, 0.001)));
	return mix(dark, ink, smoothstep(0.36, 0.78, explored));
}

void fragment() {
	ivec2 dims = textureSize(ground, 0);
	vec2 p = UV * vec2(dims);
	float pixel = max(0.001, fwidth(p.x));
	COLOR = vec4(chart(p, dims - ivec2(1), pixel), 1.0);
}
