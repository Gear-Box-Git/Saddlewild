shader_type spatial;
// Vertex colour, a slight tint per cube, a glow for crystal, and the white hit blink.
instance uniform float flash : hint_range(0.0, 1.0) = 0.0;
varying vec4 rest;

void vertex() { rest = CUSTOM0; }

float cube_tint(ivec3 c) {
	uint h = uint(c.x) * 73856093u ^ uint(c.y) * 19349663u ^ uint(c.z) * 83492791u;
	h = (h ^ (h >> 13u)) * 1274126177u;
	return float((h >> 16u) & 255u) / 255.0;
}

void fragment() {
	float t = cube_tint(ivec3(floor(rest.xyz / rest.w)));
	vec3 c = pow(COLOR.rgb, vec3(2.2)) * (0.93 + 0.14 * t);
	ALBEDO = mix(c, vec3(1.0), flash);
	EMISSION = c * (1.0 - COLOR.a) * 0.9 + vec3(flash * 0.6);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
