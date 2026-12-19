shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
#include "smoke_visibility.gdshaderinc"

uniform bool rider = false;
uniform bool hidden = false;
varying flat vec3 centre;
varying flat float visibility;

void vertex() {
	centre = MODELVIEW_MATRIX[3].xyz;
	visibility = hidden ? 0.0 : clear_air(MODEL_MATRIX[3].xz);
	visibility *= 1.0 - smoothstep(25.0, 40.0, -centre.z);
	POSITION = PROJECTION_MATRIX * vec4(centre + vec3(VERTEX.xy, 0.0), 1.0);
}

void fragment() {
	vec4 clip = PROJECTION_MATRIX * vec4(centre, 1.0);
	vec2 uv = clip.xy / clip.w * 0.5 + 0.5;
	float depth = textureLod(fog_depth, uv, 0.0).r;
	vec4 hit = INV_PROJECTION_MATRIX * vec4(uv * 2.0 - 1.0, depth, 1.0);
	// Leave room for the rider or the entrance's own door frame.
	float cover = smoothstep(0.78, 1.24, hit.z / hit.w - centre.z);
	vec2 p = abs(UV - 0.5);
	float d = rider ? abs(p.x + p.y - 0.28) : abs(length(p) - 0.26);
	float aa = clamp(fwidth(d), 0.025, 0.12);
	float ink = 1.0 - smoothstep(0.055, 0.055 + aa, d);
	ALBEDO = mix(vec3(0.023, 0.016, 0.012), rider ? vec3(1.0, 0.78, 0.22) : vec3(0.96, 0.87, 0.61), ink);
	ALPHA = visibility * cover * (1.0 - smoothstep(0.125, 0.125 + aa, d));
}
