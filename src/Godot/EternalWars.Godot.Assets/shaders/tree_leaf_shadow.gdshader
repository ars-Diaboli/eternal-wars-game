// Shadow-only tree batches (ADR-716).
shader_type spatial;
render_mode cull_disabled, unshaded, depth_draw_opaque;

#define TREE_WIND
#include "foliage_motion.gdshaderinc"
#include "foliage_cutout.gdshaderinc"

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	VERTEX = bend_tree(VERTEX, MODEL_MATRIX, h);
	UV = UV * uv_scale.xy + uv_offset.xy;
}

void fragment() {
	if ((cull_backfaces && !FRONT_FACING) || (cull_frontfaces && FRONT_FACING)) {
		discard;
	}
	float alpha = albedo.a * sample_scenery_texture(albedo_texture, UV).a;
	if (use_vertex_colour) {
		alpha *= COLOR.a;
	}
	if (alpha < alpha_scissor) {
		discard;
	}
}
