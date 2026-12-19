shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

uniform sampler2D footprints : filter_linear, repeat_disable;
uniform sampler2D scene_color : hint_screen_texture, filter_linear, repeat_disable;
uniform float daylight;
varying flat int kind;
varying float seed;
varying float strength;

void vertex() {
	kind = int(round(INSTANCE_CUSTOM.r));
	seed = INSTANCE_CUSTOM.g;
	strength = INSTANCE_CUSTOM.b;
	vec2 origin = MODEL_MATRIX[3].xz;
	vec3 marks = textureLod(footprints, (origin + 0.5) / vec2(textureSize(footprints, 0)), 0.0).rgb;
	strength *= 1.0 - smoothstep(0.08, 0.5, marks.r + marks.b);
	if (kind == 5) { strength *= smoothstep(0.12, 0.6, marks.g); }
	vec2 size = kind == 1 ? vec2(0.84, 1.15) : (kind == 3 ? vec2(1.95, 0.35) : vec2(0.94, 0.61));
	if (kind == 2 || kind == 5) {
		size = vec2(1.35, 2.15);
		strength *= daylight;
	}
	vec4 point = MODELVIEW_MATRIX[3];
	point.xy += vec2(UV.x - 0.5, 1.0 - UV.y) * size;
	point.z += 0.04;
	POSITION = PROJECTION_MATRIX * point;
}

void fragment() {
	float t = TIME + seed * 91.0;
	float y = 1.0 - UV.y;
	float x = UV.x - 0.5;
	float life = smoothstep(0.0, 0.27, y) * (1.0 - smoothstep(0.57, 1.0, y));
	float pulse = 0.5 + 0.5 * sin(t * 0.48);
	float alpha = 0.0;
	vec3 color = vec3(0.0);
	if (kind == 1) {
		x -= 0.11 * sin(t * 0.85 + 2.0 * y) + 0.072 * sin(y * 16.0 - 4.0 * t);
		float plume = 1.0 - smoothstep(0.0, 0.07 + 0.23 * y, abs(x));
		alpha = 0.19 * plume * smoothstep(0.58, 0.98, pulse) * (0.76 + 0.24 * sin(36.0 * y - 6.0 * t + x * 10.0));
		color = vec3(0.75, 0.48, 0.23);
	} else if (kind == 3) {
		float wisp = sin(11.0 * x - 0.7 * t) + 0.52 * cos(24.0 * x - t);
		alpha = 0.065 * (0.32 + 0.68 * pulse) * (1.0 - smoothstep(0.04, 0.41, abs(y - 0.48 + 0.12 * wisp)));
		color = vec3(0.49, 0.66, 0.76);
	} else if (kind == 4) {
		vec2 offset = vec2(sin(22.0 * y - 4.1 * t + sin(14.0 * x)), 0.33 * cos(19.0 * x + 3.0 * t));
		color = textureLod(scene_color, SCREEN_UV + offset / VIEWPORT_SIZE, 0.0).rgb;
		alpha = 0.36;
	} else {
		float ray = x + 0.48 * (y - 0.5) + 0.036 * sin(t * 0.6);
		float shaft = 1.0 - smoothstep(0.018, 0.17 - 0.08 * y, abs(ray));
		shaft += 0.52 * (1.0 - smoothstep(0.0, 0.052, abs(ray - 0.17)));
		alpha = 0.054 * shaft * pulse;
		color = vec3(1.0, 0.83, 0.49);
	}
	ALBEDO = color;
	ALPHA = alpha * strength * life * (1.0 - smoothstep(0.28, 0.5, abs(UV.x - 0.5)));
}
