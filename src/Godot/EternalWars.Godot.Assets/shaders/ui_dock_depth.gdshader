shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque, fog_disabled;

// Clip coordinates at the near plane (reverse Z), independent of zoom and projection.
void vertex() {
    POSITION = vec4(VERTEX.xy, 0.99999, 1.0);
}

void fragment() {
    ALBEDO = vec3(0.0);
}
