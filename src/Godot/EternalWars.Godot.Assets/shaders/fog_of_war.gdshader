// Fog of war over the adventure map (ADR-176): a full-screen pass drawn after the opaque scene.
//
// Each pixel finds where it is on the map from the depth buffer and reads the fog mask there (one texel a tile, faded by FogView), so a tall
// object at the edge shows the part that stands on explored ground and the rest dissolves into the fog, never a hard tile cut. Pixels with
// nothing behind them are always the void. The ground goes on a few tiles past the map's edge (AdventureMapView's apron); the explored part ends
// in a rocky drop with drifting mist or an engraved bronze frame (ADR-610).
//
// Three looks, same mask:
//  - Dark: a starry void. Three star layers and a nebula lie on planes far below the map, so they shift with true parallax as the camera
//    pans, rotates and zooms; the nebula drifts and the stars twinkle. The edge of the explored land darkens before the stars come in.
//  - Clouds: drifting sunlit cumulus with a separate layer of wind-blown wisps at the opening.
//  - Parchment: a sheet under the world with ink following the exploration front.
// Remembered land gets the same blue-grey wash under all three.
//
// What each pixel pays is what its picture needs (ADR-530): the reach (FogView's FogReach, one byte a tile) says whether the blurred mask near a
// tile is known without reading it. Clear ground on the map's own tiles draws nothing; wholly hidden ground and the void draw only the look's sky;
// ground wholly out of sight draws only the veil; the blur, the edge's sway and the shoreline are read only where the mask is mixed, and the stars
// and the nebula only where they show.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D opaque_map : hint_screen_texture, filter_nearest, repeat_disable;

// R = hidden (1 = unexplored), G = out of sight (1 = explored but not in sight; refog mode). One texel a tile, with a hidden border.
uniform sampler2D fog_mask : filter_linear, repeat_disable;
uniform vec2 mask_size = vec2(3.0);
// What the blurred mask can be within three tiles of a tile (FogReach): 0 = clear, 1/3 = wholly hidden, 2/3 = explored and wholly out of sight,
// 1 = mixed (the border's texels, and every tile before the first mask is worked out).
uniform sampler2D fog_reach : filter_nearest, repeat_disable;
// The level's base (flat ground, sea level) and its highest ground (ADR-182): the clouds float above the latter.
uniform float ground_y = 0.0;
uniform float top_y = 0.0;
uniform bool show_edge = false;
uniform bool framed = false;
uniform int look = 0; // FogLook
const int CLOUDS = 1;
const int PARCHMENT = 2;

uniform sampler2D fog_art : source_color, filter_linear_mipmap, repeat_enable;
uniform bool has_nebula_texture = false;
// Whether the void shows its nebula behind the stars (the graphics level, ADR-530; 1 in each app's project.godot).
global uniform float fog_nebula;

const int REACH_CLEAR = 0;
const int REACH_HIDDEN = 1;
const int REACH_VEILED = 2;

void vertex() {
	POSITION = vec4(VERTEX.xy, 0.5, 1.0);
}

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

vec2 hash22(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.xx + p3.yz) * p3.zy);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x), mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p, int octaves) {
	float sum = 0.0;
	float amplitude = 0.5;
	mat2 turn = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	for (int i = 0; i < octaves; i++) {
		sum += amplitude * value_noise(p);
		p = turn * p * 2.03 + vec2(11.7, 3.1);
		amplitude *= 0.5;
	}
	return sum;
}

// fbm(p, octaves) where it can rise over `least`; elsewhere a value no higher than `least`, its octaves stopped as soon as the ones left (each
// under its amplitude, the amplitudes halving: under twice the next one's in all) cannot lift it over, for a caller whose ramp starts there.
float fbm_over(vec2 p, int octaves, float least) {
	float sum = 0.0;
	float amplitude = 0.5;
	mat2 turn = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	for (int i = 0; i < octaves; i++) {
		sum += amplitude * value_noise(p);
		p = turn * p * 2.03 + vec2(11.7, 3.1);
		amplitude *= 0.5;
		if (sum + 2.0 * amplitude <= least) {
			break;
		}
	}
	return sum;
}

