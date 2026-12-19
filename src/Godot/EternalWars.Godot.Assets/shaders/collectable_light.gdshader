// The quiet backlight of an ordinary pickup. One quad spans a small volume
// above the tile. The opaque depth keeps the face of the object readable.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "map_grading.gdshaderinc"
#include "smoke_visibility.gdshaderinc"
#include "mine_cycles.gdshaderinc"

varying flat vec3 source;
varying flat float strength;
varying flat float radius;

void vertex() {
	source = MODEL_MATRIX[3].xyz;
	radius = length(MODEL_MATRIX[0].xyz);
	float phase = site_time(TIME, source.xz);
	strength = clear_air(source.xz) * (0.86 + 0.14 * sin(1.47 * phase));
	vec3 centre = (MODELVIEW_MATRIX * vec4(0.0, 0.16, 0.0, 1.0)).xyz;
	VERTEX = centre + vec3((UV - 0.5) * 1.76, 0.86) * radius;
}

void fragment() {
	float depth = textureLod(fog_depth, SCREEN_UV, 0.0).r;
	vec4 hit = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec3 world = (INV_VIEW_MATRIX * vec4(hit.xyz / max(hit.w, 0.00001), 1.0)).xyz;
	vec3 p = (world - source) / max(radius, 0.001);
	// Place a soft pool at the actual ground height and a faint haze just
	// behind the silhouette. No point lights or radial outline on the terrain.
	float ground = exp(-7.3 * dot(p.xz, p.xz)) * (1.0 - smoothstep(0.08, 0.26, abs(p.y)));
	vec3 ray = mat3(INV_VIEW_MATRIX) * normalize(VIEW);
	vec3 offset = p - vec3(0.0, 0.19, 0.0);
	float distance_to_centre = dot(-offset, ray);
	vec3 nearest = offset + ray * distance_to_centre;
	float haze = exp(-8.4 * dot(nearest, nearest)) * smoothstep(0.01, 0.25, distance_to_centre);
	float edge = 1.0 - smoothstep(0.68, 1.0, length(UV * 2.0 - 1.0));
	ALBEDO = COLOR.rgb;
	ALPHA = (0.091 * ground + 0.122 * haze) * edge * strength * clear_air(world.xz);
	ALBEDO = grade_colour(ALBEDO);
	ALPHA *= 1.0 - map_veil(ALBEDO, hit.xyz / max(0.00001, hit.w), INV_VIEW_MATRIX);
}
