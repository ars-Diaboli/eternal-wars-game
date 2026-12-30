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
#include "ground_deposit.gdshaderinc"
instance uniform bool winter_batch = false;
instance uniform bool scenery_batch = false;
instance uniform bool site_batch = false;
// Maximum furrow displacement in metres (-1 excludes foundations), then waterline.
instance uniform vec2 scenery_contact = vec2(-1.0, 0.0);
// Cover on the level battle plane has its own deposits and floor height.
instance uniform vec4 battle_contact = vec4(0.0);
instance uniform float battle_floor = 0.0;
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

// Green distinguishes mixed sight on known ground from a frontier.
// Foundations keep the original Clear (0) or Veiled (2) behaviour.
bool explored_contact(vec2 point) {
	vec2 uv = (point + 1.5) / vec2(textureSize(map_contact_reach, 0));
	vec2 mask = textureLod(map_contact_reach, uv, 0.0).rg;
	if (scenery_contact.x >= 0.0) {
		return mask.g > 0.5;
	}
	int reach = int(round(mask.r * 3.0));
	return reach == 0 || reach == 2;
}

vec2 contact_page(vec2 point) {
	// Clamp within a page so overhanging roots cannot sample the other map edge.
	vec2 half_texel = 0.5 * map_contact_uv;
	vec2 uv = clamp((point * 2.0 + 1.5) * map_contact_uv, half_texel, vec2(1.0) - half_texel);
	return uv * vec2(0.5, 1.0);
}

// Keep the coarse bed fit at fog boundaries and when the terrain layer is hidden.
// The stems are rooted at local Y = 0. Fit before applying the wind.
vec3 fit_furrow(vec3 vertex, mat4 model) {
	float limit = scenery_contact.x;
	if (limit > 0.0 && map_contact_uv.x > 0.0) {
		vec3 foot = (model * vec4(vertex.x, 0.0, vertex.z, 1.0)).xyz;
		if (explored_contact(foot.xz)) {
			float floor_y = textureLod(map_contact, contact_page(foot.xz), 0.0).a;
			vertex.y += clamp(floor_y - foot.y - 0.012, -limit, limit) / max(model[1].y, 0.001);
		}
	}
	return vertex;
}

void fragment() {
#ifdef SCENERY_BACKFACE_TEST
	// Native back-face culling changes open silhouettes in the sun's depth pass.
	if (!FRONT_FACING) {
		discard;
	}
#endif
#ifndef OPAQUE_SCENERY
	if ((cull_backfaces && !FRONT_FACING) || (cull_frontfaces && FRONT_FACING)) {
		discard;
	}
#endif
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
	float snow_retention = 1.0;
	vec4 colour = albedo * sample_foliage_albedo(UV);
	if (use_vertex_colour) {
		colour *= COLOR;
	}
#ifndef OPAQUE_SCENERY
	if (alpha_scissor > 0.0 && colour.a < alpha_scissor) {
		discard;
	}
#endif
	ROUGHNESS = use_roughness_texture ? roughness * dot(texture(roughness_texture, UV), roughness_channel) : roughness;
#ifdef OBJECT_ACCENTS
	vec3 accent_light = vec3(0.0);
	if (object_accent != 0) {
		snow_retention = apply_object_accent(COLOR.rgb, colour.rgb, accent_light, ROUGHNESS);
	}
#endif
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
			cover = settle * depth * (0.76 + 0.18 * drift) * snow_retention;
			metallic_weight = 1.0 - cover;
		}
		colour.rgb = mix(colour.rgb, vec3(0.69, 0.79, 0.91), cover * 0.86);
	}
	ALBEDO = colour.rgb;
#ifdef MODEL_EMISSION
	EMISSION = detail_emission;
	if (emission_energy > 0.0) {
		vec3 paint = texture(emission_texture, UV).rgb;
		EMISSION = multiply_emission ? detail_emission * paint : detail_emission + emission_energy * paint;
	}
#endif
#ifdef OBJECT_ACCENTS
	EMISSION += accent_light * metallic_weight;
#endif
	METALLIC = metallic * metallic_weight;
	if (region_finish != 0 && alpha_scissor == 0.0 && metallic < 0.75) {
		float matte = ROUGHNESS;
		ALBEDO = weathered(colour.rgb, snow_position, exposure, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, matte);
		ROUGHNESS = matte;
	}
	// Match the drawn relief, including slopes and cut beds, at the actual fragment.
	// The first texel centre sits at the map corner (-0.5, -0.5), two intervals per tile.
	if (battle_floor > 0.0 && alpha_scissor == 0.0 && metallic < 0.75) {
		vec3 point = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		float gap = abs(point.y - battle_floor);
		float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
		float grain = deposit_pattern(point.xz + vec2(0.39, -0.65) * gap);
		float damp = ground_deposit(ALBEDO, battle_contact, grain, up, gap, 1.0);
		ROUGHNESS = mix(ROUGHNESS, min(ROUGHNESS, 0.36), damp);
	} else if ((scenery_batch || site_batch) && alpha_scissor == 0.0 && map_contact_uv.x > 0.0) {
		vec3 point = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
		if (explored_contact(point.xz)) {
			vec2 uv = contact_page(point.xz);
			vec4 soil = textureLod(map_contact, uv, 0.0);
			float gap = abs(point.y - soil.a);
			float contact = 1.0 - smoothstep(0.0, 0.14, gap);
			ALBEDO = mix(ALBEDO, ALBEDO * 0.76 + soil.rgb * 0.13, contact);
			// A stilt meets the water surface long before reaching the lake bed.
			gap = abs(point.y - max(soil.a, scenery_contact.y));
			if (site_batch && gap < 0.61 && metallic < 0.55) {
				vec4 amounts = textureLod(map_contact, uv + vec2(0.5, 0.0), 0.0);
				amounts.w *= snow_retention;
				float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
				site_deposit(ALBEDO, ROUGHNESS, soil.rgb, amounts, site_pattern(point.xz, gap), up, gap, metallic);
			} else if (!site_batch && scenery_contact.x >= 0.0 && gap < 0.35 && metallic < 0.75) {
				vec4 amounts = textureLod(map_contact, uv + vec2(0.5, 0.0), 0.0);
				float grain = deposit_pattern(point.xz + vec2(0.39, -0.65) * gap);
				float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
				float damp = ground_deposit(ALBEDO, amounts, grain, up, gap, scenery_contact.x > 0.0 ? 0.28 : 1.0);
				ROUGHNESS = mix(ROUGHNESS, min(ROUGHNESS, 0.36), damp);
			}
		}
	}
	if (use_normal_map) {
		NORMAL_MAP = texture(normal_texture, UV).rgb;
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
