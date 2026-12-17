shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D opaque_map : hint_screen_texture, filter_nearest, repeat_disable;
uniform sampler2D map_depth : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler3D grade : filter_linear, repeat_disable;
uniform vec4 aerial_light = vec4(0.0);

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
    // Surface aerial perspective (ADR-621). The camera orbits a point at sea level.
    // Use real depth relative to that plane so ridges and roofs break through the haze.
    if (aerial_light.a > 0.0) {
        float depth = textureLod(map_depth, SCREEN_UV, 0.0).r;
        if (depth > 0.0) {
            vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
            vec3 world = (INV_VIEW_MATRIX * vec4(view.xyz / view.w, 1.0)).xyz;
            float focus = max(1.0, INV_VIEW_MATRIX[3].y / max(0.1, INV_VIEW_MATRIX[2].y));
            float distance_ratio = -view.z / (view.w * focus);
            float far_air = smoothstep(1.0, 1.28, distance_ratio);
            float low_air = 1.0 - smoothstep(0.2, 1.8, world.y);
            float height_fade = smoothstep(-0.65, -0.02, world.y);
            // Preserve the dark shapes that separate crowns, eaves and road edges.
            float luma = dot(result, vec3(0.2126, 0.7152, 0.0722));
            float contrast = 0.48 + 0.52 * smoothstep(0.0, 0.12, luma);
            float veil = far_air * (0.52 + 0.48 * low_air) * height_fade * contrast;
            result = mix(result, aerial_light.rgb, veil * aerial_light.a);
        }
    }
    // Keep HDR energy above the lookup table's range for bloom on lava and lights.
    ALBEDO = result + max(scene - 1.0, vec3(0.0));
    ALPHA = 1.0;
}
