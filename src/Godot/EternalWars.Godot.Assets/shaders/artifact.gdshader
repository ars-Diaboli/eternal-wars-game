// The instance colour carries the hero screen's rarity tint in linear space.
shader_type spatial;
render_mode cull_back;
#include "model_mip.gdshaderinc"

uniform sampler2D paint : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying float pulse;

void vertex() {
	float phase = TIME * 1.85 + dot(MODEL_MATRIX[3].xz, vec2(1.7, 2.3));
	VERTEX.y += 0.029 * sin(phase);
	pulse = 0.86 + 0.14 * sin(phase + 0.55);
}

void fragment() {
	vec3 art = sample_scenery_texture(paint, UV).rgb;
	float grazing = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float rim = smoothstep(0.23, 0.9, grazing);
	ALBEDO = art;
	METALLIC = 0.33;
	ROUGHNESS = 0.52;
	EMISSION = art * 0.39 + COLOR.rgb * pulse * (0.012 + 0.58 * rim);
}
