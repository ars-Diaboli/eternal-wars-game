// Small, instanced billboards. No particle nodes or lights are needed per mine.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "mine_cycles.gdshaderinc"

const int DUST = 20;
const int SMOKE = 21;
const int VAPOR = 22;
const int TRACE = 23;
const int LANTERN = 24;
const int FIRE = 25;
const int SPARK = 26;

varying vec4 tint;
varying float curl;

#include "smoke_visibility.gdshaderinc"

void vertex() {
	int part = int(round(UV2.x));
	float seed = UV2.y;
	float noise = fract(17.37 * seed + 0.172);
	float clock = site_time(TIME, MODEL_MATRIX[3].xz);
	vec2 corner = UV - 0.5;
	vec3 center = VERTEX - vec3(corner.x, 0.0, corner.y) * 0.14;
	float visible = clear_air((MODEL_MATRIX * vec4(center, 1.0)).xz);
	float size = 0.0;
	curl = 0.0;
	tint = vec4(0.0);
	if (part == SMOKE || part == VAPOR || part == TRACE) {
		bool smoke = part == SMOKE;
		float t = fract(clock / (smoke ? 3.2 : 2.4) + seed);
		float phase = mod(clock + floor(seed + 0.001) * 3.6, 7.2);
		float breath = smoothstep(0.0, 0.84, phase) - smoothstep(1.7, 3.55, phase);
		float opacity = smoke ? 0.235 : breath * (part == TRACE ? 0.22 : 0.33);
		tint.rgb = smoke ? vec3(0.73, 0.732, 0.721) : vec3(0.88, 0.823, 0.449);
		tint.a = opacity * smoothstep(0.0, 0.19, t) * (1.0 - smoothstep(0.28, 1.0, t));
		float drift = 0.11 * sin(3.1 * clock + t * 7.2) + 0.18 * (noise - 0.5);
		center += t * vec3(drift - t * 0.73, 1.14, -0.26 + 0.14 * cos(clock + seed * 31.0))
				* (smoke ? 1.0 : 0.63);
		size = (smoke ? 0.24 : 0.18) + t * (0.62 + noise * 0.31);
		curl = 2.0 * clock + seed * 31.0;
	} else if (part == DUST) {
		float t = clamp((mod(clock, 10.0) - 4.77 - 0.31 * noise) / 1.08, 0.0, 1.0);
		center += t * vec3(sign(center.x) * (0.16 + 0.17 * noise), 0.26, 0.28 * seed);
		size = 0.12 + t * 0.38;
		tint = vec4(0.66, 0.48, 0.31, 0.41 * sin(PI * t));
		curl = t * 3.0 + seed * 33.0;
	} else if (part == SPARK) {
		float t = clamp(mod(clock + seed * 4.3, 5.0) * 1.31, 0.0, 1.0);
		center += vec3((noise - 0.5) * 0.178 + 0.073 * sin(t * 5.0), t * (0.36 + seed * 0.26), t * 0.075);
		size = 0.044;
		tint = vec4(2.4, 0.74, 0.078, sin(PI * t));
	} else if (part == FIRE || part == LANTERN) {
		size = part == LANTERN || seed > 0.9 ? 0.61 : 0.32;
		tint = vec4(1.42, part == FIRE ? 0.235 : 0.54, 0.041, 0.25 * firelight(clock + seed));
	}
	tint.a *= visible * clear_air((MODEL_MATRIX * vec4(center, 1.0)).xz);
	vec4 point = MODELVIEW_MATRIX * vec4(center, 1.0);
	point.xy += corner * size * step(0.003, tint.a);
	POSITION = PROJECTION_MATRIX * point;
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	if (UV2.x < 23.5) {
		p += 0.125 * sin(6.5 * p.yx + curl) + 0.058 * sin(13.0 * p + curl * 1.46);
	}
	float falloff = max(0.0, 1.0 - dot(p, p));
	ALBEDO = tint.rgb;
	ALPHA = tint.a * clear_background(SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX)
		* falloff * falloff * (1.0 - smoothstep(0.74, 1.0, length(UV * 2.0 - 1.0)));
}
