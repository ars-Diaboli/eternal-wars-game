// The adventure map's water (ADR-478): one flat surface a level at the sea level, over its deep and shallow water and a tile round them.
//
// The ground (the bed) lies under it; how deep the water is at a pixel comes from `bed_heights`, the shown ground's height in cells
// (`bed_density` texels a tile from the map's first corner, read bilinearly), so the colour follows the bed and not the tiles:
//  - the light's path through the water (the depth over how steeply the eye looks down) is absorbed towards `deep_color`, and the water is
//    clearer (less opaque) where it is shallow, so the bed shows through near the shore and fades out in the deep;
//  - at the waterline (where the bed rises to the surface: dry ground or a cliff) the water fades out over `edge_depth` and foam gathers
//    within `foam_depth`, broken by a drifting noise and the waves' rhythm; on a gentle beach the water laps (ADR-489): the waterline creeps
//    up the sand and back, and bands of foam roll in towards it over `lap_depth`;
//  - the surface's normal is two drifting reads of `wave_normal` (the water picture's normal map), so the sun's highlight glitters; at a
//    grazing look the sky's colour is reflected more (Fresnel).
// The surface writes no depth: the fog drawn after it covers it as it covers the ground.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, specular_schlick_ggx;

// R = the shown ground's height in cells; `bed_density` texels a tile, (width × density + 1) × (height × density + 1).
uniform sampler2D bed_heights : filter_linear, repeat_disable;
uniform vec2 corner_count = vec2(2.0);
uniform float bed_density = 1.0;
uniform float tile_size = 1.0;
// The level's base in world height: a corner height of 0 is here.
uniform float floor_y = 0.0;

uniform sampler2D wave_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D surface_picture : source_color, hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 shallow_color : source_color = vec4(0.16, 0.40, 0.38, 1.0);
uniform vec4 deep_color : source_color = vec4(0.015, 0.075, 0.12, 1.0);
uniform vec4 sky_color : source_color = vec4(0.50, 0.60, 0.68, 1.0);
uniform vec4 foam_color : source_color = vec4(0.90, 0.94, 0.93, 1.0);
// How quickly light is absorbed, per cell of path through the water.
uniform float murk : hint_range(0.1, 8.0) = 2.6;
// How opaque the water is where it is shallowest and where it is deepest.
uniform float clear_alpha : hint_range(0.0, 1.0) = 0.35;
uniform float deep_alpha : hint_range(0.0, 1.0) = 0.94;
// Over how much depth (cells) the water fades in at the waterline, and within how much foam gathers.
uniform float edge_depth : hint_range(0.0, 0.2) = 0.02;
uniform float foam_depth : hint_range(0.0, 0.5) = 0.14;
uniform float foam_amount : hint_range(0.0, 1.0) = 0.75;
// The waves: how many repeats of the normal map a tile, how fast they drift (tiles a second), how strongly they bend the light.
uniform float wave_scale = 0.3;
uniform vec2 wave_drift = vec2(0.035, 0.022);
uniform float wave_strength : hint_range(0.0, 2.0) = 0.45;
// How much of the water picture's own colour shows on the surface.
uniform float picture_share : hint_range(0.0, 1.0) = 0.25;
// The lapping (ADR-489): over how much depth (cells) the bands of foam roll in, and how strong they are.
uniform float lap_depth : hint_range(0.0, 1.0) = 0.3;
uniform float lap_amount : hint_range(0.0, 1.0) = 0.55;

varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float hash12(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x), mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x), u.y);
}

// Cloud shadows (ADR-488): a slow drifting noise of soft patches darkening the ground; `cloud_shadow` (a global the atmosphere sets, 0 with
// the atmosphere off) is how dark the darkest patch is.
global uniform float cloud_shadow;

