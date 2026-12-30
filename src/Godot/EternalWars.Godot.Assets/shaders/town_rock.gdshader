// Project one continuous layer over adjoining crags, keeping the snow and moss painted at their crests.
shader_type spatial;
uniform sampler2D cliff : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cliff_ao : filter_linear_mipmap, repeat_enable;
uniform sampler2D gravel : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
// Terrain passes the local shelf colour. Masonry uses the same grain without geological layers.
uniform vec4 shelf : source_color = vec4(0.0);
uniform float cover = 0.0;
uniform float bedding = 0.0;
varying vec3 world;
varying vec3 weights;
varying float upward;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    vec3 n = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    upward = n.y;
    n *= n;
    n *= n;
    weights = n / max(.0001, n.x + n.y + n.z);
    COLOR.rgb = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + .055) / 1.055, vec3(2.4)), step(vec3(.04045), COLOR.rgb));
}

void fragment() {
    vec3 p = world / vec3(5.4, -4.4, 5.4);
    float grain = dot(weights, vec3(texture(cliff, p.zy).g, texture(cliff, p.xz).g, texture(cliff, p.xy).g));
    // Keep fine fractures aligned with the triplanar stone. The crevices
    // retain dampness longer than a dry exposed face.
    float cavity = 1.0 - dot(weights, vec3(texture(cliff_ao, p.zy).r, texture(cliff_ao, p.xz).r, texture(cliff_ao, p.xy).r));
    cavity *= 1.0 - smoothstep(.04, .22, length(fwidth(p)));
    // At town distances the fine strata merge. Keep mottled inclusions large
    // enough to resolve without repeating the same horizontal strata at two scales.
    vec3 scree = world / 85.0;
    float detail = dot(weights, vec3(texture(gravel, scree.zy).g, texture(gravel, scree.xz).g, texture(gravel, scree.xy).g));
    float face = clamp(.34 + grain * 3.75 + (detail - .21) * 1.85, .29, 1.63);
    vec3 stone = COLOR.rgb;
    float relief = .052 * grain + .07 * detail - .026 * cavity;
    float wet = 0.0;
    if (shelf.a > .5 && COLOR.a > .5) {
        // A second, much larger exposure breaks the repeat across neighbouring cliff faces.
        // Stretch the volcanic grain vertically along the cooling joints of the columns.
        vec3 q = world / vec3(24.6, -mix(31.0, 12.0, bedding), 24.6);
        // Carry dipping beds over separate pieces at the same elevation.
        // Vary the dip over several metres to interrupt straight texture runs.
        float dip = dot(world.xz, vec2(.15, -.09)) + sin(dot(world.xz, vec2(.12, .051))) * 1.9;
        q.y += bedding * (dip * .061 + (detail - .21) * .31);
        float erosion = dot(weights, vec3(texture(cliff, q.zy).g, texture(cliff, q.xz).g, texture(cliff, q.xy).g));
        float fracture = clamp((erosion - .17) * 4.0, -.62, .76);
        // Beds outcrop on steep faces and break up at eroded edges. Keep them
        // off the grassy caps and avoid ruling a line through every neighbouring crag.
        float exposure = texture(cliff, (world.xz + world.y * vec2(.31, .75)) * .017).r;
        float layer = (world.y - dip + .82 * fracture + 2.4 * exposure) * .24;
        float seam = abs(fract(layer) - .5);
        float resolved = (1.0 - smoothstep(.10, .45, fwidth(layer))) * (1.0 - smoothstep(.3, .8, upward));
        float ledge = resolved * bedding * smoothstep(.09, .24, exposure) * (smoothstep(.0, .14, seam) - .86);
        float deposit = cover * smoothstep(.19, .89, upward + .6 * fracture + .47 * (.18 - grain)
            + clamp(.37 - 2.4 * exposure, -.42, .25));
        stone = mix(stone, shelf.rgb, deposit);
        face = clamp(.69 * face + .31 + .76 * fracture + .65 * ledge, .24, 1.8);
        relief += (.055 * fracture + .028 * ledge) * (1.0 - .78 * deposit);
        wet = (1.0 - smoothstep(.0, 2.8, world.y + fracture - 1.6 * cavity)) * (1.0 - deposit);
        stone *= 1.0 - .23 * wet;
    }
    float base = mix(.62, 1.0, smoothstep(-.1, 1.2, world.y));
    ALBEDO = stone * mix(face, 1.0, .39 * smoothstep(.3, .8, stone.b)) * base;
    // Perturb in view space so both crests and steep faces follow the same stone strata.
    vec3 dx = dFdx(VERTEX);
    vec3 dy = dFdy(VERTEX);
    vec3 u = cross(dy, NORMAL);
    vec3 v = cross(NORMAL, dx);
    float det = dot(dx, u);
    vec3 grad = (dFdx(relief)*u + dFdy(relief)*v) / max(abs(det), .00001);
    // At grazing angles even a small change across a pixel quad can turn a facet
    // away from the light. Limit the bump slope, particularly on snow and ice.
    float strength = mix(.29, .095, smoothstep(.16, .69, stone.b));
    NORMAL = normalize(NORMAL - sign(det) * grad * strength / (strength + length(grad)));
    // Diffuse bounce falls away under the overhangs and at the foot of the scarp.
    AO = 1.0 - clamp(.86 * cavity + .24 * (1.0 - smoothstep(-.64, .08, upward)) + .48 * (1.0 - base), .0, .56);
    AO_LIGHT_AFFECT = .29;
    ROUGHNESS = clamp(.97 - .38*grain, .68, .96) - .26 * wet;
    SPECULAR = .16 + .18 * wet;
}
