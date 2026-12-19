// A local pool on opaque surfaces and up to six points of spray, ash or light.
// Instance RGB is linear light. Alpha stores SiteMotion / 8. Freely culled with the building.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
#include "map_grading.gdshaderinc"
#include "smoke_visibility.gdshaderinc"
#include "mine_cycles.gdshaderinc"
#include "mill_turn.gdshaderinc"
#include "meadow_wind.gdshaderinc"

const int LANTERN = 0;
const int CRYSTAL = 1;
const int VOTIVE = 2;
const int PORTAL = 3;
const int FURNACE = 4;
const int SPRAY = 5;
const int PETALS = 6;

varying flat vec3 source;
varying flat vec3 radiance;
varying flat float radius;
varying flat float fleck;

void vertex() {
	source = MODEL_MATRIX[3].xyz;
	radius = length(MODEL_MATRIX[0].xyz);
	int kind = int(round(COLOR.a * 8.0));
	fleck = UV2.x;
	float visible = clear_air(source.xz);
	vec3 centre = (VIEW_MATRIX * vec4(source, 1.0)).xyz;
	float near_view = 1.0 - smoothstep(13.0, 27.0, -centre.z);
	float clock = site_time(TIME, source.xz);
	vec2 corner = UV * 2.0 - 1.0;
	radiance = COLOR.rgb * visible;
	// Unused quads collapse to a point, including freed CellBatch slots.
	VERTEX = centre;
	if (radius > 0.001 && visible > 0.0) {
		if (fleck < 0.5 && kind != SPRAY) {
			float pulse = 0.93 + 0.07 * sin(clock * 2.7) + 0.04 * sin(clock * 4.9);
			if (kind == CRYSTAL) {
				pulse = 0.8 + 0.28 * sin(clock * 1.21) + 0.09 * cos(clock * 2.14);
			} else if (kind == PORTAL || kind == VOTIVE) {
				pulse = 0.86 + 0.135 * sin(clock * 1.83);
			} else if (kind == FURNACE) {
				pulse = firelight(clock) + 0.54 * pow(max(sin(clock * 2.1), 0.0), 8.0);
			}
			radiance *= pulse * mix(0.42, 1.0, near_view);
			// Cover the front of the sphere. The fragment must hit something inside it.
			VERTEX = centre + vec3(corner, 1.0) * radius;
		} else if (fleck > 0.5 && kind >= VOTIVE && near_view > 0.0) {
			float seed = fract(fleck * 0.618034 + dot(source.xz, vec2(0.347, 0.213)));
			float t = fract(clock * 0.37 + UV2.y);
			float angle = seed * TAU + clock * 1.46;
			float size = 0.041;
			float gain = 1.0;
			vec3 p;
			if (kind == SPRAY) {
				// The lifting paddle breaks the surface of the millrace just forward
				// of bottom dead centre. Six droplets leave in each short burst.
				vec3 hub = source - mat3(MODEL_MATRIX) * vec3(-0.49, 0.074, 0.61);
				float blade = -mill_turn(hub.xz, TIME, true) * (16.0 / TAU);
				t = min(1.0, fract(blade - 0.29 - seed * 0.33) * 1.58);
				p = vec3((seed - 0.5) * (0.51 + 0.17 * t), (0.14 + (0.7 + seed * 0.37) * t) * (1.0 - t),
						0.251 + t * (0.23 + 0.083 * cos(angle)));
				size = 0.042 + 0.017 * seed;
				gain = 1.88;
			} else if (kind == PETALS) {
				// Glints of fallen blossom take the same gust as the canopy. Travel
				// in world space so turning the building cannot reverse the wind.
				float gust = gust_at(source.xz, TIME);
				t = clamp((fract(clock / 7.2) - 0.28 * seed) * 2.37, 0.0, 1.0);
				vec2 drift = BREEZE * (0.18 + t * (0.92 + 0.39 * gust));
				drift += vec2(-BREEZE.y, BREEZE.x) * (0.7 * (seed - 0.5) + 0.16 * sin(angle * 2.1));
				p = vec3(drift.x, 0.26 * sin(PI * t) - 1.09 * t + 0.09 * cos(angle * 3.2), drift.y);
				p = transpose(mat3(MODEL_MATRIX)) * p / max(radius, 0.001);
				size = 0.058;
				gain = (0.29 + 0.72 * abs(cos(3.2 * angle))) * min(1.0, wind_strength);
			} else if (kind == PORTAL) {
				// Ride the tilted lip, with a slight excursion in front of the disc.
				float a = clock * 0.87 + UV2.y * TAU + 0.08 * sin(angle);
				p = vec3(0.26 * cos(a), 0.46 * sin(a) + 0.04, -0.24 * sin(a) + 0.09);
				gain = 1.35;
			} else if (kind == FURNACE) {
				t = clamp((fract(clock / 3.0) - 0.055 * fleck) * 3.2, 0.0, 1.0);
				p = vec3((seed - 0.5) * 0.31 + t * (0.1 * sin(angle) - 0.24),
						t * (0.72 + seed * 0.29), 0.1 * cos(angle));
				size = 0.032;
				gain = 2.35;
			} else {
				// A loose spiral lifts from the folio, leaving the approach clear.
				p = vec3(0.24 * cos(angle), 0.04 + 0.73 * t, 0.17 * sin(angle) - 0.19 * t);
			}
			radiance *= near_view * gain * max(0.0, sin(PI * t));
			vec2 shape = kind == PETALS ? turn(angle * 2.6) * (corner * vec2(0.5, 1.0)) : corner;
			VERTEX = centre + mat3(MODELVIEW_MATRIX) * p + vec3(shape * size * radius, 0.0);
		}
	}
}

