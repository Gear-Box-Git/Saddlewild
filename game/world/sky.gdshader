shader_type sky;
uniform vec3 top : source_color = vec3(0.169, 0.608, 0.847);
uniform vec3 middle : source_color = vec3(0.66, 0.80, 0.86);
uniform vec3 horizon : source_color = vec3(1.0, 0.914, 0.753);
void sky() {
	float h = clamp(EYEDIR.y, 0.0, 1.0);
	vec3 c = mix(horizon, middle, smoothstep(0.0, 0.24, h));
	c = mix(c, top, smoothstep(0.16, 0.8, h));
	if (LIGHT0_ENABLED) { float s = max(0.0, dot(EYEDIR, LIGHT0_DIRECTION)); c += vec3(1.0, 0.85, 0.6) * (pow(s, 24.0) * 0.18 + smoothstep(0.9988, 0.9993, s) * 0.8); }
	COLOR = c;
}
