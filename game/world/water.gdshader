shader_type spatial;
render_mode shadows_disabled, cull_disabled;
// Colours are written as they should look, and most renderers want them linear. Godot's OpenGL renderer, which stands in on a PC without Vulkan, adds up light
// in the colours as they look instead, where the same light is brighter, so there they are only taken down a little.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
#define LINEAR(c) ((c) * 0.82)
#else
#define LINEAR(c) pow((c), vec3(2.2))
#endif
uniform sampler2D depth_image : hint_depth_texture, filter_nearest;
// Rings spreading from whatever moves in the water: x, z, how wide, how white.
uniform vec4 rings[24];
uniform int ring_count = 0;
// How bright the day is above, for the glow of the surface seen from below.
uniform float daylight = 1.0;
varying vec3 world_at;
float hash(vec2 p) { uvec2 q = uvec2(ivec2(p)); uint h = q.x * 374761393u + q.y * 668265263u; h = (h ^ (h >> 13u)) * 1274126177u; h = (h ^ (h >> 16u)) * 2654435761u; return float((h ^ (h >> 15u)) >> 8u) / 16777216.0; }
void vertex() { world_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float ripple(vec2 at, float away) {
	if (away > 70.0) return 0.0;
	at = (floor(at * 6.0) + 0.5) / 6.0;          // stepped, like everything else here
	float white = 0.0;
	for (int i = 0; i < ring_count; i++) {
		float d = distance(at, rings[i].xy), off = abs(d - rings[i].z);
		// broken here and there, so it reads as foam and not as a drawn circle
		float gap = step(0.3, hash(floor(vec2(atan(at.y - rings[i].y, at.x - rings[i].x) * 5.0, float(i) + 40.0))));
		white = max(white, step(off, 0.13) * mix(1.0, gap, smoothstep(0.7, 0.2, rings[i].w)) * rings[i].w);
	}
	return white * (1.0 - smoothstep(45.0, 70.0, away));
}
void fragment() {
	if (!FRONT_FACING) {
		// From below: a bright window overhead, dark teal towards the edges, and slow light.
		float away = length(VERTEX), up = clamp(dot(normalize(VERTEX), (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz), 0.0, 1.0);
		vec2 q = floor(world_at.xz * 2.0 + vec2(sin(TIME * 0.6 + world_at.z * 0.4), cos(TIME * 0.5 + world_at.x * 0.3)) * 1.5);
		float light = 0.5 + 0.5 * sin(TIME * 1.1 + hash(q) * 6.28);
		vec3 low = LINEAR(vec3(0.13, 0.51, 0.57)), high = LINEAR(vec3(0.62, 0.95, 0.90));
		vec3 c = mix(low, high, smoothstep(0.2, 0.95, up)) * (0.92 + 0.16 * light * (1.0 - smoothstep(10.0, 40.0, away)));
		c = mix(c, vec3(0.9, 1.0, 0.97), ripple(world_at.xz, away) * 0.5);
		ALBEDO = vec3(0.0); EMISSION = c * daylight; ALPHA = 1.0; ROUGHNESS = 1.0; SPECULAR = 0.0;
	} else {
		float d = texture(depth_image, SCREEN_UV).r;
		// The sheet runs under the land too. Close by, water with no lake bed behind it is a hole under a wall the camera stands in, not a lake.
		if (d <= 0.0 && length(VERTEX) < 150.0) discard;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
		d = d * 2.0 - 1.0;          // OpenGL keeps depth from -1 to 1
#endif
		vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0);
		float depth = clamp((VERTEX.z - v.z / v.w) / 4.0, 0.0, 1.0);
		// White flecks: thin dashes that appear, drift and fade.
		vec2 p = vec2(world_at.x + TIME * 0.35, world_at.z) / vec2(1.1, 0.16);
		float beat = fract(hash(floor(p) + 7.0) + TIME * 0.11);
		float fleck = step(0.985, hash(floor(p))) * step(beat, 0.45);
		fleck *= 1.0 - smoothstep(50.0, 170.0, length(VERTEX));       // too fine to draw cleanly far off
		float shore = step(depth, 0.035) * (1.0 - smoothstep(60.0, 200.0, length(VERTEX)));
		vec3 deep = LINEAR(vec3(0.184, 0.702, 0.722)), shallow = LINEAR(vec3(0.40, 0.83, 0.79));
		ALBEDO = mix(mix(shallow, deep, depth), vec3(0.95, 0.97, 0.92), max(max(fleck, shore), ripple(world_at.xz, length(VERTEX))) * 0.9);
		ALPHA = mix(0.6, 0.93, depth);
		ROUGHNESS = 0.35; SPECULAR = 0.25;
	}
}
