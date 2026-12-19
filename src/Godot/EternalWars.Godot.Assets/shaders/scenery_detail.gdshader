// Static scenery materials that share the map's distance-selected texture mip levels.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

#include "foliage_surface.gdshaderinc"

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	if (snow_covered || winter_batch || region_finish != 0) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	UV = UV * uv_scale.xy + uv_offset.xy;
}