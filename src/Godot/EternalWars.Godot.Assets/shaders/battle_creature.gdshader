// One opaque, skinned surface. Vertex colours are linear. UV.x selects a finish.
shader_type spatial;
render_mode cull_disabled;
instance uniform float battle_flash = 0.0;
instance uniform vec3 heraldry = vec3(1.0);
instance uniform float metres_per_unit = 1.0;
const float glow = 1.0;

void vertex() {
    vec3 p = VERTEX / metres_per_unit;
    float phase = TIME * 2.45 + dot(MODEL_MATRIX[3].xz, vec2(3.21, 1.53));
    float high = metres_per_unit * smoothstep(0.20, 0.80, p.y);
    VERTEX.y += high * (0.011 * sin(phase) + 0.005 * sin(phase + p.z * 6.0));
    VERTEX.x += high * 0.008 * cos(phase + p.z * 5.0);
}

#include "creature_paint.gdshaderinc"
