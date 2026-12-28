// A row of overlapping scales. Fade the ridges before they become subpixel.
float scales(vec2 point) {
    vec2 p = point * vec2(13.0, 17.0);
    vec2 footprint = fwidth(p);
    float visibility = 1.0 - smoothstep(0.25, 0.65, max(footprint.x, footprint.y));
    p.x += 0.5 * mod(floor(p.y), 2.0);
    float edge = fract(p.y) - 0.26 * cos(p.x * 6.283185);
    float ridge = smoothstep(0.22, 0.55, edge) - smoothstep(0.55, 0.76, edge);
    float groove = smoothstep(0.60, 0.81, edge) - smoothstep(0.81, 1.00, edge);
    return visibility * (0.32 * ridge - 0.46 * groove);
}

// Offset rows of steel rings. Only resolve individual links when the camera is close.
float link(vec2 p) {
    vec2 d = fract(p) - 0.5;
    float arc = 1.0 - smoothstep(0.035, 0.115, abs(length(d) - 0.37));
    return arc * (0.36 + d.y);
}

#include "creature_livery.gdshaderinc"

void fragment() {
    if (!FRONT_FACING) NORMAL = -NORMAL;
    float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.7);
    vec3 reflection;
    float material_id = mod(UV.x+.5,32.0);
    livery_surface(UV, UV2, floor(material_id) == 3.0 ? heraldry * COLOR.rgb : COLOR.rgb,
                  NORMAL, VIEW, ALBEDO, reflection, ROUGHNESS, METALLIC);
    SPECULAR = .32;
    // Keep shaded mail and mantles legible on a small counter. The view
    // footprint is independent of the model's rest units and texture scale.
    float travel = smoothstep(.007, .019, min(length(dFdx(VERTEX)), length(dFdy(VERTEX))));
    EMISSION = ALBEDO * mix(.13,.5,travel) + reflection + vec3(.036,.030,.023)*rim*(1.0+travel);
    EMISSION += vec3(1.0,.06,.02)*battle_flash;
}
