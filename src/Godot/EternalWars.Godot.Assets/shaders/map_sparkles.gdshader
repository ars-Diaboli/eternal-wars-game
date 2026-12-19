// Slow sparkles in the artifact tier's accent colour (ADR-587). One batch instance per
// pickup, at the middle of the box the sparkles rise from. SPARKLES quads plus a backlight, a corner's UV where it
// lies on its quad and its UV2's x the quad's number. Each sparkle lives LIFETIME seconds, again and again, from the time and the instance's
// place: born in the box, rising slowly within 15° of straight up, swelling and shrinking twice, fading in and out; drawn as a glowing dot
// facing the camera, added onto what lies behind it (the bloom takes it).
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "map_grading.gdshaderinc"

const int SPARKLES = 4;
const float LIFETIME = 1.6;
const float SIZE = 0.07;
const vec3 EXTENTS = vec3(0.32, 0.15, 0.32);
const float ENERGY = 2.947; // the glowing effects' albedo of 1.6 (sRGB), as light
const float SPREAD = 0.2618; // 15° in radians
const float JITTER = 0.6; // how far a sparkle's birth strays from its even share of the life

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
varying float fade;
varying flat float backlight;
varying flat vec3 centre;
varying flat float height;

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
	backlight = step(float(SPARKLES), index);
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
	float unit = length(MODEL_MATRIX[0].xyz);
	if (backlight > 0.5) {
		// Cover the front of the volume. The scene depth ends each ray at the first solid surface.
		centre = MODELVIEW_MATRIX[3].xyz;
		height = COLOR.a;
		VERTEX = centre + vec3((UV - 0.5) * 2.45, 0.96) * unit;
		fade = 0.88 + 0.12 * sin(TIME * 1.85 + dot(origin.xz, vec2(1.7, 2.3)));
	} else {
		VERTEX = (MODELVIEW_MATRIX * vec4(at, 1.0)).xyz + vec3((UV - 0.5) * SIZE * scale * unit, 0.0);
	}
}

// World-space offsets from the artifact. A soft plume fills the air above a
// wider pool on the actual terrain, including the sloped edges of the tile.
float radiance(vec3 start, vec3 ray, float reach, vec3 surface) {
	float radial = dot(surface.xz, surface.xz);
	float ground = 0.115 * exp(-10.0 * radial) * (1.0 - smoothstep(0.04, 0.22, abs(surface.y + height)));
	float mist = 0.0;
	const int STEPS = 10;
	float stride = reach / float(STEPS);
	for (int i = 0; i < STEPS; i++) {
		vec3 p = start + ray * ((float(i) + 0.5) * stride);
		float radius2 = dot(p.xz, p.xz);
		float plume = exp(-14.0 * radius2 - 9.0 * p.y * p.y);
		float shaft = exp(-38.0 * radius2 - 19.0 * (p.y + 0.2) * (p.y + 0.2));
		mist += 0.17 * plume + 0.22 * shaft;
	}
	return ground + mist * stride;
}

void fragment() {
	ALBEDO = COLOR.rgb * ENERGY;
	if (backlight > 0.5) {
		float depth = texture(depth_texture, SCREEN_UV).r;
		vec4 hit = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
		vec3 end_view = hit.xyz / max(hit.w, 0.00001);
		mat3 to_world = mat3(INV_VIEW_MATRIX);
		vec3 start = to_world * (VERTEX - centre);
		vec3 delta = to_world * (end_view - VERTEX);
		float reach = length(delta);
		float light = radiance(start, delta / max(0.00001, reach), min(reach, 1.65), start + delta);
		// Keep the front engraving clear where the ray stops on the artifact itself.
		float behind = smoothstep(-0.02, 0.17, centre.z - end_view.z);
		float below = smoothstep(0.24, 0.4, -(start.y + delta.y));
		// Off-axis camera rays can still cross the plume at the edge of its quad.
		float edge = 1.0 - smoothstep(0.65, 1.0, length(UV * 2.0 - 1.0));
		ALPHA = light * fade * max(behind, below) * edge;
	} else {
		float r = length(UV - 0.5) * 2.0;
		ALPHA = (1.0 - smoothstep(0.25, 1.0, r)) * fade;
	}
	ALBEDO = grade_colour(ALBEDO);
	ALPHA *= 1.0 - map_veil(ALBEDO, VERTEX, INV_VIEW_MATRIX);
}
