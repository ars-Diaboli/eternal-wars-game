// Worn textiles, tempered metal and feather vanes in bind space. The
// atlas contains raw swatches centred on grey, plus two sRGB shield faces.
uniform sampler2D creature_livery : filter_linear_mipmap, repeat_disable;
uniform sampler2D creature_panels : filter_linear_mipmap, repeat_disable;

vec3 swatch(float field, vec2 st, float lod) {
    vec2 cell = vec2(mod(field,8.0), floor(field*.125));
    vec2 edge = vec2(.5 / 128.0 * exp2(ceil(lod)));
    return textureLod(creature_livery, (cell + clamp(st, edge, 1.0-edge)) / 8.0, lod).rgb;
}

// Each 128 px panel stores a painted colour sample and surface relief.
vec4 panel(float index, vec2 st, float lod) {
    vec2 grid = vec2(textureSize(creature_panels, 0) / 128);
    vec2 cell = vec2(mod(index,grid.x), floor(index/grid.x));
    float edge = exp2(ceil(lod)) / 256.;
    vec2 coords = (cell + clamp(st, vec2(edge), vec2(1.-edge))) / grid;
    return textureLod(creature_panels, coords, lod) - .5;
}

vec2 turn_back(vec2 p) {
    return 1.-abs(2.*fract(.5*p)-1.);
}

