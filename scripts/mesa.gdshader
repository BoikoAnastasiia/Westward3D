shader_type spatial;
render_mode cull_disabled, specular_disabled;
uniform sampler2D grain_map : repeat_enable, filter_linear_mipmap;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
#include "res://scripts/textiles.gdshaderinc"
uniform sampler2D sand : source_color, filter_linear_mipmap;
uniform sampler2D contact : filter_linear_mipmap, repeat_disable;
uniform vec3 boots[8];
uniform bool shaded = true;
uniform int kind;
uniform bool grass = false;
uniform vec3 party[4];
uniform float dusk;
uniform vec3 eye;
varying vec3 local;
varying vec3 world;
void vertex(){
	local = VERTEX;
	if(grass){
		float wave = dot(local.xz,vec2(.85,.51));
		float breeze = sin(TIME*1.65-wave)+.42*sin(TIME*3.1+wave*1.43);
		VERTEX.xz += vec2(.155,.052)*breeze*local.y*local.y;
	}
	world = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
}
// Quadratic approximation along the wheel track in world space.
float track(vec2 p){
	// Outside the track bounds plus its feather and noise, coverage is zero.
	if(p.x>3.2 || p.x< -8.2 || p.y< -4.2){return 10.;}
	vec2 start=vec2(1.,-2.);
	float d=100.;
	for(int i=1;i<=10;i++){
		float t=float(i)*.1;
		vec2 end=vec2(1.-13.*t+6.*t*t,-2.+17.*t*t*t);
		vec2 v=end-start;
		vec2 offset=p-start-v*clamp(dot(p-start,v)/dot(v,v),0.,1.);
		d=min(d,dot(offset,offset));
		start=end;
	}
	return sqrt(d);
}
void fragment(){
	vec2 uv = vec2(local.x + local.z*.56,local.y + local.z*.41);
	float brush = texture(strokes,uv*.28).r + texture(strokes,uv*.67).r - 1.;
	vec3 base = pow(COLOR.rgb, vec3(.465));
	// Low frequency drift binds the palette; keep fine grain off the figures.
	if(kind==0){
		vec2 st=world.xz;
		float earth=texture(grain_map,st*.136).r-.5;
		float grit=texture(grain_map,st*.56).r-.5;
		float edge=smoothstep(3.,9.,length(st)+earth*3.);
		vec3 ochre=mix(vec3(.75,.53,.368),vec3(.57,.306,.192),edge);
		base = mix(ochre,texture(sand,UV).rgb*vec3(.94,1.,.86),.32);
		float rut=track(st)+earth*.42+grit*.13;
		base *= 1.+earth*.39+grit*.16;
		base += (1.-smoothstep(.85,1.9,rut))*vec3(.052,.053,.035);
		base *= 1.-.097*(1.-smoothstep(.04,.19,abs(rut-.94)));
	} else if(kind==1){
		vec3 axis=pow(abs((INV_VIEW_MATRIX * vec4(NORMAL,0.)).xyz),vec3(3.));
		axis/=max(.001,axis.x+axis.y+axis.z);
		vec3 p=world*.53;
		float grain = dot(axis,vec3(texture(grain_map,p.yz).r, texture(grain_map,p.xz).r,texture(grain_map,p.xy).r))-.5;
		float wash = texture(grain_map,uv*.17).r-.5;
		base *= vec3(.774,.698,.612)*(1.+grain*.79+wash*.73);
		base *= .78+.22*smoothstep(.0,1.2,world.y);
	} else if(kind==2){
		base *= vec3(.9,.96,.8);
	} else {
		base = mix(base,vec3(.52,.367,.225),.053);
		if(kind==3 && base.r>.73 && base.g>.53){
			base *= .935+.19*(texture(grain_map,uv*.84).r-.5);
		}
	}
	if(kind==4){base=costume(base,local,UV.x);}
	if(kind==6){
		vec2 coat_uv=vec2(local.x+.43*local.z,local.y+.35*local.z);
		float fleck=texture(grain_map,coat_uv*1.74).r-.5;
		float grain=texture(strokes,coat_uv*vec2(1.27,3.8)).r-.5;
		int surface=int(UV.x+.5);
		if(surface==9){
			base*=1.+grain*.33+fleck*.32;
			base*=mix(vec3(.82,.79,.77),vec3(1.03,1.,.98),smoothstep(.41,1.64,world.y));
			base+=.046*vec3(1.,.78,.53)*pow(1.-abs(dot(NORMAL,VIEW)),2.);
		}else if(surface==10){
			base*=1.+.89*(texture(strokes,coat_uv.yx*vec2(.95,4.6)).r-.5)+.39*fleck;
		}else if(surface==11){
			base*=1.+.6*fleck+.35*(texture(textiles,coat_uv).g-.5);
		}else if(surface==12){
			base*=1.+.28*fleck;
		}
	}
	if(shaded && kind == 0){
		float shade = texture(contact, world.xz/32. + .5).r;
		shade *= mix(.64,1.,smoothstep(.10,.51,shade));
		float moving = 0.;
		for(int i=0;i<4;i++){
			vec2 delta = world.xz - party[i].xz;
			float dist2 = dot(delta,delta);
			if(dist2>4.){continue;}
			float body = .195 * exp(-dist2*6.);
			for(int side=0;side<2;side++){
				vec3 foot = boots[2*i+side];
				vec2 offset = world.xz - foot.xz;
				body += .46 * exp(-dot(offset,offset)*71.) * (1.-smoothstep(.085,.29,foot.y));
			}
			moving = max(moving,body);
		}
		float depth = clamp(shade + moving,0.,.86);
		base *= 1. - depth*vec3(.69,.75,.66);
	} else if(shaded){
		// Darken the bottom of the model where reflected sky is blocked.
		base *= 1. - (kind==2 ? .075 : .22)*(1.-smoothstep(.0,.32,world.y));
	}
	ALBEDO = base*(1.+brush*(kind==0 ? .039 : .093));
	ROUGHNESS = 1.;
	if(kind==1 || kind==2 || kind==0){
		float mist = smoothstep(4.,11.,length(world.xz));
		EMISSION = mix(vec3(.039,.024,.016),vec3(.024,.022,.042),dusk)*mist;
	}
	// Screen-door transparency only in front of a party member, never on the ground.
	if(kind>0 && kind<4 && distance(INV_VIEW_MATRIX[3].xyz,eye)<.01){
		float cut = 0.;
		for(int i=0;i<4;i++){
			vec3 diff = VERTEX - (VIEW_MATRIX*vec4(party[i]+vec3(0.,.92,0.),1.)).xyz;
			float d = length(diff.xy*vec2(1.52,.88));
			cut = max(cut, (1.-smoothstep(.81,1.32,d))*smoothstep(.12,.56,diff.z));
		}
		float grain = fract(52.982*fract(dot(floor(FRAGCOORD.xy),vec2(.06711,.005837))));
		if(grain < cut*1.04){discard;}
	}
}
