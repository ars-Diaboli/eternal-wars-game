// Four depth-tested layers between the logs. Additive light lets the hottest
// overlaps turn yellow while the trailing edges fade through orange to red.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

varying vec3 local;
varying float phase;

float hash(vec2 p) {
	vec3 q = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float noise2(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1,0)), f.x),
			   mix(hash(i + vec2(0,1)), hash(i + vec2(1,1)), f.x), f.y);
}

void vertex() {
	local = VERTEX;
	phase = dot(MODEL_MATRIX[3].xz, vec2(3.5, 1.7));
	// Keep the flame sheets upright and broadside when the map camera turns.
	vec3 eye = normalize(INV_VIEW_MATRIX[2].xyz * mat3(MODEL_MATRIX));
	vec2 front = normalize(eye.xz + vec2(0.0, 0.0001));
	// Lean the upper plume slightly away from the viewer to compensate for foreshortening.
	VERTEX.xz = vec2(front.y, -front.x) * local.x + front * (local.z - 0.19 * local.y);
}

void fragment() {
	float t = TIME + phase;
	float layer = local.z * 10.0;
	float h = (local.y - 0.028) / 0.87;
	float edge = smoothstep(0.06, 0.14, abs(local.z));
	float y = h * (1.0 + edge * 0.65);
	float x = local.x * 3.2;
	float seed = phase + 13.7 * layer;

	// Advect the folds upward. Wider bends carry the smaller turbulent curls.
	vec2 flow = vec2(x * 2.8 + seed, y * 3.6 - t * 2.75);
	float bend = noise2(flow * 0.63) - 0.5;
	float u = x + (0.19 + y * 0.58) * bend + 0.09 * y * sin(5.0*y - 2.9*t);
	flow.x += bend * 1.6 + 0.12 * sin(y * 16.0 - t * 5.2 + layer);
	float folds = noise2(flow * vec2(2.45, 1.3));
	float detail = noise2(flow * 4.7 + folds * 1.8);
	float heat = 0.76 - y * 0.98 - abs(u) * 0.85
		+ (folds - 0.5) * 0.72 + (detail - 0.5) * 0.29;
	float fade = smoothstep(0.0, 0.21, h) * (1.0 - smoothstep(0.82, 0.99, y))
		* (1.0 - smoothstep(0.67, 1.04, abs(x)));
	float tongue = smoothstep(0.09, 0.17, heat);
	vec3 fire = mix(vec3(1.05, 0.045, 0.002), vec3(1.5, 0.32, 0.009),
					smoothstep(0.13, 0.43, heat));
	fire += vec3(0.65, 0.75, 0.17) * smoothstep(0.42, 0.79, heat);
	fire *= tongue * (1.0 - 0.74 * edge);
	fire += vec3(0.23, 0.027, 0.001) * smoothstep(-0.15, 0.28, heat);

	// Stagger the embers, each following a slightly different rising arc.
	vec2 grid = vec2(x * 4.0, h * 2.8 - t * 1.46) + seed;
	float id = hash(floor(grid));
	vec2 spark = fract(grid) - vec2(0.5 + 0.24 * sin(4.0*t + 71.0*id), 0.18 + 0.64 * fract(id * 41.0));
	float fleck = 1.0 - smoothstep(0.014, 0.057, length(spark * vec2(1.0, 0.73)));
	float sparks = fleck * step(0.67, id) * smoothstep(0.15, 0.39, h)
		* (1.0 - smoothstep(0.62, 0.96, h)) * (1.0 - smoothstep(0.55, 0.96, abs(x)));
	ALBEDO = fire * fade + vec3(2.7, 0.84, 0.08) * sparks;
	ALPHA = 1.0;
}