void portrait_surface(float id, int field, vec3 p, vec3 paint, vec3 n, vec3 view,
                      out vec3 base, out vec3 reflected, out float rough, out float metalness,
                      out float height) {
    bool haven = id < 18.;
    bool face = haven && (field == 16 || field >= 20);
    bool shirt = haven && field == 17;
    bool shield = haven && (field == 8 || field == 9);
    bool wild = id >= 56.;
    bool conflux = id >= 74. && id < 88.;
    bool infernal = id >= 120. && id < 138.;
    bool undead = id >= 138. && id < 156.;
    bool marsh = id >= 174. && id < 192.;
    bool spectral = id == 155. || id == 196. || id == 197.;
    bool tree = id == 70. || id == 71.;
    bool crystal = wild && field == 15;
    bool membrane = wild && field == 9;
    bool snake = !haven && (field == 16 || field == 17);
    bool iron = field == 1 || field == 13;
    bool gilded = iron && paint.r > 1.42*paint.b;
    bool mail = field == 5;
    bool stone = !haven && field == 14;
    bool leather = field == 7 || (haven && field == 14);
    bool flesh = field == 10 || face;
    bool plume = field == 11;
    bool hair = field == 4;
    bool aura = field == 2 || (!wild && !haven && field == 15);
    // Two oblique samples cross at a shallow angle. Keep the large folds
    // vertical on hanging cloth and follow the shaft on a feather.
    float tile = id;
    if (id >= 120.) {
        if (membrane && infernal) tile = 214.;
        else if (membrane && marsh) tile = id == 181. ? 222. : 221.;
        else if (field == 6) tile = 42.;
        else if (iron && id != 213.) tile = gilded ? 50. : (undead ? 216. : 48.);
        else if (leather && !infernal) tile = 217.;
        else if (hair && id >= 156. && id < 168.) tile = 219.;
        else if (plume && marsh) tile = 220.;
        else if (plume && id < 168.) tile = 218.;
        else if (flesh && (id == 140. || id == 141.)) tile = 215.;
        else if (flesh && id == 204.) tile = 223.;
    } else if (wild) {
        if (membrane && id < 58.) tile = 115. + id - 56.;
        else if (membrane) tile = id == 110. ? 118. : 117.;
        else if (field == 6 && !tree) tile = 42.;
        else if (iron && id != 74. && id != 75. && id != 95.) tile = gilded ? 50. : 48.;
        else if (leather) tile = 45.;
        else if (flesh && id < 94.) tile = 52.;
        else if (hair && id < 66.) tile = 46.;
    } else if (face) tile = field == 16 ? 36. : 37. + float(field-20);
    else if (mail && id != 12.) tile = 40.;
    else if (leather && id != 7.) tile = haven ? 41. : 45.;
    else if (field == 6) tile = 42.;
    else if (hair && id != 18. && id != 20.) tile = 46.;
    else if (plume && id > 15.) tile = id == 16. ? 53. : 54.;
    else if (iron && id < 14.) tile = gilded ? 50. : 47.;
    else if (iron && id > 17. && id != 21. && id != 24. && id != 25. && id < 34.) tile = gilded ? 50. : 48.;
    else if (flesh && id < 18.) tile = 52.;
    else if ((field == 0 || field == 3) && haven && id >= 14.) tile = 51.;
    vec2 plane = vec2(.78*p.x + .94*p.z, -p.y + .17*p.x);
    vec2 st = plane * (iron || stone ? vec2(3.9,3.8) : vec2(3.15,1.66));
    vec2 fine = vec2(p.x-.69*p.z, p.y+.33*p.z);
    st += .078*sin(14.*fine+vec2(1.,.2)) + .035*sin(29.*plane.yx);
    if (snake && field == 17) st = p.xy*vec2(2.,6.);
    if (shirt || face || plume || shield) st = p.xy;
    if (membrane) st = (id < 58. || marsh) ? p.xy : vec2(.93*p.x+.47*p.z, -p.y+.26*p.z)*1.6;
    if (hair && id >= 120.) st = vec2(plane.x*4.3+.16*sin(17.*p.y),plane.y*1.7);
    if (spectral) st += .17*sin(plane.yx*12.+.8*sin(19.*fine));
    if (tree && field == 6) st = vec2(5.*plane.x+.23*sin(8.*p.y+plane.x*4.),-1.6*p.y);
    if (conflux && !iron) st += .24*sin(9.*plane.yx+4.*fine);
    float footprint = max(length(dFdx(st)),length(dFdy(st)));
    float lod = clamp(log2(max(.01, 87.*footprint)), 0., 5.);
    vec4 pigment = panel(tile, turn_back(st), lod);
    vec2 grain = fine*vec2(11.,8.) + .31*st;
    float glod = clamp(log2(max(.01, 72.*max(length(dFdx(grain)),length(dFdy(grain))))),0.,5.);
    float grain_id = wild && (snake || tree || stone) ? 119. : (iron ? 24. : (stone ? 49. : (leather ? 44. : 51.)));
    vec4 wear = panel(grain_id,turn_back(grain),glod);
    float tooth = pigment.a + .5*wear.a;
    float strength = face ? 2.25 : (flesh ? 1.28 : (shirt ? 2.18 : (iron ? 2.42 : 2.58)));
    vec3 dye = pigment.rgb * strength + wear.rgb * (flesh ? .53 : 1.54);
    if (flesh && id >= 120.) {
        // Broken pigmentation across the broad shoulders and forearms.
        dye += pigment.rgb*.88 + wear.rgb*.49;
        paint *= vec3(.91,.86,.82);
    }
    rough = iron ? .39 : (mail ? .54 : (flesh ? .72 : .85));
    metalness = iron ? .68 : (mail ? .48 : .0);
    reflected = vec3(0.);
    height = tooth * (stone ? 1.23 : (flesh ? .34 : .82));
    float rim = pow(1.-clamp(dot(n,view),0.,1.),3.);
    // Break up a polished surface at close zoom without stippling distant guards.
    vec2 sample_point = plane*vec2(294.,325.);
    float resolve = 1.-smoothstep(.85,2.4,max(length(dFdx(sample_point)),length(dFdy(sample_point))));
    vec3 seed = fract(vec3(floor(sample_point).xyx) * vec3(.1031,.1030,.0973));
    seed += dot(seed,seed.yzx+33.33);
    float speck = (fract((seed.x+seed.y)*seed.z)-.5)*resolve;
    dye += speck * (flesh ? .16 : .37);
    height += .17*speck;
    if (shirt) {
        // Seams run into the belt. The deepest gather is just above the buckle.
        float u = p.x-.48;
        float y = p.y+.08*sin(4.*u+.8);
        float pull = u*(3.25+3.1*y)+.19*sin(u*11.+y*4.6);
        float bias = sin(6.28318*pull);
        float run = cos(39.*y+15.*u+3.*bias);
        float groove = pow(.5+.5*bias,3.);
        float fold = (.17-.49*groove+.115*run)*smoothstep(.0,.68,y);
        paint *= .96+fold;
        height += fold;
    }
    if (leather && haven && p.y < .34) {
        float wrap = p.y*31.+.88*sin(14.*plane.x)+.115*sin(42.*p.y);
        float seam = fract(wrap);
        float crease = smoothstep(.47,.91,seam)-smoothstep(.91,1.,seam);
        float wrinkle = (.12-.53*crease+.12*cos(wrap*6.28))*(1.-smoothstep(.14,.46,fwidth(wrap)));
        paint *= .97+wrinkle;
        height += .74*wrinkle;
    }
    if (membrane) {
        // A thin lit web grades into the darker ribs. Follow the painted
        // wing axis on the fae and the fan of the fingers on large wings.
        float vein = st.x*8. + sin(st.y*5.+st.x*2.)*.46 + .08*pigment.g;
        float rib = (1.-smoothstep(.0,.08,abs(fract(vein)-.5))) * (1.-smoothstep(.18,.5,fwidth(vein)));
        float thin = clamp(.4 + .46*sin(st.y*4.+st.x*1.6)+pigment.g,0.,1.);
        paint *= (.76+.47*thin)*(1.-.39*rib);
        reflected = sqrt(paint)*(.026+.14*rim+.07*thin)*(id == 110. ? 1.65 : .64);
        if (infernal) {
            paint *= vec3(1.11,.82,.76);
            reflected += vec3(.34,.056,.008)*thin*(rim+.14)*glow;
        } else if (id == 181.) {
            reflected += vec3(.43,.32,.13)*(.22+rim);
        }
        if (id < 58.) {
            float margin = abs(st.x-.5);
            float filigree = st.y*8.-.98*margin+sin(7.*st.x)*.18;
            float veins = (1.-smoothstep(.02,.085,abs(fract(filigree)-.5))) *
                          (1.-smoothstep(.2,.62,fwidth(filigree)));
            float center = 1.-smoothstep(.012,.036,margin);
            paint *= (.49+.36*thin)*(1.-.7*veins);
            paint = mix(paint,vec3(.62,.35,.08),.53*max(center,smoothstep(.43,.5,margin)));
        }
        rough = .49;
        height = .36*tooth+.2*rib;
    } else if (id == 212. && field == 0) {
        // The Efreet's smoke curls around two hot strands on the tail joint.
        float twist = p.y*36. + 2.4*sin(12.*plane.x+4.*p.y) + 4.*tooth;
        float heat = pow(.5+.5*cos(twist),4.)*(1.-smoothstep(.42,.79,p.y));
        reflected = vec3(.92,.186,.012)*heat*glow;
        height += .34*heat;
    } else if (spectral && !iron && !aura && field != 3) {
        // Let light catch the torn edges of the shrouds and spectral ribs.
        float curl = .5+.5*sin(16.*p.y+4.*sin(7.*plane.x)+5.*pigment.g);
        vec3 moonlight = id == 155. ? vec3(.24,.62,.65) : vec3(.39,.46,.54);
        paint *= .8+.24*curl;
        reflected = moonlight*(.045+rim*(.25+.34*curl))*glow;
        rough = .56;
    } else if (infernal && (stone || flesh)) {
        // A broken seam through the basalt, a soft warm rim on the hide.
        float fissure = abs(sin(29.*plane.x+4.*sin(13.*p.y)+3.*pigment.g));
        float coal = (1.-smoothstep(.0,.13,fissure))*(1.-smoothstep(.2,.72,fwidth(fissure)));
        float heat = stone ? coal*.59 + rim*.2 : rim*.12;
        reflected = vec3(.9,.123,.009)*heat*glow;
        height -= stone ? .34*coal : 0.;
        rough = stone ? .83 : .57;
    } else if ((undead && stone) || ((id == 154. || id == 199.) && field == 8)) {
        float grain_line = plane.x*46.+.83*sin(12.*plane.y);
        float stria = sin(grain_line*6.28)*(1.-smoothstep(.12,.48,fwidth(grain_line)));
        paint *= vec3(1.06,1.,.92)*(.94+.11*stria);
        height += .08*stria;
        rough = .69;
    } else if (crystal) {
        // Cold reflected light along the water crests and cut ice planes.
        float crest = smoothstep(.02,.31,tooth+.16*rim);
        vec3 cold = id == 78. ? vec3(.12,.95,.81) : vec3(.61,.86,1.);
        reflected = cold*(.028+.27*rim+.17*crest);
        rough = .21;
        height *= .46;
    } else if (conflux && (field == 18 || field == 19)) {
        float curl = p.y*7. + 2.4*sin(8.*plane.x) + 1.4*tooth;
        float vein = abs(sin(19.*plane.x + sin(curl) + 2.*pigment.g));
        float arc = (1.-smoothstep(.04,.31,vein))*(1.-smoothstep(.24,.74,fwidth(vein)));
        float falloff = .15+.64*rim+.5*arc+max(0.,pigment.g);
        vec3 charge = field == 18 ? vec3(1.,.24+.32*arc,.014) : sqrt(paint);
        reflected = charge*falloff*glow;
        rough = .38;
        dye *= .68;
    } else if (conflux && (id == 76. || id == 77.) && field == 0) {
        float curl = p.y*29.+3.7*sin(6.*plane.x)+pigment.g*5.;
        paint *= .74+.26*sin(curl)+.43*tooth;
        reflected = sqrt(paint)*(.04+.36*rim);
    } else if ((id == 74. || id == 75.) && field == 2) {
        // A pearl centre and amber wisps inside the brass armillary rings.
        float facing = clamp(dot(n,view),0.,1.);
        float halo = .5+.5*sin(p.y*44.+2.4*sin(13.*plane.x)+7.*tooth);
        float core = pow(facing,6.);
        float filament = pow(halo,6.)*(1.-smoothstep(.12,.48,fwidth(halo)));
        paint = mix(vec3(.34,.146,.039),vec3(.97,.82,.59),.31+.64*core+.21*halo);
        reflected = vec3(1.,.79,.48)*(.09+1.35*core+.47*filament+.35*rim)*glow;
        rough = .35;
        height *= .18;
        dye *= .55;
    } else if (field == 18) {
        // The narrow edge of each curl catches light. Displace the texture
        // along the rising spiral, keeping the colour attached to the rig.
        float u = p.y*7.5+.4*sin(11.*p.x+8.*p.z);
        vec2 spiral = vec2(plane.x*3.4+sin(u),u+.45*cos(8.*plane.x+u));
        float flow = panel(id,turn_back(spiral),lod).g;
        float haze = .31+.62*rim+.26*sin(5.*u+flow*8.)+.7*flow;
        vec3 mist = id == 31. ? vec3(.066,.19,.77) : vec3(.34,.405,.505);
        paint *= .43+.68*haze;
        reflected = mist*max(0.,haze-.23)*.46*glow;
        height += .34*flow;
    } else if (shield) {
        paint *= pow(swatch(float(field),p.xy,lod),vec3(2.2));
        dye = vec3(.38*wear.a);
    } else if (snake && wild) {
        // Worn overlapping scales. Keep the colour of the underlying hide
        // across the belly and the back, including dark and silver dragons.
        vec2 mesh = field == 17 ? p.xy*vec2(1.7,5.6) : vec2(p.x+.62*p.z, p.y+.17*p.z);
        float ridge = scales(mesh*1.32 + .018*sin(19.*mesh.yx));
        paint *= 1.+.45*ridge;
        height += .44*ridge;
        rough = clamp(.49-.36*tooth,.31,.74);
        metalness = id == 107. || id == 113. ? .42 : .12;
        reflected = sqrt(paint)*(.16*rim+.22*max(0.,ridge));
        if (marsh) {
            // Blue-green sky reflections over the raised wet scales.
            float glint = pow(max(0.,1.-abs(reflect(-view,n).y-.43+.18*tooth)),14.);
            reflected += sqrt(paint)*vec3(.21,.32,.37)*(glint+.37*rim);
            rough = clamp(rough-.09,.26,.56);
        }
    } else if (snake) {
        vec2 mesh = field == 17 ? p.xy*vec2(2.,6.5) : plane*vec2(1.6,1.2);
        float facets = scales(mesh);
        float seam = smoothstep(.075,.19,facets);
        paint *= 1.+facets;
        paint = mix(paint, vec3(.64,.36,.115), seam*.5);
        height += facets*.35;
        rough = .44;
        metalness = .36;
    } else if (plume || hair) {
        float d = abs(st.x-.5);
        float strand = plume ? st.y*32.-d*11. : plane.x*46.+.8*sin(41.*p.y+13.*p.x);
        float visible = 1.-smoothstep(.2,.52,fwidth(strand));
        float rib = .165*sin(6.28318*strand)*visible;
        if (hair && id >= 120.) {
            float locks = plane.x*23.+.39*sin(24.*p.y+13.*p.x)+.31*tooth;
            rib += .19*sin(6.28318*locks)*(1.-smoothstep(.22,.54,fwidth(locks)));
            dye += .51*wear.rgb;
        }
        if (plume) rib += .32*(1.-smoothstep(.01,.055,d))-.27*(1.-smoothstep(.035,.38,d));
        paint *= 1.+rib;
        height += .22*rib;
        reflected += rim*paint*.19;
        if (plume && (id == 72. || id == 73.)) {
            float ember = smoothstep(.46,1.,p.y+.18*tooth);
            reflected += vec3(1.,.32,.025)*ember*glow*(id == 73. ? .64 : .34);
        }
    } else if (mail || iron) {
        if (mail) {
            vec2 ring = (haven ? p.xy : plane)*vec2(61.,47.);
            float visible = 1.-smoothstep(.22,.6,max(fwidth(ring.x),fwidth(ring.y)));
            float relief = visible*(link(ring)+link(ring+.5)-.28);
            paint *= 1.+1.36*relief;
            height += .3*relief;
        }
        float y = reflect(-view,n).y + .52*tooth + speck*.083;
        float sky = smoothstep(-.16,.45,y);
        float band = pow(max(0.,1.-abs(y-.38)),11.);
        vec3 glint = gilded ? vec3(1.,.76,.4) : vec3(.78,.89,1.);
        paint *= .36 + .78*sky + .59*band;
        if (!gilded) paint *= mix(vec3(1.17,.92,.79), vec3(.85,.96,1.1),sky);
        reflected = glint*sqrt(paint)*(.021*sky+.27*band+.136*rim)*(mail ? .39 : 1.);
        rough = clamp(rough-.73*tooth-.11*speck,.25,.76);
    } else if (aura) {
        float light = clamp(dot(n,view),0.,1.);
        float core = light*light*light;
        float fire = .24*sin(66.*plane.x+sin(54.*p.y)+4.*tooth);
        reflected = paint*(.45+rim*.93+core*.88+fire)*glow;
        if (id == 29. && field == 2) {
            paint = mix(vec3(1.,.064,.003),vec3(1.,.68,.14),core);
            reflected = paint*(.8+core+fire)*glow;
        }
        rough = .28;
    }
    if ((id == 30. || id == 31.) && flesh) {
        vec3 vapour = id == 31. ? vec3(.04,.18,.84) : vec3(.32,.43,.65);
        paint *= .66+.31*sin(32.*p.y+3.*sin(13.*p.x)+16.*p.z+pigment.g*4.)+.56*pigment.g;
        reflected = rim*vapour*.38;
        rough = .53;
    }
    if ((id == 28. || id == 29.) && field == 0) {
        // Velvet catches light across the high folds, gold thread at the hem.
        float selvedge = abs(p.y-.127-.033*sin(17.*plane.x));
        float thread = (1.-smoothstep(.004,.012,selvedge))*(1.-smoothstep(.003,.019,fwidth(selvedge)));
        paint = mix(paint,vec3(.55,.29,.097),thread*.76);
        reflected = vec3(.061,.053,.106)*rim;
    }
#ifdef COMBAT_SURFACE
    // Sample one quadrant of a unit's 2048 sheet. Clamp to the current mip's
    // texel centres so brushed steel never bleeds into cloth or exposed skin.
    if (textureSize(combat_surface, 0).x == 2048) {
        vec2 cell = flesh ? vec2(0.,1.) : (iron || mail ? vec2(1.,0.)
                    : (leather || hair || plume || field == 6 ? vec2(1.) : vec2(0.)));
        vec2 uv = (face || shield || shirt || plume || membrane || (snake && field == 17))
                    ? st : plane * (flesh ? 6. : 2.3);
        float level = clamp(log2(max(.01, 1024.*max(length(dFdx(uv)),length(dFdy(uv))))),0.,9.);
        float inset = exp2(ceil(level)) / 2048.;
        vec2 local = clamp(turn_back(uv),vec2(inset),vec2(1.-inset));
        vec3 surface = textureLod(combat_surface,(cell+local)*.5,level).rgb-.5;
        dye += surface.r * (flesh ? .68 : 1.37);
        rough = clamp(rough+surface.b*(iron ? .86 : .43),.2,.96);
        height += surface.g * (flesh ? .26 : .69);
        if (aura) reflected *= 1.+surface.r*.64;
    }
#endif
    base = paint * clamp(1.+dye,vec3(.19),vec3(2.18));
}
