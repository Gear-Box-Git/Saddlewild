shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;
// Colours are written as they should look, and most renderers want them linear. Godot's OpenGL renderer, which stands in on a PC without Vulkan, adds up light
// in the colours as they look instead, so there they stay as they are.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
#define LINEAR(c) (c)
#else
#define LINEAR(c) pow((c), vec3(2.2))
#endif
// Fixed shading by face, so clouds stay soft white all round, as thick cloud does, and never go flat.
uniform vec3 tint = vec3(1.0);          // the hour and the weather, from SkyView
uniform vec3 haze : source_color = vec3(0.93, 0.93, 0.87);
uniform float veil = 0.0;               // how far mist or dust hides them
varying vec3 face;
void vertex() { face = normalize(mat3(MODEL_MATRIX) * NORMAL); }
void fragment() {
	vec3 sun = normalize(vec3(-0.64, 0.59, 0.50));
	float lit = clamp(dot(face, sun) * 0.5 + 0.5, 0.0, 1.0);
	vec3 c = mix(vec3(0.735, 0.815, 0.865), vec3(0.965, 0.975, 0.96), smoothstep(0.12, 0.72, lit));
	if (face.y > 0.5) c = vec3(0.985, 0.985, 0.965);
	ALBEDO = mix(LINEAR(c * tint), haze, max(smoothstep(500.0, 2000.0, length(VERTEX)) * 0.7, veil));
}
