shader_type spatial;
// Colours are written as they should look, and most renderers want them linear. Godot's OpenGL renderer, which stands in on a PC without Vulkan, adds up light
// in the colours as they look instead, where the same light is brighter, so there they are only taken down a little.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
#define LINEAR(c) ((c) * 0.82)
#else
#define LINEAR(c) pow((c), vec3(2.2))
#endif
// One material for all land. The cube kind arrives in COLOR.r; tints and patches come from each cube's whole-number position,
// so merged faces still look like single cubes and every chunk agrees with its neighbours.
// Leaves between the lens and the hero open up, as dots rather than glass, so nothing needs sorting.
uniform float hero_depth = 0.0;
uniform float under_water = -1000.0;   // the water level while the camera is below it: light plays over the sea bed
varying vec3 world_at;
varying vec3 face;
varying flat float kind_in;
varying flat float size_in;   // cubes along one side of a drawn cube: 1, 2, 4 or 8

uint mixbits(uint h) { h = (h ^ (h >> 13u)) * 1274126177u; h = (h ^ (h >> 16u)) * 2654435761u; return h ^ (h >> 15u); }
float cell(ivec3 c, uint salt) { return float(mixbits(uint(c.x) * 374761393u + uint(c.y) * 3266489917u + uint(c.z) * 668265263u + salt * 2246822519u) >> 8u) / 16777216.0; }
float patch_noise(vec2 p, uint salt) {
	vec2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f); ivec2 c = ivec2(i);
	return mix(mix(cell(ivec3(c.x, 0, c.y), salt), cell(ivec3(c.x + 1, 0, c.y), salt), f.x),
		mix(cell(ivec3(c.x, 0, c.y + 1), salt), cell(ivec3(c.x + 1, 0, c.y + 1), salt), f.x), f.y);
}
vec3 lin(vec3 c) { return LINEAR(c); }
vec3 hex(int c) { return vec3(float((c >> 16) & 255), float((c >> 8) & 255), float(c & 255)) / 255.0; }

void vertex() {
	world_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	face = NORMAL;
	kind_in = floor(COLOR.r * 255.0 + 0.5);
	size_in = exp2(floor(COLOR.g * 255.0 + 0.5));
}

