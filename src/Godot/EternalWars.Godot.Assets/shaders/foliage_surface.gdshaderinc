#include "foliage_cutout.gdshaderinc"
#include "foliage_motion.gdshaderinc"
#include "map_irradiance.gdshaderinc"

uniform float roughness = 0.9;
uniform float metallic = 0.0;
#ifdef MODEL_EMISSION
uniform vec3 detail_emission = vec3(0.0);
uniform sampler2D emission_texture : source_color, MODEL_FILTER, repeat_enable;
uniform float emission_energy = 0.0;
uniform bool multiply_emission = false;
#endif
// The plain material's normal map and roughness map, when it has them (the nature models', ADR-554); a leaf lets some light through.
uniform bool use_normal_map = false;
uniform sampler2D normal_texture : hint_normal, MODEL_FILTER, repeat_enable;
uniform float normal_scale = 1.0;
uniform bool use_roughness_texture = false;
uniform sampler2D roughness_texture : hint_default_white, MODEL_FILTER, repeat_enable;
uniform vec4 roughness_channel = vec4(0.0, 1.0, 0.0, 0.0);
uniform float backlight = 0.0;

uniform bool snow_covered = false;
#include "regional_finish.gdshaderinc"
instance uniform bool winter_batch = false;
instance uniform bool scenery_batch = false;
global uniform sampler2D map_contact : filter_linear, repeat_disable;
global uniform sampler2D map_contact_reach : filter_nearest, repeat_disable;
global uniform vec2 map_contact_uv;
varying vec3 snow_position;
varying float exposure;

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
	vec4 colour = albedo * sample_foliage_albedo(UV);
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
#ifdef MODEL_EMISSION
	EMISSION = detail_emission;
	if (emission_energy > 0.0) {
		vec3 paint = sample_scenery_texture(emission_texture, UV).rgb;
		EMISSION = multiply_emission ? detail_emission * paint : detail_emission + emission_energy * paint;
	}
#endif
	ROUGHNESS = use_roughness_texture ? roughness * dot(sample_scenery_texture(roughness_texture, UV), roughness_channel) : roughness;
	METALLIC = metallic * metallic_weight;
	if (region_finish != 0 && alpha_scissor == 0.0 && metallic < 0.75) {
		float matte = ROUGHNESS;
		ALBEDO = weathered(colour.rgb, snow_position, exposure, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, matte);
		ROUGHNESS = matte;
	}
	// Match the drawn relief, including slopes and cut beds, at the actual fragment.
	// The first texel centre sits at the map corner (-0.5, -0.5), two intervals per tile.
	if (scenery_batch && alpha_scissor == 0.0 && map_contact_uv.x > 0.0) {
		vec3 point = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		// FogReach covers all four contributors, even during a reveal.
		// Only Clear (0) and Veiled (2) guarantee explored neighbours.
		vec2 reach_uv = (point.xz + 1.5) / vec2(textureSize(map_contact_reach, 0));
		int reach = int(round(textureLod(map_contact_reach, reach_uv, 0.0).r * 3.0));
		if (reach == 0 || reach == 2) {
			vec4 soil = textureLod(map_contact, (point.xz * 2.0 + 1.5) * map_contact_uv, 0.0);
			float contact = 1.0 - smoothstep(0.0, 0.14, abs(point.y - soil.a));
			ALBEDO = mix(ALBEDO, ALBEDO * 0.76 + soil.rgb * 0.13, contact);
		}
	}
	if (use_normal_map) {
		NORMAL_MAP = sample_scenery_texture(normal_texture, UV).rgb;
		NORMAL_MAP_DEPTH = normal_scale;
	}
	if (backlight > 0.0) {
		BACKLIGHT = colour.rgb * backlight;
	}
	if (scenery_batch && map_bounce.w > 0.0) {
		vec3 world = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
		AO = 1.0;
		AO_LIGHT_AFFECT = 0.0;
		apply_map_irradiance(world.xz, up, ALBEDO * (1.0 - METALLIC), EMISSION, AO, AO_LIGHT_AFFECT);
	}
}
