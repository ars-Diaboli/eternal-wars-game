shader_type spatial;
#include "mine_cycles.gdshaderinc"

varying float light;

void vertex() {
	int part = int(round(UV2.x));
	float clock = site_time(TIME, MODEL_MATRIX[3].xz);
	bool operating = COLOR.a > 0.5;
	if (!operating) {
		clock = 0.0;
	}
	light = 0.0;
	if (part == CART || part == WHEEL) {
		float dz = cart_run(clock);
		if (part == WHEEL) {
			vec2 axle = vec2(0.279, 0.535);
			mat2 roll = turn(dz / 0.143);
			VERTEX.yz = axle + roll * (VERTEX.yz - axle);
			NORMAL.yz = roll * NORMAL.yz;
		}
		VERTEX.z += dz;
	} else if (part >= PULLEY && part <= CABLE || part == WINDING) {
		float lift = shaft_lift(clock);
		if (part == PULLEY) {
			vec2 hub = vec2(-0.692, 0.989);
			mat2 spin = turn(-lift / 0.244);
			VERTEX.xy = hub + spin * (VERTEX.xy - hub);
			NORMAL.xy = spin * NORMAL.xy;
		} else if (part == DRUM) {
			vec2 hub = vec2(0.421, 0.028);
			mat2 spin = turn(lift / 0.174);
			VERTEX.yz = hub + spin * (VERTEX.yz - hub);
			NORMAL.yz = spin * NORMAL.yz;
		} else if (part == WINDING) {
			UV.x = 14.0 * (VERTEX.x - lift * 0.9);
		} else {
			float weight = part == BUCKET ? 1.0 : step(VERTEX.y, 0.84);
			VERTEX.y += lift * weight;
		}
	} else if (part >= BOOM && part <= SLING) {
		VERTEX = crane_position(VERTEX, part, clock);
		NORMAL.xz = turn(crane_angle(mod(clock, 15.0))) * NORMAL.xz;
	} else if (part == LOOSE) {
		float length_down = max(UV2.y - VERTEX.y, 0.0);
		VERTEX.xz += length_down * vec2(0.14 * sin(2.6 * clock) + 0.065 * sin(1.1 * clock),
				0.07 * sin(1.7 * clock));
	} else if (part == STONE) {
		// Once per gust, tiny fragments settle on the fallen boards.
		float t = clamp((mod(clock, 12.0) - 4.0 - 0.67 * UV2.y) * 1.2, 0.0, 1.0);
		if (t <= 0.0) {
			VERTEX.y -= 2.0;
		}
		float fall = min(1.0, t * 1.56);
		VERTEX.y += 0.58 * (1.0 - fall * fall) + 0.098 * max(0.0, sin((t - 0.64) * 8.73)) * step(0.64, t);
		VERTEX.xz -= vec2(0.16 * UV2.y, 0.384) * (1.0 - t);
	} else if (operating && (part == EMBER || part == WICK)) {
		light = firelight(clock + UV2.y);
	}
}

void fragment() {
	int part = int(round(UV2.x));
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 0.73;
	if (part == EMBER || part == WICK) {
		EMISSION = (part == WICK ? vec3(2.4, 1.08, 0.19) : vec3(1.42, 0.245, 0.02)) * light;
	} else if (part == WINDING) {
		ALBEDO *= 0.98 + 0.45 * sin(TAU * UV.x);
	}
}
