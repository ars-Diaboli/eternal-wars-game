// The depth buffer places these faces under the same exploration mask as the land.
shader_type spatial;
render_mode cull_disabled, fog_disabled;

uniform sampler2D rock : source_color, filter_linear_mipmap, repeat_enable;
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 n = normalize(cross(dFdy(world), dFdx(world)));
	vec3 w = pow(abs(n), vec3(4.0));
	w /= max(dot(w, vec3(1.0)), 0.0001);
	// Use a broader scale on walls so the stone joints read at strategy zoom.
	vec3 p = world * vec3(0.19, 0.095, 0.19);
	vec3 stone = texture(rock, p.zy).rgb * w.x + texture(rock, p.xz).rgb * w.y + texture(rock, p.xy).rgb * w.z;
	float fissure = texture(rock, world.xz * 0.58 + world.y * 0.032).r;
	float grain = smoothstep(0.038, 0.35, stone.r);
	float depth = UV.x;
	float bed = depth + 0.065 * sin(world.x * 2.4 + world.z) + 0.17 * (fissure - 0.2);
	float iron = (1.0 - smoothstep(0.07, 0.18, abs(bed - 0.77))) * smoothstep(0.09, 0.29, stone.r);
	float joint = 1.0 - smoothstep(0.02, 0.085, abs(bed - 0.5));
	vec3 basalt = mix(vec3(0.019, 0.021, 0.031), vec3(0.129, 0.134, 0.15), grain);
	vec3 face = mix(basalt, vec3(0.24, 0.096, 0.026), iron);
	face *= (0.53 + 1.55 * fissure) * (1.0 - 0.76 * joint);
	// Light the fractured perimeter from the same moving sun as the adjoining terrain.
	vec3 chipped = normalize(n + vec3(0.35 * (grain - 0.5), 0.68 * (fissure - 0.2), -0.36 * joint));
	NORMAL = (VIEW_MATRIX * vec4(chipped, 0.0)).xyz;
	ROUGHNESS = 0.89;
	SPECULAR = 0.16;
	float occlusion = smoothstep(0.035, 0.25, fissure) * 0.58 + 0.42;
	float shade = (0.50 + UV.y) * occlusion;
	float cap = (1.0 - smoothstep(0.04, 0.24, depth)) * w.y;
	ALBEDO = (face * shade + vec3(0.048, 0.038, 0.029) * cap) * (1.0 - 0.93 * smoothstep(0.45, 5.2, depth));
}
