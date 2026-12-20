#ifndef MODEL_FILTER
#define MODEL_FILTER filter_linear_mipmap_anisotropic
#endif
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, MODEL_FILTER, repeat_enable, hint_default_white;
instance uniform float scenery_texture_side = 1024.0;
uniform bool use_vertex_colour = false;
uniform float alpha_scissor = 0.0; // 0: opaque
uniform vec3 uv_scale = vec3(1.0, 1.0, 1.0);
uniform vec3 uv_offset = vec3(0.0);
uniform bool cull_backfaces = false;
uniform bool cull_frontfaces = false;

vec4 sample_scenery_texture(sampler2D source, vec2 uv) {
	ivec2 size = textureSize(source, 0);
	float source_side = float(max(size.x, size.y));
	if (source_side <= scenery_texture_side) {
		return texture(source, uv);
	}
	// A floor, not a bias: keep the native footprint on distant surfaces, and
	// stop even a magnified texel from fetching a finer level than this batch.
	float first = ceil(log2(source_side / max(scenery_texture_side, 1.0)));
	vec2 dx = dFdx(uv);
	vec2 dy = dFdy(uv);
	if (textureQueryLod(source, uv).x < first) {
		return textureLod(source, uv, first);
	}
	return textureGrad(source, uv, dx, dy);
}