float cloud_hash(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float cloud_value(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(cloud_hash(i), cloud_hash(i + vec2(1.0, 0.0)), u.x), mix(cloud_hash(i + vec2(0.0, 1.0)), cloud_hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

// 0 in the sun, 1 under the thickest cloud, at a point of the ground (in tiles).
float clouds_at(vec2 xz) {
	vec2 p = xz * 0.045 + TIME * vec2(0.011, 0.004);
	float n = cloud_value(p) * 0.55 + cloud_value(p * 2.1 + 3.7) * 0.3 + cloud_value(p * 4.3 + 9.1) * 0.15;
	return smoothstep(0.48, 0.72, n);
}

// The bed's height in cells at a world point: texel (i, j) is at world ((i / density - 0.5), (j / density - 0.5)) tiles, its centre at i + 0.5.
float bed_at(vec2 xz) {
	vec2 corner = (xz / tile_size + 0.5) * bed_density;
	return texture(bed_heights, (corner + 0.5) / corner_count).r;
}

void fragment() {
	float surface = (world.y - floor_y) / tile_size;
	float depth = max(surface - bed_at(world.xz), 0.0);
	vec3 eye = normalize(CAMERA_POSITION_WORLD - world);

	// The light's path down to the bed and back up, about: the depth over how steeply the eye looks down.
	float path = depth / max(eye.y, 0.25);
	float absorbed = 1.0 - exp(-path * murk);
	vec3 color = mix(shallow_color.rgb, deep_color.rgb, absorbed);
	vec2 at = world.xz / tile_size;
	vec3 picture = texture(surface_picture, at * wave_scale * 0.5 + TIME * wave_drift * 0.5).rgb;
	color = mix(color, color * picture * 2.0, picture_share);

	// Waves: two reads of the normal map drifting apart.
	vec3 n1 = texture(wave_normal, at * wave_scale + TIME * wave_drift).rgb;
	vec3 n2 = texture(wave_normal, at * wave_scale * 1.73 - TIME * wave_drift.yx * 1.31 + vec2(0.37, 0.11)).rgb;
	vec2 bend = ((n1.xy + n2.xy) - 1.0) * wave_strength;
	vec3 normal_world = normalize(vec3(bend.x, 1.0, -bend.y));
	NORMAL = normalize((VIEW_MATRIX * vec4(normal_world, 0.0)).xyz);

	// The sky reflected more at a grazing look (Schlick's Fresnel).
	float fresnel = pow(1.0 - clamp(dot(normal_world, eye), 0.0, 1.0), 5.0);
	color = mix(color, sky_color.rgb, fresnel * 0.35);

	// Foam along the waterline, broken by a drifting noise and pulsing with the waves.
	float near_shore = 1.0 - smoothstep(0.0, foam_depth, depth);
	float broken = value_noise(at * 5.0 + TIME * wave_drift * 6.0) * 0.6 + value_noise(at * 11.0 - TIME * 0.21) * 0.4;
	float pulse = 0.5 + 0.5 * sin(TIME * 1.3 - depth * 45.0 + broken * 3.0);
	float foam = near_shore * smoothstep(0.45, 0.8, broken * 0.7 + pulse * 0.45) * foam_amount;

	// Lapping: bands of foam rolling in towards the waterline over the shallows; a steep (cliff) shore has no shallows to roll over.
	float shallows = 1.0 - smoothstep(foam_depth * 0.5, lap_depth, depth);
	float band = smoothstep(0.82, 0.98, sin(depth * 38.0 + TIME * 1.7 + broken * 2.5));
	foam = max(foam, band * shallows * lap_amount * (0.6 + 0.4 * broken));

	if (cloud_shadow > 0.0) {
		color *= 1.0 - cloud_shadow * 0.8 * clouds_at(at);
	}

	ALBEDO = mix(color, foam_color.rgb, foam);
	float alpha = mix(clear_alpha, deep_alpha, absorbed);
	alpha = mix(alpha, 1.0, fresnel * 0.4);
	alpha = max(alpha, foam);
	// The waterline creeps up the sand and back with the swell (a wider edge where the water is shallow longer).
	float swash = edge_depth * (1.0 + 1.6 * (0.5 + 0.5 * sin(TIME * 0.9 + broken * 2.0)));
	ALPHA = alpha * smoothstep(0.0, swash, depth);
	ROUGHNESS = mix(0.06, 0.6, foam);
	SPECULAR = 0.5;
	METALLIC = 0.0;
}
