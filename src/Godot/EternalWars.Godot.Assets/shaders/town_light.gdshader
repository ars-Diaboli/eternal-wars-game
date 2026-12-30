// The glass and fire in a town use the existing two emissive surfaces. Each
// connected source has its own UV tile, assigned by tools/town_lights.py.
shader_type spatial;

uniform bool amethyst = false;
uniform bool diamond_lead = true;
uniform bool miniature = false;
uniform float gain = 1.0;
varying vec3 site;
varying vec3 face;

void vertex() {
    site = VERTEX;
    face = NORMAL;
    if (!amethyst && floor(UV.x) == 1.0) {
        // Keep the fire anchored in its grate. The tips bend independently.
        float h = clamp((fract(UV.y) - .0625) / .875, 0.0, 1.0);
        float phase = floor(UV.y) * 2.4;
        float gust = sin(4.0 * TIME - 5.1 * h + phase) + .42 * sin(9.0 * TIME - phase);
        VERTEX.xz += vec2(.111 * gust, .066 * sin(5.0 * TIME - 4.0 * h + phase)) * h;
        VERTEX.y += .107 * h * h * sin(7.0 * TIME + phase + 1.5 * gust);
    }
}

// Screen-space filtering keeps leadwork from crawling at the far terrace.
float seam(float d, float half_width, float pixel) {
    return 1.0 - smoothstep(max(0.0, half_width - pixel), half_width + pixel, d);
}

vec3 glazing(vec2 p, vec2 pixel, vec3 tint, float seed, float fresnel) {
    float x = abs(p.x - .5);
    float arch = max(0.0, p.y - .76);
    float edge = min(min(.5 - x, p.y), 1.0 - p.y);
    // Keep an inner bevel around arched lancets without closing narrow lights.
    float reveal = smoothstep(.0, .13, edge);
    float lead = seam(x, .029, pixel.x * .58);
    lead = max(lead, seam(abs(p.y - .34), .021, pixel.y * .58));
    lead = max(lead, seam(abs(p.y - .73), .018, pixel.y * .58));
    if (diamond_lead) {
        vec2 crossbars = 2.0 * vec2(p.x + p.y * 1.68, p.x - p.y * 1.68);
        vec2 lines = abs(fract(crossbars + .5) - .5);
        float pitch = 2.0 * (pixel.x + 1.68 * pixel.y);
        float fine = seam(min(lines.x, lines.y), .044, pitch * .5);
        lead = max(lead, .68 * fine * (1.0 - smoothstep(.12, .48, pitch)));
    }
    lead *= 1.0 - smoothstep(.13, .40, max(pixel.x, pixel.y));
    // Some rooms are quieter than others. A bank of glass shares a warm
    // lower light, with a second cool reflection high in the arched head.
    float room = fract(seed * .618034 + .29);
    float lit = mix(.29, 1.22, smoothstep(.08, .74, room));
    vec2 offset = (p - vec2(.34 + .30 * room, .24 + .21 * room)) * vec2(1.64, 2.6);
    float core = exp(-dot(offset, offset));
    float light = (.48 + 2.0 * core + .22 * p.y) * (.44 + .56 * reveal);
    vec3 glass = mix(tint * tint, tint, .24 + .66 * core);
    vec3 sky = vec3(.24, .39, .58) * (fresnel + arch * 1.25);
    return (lit * light * glass + sky) * (1.0 - .88 * lead);
}

vec3 fire(vec2 p, vec3 tint, float phase) {
    float t = TIME * 6.0 + phase;
    float wave = sin(9.0 * p.y - t + 3.2 * p.x) + .38 * sin(17.0 * p.y - t * 1.53);
    float tongue = abs(p.x - .5 + .18 * wave);
    float heat = clamp(1.07 - p.y + .25 * wave - .75 * tongue, 0.0, 1.0);
    float flicker = .93 + .098 * sin(t) + .064 * sin(1.91 * t);
    // Keep an orange mantle around the hot centre even after filmic tonemapping.
    // Spirit fires in the burial grounds and caverns retain their cold hues.
    vec3 edge = tint * tint * tint;
    vec3 heart = mix(tint, vec3(1.0), .28);
    if (tint.r > tint.b) {
        edge = vec3(1.0, .051, .001);
        heart = vec3(1.0, .52, .067);
    }
    return mix(edge, heart, heat * heat) * (.41 + 3.0 * heat) * flicker;
}

