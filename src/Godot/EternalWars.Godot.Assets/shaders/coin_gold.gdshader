// A broad sky reflection and a narrow highlight keep polished coins legible
// even on maps with no reflection probe. Stamped recesses retain their bronze tint.
shader_type spatial;

varying vec3 local;

void vertex() {
	local = VERTEX;
}

void fragment() {
	vec3 gold = vec3(0.94, 0.475, 0.044);
	float luster = smoothstep(0.13, 0.58, COLOR.g);
	vec3 metal = mix(vec3(0.51, 0.197, 0.019), gold, luster);
	ALBEDO = metal;
	METALLIC = 0.96;
	ROUGHNESS = mix(0.48, 0.385, luster);
	vec3 r = reflect(-VIEW, NORMAL);
	float sky = smoothstep(-0.4, 0.85, r.y);
	float band = r.x + 0.46 * r.y + dot(local, vec3(2.7, 0.35, -1.6));
	float shine = 1.0 - smoothstep(0.0, 0.16, abs(band - 0.36));
	float bevel = pow(max(0.0, dot(r, normalize(vec3(-0.7, 0.6, 0.4)))), 14.0);
	EMISSION = metal * (0.065 + 0.15 * sky + 0.28 * shine)
		+ vec3(1.0, 0.55, 0.12) * (0.32 * bevel + shine * shine * 0.14);
}
