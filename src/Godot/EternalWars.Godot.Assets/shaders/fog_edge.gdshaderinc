// ADR-729. Same lattice and hash arithmetic for the one-shot field and the
// procedural path. Cells beyond the field continue without a wrap seam.
const ivec2 STAR_ORIGIN = ivec2(256, 272);
const ivec2 BANK_ORIGIN = ivec2(192, 480);
const int STAR_ROWS = 384;

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

vec2 hash22(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.xx + p3.yz) * p3.zy);
}

vec4 bank_cell(vec2 id) {
	return vec4(hash22(id + 19.3), hash12(id + 54.2), hash12(id - 11.6));
}
