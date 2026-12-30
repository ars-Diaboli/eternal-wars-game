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
    // Broaden the stitched hem as it recedes and filter out the narrow gold
    // thread before the trim can obscure the player dye on the small flags.
    float width=.022+min(.18,.48*fwidth(edge));
    float trim=(1.-smoothstep(.006,width,abs(edge-.044)))*.026/(.004+width);
    float phase=hanging?13.*UV.x:12.*UV.x-1.+.62*UV.y;
    float fold=.82+.17*sin(phase)+.055*sin(2.*phase+UV.y);
    vec3 field=dye*mix(.36,1.,smoothstep(.0,.034,edge));
    field=mix(field,vec3(.99,.65,.215),trim*.84);
    vec3 c=mix(field,silk,mask)*fold;
    // The panels have no tangent stream. Follow the actual hoist and the
    // wind displacement, with a gentle highlight across the folds.
    vec3 dx=dFdx(VERTEX);
    vec3 dy=dFdy(VERTEX);
    vec3 across=dx*dFdy(UV.y)-dy*dFdx(UV.y);
    across*=inversesqrt(max(dot(across,across),1.e-14));
    vec3 n=normalize(cross(dx,dy));
    n=faceforward(n,-VIEW,n);
    NORMAL=normalize(mix(NORMAL,n,.46)+across*.23*cos(phase));
    float thread=max(trim,.57*mask);
    ALBEDO=c*(hanging?.58:.83);
    EMISSION=c*(hanging?.31:.37);
    ROUGHNESS=mix(.82,.43,thread);
    METALLIC=.28*thread;
    RIM=.065;
    RIM_TINT=.85;
}
