instance uniform float scenery_texture_side = 1024.0;

vec4 sample_scenery_texture(sampler2D source, vec2 uv) {
	ivec2 size = textureSize(source, 0);
	float source_side = float(max(size.x, size.y));
	if (source_side <= scenery_texture_side) {
		return texture(source, uv);
	}
	// A floor, not a bias: keep the native footprint on distant surfaces, and
	// stop even a magnified texel from fetching a finer level than this batch.
	float first = ceil(log2(source_side / max(scenery_texture_side, 1.0)));
	vec2 dx = dFdx(uv);
	vec2 dy = dFdy(uv);
	if (textureQueryLod(source, uv).x < first) {
		return textureLod(source, uv, first);
	}
	return textureGrad(source, uv, dx, dy);
}