vec3 mineral(vec3 tint, float phase, float fresnel, float h) {
    // Layer clefts in local space and let a moving reflection catch the facets.
    float band = dot(site, vec3(2.4, 3.8, -1.7)) + .66 * sin(site.x * 5.0 + site.z);
    float planes = .5 + .5 * sin(band + .31 * sin(phase + .75 * TIME));
    float cleft = pow(planes, 18.0);
    float facet = .5 + .5 * dot(face, normalize(vec3(-.72, .59, .54)));
    float pulse = 1.0 + .065 * sin(1.41 * TIME + phase);
    float vein = .45 + .55 * sin(3.14159 * clamp(h, .0, 1.0));
    vec3 body = tint * tint * mix(tint, vec3(1.0), planes * .71);
    vec3 edge = mix(tint, vec3(1.0), .32);
    float sparkle = pow(max(0.0, sin(band * .44 - .67 * TIME + phase)), 12.0);
    return pulse * (body * (.19 + 1.63 * facet * facet + .92 * cleft) * vein
                  + edge * (.40 * cleft + 1.22 * fresnel + .68 * pow(facet, 8.0))
                  + tint * (1.72 * sparkle * cleft));
}

void fragment() {
    float kind = floor(UV.x);
    float seed = floor(UV.y);
    vec2 p = clamp((fract(UV) - .0625) / .875, vec2(0.0), vec2(1.0));
    vec2 pixel = max(fwidth(UV) / .875, vec2(.001));
    float fresnel = pow(1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), 3.0);
    float value = max(COLOR.r, max(COLOR.g, COLOR.b));
    vec3 tint = COLOR.rgb / max(.05, value);
    float phase = 2.4 * seed;
    vec3 radiance;
    if (amethyst) {
        radiance = .69 * mineral(vec3(.57, .17, 1.0), 0.0, fresnel, .5)
                 * (.22 + .85 * COLOR.b);
    } else if (kind == 0.0) {
        radiance = glazing(p, pixel, tint, seed, fresnel) * mix(.35, 1.0, value);
    } else if (kind == 1.0) {
        radiance = fire(p, tint, phase);
    } else if (kind == 2.0) {
        radiance = mineral(tint, phase, fresnel, p.y) * mix(.29, 1.0, value);
    } else {
        float core = 1.0 - smoothstep(.0, .52, abs(p.y - .47));
        float wick = .97 + .05 * sin(TIME * 4.2 + phase) + .025 * sin(TIME * 8.3 + phase);
        radiance = mix(tint * tint, tint, core) * (.56 + 1.92 * core * wick);
    }
    ALBEDO = tint * .046;
    EMISSION = gain * radiance;
    ROUGHNESS = .25;
    SPECULAR = .32;
    if (miniature) {
        vec2 span = fwidth(site.xz);
        if (kind >= 2.0 && face.y > .98 && tint.r > .95 && tint.g < .42 && tint.b < .12) {
            // Inferno's open crucibles have horizontal lids. Use local space
            // for the hot seams since their height UV is constant on top.
            float detail = 1.0 - smoothstep(.10, .38, max(span.x, span.y));
            vec2 pool = site.xz * 7.0 + phase;
            float ripple = sin(pool.x + 1.4 * sin(pool.y + .65 * TIME))
                         + .72 * sin(1.7 * pool.y - .8 * pool.x - .42 * TIME);
            float heat = mix(.42, smoothstep(.03, 1.1, abs(ripple)), detail);
            EMISSION = mix(vec3(1.5, .34, .018), vec3(.24, .013, .003), heat);
        } else if (kind >= 2.0) {
            // A broad crystal fills many more pixels from above. Compress its
            // highlights together to keep the colour and recover the facets.
            float peak = max(EMISSION.r, max(EMISSION.g, EMISSION.b));
            float facet = dot(face, normalize(vec3(-.72, .59, .54)));
            EMISSION *= (.82 + .18 * facet) / (1.0 + .72 * peak);
            ROUGHNESS = .36;
            SPECULAR = .20;
        }
    }
}
