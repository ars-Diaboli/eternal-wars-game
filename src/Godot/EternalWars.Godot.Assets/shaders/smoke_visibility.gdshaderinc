// Read the level's actual FogView mask. R hides unexplored ground, G veils
// remembered sites. A tile is centred on its integer XZ, with a one-texel border.
uniform sampler2D fog_mask : hint_default_black, filter_linear, repeat_disable;
uniform sampler2D fog_depth : hint_depth_texture, filter_nearest, repeat_disable;

float clear_air(vec2 xz) {
	vec2 uv = (xz + 1.5) / vec2(textureSize(fog_mask, 0));
	vec2 cover = textureLod(fog_mask, uv, 0.0).rg;
	return 1.0 - smoothstep(0.04, 0.5, cover.r + cover.g);
}

// A tall plume can project onto hidden terrain even when its chimney is visible.
// Match the fog pass's depth reconstruction, including the void beyond the map.
float clear_background(vec2 uv, mat4 inv_projection, mat4 inv_view) {
	float depth = textureLod(fog_depth, uv, 0.0).r;
	if (depth <= 0.0) {
		return 0.0;
	}
	vec4 point = inv_projection * vec4(uv * 2.0 - 1.0, depth, 1.0);
	return clear_air((inv_view * vec4(point.xyz / point.w, 1.0)).xz);
}
