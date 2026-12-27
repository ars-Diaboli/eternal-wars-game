// Output-resolution point sources after temporal resolve and map sharpening, below the HUD.
shader_type canvas_item;
render_mode unshaded, blend_add;

uniform sampler2D fog_mask : filter_linear, repeat_disable;
uniform sampler2D fog_reach : filter_nearest, repeat_disable;
uniform sampler2D edge_field : filter_nearest, repeat_disable;
uniform bool use_edge_cache = false;
uniform vec2 mask_size;
uniform float ground_y;
uniform bool framed;
uniform mat4 camera_world;
uniform vec2 half_extent;

#include "fog_stars.gdshaderinc"

// The spatial pass still hides geometry using its real depth. Project only
// the additive lights onto the mask at sea level, clear of the cliff lip.
float coverage(vec2 xz, float time) {
	vec2 last = mask_size - 3.0;
	vec2 nearest = clamp(xz, vec2(0.0), last);
	int reach = int(round(texture(fog_reach, (nearest + 1.5) / mask_size).r * 3.0));
	if (reach == 1) {
		return 1.0;
	}
	float hidden = reach == 3 ? drifting_mask(xz, time).r : 0.0;
	float outside = length(max(abs(xz - nearest) - 0.5, vec2(0.0)));
	float beyond = framed ? smoothstep(2.4, 3.0, outside) : smoothstep(2.5, 6.0, outside);
	return max(beyond, smoothstep(0.6, 1.0, hidden) * smoothstep(0.1, 0.85, hidden));
}

void fragment() {
	vec3 origin = camera_world[3].xyz;
	vec2 plane = (SCREEN_UV * 2.0 - 1.0) * vec2(1.0, -1.0) * half_extent;
	vec3 dir = normalize(mat3(camera_world) * vec3(plane, -1.0));
	float amount = coverage(on_plane(origin, dir, ground_y), TIME);
	if (amount <= 0.0) {
		discard;
	}
	vec3 light = starfield(origin, dir, TIME, SCREEN_UV, 1.0 / SCREEN_PIXEL_SIZE) * amount;
	// The canvas blends in display space, while the spatial stars are linear.
	vec3 srgb = mix(12.92 * light, 1.055 * pow(light, vec3(1.0 / 2.4)) - 0.055, step(vec3(0.0031308), light));
	COLOR = vec4(srgb, 1.0);
}
