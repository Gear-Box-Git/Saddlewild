shader_type sky;
// Colours come from SkyView, which mixes them for the hour and the weather.
uniform vec3 top : source_color = vec3(0.169, 0.608, 0.847);
uniform vec3 middle : source_color = vec3(0.66, 0.80, 0.86);
uniform vec3 horizon : source_color = vec3(1.0, 0.914, 0.753);
uniform float stars = 0.0;
uniform float disc = 1.0;       // how clearly the sun or moon shows
uniform bool moon = false;
uint mixbits(uint h) { h = (h ^ (h >> 13u)) * 1274126177u; h = (h ^ (h >> 16u)) * 2654435761u; return h ^ (h >> 15u); }
float cell(ivec3 c) { return float(mixbits(uint(c.x) * 374761393u + uint(c.y) * 3266489917u + uint(c.z) * 668265263u) >> 8u) / 16777216.0; }
void sky() {
	float h = clamp(EYEDIR.y, 0.0, 1.0);
	vec3 c = mix(horizon, middle, smoothstep(0.0, 0.24, h));
	c = mix(c, top, smoothstep(0.16, 0.8, h));
	if (stars > 0.0 && EYEDIR.y > 0.0) {
		// Square stars on the faces of a cube around the world.
		vec3 a = abs(EYEDIR); int side = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
		vec2 p = (side == 0 ? EYEDIR.yz / a.x : side == 1 ? EYEDIR.xz / a.y : EYEDIR.xy / a.z) * 44.0;
		ivec3 at = ivec3(ivec2(floor(p)), side * 2 + int(EYEDIR[side] > 0.0)); float pick = cell(at); vec2 in_cell = abs(fract(p) - 0.5);
		if (pick > 0.965) { float size = 0.05 + 0.09 * cell(at + 91); c += vec3(0.95, 0.93, 0.85) * step(max(in_cell.x, in_cell.y), size) * stars * smoothstep(0.02, 0.2, h) * (0.35 + 0.65 * cell(at + 17)); }
	}
	if (LIGHT0_ENABLED && disc > 0.0) {
		float s = max(0.0, dot(EYEDIR, LIGHT0_DIRECTION));
		if (moon) {
			// A square moon with a few darker cubes.
			vec3 x = normalize(cross(vec3(0.0, 1.0, 0.0), LIGHT0_DIRECTION)), y = cross(LIGHT0_DIRECTION, x); vec2 q = vec2(dot(EYEDIR, x), dot(EYEDIR, y)) / 0.036;
			c += vec3(0.45, 0.5, 0.8) * pow(s, 40.0) * 0.12 * disc;
			if (s > 0.9 && max(abs(q.x), abs(q.y)) < 1.0) c = mix(c, vec3(0.93, 0.92, 0.8) * (cell(ivec3(ivec2(floor(q * 3.0)), 5)) > 0.72 ? 0.8 : 1.0), disc);
		} else c += vec3(1.0, 0.85, 0.6) * (pow(s, 24.0) * 0.18 + smoothstep(0.9988, 0.9993, s) * 0.8) * disc;
	}
	// Where the camera backs into a hedge or a wall there is no ground drawn under it: that gap is dark earth, not bright sky.
	c = mix(c, vec3(0.055, 0.04, 0.03) * clamp(dot(horizon, vec3(0.4)), 0.15, 1.0), smoothstep(0.16, 0.26, -EYEDIR.y));
	COLOR = c;
}
