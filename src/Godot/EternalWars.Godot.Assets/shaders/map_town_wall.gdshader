shader_type spatial;
uniform sampler2D finish:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 local;
varying vec3 side;
void vertex(){local=VERTEX;side=NORMAL;}
void fragment(){
 vec2 uv=abs(side.y)>.72 ? local.xz : (abs(side.x)>.71 ? local.zy : local.xy);
 vec3 grain=texture(finish,uv*2.9).rgb;
 float val=smoothstep(.0,.54,local.y);
 vec2 bond=uv*vec2(6.7,13.7);
 if(side.y>.13 && side.y<.85){
   vec2 along=normalize(vec2(side.z,-side.x));
   bond=vec2(dot(local.xz,along)*12.,local.y*18.);
 }
 bond.x+=.5*mod(floor(bond.y),2.0);
 vec2 joint=abs(fract(bond)-.5);
 float gap=smoothstep(.43,.50,max(joint.x,joint.y));
 float layer=fract(sin(dot(floor(bond),vec2(32.16,18.42)))*716.13);
 float stone=step(.02,COLOR.b)*step(.70,COLOR.b/max(COLOR.r,.001));
 float variation=mix(.89+.2*layer,.76+.34*layer-.34*gap,max(stone,.55)*step(abs(side.y),.91));
 variation*=1.-.15*smoothstep(.72,.99,grain.g);
 ALBEDO=COLOR.rgb*(.19+grain*.76)*mix(.41,1.,val)*variation;
 float wear=texture(finish,vec2(local.x-local.z,local.y)*.65).r;
 ALBEDO*=.57+.61*wear;
 ALBEDO*=.76+.31*texture(finish,local.xz*.87+local.y*vec2(.01,.08)).r;
 ALBEDO=mix(ALBEDO,ALBEDO*vec3(.69,.78,.85),.58*(1.-smoothstep(.0,.35,local.y)));
 ALBEDO=mix(ALBEDO,vec3(.07,.058,.044),.16*(1.-smoothstep(.0,.32,local.y)));
 ALBEDO*=mix(.67,1.,smoothstep(.0,.54,local.y+.22*(wear-.65)));
 ROUGHNESS=.83;
 if(COLOR.a<.5){EMISSION=COLOR.rgb*1.85;}
}
