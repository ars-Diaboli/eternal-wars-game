shader_type spatial;

#include "model_mip.gdshaderinc"
instance uniform float battle_flash = 0.0;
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
    EMISSION += vec3(1.0, 0.06, 0.02) * battle_flash;
    ROUGHNESS = 0.88;
    SPECULAR = 0.12;
}
