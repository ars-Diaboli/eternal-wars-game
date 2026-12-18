// The race spray and the rotating paddles use the same axle phase, including wind variation.
float mill_turn(vec2 origin, float seconds, bool wheel) {
	float phase = TAU * fract(dot(origin, vec2(0.151, 0.343)));
	return phase + seconds * (wheel ? -0.54 : 0.38) + 0.08 * sin(phase + seconds * 0.78);
}
