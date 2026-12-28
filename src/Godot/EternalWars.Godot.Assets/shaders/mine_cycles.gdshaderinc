// Shared by the mechanism, its cargo and the local effects in the same instance.
// UV2.x identifies the part in tools/mine-models.py. Each period divides TIME's rollover.
const int CART = 2;
const int WHEEL = 3;
const int PULLEY = 4;
const int DRUM = 5;
const int BUCKET = 6;
const int CABLE = 7;
const int BOOM = 8;
const int BASKET = 9;
const int SLING = 10;
const int LOOSE = 11;
const int STONE = 12;
const int LIQUID = 13;
const int EMBER = 14;
const int WICK = 15;
const int WINDING = 16;

float site_time(float seconds, vec2 origin) {
	return seconds + 47.0 * fract(dot(origin, vec2(0.347, 0.213)));
}

// Neutral sites park the mechanism and its load at the same pose.
float machinery_time(float phase, float instance_alpha) {
	return instance_alpha > 0.5 ? phase : 0.0;
}

float cart_run(float clock) {
	float t = mod(clock, 10.0);
	float travel = smoothstep(1.7, 5.0, t) - smoothstep(6.6, 9.7, t);
	float stop = max(t - 4.84, 0.0);
	return 0.948 * (travel - 1.0) + 0.023 * sin(20.0 * stop) * exp(-6.0 * stop);
}

float shaft_lift(float clock) {
	float t = mod(clock, 12.0);
	return 0.819 * (smoothstep(1.0, 5.4, t) - smoothstep(7.0, 11.4, t)) - 0.604;
}

mat2 turn(float a) {
	return mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a)));
}

float crane_angle(float t) {
	return -0.293 * (smoothstep(3.2, 6.4, t) - smoothstep(8.7, 12.0, t));
}

vec3 crane_position(vec3 p, int part, float clock) {
	float t = mod(clock, 15.0);
	vec2 pivot = vec2(1.032, 0.036);
	p.xz = pivot + turn(crane_angle(t)) * (p.xz - pivot);
	if (part != BOOM) {
		float drop = part == SLING ? clamp((1.417 - p.y) / 0.524, 0.0, 1.0) : 1.0;
		float lift = 0.248 * (smoothstep(0.6, 3.6, t) - smoothstep(11.4, 14.5, t))
			- 0.129 * (smoothstep(6.1, 7.3, t) - smoothstep(7.9, 9.1, t));
		float sway = sin(t * 4.1) * (smoothstep(3.0, 5.0, t) - smoothstep(11.0, 14.0, t));
		p += drop * vec3(0.018 * sway, lift, 0.036 * sway);
	}
	return p;
}

float firelight(float t) {
	return 0.8 + 0.105 * sin(t * 8.4) + 0.08 * sin(t * 13.7) + 0.046 * sin(t * 23.2);
}
