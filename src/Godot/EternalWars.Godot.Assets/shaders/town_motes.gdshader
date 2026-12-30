// One to three small lights per stand. Motion stays within a metre of the source.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, skip_vertex_transform;

uniform vec3 tint : source_color;
uniform bool firefly;
uniform bool grove;
varying flat float phase;
varying flat float opacity;

void vertex() {
    float offset = TAU * INSTANCE_CUSTOM.w;
    phase = TIME * (.74 + .53 * INSTANCE_CUSTOM.w) + offset;
    vec3 at = MODEL_MATRIX[3].xyz;
    at += vec3(.54 * sin(phase), .34 * sin(1.63 * phase + offset), .46 * cos(phase * 1.21));
    VERTEX = (VIEW_MATRIX * vec4(at, 1.)).xyz;
    vec2 size = INSTANCE_CUSTOM.xy;
    if (firefly) size = vec2(size.x * .82);
    VERTEX.xy += vec2(UV.x - .5, .5 - UV.y) * size;
    float pulse = .5 + .5 * sin(phase * 2.7 + 4. * sin(phase * .42));
    opacity = INSTANCE_CUSTOM.z * (firefly ? .12 + .88 * pulse * pulse : .53 + .47 * pulse);
    // The Elder Grove stands on the far terrace, beyond the lowland falloff.
    float fade = grove ? smoothstep(500., 645., -VERTEX.z) : smoothstep(290., 490., -VERTEX.z);
    opacity *= smoothstep(25., 70., -VERTEX.z) * (1. - fade);
}

void fragment() {
    vec2 p = UV * 2. - 1.;
    float d = dot(p, p);
    float mask = .17 * exp(-4.3 * d);
    if (firefly) {
        mask += exp(-36. * d);
    } else {
        float y = .32 - p.y;
        p.x += .23 * y * sin(6. * y - 2.84 * phase);
        mask += exp(-48. * (p.x * p.x + y * y));
        mask += .31 * exp(-72. * p.x * p.x) * smoothstep(.0, .26, y) * (1. - smoothstep(.32, 1.32, y));
    }
    ALBEDO = tint * (firefly ? 2.55 : 1.85);
    ALPHA = clamp(opacity * mask, 0., 1.);
}
