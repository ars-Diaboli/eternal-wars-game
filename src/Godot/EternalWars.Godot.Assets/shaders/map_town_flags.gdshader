shader_type spatial;
render_mode cull_disabled;
uniform sampler2DArray charges:source_color,filter_linear_mipmap,repeat_disable;
global uniform float wind_strength;
void vertex(){
    // Stretch from the fixed hoist. The vertical banners are pinned to their rods.
    if (UV2.x < .5){
        float u = 1. - UV.x;
        VERTEX.z += u * .04 * max(.25,wind_strength) * sin(5. * TIME - u * 8. + MODEL_MATRIX[3].x);
    }
}
void fragment(){
    vec3 dye=COLOR.rgb;
    bool hanging=UV2.x>.5;
    vec2 p=hanging ? (UV-vec2(.5,.36))*vec2(1.36,1.84) : (UV-vec2(.61,.5))*vec2(2.6,1.3);
    vec4 mark=texture(charges,vec3(p+.5,COLOR.a));
    float mask=smoothstep(.04,.77,mark.a)*(1.-step(.5,max(abs(p.x),abs(p.y))));
    float detail=max(length(dFdx(p)),length(dFdy(p)));
    mask*=1.-smoothstep(.14,.28,detail);
    float light=dot(dye,vec3(.2126,.7152,.0722));
    vec3 silk=light>.3 ? vec3(.035,.019,.012) : vec3(.98,.85,.55)+mark.rgb*.26;
    vec2 e=min(UV,1.-UV);
    float edge=hanging?min(e.x,min(UV.y,1.-UV.y-.235*(1.-abs(2.*UV.x-1.)))):min(e.y,min(e.x*1.9,(UV.x-.27*(1.-abs(2.*UV.y-1.)))*1.8));
    float trim=1.-smoothstep(.009,.029,abs(edge-.044));
    float fold=hanging?.8+.2*sin(13.*UV.x):.78+.18*sin(12.*UV.x-1.)+.04*sin(21.*UV.x+UV.y);
    vec3 field=dye*mix(.36,1.,smoothstep(.0,.034,edge));
    field=mix(field,vec3(.99,.65,.215),trim*.84);
    vec3 c=mix(field,silk,mask)*fold;
    ALBEDO=c*(hanging?.44:.8);
    EMISSION=c*(hanging?.34:.43);
    ROUGHNESS=.88;
}
