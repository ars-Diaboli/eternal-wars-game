// One outward-facing skin keeps the mercury visible through the blown glass.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;

varying vec3 local;

void vertex() {
	local = VERTEX;
}

void fragment() {
	float rim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float fresnel = rim * rim * rim;
	float lip = smoothstep(0.546, 0.565, local.y);
	float neck = smoothstep(0.38, 0.477, local.y);

	// A strip of sky bends over the shoulder and repeats in the thick lip.
	// Small variations in the glass soften the outline of its reflection.
	vec3 reflected = reflect(-VIEW, NORMAL);
	float streak = reflected.x + 0.31 * reflected.y + 0.59
		+ 0.026 * sin(dot(local, vec3(48.0, 55.0, 26.0)));
	float width = max(fwidth(streak), 0.04);
	float sky = (1.0 - smoothstep(0.05, 0.09 + width, abs(streak)))
		* smoothstep(-0.2, 0.4, reflected.z) * smoothstep(-0.25, 0.23, reflected.y);

	ALBEDO = COLOR.rgb * mix(0.52, 0.16, rim);
	ROUGHNESS = 0.13;
	SPECULAR = 0.65;
	EMISSION = vec3(0.82, 0.97, 1.0) * (0.85 * sky + 0.38 * fresnel + 0.08 * lip);
	ALPHA = min(0.90, 0.12 + 0.13 * neck + 0.18 * lip + 0.58 * rim * rim + 0.52 * sky);
}
