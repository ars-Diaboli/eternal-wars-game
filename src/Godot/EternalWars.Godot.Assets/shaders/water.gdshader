// Flat water sheets at sea level, covering deep and shallow water and a tile round them.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, specular_schlick_ggx;
#include "map_grading.gdshaderinc"

// R = the shown ground's height in cells; `bed_density` texels a tile, (width * density + 1) by (height * density + 1).
uniform sampler2D bed_heights : filter_linear, repeat_disable;
uniform vec2 corner_count = vec2(2.0);
uniform float bed_density = 1.0;
uniform float tile_size = 1.0;
// The level's base in world height: a corner height of 0 is here.
uniform float floor_y = 0.0;

uniform sampler2D wave_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D surface_picture : source_color, hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform int kind : hint_enum("Temperate", "Lava", "Acid", "Subterranean", "Cursed lands", "Peat swamp", "Tropical", "Dark pond") = 0;
uniform float phase = -1.0; // A fixed phase allows reproducible captures. Negative follows the clock.
// The game supplies one style per tile. Standalone previews use the uniform above.
uniform sampler2D surface_styles : filter_nearest, repeat_disable;
uniform vec2 map_size = vec2(0.0);

varying vec3 world;

#include "smoke_visibility.gdshaderinc"
#include "precipitation.gdshaderinc"
uniform bool has_air = false;
uniform bool reflect_banks = false;
global uniform bool map_specular_aa;
uniform sampler2D bank_color : hint_screen_texture, filter_linear, repeat_disable;

// Trace a short distance into the opaque scene. Reject foreground objects,
// missing geometry, the screen edge and any source behind the fog mask.
vec4 bank_reflection(vec3 origin, vec3 ray, mat4 projection, mat4 inverse_projection, mat4 inverse_view, out float contact) {
	contact = 0.0;
	// Both projections are constant along this ray. Reconstruct the full
	// position only once a depth sample can actually touch the bank.
	vec4 start_clip = projection * vec4(origin, 1.0);
	vec4 step_clip = projection * vec4(ray, 0.0);
	for (int i = 1; i <= 10; i++) {
		float distance_along = float(i) * (0.055 + 0.021 * float(i));
		vec4 clip = start_clip + step_clip * distance_along;
		if (clip.w <= 0.0) { break; }
		vec2 uv = clip.xy / clip.w * 0.5 + 0.5;
		vec2 margin = min(uv, 1.0 - uv);
		if (min(margin.x, margin.y) < 0.002) { break; }
		float z = textureLod(fog_depth, uv, 0.0).r;
		vec4 hit = inverse_projection * vec4(uv * 2.0 - 1.0, z, 1.0);
		if (z <= 0.0 || hit.w <= 0.0) { continue; }
		float delta = hit.z / hit.w - (origin.z + ray.z * distance_along);
		if (delta < -0.02) { continue; }
		if (delta > 0.12 + 0.14 * distance_along) { break; }
		vec3 view_hit = hit.xyz / hit.w;
		vec3 point = (inverse_view * vec4(view_hit, 1.0)).xyz;
		if (point.y < world.y + 0.024) { break; }
		float weight = clear_air(point.xz) * smoothstep(0.002, 0.042, min(margin.x, margin.y));
		contact = weight * (1.0 - smoothstep(0.075, 0.36, distance_along));
		weight *= 1.0 - smoothstep(0.45, 2.66, distance_along);
		return vec4(min(textureLod(bank_color, uv, 0.0).rgb, vec3(0.6)), weight);
	}
	return vec4(0.0);
}

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x), mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x), u.y);
}

#include "cloud_shadows.gdshaderinc"

// The bed's height in cells at a world point: texel (i, j) is at world ((i / density - 0.5), (j / density - 0.5)) tiles, its centre at i + 0.5.
float bed_at(vec2 xz) {
	vec2 corner = (xz / tile_size + 0.5) * bed_density;
	return texture(bed_heights, (corner + 0.5) / corner_count).r;
}

float field(vec2 p) {
	return 0.57 * value_noise(p) + 0.28 * value_noise(p * 2.15 + 1.3) + 0.15 * value_noise(p * 5.7);
}

