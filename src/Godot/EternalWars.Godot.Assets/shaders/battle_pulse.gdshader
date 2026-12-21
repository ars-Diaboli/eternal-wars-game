// A short, emissive seal around a footprint. The owning tween supplies its lifetime.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled;
instance uniform vec3 tint;
instance uniform float progress;
instance uniform int motif;

float band(float x, float width) {
    return 1.0 - smoothstep(width, width + 0.024, abs(x));
}

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r = length(p);
    float t = progress;
    float a = atan(p.y,p.x+0.00001);
    float radius = 0.38 + 0.52 * (1.0 - (1.0-t)*(1.0-t));
    float glow = 0.24 * (1.0-smoothstep(0.0, 0.19, abs(r-radius)));
    float mark = band(r-radius,0.010);
    if (motif == 1) {
        // Life and restoration. Four rays and a counter-rotating inner wreath.
        float rays = pow(abs(cos(a*2.0)),24.0);
        mark += rays * band(r-radius*0.68,0.19);
        mark += band(r-radius*0.76,0.012) * step(0.3,cos(a*12.0+t*9.0));
    } else if (motif == 2) {
        // Crossed orbits of a portal.
        mark += band(r - radius*(0.66 + 0.20*sin(3.0*a+t*7.0)), 0.022);
        mark += band(r - radius*(0.66 - 0.20*sin(3.0*a+t*7.0)), 0.012);
    } else if (motif == 3) {
        // Jagged radial cracks on impact.
        float split = cos(a*11.0+sin(r*34.0+sin(a*19.0)));
        mark = smoothstep(0.88,1.0,split)*(1.0-smoothstep(radius-0.18,radius,r)) + 0.35*mark;
        glow += (1.0 - smoothstep(0.0,radius,r))*0.6;
    } else {
        mark += band(r-radius*0.79, 0.01);
        mark += band(r-radius*0.90, 0.055)*smoothstep(0.88,0.98,cos(16.0*a - t*6.0));
    }
    ALBEDO = tint * (glow + 1.65*mark);
    ALPHA = (1.0 - smoothstep(0.34,1.0,t))*(1.0-smoothstep(0.91,1.0,r));
}