// The weights 1 4 6 4 1 of a 5-tap binomial filter.
float binomial(int i) {
	int a = abs(i);
	return a == 0 ? 6.0 : (a == 1 ? 4.0 : 1.0);
}

// Where the ray from the camera meets the horizontal plane at height y (rays never look up here; the camera tilts at most 30°).
vec2 on_plane(vec3 origin, vec3 dir, float y) {
	float t = (y - origin.y) / min(dir.y, -0.05);
	return origin.xz + dir.xz * max(t, 0.0);
}

// Hidden and out-of-sight amounts at a map point, blurred (a 5×5 binomial, close to a Gaussian of about a tile) so the tile staircase
// rounds off: a revealed circle of tiles reads as a round clearing and its edge fades softly over about two tiles. Past the map's edge the
// nearest edge tile's amounts go on (the shoreline, not the mask, ends the land), so the mask's hidden border is never read.
// The taps' reach (1.6 tiles), the sway's (under half a tile) and the bilinear read's (one tile) must stay within FogReach.Radius (3), or
// fog_reach would answer for tiles the blur reads past (ADR-530).
vec2 mask_at(vec2 xz) {
	vec2 map_last = mask_size - 3.0;
	vec2 sum = vec2(0.0);
	for (int y = -2; y <= 2; y++) {
		for (int x = -2; x <= 2; x++) {
			float weight = binomial(x) * binomial(y);
			vec2 at = clamp(xz + vec2(float(x), float(y)) * 0.8, vec2(0.0), map_last);
			sum += texture(fog_mask, (at + 1.5) / mask_size).rg * weight;
		}
	}
	return sum / 256.0;
}

// A star's colour by its temperature, like real stars: most are near white (pale yellow to pale blue), a few are accents, from deep orange
// (cool) to blue (hot). h in [0, 1). The colours are as seen on screen (sRGB) and returned linear, since the pass's output is converted to sRGB.
vec3 star_tint_srgb(float h) {
	// An S-curve keeps most stars near the white middle; only the ends reach the strong colours.
	float t = h < 0.5 ? 0.5 * pow(2.0 * h, 0.55) : 1.0 - 0.5 * pow(2.0 - 2.0 * h, 0.55);
	vec3 orange = vec3(1.0, 0.55, 0.28);
	vec3 yellow = vec3(1.0, 0.86, 0.62);
	vec3 white = vec3(1.0, 0.97, 0.94);
	vec3 pale_blue = vec3(0.78, 0.86, 1.0);
	vec3 blue = vec3(0.45, 0.6, 1.0);
	if (t < 0.25) return mix(orange, yellow, t / 0.25);
	if (t < 0.5) return mix(yellow, white, (t - 0.25) / 0.25);
	if (t < 0.75) return mix(white, pale_blue, (t - 0.5) / 0.25);
	return mix(pale_blue, blue, (t - 0.75) / 0.25);
}

vec3 star_tint(float h) {
	return pow(star_tint_srgb(h), vec3(2.2));
}

// One layer of stars on a plane: a few cells hold a star of their own size, colour and twinkle.
vec3 star_layer(vec2 p, float cell, float density, float size, float time) {
	vec2 grid = p / cell;
	vec2 id = floor(grid);
	vec3 light = vec3(0.0);
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 c = id + vec2(float(x), float(y));
			float chance = hash12(c + 71.3);
			if (chance > density) {
				continue;
			}
			vec2 at = c + 0.15 + 0.7 * hash22(c);
			float d = length(grid - at) * cell;
			// About one star in eight is a big bright one.
			float big = step(0.88, hash12(c + 13.9));
			float r = size * (0.6 + 0.8 * hash12(c + 9.7)) * (1.0 + 1.3 * big);
			if (d >= r * 3.5) {
				continue; // past its halo: it adds nothing here
			}
			float bright = 0.35 + 0.65 * pow(hash12(c + 5.1), 3.0) + 0.5 * big;
			float twinkle = 0.7 + 0.3 * sin(time * (1.0 + 2.0 * hash12(c + 2.2)) + 6.2831 * chance * 37.0);
			float core = smoothstep(r, 0.0, d);
			float glow = 0.25 * smoothstep(r * 3.5, 0.0, d);
			// The core is whiter than its halo (a bright point burns out to white); the halo carries the star's colour.
			vec3 tint = star_tint(hash12(c + 3.3));
			light += bright * twinkle * (mix(tint, vec3(1.0), 0.12) * core * core + tint * glow * glow);
		}
	}
	return light;
}

