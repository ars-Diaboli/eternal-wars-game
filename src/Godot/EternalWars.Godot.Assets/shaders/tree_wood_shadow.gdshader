// Shadow-only tree batches (ADR-716).
shader_type spatial;
render_mode cull_disabled, unshaded, depth_draw_opaque;

#define TREE_WIND
#include "foliage_motion.gdshaderinc"

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	VERTEX = bend_tree(VERTEX, MODEL_MATRIX, h, INSTANCE_CUSTOM);
}
