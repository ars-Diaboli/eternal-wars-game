shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;
#include "smoke_visibility.gdshaderinc"
#include "meadow_wind.gdshaderinc"

uniform float regrowth = 0.0;
varying float strength;
varying float glow;
varying flat float beam;

void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz;
	float phase = fract(dot(at.xz, vec2(.337, .193)));
	float seconds = TIME + 38.0 * phase;
	float distance_to_view = length(MODELVIEW_MATRIX[3].xyz);
	strength = clear_air(at.xz) * (1.0 - smoothstep(13.0, 25.0, distance_to_view));
	glow = 0.0;
	beam = 0.0;
	int part = int(round(UV2.x));
	float seed = UV2.y;
	float crank = fract(seconds / 4.0);
	float lift = smoothstep(.18, .64, crank) - smoothstep(.65, .73, crank);
	if (part == 1) {
		VERTEX.y += lift * .204;
	} else if (part == 2) {
		VERTEX.y -= lift * .073 * seed;
	} else if (part == 3) {
		glow = .5 + .21 * (1.0 - lift);
	} else if (part == 4) {
		float angle = seconds * TAU / 20.0;
		float reach = VERTEX.x;
		beam = 1.0;
		strength *= .13 * (1.0 - smoothstep(.12, 1.86, reach));
		VERTEX.xz = mat2(vec2(cos(angle), sin(angle)), vec2(-sin(angle), cos(angle))) * VERTEX.xz;
		VERTEX += vec3(-.414, 1.51 - .17 * reach, -.414);
		glow = .73;
	} else if (part == 5) {
		float t = fract(seconds / 6.0) * 7.0;
		VERTEX.y -= .70 * min(1.0, t * t);
		strength *= 1.0 - smoothstep(.77, 1.0, t);
		glow = .45;
	} else if (part == 6) {
		float t = min(fract(seconds / 30.0 - seed * .027) * 17.0, 1.0);
		float bounce = max(0.0, t - .72) / .28;
		VERTEX += vec3((seed - .375) * t * .46, -min(1.0, t * t / .5184) + .16 * sin(PI * bounce), .39 * t);
		strength *= smoothstep(.0, .13, t) * (1.0 - smoothstep(.89, 1.0, t));
	} else if (part == 7) {
		float t = min(fract(seconds / 15.0 - seed * .085) * 4.2, 1.0);
		float gust = gust_at(at.xz, TIME);
		VERTEX.xz += BREEZE * (t - .5) * 1.47 + vec2(-.21, .53 + seed * .31);
		VERTEX.y += .079 + .142 * abs(sin(9.42 * t + seed));
		strength *= wind_strength * (.33 + gust * .47) * sin(t * PI);
	} else if (part == 8) {
		float growth = smoothstep(.0, .65, regrowth - .35 * seed);
		VERTEX.y *= .21 + .79 * growth;
		VERTEX.x += .093 * VERTEX.y * wind_strength * sin(seconds + seed * TAU);
	}
}

void fragment() {
	if (strength < .003) discard;
	ALBEDO = COLOR.rgb;
	ROUGHNESS = .87;
	EMISSION = COLOR.rgb * glow;
	ALPHA = strength * (beam > .5 ? clear_background(SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX) : 1.0);
}
