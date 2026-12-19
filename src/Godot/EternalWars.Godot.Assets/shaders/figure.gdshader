shader_type spatial;

instance uniform vec3 body_colour;
instance uniform vec3 side_colour;
instance uniform bool selected = false;

void vertex() {
	// Colours in the sketch are sRGB. Convert once per vertex before lighting.
	COLOR.rgb = mix(COLOR.rgb / 12.92, pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), COLOR.rgb));
}

void fragment() {
	int role = int(round(UV.x));
	bool rider = UV.y > 0.5;
	vec3 paint = role == 1 ? body_colour : (role == 2 ? side_colour : COLOR.rgb);
	ALBEDO = paint;
	METALLIC = role == 4 ? 0.6 : 0.0;
	ROUGHNESS = role == 4 ? 0.45 : (role == 2 && !rider ? 1.0 : 0.8);
	float light = rider ? (role == 2 ? 0.85 : (selected ? 0.38 : 0.0)) : 0.0;
	EMISSION = paint * (role == 3 ? 1.5 : light);
}
