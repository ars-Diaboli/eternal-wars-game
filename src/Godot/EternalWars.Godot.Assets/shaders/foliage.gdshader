// Trees, bushes and ground clutter that bend in the wind (ADR-489): the plain material of a model (its colour, texture, vertex colours,
// roughness, metalness and alpha cut-out) with its top swaying. The sway grows with the square of the height in the model, each piece in its
// own phase (from where it stands), in slow gusts; `wind_strength` (a global the atmosphere sets, 0 with the atmosphere off) scales it.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

global uniform float wind_strength;

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform bool use_vertex_colour = false;
uniform float roughness = 0.9;
uniform float metallic = 0.0;
uniform float alpha_scissor = 0.0; // 0: opaque
uniform vec3 uv_scale = vec3(1.0, 1.0, 1.0);
uniform vec3 uv_offset = vec3(0.0);
// The plain material's normal map and roughness map, when it has them (the nature models', ADR-554); a leaf lets some light through.
uniform bool use_normal_map = false;
uniform sampler2D normal_texture : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float normal_scale = 1.0;
uniform bool use_roughness_texture = false;
uniform sampler2D roughness_texture : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 roughness_channel = vec4(0.0, 1.0, 0.0, 0.0);
uniform float backlight = 0.0;

// The height in the mesh where the sway starts and how tall the piece is, in the mesh's own units; how far its top moves, in its heights.
uniform float sway_base = 0.0;
uniform float sway_height = 1.0;
uniform float sway = 0.05;

uniform bool snow_covered = false;
varying vec3 snow_position;
varying float exposure;

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	// Sample before bending so the snow stays attached to the branches.
	if (snow_covered) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	vec3 place = MODEL_MATRIX[3].xyz;
	float phase = place.x * 0.73 + place.z * 0.91;
	float gust = 0.55 + 0.45 * sin(TIME * 0.31 + place.x * 0.05 + place.z * 0.03);
	float bend = (sin(TIME * 1.7 + phase) * 0.7 + sin(TIME * 2.9 + phase * 1.31) * 0.3) * gust;
	vec3 world_offset = normalize(vec3(1.0, 0.0, 0.45)) * bend * sway * h * h * wind_strength;
	mat3 basis = mat3(MODEL_MATRIX);
	float scale = max(length(basis[1]), 0.0001);
	VERTEX += inverse(basis) * (world_offset * sway_height * scale);
	UV = UV * uv_scale.xy + uv_offset.xy;
}

void fragment() {
	float metallic_weight = 1.0;
	vec4 colour = albedo * texture(albedo_texture, UV);
	if (use_vertex_colour) {
		colour *= COLOR;
	}
	if (alpha_scissor > 0.0 && colour.a < alpha_scissor) {
		discard;
	}
	if (snow_covered) {
		vec3 p = snow_position * 37.0;
		float drift = sin(p.x + sin(p.z)) * cos(p.z + p.y) + 0.45 * sin(2.7 * p.y + p.x);
		float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
		// Two-sided leaf cards catch snow on either face. Leave vertical bark and sheltered bases dark.
		float slope = alpha_scissor > 0.0 ? abs(up) : up;
		float cover = smoothstep(0.42, 0.88, slope + 0.34 * drift + 0.24 * exposure) * smoothstep(0.02, 0.36, exposure);
		if (sway == 0.0) {
			// Static structures catch a continuous cap on roofs, thinning toward the foundation.
			float settle = smoothstep(0.32, 0.92, up + 0.29 * drift);
			float depth = smoothstep(0.04, 0.78, exposure);
			cover = settle * depth * (0.76 + 0.18 * drift);
			metallic_weight = 1.0 - cover;
		}
		colour.rgb = mix(colour.rgb, vec3(0.69, 0.79, 0.91), cover * 0.86);
	}
	ALBEDO = colour.rgb;
	ROUGHNESS = use_roughness_texture ? roughness * dot(texture(roughness_texture, UV), roughness_channel) : roughness;
	METALLIC = metallic * metallic_weight;
	if (use_normal_map) {
		NORMAL_MAP = texture(normal_texture, UV).rgb;
		NORMAL_MAP_DEPTH = normal_scale;
	}
	if (backlight > 0.0) {
		BACKLIGHT = colour.rgb * backlight;
	}
}
