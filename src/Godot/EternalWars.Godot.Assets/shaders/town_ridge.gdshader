shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D cliff : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 stone : source_color;
uniform vec3 cover : source_color;
uniform vec3 haze : source_color;
uniform float snowline;
uniform bool volcanic;

varying vec3 site;
varying vec3 shoulder;

void vertex() {
    site = VERTEX;
    shoulder = NORMAL;
}

void fragment() {
    // UV marks the near/far range and the crowns rooted on it. Wrap strata around the
    // basin so the flanks have the same texture scale as the head of the valley.
    vec2 radial = site.xz - vec2(3.0, -165.0);
    float arc = atan(radial.x, -radial.y) * mix(500.0, 800.0, UV.x);
    vec2 p = vec2(arc, -site.y + .16 * length(radial));
    float bed = texture(cliff, p / vec2(132.0, 91.0)).g;
    float grain = texture(cliff, p / vec2(24.0, 31.0)).r;
    vec3 n = normalize(cross(dFdx(site), dFdy(site)));
    n *= dot(n.xz, radial) > 0.0 ? -1.0 : 1.0;
    n = normalize(mix(n, shoulder, .68 * (1.0 - UV.y)));
    float slope = smoothstep(.47, .89, n.y + .33 * (bed - .2));
    float sun = max(0.0, dot(n, normalize(vec3(-.69, .62, .32))));
    float snow = smoothstep(snowline - 16.0, snowline + 15.0, site.y + bed * 30.0);
    vec3 rock = mix(stone, cover, max(slope, UV.y));
    rock = mix(rock, vec3(.47, .54, .62), snow * slope * (1.0 - UV.y));
    rock *= clamp(.48 + 1.43 * bed + 1.26 * grain, .42, 1.57) * (.54 + .67 * sun);
    if (volcanic) {
        float bend = .72 * sin(.064 * arc - .032 * site.y) + .43 * sin(.29 * arc + .13 * site.y);
        float seam = abs(sin(arc * .115 + bend + .44 * bed + .23 * grain));
        float lava = (1.0 - smoothstep(.02, .16, seam)) * smoothstep(.16, .37, bed);
        rock += vec3(.96, .14, .011) * lava * (.92 - .66 * slope);
        // Wind-blown ash hangs against the dark rock. The hotter flecks rise from below.
        vec2 drift = vec2(arc - 2.4 * TIME, site.y - 1.5 * TIME + 1.3 * sin(arc * .12 - TIME));
        float plume = texture(cliff, drift / vec2(142.0, 57.0)).r;
        float ash = texture(cliff, drift / vec2(25.0, 19.0)).r;
        rock = mix(rock, vec3(.33, .28, .27), .45 * smoothstep(.34, .58, plume + ash * .32));
        rock += vec3(.94, .22, .025) * smoothstep(.55, .81, ash + plume * .23);
    }
    // Cooler air between successive ridges. Long streamers of vapour cling to low ground.
    vec2 wind = vec2(arc - TIME * 1.2, site.y + .44 * bed);
    float cloud = texture(cliff, wind / vec2(315.0, 49.0)).g;
    float veil = 1.0 - smoothstep(5.0, 61.0, site.y - 26.0 * cloud);
    float air = .054 + .17 * UV.x + veil * (.076 + .34 * cloud);
    air *= clamp(.47 + 2.1 * cloud + .82 * bed, .62, 1.37);
    air += .07 * (1.0 - smoothstep(.0, .35, abs(radial.x) / length(radial)));
    ALBEDO = mix(rock, haze, air);
}
