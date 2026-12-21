// Preserve the complete cell rectangle. Leave actors, grid lines and the order preview legible.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D noise_field : filter_linear, repeat_enable;
instance uniform vec2 span;
instance uniform vec4 hue;
instance uniform int kind;
instance uniform float phase;

float mist(vec2 p) {
    return texture(noise_field,p / 256.0).r;
}

void fragment() {
    vec2 p = (UV - 0.5)*span;
    vec2 edge = min(UV,1.0-UV)*span;
    float rim = 1.0-smoothstep(0.018,0.055,min(edge.x,edge.y));
    float t = TIME + phase;
    float cloud = mist(p*3.4+vec2(t*0.29,t*0.62))*0.7 + mist(p*8.2-vec2(t*0.45,0.0))*0.3;
    vec3 paint = hue.rgb;
    float alpha = 0.32;
    if (kind == 1) {
        // Consecrated floor, an inscribed sun with broken rings.
        float r = length(UV-0.5);
        float a = atan(p.y,p.x+0.00001);
        float ray = pow(abs(cos(a*6.0+t*0.16)),12.0);
        float halo = 1.0-smoothstep(0.004,0.019,abs(r-0.405));
        float rune = max(halo,ray*smoothstep(0.12,0.23,r)*(1.0-smoothstep(0.24,0.39,r)));
        paint *= 0.65 + rune*1.6;
        alpha = 0.15 + rune*0.46;
    } else if (kind == 2) {
        // Depth below a violet, curling boundary.
        vec2 swirl = vec2(p.x*cos(t*0.23)-p.y*sin(t*0.23),p.y*cos(t*0.23)+p.x*sin(t*0.23));
        float fog = mist(swirl*2.7+cloud);
        float wisp = 1.0-smoothstep(0.0,0.14,abs(fog-0.54));
        paint = mix(vec3(0.009,0.002,0.025),vec3(0.24,0.065,0.48),wisp*cloud);
        alpha = 0.52+0.19*fog;
    } else if (kind == 3) {
        paint = mix(vec3(0.38,0.03,0.007),vec3(1.7,0.38,0.025),cloud);
        alpha = 0.36+0.34*cloud;
    } else if (kind == 4) {
        // Flame tongues on the vertical cards.
        float x = p.x + phase*0.49 + 0.044*sin(t*4.5+UV.y*5.0+phase);
        float hot = mist(vec2(x*14.0,p.y*2.7+t*2.4))*0.76 + mist(vec2(x*27.0,p.y*6.0+t*4.8))*0.24;
        float heat = UV.y - 0.98 + hot*1.05;
        paint = mix(vec3(1.2,0.076,0.002),vec3(2.1,1.20,0.18),smoothstep(0.08,0.53,heat));
        alpha = smoothstep(-0.09,0.07,heat)*smoothstep(0.0,0.052,edge.x)*smoothstep(0.0,0.23,1.0-UV.y)*0.82;
        rim = 0.0;
    }
    ALBEDO = mix(paint,hue.rgb*1.3+vec3(0.13),rim);
    ALPHA = mix(alpha,0.80,rim);
}
