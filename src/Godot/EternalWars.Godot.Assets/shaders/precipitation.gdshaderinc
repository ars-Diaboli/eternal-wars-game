// Storm bands travel in the same direction as the particle wind. The trailing
// edge supplies a short drying interval without accumulating frame history.
uniform sampler2D precipitation : hint_default_black, filter_linear, repeat_disable;

vec2 weather_at(vec2 p) {
	vec2 uv = (p + 0.5) / vec2(textureSize(precipitation, 0));
	if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) {
		return vec2(0.0);
	}
	return textureLod(precipitation, uv, 0.0).rg;
}

float front(vec2 p, float seconds) {
	float wave = dot(p, vec2(0.39, 0.14)) - seconds * 0.32;
	float curl = sin(dot(p, vec2(0.13, -0.55)) - seconds * 0.06);
	return smoothstep(-0.74, 0.57, sin(wave + 0.83 * curl) + 0.24 * sin(2.1 * wave + curl));
}
