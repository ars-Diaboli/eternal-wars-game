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
    if (UV.y < -1.0) {
        vec3 reflection;
        float material_id = mod(UV.x+.5,32.0);
        livery_surface(UV, UV2, floor(material_id) == 3.0 ? heraldry * COLOR.rgb : COLOR.rgb,
                      NORMAL, VIEW, ALBEDO, reflection, ROUGHNESS, METALLIC);
        SPECULAR = .32;
        // Keep shaded mail and mantles legible on a small counter. The view
        // footprint is independent of the model's rest units and texture scale.
        float travel = smoothstep(.007, .019, min(length(dFdx(VERTEX)), length(dFdy(VERTEX))));
        EMISSION = ALBEDO * mix(.13,.5,travel) + reflection + vec3(.036,.030,.023)*rim*(1.0+travel);
    } else {
        bool metal = UV.x > 0.5 && UV.x < 1.5;
        bool light = UV.x > 1.5 && UV.x < 2.5;
        bool fur = UV.x > 3.5 && UV.x < 4.5;
        bool mail = UV.x > 4.5;
        vec3 paint = UV.x > 2.5 && UV.x < 3.5 ? heraldry : COLOR.rgb;
        float value = 0.68 + 0.38 * smoothstep(0.08, 0.64, UV2.y);
        // Keep fine paint away from the luminous eyes and the player's colours.
        float grain = sin(dot(UV2, vec2(39.0, 18.0))) * sin(dot(UV2, vec2(-21.0, 57.0)));
        if (UV.x < 0.5) {
            value *= 1.0 + 0.17 * grain + scales(UV2) * UV.y;
        } else if (fur) {
            // Slanted guard hairs follow the bind-space coat. Fade fine locks in packed ranks.
            float strand = dot(UV2, vec2(17.0, -8.0)) + 0.21 * sin(UV2.y * 19.0);
            float visible = 1.0 - smoothstep(0.24, 0.58, fwidth(strand));
            value *= 1.0 + 0.09 * grain + visible * 0.19 * sin(6.283185 * strand + 1.8 * grain);
        } else if (metal) {
            value *= 1.0 + 0.10 * grain;
        } else if (mail) {
            vec2 p = UV2 * vec2(21.0, 17.0);
            vec2 footprint = fwidth(p);
            float visible = 1.0 - smoothstep(0.16, 0.55, max(footprint.x, footprint.y));
            value *= 1.0 + 0.13 * grain + visible * (link(p) + link(p + 0.5) - 0.25);
        }
        vec3 base = paint * value;
        ALBEDO = base;
        ROUGHNESS = metal ? 0.36 : (mail ? 0.56 : 0.76);
        METALLIC = metal ? 0.55 : (mail ? 0.38 : 0.0);
        SPECULAR = metal ? 0.58 : 0.23;
        // Vertex alpha masks luminous feather tips on the opaque surface.
        // Let map lights retain the colour of the feather or jewel under sun and bloom.
        EMISSION = base * (0.34 + glow * (light ? 2.11 : 1.75 * (1.0 - COLOR.a))) + vec3(0.13,0.12,0.10) * rim;
    }
    EMISSION += vec3(1.0,.06,.02)*battle_flash;
}
