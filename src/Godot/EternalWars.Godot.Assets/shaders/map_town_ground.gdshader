shader_type spatial;

// TerrainSplat: colour and height, then normal XY, roughness and occlusion.
uniform sampler2DArray albedo_layers : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray detail_layers : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform ivec2 stone;
uniform ivec2 earth;
uniform bool track_link = false;
varying vec2 plane;
varying vec2 approach;
varying float floor_face;

void vertex() {
    // Keep the gate under the towers. The next two rows use the grid axis
    // and tile width, undoing BuildingLayout.Fit's lateral shift and scale.
    approach = VERTEX.xz;
    if (VERTEX.z > 2.9) {
        vec3 along = MODEL_MATRIX[2].xyz;
        vec3 forward = round(normalize(along));
        vec3 across = cross(vec3(0., 1., 0.), forward);
        vec3 delta = forward * VERTEX.z + across * (VERTEX.x + 3. * dot(along, across));
        VERTEX.xz = vec2(dot(delta, MODEL_MATRIX[0].xyz), dot(delta, along)) / dot(along, along);
        if (VERTEX.y == 0.) VERTEX.y -= approach.y > 3.1 ? COLOR.b : COLOR.g;
    } else if (VERTEX.y == 0. && VERTEX.z > 2.4 && abs(VERTEX.x) < .7) {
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
    if (track_link) {
        approach.y = 3.24 + .66 * VERTEX.z;
        plane = approach;
    }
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
    int look = int(round(287. * COLOR.a));
    int region = look / 32;
    int faction = look % 8;
    float grade = float((look / 8) % 4) / 3.;
    float apron = smoothstep(2.42, 3.0, approach.y);
    float across = abs(mix(p.x, approach.x, apron));
    float road = 1. - smoothstep(.31, .56, across + .19 * grit);
    float lane = 1. - smoothstep(.09, .32, min(abs(p.y - 1.45), abs(p.y + .08)) + .21 * grit);
    float path = max(road, .81 * lane) * floor_face;
    float wear = smoothstep(3.09, 3.49, approach.y + .21 * grit + .34 * across * across);
    float setts = mix(1., (.10 + .86 * grade) * path * (1. - .68 * wear), floor_face);

    // Local building stone, with soil and vegetation surviving at the verges.
    vec3 tint = vec3(1.13, 1.04, .87); // Haven limestone
    vec3 verge = vec3(1.);
    vec2 blocks = vec2(4.1, 6.2);
    if (faction == 1) { // Sylvan: moss between wide stepping stones
        tint = vec3(.83, .91, .64);
        verge = vec3(.46, .95, .38);
        blocks = vec2(3.2, 4.2);
    } else if (faction == 2) { // Academy: pale glazed squares
        tint = vec3(.89, 1.08, 1.19);
        blocks = vec2(4.2);
    } else if (faction == 3) { // Necropolis: long slate slabs
        tint = vec3(.63, .73, .86);
        verge = vec3(.55, .63, .75);
        blocks = vec2(2.9, 6.7);
    } else if (faction == 4) { // Inferno: soot and fired clay
        tint = vec3(.91, .47, .32);
        verge = vec3(.52, .31, .26);
        blocks = vec2(4.8, 7.5);
    } else if (faction == 5) { // Dungeon: violet basalt
        tint = vec3(.68, .55, .99);
        verge = vec3(.53, .42, .81);
        blocks = vec2(3.5, 5.);
    } else if (faction == 6) { // Stronghold: rough sandstone
        tint = vec3(1.13, .76, .46);
        blocks = vec2(3.4, 5.4);
    } else if (faction == 7) { // Bestiary: damp, silt-covered causeway
        tint = vec3(.86, .84, .58);
        verge = vec3(.59, .73, .41);
        blocks = vec2(2.5, 7.6);
    }

    // Filter the bevel before the row offset, which jumps half a block.
    // Blend to the course average once a pixel covers several joints.
    vec2 course = p * mix(vec2(3.1, 5.), blocks, floor_face);
    vec2 span = fwidth(course);
    float pixel = max(span.x, span.y);
    float resolved = 1. - smoothstep(.16, .60, pixel);
    course += .13 * grit;
    course.x += (faction == 2 ? 0. : .5) * mod(floor(course.y), 2.);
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
    yard *= mix(verge, tint, max(path, 1. - floor_face));
    yard *= 1. + .12 * road * floor_face;
    if (region == 8) {
        yard = mix(yard, vec3(.51, .57, .67), (.46 + .34 * grit) * (1. - .84 * path + .48 * wear) * floor_face);
    } else if (region == 5 || region == 6 || region == 7) {
        yard = mix(yard, chips.rgb * vec3(.40, .35, .43), .64 - .30 * path);
    } else if (region == 2 || region == 3) {
        yard *= mix(vec3(.61, .82, .58), vec3(.94, .97, .87), path);
    }

    vec4 detail = mix(soil, rock, mix(.22, .88, setts));
    vec2 bevel = sign(edge) * lip * (1. - lip) * vec2(1., -1.);
    vec2 relief = (detail.rg - .5) * .74 + bevel * .68 * resolved * setts;
    // On a connected road the separate trampled apron sits just below that
    // chipped edge. Its outer end takes on the dirt, gravel or cobble colour.
    if (track_link) {
        float travel = smoothstep(3.30, 3.90, approach.y);
        float width = mix(.48, .23, (approach.y - 3.24) / .66);
        if (across > width - .023 + .09 * grit || approach.y > 3.88 + .10 * grit) discard;
        vec3 track = mix(dust.rgb * 1.55, chips.rgb * .84, COLOR.b * COLOR.b);
        yard = mix(yard, track, .91 * travel);
        yard *= 1. - .24 * smoothstep(.62, 1., across / width);
    } else if (approach.y > 3. && approach.y > 3.43 - .32 * approach.x * approach.x + .14 * grit - .045 * joint * resolved) {
        discard;
    }
    ALBEDO = yard;
    NORMAL_MAP = vec3(clamp(.5 + relief, vec2(.04), vec2(.96)), 1.);
    float polish = faction == 2 || faction == 7 ? .20 : .085;
    ROUGHNESS = clamp(detail.b - polish * path * setts, .51, .98);
    AO = detail.a * (1. - .18 * setts * joint * resolved);
    AO_LIGHT_AFFECT = .65;
}
