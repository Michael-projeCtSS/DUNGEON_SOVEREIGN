shader_type spatial;
uniform sampler2D slate : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D basalt : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 world_p;
void vertex(){ world_p=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
float line(float dist,float width){return 1.0-smoothstep(width,width+max(.012,fwidth(dist)),dist);}
void fragment(){
	vec2 p=world_p.xz;
	vec2 uv=mat2(vec2(.95,.31),vec2(-.31,.95))*p*.139;
	vec3 pigment=texture(slate,uv).rgb;
	vec3 rock=texture(basalt,uv*.85 + .15*texture(slate,uv*.37).rr).rgb;
	float lightness=dot(rock,vec3(.30,.58,.12));
	vec3 stone=mix(rock,vec3(lightness*.96,lightness*1.02,lightness*1.14),.74)*.68+pigment*.105;
	float walkway=1.0-smoothstep(2.2,6.6,abs(p.x));
	stone=mix(stone,vec3(.11,.145,.16)+pigment*.10,.46*walkway);
	vec2 axis=p-vec2(0.,-2.);
	float r=length(axis);
	float a=atan(axis.y,axis.x);
	float ring=max(max(line(abs(r-3.45),.048),line(abs(r-3.74),.018)),line(abs(r-5.73),.035));
	float tick=line(abs(sin(a*24.))*max(.01,r),.034)*step(3.43,r)*step(r,3.69);
	float spoke=line(abs(sin(a*4.))*r,.035)*step(3.78,r)*step(r,5.7);
	float rim=max(abs(p.x),abs(p.y));
	float border=line(abs(rim-8.28),.045)+line(abs(rim-8.55),.025);
	float gilt=clamp(max(max(tick,ring),max(spoke,border))*(.62+pigment.r*.42),0.,1.);
	ALBEDO=mix(stone,vec3(.36,.235,.11),gilt);
	ROUGHNESS=mix(.91,.53,gilt);
	METALLIC=.37*gilt;
}
