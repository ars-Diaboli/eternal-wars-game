// A thin column of grey smoke drifting with the wind, from a town's chimney on the adventure map (ADR-487, ADR-529). One batch instance per
// chimney, at its top; its mesh is PUFFS quads with every corner at the origin, a corner's UV where it lies on its quad and its UV2's x the
// quad's number. Each puff lives LIFETIME seconds, again and again, one after another, from the time and the instance's place: rising within
// 8° of straight up and slowing, taken by the wind, growing, turned its own way, fading in and out; drawn as a soft dot facing the camera,
// lit by nothing.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;

const int PUFFS = 10;
const float LIFETIME = 3.2;
const float SIZE = 0.3;
const vec3 COLOUR = vec3(0.72, 0.7, 0.68);
const float OPACITY = 0.38;
const float SPREAD = 0.1396; // 8° in radians

#include "meadow_wind.gdshaderinc"

varying float fade;
varying vec3 plume_colour;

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

#include "smoke_visibility.gdshaderinc"

void vertex() {
	vec3 origin = MODEL_MATRIX[3].xyz;
	uint place = uint(int(floor(origin.x * 4.0)) * 73856093) ^ uint(int(floor(origin.z * 4.0)) * 19349663) ^ uint(int(floor(origin.y * 4.0)) * 83492791);
	uint state = mixed(place);
	float start = next(state);
	float index = UV2.x;
	float clock = TIME / LIFETIME + start + index / float(PUFFS);
	float age = fract(clock);
	uint life = mixed(mixed(state ^ (uint(index) * 2654435761u)) ^ uint(int(floor(clock)) * 40503));

	float tilt = acos(mix(1.0, cos(SPREAD), next(life)));
	float turn = next(life) * TAU;
	vec3 heading = vec3(sin(tilt) * cos(turn), cos(tilt), sin(tilt) * sin(turn));
	float speed = mix(0.22, 0.32, next(life));
	float damping = mix(0.05, 0.1, next(life));
	float scale = mix(0.7, 1.0, next(life)) * mix(0.4, 2.6, smoothstep(0.0, 1.0, age));
	float angle = next(life) * TAU;
	fade = (age < 0.2 ? age / 0.2 : (1.0 - age) / 0.8) * OPACITY;
	// Town forges supply a translucent tint. Ordinary site chimneys still pass opaque white.
	plume_colour = COLOUR;
	if (COLOR.a < 1.0) {
		plume_colour = COLOR.rgb;
		scale *= mix(0.78, 0.54, age);
		fade *= COLOR.a * (1.0 - smoothstep(0.55, 1.0, age));
	}

	float t = age * LIFETIME;
	float slowing = min(t, speed / damping); // the damping stops the rise, then only the wind carries it
	float gust = 0.74 + 0.42 * gust_at(origin.xz, TIME - t);
	vec2 drift = BREEZE * min(1.6, wind_strength) * gust;
	vec3 at = heading * (speed * slowing - 0.5 * damping * slowing * slowing);
	at.y += 0.09 * t;
	at.xz += drift * t * (0.13 + 0.095 * t);
	fade *= clear_air(origin.xz) * clear_air(origin.xz + at.xz);
	vec2 corner = (UV - 0.5) * SIZE * scale;
	corner = vec2(corner.x * cos(angle) - corner.y * sin(angle), corner.x * sin(angle) + corner.y * cos(angle));
	VERTEX = (MODELVIEW_MATRIX * vec4(at, 1.0)).xyz + vec3(corner, 0.0);
}

void fragment() {
	float r = length(UV - 0.5) * 2.0;
	ALBEDO = plume_colour;
	ALPHA = (1.0 - clamp(r, 0.0, 1.0)) * fade * clear_background(SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
}