// Only molten crust uses cell edges. Gas rings and glints use distance to the centre.
vec2 cells(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	float a = 9.0;
	float b = 9.0;
	for (int x = -1; x <= 1; x++) {
		for (int y = -1; y <= 1; y++) {
			vec2 o = vec2(float(x), float(y));
			vec2 q = o + 0.12 + 0.76 * vec2(hash12(i + o), hash12(i + o + 7.13)) - f;
			float h = dot(q, q);
			b = min(b, max(a, h));
			a = min(a, h);
		}
	}
	return vec2(sqrt(a), sqrt(b) - sqrt(a));
}

// Flat pads sit in small patches on sheltered water. A cleft and a turned rim distinguish
// their silhouettes from the fine duckweed below, even when the animation is paused.
vec4 leaves(vec2 p, vec2 drift) {
    vec2 patch = p * 0.81;
    vec2 id = floor(patch);
    float seed = hash12(id + 17.26);
    if (seed < 0.66) {
        return vec4(0.0);
    }
    vec2 at = fract(patch) - 0.5 - 0.23 * (vec2(hash12(id), hash12(id + 2.85)) - 0.5);
    float turn = seed * 32.0;
    vec2 axis = vec2(cos(turn), sin(turn));
    at = vec2(dot(at, axis), dot(at, vec2(-axis.y, axis.x))) + drift * 0.012;
    vec4 leaf = vec4(0.0);
    for (int i = 0; i < 5; i++) {
        float a = float(i) * 2.39 + 0.4 * seed;
        vec2 dir = vec2(cos(a), sin(a));
        float age = hash12(id + 3.27 * float(i));
        vec2 d = at - dir * (i == 0 ? 0.0 : (0.157 + 0.097 * age));
        float radius = (i == 0 ? 0.097 : 0.046 + 0.04 * age);
        float r = length(d) / radius;
        if (r < 1.48) {
            float cut = smoothstep(-0.006, 0.007, abs(dot(d, vec2(-dir.y, dir.x))) - 0.26 * dot(d, dir));
            float disc = (1.0 - smoothstep(0.82, 1.04, r)) * cut;
            float rim = smoothstep(0.65, 1.0, r) * smoothstep(0.0, 0.05, -d.y);
            vec3 green = mix(vec3(0.033, 0.082, 0.012), vec3(0.19, 0.295, 0.042), age);
            green *= 0.91 + 0.67 * rim + 0.24 * (1.0 - r);
            float shade = 0.63 * (1.0 - smoothstep(0.88, 1.34, length(d - vec2(0.013)) / radius));
            if (i == 0 && age > 0.68) {
                float petal = 0.32 + 0.064 * cos(6.0 * atan(d.y, d.x + 0.00001));
                green = mix(green, vec3(0.88, 0.74, 0.61), 1.0 - smoothstep(petal, petal + 0.08, r));
                disc = max(disc, 1.0 - smoothstep(0.2, 0.3, r));
            }
            float cover = max(disc, shade);
            if (cover > leaf.a) {
                leaf = vec4(mix(vec3(0.006, 0.015, 0.005), green, disc), cover);
            }
        }
    }
    return leaf;
}

