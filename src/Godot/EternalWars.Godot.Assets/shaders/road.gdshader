// RoadType from PathStrips. Ground coordinates keep the grains continuous across chunk and joint seams.
shader_type spatial;
render_mode cull_disabled, depth_draw_never;

uniform bool joint;
uniform int kind;
const int DIRT = 1;
const int GRAVEL = 2;
varying vec2 world;

float hash_at(vec2 point) {
	vec3 v = fract(point.xyx * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

float grain(vec2 point) {
	vec2 cell = floor(point);
	vec2 f = fract(point);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash_at(cell), hash_at(cell + vec2(1.0, 0.0)), f.x),
		mix(hash_at(cell + vec2(0.0, 1.0)), hash_at(cell + vec2(1.0)), f.x), f.y);
}

// Distances to the closest two stone centres. Their difference gives the mortar width.
vec2 stones(vec2 p, out vec2 axis, out float seed) {
	vec2 q = mat2(vec2(0.88, 0.475), vec2(-0.475, 0.88)) * p;
	q *= kind == GRAVEL ? vec2(30.0, 31.0) : vec2(12.0, 13.4);
	q += 0.29 * vec2(grain(p * 5.0), grain(p * 7.0));
	vec2 id = floor(q);
	vec2 nearest = vec2(9.0);
	axis = vec2(0.0);
	seed = 0.0;
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 cell = id + vec2(float(i), float(j));
			vec2 delta = cell + 0.15 + 0.7 * vec2(hash_at(cell), hash_at(cell + 19.0)) - q;
			float d = dot(delta, delta);
			if (d < nearest.x) {
				nearest = vec2(d, nearest.x);
				axis = delta;
				seed = hash_at(cell + 6.0);
			} else {
				nearest.y = min(nearest.y, d);
			}
		}
	}
	return sqrt(nearest);
}

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
	vec2 p = world;
	float broad = grain(p * 1.6);
	float mid = grain(p * 6.0);
	float fine = grain(p * 18.0);
	float grit = grain(p * 46.0);
	float r = joint ? length(UV - 0.5) : abs(UV.x - 0.5);
	float rim = r + dot(vec4(broad, mid, fine, grit) - 0.5, vec4(0.11, 0.10, 0.085, 0.10));
	float track = joint ? 0.55 : 1.0 - smoothstep(0.028, 0.097, abs(r - 0.157 + (mid - 0.5) * 0.047));
	float wear = smoothstep(0.22, 0.78, grain(p * 3.1 + 3.0) + 0.23 * grit - 0.1);
	vec3 dirt = mix(vec3(0.101, 0.064, 0.036), vec3(0.293, 0.202, 0.123), 0.23 * mid + 0.27 * broad + 0.5 * grit);
	dirt *= 0.8 + 0.32 * track + 0.19 * wear;
	vec3 colour;
	float opacity = 1.0 - smoothstep(0.216, 0.423, rim);
	if (kind == DIRT) {
		// The grass between ruts shows through the same material as the verge.
		opacity *= 1.0 - (1.0 - smoothstep(0.018, 0.138, r)) * (0.2 + 0.65 * wear);
		colour = dirt * (0.85 + 0.22 * grit) * 1.38;
	} else {
		vec2 axis;
		float seed;
		vec2 distance_pair = stones(p, axis, seed);
		float edge = distance_pair.y - distance_pair.x;
		float coverage = clamp(0.24 + 1.6 * wear - 0.52 * seed - 0.8 * smoothstep(0.18, 0.36, rim), 0.0, 1.0);
		opacity *= 0.76 + 0.24 * coverage;
		if (kind == GRAVEL) {
			float face = smoothstep(0.008, 0.111, edge);
			vec3 gravel = mix(vec3(0.148, 0.125, 0.095), vec3(0.366, 0.34, 0.284), seed);
			colour = mix(dirt, gravel * (0.63 + 0.27 * face + 0.22 * grit), 0.55 + 0.38 * wear);
			colour *= 0.86 + 0.15 * track + 0.075 * grit + 0.08 * grain(p * 61.0);
			opacity *= 0.9 + 0.1 * seed;
		} else {
			// Limit each cell by a second, round boundary to soften the fieldstone corners.
			float gap = min(edge * 0.59, 0.54 + 0.082 * seed - distance_pair.x);
			float bevel = smoothstep(0.013, 0.079, gap + (grit - 0.5) * 0.032);
			float exposed = smoothstep(0.018, 0.19, seed + 0.18 * wear) * (1.0 - smoothstep(0.285, 0.405, rim));
			float relief = clamp(0.97 + dot(axis, vec2(0.41, 0.43)) - 0.26 * dot(axis, axis), 0.58, 1.26);
			vec3 rock = mix(vec3(0.133, 0.126, 0.112), vec3(0.321, 0.317, 0.307), seed * 0.8 + grit * 0.2);
			rock *= relief * (0.67 + 0.34 * broad + 0.21 * fine);
			vec3 mortar = mix(vec3(0.043, 0.036, 0.027), vec3(0.116, 0.095, 0.065), grit);
			colour = mix(dirt * 0.78, mix(mortar, rock, bevel), exposed);
			opacity = max(opacity, (1.0 - smoothstep(0.30, 0.40, rim)) * 0.975);
		}
		colour *= 1.04;
	}
	float pebble = smoothstep(0.72, 0.88, grain(p * 28.0)) * smoothstep(0.2, 0.34, rim);
	// A worn light track against a darker verge survives similar-coloured ground.
	// Leave junction patches open so a ring never cuts across the crossing.
	if (!joint) {
		float verge = smoothstep(0.19, 0.29, rim);
		colour *= mix(1.16, 0.48, verge);
		opacity = max(opacity, verge * (1.0 - smoothstep(0.29, 0.415, rim)) * 0.86);
	}
	ALBEDO = mix(colour, vec3(0.33, 0.295, 0.22), pebble);
	ALPHA = clamp((opacity + pebble * 0.76) * (1.0 - smoothstep(0.421, 0.499, r)), 0.0, 1.0);
	ROUGHNESS = 0.94;
}