vec3 space(vec3 origin, vec3 dir, float time) {
	// The nebula: deepest; two noise fields, violet and blue, drifting slowly.
	vec2 deep = on_plane(origin, dir, ground_y - 160.0);
	vec3 nebula = vec3(0.0);
	if (fog_nebula <= 0.0) {
		// The graphics level leaves the nebula out (ADR-530); the stars stay.
	} else if (has_nebula_texture) {
		nebula = texture(fog_art, deep * 0.0035 + vec2(time * 0.0012, 0.0)).rgb * 0.6;
	} else {
		vec2 q = deep * 0.02 + vec2(time * 0.004, time * 0.0015);
		float warp = fbm(q * 0.7 + 4.0, 3);
		float violet = fbm_over(q + warp * 1.6, 5, 0.66);
		float blue = fbm_over(q * 1.3 - warp + 9.0, 4, 0.68);
		// Small faint wisps, violet-blue, on a truly black sky: most of the void has no nebula at all.
		nebula = vec3(0.06, 0.05, 0.28) * pow(smoothstep(0.66, 0.92, violet), 2.0) * 0.55
			+ vec3(0.02, 0.05, 0.20) * pow(smoothstep(0.68, 0.95, blue), 2.0) * 0.4;
	}

	vec3 stars = vec3(0.0);
	// Star layers: the farther, the denser and fainter, each sized so a star covers about the same few pixels wherever it is.
	float t1 = abs((ground_y - 40.0 - origin.y) / min(dir.y, -0.05));
	float t2 = abs((ground_y - 80.0 - origin.y) / min(dir.y, -0.05));
	float t3 = abs((ground_y - 150.0 - origin.y) / min(dir.y, -0.05));
	stars += star_layer(on_plane(origin, dir, ground_y - 40.0), 3.0, 0.02, t1 * 0.0030, time) * 1.8;
	stars += star_layer(on_plane(origin, dir, ground_y - 80.0), 3.6, 0.03, t2 * 0.0022, time * 0.8) * 1.2;
	stars += star_layer(on_plane(origin, dir, ground_y - 150.0), 4.4, 0.05, t3 * 0.0016, time * 0.6) * 0.8;
	// A bright star is dimmed as a whole rather than clipped channel by channel, so a hot star stays blue instead of burning out to white.
	stars /= max(1.0, max(stars.r, max(stars.g, stars.b)));
	return nebula + stars;
}

// The apron follows the height and water of the nearest playable tile. Paint its
// outside band in tile coordinates, so the lip stays fixed while exploration sways.
vec4 bronze_edge(float d, float along, float corner) {
	float y = abs(d);
	float grain = value_noise(vec2(along * 45.0, d * 120.0));
	float rails = 1.0 - smoothstep(0.005, 0.023, abs(y - 0.105));
	float diamond = abs(fract(along * 2.0) - 0.5) * 0.16 + y;
	float etch = 1.0 - smoothstep(0.004, 0.015, abs(diamond - 0.052));
	vec2 p = vec2(corner - 0.22, d + 0.035);
	float r = length(p);
	float curl = abs(sin(22.0 * r - atan(p.y, p.x)));
	float scroll = (1.0 - smoothstep(0.13, 0.17, r)) * (1.0 - smoothstep(0.12, 0.39, curl));
	vec3 brass = vec3(0.68, 0.39, 0.12) * (0.65 + 0.35 * sin(along * 3.0 + d * 42.0));
	vec3 metal = vec3(0.115, 0.061, 0.029) * (0.55 + grain * 0.7);
	metal += brass * (rails + etch * 0.44 + scroll);
	metal *= 1.0 - 0.83 * smoothstep(0.11, 0.15, y);
	return vec4(metal, 1.0 - smoothstep(0.14, 0.17, y));
}

