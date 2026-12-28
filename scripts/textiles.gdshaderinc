// Costumes use a constant material ID per face. Coordinates stay attached to
// each local limb as it rotates. Limit the sharpest threads at a distance.
uniform sampler2D textiles : repeat_enable, filter_linear_mipmap;
float stripe(float v, float width) {
	float dw=max(.001,fwidth(v));
	float a=abs(fract(v+.5)-.5);
	return (1.-smoothstep(width-dw*.48,width+dw*.48,a))*(1.-smoothstep(.26,.65,dw));
}
vec3 costume(vec3 colour,vec3 p,float tag){
	vec2 st=vec2(p.x+p.z*.69,p.y+.13*p.z);
	vec3 cloth=texture(textiles,st*1.14).rgb-.5;
	float weather=texture(grain_map,st*2.7).r-.5;
	float nap=texture(strokes,st*vec2(1.,3.)).r-.5;
	int id=int(tag+.5);
	if(id==1){ // linen
		colour*=.957+cloth.r*.38+.29*weather+.12*nap;
		colour*=1.-.072*stripe(st.x*30.,.072);
	}else if(id==2){ // oiled leather
		colour*=1.+.54*cloth.g+.64*weather+.28*nap;
		colour+=vec3(.087,.048,.019)*smoothstep(.04,.25,weather);
	}else if(id==3){ // wool and indigo twill
		colour*=1.+cloth.b*.28+.42*weather+.21*nap;
		colour+=vec3(.034,.029,.026)*smoothstep(.0,.21,weather);
	}else if(id==4){ // sun-weathered skin
		colour*=1.+.085*cloth.g+.11*weather;
		if(p.y>1.45){
			float cheek=length((vec2(abs(p.x),p.y)-vec2(.082,1.598))*vec2(18.,26.));
			colour=mix(colour,vec3(.81,.324,.202),.35*(1.-smoothstep(.2,1.14,cheek)));
		}
	}else if(id==5){
		float hair=texture(strokes,st.yx*vec2(.76,3.8)).r-.5;
		colour*=1.+hair*.87+weather*.52;
	}else if(id==6){ // muted double check
		vec2 repeat_uv=st*8.6;
		float wide=stripe(repeat_uv.x,.133)+stripe(repeat_uv.y,.129);
		float fine=stripe(repeat_uv.x+.27,.021)+stripe(repeat_uv.y+.27,.021);
		colour*=1.-.238*wide+.29*cloth.r+.32*weather;
		colour+=fine*vec3(.123,.092,.057);
	}else if(id==7){
		colour*=.974+weather*.38+cloth.g*.18+nap*.09;
	}else if(id==8){
		vec2 diamond=vec2(st.x+st.y,st.y-st.x)*24.;
		colour+=.185*vec3(1.,.79,.52)*stripe(diamond.x,.15)*stripe(diamond.y,.15);
		colour*=1.+weather*.42+cloth.r*.31;
	}
	return colour;
}
