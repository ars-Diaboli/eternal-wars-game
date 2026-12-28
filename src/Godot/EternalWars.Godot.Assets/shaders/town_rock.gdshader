// Project one continuous layer over adjoining crags, keeping the snow and moss painted at their crests.
shader_type spatial;
uniform sampler2D cliff : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 world;
varying vec3 weights;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    vec3 n = abs(MODEL_NORMAL_MATRIX * NORMAL);
    n *= n;
    n *= n;
    weights = n / max(.0001, n.x + n.y + n.z);
    COLOR.rgb = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + .055) / 1.055, vec3(2.4)), step(vec3(.04045), COLOR.rgb));
}

void fragment() {
    vec3 p = world / vec3(5.4, -4.4, 5.4);
    float grain = dot(weights, vec3(texture(cliff, p.zy).g, texture(cliff, p.xz).g, texture(cliff, p.xy).g));
    vec3 scree = p * 3.13;
    float detail = dot(weights, vec3(texture(cliff, scree.zy).r, texture(cliff, scree.xz).r, texture(cliff, scree.xy).r));
    float face = clamp(.09 + grain * 3.75 + detail * 1.28, .29, 1.63);
    // Sink the lowest rock into the bank and let the snow pick up less of the dark grain.
    float base = mix(.62, 1.0, smoothstep(-.1, 1.2, world.y));
    ALBEDO = COLOR.rgb * mix(face, 1.0, .39 * smoothstep(.3, .8, COLOR.b)) * base;
    // Perturb in view space so both crests and steep faces follow the same stone strata.
    vec3 dx = dFdx(VERTEX);
    vec3 dy = dFdy(VERTEX);
    vec3 u = cross(dy, NORMAL);
    vec3 v = cross(NORMAL, dx);
    float det = dot(dx, u);
    float relief = .14 * grain + .04 * detail;
    vec3 grad = (dFdx(relief)*u + dFdy(relief)*v) / max(abs(det), .00001);
    NORMAL = normalize(NORMAL - sign(det)*grad);
    ROUGHNESS = clamp(.97 - .38*grain, .68, .96);
    SPECULAR = .16;
}
