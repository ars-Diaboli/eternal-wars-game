// One transparent pass. Mask texels represent covered cells, including holes in reach.
shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never;
uniform sampler2D coverage : filter_nearest, repeat_disable;
uniform vec2 cells;
uniform float bright_columns;
uniform bool deployment;
uniform bool lines = true;
uniform vec4 wash : source_color;
varying vec2 square;

void vertex() {
    square = VERTEX.xz * 2.0 + cells * 0.5;
}

float covered(vec2 p) {
    if (p.x < 0.0 || p.y < 0.0 || p.x >= cells.x || p.y >= cells.y) {
        return 0.0;
    }
    return texture(coverage, (p + 0.5) / cells).r;
}

void fragment() {
    vec2 cell = floor(square);
    vec2 part = fract(square);
    vec2 px = max(fwidth(square), vec2(0.0001));
    vec2 dist = min(part, 1.0 - part) / px;
    vec2 frame = min(square, cells - square) / px;
    float outer = 1.0 - smoothstep(0.45, 1.65, min(frame.x, frame.y));
    float grid = lines ? 1.0 - smoothstep(0.06, 0.94, min(dist.x, dist.y)) : 0.0;
    float inside = covered(cell);
    vec2 exposed = vec2(1.0 - covered(cell + vec2(part.x < 0.5 ? -1.0 : 1.0, 0.0)),
                        1.0 - covered(cell + vec2(0.0, part.y < 0.5 ? -1.0 : 1.0)));
    vec2 outline = exposed * (1.0 - smoothstep(vec2(0.48), vec2(1.75), dist));
    float contour = inside * max(outline.x, outline.y);
    float ink = max(grid * 0.16, outer * 0.44);
    float tint = inside * wash.a + contour * 0.40;
    bool bright_ground = square.x < bright_columns;
    vec3 stroke = bright_ground ? vec3(0.005, 0.013, 0.022) : vec3(0.78, 0.77, 0.55);
    vec3 fill = wash.rgb;
    if (bright_ground) {
        ink = max(grid * 0.43, outer * 0.82);
        if (!deployment) {
            fill = vec3(0.005, 0.046, 0.14);
            tint = inside*0.34 + contour*0.58;
        }
    }
    ALBEDO = mix(stroke, fill, tint / max(0.001, tint + ink));
    ALPHA = max(ink, tint);
}
