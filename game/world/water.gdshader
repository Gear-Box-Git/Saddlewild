shader_type spatial;
render_mode shadows_disabled;
uniform sampler2D depth_image : hint_depth_texture, filter_nearest;
varying vec3 world_at;
float hash(vec2 p) { uvec2 q = uvec2(ivec2(p)); uint h = q.x * 374761393u + q.y * 668265263u; h = (h ^ (h >> 13u)) * 1274126177u; h = (h ^ (h >> 16u)) * 2654435761u; return float((h ^ (h >> 15u)) >> 8u) / 16777216.0; }
void vertex() { world_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float d = texture(depth_image, SCREEN_UV).r;
	// The sheet runs under the land too. Close by, water with no lake bed behind it is a hole under a wall the camera stands in, not a lake.
	if (d <= 0.0 && length(VERTEX) < 150.0) discard;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	float ndc = d * 2.0 - 1.0;       // OpenGL, the fallback on older machines, counts depth from -1
#else
	float ndc = d;
#endif
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, ndc, 1.0);
	float depth = clamp((VERTEX.z - v.z / v.w) / 4.0, 0.0, 1.0);
	// White flecks: thin dashes that appear, drift and fade.
	vec2 p = vec2(world_at.x + TIME * 0.35, world_at.z) / vec2(1.1, 0.16);
	float beat = fract(hash(floor(p) + 7.0) + TIME * 0.11);
	float fleck = step(0.985, hash(floor(p))) * step(beat, 0.45);
	fleck *= 1.0 - smoothstep(50.0, 170.0, length(VERTEX));       // too fine to draw cleanly far off
	float shore = step(depth, 0.035) * (1.0 - smoothstep(60.0, 200.0, length(VERTEX)));
	vec3 deep = pow(vec3(0.184, 0.702, 0.722), vec3(2.2)), shallow = pow(vec3(0.40, 0.83, 0.79), vec3(2.2));
	ALBEDO = mix(mix(shallow, deep, depth), vec3(0.95, 0.97, 0.92), max(fleck, shore) * 0.9);
	ALPHA = mix(0.6, 0.93, depth);
	ROUGHNESS = 0.35; SPECULAR = 0.25;
}
