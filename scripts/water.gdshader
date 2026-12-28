shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;
varying vec3 world_pos;
void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
	float a = sin(world_pos.z * 7.0 + world_pos.x * 2.8 - TIME * 2.1);
	float b = sin(world_pos.z * 11.0 - world_pos.x * 5.0 - TIME * 2.7);
	float shimmer = pow(max(0.0, a * 0.62 + b * 0.38), 7.0);
	ALBEDO = mix(vec3(0.08,0.31,0.29), vec3(0.42,0.67,0.58), shimmer * 0.34);
	ROUGHNESS = 0.34;
	SPECULAR = 0.47;
	NORMAL_MAP = vec3(.5 + a*.055,.5+b*.048,1.0);
	NORMAL_MAP_DEPTH = .5;
}
