#ifndef MODEL_FILTER
#define MODEL_FILTER filter_linear_mipmap_anisotropic
#endif
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, MODEL_FILTER, repeat_enable, hint_default_white;
instance uniform float scenery_texture_side = 1024.0;
uniform bool use_vertex_colour = false;
uniform float roughness = 0.9;
uniform float metallic = 0.0;
uniform float alpha_scissor = 0.0; // 0: opaque
uniform vec3 uv_scale = vec3(1.0, 1.0, 1.0);
uniform vec3 uv_offset = vec3(0.0);
// The plain material's normal map and roughness map, when it has them (the nature models', ADR-554); a leaf lets some light through.
uniform bool use_normal_map = false;
uniform sampler2D normal_texture : hint_normal, MODEL_FILTER, repeat_enable;
uniform float normal_scale = 1.0;
uniform bool use_roughness_texture = false;
uniform sampler2D roughness_texture : hint_default_white, MODEL_FILTER, repeat_enable;
uniform vec4 roughness_channel = vec4(0.0, 1.0, 0.0, 0.0);
uniform float backlight = 0.0;
uniform bool cull_backfaces = false;
uniform bool cull_frontfaces = false;

// The height in the mesh where the sway starts and how tall the piece is, in the mesh's own units; how far its top moves, in its heights.
uniform float sway_base = 0.0;
uniform float sway_height = 1.0;
uniform float sway = 0.05;

uniform bool snow_covered = false;
#include "regional_finish.gdshaderinc"
instance uniform bool winter_batch = false;
varying vec3 snow_position;
varying float exposure;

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

#ifdef TREE_SIGHT
global uniform vec4 hero_sight;
uniform bool tree_canopy = false;
varying flat vec3 rider_view;
#endif

void fragment() {
	if ((cull_backfaces && !FRONT_FACING) || (cull_frontfaces && FRONT_FACING)) {
		discard;
	}
#ifdef TREE_SIGHT
	// Project only foreground fragments back to the rider's depth. Feather the
	// opening in world units so it shrinks with the hero at overview zoom.
	if (rider_view.z < -0.1 && VERTEX.z > rider_view.z) {
		vec2 gap = VERTEX.xy * (rider_view.z / VERTEX.z) - rider_view.xy;
		gap.y *= 0.78;
		float fade = 1.0 - smoothstep(0.33, 0.63, length(gap));
		float grain = fract(52.982 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711, 0.00584))));
		if (grain < fade * 0.97) {
			discard;
		}
	}
#endif
	float metallic_weight = 1.0;
	vec4 colour = albedo * sample_scenery_texture(albedo_texture, UV);
	if (use_vertex_colour) {
		colour *= COLOR;
	}
	if (alpha_scissor > 0.0 && colour.a < alpha_scissor) {
		discard;
	}
	if (snow_covered || winter_batch) {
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
	ROUGHNESS = use_roughness_texture ? roughness * dot(sample_scenery_texture(roughness_texture, UV), roughness_channel) : roughness;
	METALLIC = metallic * metallic_weight;
	if (region_finish != 0 && alpha_scissor == 0.0 && metallic < 0.75) {
		float matte = ROUGHNESS;
		ALBEDO = weathered(colour.rgb, snow_position, exposure, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, matte);
		ROUGHNESS = matte;
	}
	if (use_normal_map) {
		NORMAL_MAP = sample_scenery_texture(normal_texture, UV).rgb;
		NORMAL_MAP_DEPTH = normal_scale;
	}
	if (backlight > 0.0) {
		BACKLIGHT = colour.rgb * backlight;
	}
}
