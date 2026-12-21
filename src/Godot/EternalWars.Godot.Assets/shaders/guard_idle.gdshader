shader_type spatial;

#include "model_mip.gdshaderinc"
instance uniform float battle_flash = 0.0;
// x is the signed upper-body turn, y the stride, z the wing stroke, w the combat lighting weight.
instance uniform vec4 battle_pose = vec4(0.0);
instance uniform bool battle_dragon = false;
uniform sampler2D paint : source_color, filter_linear_mipmap, repeat_disable;

// The map camera looks down 60–75 degrees. Partly compensate for that
// foreshortening while retaining parallax when the player turns the map.
void vertex() {
    float phase = dot(MODEL_MATRIX[3].xz, vec2(2.31, 4.77));
    float cycle = TIME * 1.94 + phase;
    float breath = sin(cycle);
    float turn = sin(cycle * 0.53) * cos(cycle * 0.28);
    float upper = smoothstep(0.13, 0.89, VERTEX.y);
    float wing = fract(UV2.x);
    // The guard generator estimates wings by distance from the centre. On a
    // dragon the high, forward silhouette is the neck and snout, not a wing.
    float neck = battle_dragon ? smoothstep(-0.12,0.10,VERTEX.x)*smoothstep(0.38,0.66,VERTEX.y) : 0.0;
    wing *= 1.0 - neck;
    float sway = sin(cycle * 2.26 - abs(VERTEX.x) * 2.1);
    VERTEX.y += upper * 0.013 * breath;
    VERTEX.x += upper * 0.015 * turn;
    VERTEX.z += upper * (0.014 * cos(cycle) - VERTEX.x * turn * 0.15);
    VERTEX.y += wing * sway * 0.057;
    VERTEX.z += wing * sway * 0.135;
    VERTEX.x += 0.018 * UV2.y * sin(cycle + VERTEX.x * 6.0);
    if (UV2.x > 0.95) {
        VERTEX.y += 0.034 * sin(cycle * 2.26 - 1.8);
    }

    if (battle_pose.w > 0.0) {
        // Load the shoulders into the blow without pulling the planted feet forward.
        float a = battle_pose.x * upper * (1.0 - 0.72 * neck);
        VERTEX.x += a * 0.18 * VERTEX.y;
        NORMAL.y -= a * 0.18 * NORMAL.x;
        mat2 twist = mat2(vec2(cos(a), -sin(a)), vec2(sin(a), cos(a)));
        VERTEX.xz = twist * VERTEX.xz;
        NORMAL.xz = twist * NORMAL.xz;
        // UV2 weights taper from the shoulders. Sweep opposite tips together in the
        // camera plane as well as in depth, keeping the chest and tail out of the stroke.
        if (wing > 0.0) {
            float flap = battle_pose.z * wing;
            float side = sign(VERTEX.x);
            float angle = side * flap * 0.62;
            mat2 sweep = mat2(vec2(cos(angle),sin(angle)),vec2(-sin(angle),cos(angle)));
            vec2 root = vec2(0.105 * side, 0.55);
            VERTEX.xy = sweep * (VERTEX.xy - root) + root;
            NORMAL.xy = sweep * NORMAL.xy;
            mat2 beat = mat2(vec2(cos(flap),sin(flap)),vec2(-sin(flap),cos(flap)));
            VERTEX.yz = beat * (VERTEX.yz - vec2(root.y,0.0)) + vec2(root.y,0.0);
            NORMAL.yz = beat * NORMAL.yz;
        }
        float leg = (1.0-smoothstep(0.06,0.38,VERTEX.y))*battle_pose.y;
        VERTEX.x += 0.075*leg*tanh(VERTEX.x*14.0);
        VERTEX.z *= 1.25;
        NORMAL.z /= 1.25;
        NORMAL = normalize(NORMAL);
    }

    vec3 cam = MAIN_CAM_INV_VIEW_MATRIX[2].xyz;
    float pitch = max(0.0, asin(clamp(cam.y,-1.0,1.0)) - 0.24);
    float turn_y = atan(cam.x,cam.z) * 0.69;
    mat2 tilt = mat2(vec2(cos(pitch), -sin(pitch)), vec2(sin(pitch), cos(pitch)));
    mat2 yaw = mat2(vec2(cos(turn_y), -sin(turn_y)), vec2(sin(turn_y), cos(turn_y)));
    VERTEX.yz = tilt * VERTEX.yz;
    VERTEX.xz = yaw * VERTEX.xz;
    NORMAL.yz = tilt * NORMAL.yz;
    NORMAL.xz = yaw * NORMAL.xz;
}

void fragment() {
    vec3 pigment = sample_scenery_texture(paint, UV).rgb;
    ALBEDO = pigment * 0.74;
    float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
    EMISSION = pigment * 0.54 + vec3(0.18, 0.14, 0.10) * edge;
    EMISSION += battle_pose.w * (pigment * 0.13 + vec3(0.34,0.26,0.16)*edge);
    EMISSION += vec3(1.0, 0.06, 0.02) * battle_flash;
    ROUGHNESS = 0.88;
    SPECULAR = 0.12;
}