// Hash integer lattice points independently. Interpolating the same eight
// corners from either side keeps the density continuous as a bank drifts.
vec4 mist_corners(uint cell) {
	uvec4 h = cell + uvec4(0u, 1u, 113u, 114u);
	h = (h ^ (h >> 16u)) * 0x7feb352du;
	h = (h ^ (h >> 15u)) * 0x846ca68bu;
	return vec4(h ^ (h >> 16u)) * (1.0 / 4294967296.0);
}

float mist_noise(vec3 p) {
	ivec3 cell = ivec3(floor(p));
	uint base = uint(cell.x + cell.z * 113 + cell.y * 15731);
	vec3 t = fract(p);
	t = t * t * (3.0 - 2.0 * t);
	vec4 corners = mix(mist_corners(base), mist_corners(base + 15731u), t.y);
	vec2 row = mix(corners.xz, corners.yw, t.x);
	return mix(row.x, row.y, t.z);
}

// Blend round, overlapping billows (ADR-617). Each cell has its own centre and radius.
// Return local density and the amount of cloud between this sample and the sun.
vec2 cloud_bank(vec3 p, float time, vec2 sun) {
	vec2 cell = floor(p.xz);
	vec2 sum = vec2(0.0);
	for (int z = -1; z <= 1; z++) {
		for (int x = -1; x <= 1; x++) {
			vec2 id = cell + vec2(float(x), float(z));
			vec2 seed = hash22(id + 19.3);
			vec2 centre = id + 0.18 + 0.64 * seed;
			float roll = sin(time * 0.36 + seed.x * 6.28);
			float height = (hash12(id + 54.2) - 0.5) * 0.92 + 0.13 * roll;
			float radius = 0.58 + 0.43 * hash12(id - 11.6);
			vec3 delta = (p - vec3(centre.x, height, centre.y)) / radius;
			float r2 = dot(delta, delta);
			float weight = max(0.0, 1.0 - r2);
			weight *= weight;
			// A neighbouring lobe can shade this one even when the sample
			// itself lies outside it. Taper the probe at the cell boundary.
			vec3 lit = delta + vec3(sun.x, 0.40, sun.y);
			float cover = max(0.0, 0.74 - dot(lit, lit));
			sum += vec2(weight, cover * cover);
		}
	}
	return sum;
}

// Wind shears a few tufts away from the bank and across the wall. Their
// centres rise and dip independently, leaving the rock visible between them.
float cliff_wisps(vec2 at, float drop, float time, float curl) {
	vec2 wind = at + vec2(0.43, -0.16) * time;
	float lift = mist_noise(vec3(wind * 0.39, time * 0.08));
	float centre = 0.06 + 2.04 * lift + 0.4 * curl;
	float band = 1.0 - smoothstep(0.06, 0.84, abs(drop - centre));
	float billow = mist_noise(vec3(wind * vec2(0.53, 0.87), drop * 0.6 + 17.0));
	vec2 outside = max(vec2(-0.5) - at, at - (mask_size - 2.5));
	float radius = length(max(outside, vec2(0.0)));
	float wall = smoothstep(0.95, 1.85, radius) * (1.0 - smoothstep(3.65, 6.2, radius));
	float lower = band * smoothstep(0.33, 0.83, billow + curl * 0.42);
	// A thinner, faster wisp occasionally curls up across the mineral seams.
	vec2 crest = at + vec2(0.49, 0.21) * time;
	float tuft = mist_noise(vec3(crest * vec2(0.56, 1.12), 7.4 + time * 0.11));
	float upper = 1.0 - smoothstep(0.05, 0.79, abs(drop + 0.43 + 0.46 * curl));
	return wall * (lower + upper * smoothstep(0.41, 0.83, tuft + curl * 0.27) * 0.75);
}

