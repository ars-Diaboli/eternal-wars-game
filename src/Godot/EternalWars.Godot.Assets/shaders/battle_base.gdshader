// A bevel, inset leather, owner enamel and a contact shadow in one opaque surface.
shader_type spatial;
instance uniform vec3 owner_tint;
instance uniform bool active_turn;
instance uniform bool rectangular;
instance uniform bool keep_guard;
varying vec2 p;
void vertex() {
    p = VERTEX.xz * 2.0;
}
void fragment() {
    float r = rectangular ? max(abs(p.x),abs(p.y)) : length(p);
    float rim = smoothstep(0.64,0.70,r) - smoothstep(0.90,0.96,r);
    float edge = smoothstep(0.91,0.96,r);
    float seam = smoothstep(0.0,0.04,abs(r-0.60));
    vec3 hide = mix(vec3(0.038,0.027,0.021), owner_tint, 0.40);
    float contact = smoothstep(0.0,0.69,length(p*vec2(1.0,1.8)));
    vec3 metal = vec3(0.46,0.30,0.135);
    ALBEDO = mix(mix(hide * (0.32+0.68*contact)*seam,owner_tint,rim),metal,edge);
    METALLIC = edge * 0.65;
    ROUGHNESS = 0.72 - 0.31*edge;
    EMISSION = owner_tint*rim*0.58 + (active_turn ? vec3(1.9,1.82,1.49)*smoothstep(0.80,0.90,r) : vec3(0.0));
    if (keep_guard) {
        // Crenellated brass band inside the team rim. Keep the active highlight outside it.
        float teeth = smoothstep(-0.25, 0.25, cos(atan(p.y, p.x + 0.0001) * 10.0));
        float parapet = smoothstep(0.41, 0.47, r) * (1.0 - smoothstep(0.55, 0.61, r - 0.13 * teeth));
        ALBEDO = mix(ALBEDO, vec3(0.84,0.50,0.15), parapet);
        EMISSION += vec3(0.45,0.22,0.03) * parapet;
    }
}
