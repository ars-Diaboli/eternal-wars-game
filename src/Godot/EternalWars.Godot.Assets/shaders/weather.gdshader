// Camera-facing droplets and soft motes. Fade the ones close to the eye so they cannot obscure the map.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

varying float fade;
#include "precipitation.gdshaderinc"
uniform int falling = 0;

void vertex() {
	vec3 center = MODELVIEW_MATRIX[3].xyz;
	float scale = length(MODEL_MATRIX[0].xyz);
	fade = smoothstep(1.0, 3.8, -center.z);
	if (falling != 0) {
		vec2 p = MODEL_MATRIX[3].xz;
		vec2 rate = weather_at(p);
		float band = front(p, TIME);
		fade *= falling == 1 ? rate.r * band : rate.g * (0.44 + 0.56 * band);
	}
	POSITION = PROJECTION_MATRIX * vec4(center + VERTEX * scale, 1.0);
}

void fragment() {
	vec2 from_center = UV * 2.0 - 1.0;
	float mask = 1.0 - smoothstep(0.04, 1.0, dot(from_center, from_center));
	ALBEDO = COLOR.rgb;
	ALPHA = COLOR.a * mask * fade;
}
