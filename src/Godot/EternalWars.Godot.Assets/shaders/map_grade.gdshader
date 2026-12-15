shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D opaque_map : hint_screen_texture, filter_nearest, repeat_disable;
uniform sampler3D grade : filter_linear, repeat_disable;

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
    vec3 scene = textureLod(opaque_map, SCREEN_UV, 0.0).rgb;
    vec3 size = vec3(textureSize(grade, 0));
    // The former environment LUT operated on display colours. Sample it in that
    // space so the tint does not flood the darkest parts of the linear scene.
    vec3 linear = clamp(scene, 0.0, 1.0);
    vec3 display = mix(linear * 12.92, 1.055 * pow(linear, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, linear));
    vec3 uvw = (display * (size - 1.0) + 0.5) / size;
    vec3 graded = texture(grade, uvw).rgb;
    vec3 result = mix(graded / 12.92, pow((graded + 0.055) / 1.055, vec3(2.4)), step(0.04045, graded));
    // Keep HDR energy above the lookup table's range for bloom on lava and lights.
    ALBEDO = result + max(scene - 1.0, vec3(0.0));
    ALPHA = 1.0;
}