// Sample two overlapping volumes along the camera ray (ADR-619), stopping at solid
// rock. Broad, slow clouds gather below brighter, faster tufts. The vertical
// offset of each individual lobe is independent of the other bank.
vec4 cliff_mist(vec3 origin, vec3 dir, float surface_y, float time) {
	const int steps = 21;
	const float step_y = 0.5;
	float drop = ground_y - surface_y;
	vec3 travel = dir / max(-dir.y, 0.05);
	vec2 start = on_plane(origin, dir, ground_y);
	const vec2 sun = vec2(-0.32, 0.17);
	mat2 turn = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	vec4 mist = vec4(0.0);
	for (int i = 0; i < steps; i++) {
		// Start above sea level so wisps can cross the upper shelves.
		float y = float(i - 3) * step_y;
		float span = min(step_y, drop - y);
		if (span <= 0.0 || mist.a > 0.985) {
			break;
		}
		y += span * 0.5;
		vec2 at = start + travel.xz * y;
		// Smaller eddies break up the spherical outlines without stretching them.
		float curl = mist_noise(vec3((at + vec2(0.19, 0.05) * time) * 1.15, y * 0.64 + time * 0.08)) - 0.5;
		vec2 cloud = vec2(0.0);
		if (y > 0.0 && y < 4.5) {
			vec2 high = turn * (at + vec2(0.31, 0.09) * time);
			float rise = mist_noise(vec3(high.x * 0.32, time * 0.062, high.y * 0.32));
			float height = 2.45 - 1.25 * rise;
			vec3 p = vec3(high.x / 1.68, (height - y) / 1.33, high.y / 1.68);
			p.xz += 0.37 * (rise - 0.5);
			p.y += 0.33 * curl;
			cloud = cloud_bank(p, time * 1.3, turn * sun) * smoothstep(0.30, 0.78, rise + curl * 0.26) * smoothstep(0.0, 0.85, y);
		}
		if (y > 1.0) {
			vec2 low = at + vec2(0.115, -0.035) * time;
			float swell = mist_noise(vec3(low.x * 0.23, time * 0.042, low.y * 0.23));
			float height = 6.05 - 1.85 * swell;
			vec3 p = vec3(low.x / 2.55, (height - y) / 2.1, low.y / 2.55);
			p.xz += 0.48 * (swell - 0.5);
			p.y += 0.25 * curl;
			cloud += cloud_bank(p, time * 0.72, sun) * smoothstep(0.09, 0.69, swell + curl * 0.26);
		}
		// Integrate only the part between the eye and the first rock hit.
		// The separate lighting keeps thin sunlit wisps translucent.
		float wisp = y < 2.75 ? 1.76 * cliff_wisps(at, y, time, curl) : 0.0;
		float light_amount = exp(-5.4 * cloud.y - 0.28 * y) * (1.0 + 0.65 * curl);
		vec3 tint = mix(vec3(0.012, 0.023, 0.049), vec3(0.53, 0.65, 0.78), light_amount);
		float density = cloud.x * 1.78 + wisp;
		vec3 silver = vec3(0.22, 0.30, 0.42) * (1.0 + curl * 0.55);
		tint = mix(tint, silver, wisp / max(density, 0.0001));
		// Thin decorative cliff mist independently of the exploration mask.
		float opacity = 1.0 - exp(-0.68 * density * span * length(travel));
		mist += (1.0 - mist.a) * opacity * vec4(tint, 1.0);
	}
	return mist;
}

