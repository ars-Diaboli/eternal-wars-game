// The depth buffer places these faces under the same exploration mask as the land.
shader_type spatial;
render_mode cull_disabled, fog_disabled;
#include "cliff_basalt.gdshaderinc"

uniform sampler2D rock : source_color, filter_linear_mipmap, repeat_enable;
varying vec3 world;
varying vec3 rock_normal;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	rock_normal = MODEL_NORMAL_MATRIX * NORMAL;
}

void fragment() {
	vec3 face = normalize(cross(dFdy(world), dFdx(world)));
	// Soften triangle boundaries but keep the sharp breaks between shelves.
	vec3 n = normalize(mix(face, rock_normal, 0.72 * smoothstep(0.0, 0.55, dot(face, rock_normal))));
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
	// Light the fractured perimeter from the same moving sun as the adjoining terrain.
	vec3 chipped = normalize(n + vec3(0.35 * (grain - 0.5), 0.68 * (fissure - 0.2), -0.36 * joint));
	NORMAL = (VIEW_MATRIX * vec4(chipped, 0.0)).xyz;
	ROUGHNESS = 0.89;
	SPECULAR = 0.16;
	float cap = (1.0 - smoothstep(0.04, 0.24, depth)) * w.y;
	ALBEDO = cliff_basalt(grain, fissure, 0.50 + UV.y, iron, joint, cap) * (1.0 - 0.93 * smoothstep(0.45, 5.2, depth));
}
