#include "fog_edge.gdshaderinc"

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

vec2 drifting_mask(vec2 xz, float drift) {
	vec2 warp = vec2(fbm(xz * 0.14 + vec2(drift * 0.03, 0.0), 2), fbm(xz * 0.14 + vec2(17.3, drift * -0.025), 2)) - 0.5;
	return mask_at(xz + warp * 0.9);
}

// Photographic stellar hues in linear RGB. Reserve the strongest amber
// and blue for the ends of the range, with a broad near-white middle.
vec3 stellar_tint(float t) {
	vec3 warm = mix(vec3(1.0, 0.19, 0.065), vec3(1.0, 0.64, 0.32), smoothstep(0.0, 0.18, t));
	vec3 cool = mix(vec3(0.57, 0.74, 1.0), vec3(0.22, 0.42, 1.0), smoothstep(0.78, 1.0, t));
	vec3 white = mix(warm, vec3(1.0, 0.96, 0.91), smoothstep(0.18, 0.46, t));
	return mix(white, cool, smoothstep(0.46, 0.78, t));
}

// Project the separation from each star into screen pixels. Tiny points stay
// round even at the far edge of the tilted plane. One candidate per layer.
vec3 star_layer(vec2 grid, float density, float time, bool beacon) {
	vec2 dx = dFdx(grid);
	vec2 dy = dFdy(grid);
	vec2 id = floor(grid);
	ivec2 tap = ivec2(id) + STAR_ORIGIN;
	bool cached = use_edge_cache && all(greaterThanEqual(tap, ivec2(0)))
		&& tap.x < textureSize(edge_field, 0).x && tap.y < STAR_ROWS;
	vec4 star = vec4(0.0);
	if (cached) {
		star = texelFetch(edge_field, tap, 0);
	}
	// Recheck marginal cells so half-float storage never changes membership.
	float chance = cached && abs(star.x - density) > 0.00007 ? star.x : hash12(id + 71.3);
	if (chance > density) {
		return vec3(0.0);
	}
	vec2 delta = fract(grid) - (0.18 + 0.64 * (cached ? star.yz : hash22(id + 3.3)));
	vec2 px = abs(vec2(dot(delta, vec2(dy.y, -dy.x)), dot(delta, vec2(-dx.y, dx.x))))
		/ max(abs(dx.x * dy.y - dx.y * dy.x), 0.000001);
	float d2 = dot(px, px);
	float seed = cached ? star.w : hash12(id + 9.7);
	float pulse = 0.82 + 0.18 * sin(time * (0.7 + seed) + chance * 356.0);
	// Colour stays fixed as the star twinkles. Bright cores wash out
	// toward white while the halo and diffraction spikes retain the hue.
	vec3 tint = stellar_tint(hash12(id + 1.5));
	if (beacon) {
		float ray = exp(-1.9 * min(px.x, px.y) - 0.24 * max(px.x, px.y));
		vec3 core = mix(tint, vec3(1.0), 0.55);
		return pulse * (tint * (ray + 0.15 * exp(-0.055 * d2)) + core * 1.4 * exp(-0.86 * d2));
	}
	return tint * pulse * (0.08 + 0.86 * seed * seed) * (exp(-1.85 * d2) + 0.036 * exp(-0.24 * d2));
}

// One brief streak every 16 seconds, clipped to the hidden sky by the
// same mask as the stars. Alternate sides, away from the turn banner.
vec3 meteor(vec2 uv, vec2 viewport, float time) {
	float age = mod(time + 14.8, 16.0);
	if (age > 0.85) {
		return vec3(0.0);
	}
	float cycle = floor((time + 14.8) / 16.0);
	vec2 seed = hash22(vec2(cycle, 71.2));
	float side = mod(cycle, 2.0) * 2.0 - 1.0;
	vec2 start = vec2(0.5 + side * (0.22 + 0.09 * seed.x), 0.10 + seed.y * 0.39);
	vec2 direction = normalize(vec2(side, 0.42 + seed.x * 0.62));
	vec2 offset = (uv - start) * viewport / viewport.y;
	float along = age * 0.24 - dot(offset, direction);
	float across = dot(offset, vec2(-direction.y, direction.x));
	float trail = max(0.0, 1.0 - abs(along) * 9.0);
	float flash = smoothstep(0.0, 0.14, age) * (1.0 - smoothstep(0.46, 0.85, age));
	float line = trail * trail * exp(-abs(across) * 1900.0) * step(0.0, along);
	float head = exp(-length(vec2(along, across)) * 580.0);
	return flash * vec3(1.0, 0.66, 0.37) * (line + 1.6 * head);
}

vec3 starfield(vec3 origin, vec3 dir, float time, vec2 uv, vec2 viewport) {
	vec2 deep = on_plane(origin, dir, ground_y - 160.0);
	vec3 sky = vec3(0.0);
	// Dense distant pinpoints, a nearer scattering, then sparse bright stars.
	sky += star_layer(deep / 2.7, 0.10, time * 0.6, false) * 0.26;
	sky += star_layer(on_plane(origin, dir, ground_y - 80.0) / 4.2, 0.08, time, false);
	sky += star_layer(on_plane(origin, dir, ground_y - 40.0) / 6.2 + 5.7, 0.014, time, true);
	return sky + meteor(uv, viewport, time);
}
