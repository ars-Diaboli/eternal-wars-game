// The adventure map's stand-in pieces and figures (ADR-492, ADR-529): one unit mesh per shape in a batch, each instance sized by its own
// transform and coloured by its instance colour, lit as a plain material that takes its albedo from the vertex colour (sRGB) would be.
// A batch's instances are scaled unevenly (a tall thin cone, a flat wide prism), which Godot's batches turn the normals by without the
// inverse transpose: the vertex stage turns them back here, so a sloped face is lit as the same piece made at its size would be.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

void vertex() {
	// The engine turns NORMAL by the instance's basis M afterwards; M (MᵀM)⁻¹ n is M⁻ᵀ n, the normal of the scaled surface.
	mat3 basis = mat3(MODEL_MATRIX);
	mat3 square = transpose(basis) * basis;
	if (abs(determinant(square)) > 1e-12) {
		NORMAL = inverse(square) * NORMAL;
	}

	if (!OUTPUT_IS_SRGB) {
		COLOR.rgb = mix(
				pow((COLOR.rgb + vec3(0.055)) * (1.0 / (1.0 + 0.055)), vec3(2.4)),
				COLOR.rgb * (1.0 / 12.92),
				lessThan(COLOR.rgb, vec3(0.04045)));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;
	METALLIC = 0.0;
	ROUGHNESS = 1.0;
	SPECULAR = 0.5;
}