void fragment() {
	float depth = textureLod(fog_depth, SCREEN_UV, 0.0).r;
	vec4 hit = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec3 world = (INV_VIEW_MATRIX * vec4(hit.xyz / max(0.00001, hit.w), 1.0)).xyz;
	vec2 corner = UV * 2.0 - 1.0;
	float luminance;
	if (fleck < 0.5) {
		vec3 offset = (source - world) / max(0.001, radius);
		float d2 = dot(offset, offset);
		// Reconstruct the receiving face from depth. A roof between the camera and
		// a lamp stays dark. Tangential light still traces cobbles and rough stone.
		vec3 normal = cross(dFdx(world), dFdy(world));
		normal *= inversesqrt(max(dot(normal, normal), 1e-16));
		vec3 eye = mat3(INV_VIEW_MATRIX) * normalize(VIEW);
		normal *= sign(dot(normal, eye));
		float facing = dot(normal, offset) * inversesqrt(0.0001 + d2);
		float edge = max(0.0, 1.0 - d2);
		float diffuse = edge * edge / (1.0 + 4.8 * d2) * smoothstep(-0.12, 0.84, facing);
		// A small core remains visible in clear air when the receiver is behind it.
		vec3 closest = offset - eye * dot(offset, eye);
		float core = exp(-85.0 * dot(closest, closest)) * smoothstep(-0.03, 0.09, dot(offset, eye));
		luminance = (0.39 * diffuse + 0.19 * core) * (1.0 - smoothstep(0.75, 1.0, dot(corner, corner)));
	} else {
		float d2 = dot(corner, corner);
		luminance = exp(-5.4 * d2) * (1.0 - smoothstep(0.33, 1.0, d2));
	}
	ALBEDO = radiance * luminance;
	ALPHA = depth > 0.0 ? clear_air(world.xz) : 0.0;
	ALBEDO = grade_colour(ALBEDO);
	ALPHA *= 1.0 - map_veil(ALBEDO, hit.xyz / max(0.00001, hit.w), INV_VIEW_MATRIX);
}
