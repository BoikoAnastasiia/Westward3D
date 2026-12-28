shader_type spatial;
render_mode cull_disabled, specular_disabled;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
varying vec3 local;
void vertex(){
	local = VERTEX;
}
void fragment(){
	vec2 uv = vec2(local.x + local.z*.56,local.y + local.z*.41);
	float brush = texture(strokes,uv*.42).r + texture(strokes,uv*1.38).r - 1.;
	ALBEDO = pow(COLOR.rgb, vec3(.465)) *  (1.0 + brush*.19);
	ROUGHNESS = 1.;
}
