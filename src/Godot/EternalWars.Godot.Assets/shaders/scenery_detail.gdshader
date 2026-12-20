// Static scenery materials that share the map's distance-selected texture mip levels.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

// Match the imported standard materials. Anisotropy changes which needles survive
// the alpha cut even at full detail, before a mip limit takes effect.
#define MODEL_FILTER filter_linear_mipmap
#define MODEL_EMISSION
#include "foliage_surface.gdshaderinc"

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	if (snow_covered || winter_batch || region_finish != 0) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	UV = UV * uv_scale.xy + uv_offset.xy;
}