void fragment() {
	vec2 p = world.xz / tile_size;
	int style = kind;
	if (map_size.x > 0.0) {
		style = int(round(texture(surface_styles, (p + 0.5) / map_size).r * 255.0));
	}
	// Linear colours. Settings are absorption, wave strength, reflection and foam.
	vec3 shelf, basin, crest;
	vec4 settings;
	if (style == 0) { // Temperate
		shelf = vec3(0.000000, 0.088656, 0.097587);
		basin = vec3(0.000000, 0.007499, 0.026241);
		crest = vec3(0.084376, 0.313989, 0.417885);
		settings = vec4(3.55, 0.68, 0.14, 0.76);
	}
	else if (style == 1) { // Lava
		shelf = vec3(1.000000, 0.138432, 0.002125);
		basin = vec3(0.162029, 0.009134, 0.009721);
		crest = vec3(1.000000, 0.913099, 0.250158);
		settings = vec4(4.00, 0.23, 0.00, 0.00);
	}
	else if (style == 2) { // Acid
		shelf = vec3(0.127438, 0.205079, 0.021219);
		basin = vec3(0.031896, 0.063010, 0.006995);
		crest = vec3(0.304987, 0.412543, 0.084376);
		settings = vec4(3.00, 0.39, 0.12, 0.30);
	}
	else if (style == 3) { // Subterranean
		shelf = vec3(0.017642, 0.130136, 0.496933);
		basin = vec3(0.005605, 0.004025, 0.039546);
		crest = vec3(0.215861, 0.955973, 1.000000);
		settings = vec4(3.00, 0.44, 0.37, 0.31);
	}
	else if (style == 4) { // Cursed lands
		shelf = vec3(0.215861, 0.007499, 0.011612);
		basin = vec3(0.036889, 0.002732, 0.005182);
		crest = vec3(0.723055, 0.162029, 0.111932);
		settings = vec4(3.70, 0.36, 0.15, 0.25);
	}
	else if (style == 5) { // Peat swamp
		shelf = vec3(0.116971, 0.064803, 0.015209);
		basin = vec3(0.003677, 0.010330, 0.006995);
		crest = vec3(0.313989, 0.467784, 0.056128);
		settings = vec4(4.10, 0.23, 0.09, 0.04);
	}
	else if (style == 6) { // Tropical
		shelf = vec3(0.000000, 0.491021, 0.439657);
		basin = vec3(0.000000, 0.031896, 0.341914);
		crest = vec3(0.162029, 0.693872, 0.715694);
		settings = vec4(3.15, 0.74, 0.22, 1.00);
	}
	else { // Dark pond
		shelf = vec3(0.016807, 0.095307, 0.046665);
		basin = vec3(0.000000, 0.006512, 0.003677);
		crest = vec3(0.082283, 0.242281, 0.104616);
		settings = vec4(4.05, 0.26, 0.18, 0.04);
	}
	float depth = max(0.0, (world.y - floor_y) / tile_size - bed_at(world.xz));
	float clock = phase < 0.0 ? TIME * (TAU / 5.12) : phase;
	vec2 t = vec2(cos(clock), sin(clock)), s = vec2(cos(2.0 * clock), -sin(2.0 * clock));
	vec2 w = p * vec2(0.23, 0.44);
	vec2 n = texture(wave_normal, w + t * 0.057).xy - 0.5;
	n += 0.57 * (texture(wave_normal, vec2(w.y, -w.x) * 1.87 + s * 0.043).xy - 0.5);
	n += 0.25 * (texture(wave_normal, w * 4.4 - t * 0.15).xy - 0.5);
	vec2 warp = vec2(field(p * 1.1 + t * 0.15), field(p * 1.3 + 4.3 - s * 0.08)) - 0.5;
	float cloud = field(p * 0.52 + warp * 0.45 + 0.15 * t);
	float grain = field(p * 6.0 + warp * 2.0 + t * 0.21);
	// Close the sea against the cliff rim in the extra tile outside the map.
	// Fade the actual depth so foam, wavelets and the visible bed agree (ADR-626).
	if (map_size.x > 0.0) {
		vec2 inside = min(p + 0.5, map_size - p - 0.5);
		float margin = min(inside.x, inside.y);
		if (margin < 0.55) {
			float bank = field(p * 0.58) * 0.62 + value_noise(p * 1.45) * 0.26 + value_noise(p * 5.3) * 0.12;
			float reach = clamp(0.52 + (bank - 0.5) * 1.62, 0.11, 0.91);
			float rim = max(0.0, margin + reach);
			depth *= smoothstep(0.0, 0.64, rim);
			depth = mix(min(depth, rim * 0.22), depth, smoothstep(0.0, 0.55, margin));
		}
	}
	float h = max(0.0, depth * (0.8 + cloud * 0.4) + 0.022 * (grain - 0.5));
	float clear = exp(-h * settings.x);
	vec3 col = mix(basin.rgb, shelf.rgb, clear);
	vec3 emit = vec3(0);
	float foam = 0.0;
	float alpha = mix(0.985, 0.50, clear);
	float rough = 0.23;
	vec2 slope = n * settings.y + 0.14 * warp;
	float wind = field(p * vec2(2.4, 11.0) + warp * 1.52 + t * 0.48) - 0.5;
	float ripple = dot(n, vec2(0.83, -0.6)) + wind * 0.84;
	float sky = smoothstep(0.22, 0.85, cloud + ripple * 0.42);
	// This painted glint bypasses the light's roughness limiter (ADR-723).
	// Only widen its transition if it spans less than a pixel, at most doubling it.
	float glint = ripple + warp.x * 0.23;
	float extra = map_specular_aa ? clamp(0.5 * (fwidth(glint) - 0.19), 0.0, 0.095) : 0.0;
	float sparkle = smoothstep(0.24 - extra, 0.43 + extra, glint);
	if (style == 1) {
		vec2 lava = cells(p * 1.36 + warp * 0.87 + 0.065 * t);
		float heat = 1.0 - smoothstep(0.012, 0.14, lava.y + (0.52 - grain) * 0.27);
		float crust = field(p * 3.0 + warp * 1.6 + t * 0.14);
		heat = max(heat, smoothstep(0.5, 0.8, crust + warp.y * 0.27));
		heat = max(heat, 1.0 - smoothstep(0.02, 0.13, h + grain * 0.08));
		col = mix(vec3(0.012, 0.005, 0.009), vec3(0.121, 0.014, 0.009), grain);
		emit = vec3(1.0, 0.013, 0.0004) * pow(heat, 1.72) * 1.85 + vec3(1.0, 0.137, 0.003) * pow(heat, 6.0) * (0.42 + cloud);
		alpha = 1.0;
		rough = 0.84;
	} else {
		float edge = h + 0.042 * warp.x + 0.024 * (grain - 0.5);
		float breakline = 0.5 + 0.5 * cos(edge * 47.0 + clock * 2.0 + warp.y * 4.0);
		float lace = smoothstep(0.37, 0.73, grain + 0.25 * breakline);
		foam = settings.w * lace * (0.72 * (1.0 - smoothstep(0.015, 0.095, edge)) + 0.44 * smoothstep(0.76, 1.0, breakline) * (1.0 - smoothstep(0.02, 0.29, h)));
		col *= 0.74 + cloud * 0.45 + wind * 0.65;
		col += crest.rgb * (settings.z * (0.012 + 0.085 * sky * sky + 1.4 * sparkle));
		col += shelf.rgb * 0.11 * texture(surface_picture, p * 0.21 + t * 0.03).rgb;
		if (style == 2 || style == 3 || style == 4) {
			vec2 pool = cells(3.3 * p + warp * 1.4 + n * 0.26 + t * 0.13);
			float filament = 1.0 - smoothstep(0.005, 0.09, abs(field(p * 1.6 + warp * 2.0 + t * 0.22) - 0.51));
			emit += shelf.rgb * (0.04 + 0.34 * filament * filament) * (0.36 + grain) * (0.42 + clear);
			float star = 1.0 - smoothstep(0.014, 0.062, pool.x);
			emit += crest.rgb * star * smoothstep(0.45, 0.7, grain) * 2.1;
			if (style == 2) {
				float bubble = 1.0 - smoothstep(0.009, 0.032, abs(pool.x - 0.11 - 0.048 * t.y));
				emit += crest.rgb * bubble * smoothstep(0.58, 0.73, grain) * 0.74;
				emit *= 0.39;
			}
			alpha = mix(0.99, 0.78, clear);
		}
		if (style == 6) {
			col *= vec3(0.045, 0.94, 1.24);
			alpha = mix(0.995, 0.87, clear);
		}
		if (style == 0) {
			col *= vec3(0.40, 1.16, 0.94);
			// A scattering layer between the turquoise shelf and the deep blue basin.
			float scatter = exp(-1.75 * depth);
			col += mix(vec3(0.002, 0.034, 0.079), vec3(0.012, 0.122, 0.135), scatter)
				* (0.50 + 0.74 * cloud + 0.36 * wind);
			alpha = max(alpha, 0.89);
		}
		// Open water only. Two travelling swells drive the normals and short, broken crests.
		if (style == 0 || style == 6) {
			float swell = dot(p, vec2(3.1, 13.8)) - clock * 2.0 + warp.x * 6.0 + cloud * 5.0;
			float chop = dot(p, vec2(-7.3, 25.0)) - clock * 3.0 + warp.y * 9.0 + 1.5 * grain;
			float wave = sin(swell) + 0.38 * sin(chop);
			float lift = smoothstep(0.01, 0.14, depth);
			slope += lift * settings.y * (vec2(0.035, 0.16) * cos(swell) + vec2(-0.026, 0.092) * cos(chop));
			float whitecap = smoothstep(0.88, 1.34, wave) * smoothstep(0.49, 0.76, grain + wind * 0.48);
			float glimmer = smoothstep(0.87, 1.20, wave + ripple * 0.64)
				* smoothstep(0.48, 0.81, grain + 0.23 * sky);
			vec3 reflected = mix(vec3(0.013, 0.046, 0.101), vec3(0.093, 0.24, 0.34), sky);
			col += lift * settings.z * (reflected + vec3(0.73, 0.91, 1.0) * glimmer * 0.85);
			emit += lift * reflected * 0.075;
			col *= 1.0 + 0.085 * lift * wave;
			foam += settings.w * lift * whitecap * 0.16;
			// Lap toward the shore and fade out before deep water (ADR-489).
			float wash = smoothstep(0.88, 0.995, breakline) * smoothstep(0.32, 0.68, grain);
			foam += settings.w * wash * (1.0 - smoothstep(0.03, 0.24, h)) * 0.28;
		}
		if (style == 5) {
			float mat = field(p * 1.13 + warp * 2.7 + t * 0.055);
			float cover = smoothstep(0.48, 0.62, mat + 0.18 * clear + 0.12 * (grain - 0.5));
			float leaf = smoothstep(0.45, 0.67, value_noise(p * 49.0 + t * 0.4));
			float stain = field(p * 0.67 + warp * 2.1 + t * 0.13);
			col = mix(col, vec3(0.034, 0.019, 0.005), smoothstep(0.41, 0.78, stain) * 0.75);
			col *= 0.61;
			vec3 moss = mix(vec3(0.032, 0.050, 0.008), crest.rgb, (0.22 + 0.66 * leaf) * (0.42 + 0.58 * cloud));
			col = mix(col, moss, cover * (0.65 + 0.35 * leaf));
			alpha = max(alpha, 0.96);
			rough += cover * 0.45;
		}
		if (style == 7) {
			col *= vec3(0.42, 0.65, 0.47);
			alpha = max(alpha, 0.94);
			float algae = smoothstep(0.65, 0.76, grain * 0.47 + cloud * 0.53 + 0.20 * clear);
			col = mix(col, crest.rgb * (0.33 + 0.46 * grain), algae * 0.83);
			rough += algae * 0.45;
		}
	}
	vec3 normal_world = normalize(vec3(slope.x, 1.0, -slope.y));
	float shoreline = smoothstep(0.0, 0.019, h) * smoothstep(0.0, 0.01, depth);
	// Shallow shelves reveal stone and sand under shifting patches of refracted light.
	// Only natural water transmits the pattern. The deep channel keeps its own colour.
	if ((style == 0 || style == 6 || style == 7) && depth < 0.67) {
		float lit_bed = smoothstep(0.015, 0.095, depth) * (1.0 - smoothstep(0.19, 0.67, depth));
		vec2 sun = p * 3.4 + warp * 1.62 + n * 0.26 + s * 0.083;
		vec2 stones = cells(sun);
		float ray = stones.y;
		// Submerged cobbles on broken shelves. Distortion moves over a fixed bed.
		float bar = smoothstep(0.54, 0.81, value_noise(p * 1.43) + 0.16 * cloud);
		float pebble = (1.0 - smoothstep(0.18, 0.39, stones.x)) * smoothstep(0.022, 0.086, ray);
		vec3 rock = mix(col * 0.41, shelf.rgb * (0.59 + 0.81 * grain), pebble);
		col = mix(col, rock, lit_bed * bar * 0.58);
		float caustic = 1.0 - smoothstep(0.01, 0.11, ray);
		// Submerged ribbons sway at their tips. Their roots stay fixed to the bed.
		vec2 plant = p * vec2(3.2, 2.8) + n * 0.12;
		float sprout = hash12(floor(plant));
		vec2 blade = fract(plant) - 0.5;
		float height = 0.5 - blade.y;
		blade.x += height * 0.14 * sin(clock + sprout * 32.0 + height * 3.0);
		float frond = abs(abs(blade.x) - 0.28 * height);
		float weed = 1.0 - smoothstep(0.013, 0.083, min(abs(blade.x), frond));
		weed *= smoothstep(0.72, 0.92, sprout) * sin(PI * height);
		col = mix(col, vec3(0.017, 0.099, 0.053), weed * lit_bed * 0.61);
		vec3 bed_light = style == 7 ? vec3(0.09, 0.15, 0.043) :
			(style == 6 ? vec3(0.17, 0.60, 0.47) : vec3(0.042, 0.225, 0.218));
		col += bed_light * lit_bed * (0.16 + grain * 0.22 + caustic * (0.12 + 0.28 * sky));
		alpha = mix(alpha, min(alpha, 0.70 + 0.18 * grain), lit_bed * (1.0 - clamp(foam, 0.0, 1.0)));
	}
	if (style == 0 || style == 6) {
		vec3 eye = normalize(CAMERA_POSITION_WORLD - world);
		float grazing = 1.0 - smoothstep(0.0, 0.4, dot(normal_world, eye));
		col = mix(col, vec3(0.214, 0.319, 0.420), 0.35 * grazing * grazing);

		// Restore the original absorption and swash in the shallows (ADR-489).
		// Use true depth so wave noise cannot move the transparency boundary.
		float path = depth / max(eye.y, 0.25);
		float shallow_alpha = mix(0.35, 0.94, 1.0 - exp(-2.6 * path));
		float fresnel = pow(1.0 - clamp(dot(normal_world, eye), 0.0, 1.0), 5.0);
		shallow_alpha = max(foam, mix(shallow_alpha, 1.0, fresnel * 0.4));
		alpha = mix(min(shallow_alpha, 1.0), alpha, smoothstep(0.055, 0.26, depth));
		float swash = 0.02 * (1.8 + 0.8 * sin(clock + grain * 2.0));
		shoreline = smoothstep(0.0, swash, depth);
		// Broken wavelets follow the actual bed contour even at a diagonal cove.
		float curl = 0.085 + 0.028 * sin(clock * 2.0 + warp.x * 5.0 + cloud * 3.0);
		float fringe = 1.0 - smoothstep(0.009, 0.054, abs(depth - curl + 0.05 * (grain - 0.5)));
		float froth = fringe * smoothstep(0.31, 0.66, grain + wind * 0.41);
		crest = mix(crest, vec3(0.70, 0.89, 0.89), 0.65 * fringe);
		foam += 0.54 * settings.w * froth;
		alpha = max(alpha, 0.86 * froth);
	}
	if (style == 0 || style >= 5) {
		if (has_air) {
			float shower = weather_at(p).r * front(p, TIME);
			if (shower > 0.01) {
				vec2 cell = p * 3.9;
				float age = fract(TIME * 1.64 + hash12(floor(cell)));
				float ring = abs(length(fract(cell) - 0.5) - 0.44 * age);
				foam += 0.22 * shower * sin(PI * age) * (1.0 - smoothstep(0.01, 0.074, ring));
			}
		}
		if (reflect_banks && depth < 1.2 && clear_air(world.xz) > 0.5) {
			vec3 up = mat3(VIEW_MATRIX) * normalize(vec3(slope.x * 0.19, 1.0, -slope.y * 0.19));
			float contact;
			vec4 bank = bank_reflection(VERTEX, reflect(-VIEW, up), PROJECTION_MATRIX, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX, contact);
			float weight = bank.a * (1.0 - smoothstep(0.66, 1.2, depth));
			col *= 1.0 - 0.29 * weight;
			emit += bank.rgb * 0.19 * weight;
			// A broken line of foam gathers where a piling or rock interrupts the surface.
			foam += 0.16 * contact * smoothstep(0.34, 0.69, grain + wind * 0.41);
		}
	}
	if ((style == 5 || style == 7) && depth > 0.033 && depth < 0.83) {
		vec4 pads = leaves(p, t + warp);
		float cover = pads.a * smoothstep(0.033, 0.11, depth) * (1.0 - smoothstep(0.47, 0.83, depth));
		col = mix(col, pads.rgb, cover);
		foam *= 1.0 - cover;
		alpha = max(alpha, cover);
		rough = mix(rough, 0.79, cover);
		normal_world = normalize(mix(normal_world, vec3(0.0, 1.0, 0.0), cover));
	}
	if (cloud_shadow > 0.0) {
		col *= 1.0 - cloud_shadow * 0.8 * clouds_at(p);
	}
	ALBEDO = mix(col, crest.rgb, min(foam, 1.0));
	EMISSION = emit;
	ALPHA = alpha * shoreline;
	NORMAL = normalize((VIEW_MATRIX * vec4(normal_world, 0.0)).xyz);
	ROUGHNESS = rough + foam * 0.36;
	SPECULAR = 0.32;
    grade_surface(ALBEDO, EMISSION, VERTEX, INV_VIEW_MATRIX);
}
