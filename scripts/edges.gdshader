shader_type canvas_item;
render_mode unshaded;
uniform sampler2D frame : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D silhouette : filter_linear, repeat_disable;
uniform bool active;
uniform float dusk;
void fragment(){
	vec2 p = SCREEN_UV;
	float rim = smoothstep(.34,.69,length(p-.5));
	vec3 image = textureLod(frame,p,1.06*rim).rgb;
	vec3 air = mix(vec3(.49,.29,.17),vec3(.39,.385,.48),dusk);
	image = mix(image,air,.09*rim);
	if(active){
		vec2 step_px = SCREEN_PIXEL_SIZE*1.95;
		float fill = texture(silhouette,p).a;
		float outside = 0.;
		for(int i=0;i<8;i++){
			float a = float(i)*.785398;
			outside = max(outside, texture(silhouette,p+step_px*vec2(cos(a),sin(a))).a);
		}
		image = mix(image,vec3(1.,.876,.57),fill*.11);
		image = mix(image,vec3(1.,.93,.7),max(0.,outside-fill)*.97);
	}
	COLOR=vec4(image,1.);
}
