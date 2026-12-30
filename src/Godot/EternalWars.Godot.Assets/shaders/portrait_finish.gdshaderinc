// A battle sheet occupies the whole texture. Guards share a 16 by 14 atlas
// of the same sheets at mip 4. Keep both filter levels inside each region.
vec3 finish_sample(float id, vec2 origin, float side, vec2 st) {
    vec2 resolution = vec2(textureSize(combat_surface, 0));
    if (resolution.y == 1792.) {
        vec2 cell = vec2(mod(id, 16.), floor(id/16.));
        origin = 128.*cell + origin/16.;
        side /= 16.;
    }
    float span = max(length(dFdx(st)), length(dFdy(st)));
    float lod = clamp(log2(max(.01, .64*side*span)), 0., log2(side)-1.);
    float inset = .5*exp2(ceil(lod))/side;
    vec2 uv = clamp(turn_back(st), vec2(inset), vec2(1.-inset));
    return textureLod(combat_surface, (origin+uv*side)/resolution, lod).rgb-.5;
}

void portrait_finish(float id, int field, vec3 p, vec3 paint, float rim, vec3 ray,
                     out vec3 base, out vec3 reflected, out float rough, out float metallic,
                     out float spec, out float height) {
    bool haven = id < 18.;
    bool wild = id >= 56.;
    bool tree = id == 70. || id == 71.;
    bool conflux = id >= 74. && id < 88.;
    bool infernal = id >= 120. && id < 138.;
    bool undead = id >= 138. && id < 156.;
    bool marsh = id >= 174. && id < 192.;
    bool ghost = id == 155. || id == 196. || id == 197.;
    bool web = wild && field == 9;
    bool shell = wild && (field == 16 || field == 17) && !ghost;
    bool basalt = infernal && field == 14;
    bool bone = wild && (field == 8 || field == 14) && !basalt && !conflux;
    bool insect = id == 144. || id == 145. || id == 180. || id == 181. || id == 210. || id == 211.;
    bool face = haven && (field == 16 || field >= 20);
    bool shirt = haven && field == 17;
    bool shield = haven && (field == 8 || field == 9);
    bool flesh = face || field == 10;
    // Team dye follows the underlying pelt or leather in the back panels.
    bool hair = field == 4 || (id == 20. && field == 3);
    bool plume = field == 11;
    bool timber = field == 6 && !tree;
    bool hide = field == 7 || (haven && field == 14)
                || ((id == 18. || id == 130.) && field == 3);
    bool iron = field == 1 || field == 13;
    bool gold = iron && paint.r > 1.42*paint.b;
    bool mail = field == 5;
    bool stone = (!haven && !wild && field == 14) || (conflux && field == 14);
    bool frost = id == 26. || id == 27.;
    bool djinn = id == 30. || id == 31.;
    bool aura = field == 2 || (!haven && !wild && field == 15);
    bool serpent = (id == 32. || id == 33.) && field == 13;

    // The projected detail follows rest coordinates, including when a bone
    // swings across the camera. Faces, garments and vanes have dedicated UVs.
    vec2 plane = vec2(p.z-.72*p.x, -p.y+.14*p.x);
    vec2 crossgrain = vec2(p.x+.85*p.z, -p.y+.27*p.z);
    vec2 uv = plane*2.35;
    vec2 origin = vec2(0.);
    float side = 1024.;
    float sample_id = id;
    if (iron || (frost && aura)) {
        origin.x = 1024.;
        if (iron) sample_id = gold ? 50. : (haven ? 47. : (undead ? 216. : 48.));
        if (id == 213.) sample_id = id;
    } else if (flesh) {
        origin.y = 1024.;
        uv = face ? p.xy : plane*5.;
        sample_id = face ? (field == 16 ? 36. : 37.+float(field-20)) : 52.;
        if (wild) sample_id = id == 140. || id == 141. ? 215. : id;
    } else if (shell) {
        uv = field == 17 ? p.xy*vec2(2.,5.) : plane*2.08;
    } else if (bone || basalt) {
        bool skeleton = id == 138. || id == 139. || (id >= 150. && id < 154.);
        if (skeleton) origin.y = 1024.;
        else if (id != 154. && id != 155. && id != 199. && id != 134. && id != 135. && !insect) {
            side = 512.;
            origin = vec2(1536.);
        }
        uv = plane*vec2(3.35,2.06);
    } else if (web) {
        side = 512.;
        origin = vec2(1024.,1536.);
        uv = (id < 58. || marsh) ? p.xy : plane*1.63;
        if (id < 58.) sample_id = id+59.;
        else if (infernal) sample_id = 214.;
        else if (marsh) sample_id = id == 181. ? 222. : 221.;
        else if (id == 110.) sample_id = 118.;
    } else if (hair || hide || timber || plume || mail || shield) {
        side = 512.;
        origin = vec2(1024.);
        if (hair) {
            uv = vec2(plane.x*5.6+.074*sin(21.*p.y+4.*p.x), -p.y*4.1);
            sample_id = wild ? id : 46.;
        } else if (hide) {
            origin.x += 512.;
            uv = plane*4.35;
            sample_id = haven ? 41. : (id >= 120. ? 217. : 45.);
        } else if (mail) {
            origin += vec2(512.);
            // Sleeves already have joint-local axes. Wrap the collar and
            // skirt around the spine to keep the links round in front view.
            vec2 radial = vec2(p.x-.024, p.z);
            float arc = acos(clamp(radial.x/max(.0001,length(radial)),-1.,1.));
            arc *= mix(.16,.094,smoothstep(.45,.86,p.y));
            bool wrap = p.y > .29 && (id < 12. || id > 13.);
            uv = (wild ? plane : vec2(wrap ? arc : p.x, p.y))*vec2(4.65,7.15);
            sample_id = 40.;
        } else if (wild && plume) {
            origin += vec2(512.);
            uv = p.xy;
            sample_id = marsh ? 220. : (id == 168. || id == 169. ? 218. : id);
        } else {
            origin.y += 512.;
            uv = plume || shield || id == 0. ? p.xy : vec2(plane.x*3.6, -p.y*2.3);
            sample_id = plume ? (id < 16. ? id : id+37.) : 42.;
        }
    } else if (shirt) {
        uv = p.xy*vec2(.95,.74);
    } else if (tree) {
        if (field == 12) origin.y = 1024.;
        uv = vec2(plane.x*3.4+.12*sin(12.*p.y+plane.x*4.),-1.94*p.y);
    } else if ((marsh || id == 84. || id == 85.) && field == 0) {
        origin.y = 1024.;
    } else if (conflux || id == 212.) {
        uv = plane*1.62+.115*sin(8.*crossgrain.yx);
        if (field == 18) uv = vec2(plane.x*2.1+.14*sin(16.*p.y),-1.26*p.y);
    } else if (field == 18) {
        uv = plane*vec2(1.43,1.8) + .11*sin(8.*crossgrain.yx)+.065*sin(17.*plane.yx);
    }
    vec3 detail = finish_sample(id, origin, side, uv);
    // Cross the exposure on curved metal, folded cloth and skin. Keep
    // directional grain, the quill and the interlaced rings uninterrupted.
    if (side > 512. && !face && !shirt && !tree && !shell && field != 18) {
        vec2 second = crossgrain*(flesh ? 6.35 : 3.13)+vec2(.31,.77);
        detail = mix(detail, finish_sample(id, origin, side, second), .35);
    }
    if (serpent) {
        // The large scale edges are modelled on the coil and the cuirass.
        // Smaller facets break their highlight between those raised edges.
        detail = mix(detail, finish_sample(id, vec2(0.), 1024., plane*3.7), .48);
    }
    float span = max(length(dFdx(uv)), length(dFdy(uv)));
    float lod = clamp(log2(max(.01, 102.*span)), 0., 5.);
    vec4 brush = panel(sample_id, turn_back(uv), lod);
    // Sample the fine, high-pass component of another brush stroke at a
    // different scale. Stop before a stroke falls below a screen pixel.
    float grain_id = iron ? 24. : (stone ? 49. : (flesh ? 52. : 51.));
    float tooth;
    if (face || shirt || plume || shield || web || (shell && field == 17)) {
        vec2 fine = uv*vec2(3.2,3.8);
        float level = clamp(log2(max(.01, 78.*max(length(dFdx(fine)),length(dFdy(fine))))),0.,5.);
        tooth = panel(grain_id,turn_back(fine),level).a;
    } else {
        // Blend three projections by the rest triangle's area on each
        // plane. A dent on a rounded breastplate stays round at the sides.
        vec3 q = p*vec3(11.4,9.7,12.3);
        vec3 dx = dFdx(q), dy = dFdy(q);
        vec3 area = abs(cross(dx,dy));
        area *= area;
        area /= max(dot(area,vec3(1.)),1.0e-12);
        float level = clamp(log2(max(.01, 72.*max(length(dx),length(dy)))),0.,5.);
        tooth = panel(grain_id, turn_back(q.zy+.27),level).a*area.x
              + panel(grain_id, turn_back(q.xz+.48),level).a*area.y
              + panel(grain_id, turn_back(q.xy),level).a*area.z;
    }
    float grain = detail.r + (plume ? .28 : (flesh ? .5 : .9))*tooth;
    float relief = detail.g + (plume ? .32 : .97)*tooth;
    float wear = detail.b;
    // At a multisampled silhouette the pixel centre can be outside a
    // subpixel triangle. Bound extrapolated colours before the square roots.
    base = clamp(paint, vec3(0.), vec3(1.));
    rough = .8;
    metallic = 0.;
    spec = .31;
    height = .57*relief;
    reflected = vec3(0.);
    vec3 dye = .68*brush.rgb + vec3(1.45*grain);
    if (iron || mail) {
        // Cool sky, warmer ground and a broad reflected light source. Break
        // up the reflection with the drawn polish, recessed pits and oxide.
        bool worn = id == 0. || id == 2. || id == 6. || id == 24. || undead || (id >= 156. && id < 174.);
        rough = mail ? .49 : (gold ? .31 : (worn ? .445 : .355));
        rough = clamp(rough+1.38*wear-.74*relief, .22, .76);
        if (id == 213.) rough = .46 + .43*rough;
        metallic = mail ? .68 : (gold ? .84 : .78);
        float patina = mail || worn ? 1. : (gold || id == 17. ? .62 : .78);
        float horizon = ray.y + patina*(.95*relief + .39*brush.a);
        float sky = smoothstep(-.22,.52,horizon);
        float width = .042+.27*rough;
        float band = exp(-pow(abs(horizon-.42)/width, 2.));
        float polish = 1.-rough;
        vec3 tint = gold ? vec3(1.,.72,.34) : vec3(.8,.89,1.);
        vec3 light = mix(vec3(1.12,.85,.67), vec3(.88,.96,1.11), sky);
        base *= light*(.63+.55*sky);
        if (gold) base *= vec3(1.18,1.,.87);
        if (id == 17. && !gold) base *= vec3(1.23,1.12,.95);
        if (id == 24.) base *= vec3(1.06,.92,.82);
        if (wild && id < 70.) base *= gold ? vec3(1.08,1.04,.94) : vec3(.96,1.06,1.12);
        if (id == 213.) {
            // Brushed pale gold. Keep the recessed mechanical parts dark.
            base *= vec3(.96,1.17,1.62);
            tint = vec3(.83,.71,.52);
            patina = .73;
            polish *= .62;
        }
        if (infernal) base *= vec3(1.09,.84,.77);
        if (mail) base *= vec3(1.24,1.18,1.13);
        float rust = smoothstep(.055,.24,wear-.28*grain);
        if (id == 24.) {
            float visor = smoothstep(1.035,1.076,p.y)*(1.-smoothstep(.049,.084,abs(p.z)));
            rust *= 1.-.94*visor;
            patina *= 1.-.49*visor;
        }
        base *= mix(vec3(1.), vec3(1.08,.72,.56), rust*(worn ? .84 : .32));
        if (undead) base *= mix(vec3(1.),vec3(.46,.93,.87),rust*.79);
        reflected = sqrt(base)*tint*(.085*sky + polish*(.52*band+.25*rim))*(mail ? .44 : 1.);
        height = patina*((mail ? .92 : 1.21)*relief + .36*brush.a);
        dye = patina*(1.18*brush.rgb + vec3((mail ? 3.4 : 2.05)*grain));
        if (id == 69. && field == 1) {
            // The ivory above the Unicorn's horn ferrule is satin, not metal.
            float ivory = smoothstep(1.09,1.15,p.y);
            metallic *= 1.-ivory;
            rough = mix(rough,.61,ivory);
            reflected *= 1.-.81*ivory;
            dye *= 1.-.65*ivory;
        }
    } else if (flesh) {
        // Colour in the shallow layers is much broader than pore relief.
        // Preserve the painted lip, lid, knuckle and under-eye shadows.
        bool warm = haven || (id >= 18. && id < 22.) || id == 28. || id == 29.
                    || (wild && id < 68.) || (id >= 160. && id < 174.) || id == 207. || id == 209.;
        vec3 flush = warm ? vec3(1.04,.59,.39) : vec3(.52,.72,.97);
        dye = .85*brush.rgb + 1.31*grain*flush;
        height = .32*relief;
        rough = .63+.95*wear;
        spec = .34;
        if (warm) base *= vec3(1.02,.94,.89);
        if (id == 18. || id == 19.) base *= vec3(.94,.8,.67);
        reflected = sqrt(base)*flush*(.009+.104*rim);
        if (wild) {
            dye = .72*brush.rgb+grain*flush*1.7;
            height = .51*relief;
            if (id >= 156. && id <= 173.) {
                base *= vec3(.91,.81,.71);
                height += .34*detail.g;
                dye += .68*grain;
            }
            if (id == 92. || id == 93.) base *= vec3(.81,.73,.71);
            if (infernal || id == 203. || id == 204. || id == 212.) {
                // Charred patches stay matte. The creases and raised skin
                // catch firelight at the edges of the larger muscle groups.
                float charred = smoothstep(.024,.18,wear-.43*detail.r);
                bool demon = id != 128. && id != 129.;
                if (demon) {
                    base *= mix(vec3(.94,.89,.84),vec3(.49,.43,.42),charred);
                    if (id == 123.) base *= vec3(.79,.62,.75);
                    dye += 1.12*grain+.72*brush.rgb;
                    rough = .53+.21*charred+.74*wear;
                    height = .93*relief+.24*brush.a;
                }
                reflected += vec3(.19,.052,.014)*rim;
                if (id == 212.) {
                    float fire = finish_sample(id, vec2(0.),1024.,plane*1.61).r;
                    reflected += vec3(.81,.168,.006)*smoothstep(.067,.32,fire)*glow;
                }
            }
            if (undead) {
                base *= mix(vec3(1.,.96,.87),vec3(.69,.62,.56),smoothstep(.02,.23,wear));
                rough = .67+wear;
            }
        }
        if (djinn) {
            vec3 haze = finish_sample(id, vec2(0.), 1024., plane*1.52);
            base *= .81+1.94*haze.r;
            reflected += sqrt(base)*(.09+.45*rim)*(.66+1.7*haze.r);
            height += .22*haze.g;
        }
    } else if (hair || plume) {
        dye = .57*brush.rgb+vec3((plume ? 1.65 : 2.17)*grain);
        rough = (plume ? .66 : .51)+.95*wear;
        height = (plume ? .36 : .5)*relief;
        if (plume) {
            base *= mix(.88,1.16,clamp(p.y,0.,1.));
            if (id == 17.) base = mix(base,vec3(dot(base,vec3(.3,.59,.11))),.51)*vec3(1.29,1.23,1.19);
        }
        float sheen = pow(max(0.,1.-abs(ray.y-.36+.5*relief)),6.);
        reflected = sqrt(base)*(.115*rim+.051*sheen);
        // Keep grazing highlights from tracing a hard white line along
        // the manticores' manes, Mammoth coat and Jungle Terror spine.
        if (hair && (id == 100. || id == 101. || id == 202. || id == 206.)) {
            rough = .86+.36*wear;
            spec = .09;
            reflected *= .62;
        }
        if (plume && (id == 72. || id == 73.)) {
            float ember = smoothstep(.3,1.,p.y+.86*grain);
            base *= vec3(.96,.69,.65);
            reflected += vec3(1.,.34,.032)*ember*glow*(id == 73. ? .58 : .34);
        }
    } else if (web) {
        // Thin vanes transmit the colour of the wing. The root and the
        // raised ribs stay darker even at grazing angles.
        bool fae = id < 58. || id == 110. || id == 181.;
        float thin = smoothstep(-.19,.24,detail.r+.35*detail.g);
        base *= (fae ? .71 : .54)+.49*thin;
        if (infernal) base *= vec3(1.13,.77,.62);
        height = .62*detail.g+.16*tooth;
        dye = vec3(1.49*detail.r)+.66*brush.rgb;
        rough = (fae ? .38 : .59)+wear;
        reflected = sqrt(base)*(.026+rim*.16+.12*thin)*(fae ? 1.26 : .56);
        if (id < 58.) {
            float edge = smoothstep(.445,.496,abs(p.x-.5));
            base = mix(base,vec3(.68,.4,.12),.76*edge);
        }
        if (infernal) reflected += vec3(.21,.045,.009)*thin*(rim+.09);
    } else if (shell || (insect && bone)) {
        // The narrow glint follows the raised scutes. Wet reptiles pick up
        // more of the sky than dry dragon hide and hammered golden scales.
        float bevel = smoothstep(.038,.19,detail.g-.33*wear);
        float band = pow(max(0.,1.-abs(ray.y-.42+.43*relief)),12.);
        metallic = id == 107. || id == 113. ? .55 : (insect ? .24 : .095);
        rough = (marsh || insect ? .39 : .5)+wear-.115*bevel;
        height = .83*detail.g+.29*tooth;
        dye = .69*brush.rgb+vec3(2.06*detail.r+.65*tooth);
        vec3 sky = mix(vec3(.63,.81,1.),vec3(1.,.74,.32),metallic);
        reflected = sqrt(base)*sky*(.16*rim+.15*bevel+band*(marsh ? .25 : .13));
        if (id == 92. || id == 93.) base *= vec3(.61,.55,.57);
        if (id == 108. || id == 114.) base *= vec3(.68,.64,.59);
        if (id == 113.) base *= vec3(1.11,1.04,.91);
    } else if (bone) {
        rough = .67+wear;
        dye = .82*brush.rgb + vec3(1.91*grain);
        height = .79*relief;
        base *= mix(vec3(1.,.99,.96),vec3(.67,.58,.47),smoothstep(.035,.24,wear));
        reflected = sqrt(base)*.078*rim;
    } else if (tree && field != 3) {
        float moss = smoothstep(.041,.21,wear-.43*relief);
        if (field == 6) {
            base *= mix(vec3(1.03,.96,.81), vec3(.62,.85,.49), moss);
            height = 1.36*detail.g+.38*tooth;
            dye = .63*brush.rgb+vec3(2.28*detail.r+.61*tooth);
            rough = .85+.73*wear;
        } else {
            base *= vec3(1.09,1.24,.8);
            reflected = sqrt(base)*vec3(.19,.29,.066)*(.23+rim);
        }
    } else if (basalt || (stone && conflux)) {
        float fissure = smoothstep(.08,.27,-detail.g+.36*wear);
        base *= vec3(.86,.82,.75);
        height = 1.26*relief;
        dye = .9*brush.rgb+vec3(1.83*grain);
        rough = .79+wear;
        reflected = vec3(1.,.19,.026)*fissure*(basalt ? .64 : .1)*glow;
    } else if (stone) {
        bool obsidian = id == 23.;
        height = 1.13*relief;
        rough = (obsidian ? .36 : .79)+1.2*wear;
        dye = .81*brush.rgb+vec3(2.07*grain);
        reflected = sqrt(base)*vec3(.56,.71,1.)*rim*(obsidian ? .39 : .12);
    } else if (wild && field == 15) {
        float facet = smoothstep(.03,.24,detail.g+.16*rim);
        vec3 ice = id == 78. ? vec3(.08,.83,.76) : vec3(.49,.81,1.);
        rough = .27+.68*wear;
        height = .46*relief;
        dye = vec3(1.65*detail.r)+.56*brush.rgb;
        reflected = ice*(.041+.26*rim+.18*facet);
    } else if (wild && (field == 18 || field == 19 || ((id == 76. || id == 77.) && field == 0))) {
        float core = smoothstep(-.17,.23,detail.r+.4*detail.g);
        float strand = smoothstep(.038,.24,detail.g+.046*tooth);
        rough = .46+.75*wear;
        height = .27*relief;
        dye = vec3(1.78*detail.r);
        base *= .58+.64*core;
        if (field == 18) {
            vec3 fire = mix(vec3(.76,.055,.003),vec3(1.,.59,.05),core);
            base = mix(base,fire,.52);
            reflected = fire*(.08+.47*rim+.47*strand)*glow;
            if (id == 212.) {
                float coal = smoothstep(.12,.78,core);
                base *= .19+.72*coal;
                reflected *= .28+1.6*coal;
            }
        } else {
            reflected = sqrt(base)*(.065+.44*rim+.38*strand)*glow;
        }
    } else if (field == 18) {
        vec3 mist = id == 31. ? vec3(.095,.21,.92) : vec3(.42,.49,.63);
        float crest = smoothstep(-.085,.25,detail.r+.2*rim);
        base *= .42+.68*crest;
        dye = vec3(1.89*detail.r+.34*tooth);
        reflected = mist*crest*(.18+.48*rim);
        height = .34*detail.g;
    } else if (aura) {
        float core = pow(1.-pow(rim,1./2.7),3.);
        if (id == 29. && field == 2) base = mix(vec3(1.,.072,.004),vec3(1.,.65,.13),core);
        if (id == 74. || id == 75.) {
            base = mix(vec3(.72,.36,.076),vec3(1.,.87,.67),.4+.55*core+.75*detail.r);
            // Preserve the Wisp's darker pearl shell beneath the gold orbits.
            if (id == 74.) base *= clamp(.18 + 2.45 * paint.r, .22, 1.);
        }
        reflected = base*(.48+.85*rim+.9*core+1.17*grain)*glow;
        if (id == 74. || id == 75.) reflected *= .65+.32*core;
        rough = .26+.6*wear;
        height = .28*relief;
    } else if (hide || timber || shield) {
        if (shield) base *= pow(swatch(float(field),p.xy,lod),vec3(2.2));
        rough = (hide ? .58 : .67)+1.12*wear;
        height = .73*relief;
        dye = .64*brush.rgb + vec3(1.86*grain);
        base *= vec3(.99,.88,.81);
        reflected = sqrt(base)*rim*.065;
    } else {
        // Raised supplementary threads take a warmer highlight than the
        // ground weave. Keep the team's colours on heraldic insets.
        bool velvet = id == 28. || id == 29.;
        bool linen = haven && field != 3;
        rough = (velvet ? .69 : .84)+wear;
        spec = .25;
        if (linen) base *= vec3(1.05,.97,.87);
        if (wild && id < 66. && field == 0) base *= vec3(1.21,1.07,.83);
        if (id == 149. && field == 0) base *= vec3(.73,.8,.75);
        if (velvet && field == 0) base *= vec3(.74,.87,1.28);
        if (id == 8. && field == 15) base *= vec3(.81,.94,1.03);
        float thread = smoothstep(.043,.19,relief-wear);
        vec3 silk = frost ? vec3(.71,.91,1.) : vec3(1.,.76,.45);
        reflected = sqrt(base)*(rim*(velvet ? .22 : .091)+silk*thread*(velvet ? .14 : .048));
        dye = 1.19*brush.rgb+vec3(1.95*grain);
        height = .91*relief+.35*brush.a;
        if (shirt) {
            float pull = (p.x-.48)*(3.45+3.*p.y)+.16*sin(p.x*11.+p.y*5.);
            float fold = pow(.5+.5*sin(6.28318*pull),3.);
            float gather = (.11-.35*fold)*smoothstep(.0,.68,p.y);
            dye += gather;
            height += gather;
        } else if (linen && field == 0) {
            float dust = 1.-smoothstep(.06,.34,p.y+.13*grain+.022*sin(26.*plane.x));
            base *= mix(vec3(1.),vec3(.86,.76,.62),dust);
        }
        if (field == 3) {
            dye *= .4;
            if (id == 25.) {
                // Follow the three straight bevels of the back inlay in
                // rest space so its brass frame moves with the cuirass.
                float half_width = min(.77*(.979-p.y), min(.61*(p.y-.674), .044+.194*(p.y-.746)));
                float inset = half_width-abs(p.z);
                float brass = 1.-smoothstep(.005,.010,inset);
                base *= .58+.42*smoothstep(.011,.018,inset);
                base = mix(base,vec3(.39,.20,.067),brass);
                metallic = brass*.78;
                rough = mix(.62,.38,brass);
                height += brass*.24;
            }
        }
    }
    if (ghost && !iron && !aura && field != 3) {
        vec3 moonlight = id == 155. || id == 196. ? vec3(.28,.62,.67) : vec3(.44,.49,.59);
        float wisp = smoothstep(-.17,.23,detail.r+.54*detail.g);
        reflected += moonlight*(.031+rim*(.25+.29*wisp))*glow;
        base *= .67+.47*wisp;
    }
    base *= clamp(1.+dye,vec3(.21),vec3(1.98));
    rough = clamp(rough,.18,.96);
}
