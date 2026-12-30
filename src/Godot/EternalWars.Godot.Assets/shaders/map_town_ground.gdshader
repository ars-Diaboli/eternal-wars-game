shader_type spatial;

uniform sampler2D stone : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D earth : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 local;
varying float floor_face;

void vertex() {
    // The foundation's height varies with relief. Lower only the two lip vertices to the
    // path at the gate. The top and the attached skirt share these positions.
    if (VERTEX.y == 0.0 && VERTEX.z > 2.4 && abs(VERTEX.x) < .7) {
        VERTEX.y -= COLOR.r;
    }
    local = vec3(VERTEX.x, VERTEX.y * length(MODEL_MATRIX[1].xyz), VERTEX.z);
    floor_face = NORMAL.y;
}

void fragment() {
    vec2 p = local.xz;
    vec3 chips = texture(stone, p * .55).rgb;
    vec3 dust = texture(earth, p * .37).rgb;
    vec2 course = p * vec2(4.4, 6.1);
    course.x += .5 * mod(floor(course.y), 2.);
    vec2 edge = abs(fract(course) - .5);
    float joint = smoothstep(.39, .5, max(edge.x, edge.y));
    float variation = fract(sin(dot(floor(course), vec2(74.13, 21.34))) * 437.11);
    float road = 1. - smoothstep(.34, .57, abs(p.x) + .18 * (chips.r - dust.r));
    float lane = 1. - smoothstep(.10, .33, min(abs(p.y - 1.45), abs(p.y + .08)));
    float path = max(road, lane);
    vec3 paving = (.69 * chips + .37 * dust) * (.79 + .38 * variation - .36 * joint);
    vec3 yard = mix(.62 * dust + .18 * chips, .91 * dust + .40 * chips, path);
    yard = mix(yard, paving, (.16 + .65 * COLOR.g) * path);
    int region = int(round(8. * COLOR.b));
    if (region == 8) {
        yard = mix(yard, vec3(.51, .57, .67), (.44 + .55 * chips.r) * (1. - .84 * path));
    } else if (region == 5 || region == 6 || region == 7) {
        yard = mix(yard, chips * vec3(.55, .48, .57), .68);
    } else if (region == 2 || region == 3) {
        yard *= vec3(.61, .82, .58);
    }
    vec3 stratum = texture(stone, vec2((p.x + p.y) * .8, local.y * 1.7)).rgb;
    ALBEDO = mix(stratum * .62, yard, floor_face);
    ROUGHNESS = .91;
}
