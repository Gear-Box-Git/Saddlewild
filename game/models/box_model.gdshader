shader_type spatial;
// Colours are written as they should look, and most renderers want them linear. Godot's OpenGL renderer, which stands in on a PC without Vulkan, adds up light
// in the colours as they look instead, where the same light is brighter, so there they are only taken down a little.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
#define LINEAR(c) ((c) * 0.82)
#else
#define LINEAR(c) pow((c), vec3(2.2))
#endif
// Vertex colour, a slight tint per cube, a glow for crystal, and the white hit blink.
instance uniform float flash : hint_range(0.0, 1.0) = 0.0;
#ifdef FADED
// How much of the model to leave out, dot by dot, so that what is behind it can be seen.
instance uniform float fade : hint_range(0.0, 1.0) = 0.0;
#endif
varying vec4 rest;

void vertex() { rest = CUSTOM0; }

float cube_tint(ivec3 c) {
	uint h = uint(c.x) * 73856093u ^ uint(c.y) * 19349663u ^ uint(c.z) * 83492791u;
	h = (h ^ (h >> 13u)) * 1274126177u;
	return float((h >> 16u) & 255u) / 255.0;
}

void fragment() {
#ifdef FADED
	ivec2 dot = ivec2(FRAGCOORD.xy) & ivec2(3);
	int even = dot.x ^ dot.y;
	float order = float(((even & 1) << 3) | ((dot.y & 1) << 2) | (even & 2) | ((dot.y & 2) >> 1));
	if (!IN_SHADOW_PASS && (order + 0.5) / 16.0 < fade) discard;
#endif
	float t = cube_tint(ivec3(floor(rest.xyz / rest.w)));
	vec3 c = LINEAR(COLOR.rgb) * (0.93 + 0.14 * t);
	ALBEDO = mix(c, vec3(1.0), flash);
	EMISSION = c * (1.0 - COLOR.a) * 0.9 + vec3(flash * 0.6);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
