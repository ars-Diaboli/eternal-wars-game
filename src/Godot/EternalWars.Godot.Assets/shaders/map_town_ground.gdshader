shader_type spatial;

// TerrainSplat: colour and height, then normal XY, roughness and occlusion.
uniform sampler2DArray albedo_layers : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray detail_layers : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform ivec2 stone;
uniform ivec2 earth;
varying vec2 plane;
varying float floor_face;

void vertex() {
    // The foundation's height varies with relief. Lower only the two lip vertices to the
    // path at the gate. The top and the attached skirt share these positions.
    if (VERTEX.y == 0.0 && VERTEX.z > 2.4 && abs(VERTEX.x) < .7) {
        VERTEX.y -= COLOR.r;
    }
    floor_face = NORMAL.y;
    // Project the vertical faces along each segment. Summing X and Z stretches
    // two diagonal corners to a single column of texels.
    vec3 up = vec3(0., 1., 0.);
    TANGENT = floor_face > .5 ? vec3(1., 0., 0.) : cross(NORMAL, up);
    BINORMAL = floor_face > .5 ? vec3(0., 0., -1.) : up;
    float height = VERTEX.y * length(MODEL_MATRIX[1].xyz);
    plane = floor_face > .5 ? VERTEX.xz : vec2(dot(VERTEX, TANGENT), -height);
}

void fragment() {
    vec2 p = plane;
    vec2 rock_uv = p * mix(.83, .46, floor_face);
    vec2 soil_uv = p * .32;
    vec4 chips = texture(albedo_layers, vec3(rock_uv, float(stone.x)));
    vec4 dust = texture(albedo_layers, vec3(soil_uv, float(earth.x)));
    vec4 flat_detail = vec4(.5, .5, .95, 1.);
    vec4 rock = stone.y < 0 ? flat_detail : texture(detail_layers, vec3(rock_uv, float(stone.y)));
    vec4 soil = earth.y < 0 ? flat_detail : texture(detail_layers, vec3(soil_uv, float(earth.y)));

    // Keep a worn, light approach to the gate even before the first paving
    // is laid. The two narrower tracks branch between the rows of houses.
    float grit = .58 * (chips.a - .5) + .42 * (dust.a - .5);
    float road = 1. - smoothstep(.31, .56, abs(p.x) + .19 * grit);
    float lane = 1. - smoothstep(.09, .32, min(abs(p.y - 1.45), abs(p.y + .08)) + .21 * grit);
    float path = max(road, .81 * lane) * floor_face;
    float setts = mix(1., (.10 + .86 * COLOR.g) * path, floor_face);

    // Filter the bevel before the row offset, which jumps half a block.
    // Blend to the course average once a pixel covers several joints.
    vec2 course = p * mix(vec2(3.1, 5.), vec2(4.1, 6.2), floor_face);
    vec2 span = fwidth(course);
    float pixel = max(span.x, span.y);
    float resolved = 1. - smoothstep(.16, .60, pixel);
    course += .13 * grit;
    course.x += .5 * mod(floor(course.y), 2.);
    vec2 edge = fract(course) - .5;
    vec2 blur = clamp(span * .55, vec2(.025), vec2(.23));
    vec2 lip = smoothstep(vec2(.445) - blur, vec2(.445) + blur, abs(edge));
    float joint = max(lip.x, lip.y);
    vec3 hash = fract(floor(course).xyx * vec3(.1031, .1030, .0973));
    hash += dot(hash, hash.yzx + 33.33);
    float variation = fract((hash.x + hash.y) * hash.z);
    float face = mix(.94, .85 + .30 * variation - .34 * joint, resolved);
    vec3 paving = chips.rgb * vec3(.93, .90, .85) + .30 * dust.rgb;
    vec3 yard = mix(.80 * dust.rgb + .16 * chips.rgb, 1.12 * dust.rgb + .59 * chips.rgb, path);
    yard = mix(yard, paving * mix(.62, 1., floor_face) * face, setts);
    yard *= 1. + .12 * road * floor_face;
    int region = int(round(8. * COLOR.b));
    if (region == 8) {
        yard = mix(yard, vec3(.51, .57, .67), (.46 + .34 * grit) * (1. - .84 * path) * floor_face);
    } else if (region == 5 || region == 6 || region == 7) {
        yard = mix(yard, chips.rgb * vec3(.40, .35, .43), .64 - .30 * path);
    } else if (region == 2 || region == 3) {
        yard *= mix(vec3(.61, .82, .58), vec3(.94, .97, .87), path);
    }

    vec4 detail = mix(soil, rock, mix(.22, .88, setts));
    vec2 bevel = sign(edge) * lip * (1. - lip) * vec2(1., -1.);
    vec2 relief = (detail.rg - .5) * .74 + bevel * .68 * resolved * setts;
    ALBEDO = yard;
    NORMAL_MAP = vec3(clamp(.5 + relief, vec2(.04), vec2(.96)), 1.);
    ROUGHNESS = clamp(detail.b - .085 * path * setts, .58, .98);
    AO = detail.a * (1. - .18 * setts * joint * resolved);
    AO_LIGHT_AFFECT = .65;
}
