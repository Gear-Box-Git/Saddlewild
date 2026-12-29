shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled, fog_disabled;
// Rain, snow, dust, leaves and fireflies: a box of small cubes that wraps round the camera, so a few hundred seem endless.
// They stop at the highest solid cube below, read from a small height map, so it stays dry under a roof or a tree.
uniform vec3 eye;
uniform vec3 box = vec3(28.0, 16.0, 28.0);
uniform vec3 moved;             // how far everything has fallen and drifted so far, wrapped to the box
uniform vec3 along = vec3(0.0, 1.0, 0.0);
uniform vec3 size = vec3(0.03, 0.6, 0.03);
uniform vec4 colour : source_color = vec4(1.0);
uniform vec4 other : source_color = vec4(1.0);
uniform float share = 1.0;      // part of the cubes in use
uniform float sway = 0.0;
uniform float low = 0.0;        // above 0, cubes stay within this many metres of the ground
uniform bool splash = false;
uniform bool blink = false;
uniform sampler2D ground : filter_nearest, repeat_enable;
uniform float span = 32.0;
varying flat vec4 tint;
float hash(uint n) { n = (n ^ (n >> 13u)) * 1274126177u; n = (n ^ (n >> 16u)) * 2654435761u; return float((n ^ (n >> 15u)) >> 8u) / 16777216.0; }
void vertex() {
	uint id = uint(INSTANCE_ID) * 7u + 1u; vec3 r = vec3(hash(id), hash(id + 1u), hash(id + 2u)); float grow = 1.0; vec3 at;
	if (splash) {
		float t = TIME * 2.4 + r.y; uint n = uint(floor(t)) * 131u; t = fract(t); at = eye + vec3(hash(id + n) - 0.5, 0.0, hash(id + n + 3u) - 0.5) * box;
		at.y = texture(ground, at.xz / span).r + 0.05 + t * (1.0 - t) * (0.5 + r.x); at.xz += (r.xz - 0.5) * t * 0.7; grow = 1.0 - t;
	} else {
		at = eye + mod(r * box + moved - eye, box) - box * 0.5; at.xz += sway * vec2(sin(TIME * (0.7 + r.x) + r.y * 40.0), cos(TIME * (0.6 + r.z) + r.x * 40.0));
		float floor_at = texture(ground, at.xz / span).r;
		if (low > 0.0) at.y = floor_at + 0.35 + low * r.y + 0.3 * sin(TIME * (0.5 + r.x) + r.z * 30.0); else if (at.y < floor_at) grow = 0.0;
		vec3 off = abs(at - eye) / (box * 0.5); grow *= 1.0 - smoothstep(0.8, 1.0, max(off.x, off.z));
	}
	if (blink) grow *= smoothstep(-0.2, 0.6, sin(TIME * (0.9 + r.x) + r.z * 50.0));
	if (float(INSTANCE_ID) >= share * float(INSTANCE_CUSTOM.x)) grow = 0.0;
	float near = distance(at, eye); grow *= smoothstep(1.5, 4.0, near) * min(1.0, 0.35 + near / 12.0);     // nothing large across the lens
	vec3 side = normalize(cross(along, vec3(0.31, 0.2, 0.93))), front = cross(side, along); vec3 v = VERTEX * size * grow * (0.7 + 0.6 * r.x);
	VERTEX = at + side * v.x + along * v.y + front * v.z; tint = mix(colour, other, step(0.6, r.z));
}
void fragment() { ALBEDO = tint.rgb; ALPHA = tint.a; }
