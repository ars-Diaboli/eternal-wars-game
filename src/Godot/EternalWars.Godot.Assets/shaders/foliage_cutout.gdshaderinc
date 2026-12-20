#ifndef MODEL_FILTER
#define MODEL_FILTER filter_linear_mipmap_anisotropic
#endif
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, MODEL_FILTER, repeat_enable, hint_default_white;
#include "model_mip.gdshaderinc"
uniform bool use_vertex_colour = false;
uniform float alpha_scissor = 0.0; // 0: opaque
uniform vec3 uv_scale = vec3(1.0, 1.0, 1.0);
uniform vec3 uv_offset = vec3(0.0);
uniform bool cull_backfaces = false;
uniform bool cull_frontfaces = false;

// Only calibrated leaves supply these scales. The same cutout casts and draws.
uniform vec4 leaf_mips_1_4 = vec4(0.0);
uniform vec4 leaf_mips_5_8 = vec4(0.0);

float leaf_scale(int level) {
	if (level == 0) { return 1.0; }
	if (level <= 4) { return leaf_mips_1_4[level - 1]; }
	return leaf_mips_5_8[level - 5];
}

vec4 sample_foliage_albedo(vec2 uv) {
	vec4 texel = sample_scenery_texture(albedo_texture, uv);
	if (leaf_mips_1_4.x > 0.0) {
		// Respect the same texture floor as the RGB sample. Keep the original mip
		// at full detail, then blend corrections through trilinear transitions.
		ivec2 size = textureSize(albedo_texture, 0);
		float first = ceil(log2(float(max(size.x, size.y)) / max(scenery_texture_side, 1.0)));
		float level = clamp(max(textureQueryLod(albedo_texture, uv).x, first), 0.0, 8.0);
		int lo = int(level);
		float scale = mix(leaf_scale(lo), leaf_scale(min(lo + 1, 8)), fract(level));
		texel.a = min(1.0, texel.a * scale);
	}
	return texel;
}
