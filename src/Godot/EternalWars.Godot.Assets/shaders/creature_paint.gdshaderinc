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
#ifdef COMBAT_SURFACE
#include "portrait_finish.gdshaderinc"
#endif

void fragment() {
    if (!FRONT_FACING) NORMAL = -NORMAL;
    float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.7);
    vec3 reflection;
    float code = abs(UV.x)+.5;
    float material_id = mod(code,32.0);
    vec3 colour = floor(material_id) == 3.0 ? heraldry * COLOR.rgb : COLOR.rgb;
    // UV signs select the portrait bank. The magnitude of V retains rest depth.
    float offset = UV.y > 0. ? (UV.x < 0. ? 155. : 116.) : (UV.x < 0. ? 55. : -4.);
    float slot = floor(code/32.) + offset;
    vec3 rest = vec3(UV2,UV.y-sign(UV.y)*3.);
    float height;
    float specular = .32;
    float fill = .082;
    float edge = .56;
#ifdef COMBAT_SURFACE
    // Low-detail combat uses this shader without the per-creature sheet.
    if (textureSize(combat_surface, 0).x == 2048) {
        vec3 ray = mat3(INV_VIEW_MATRIX) * reflect(-VIEW, NORMAL);
        portrait_finish(slot, int(material_id), rest, colour, rim, ray,
                        ALBEDO, reflection, ROUGHNESS, METALLIC, specular, height);
        fill = .055;
        edge = .16;
    } else
#endif
    {
        portrait_surface(slot, int(material_id), rest, colour, NORMAL, VIEW,
                         ALBEDO, reflection, ROUGHNESS, METALLIC, height);
    }
    // Surface gradient in the deformed tangent plane. The relief moves
    // with each bone even on a mirrored defender or a folded wing.
    vec3 x = dFdx(VERTEX), y = dFdy(VERTEX);
    vec3 a = cross(y,NORMAL), b = cross(NORMAL,x);
    float det = dot(x,a);
    vec3 slope = (dFdx(height)*a+dFdy(height)*b)*sign(det);
    NORMAL = normalize(NORMAL - .0032*slope/max(abs(det),.000001));
    SPECULAR = specular;
    // Keep shaded mail and mantles legible on a small counter. The view
    // footprint is independent of the model's rest units and texture scale.
    float travel = smoothstep(.007, .019, min(length(dFdx(VERTEX)), length(dFdy(VERTEX))));
    EMISSION = ALBEDO * mix(fill,.5,travel) + reflection
              + vec3(.036,.030,.023)*rim*(1.0+travel)*edge;
    EMISSION += vec3(1.0,.06,.02)*battle_flash;
}
