// The five sections share a continuous coordinate along the channel, including mirrored yards.
shader_type spatial;
render_mode cull_disabled;
varying vec2 course;

void vertex() {
	vec3 p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	course = vec2(dot(p, MODEL_MATRIX[0].xyz), VERTEX.z);
}

void fragment() {
	float run = course.x * 18.0 - TIME * 4.3;
	float ripple = sin(run + 1.4 * sin(23.0 * course.y + run * 0.36));
	float wave = sin(1.62 * run - 16.0 * course.y + 0.5 * ripple);
	float crest = smoothstep(0.62, 1.62, ripple + 0.8 * wave);
	vec3 water = mix(vec3(0.024, 0.148, 0.17), vec3(0.17, 0.40, 0.41), 0.52 + 0.43 * ripple);
	ALBEDO = mix(water, vec3(0.71, 0.88, 0.88), crest);
	EMISSION = ALBEDO * 0.28;
	ROUGHNESS = 0.42;
}
