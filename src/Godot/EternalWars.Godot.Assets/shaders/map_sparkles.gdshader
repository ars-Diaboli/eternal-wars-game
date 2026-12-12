// A few slow golden sparkles rising over a thing to pick up on the adventure map, all the time (ADR-487, ADR-529). One batch instance per
// pickup, at the middle of the box the sparkles rise from; its mesh is SPARKLES quads with every corner at the origin, a corner's UV where it
// lies on its quad and its UV2's x the quad's number. Each sparkle lives LIFETIME seconds, again and again, from the time and the instance's
// place: born in the box, rising slowly within 15° of straight up, swelling and shrinking twice, fading in and out; drawn as a glowing dot
// facing the camera, added onto what lies behind it (the bloom takes it).
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;

const int SPARKLES = 4;
const float LIFETIME = 1.6;
const float SIZE = 0.07;
const vec3 EXTENTS = vec3(0.32, 0.15, 0.32);
const vec3 COLOUR = vec3(1.0, 0.9, 0.55);
const float ENERGY = 2.947; // the glowing effects' albedo of 1.6 (sRGB), as light
const float SPREAD = 0.2618; // 15° in radians
const float JITTER = 0.6; // how far a sparkle's birth strays from its even share of the life

varying float fade;

uint mixed(uint n) {
	n = (n ^ 61u) ^ (n >> 16u);
	n *= 9u;
	n = n ^ (n >> 4u);
	n *= 0x27d4eb2du;
	return n ^ (n >> 15u);
}

float next(inout uint state) {
	state = mixed(state + 0x9e3779b9u);
	return float(state & 0xffffffu) / 16777216.0;
}

// Swells to 1, shrinks to 0.3, swells to 1 and goes, at quarters of the life, eased between.
float twinkle(float age) {
	float k = clamp(age, 0.0, 0.9999) * 4.0;
	float at = floor(k);
	float from = at == 0.0 ? 0.0 : at == 1.0 ? 1.0 : at == 2.0 ? 0.3 : 1.0;
	float to = at == 0.0 ? 1.0 : at == 1.0 ? 0.3 : at == 2.0 ? 1.0 : 0.0;
	return mix(from, to, smoothstep(0.0, 1.0, k - at));
}

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	uint place = uint(int(floor(origin.x * 4.0)) * 73856093) ^ uint(int(floor(origin.z * 4.0)) * 19349663) ^ uint(int(floor(origin.y * 4.0)) * 83492791);
	uint state = mixed(place);
	float start = next(state);
	float index = UV2.x;
	state = mixed(state ^ (uint(index) * 2654435761u));
	float clock = TIME / LIFETIME + start + (index + JITTER * (next(state) - 0.5)) / float(SPARKLES);
	float age = fract(clock);
	uint life = mixed(state ^ uint(int(floor(clock)) * 40503));

	vec3 born = (vec3(next(life), next(life), next(life)) * 2.0 - 1.0) * EXTENTS;
	float tilt = acos(mix(1.0, cos(SPREAD), next(life)));
	float turn = next(life) * TAU;
	vec3 heading = vec3(sin(tilt) * cos(turn), cos(tilt), sin(tilt) * sin(turn));
	float speed = mix(0.08, 0.2, next(life));
	float scale = mix(0.5, 1.0, next(life)) * twinkle(age);
	fade = age < 0.2 ? age / 0.2 : (1.0 - age) / 0.8;

	vec3 at = born + heading * speed * age * LIFETIME;
	VERTEX = (MODELVIEW_MATRIX * vec4(at, 1.0)).xyz + vec3((UV - 0.5) * SIZE * scale, 0.0);
}

void fragment() {
	float r = length(UV - 0.5) * 2.0;
	float disc = 1.0 - clamp((r - 0.25) / 0.75, 0.0, 1.0); // whole to a quarter of the radius, then fading to the rim
	ALBEDO = COLOUR * ENERGY;
	ALPHA = disc * fade;
}
