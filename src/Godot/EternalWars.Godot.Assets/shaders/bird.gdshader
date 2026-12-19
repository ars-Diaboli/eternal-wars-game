// A bird of the adventure map's sky (ADR-489): two wings in a shallow V whose tips beat up and down, gliding between beats. The mesh is a
// strip along X (the wingspan, UV.x 0 at one tip, 1 at the other) and the body at its middle.
shader_type spatial;
render_mode cull_disabled;

uniform vec4 colour : source_color = vec4(0.12, 0.11, 0.1, 1.0);
uniform float beat = 7.0;

void vertex() {
	float span = abs(UV.x - 0.5) * 2.0; // 0 at the body, 1 at a tip
	float phase = MODEL_MATRIX[3].x * 3.1 + MODEL_MATRIX[3].z * 1.7;
	float cycle = TIME * beat + phase;
	float gliding = smoothstep(0.2, 0.6, sin(TIME * 0.7 + phase)); // now and then it glides, wings held
	float flap = mix(sin(cycle), 0.25, gliding);
	VERTEX.y += flap * span * span * 0.12 + span * 0.04;
	// A close camera can pass through the flock. Shrink the whole silhouette
	// before a single clipped wing spans an entrance, including at narrow FOV.
	float half_height = -MODELVIEW_MATRIX[3].z / max(abs(PROJECTION_MATRIX[1].y), 0.001);
	VERTEX *= smoothstep(2.4, 6.8, half_height);
}

void fragment() {
	ALBEDO = colour.rgb;
	ROUGHNESS = 1.0;
}
