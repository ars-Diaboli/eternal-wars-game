shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, skip_vertex_transform;

uniform vec4 owner_color : source_color;
uniform int style;
const int REEDS = 0;
const int LINES = 1;
const int EMBERS = 2;
const int STARS = 4;
varying float phase;

void vertex() {
	VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	phase = UV2.x * 2.4;
	// Sprite zero is the ground plane. Expand the others in view space.
	if (UV2.x > 0.0) {
		float beat = sin(TIME * 2.6 + phase);
		if (style == STARS) {
			float rise = fract(TIME * 0.23 + UV2.x * 0.618);
			VERTEX.y += rise * 0.84;
			VERTEX.x += beat * 0.045;
			VERTEX.xy += UV * (0.089 + 0.029 * beat) * sin(PI * rise);
		} else {
			float height = style == REEDS ? 0.35 : 0.21;
			height *= 1.0 + 0.23 * beat + 0.27 * cos(phase);
			VERTEX.xy += vec2(UV.x * 0.105, (UV.y + 0.6) * height * 0.625);
		}
	}
}

// A branching seam in each angular sector. Animate the light, keeping the cracks fixed.
float ley_lines(vec2 p) {
	float r = length(p);
	float sector = atan(p.y, p.x) * 8.0 / TAU;
	float seed = floor(sector + 0.5) * 2.35619;
	float offset = fract(sector + 0.5) - 0.5;
	float bend = 0.09 * sin(19.0 * r + seed) + 0.035 * sin(39.0 * r - seed);
	float trunk = offset + bend;
	float fork = abs(trunk - 0.73 * (r - 0.52) + 0.026 * sin(r * 53.0));
	float d = min(abs(trunk), fork + max(0.52 - r, 0.0)) * r;
	float pulse = 0.85 + 0.15 * cos(10.0 * r - TIME * 3.0);
	float pixel = clamp(fwidth(d), 0.01, 0.06);
	float core = 1.0 - smoothstep(0.0, 0.026 + 0.65 * pixel, d);
	return (core + 0.48 * exp(-d * 14.0)) * pulse
		* smoothstep(0.08, 0.32, r) * (1.0 - smoothstep(0.75, 1.0, r));
}

float mist(vec2 p) {
	float t = TIME * 0.85;
	vec2 drift = p + 0.09 * sin(p.yx * 6.0 + t) + 0.045 * cos(p * 11.0 - t);
	float cloud = 0.64 + 0.20 * sin(drift.x * 12.0 + t) + 0.16 * cos(drift.y * 17.0 - t);
	float edge = 1.0 - smoothstep(0.55, 1.0, length(p));
	return cloud * edge * smoothstep(0.08, 0.47, length(p)) * (1.0 - smoothstep(0.58, 1.05, length(drift)));
}

void fragment() {
	float light;
	if (UV2.x < 0.5) {
		light = style == LINES ? ley_lines(UV) : mist(UV);
	} else if (style == STARS) {
		vec2 p = abs(UV);
		light = exp(-length(p) * 3.6) + exp(-min(p.x, p.y) * 10.0 - max(p.x, p.y) * 1.65);
	} else {
		float y = (UV.y + 0.6) * 0.625;
		float x = UV.x;
		float width = 0.15;
		if (style == EMBERS) {
			x += 0.34 * y * sin(9.0 * y - TIME * 5.0 + phase);
			width = 0.12 + 0.28 * exp(-18.0 * (y - 0.12) * (y - 0.12));
		}
		float core = exp(-x * x / (width * width)) * (1.0 - smoothstep(0.0, 1.0, y));
		light = (core + 0.62 * exp(-4.0 * length(vec2(x, y)))) * smoothstep(-0.25, 0.0, y);
	}
	float highlight = smoothstep(0.65, 1.45, light);
	ALBEDO = mix(owner_color.rgb * 1.65, vec3(2.0), highlight * 0.75);
	ALPHA = smoothstep(0.02, 0.85, light);
	if (UV2.x < 0.5 && style != LINES) {
		ALPHA *= 0.72;
	}
}
