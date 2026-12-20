// ADR-725. Linear irradiance for unit incident light, and the obscured sky fraction.
global uniform sampler2D map_irradiance : filter_linear, repeat_disable;
global uniform vec4 map_bounce; // incident RGB, inverse probe spacing (zero when off)

void apply_map_irradiance(vec2 position, float up, vec3 diffuse, inout vec3 emitted,
		inout float occlusion, inout float direct) {
	vec2 uv = (position * map_bounce.w + 0.5) / vec2(textureSize(map_irradiance, 0));
	vec4 probe = textureLod(map_irradiance, uv, 0.0);
	// Vertical and downward-facing surfaces see more ground than flat paths.
	float ground = 0.55 - 0.35 * up;
	emitted += diffuse * probe.rgb * map_bounce.rgb * (0.09 * ground * occlusion);
	// Keep the material's existing direct shadow while screening ambient skylight.
	float direct_loss = direct * (1.0 - occlusion);
	occlusion *= 1.0 - 0.36 * probe.a;
	direct = direct_loss / max(0.0001, 1.0 - occlusion);
}