// Lap the edges of the painting over one another. Keep the mip level independent
// of the wrap so a seam never turns into a stripe when the camera moves.
vec3 cloud_paint(vec2 at) {
	vec2 p = fract(at) * 0.84 + 0.01;
	vec2 overlap = 1.0 - smoothstep(vec2(0.01), vec2(0.15), p);
	vec2 dx = dFdx(at) * 0.84;
	vec2 dy = dFdy(at) * 0.84;
	vec3 a = textureGrad(fog_art, p, dx, dy).rgb;
	if (overlap.x > 0.0) {
		a = mix(a, textureGrad(fog_art, p + vec2(0.84, 0.0), dx, dy).rgb, overlap.x);
	}
	if (overlap.y > 0.0) {
		vec3 b = textureGrad(fog_art, p + vec2(0.0, 0.84), dx, dy).rgb;
		if (overlap.x > 0.0) {
			b = mix(b, textureGrad(fog_art, p + vec2(0.84), dx, dy).rgb, overlap.x);
		}
		a = mix(a, b, overlap.y);
	}
	return a;
}

// Keep the cloud planes ahead of the eye even at the closest zoom on a tall map.
vec4 clouds(vec3 origin, vec3 dir, float hidden, float time) {
	float clearance = origin.y - ground_y;
	float deck = min(top_y + 2.4, ground_y + clearance * 0.35);
	vec2 wind = vec2(0.18, 0.07) * time;
	vec2 low = on_plane(origin, dir, deck) + wind;
	vec2 high = on_plane(origin, dir, deck + min(1.7, clearance * 0.2)) + wind * 1.65;
	vec3 bank = cloud_paint(low / vec2(34.0, 22.0) + vec2(0.31, 0.29));
	float swell = fbm(high * 0.32, 3);
	// Fine high filaments cross the denser, slower bank. Thin the sunlit
	// crests near the clearing so they do not swallow the last visible tile.
	float wisp = fbm(high * vec2(0.76, 1.42) + swell * 2.7, 3);
	float puff = smoothstep(0.20, 0.68, mix(swell, wisp, 0.58));
	float cover = smoothstep(0.22, 0.89, hidden + (puff - 0.5) * 0.22);
	vec3 rim = mix(vec3(0.10, 0.12, 0.18), vec3(0.54, 0.52, 0.55), puff);
	bank = mix(bank, rim, 0.62 * (1.0 - cover) + 0.13 * puff * puff);
	return vec4(bank, cover);
}

// The compass and the flourishes are page decorations, independent of the
// landscape. Fit a round compass even on narrower or wider windows.
vec4 parchment(vec2 uv, vec2 viewport, vec2 xz, float hidden) {
	float aspect = viewport.x / viewport.y * (9.0 / 16.0);
	uv.y = 0.35 + (uv.y - 0.35) * min(aspect, 1.0);
	if (aspect > 1.0) {
		float margin = 0.26 / aspect;
		float side = min(uv.x, 1.0 - uv.x);
		float fitted = side < margin ? side * aspect : 0.26 + 0.24 * (side - margin) / (0.5 - margin);
		uv.x = uv.x < 0.5 ? fitted : 1.0 - fitted;
	}
	vec3 paper = texture(fog_art, uv).rgb * vec3(0.83, 0.81, 0.85);
	if (hidden >= 1.0) {
		return vec4(paper, 1.0);
	}
	// Ink follows the soft mask on the actual surface. Broken contour
	// hatching and small drops die out on the paper side of the wash.
	float grain = fbm(xz * 2.8, 3);
	float bleed = fbm(xz * 1.15, 3) - 0.44;
	float wash = hidden + (grain - 0.44) * 0.29 + bleed * 0.37;
	float phase = hidden * 102.0 + grain * 6.0 + bleed * 9.0;
	float hatch = smoothstep(0.12, 0.93, sin(phase)) * (1.0 - smoothstep(1.8, 4.2, fwidth(phase)));
	float fleck = smoothstep(0.73, 0.89, value_noise(xz * 23.0));
	float ink = 1.0 - smoothstep(0.49, 0.92, wash);
	ink += (0.44 * hatch + 0.78 * fleck) * (1.0 - smoothstep(0.79, 0.99, hidden));
	vec3 colour = mix(paper, vec3(0.024, 0.008, 0.002), clamp(ink, 0.0, 1.0));
	return vec4(colour, smoothstep(0.10, 0.73, wash) * smoothstep(0.0, 0.22, hidden));
}

