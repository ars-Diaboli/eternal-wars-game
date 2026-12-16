// V2. The mesh basis follows the terrain. Rotate only the arcs in local XZ.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;

uniform vec4 accent : source_color;
void vertex() {
    if (UV.x > 0.5) {
        float a = TIME * TAU * 0.55 / 6.0;
        VERTEX.xz = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * VERTEX.xz;
    } else {
        // Keep the glyph readable through camera turns without tipping it out of the tangent plane.
        vec2 right = normalize(vec2(MODELVIEW_MATRIX[0].x, MODELVIEW_MATRIX[2].x));
        VERTEX.xz = mat2(right, vec2(-right.y, right.x)) * VERTEX.xz;
        VERTEX.y += 0.025 * cos(TIME * TAU / 3.0);
    }
}

void fragment() {
    ALBEDO = accent.rgb * UV.y * 1.45 + vec3(0.13) * smoothstep(0.5, 1.0, UV.y);
    ALPHA = 1.0;
}
