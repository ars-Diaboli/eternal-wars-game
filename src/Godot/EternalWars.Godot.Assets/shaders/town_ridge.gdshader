shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D cliff : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 stone : source_color;
uniform vec3 cover : source_color;
uniform vec3 haze : source_color;
uniform vec3 sun_direction = vec3(-.84, .34, .41);
uniform vec3 sun_tint : source_color = vec3(1.);
uniform float snowline;
uniform bool volcanic;
uniform bool cavern;
uniform float terracing;

varying vec3 site;
varying vec3 shoulder;

void vertex() {
    site = VERTEX;
    shoulder = NORMAL;
}

float hash_at(vec2 p) {
    vec3 n = fract(p.xyx * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float breakup(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(hash_at(i), hash_at(i + vec2(1., 0.)), t.x),
               mix(hash_at(i + vec2(0., 1.)), hash_at(i + vec2(1.)), t.x), t.y);
}

// The folds on a spruce drop in skirts. Broader woodland crowns break into
// irregular clumps. Both use a world-space mask that stays put during turns.
vec3 crown(vec2 uv) {
    float h = uv.y - 2.0;
    float side = (fract(uv.x) - .5) / .45;
    vec2 p = vec2(site.x - site.z * .57, site.y + site.z * .29);
    float leaves = breakup(p * 2.4);
    float clump = breakup(p * .9);
    float edge = .61 * (leaves - .5) + .66 * (clump - .5);
    float outline;
    if (snowline < 200.0) {
        float skirt = fract(4.5 * h + .33 * clump);
        outline = (.99 - h) * (1.11 - .39 * skirt) + edge * (1.0 - h);
    } else {
        float z = 2.3 * (h - .55);
        outline = .66 * max(0., 1. - z * z) + edge;
        outline += .13 * sin(28. * h + 4. * clump - 4. * abs(side));
    }
    if (abs(side) > max(.055 * (1.0 - h), outline)) discard;
    float sun = max(0., dot(normalize(shoulder), sun_direction));
    vec3 canopy = mix(cover, stone, .31) * (.54 + .87 * h + .92 * sun) * (.37 + leaves + .84 * clump);
    canopy += vec3(.094, .117, .041) * smoothstep(.49, .85, .58 * clump + .42 * leaves) * h;
    return mix(canopy, haze, .083 + floor(uv.x) * .065);
}

vec3 ridge(vec2 uv) {
    // UV.x follows successive watersheds. Negative UV.y marks the cavern vault.
    // Wrap texture coordinates around the valley and shear the strata on the flanks.
    vec2 radial = site.xz - vec2(3.0, -165.0);
    float angle = atan(radial.x, -radial.y);
    float arc = angle * mix(480.0, 1024.0, uv.x);
    float radius = length(radial);
    // Let the far cave wall disappear into the gloom. Its long triangles
    // should not contribute face normals or highlights behind the vault.
    if (cavern && uv.y < 0.0 && uv.x > .87) {
        vec2 wall = vec2(angle * 19., site.y * .009);
        float glow = .52 * breakup(wall) + .28 * breakup(wall * 3.2) + .20 * breakup(wall * 9.2);
        float depth = 1. - smoothstep(44., 195., site.y + 42. * (glow - .5));
        return mix(stone * .24, haze, .03 + (.49 + .19 * glow) * depth);
    }
    vec2 p = vec2(arc + .34 * site.y, -site.y - .26 * radius + .29 * arc);
    float bed = texture(cliff, p / vec2(203.0, 137.0)).g;
    float grain = texture(cliff, p / vec2(42.0, 64.0) + .08 * bed).r;
    vec2 cut = vec2(arc, -site.y + .039 * arc + 3.2 * bed);
    float seam = texture(cliff, cut / vec2(84.0, 26.0)).g;
    vec3 n = normalize(cross(dFdx(site), dFdy(site)));
    n *= dot(n, shoulder) < 0.0 ? -1.0 : 1.0;
    n = normalize(mix(n, shoulder, uv.y < 0.0 ? .27 : .60));
    float slope = smoothstep(.5, .91, n.y + .42 * (bed - .18));
    float sun = max(0.0, dot(n, sun_direction));
    // Broad breaks in cloud move the light across whole spurs, with smaller
    // fingers of shadow on their flanks. Keep these anchored while orbiting.
    vec2 gap = (site.xz + site.y * sun_direction.xz) * .0024;
    float shade = texture(cliff, gap + vec2(.15,.43)).g;
    float clearing = smoothstep(.08, .27, shade + .095 * bed);
    sun *= mix(.48, 1.0, clearing);
    float snow = smoothstep(snowline - 16.0, snowline + 15.0, site.y + bed * 30.0);
    float strata = mix(grain, seam, terracing * .73);
    vec3 rock = mix(stone, cover, slope);
    rock = mix(rock, vec3(.54, .62, .73), snow * slope);
    rock *= clamp(.31 + 1.34 * bed + 2.25 * strata, .3, 1.81);
    rock *= mix(vec3(.30, .38, .52), mix(vec3(1.54), 1.65 * sun_tint, .72), sun);
    if (cavern) {
        // Fissure light grazes the undersides of calcite flutes. Leave deep
        // recesses in the ceiling, with a cooler haze behind the spires.
        float glint = max(0.0, dot(n, vec3(.81, -.43, .39)));
        float rim = smoothstep(.11, .38, grain + .32 * bed) * pow(glint, 3.0);
        float pool = 1.0 - smoothstep(44., 187., site.y + 21. * bed);
        float air = .032 + (.24 + .38 * uv.x) * pool;
        rock *= uv.y < 0.0 ? .41 : .57;
        rock += vec3(.122, .089, .217) * rim * (.23 + 1.3 * seam);
        return mix(rock, haze, air);
    }
    if (volcanic) {
        float bend = .72 * sin(.064 * arc - .032 * site.y) + .43 * sin(.29 * arc + .13 * site.y);
        float fault = abs(sin(arc * .115 + bend + .44 * bed + .23 * grain));
        float lava = (1.0 - smoothstep(.02, .16, fault)) * smoothstep(.16, .37, bed);
        float vent = smoothstep(.85, .99, uv.x) * (1.0 - smoothstep(.01, .19, abs(angle + .4)));
        rock += vec3(1.0, .034, .004) * (lava * (.92 - .66 * slope) + vent * (.085 + seam));
        // Wind-blown ash hangs against the dark rock. The hotter flecks rise from below.
        vec2 drift = vec2(arc - 2.4 * TIME, site.y - 1.5 * TIME + 1.3 * sin(arc * .12 - TIME));
        float plume = texture(cliff, drift / vec2(142.0, 57.0)).r;
        float ash = texture(cliff, drift / vec2(25.0, 19.0)).r;
        rock = mix(rock, vec3(.25, .138, .15), .45 * smoothstep(.34, .58, plume + ash * .32));
        rock += vec3(.94, .048, .006) * smoothstep(.55, .81, ash + plume * .23);
    }
    // Drifting condensate pools in the lower folds of each pass. Scale by elevation
    // above each foot rather than drawing a fixed-height fog stripe across the basin.
    vec2 wind = vec2(arc - TIME * 1.2, site.y + 13.4 * bed + 7. * sin(.019 * arc));
    float cloud = texture(cliff, wind / vec2(315.0, 53.0)).g;
    float veil = 1.0 - smoothstep(5.0, 45.0 + 51.0 * uv.x, site.y - 28.0 * cloud);
    float air = .021 + .235 * uv.x + veil * (.032 + .34 * cloud);
    air *= clamp(.61 + 1.11 * cloud + .64 * bed, .67, 1.36);
    air += .045 * (1.0 - smoothstep(.0, .35, abs(angle)));
    // Scattered light over the snowfields softens the transition into the painted peaks.
    // Run streaks of exposed rock obliquely down the faces instead of along the contours.
    if (snowline < 200.0) {
        vec2 face = vec2(arc + .47 * site.y, site.y - .37 * arc);
        float ribs = texture(cliff, face / vec2(32., 75.) + .13 * grain).g;
        float drift = breakup(face * vec2(.048, .026));
        float flake = breakup(face * vec2(.21, .09) + drift);
        float snowfield = .6 * drift + .4 * flake;
        float ice = snow * smoothstep(.29, .72, n.y * .42 + snowfield + ribs - .24);
        vec3 frost = mix(vec3(.18, .24, .33), vec3(.56, .64, .72), sun);
        rock *= .44 + .91 * snowfield;
        rock = mix(rock, frost * (.56 + .68 * flake + .95 * ribs), .72 * ice);
        air = mix(air, .11 + .22 * uv.x, .45 * ice);
    }
    return mix(rock, haze, air);
}

void fragment() {
    if (UV.y > 1.) {
        ALBEDO = crown(UV);
    } else {
        ALBEDO = ridge(UV);
    }
}
