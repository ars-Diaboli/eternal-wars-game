// One texel per world cell, never screen pixels, mask data or player state.
shader_type canvas_item;
render_mode unshaded, blend_disabled;

#include "fog_edge.gdshaderinc"

void fragment() {
	ivec2 tap = ivec2(FRAGCOORD.xy);
	if (tap.y < STAR_ROWS) {
		vec2 id = vec2(tap - STAR_ORIGIN);
		COLOR = vec4(hash12(id + 71.3), hash22(id + 3.3), hash12(id + 9.7));
	} else {
		COLOR = bank_cell(vec2(tap - BANK_ORIGIN));
	}
}
