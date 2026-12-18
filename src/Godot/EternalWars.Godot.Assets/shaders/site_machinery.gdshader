shader_type spatial;

uniform bool wheel = false;

void vertex() {
	// Each mill has its own phase in a shared batch. Axles are in site_providers.py.
	float phase = TAU * fract(dot(MODEL_MATRIX[3].xz, vec2(0.151, 0.343)));
	float angle = phase + TIME * (wheel ? -0.54 : 0.38) + 0.08 * sin(phase + TIME * 0.78);
	vec2 axis = vec2(cos(angle), sin(angle));
	mat2 turn = mat2(axis, vec2(-axis.y, axis.x));
	if (wheel) {
		vec2 hub = vec2(0.474, 0.457);
		VERTEX.yz = hub + turn * (VERTEX.yz - hub);
		NORMAL.yz = turn * NORMAL.yz;
	} else {
		vec2 hub = vec2(-0.252, 1.373);
		vec2 blade = turn * (VERTEX.xy - hub);
		// The windshaft leans back slightly. Keep the hub fixed at the spindle tip.
		mat2 tilt = mat2(vec2(0.9759, -0.2182), vec2(0.2182, 0.9759));
		VERTEX.x = hub.x + blade.x;
		VERTEX.yz = vec2(hub.y, -0.052) + tilt * vec2(blade.y, VERTEX.z + 0.052);
		NORMAL.xy = turn * NORMAL.xy;
		NORMAL.yz = tilt * NORMAL.yz;
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 0.79;
}
