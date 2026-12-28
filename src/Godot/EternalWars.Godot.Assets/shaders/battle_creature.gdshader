// One opaque, skinned surface. Vertex colours are linear. UV.x selects a finish.
shader_type spatial;
render_mode cull_disabled;
instance uniform float battle_flash = 0.0;
instance uniform vec3 heraldry = vec3(1.0);
const float glow = 1.0;

#include "creature_paint.gdshaderinc"
