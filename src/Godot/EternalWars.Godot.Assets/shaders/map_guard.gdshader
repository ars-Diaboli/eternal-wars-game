// Map batches keep the imported mesh, bind indices, colours and material coordinates.
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D idle_bones : repeat_enable, filter_linear;
uniform float metres_per_unit = 1.0;
uniform vec3 heraldry = vec3(0.32);
const float battle_flash = 0.0;
const float glow = 0.32;

// Three adjacent columns store the rows of an affine transform. Sample at
// column centres and interpolate only in the time direction across the seam.
mat4 pose(int bind_index, float cycle, vec2 texel) {
    vec2 uv = vec2((3.0 * float(bind_index) + 0.5) * texel.x, cycle + 0.5 * texel.y);
    return mat4(textureLod(idle_bones, uv, 0.0),
                textureLod(idle_bones, uv + vec2(texel.x, 0.0), 0.0),
                textureLod(idle_bones, uv + vec2(2.0 * texel.x, 0.0), 0.0),
                vec4(0.0, 0.0, 0.0, 1.0));
}

void vertex() {
    float offset = dot(MODEL_MATRIX[3].xz, vec2(0.38197, 0.27321));
    float cycle = TIME / 6.4 + offset;
    vec2 texel = 1.0 / vec2(textureSize(idle_bones, 0));
    mat4 skin = pose(int(BONE_INDICES.x), cycle, texel);
    // The creature exporter uses one rigid joint or a blend of two.
    if (BONE_WEIGHTS.y > 0.0) {
        skin = skin * BONE_WEIGHTS.x + pose(int(BONE_INDICES.y), cycle, texel) * BONE_WEIGHTS.y;
    }
    VERTEX = (vec4(VERTEX, 1.0) * skin).xyz;
    NORMAL = normalize((vec4(NORMAL, 0.0) * skin).xyz);
    float upper = smoothstep(0.12, 0.86, VERTEX.y / metres_per_unit);
    VERTEX.y += metres_per_unit * upper * 0.017 * sin(cycle * 12.56637);

    // Keep feet on the tile while giving the upper silhouette room at steep map angles.
    vec3 cam = MAIN_CAM_INV_VIEW_MATRIX[2].xyz;
    vec2 back = normalize(vec2(dot(cam.xz, MODEL_MATRIX[0].xz), dot(cam.xz, MODEL_MATRIX[2].xz)));
    float shift = mix(0.34, 0.60, smoothstep(0.84, 0.97, cam.y));
    VERTEX.xz -= back * VERTEX.y * shift;
    NORMAL.y += shift * dot(NORMAL.xz, back);
    NORMAL = normalize(NORMAL);
}

#include "creature_paint.gdshaderinc"
