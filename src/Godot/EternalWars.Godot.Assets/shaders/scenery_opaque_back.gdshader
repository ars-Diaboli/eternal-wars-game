shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

#define OPAQUE_SCENERY
#define SCENERY_BACKFACE_TEST
#include "scenery_detail.gdshaderinc"