// The opaque buffer preserves local detail without reintroducing smoke,
// sparkles or the live colour of a remembered flag.
vec3 remembered_land(vec2 uv, vec2 xz, float amount) {
	vec3 scene = textureLod(opaque_map, uv, 0.0).rgb;
	float luma = dot(scene, vec3(0.2126, 0.7152, 0.0722));
	float haze = fbm(xz * 0.74, 3);
	vec3 slate = vec3(0.008, 0.017, 0.031) + vec3(0.40, 0.54, 0.72) * (luma / (1.0 + luma));
	slate += vec3(0.016, 0.032, 0.042) * (haze - 0.28);
	slate += 0.07 * (clamp(scene, 0.0, 1.0) - clamp(luma, 0.0, 1.0));
	return slate + vec3(0.043, 0.086, 0.104) * (1.0 - amount);
}

void fragment() {
	float depth = texture(depth_texture, SCREEN_UV).x;
	vec3 origin = INV_VIEW_MATRIX[3].xyz;
	vec4 far_view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, 0.5, 1.0);
	vec3 through = (INV_VIEW_MATRIX * vec4(far_view.xyz / far_view.w, 1.0)).xyz;
	vec3 dir = normalize(through - origin);

	// Where on the map this pixel is: the drawn surface, or the ground plane where nothing is drawn.
	vec2 xz;
	float surface_y = ground_y - 20.0;
	if (depth > 0.0) {
		vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
		vec3 surface = (INV_VIEW_MATRIX * vec4(view.xyz / view.w, 1.0)).xyz;
		xz = surface.xz;
		surface_y = surface.y;
	} else {
		xz = on_plane(origin, dir, ground_y);
	}

	// The map's own tiles (the shoreline below never reaches into them), and what the mask can be near this pixel's tile. Where nothing is
	// drawn, the pixel is always the void.
	vec2 map_size = mask_size - 2.0;
	vec2 beyond2 = max(vec2(-0.5) - xz, xz - (map_size - 0.5));
	float beyond = max(beyond2.x, beyond2.y);
	bool on_map = depth > 0.0 && beyond <= -0.5;
	int reach = depth > 0.0 ? int(round(texture(fog_reach, (clamp(xz, vec2(0.0), mask_size - 3.0) + 1.5) / mask_size).r * 3.0)) : REACH_HIDDEN;
	if (on_map && reach == REACH_CLEAR) {
		discard; // nothing hides it
	}

	float time = TIME;
	vec4 edge = vec4(0.0);
	float hidden;
	float unseen;
	if (reach == REACH_HIDDEN) {
		hidden = 1.0; // the blur of a wholly hidden neighbourhood; out of sight does not show under it
		unseen = 0.0;
	} else if (on_map && reach == REACH_VEILED) {
		hidden = 0.0;
		unseen = 1.0;
	} else {
		// The edge sways gently: the mask is read through a slow, broad noise warp of under a tile (few octaves, so the line stays smooth).
		float drift = look == PARCHMENT ? 0.0 : time;
		vec2 warp = vec2(fbm(xz * 0.14 + vec2(drift * 0.03, 0.0), 2), fbm(xz * 0.14 + vec2(17.3, drift * -0.025), 2)) - 0.5;
		vec2 mask = mask_at(xz + warp * 0.9);
		hidden = mask.r;
		unseen = mask.g;
		if (show_edge && framed && beyond > 0.0 && hidden < 1.0) {
			// Rounded rectangle. Along follows the tangent around the corner as well.
			float radius = length(max(beyond2, vec2(0.0)));
			float along = min(beyond2.x, beyond2.y);
			if (along >= 0.0) {
				along = atan(beyond2.x, beyond2.y) * (2.0 / PI);
			} else if (beyond2.x > 0.0) {
				along = 1.0 - along;
			}
			float corner = abs(along - 0.5);
			float width = 1.35 + 1.2 * (1.0 - smoothstep(0.0, 0.8, corner));
			float d = (radius - 0.52 - 0.20 * (value_noise(xz * 0.58) - 0.5)) / width;
			edge = bronze_edge(d, along, corner);
			hidden = max(hidden, smoothstep(0.13, 0.16, d));
		}
	}

	vec4 mist = vec4(0.0);
	if (show_edge && !framed && beyond > 0.0 && beyond < 24.0 && surface_y < ground_y + 1.5) {
		// The depthless sky can also carry mist. Consult the nearest border
		// only if the neighbourhood can contain an explored tile.
		vec2 border = (clamp(xz, vec2(0.0), mask_size - 3.0) + 1.5) / mask_size;
		float explored = 1.0 - hidden;
		if (depth == 0.0 && int(round(texture(fog_reach, border).r * 3.0)) != REACH_HIDDEN) {
			explored = 1.0 - mask_at(xz).r;
		}
		if (look == PARCHMENT) {
			// Let ink settle against the rock instead of painting clouds over the page.
			float lip = 0.98 * (fbm(xz * 0.84, 3) - 0.44);
			hidden = max(hidden, smoothstep(0.76, 4.25, beyond + lip));
		} else if (explored > 0.0) {
			// Use a common footprint for rock and sky to avoid tracing the
			// silhouette of submerged geometry in the cloud opacity.
			vec2 ground = on_plane(origin, dir, ground_y);
			vec2 distance_out = max(vec2(-0.5) - ground, ground - (map_size - 0.5));
			// Round the corners and vary the reach of the drifting bank. Fade
			// exponentially into the stars well before the work cutoff.
			float radius = length(max(distance_out, vec2(0.0)));
			vec2 drift = ground + vec2(0.16, 0.06) * time;
			float reach_noise = fbm(drift * 0.19, 3);
			float falloff = max(radius - 1.2, 0.0) / (2.6 + 5.2 * reach_noise);
			float coverage = exp(-falloff * falloff) * explored * smoothstep(0.0, 0.95, beyond);
			if (coverage > 0.0001) {
				mist = cliff_mist(origin, dir, surface_y, time) * coverage;
			}
		}
		if (depth > 0.0) {
			hidden = max(hidden, smoothstep(5.5, 11.5, ground_y - surface_y));
		}
	}

	vec4 fog = vec4(0.0);
	if (hidden > 0.0 && look == PARCHMENT) {
		fog = parchment(SCREEN_UV, VIEWPORT_SIZE, xz, hidden);
	} else if (hidden > 0.0 && look == CLOUDS) {
		fog = clouds(origin, dir, hidden, time);
	} else if (hidden > 0.0) {
		// A wide dark rim first (the land sinks into shadow), then the stars come in.
		fog.a = smoothstep(0.1, 0.85, hidden);
		float stars = smoothstep(0.6, 1.0, hidden);
		fog.rgb = stars > 0.0 ? space(origin, dir, time) * stars : vec3(0.0);
	}

	// The memory mask is zero on unexplored tiles. Normalize it by the
	// explored fraction so that a remembered fringe never regains live colour.
	float alpha = fog.a;
	vec3 fog_rgb = fog.rgb * alpha;
	if (unseen > 0.0 && alpha < 1.0) {
		float amount = smoothstep(0.1, 0.9, unseen / max(1.0 - hidden, 0.001));
		float veil = (1.0 - alpha) * amount;
		fog_rgb += remembered_land(SCREEN_UV, xz, amount) * veil;
		alpha += veil;
	}

	// Composite the edge beneath both the exploration mask and the out-of-sight veil.
	float under = (1.0 - alpha) * edge.a;
	vec3 rgb = (fog_rgb + edge.rgb * under) * (1.0 - mist.a) + mist.rgb;
	alpha = mix(alpha + under, 1.0, mist.a);
	ALBEDO = rgb / max(alpha, 0.00001);
	ALPHA = clamp(alpha, 0.0, 1.0);
}
