// Working hamlet mills. The same UV2 data travels with the full and light meshes.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;

#include "meadow_wind.gdshaderinc"

#include "foliage_surface.gdshaderinc"

uniform int mill = 0;

mat2 turn(float a) {
	float c = cos(a);
	float s = sin(a);
	return mat2(vec2(c, s), vec2(-s, c));
}

void vertex() {
	float h = clamp((VERTEX.y - sway_base) / max(sway_height, 0.001), 0.0, 1.0);
	// Sample before bending so the snow stays attached to the branches.
	if (snow_covered || region_finish != 0) {
		snow_position = VERTEX / max(sway_height, 0.001);
		exposure = h;
	}
	vec3 place = MODEL_MATRIX[3].xyz;
	float phase = place.x * 0.73 + place.z * 0.91;
	// UV2 stores the axle in the rotation plane. Fixed timber carries (0, 0).
	vec2 hub = UV2;
	// Import compression perturbs zero by up to 0.0001. Both axle vectors have length above two.
	if (dot(hub, hub) > 0.25) {
		if (mill == 1) {
			float angle = wind_strength > 0.001 ? -TIME * 0.60 + 0.15 * sin(TIME * 0.73 + phase) : 0.0;
			mat2 rotation = turn(angle + phase);
			// Keep the tips above ground when the sails stand vertically.
			VERTEX.xy = hub + rotation * ((VERTEX.xy - hub) * 0.76);
			NORMAL.xy = rotation * NORMAL.xy;
			TANGENT.xy = rotation * TANGENT.xy;
			BINORMAL.xy = rotation * BINORMAL.xy;
		} else {
			mat2 rotation = turn(-TIME * 0.48 + phase);
			VERTEX.yz = hub + rotation * (VERTEX.yz - hub);
			NORMAL.yz = rotation * NORMAL.yz;
			TANGENT.yz = rotation * TANGENT.yz;
			BINORMAL.yz = rotation * BINORMAL.yz;
		}
	}
	UV = UV * uv_scale.xy + uv_offset.xy;
}
