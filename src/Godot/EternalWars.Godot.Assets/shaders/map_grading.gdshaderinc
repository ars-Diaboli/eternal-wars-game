// The opaque screen copy excludes transparent draws. Share its transfer function with map surfaces,
// leaving fog of war, selection and navigation overlays in their own colours (ADR-621).
global uniform bool map_grading;
global uniform sampler3D map_lut : filter_linear, repeat_disable;
global uniform vec4 aerial_light;

vec3 grade_colour(vec3 scene) {
    if (!map_grading) { return scene; }
    vec3 size = vec3(textureSize(map_lut, 0));
    // The former environment LUT operated on display colours. Sample it in that
    // space so the tint does not flood the darkest parts of the linear scene.
    vec3 linear = clamp(scene, 0.0, 1.0);
    vec3 display = mix(linear * 12.92, 1.055 * pow(linear, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, linear));
    vec3 uvw = (display * (size - 1.0) + 0.5) / size;
    vec3 graded = texture(map_lut, uvw).rgb;
    vec3 result = mix(graded / 12.92, pow((graded + 0.055) / 1.055, vec3(2.4)), step(0.04045, graded));
    return result + max(scene - 1.0, vec3(0.0));
}

float map_veil(vec3 colour, vec3 point, mat4 camera) {
    if (!map_grading || aerial_light.a <= 0.0) { return 0.0; }
    float height = (camera * vec4(point, 1.0)).y;
    float focus = max(1.0, camera[3].y / max(0.1, camera[2].y));
    float far_air = smoothstep(1.0, 1.28, -point.z / focus);
    float low_air = 1.0 - smoothstep(0.2, 1.8, height);
    float height_fade = smoothstep(-0.65, -0.02, height);
    float luma = dot(colour, vec3(0.2126, 0.7152, 0.0722));
    float contrast = 0.48 + 0.52 * smoothstep(0.0, 0.12, luma);
    return far_air * (0.52 + 0.48 * low_air) * height_fade * contrast * aerial_light.a;
}

vec3 grade_screen(vec3 colour, vec2 uv, float depth, mat4 projection_inverse, mat4 camera) {
    vec3 graded = grade_colour(colour);
    if (depth <= 0.0) { return graded; }
    vec4 point = projection_inverse * vec4(uv * 2.0 - 1.0, depth, 1.0);
    return mix(graded, aerial_light.rgb, map_veil(graded, point.xyz / point.w, camera));
}

// Haze contributes light independently of sun and shadow. Attenuate the underlying surface and its glow.
void grade_surface(inout vec3 base, inout vec3 glow, vec3 point, mat4 camera) {
    base = grade_colour(base);
    float amount = map_veil(base, point, camera);
    base *= 1.0 - amount;
    glow = mix(glow, aerial_light.rgb, amount);
}
