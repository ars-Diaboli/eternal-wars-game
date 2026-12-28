// Worn textiles, tempered metal and feather vanes in bind space. The
// atlas contains raw swatches centred on grey, plus two sRGB shield faces.
uniform sampler2D creature_livery : filter_linear_mipmap, repeat_disable;

vec3 swatch(float field, vec2 st, float lod) {
    vec2 cell = vec2(mod(field,8.0), floor(field*.125));
    vec2 edge = vec2(.5 / 128.0 * exp2(ceil(lod)));
    return textureLod(creature_livery, (cell + clamp(st, edge, 1.0-edge)) / 8.0, lod).rgb;
}

vec3 weave(float field, vec3 p) {
    vec3 du = dFdx(p);
    vec3 dv = dFdy(p);
    vec3 axis = abs(cross(du,dv));
    vec2 square = axis.y > max(axis.x,axis.z) ? p.xz : (axis.x > axis.z ? p.zy : p.xy);
    float footprint = max(length(du), length(dv));
    float level = clamp(log2(max(.01, 68.0*footprint)), 0.0, 5.0);
    return swatch(field, fract(square), level) - .5;
}

void livery_surface(vec2 uv, vec2 cloth, vec3 paint, vec3 n, vec3 view, out vec3 base,
                   out vec3 reflected, out float rough, out float metalness) {
    float row = floor((uv.x+.5)/32.0) * 16.0;
    bool haven = row == 0.0;
    int field = int(mod(uv.x+.5,32.0));
    bool armour = field == 1 || field == 13;
    bool mail = field == 5;
    bool skin = field == 10 || (haven && field == 16);
    bool gold = armour && paint.r > 1.28*paint.b;
    vec3 p = vec3(cloth, uv.y+3.0);
    vec3 tooth_position = haven ? p : vec3(.8*p.x+.6*p.y, .8*p.y-.6*p.x, p.z+.3*p.x);
    vec3 fleck = weave(row + 1.0, tooth_position*vec3(11.0, 15.0, 11.0));
    if (!haven) fleck *= .46;
    float dye = gold ? (haven ? 12.0 : 13.0) : min(float(field),15.0);
    vec3 detail = weave(row + dye, p*(mail ? vec3(4.5,2.5,4.5) : vec3(4.3,2.7,4.3)));
    rough = armour ? .39 : (mail ? .52 : (skin ? .65 : .82));
    metalness = armour ? .62 : (mail ? .48 : .0);
    reflected = vec3(0.0);
    if (!haven && field == 4) {
        // Let long hair and manes follow the fall of the coat.
        float strand = dot(p,vec3(41.,-4.,29.)) + sin(15.*p.y)*.45;
        detail = .27*detail + vec3(.075*sin(6.28318*strand)*(1.-smoothstep(.2,.52,fwidth(strand))));
    }
    if (field == 18 || field == 19) {
        // Flame and lightning stay on the skin during the strike.
        float grazing = 1.0-clamp(dot(n,view),0.,1.);
        vec3 flow = weave(row+2.,p*vec3(3.2,1.9,3.2));
        float falloff = .18 + .86*grazing*grazing + .8*max(0.,flow.g);
        if (field == 18) {
            detail = flow*.62;
            reflected = vec3(1.,.32,.014)*falloff*glow;
        } else {
            detail *= .45;
            reflected = sqrt(paint)*falloff*glow;
        }
    } else if (!haven && (field == 16 || field == 17)) {
        vec2 coil = field == 17 ? cloth*vec2(1.7,5.6) : vec2(p.x+.68*p.z,p.y);
        float facets = scales(coil);
        detail = weave(row+8., vec3(coil,0.)*vec3(4.5,3.,1.)) + vec3(facets*.85);
        rough = .42;
        metalness = .33;
        reflected = sqrt(paint)*max(0.,facets)*.42;
    } else if (!haven && field == 9) {
        // Membrane veins fan out from the hinge. Keep sparks muted at a distance.
        float vein = cloth.x*8.0+sin(7.0*cloth.y+cloth.x*3.0)*.46;
        float edge = 1.0-smoothstep(.01,.08,abs(fract(vein)-.5));
        float rim = pow(1.0-clamp(dot(n,view),0.,1.),2.);
        paint *= 1.0-.54*edge*(1.-smoothstep(.15,.55,fwidth(vein)));
        reflected = (.06 + .34*rim)*paint.bgr;
        rough = .34;
    } else if (!haven && field == 15) {
        reflected = vec3(.24,.42,.55) * pow(1.-clamp(dot(n,view),0.,1.),3.);
        rough = .23;
        metalness = .18;
    } else if (!haven && field == 6) {
        detail = weave(row+6.,p*vec3(6.,1.6,6.));
    } else if (field == 16 || field == 17) {
        float lod = clamp(log2(78.0*max(length(dFdx(cloth)),length(dFdy(cloth)))),.0,5.0);
        detail = (swatch(skin ? 10.0 : 2.0,cloth,lod) - .5)*(skin ? 1.65 : 1.4);
        fleck *= .65;
    } else if (haven && (field == 8 || field == 9)) {
        float lod = clamp(log2(105.0*max(length(dFdx(cloth)),length(dFdy(cloth)))),.0,5.0);
        vec3 crest = swatch(float(field), cloth, lod);
        paint *= pow(crest, vec3(2.2));
        detail = vec3(0.0);
    } else if (field == 11) {
        // Direction changes across the rachis. The fine barbs disappear at travel zoom.
        float d = abs(cloth.x-.5);
        float vane = cloth.y*27.0 - d*8.0;
        float visible = 1.0-smoothstep(.15,.55,fwidth(vane));
        float highlight = .22 * (1.0-smoothstep(.008,.05,d));
        float flute = .78 + highlight + .34*smoothstep(.02,.4,d);
        paint *= flute + .13 * visible * sin(6.28318*vane);
        detail = vec3(0.0);
    } else if (armour || mail) {
        vec2 face = vec2(p.x + p.z*.83, p.y - .28*p.z);
        if (mail) {
            vec2 ring = face*vec2(62.0, 46.0);
            float visibility = 1.0-smoothstep(.22,.58,max(fwidth(ring.x),fwidth(ring.y)));
            paint *= 1.0+visibility*1.35*(link(ring)+link(ring+.5)-.26);
        } else if (field == 13) {
            // Narrow chased scrolls on the steel, worn where the metal is abraded.
            vec2 scroll = face*vec2(16.0,11.0);
            vec2 q = fract(scroll)-.5;
            float curve = length(q*vec2(1.0,1.3));
            float curl = abs(curve-.28-.08*cos(atan(q.y,q.x)*3.0));
            float chasing = (1.0-smoothstep(.018,.075,curl))*(1.0-smoothstep(.11,.24,length(fwidth(scroll))));
            paint = mix(paint, vec3(.72,.36,.088), chasing * smoothstep(.1,.36,paint.g) * .78);
        }
        // Narrow reflected sky and dark ground break up rounded steel highlights.
        vec3 dir = reflect(-view, n);
        float sky = smoothstep(-.32,.42,dir.y);
        float band = pow(max(0.0,1.0-abs(dir.y-.34)),9.0);
        paint *= mix(.51,1.16,sky) + .36*band;
        vec3 glint = gold ? vec3(1.0,.73,.36) : vec3(.9,.95,1.0);
        reflected = glint * (.07*sky+.34*band) * (mail ? .26 : .78) * sqrt(paint);
        rough = clamp(rough-.5*fleck.g,.26,.74);
    }
    float strength = mail ? 3.6 : (skin ? (row == 32. ? 1.85 : .9) : (armour ? 2.4 : 2.15));
    vec3 tooth = detail*strength + fleck*(skin ? .52 : 1.66);
    base = paint * clamp(1.0+tooth,vec3(.30),vec3(1.78));
    if (field == 2) reflected += base*(haven ? 1.35 : .93)*glow;
}
