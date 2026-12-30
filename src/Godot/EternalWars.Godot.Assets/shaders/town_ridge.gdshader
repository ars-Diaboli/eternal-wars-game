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

void fragment() {
    // UV.x follows successive watersheds, UV.y marks individual crowns.
    // Wrap texture coordinates around the valley and shear the strata on the flanks.
    vec2 radial = site.xz - vec2(3.0, -165.0);
    float angle = atan(radial.x, -radial.y);
    float arc = angle * mix(480.0, 1024.0, UV.x);
    float radius = length(radial);
    vec2 p = vec2(arc, -site.y - .26 * radius);
    float bed = texture(cliff, p / vec2(203.0, 137.0)).g;
    float grain = texture(cliff, p / vec2(42.0, 64.0) + .08 * bed).r;
    vec2 cut = vec2(arc, -site.y + .039 * arc + 3.2 * bed);
    float seam = texture(cliff, cut / vec2(84.0, 26.0)).g;
    vec3 n = normalize(cross(dFdx(site), dFdy(site)));
    n *= dot(n, shoulder) < 0.0 ? -1.0 : 1.0;
    n = normalize(mix(n, shoulder, .73 * (1.0 - UV.y)));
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
    vec3 rock = mix(stone, cover, max(slope, step(.5, UV.y)));
    rock = mix(rock, vec3(.54, .62, .73), snow * slope * (1.0 - UV.y));
    rock *= clamp(.31 + 1.34 * bed + 2.25 * strata, .3, 1.81);
    rock *= mix(vec3(.30, .38, .52), mix(vec3(1.54), 1.65 * sun_tint, .72), sun);
    rock *= mix(1.0, .51 + .8 * UV.y, step(.5, UV.y));
    if (cavern) {
        // Cold reflected light from fissures at the roots of limestone columns.
        float bounce = smoothstep(.19, .45, seam + .46 * bed) * max(0.0, .85 - n.y);
        rock += vec3(.083, .042, .18) * bounce;
    }
    if (volcanic) {
        float bend = .72 * sin(.064 * arc - .032 * site.y) + .43 * sin(.29 * arc + .13 * site.y);
        float fault = abs(sin(arc * .115 + bend + .44 * bed + .23 * grain));
        float lava = (1.0 - smoothstep(.02, .16, fault)) * smoothstep(.16, .37, bed);
        float vent = smoothstep(.85, .99, UV.x) * (1.0 - smoothstep(.01, .19, abs(angle + .4)));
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
    vec2 wind = vec2(arc - TIME * 1.2, site.y + 3.4 * bed);
    float cloud = texture(cliff, wind / vec2(315.0, 53.0)).g;
    float veil = 1.0 - smoothstep(5.0, 45.0 + 51.0 * UV.x, site.y - 28.0 * cloud);
    float air = .021 + .235 * UV.x + veil * (.032 + .34 * cloud);
    air *= clamp(.61 + 1.11 * cloud + .64 * bed, .67, 1.36);
    air += .045 * (1.0 - smoothstep(.0, .35, abs(angle)));
    // Scattered light over the snowfields softens the transition into the painted peaks.
    // Run streaks of exposed rock obliquely down the faces instead of along the contours.
    if (snowline < 200.0) {
        vec2 face = vec2(arc + .47 * site.y, site.y - .37 * arc);
        float ribs = texture(cliff, face / vec2(32., 75.) + .13 * grain).g;
        float ice = snow * (1.0 - UV.y);
        vec3 frost = mix(vec3(.18, .24, .33), vec3(.56, .64, .72), sun);
        rock = mix(rock, frost * (.66 + 1.26 * ribs), .47 * ice);
        air = mix(air, .20 + .36 * UV.x, .55 * ice);
    }
    ALBEDO = mix(rock, haze, air);
}