void fragment() {
	int kind = int(kind_in);
	if (kind >= 14 && kind <= 16 || kind == 25) {
		float depth = -VERTEX.z; vec2 middle = (SCREEN_UV - vec2(0.5, 0.52)) * vec2(VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, 1.0);
		float open = (1.0 - smoothstep(0.30, 0.62, length(middle))) * (1.0 - smoothstep(hero_depth - 0.5, hero_depth + 1.5, depth));
		open = max(open, 1.0 - smoothstep(1.2, 2.6, depth));
		ivec2 dot_at = ivec2(FRAGCOORD.xy) & ivec2(3); float order = float((dot_at.x * 5 + dot_at.y * 11 + (dot_at.x ^ dot_at.y) * 3) & 15) / 16.0;
		if (open > 0.0 && order < open * 0.97) discard;
	}
	ivec3 cube = ivec3(floor((world_at - face * 0.05) * 2.0 / size_in)) * int(size_in);
	float gone = length(VERTEX) / size_in;
	float far = clamp((gone - 60.0) / 130.0, 0.0, 1.0);   // calm the grain before it can shimmer
	float t = cell(cube, 1u) - 0.5;
	vec3 c; float grain = 0.09;
	if (kind == 1) {
		vec2 p = vec2(cube.xz);
		float broad = patch_noise(p / 17.0, 2u) * 0.7 + patch_noise(p / 6.0, 3u) * 0.3;
		c = broad > 0.5 ? hex(0xb9cf4e) : hex(0xa0c148);
		if (face.y < 0.5) c *= 0.93;
		far = max(far, step(1.5, size_in));
		float f = cell(cube, 4u);
		if (face.y > 0.5 && f > 0.986 && far < 0.9) c = mix(f > 0.9953 ? hex(0xfdf6e6) : f > 0.9906 ? hex(0xff9a56) : hex(0x7566d6), c, far);
	}
	else if (kind == 2) c = hex(0x9c6f3f);
	else if (kind == 3) c = hex(0xe8cf98);
	else if (kind == 4) {
		// Bands of paler and darker rock, with blocks of the other shade let in.
		float band = patch_noise(vec2(float(cube.y) / 5.0, 0.5), 7u) + (cell(cube / 4, 8u) - 0.5) * 0.35;
		c = band > 0.5 ? hex(0x9ba48a) : hex(0x7e8b7c);
	}
	else if (kind == 5) {
		float broad = patch_noise(vec2(cube.xz) / 15.0, 9u) * 0.7 + patch_noise(vec2(cube.xz) / 5.0, 3u) * 0.3;
		c = broad > 0.5 ? hex(0xe0a544) : hex(0xcf8d38); if (face.y < 0.5) c *= 0.93;
	}
	else if (kind == 6) {
		float band = patch_noise(vec2(float(cube.y) / 3.0, 0.5), 10u) + (cell(cube / 3, 8u) - 0.5) * 0.2;
		if (face.y > 0.5) c = patch_noise(vec2(cube.xz) / 14.0, 11u) > 0.5 ? hex(0xdd8a48) : hex(0xd47d40);
		else c = band > 0.62 ? hex(0xe09a5c) : band > 0.36 ? hex(0xc96c36) : hex(0xb1582f);
	}
	else if (kind == 7) c = hex(0xf4f3ea);
	else if (kind == 8) c = hex(0xd9bf86);
	else if (kind == 9) { c = hex(0x62391f); grain = 0.16; }
	else if (kind == 10) c = hex(0xb98246);
	else if (kind == 11) c = hex(0xe0b04e);
	else if (kind == 12) { c = hex(0xcdbf9c); grain = 0.12; }
	else if (kind == 13) c = hex(0xd97b3f);
	else if (kind == 14) { c = cell(cube, 5u) > 0.62 ? hex(0x4aa336) : hex(0x3b8f31); grain = 0.14; }
	else if (kind == 15) { float a = cell(cube / 2, 6u); c = a > 0.62 ? hex(0xf09a2c) : a > 0.2 ? hex(0xdf7a24) : hex(0xc94f20); grain = 0.12; }
	else if (kind == 16) { c = cell(cube, 5u) > 0.6 ? hex(0x237350) : hex(0x1b6244); grain = 0.12; }
	else if (kind == 17) c = hex(0x7f9b3c);
	else if (kind == 18) c = hex(0xa8dcea);
	else if (kind == 19) c = hex(0xfdf6e6);
	else if (kind == 20) c = hex(0xff9a56);
	else if (kind == 21) c = hex(0x7566d6);
	else if (kind == 22) { c = hex(0x2f9c98); grain = 0.16; }
	else if (kind == 23) { c = hex(0xd9632b); grain = 0.16; }
	else if (kind == 24) { c = hex(0xffd35c); EMISSION = lin(c) * 0.45; }
	else if (kind == 26) { c = hex(0xf2dfb8); grain = 0.07; }
	else if (kind == 27) c = cell(cube, 5u) > 0.72 ? hex(0xf08a98) : hex(0xf6ead0);
	else if (kind == 28) { c = hex(0x7be0c8); EMISSION = lin(c) * 0.55; }
	else { c = cell(cube, 5u) > 0.5 ? hex(0x3f9f4a) : hex(0x2f8a42); grain = 0.12; }
	if (world_at.y < under_water) c *= vec3(0.72, 0.83, 0.94);
	if (world_at.y < under_water && face.y > 0.5) {
		vec2 q = vec2(cube.xz) * 0.21; float w = sin(q.x + TIME * 0.7 + sin(q.y * 1.3 + TIME * 0.5) * 1.6) * sin(q.y - TIME * 0.6 + sin(q.x * 1.1 - TIME * 0.4) * 1.6);
		c *= 1.0 + 0.2 * smoothstep(0.45, 0.0, abs(w)) * (1.0 - far);
	}
	ALBEDO = lin(c * (1.0 + t * grain * (1.0 - far)));
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
