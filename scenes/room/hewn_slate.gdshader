shader_type spatial;
render_mode diffuse_burley;

uniform vec4 shadow_tone : source_color = vec4(0.25, 0.26, 0.31, 1.0);
uniform vec4 slate_tone : source_color = vec4(0.55, 0.52, 0.48, 1.0);
varying vec3 world_p;
float hash(vec2 p) {
	vec3 v = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}
float noise2(vec2 p) {
	vec2 i=floor(p), f=fract(p);
	f=f*f*(3.0-2.0*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.0),f.x),f.y);
}
void vertex() { world_p=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment() {
	vec2 p=world_p.xz;
	vec2 cell=floor((p+1.0)*0.5);
	vec2 local=fract((p+1.0)*0.5);
	float fleck=noise2(p*9.0);
	float pigment=noise2(p*1.6)+0.30*noise2(p*4.0);
	float band=floor(pigment*6.0)/6.0;
	float edge=min(min(local.x,local.y),min(1.0-local.x,1.0-local.y));
	float wear=smoothstep(.018,.075,edge+.014*fleck);
	float field=.25+.42*hash(cell)+.30*band;
	vec3 stone=mix(shadow_tone.rgb,slate_tone.rgb,field)*mix(.77,1.0,wear);
	float vein=abs(noise2(p*vec2(1.4,2.4))-.45);
	stone*=1.0-.17*(1.0-smoothstep(.012,.036,vein))*smoothstep(.43,.64,pigment);
	ALBEDO=stone*(.96+.07*fleck);
	ROUGHNESS=.88;
}
