// The spell book's open book (SpellBookView, ADR-493), drawn on a rect the book's size with room round it for its shadow: a cover of
// tooled leather with brass corner caps and a gold-leaf border, the stacked edges of the pages, and two parchment pages that sink into
// the gutter and darken towards their edges. A painted leather (tiling) or page (one page, mirrored for the right) takes the place of the
// noise when its file exists. `size` is the book's size in pixels; `margin` the room round it; VERTEX is local, so the book's corner is
// (margin, margin).
shader_type canvas_item;

uniform vec2 size = vec2(1200.0, 780.0);
uniform float margin = 40.0;
// The top sheet of the pages, in book pixels: x0, y0, x1, y1; the gutter runs down its middle.
uniform vec4 page_rect = vec4(46.0, 40.0, 1154.0, 734.0);
uniform float corner_radius = 18.0;

uniform vec4 leather : source_color = vec4(0.33, 0.12, 0.08, 1.0);
uniform vec4 leather_dark : source_color = vec4(0.13, 0.045, 0.03, 1.0);
uniform vec4 gold : source_color = vec4(0.86, 0.68, 0.34, 1.0);
uniform vec4 brass_light : source_color = vec4(0.88, 0.71, 0.40, 1.0);
uniform vec4 brass_dark : source_color = vec4(0.36, 0.25, 0.12, 1.0);
uniform vec4 parchment : source_color = vec4(0.94, 0.87, 0.71, 1.0);
uniform vec4 parchment_dark : source_color = vec4(0.72, 0.57, 0.37, 1.0);

uniform bool has_leather_art = false;
uniform sampler2D leather_art : source_color, repeat_enable, filter_linear_mipmap;
uniform float leather_art_scale = 512.0;
uniform bool has_page_art = false;
uniform sampler2D page_art : source_color, filter_linear_mipmap;
uniform bool has_corner_art = false;

float hash(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
	float value = 0.0;
	float amplitude = 0.5;
	for (int i = 0; i < 5; i++) {
		value += amplitude * noise(p);
		p = p * 2.03 + vec2(17.1, 9.2);
		amplitude *= 0.5;
	}
	return value;
}

