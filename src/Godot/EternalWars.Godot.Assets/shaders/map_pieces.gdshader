// The adventure map's stand-in pieces and figures (ADR-492, ADR-529): one unit mesh per shape in a batch, each instance sized by its own
// transform and coloured by its instance colour, lit as a plain material that takes its albedo from the vertex colour (sRGB) would be.
// A batch's instances are scaled unevenly (a tall thin cone, a flat wide prism), which Godot's batches turn the normals by without the
// inverse transpose: the vertex stage turns them back here, so a sloped face is lit as the same piece made at its size would be.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform bool snow_covered = false;
#include "regional_finish.gdshaderinc"
varying vec4 snow_position;

void vertex() {
	if (snow_covered || region_finish != 0) {
		snow_position = vec4((MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, VERTEX.y);
	}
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
	if (snow_covered) {
		// Cap battlements and break the snow line across steep roofs. Keep the faction colour underneath.
		float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
		vec3 p = snow_position.xyz * 19.0;
		float drift = sin(p.x + sin(p.z)) * cos(p.z + p.y) + 0.45 * sin(2.7 * p.y + p.x);
		float line = 0.45 - up + 0.065 * drift;
		float cap = smoothstep(line - 0.035, line + 0.035, snow_position.w);
		float cover = smoothstep(0.10, 0.35, up) * cap;
		ALBEDO = mix(ALBEDO, vec3(0.69, 0.79, 0.91), cover * (0.82 + 0.035 * drift));
	}
	METALLIC = 0.0;
	ROUGHNESS = 1.0;
	if (region_finish != 0) {
		float matte = 1.0;
		ALBEDO = weathered(COLOR.rgb, snow_position.xyz, snow_position.w + 0.5, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, matte);
		ROUGHNESS = matte;
	}
	SPECULAR = 0.5;
}
