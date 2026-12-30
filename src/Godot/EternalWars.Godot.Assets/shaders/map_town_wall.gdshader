// One merged mesh carries linear palette colours and a low alpha for lanterns.
// Project in town space so towers, parapets and freestanding posts keep their scale.
shader_type spatial;

uniform sampler2D finish : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D grain : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D relief : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D fibres : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D orm : repeat_enable, filter_linear_mipmap;
uniform vec3 weathering = vec3(0.0);

varying vec3 site;
varying vec3 facing;

void vertex() {
    site = VERTEX;
    facing = NORMAL;
}

float block_tone(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

void fragment() {
    // Use the physical facet for the projection, preserving the baked smooth
    // normal for lighting. Interpolated cylinder normals would pinch the UVs.
    vec3 dx = dFdx(site);
    vec3 dy = dFdy(site);
    vec3 face = normalize(cross(dx, dy));
    face *= dot(face, facing) < 0.0 ? -1.0 : 1.0;
    vec3 along = abs(face.y) > .94 ? vec3(1., 0., 0.) : normalize(vec3(face.z, 0., -face.x));
    vec3 down = normalize(cross(along, face));
    vec2 uv = vec2(dot(site, along), dot(site, down));
    // Explicit gradients avoid differentiating the facet normal a second time.
    vec2 du = vec2(dot(dx, along), dot(dx, down));
    vec2 dv = vec2(dot(dy, along), dot(dy, down));

    // The bastion and panel palettes reserve ochre browns for timber,
    // amber for gilding and blue-green for the Academy's copper domes.
    vec3 paint = COLOR.rgb;
    vec2 hue = paint.gb / max(.004, paint.r);
    float brass = smoothstep(.22, .43, paint.r) * smoothstep(.42, .56, hue.x)
        * (1. - smoothstep(.23, .36, hue.y));
    float copper = smoothstep(2., 3., hue.y) * smoothstep(.74, .91, paint.b / max(.004, paint.g));
    float metal = max(brass, .71 * copper);
    float timber = (1. - smoothstep(.34, .57, hue.y)) * (1. - brass)
        * smoothstep(1.26, 1.66, paint.g / max(.004, paint.b));
    float pitch = smoothstep(.15, .41, face.y) * (1. - smoothstep(.81, .93, face.y));
    float wall = 1. - smoothstep(.10, .31, abs(face.y));
    float courses = (1. - metal) * max(wall, pitch);

    vec2 rock = vec2(1.32);
    vec2 fibre = vec2(1.48, .46);
    vec3 stone = textureGrad(finish, uv * rock, du * rock, dv * rock).rgb;
    vec3 wood = textureGrad(grain, uv * fibre, du * fibre, dv * fibre).rgb;
    vec2 scale_uv = mix(rock, fibre, timber);
    vec3 pores = textureGrad(orm, uv * scale_uv, du * scale_uv, dv * scale_uv).rgb;
    vec2 slope = textureGrad(relief, uv * rock, du * rock, dv * rock).rg;
    vec2 knots = textureGrad(fibres, uv * fibre, du * fibre, dv * fibre).rg;
    slope = mix(slope, knots, timber) * 2. - 1.;
    vec2 wash_uv = site.xz * .54 + site.y * vec2(.021, -.073);
    float wash = texture(orm, wash_uv).g;
    float runoff = smoothstep(.74, .97, wash);

    // Take derivatives before staggering rows. Widen the mortar filter and
    // reduce contrast as a whole course shrinks below three screen pixels.
    vec2 scale_cell = mix(vec2(5.1, 10.1), vec2(7.5, 10.6), pitch);
    scale_cell = mix(scale_cell, vec2(9.1, .93), timber);
    vec2 cell = uv * scale_cell;
    vec2 pixel = (abs(du) + abs(dv)) * scale_cell;
    float resolved = courses * (1. - smoothstep(.21, .53, max(pixel.x, pixel.y)));
    cell += (pores.g - .87) * mix(.10, .05, timber);
    float row = floor(cell.y);
    cell.x += (.5 * mod(row, 2.) + .27 * block_tone(vec2(row, 2.))) * (1. - timber);
    vec2 within = fract(cell) - .5;
    float cut = block_tone(floor(cell)) - .5;
    vec2 seam = mix(vec2(.034, .065), vec2(.047, .004), timber);
    vec2 width = seam + min(.55 * pixel, vec2(.32));
    vec2 lip = (1. - smoothstep(vec2(0.), width, .5 - abs(within))) * seam / width;
    lip *= resolved;
    float cavity = max(lip.x, lip.y);

    float foot = 1. - smoothstep(.0, .44, site.y + .15 * (runoff - .5));
    float wet = clamp(.58 * foot + .26 * (1. - runoff) + .21 * cavity, .0, 1.);
    float oxide = smoothstep(.06, .23, 1. - pores.r + .09 * wet);
    vec3 tint = mix(.13 + .74 * stone, .14 + .90 * wood, timber);
    float lap = smoothstep(.19, .45, within.y) - smoothstep(.13, .46, -within.y);
    tint *= 1. + (.38 * cut + .28 * pitch * lap) * resolved;
    tint *= 1. + .17 * pitch;
    tint *= 1. + .20 * (runoff - .5) - .20 * wet;
    tint *= mix(vec3(1.), vec3(.52, .58, .63), foot);
    ALBEDO = paint * tint * (1. - .51 * cavity);
    // Let the sloping caps and exposed coping pick up the same wear as the
    // roofs inside the town. Keep the damp plinth in the surrounding soil.
    float exposed = smoothstep(-.24, .78, face.y);
    float wear = (.32 + .68 * exposed) * (1. - foot) * (1. - cavity) * (1. - .54 * wet);
    ALBEDO += weathering * sqrt(max(ALBEDO, vec3(0.))) * wear;
    AO = pores.r * (1. - .44 * cavity) * (1. - .34 * foot);
    AO_LIGHT_AFFECT = .36;
    METALLIC = metal * (.62 - .43 * oxide);
    ROUGHNESS = mix(clamp(.34 + .57 * pores.g + .13 * cavity - .19 * wet - .06 * timber, .44, .96),
        .34 + .14 * pores.g + .25 * oxide, metal);

    // No UVs or tangents are stored in the merged wall. Transform both axes
    // into view space to shade the quarry relief and the chamfer at each joint.
    mat3 to_view = mat3(VIEW_MATRIX * MODEL_MATRIX);
    slope *= mix(.52, .20, metal);
    slope.y += .10 * lap * pitch * resolved;
    slope += .47 * lip * sign(within) * vec2(1., -1.);
    vec3 tilt = to_view * (along * slope.x - down * slope.y);
    NORMAL = normalize(NORMAL + tilt * inversesqrt(max(.0001, dot(to_view[0], to_view[0]))));
    if (COLOR.a < .5) {
        // Let individual lantern facets remain visible through the glow.
        float side = dot(face, normalize(vec3(-.72, .59, .54)));
        EMISSION = paint * (.94 + .38 * side + .28 * runoff);
    }
}