// A rounded box's signed distance: negative inside.
float round_box(vec2 p, vec2 half_size, float r) {
	vec2 q = abs(p) - half_size + r;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

// A plain box's signed distance from its corners x0, y0, x1, y1.
float box(vec2 p, vec4 r) {
	vec2 centre = (r.xy + r.zw) * 0.5;
	vec2 q = abs(p - centre) - (r.zw - r.xy) * 0.5;
	return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
}

vec3 leather_at(vec2 p) {
	vec3 base;
	if (has_leather_art) {
		base = texture(leather_art, p / leather_art_scale).rgb;
	} else {
		float mottle = fbm(p / 110.0);
		float pebble = noise(p / 3.2) * 0.6 + noise(p / 7.5) * 0.4;
		base = mix(leather_dark.rgb, leather.rgb, 0.45 + mottle * 0.75);
		base *= 0.86 + pebble * 0.22;
		// Worn, lighter patches where hands hold it.
		base = mix(base, base * 1.35, smoothstep(0.62, 0.85, fbm(p / 60.0 + 3.0)) * 0.35);
	}
	return base;
}

vec3 parchment_at(vec2 p, float gutter) {
	vec3 base;
	if (has_page_art) {
		bool left = p.x < gutter;
		vec2 uv = left
			? vec2((p.x - page_rect.x) / (gutter - page_rect.x), (p.y - page_rect.y) / (page_rect.w - page_rect.y))
			: vec2((page_rect.z - p.x) / (page_rect.z - gutter), (p.y - page_rect.y) / (page_rect.w - page_rect.y));
		base = texture(page_art, clamp(uv, 0.0, 1.0)).rgb;
	} else {
		float stains = smoothstep(0.5, 0.95, fbm(p / 140.0 + 7.0)) * 0.30 + fbm(p / 28.0) * 0.10;
		float fibres = noise(p * vec2(0.55, 0.12)) * 0.05 + noise(p * 0.9) * 0.03;
		base = mix(parchment.rgb, parchment_dark.rgb, stains);
		base -= fibres;
		// A few foxing spots.
		float spots = smoothstep(0.78, 0.86, noise(p / 9.0)) * smoothstep(0.55, 0.75, fbm(p / 70.0 + 11.0));
		base = mix(base, parchment_dark.rgb * 0.9, spots * 0.35);
	}
	return base;
}

void fragment() {
	vec2 p = UV * (size + 2.0 * margin) - margin; // book pixels
	vec2 centre = size * 0.5;
	float gutter = (page_rect.x + page_rect.z) * 0.5;

	// The shadow the book casts on what lies behind it.
	float shadow_d = round_box(p - centre - vec2(0.0, 14.0), size * 0.5, corner_radius);
	float shadow = (1.0 - smoothstep(-10.0, margin * 0.9, shadow_d)) * 0.62;
	vec4 colour = vec4(0.0, 0.0, 0.0, shadow);

	float cover_d = round_box(p - centre, size * 0.5, corner_radius);
	if (cover_d < 1.0) {
		vec3 c = leather_at(p);
		float inside = -cover_d;
		// The board's rounded edge: lit along the top, shaded towards the bottom and the rim.
		c *= mix(0.52, 1.0, smoothstep(0.0, 34.0, inside));
		c += vec3(0.10, 0.06, 0.04) * (1.0 - smoothstep(1.5, 4.5, inside)) * (1.0 - UV.y);
		// Two gold-leaf lines tooled round the border, worn in places.
		float wear = smoothstep(0.28, 0.5, fbm(p / 16.0 + 5.0));
		float line1 = 1.0 - smoothstep(0.6, 1.6, abs(inside - 15.0));
		float line2 = 1.0 - smoothstep(0.3, 1.0, abs(inside - 21.0));
		vec3 leaf = gold.rgb * (0.75 + 0.4 * noise(p / 2.0));
		c = mix(c, leaf, (line1 * 0.95 + line2 * 0.7) * wear);
		// A blind-tooled groove inside them.
		c *= 1.0 - (1.0 - smoothstep(0.4, 1.4, abs(inside - 27.0))) * 0.35;

		// The pages: a stack of sheet edges under the top sheet, then the sheet itself.
		vec4 stack_rect = page_rect + vec4(-8.0, -3.0, 8.0, 9.0);
		float stack_d = box(p, stack_rect);
		// The pages' own shadow on the cover.
		c *= 1.0 - (1.0 - smoothstep(0.0, 12.0, stack_d)) * 0.55;
		if (stack_d < 0.5) {
			float edge = max(abs(p.x - gutter) / ((page_rect.z - page_rect.x) * 0.5), 0.0);
			float stripes = 0.5 + 0.5 * sin((p.y + p.x * 0.15) * 2.4 + noise(p * 0.3) * 2.0);
			c = mix(parchment_dark.rgb * 0.72, parchment.rgb * 0.88, stripes * 0.6 + 0.2);
			c *= 0.85 + 0.15 * edge;
		}

		float sheet_d = box(p, page_rect);
		if (sheet_d < 0.5) {
			vec3 page = parchment_at(p, gutter);
			// Darker towards the outer edges, as old paper is.
			float outer = min(min(p.x - page_rect.x, page_rect.z - p.x), min(p.y - page_rect.y, page_rect.w - p.y));
			page = mix(parchment_dark.rgb * 0.82, page, mix(0.55, 1.0, smoothstep(0.0, 46.0, outer)));
			// The pages curve down into the gutter: a soft shadow, a dark crease and a light crest.
			float from_gutter = abs(p.x - gutter);
			float page_width = (page_rect.z - page_rect.x) * 0.5;
			page *= 1.0 - 0.42 * pow(1.0 - smoothstep(0.0, 92.0, from_gutter), 2.0);
			page *= 1.0 - 0.35 * (1.0 - smoothstep(0.0, 3.5, from_gutter));
			float t = clamp(from_gutter / page_width, 0.0, 1.0);
			page *= 0.95 + 0.07 * sin(3.14159 * clamp(t * 1.15, 0.0, 1.0));
			c = mix(c, page, clamp(0.5 - sheet_d, 0.0, 1.0));
		}

		// Brass caps over the four corners, each with a rivet.
		if (!has_corner_art) {
			vec2 q = min(p, size - p); // distance from the nearest corner along x and y
			float cap = q.x + q.y;
			if (cap < 74.0) {
				float lit = clamp(1.0 - cap / 74.0, 0.0, 1.0);
				vec3 brass = mix(brass_dark.rgb, brass_light.rgb, 0.35 + lit * 0.45 + noise(p / 3.0) * 0.15);
				brass *= 1.0 - (1.0 - smoothstep(0.0, 3.0, 74.0 - cap)) * 0.45; // its bevelled edge
				brass += vec3(0.25, 0.2, 0.12) * (1.0 - smoothstep(0.0, 2.0, abs(70.0 - cap))) ;
				float rivet = length(q - vec2(19.0, 19.0));
				brass = mix(brass, brass_light.rgb * 1.15, (1.0 - smoothstep(3.5, 5.0, rivet)) * (0.6 + 0.4 * clamp((19.0 - q.y) / 6.0 + 0.5, 0.0, 1.0)));
				brass *= 1.0 - (1.0 - smoothstep(4.5, 6.5, rivet)) * smoothstep(3.5, 4.5, rivet) * 0.5;
				c = mix(c, brass, 1.0 - smoothstep(-0.5, 0.8, cap - 74.0));
			}
		}

		float alpha = clamp(0.5 - cover_d, 0.0, 1.0);
		colour = vec4(mix(colour.rgb, c, alpha), max(colour.a, alpha));
	}

	COLOR = colour;
}
