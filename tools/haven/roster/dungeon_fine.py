"""Bind-space fittings for the dark court and the other creatures of the deep."""
from math import cos, sin, tau

import numpy as np

from roster.academy_detail import face, hoop
from skin import (BELT, BOOT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  PALE, SIDES, STEEL, TEAM, WOOD, X, Y, Z, blend, colour, curved_sections,
                  unit, v)

INK, SLATE, PLATE, EDGE = '211d29', '675d70', '40374e', 'b5aaa8'
ELF, VIOLET, IRIS, BLOOD = 'd8c8d4', '703b8a', 'd05fec', '83213a'
BONE, MOUTH, SILVER = 'dfc99e', '321428', 'dfd9d4'
LEATHER, SCALES, SKIN, POLISH = 7, 8, 10, 13


def sweep_frames(path, guide=None):
    """Transport a ring through the compound bends in the tails and horn tips."""
    u = guide
    for i, p in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        if u is None or abs(np.dot(axis, u)) > .996:
            u = Z if abs(axis[2]) < .9 else X
        u = unit(u-axis*np.dot(axis, u))
        yield p, u, np.cross(axis, u)


def close(m, start, n):
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def cord(m, bone, path, radii, paint, finish=CLOTH, n=10, tip=None, guide=None, steps=3):
    """A closed, continuously shaded, optionally flattened strand."""
    sections = [(p, r, r) if np.isscalar(r) else (p, *r)
                for p, r in zip(path, radii, strict=True)]
    smooth = curved_sections(sections, steps, paint)
    first = len(m.xyz)
    base = colour(paint)
    tint = colour(tip or paint)
    for i, (p, u, w) in enumerate(sweep_frames([row[0] for row in smooth], guide)):
        a, b = smooth[i][1:3]
        t = i/(len(smooth)-1)
        dye = (1-t)*base+t*tint
        for j in range(n):
            angle = tau*j/n
            m.point(bone, p+a*cos(angle)*u+b*sin(angle)*w, dye, finish)
        if i:
            m.join(first+(i-1)*n, n)
    close(m, first, n)


def muscle(m, bone, a, b, rx, rz, paint, finish, guide=Z, n=14, edge=None):
    d = unit(b-a)
    if abs(np.dot(d, guide)) > .975:
        guide = Y if abs(d[1]) < .9 else X
    m.loft(bone, paint, [(a+(b-a)*t, rx*r, rz*r, edge if edge and t > .76 else paint)
                         for t, r in ((0,.17),(.069,.51),(.23,.87),(.46,1),(.67,.935),
                                      (.87,.661),(.961,.34),(1,.11))],
           n, finish, d, guide, smooth=2)


def cabochon(m, bone, p, normal, size, metal=EDGE, jewel=None):
    d = unit(normal)
    guide = Y if abs(d[1]) < .9 else X
    m.loft(bone, metal, [(p+h*size*d, r*size, r*size, col) for h, r, col in
            [(-.41,.84,INK),(-.12,1,metal),(.13,1.04,metal),(.23,.92,SILVER),
             (.26,.78,metal),(.31,.77,INK if jewel else metal)]], 12, POLISH, d, guide)
    m.loft(bone, jewel or metal, [(p+h*size*d, r*size, r*size) for h,r in
           ((.26,.71),(.45,.7),(.78,.32))], 6 if jewel else 12, LIGHT if jewel else POLISH, d, guide)


def leaf(m, bone, a, b, width, normal, base, tip, finish=POLISH, bend=.45, border=False):
    """A fluted, convex blade or projecting overlapping scale with a rolled edge."""
    d = unit(b-a)
    u = unit(np.cross(normal, d))
    w = np.cross(d, u)
    first = len(m.xyz)
    rows = ((0,.18),(.083,.61),(.25,.953),(.39,1),(.56,.91),(.72,.72),(.91,.28),(1,.019))
    for k, (t, r) in enumerate(rows):
        p = a+t*(b-a)+w*(bend*width*4*t*(1-t))
        for j in range(10):
            angle = tau*j/10
            edge = cos(angle)
            relief = sin(angle)
            dye = tip if (border and abs(edge) > .89) or t >= .91 else base
            m.point(bone, p+max(.00024,r*width)*(edge*u+relief*(.37 if relief > 0 else .19)*w), dye, finish)
        if k:
            m.join(first+(k-1)*10, 10)
    close(m, first, 10)


def wrap(m, bone, a, b, radius, end, paint=INK, edge=EDGE, finish=LEATHER, n=18):
    d = unit(b-a)
    u = Z if abs(d[2]) < .9 else X
    m.loft(bone, paint, [(a+t*(b-a), ((1-t)*radius+t*end)*r, ((1-t)*radius+t*end)*r, dye)
           for t, r, dye in [(0,.92,INK),(.034,1.04,edge),(.12,1.03,edge),(.146,.992,paint),
                             (.844,.992,paint),(.918,1.044,edge),(.971,1.033,edge),(1,.92,INK)]],
           n, finish, d, u)


def fingers(m, bone, palm, s, axis, paint, size=1, finish=LEATHER):
    """Opposed thumb and four curled digits centred on a haft or a bow."""
    d = unit(axis)
    out = unit(s*Z-d*np.dot(d, s*Z))
    up = np.cross(out, d)*s
    def at(x, y, z):
        return palm+size*(x*d+y*up+z*out)
    muscle(m, bone, at(-.041,.014,.006), at(.039,.017,.007), .031*size, .029*size,
           paint, finish, out)
    for j in range(4):
        x = .019*(j-1.5)
        path = [at(x,y,z) for y,z in ((.028,.013),(.017,.033),(-.008,.038),
                                      (-.031,.023),(-.032,-.005),(-.019,-.026),(.001,-.029))]
        cord(m, bone, path, size*np.array([.011,.012,.011,.01,.009,.009,.006]),
             paint, finish, 9, guide=d)
        for k in (1, 3):
            muscle(m, bone, path[k-1], path[k+1], .011*size, .012*size, paint, finish, d, 8)
    path = [at(.02,.037,-.009), at(.042,.022,-.021), at(.047,-.004,-.027),
            at(.033,-.027,-.022), at(.011,-.033,-.012)]
    cord(m, bone, path, size*np.array([.019,.017,.014,.013,.008]), paint, finish, 10)


def court_face(m, head, p, flesh, elf, mask, hood, helm):
    # Share the anatomical face surface with the Academy. Keep the low hood,
    # high cheek, long swept ear and cold pigments particular to the dark court.
    feminine = not (mask or 'raider' in m.name)
    tone = ('bcb2bf' if mask else 'cdbecd') if elf else flesh
    start = len(m.xyz)
    face(m, head, p-.005*Y, tone, '463044' if mask else PALE if elf else flesh, feminine, 1.24, False)
    # Keep the inset iris and sculpted brow on the face surface. Stretch the
    # outer canthus up into a narrow temple and hollow beneath the cheekbone.
    pts = np.array(m.xyz[start:])
    dye = np.array(m.colours[start:])
    x,y,z = ((pts-p+.005*Y)/.00124).T.copy()
    side = abs(z)
    front = np.clip((x-10)/29,0,1)
    cheek = front*np.exp(-((y+6)/9)**2-((side-32)/13)**2)
    hollow = front*np.exp(-((y+22)/10)**2-((side-32)/12)**2)
    arch = front*np.exp(-((y-10)/13)**2-((side-34)/13)**2)
    pts[:,0] += .0019*cheek-(.0016 if feminine else .003)*hollow
    pts[:,1] += .0033*arch
    pts[:,2] *= 1+.038*cheek-.041*hollow
    dye *= (1-.105*hollow-.29*arch)[:,None]
    # Replace the spirit's lip pigment with a tapered contour. The upper
    # vermilion peaks on either side of the philtrum, the lower one rolls
    # into the crease above the chin.
    seam = -32-.004*side**2+.32*np.sin(z*.18)
    h = y-seam
    width = np.clip(1-(side/15.8)**2,0,1)
    peak = np.exp(-((side-4.1)/3.7)**2)
    upper = np.exp(-((h-1.6-.61*peak)/1.9)**2)
    lower = np.exp(-((h+2.35)/2.31)**2)
    split = np.exp(-(h/1.03)**2)
    influence = front*width
    pts[:,0] += .00124*influence*(.86*upper+1.12*lower-1.06*split)
    clear = np.clip((x-42)/10,0,1)*np.clip((25-side)/6,0,1)*np.clip((11-abs(y+32))/3,0,1)
    tint = colour('995d70' if elf else '995562' if flesh=='dfabc1' else '825437')
    local = colour(tone)*(1-.14*np.exp(-((h+5.9)/2.3)**2)*width)[:,None]
    cover = width**.53*np.clip(upper+.91*lower+.75*split,0,1)
    local += (tint*(.81+.38*lower)[:,None]-local)*cover[:,None]
    local *= (1-.74*split*width**.35)[:,None]
    dye += clear[:,None]*(local-dye)
    # The neck skin is weighted to both the spine and the skull. Flare
    # the base over the cuirass at the clavicles and narrow the throat.
    if feminine:
        neck = np.array([b[1]==head for b in m.bones[start:]])
        t = np.clip((pts[neck,1]-.91)/.106,0,1)
        flare = np.exp(-((t-.05)/.31)**2)
        pts[neck,2] *= .79+1.09*flare+.21*t*t
        pts[neck,0] = .009+(pts[neck,0]-.009)*(.84+.53*flare+.15*t)
    iris = (x>56)&(((side-20.6)/3.3)**2+((y-6.1)/2.3)**2<1)&(dye[:,2]>.049)&(dye[:,0]<.4)
    dye[iris] *= [2.4,.72,1.52] if elf else [5.4,1.3,.21]
    m.xyz[start:] = list(pts)
    m.colours[start:] = list(np.clip(dye,0,1))
    for s in SIDES:
        side = s*Z
        if elf:
            # Cup of the ear lies behind its raised helix and forward tragus.
            tip = p+v(-.073,.056,.153*s)
            a = p+v(.014,-.028,.06*s)
            leaf(m, head, a, tip, .023, X+.7*side, '855e71', ELF, SKIN, .18)
            cord(m, head, [a, p+v(.011,.005,.076*s), p+v(-.028,.025,.113*s), tip,
                 p+v(-.036,.01,.123*s), p+v(-.013,-.019,.096*s), a-.006*X],
                 [.011,.008,.006,.001,.005,.007,.006], flesh, SKIN, 9)
            if not hood:
                hoop(m, head, a-.012*Y, Y, X+.3*side, .013, .002, EDGE)
        if not mask and not helm and elf:
            for j in range(6):
                a = p+v(.051-.011*j, .046-.005*j, .045*s)
                cord(m, head, [a, a+v(-.016,.005,.017*s), a+v(-.05,-.036,.023*s),
                     a+v(-.106,-.112,.056*s), a+v(-.143,-.203+.026*j,.07*s)],
                     [.002,.006,.007,.004,.0003], STEEL, FUR, 7, PALE)
    if mask:
        m.loft(head, INK, [(p+v(.018,-.115),.052,.064),(p+v(.02,-.079),.078,.071,PLATE),
               (p+v(.018,-.049),.086,.072),(p+v(.018,-.018),.076,.071)], 28, LEATHER, smooth=3)
        for s in SIDES:
            for j in range(4):
                cord(m, head, [p+v(.101,-.025-.021*j), p+v(.085,-.028-.019*j,.041*s),
                     p+v(.056,-.017-.023*j,.066*s), p+v(-.011,-.021-.019*j,.079*s)],
                     [.003,.005,.005,.002], SLATE if j==0 else PLATE, LEATHER)
    if hood:
        # The opening is a returned, lined edge. Its lower half projects
        # forward into the cowl while the forehead sits under the peak.
        n = 48
        start = len(m.xyz)
        for i, (dx,r,col) in enumerate([(-.156,.027,INK),(-.104,.097,PLATE),(-.041,.127,INK),
                (.021,.124,PLATE),(.062,.119,INK),(.068,.113,SLATE),(.07,.109,INK),
                (.061,.104,INK),(.016,.099,INK)]):
            for j in range(n):
                t = tau*j/n
                h = cos(t)
                sag = max(0,-h)
                point = p+v(dx+max(0,h)**3*.043*i/8-.015*sag, r*h-.059*sag,
                            r*sin(t)*(.89+.41*sag))
                m.point(head, point, col, CLOTH)
            if i:
                m.join(start+n*(i-1), n)
        close(m,start,n)
        for s in SIDES:
            for i in range(5):
                a = p+v(.059,.046-.006*i,(.037+.007*i)*s)
                cord(m, head, [a, a+v(.007,-.021,.014*s), a+v(-.009,-.058,.026*s),
                     a+v(.004,-.089-.008*i,.022*s)], [.002,.006,.006,.0005], PALE, FUR, 7, STEEL)
    elif helm:
        m.loft(head, PLATE, [(p+v(-.024,.013),.111,.089,EDGE),(p+v(-.024,.041),.108,.092),
               (p+v(-.031,.089),.078,.061,SLATE),(p+v(-.044,.109),.039,.028,EDGE)],
               32, POLISH, smooth=3)
        for s in SIDES:
            for i in range(3):
                leaf(m, head, p+v(.066-.033*i,.035,.038*s), p+v(-.066-.044*i,.104,.09*s),
                     .027, Y+s*Z, PLATE, EDGE, border=True)
    return head


def cloak(m, bone, origin, hem, outside, lining, width):
    # Two linked surfaces with a narrow turned hem, compression folds at
    # the shoulders and a torn, irregular lower edge.
    n, rows = 90, 37
    first = len(m.xyz)
    for k in range(rows):
        t = k/(rows-1)
        for j in range(2*n):
            outer = j < n
            u = (j if outer else 2*n-1-j)/(n-1)*2-1
            r = (width*(1-t)+.137*t)
            phase = 16*u + .81*sin(t*4.3+2*u)
            y = (1-t)**5*(.07*u*u-.039*abs(sin(17*u))**4+.021*cos(14*u)-.015*sin(54*u))
            x = .079*u*u-.036-.082*t*(1-t)+.022*cos(phase)+.008*sin(phase*2)-.009*sin(t*17)*u
            p = (1-t)*hem+t*origin+v(x+(-.006 if outer else .006),y,r*u)
            paint = outside if outer else lining
            m.point(bone, p, colour(paint)*(.88+.21*sin(phase)), CLOTH)
        if k:
            m.join(first+(k-1)*2*n, 2*n)
    last = len(m.xyz)-2*n
    for i in range(n-1):
        for start in (first,last):
            a,b = start+i,start+2*n-1-i
            for tri in ((a,b,a+1),(b,b-1,a+1)):
                m.tris.append(tri if start==first else tri[::-1])


def quiver(m, a, b, short, full):
    d = unit(b-a)
    trim = EDGE if short else 'b98963'
    wrap(m, 0, a, b, .053,.064, BOOT, trim)
    for i in range(3):
        q = a+(.12+.331*i)*(b-a)
        wrap(m, 0, q, q+.018*d, .059+.004*i,.059+.004*i, BELT, trim)
    if not short:
        cabochon(m, 0, .45*a+.55*b+.059*Z, Z, .022, BRONZE, IRIS)
    for i in range(11 if full else 5 if short else 8):
        r = i*tau/(11 if full else 5 if short else 8)
        f = unit(d+v(.126*cos(r),0,.121*sin(r)))
        root = b+v(.044*cos(r),-.023,.044*sin(r))
        tail = root+f*(.143 if short else .216+.019*cos(2*r))
        m.tube(0, WOOD, root, tail, .0055, n=8, finish=6)
        for s in SIDES:
            leaf(m, 0, tail-.089*f, tail+.006*f+s*.013*X, .011, Z, PLATE if short else VIOLET,
                 PALE if short else 'b85594', FUR, .14)


def boot(m, thigh, shin, shoe, hip, knee, ankle, s, witch):
    elite = m.name in ('stalker', 'shadow-matriarch')
    edge = EDGE if elite else '746678'
    side = Z*s
    m.loft(thigh, PLATE, [(knee-.029*Y,.031,.033,INK,blend(thigh,shin,.6)),
           (knee-.013*Y,.047,.044,INK,blend(thigh,shin,.43)),
           (knee+.015*Y,.054,.049), (.69*knee+.31*hip+.009*X,.064,.057),
           (.47*knee+.53*hip+.009*X,.074,.065), (.21*knee+.79*hip,.079,.075),
           (hip,.081,.076,INK), (hip+.041*Y,.079,.073,INK)], 28, LEATHER)
    m.loft(shin, INK, [(ankle-.021*Y,.041,.039), (ankle+.027*Y,.039,.037),
           (.72*ankle+.28*knee,.037,.036), (.52*ankle+.48*knee-.009*X,.049,.043),
           (.35*ankle+.65*knee-.013*X,.058,.053,PLATE), (.12*ankle+.88*knee-.01*X,.051,.047),
           (knee,.054,.048), (knee+.025*Y,.05,.05,SLATE)], 24, LEATHER, smooth=3)
    m.loft(shoe, INK, [(ankle+v(.045,-.077),.096,.049), (ankle+v(.048,-.068),.103,.051),
           (ankle+v(.048,-.061),.101,.051,edge), (ankle+v(.048,-.043),.089,.046,PLATE),
           (ankle+v(.026,-.028),.071,.043), (ankle+.008*Y,.047,.041),
           (ankle+.024*Y,.039,.04)], 22, LEATHER, smooth=3)
    if elite or witch:
        leaf(m, shin, knee+.064*Y+.041*X, ankle+.043*X, .051, X, SLATE, INK, border=True)
        for t in SIDES:
            cord(m, shin, [knee+v(.055,.042),knee+v(.036,.024,.044*t),
                 knee+v(-.009,.013,.055*t), knee+v(-.053,.026,.008*t)],
                 [.005,.006,.005,.002],edge,METAL)
            leaf(m, shoe, ankle+.013*Y+.021*X, ankle+v(.148,-.041,.019*t),.034,
                 Y+.54*t*Z,PLATE,edge,border=True)
        for j in range(3):
            a = (.102+.247*j)*knee+(.898-.247*j)*ankle
            leaf(m,shin,a+v(.046,-.024),a+v(-.043,.051,.062*s),.024,X+side,PLATE,edge,border=True)
        cabochon(m,shin,knee+v(.062,.014),X,.009,edge)
    else:
        for j in range(7):
            a = (.051+.119*j)*knee+(.949-.119*j)*ankle
            b = a+.108*(knee-ankle)+.008*X*(-1)**j
            r = .044+.014*sin(.39*j)
            wrap(m,shin,a,b,r,r+.001,'463944','5c524c')
            for t in SIDES:
                cord(m,shin,[a+v(.048,0,t*.014), a+v(.05,.013), b+v(.041,0,-t*.023)],
                     [.002,.003,.002],'8f7664',LEATHER,6,steps=1)


def cuirass(m, chest, witch, medusa, elite, flesh):
    trim = 'bf936b' if medusa else EDGE if elite else '8e7871'
    surface = '674d43' if medusa else PLATE
    mat = POLISH if elite or witch else LEATHER
    # Straps and the boning of the corset follow the ribcage around to the back.
    for s in SIDES:
        side = s*Z
        if witch or medusa:
            muscle(m, chest, v(.079,.746,.052*s),v(.071,.873,.074*s),.075,.068,
                   surface,mat,side,n=24)
            cord(m,chest,[v(.131,.801),v(.144,.832,.057*s),v(.099,.858,.118*s),
                 v(.034,.88,.15*s),v(-.084,.859,.117*s)],
                 [.007,.007,.006,.008,.003],trim,METAL)
            for i in range(5):
                a = .218+.46*i
                d = v(cos(a),0,s*sin(a))
                cord(m,chest,[v(0,.558)+v(.114,0,.142)*d,
                     v(-.005,.657)+v(.088,0,.098)*d, v(0,.738)+v(.106,0,.123)*d,
                     v(.023,.8)+v(.109,0,.151)*d],
                     [.006,.005,.006,.004],SLATE if witch else BOOT,mat)
            if medusa:
                for i in range(7):
                    y = .604+.036*i
                    for j in range(5):
                        a = (j+.5*(i%2)+.18)*.383
                        d = v(cos(a),0,s*sin(a))
                        x = .09+.045*((y-.652)/.17)**2
                        p = v(.003,y)+v(x,0,x*1.21)*d
                        leaf(m,chest,p+.027*Y,p-.024*Y+.007*d,.021,d,'695247',trim,METAL,.24)
            else:
                leaf(m,chest,v(-.121,.938,.083*s),v(-.06,1.077,.129*s),.054,side,
                     PLATE,EDGE,border=True)
                cord(m,chest,[v(.029,.917,.137*s),v(-.019,.971,.133*s),
                     v(-.061,1.061,.132*s)], [.006,.005,.002],EDGE,METAL)
        else:
            for i in range(5):
                a = v(.094+.013*i,.638+.036*i,.008*s)
                cord(m,chest,[a,a+v(-.019,.021,.081*s),a+v(-.084,.058,.119*s)],
                     [.005,.006,.003],SLATE,LEATHER)
            # Diagonal baldric lies outside the three plated tassets.
            cord(m,chest,[v(.012,.566,-.132*s),v(.093,.653,-.059*s),v(.115,.752,.009*s),
                 v(.099,.837,.092*s),v(.011,.917,.145*s),v(-.104,.858,.093*s)],
                 [(.021,.009)]*6,'65514a',LEATHER,10,guide=Z)
            for j in range(5):
                a = v(.101-.022*j,.863+.017*j,.018*s)
                leaf(m,chest,a,a+v(-.129,-.099+.008*j,.213*s),.041,X+.6*Y,
                     PLATE,SLATE if elite else INK,CLOTH,.65)
        # Riveted belt with a separate lower strap and short hinged skirts.
        for i in range(7):
            a = (.5+i)*tau/15
            p = v(.118*cos(a),.541+.013*cos(2*a),.161*sin(a)*s)
            cabochon(m,0,p,v(cos(a),0,sin(a)*s),.006,trim)
        for j in range(3):
            a = v(.116-.054*j,.558,.047*s+.042*j*s)
            b = a+v(-.043,-.119-.039*j,.073*s)
            if medusa:
                b = a+v(-.03,-.164+.017*j,.068*s)
            leaf(m,0,a,b,.044,X+side,surface,trim,mat,.63,True)
        cord(m,0,[v(.126,.511),v(.099,.526,.104*s),v(.024,.55,.158*s),v(-.053,.573,.145*s)],
             [(.013,.006),(.016,.006),(.015,.007),(.013,.004)],surface,LEATHER,12,guide=Y)
    cabochon(m,0,v(.158,.558),X,.026,trim,IRIS if medusa or witch else None)
    if medusa:
        hoop(m,0,v(.135,.492,.059),Y,Z,.026,.005,trim)
    elif not witch:
        cabochon(m,chest,v(.137,.889,.026),X,.028,EDGE)
        for j in range(8):
            d = cos(tau*j/8)*Y+sin(tau*j/8)*Z
            leaf(m,chest,v(.143,.889,.026),v(.144,.889,.026)+.032*d,.008,X,
                 SLATE,EDGE,mat,.24,True)


def sleeve(m, s, root, elbow, hand, arm, fore, grip, elite, magic, scaled, base):
    side = s*Z
    witch = m.name.startswith('shadow')
    flesh = base if scaled else ELF if witch else PLATE
    material = SCALES if scaled else SKIN if witch else LEATHER
    m.loft(arm,flesh,[(root,.057,.058),(.78*root+.22*elbow,.053,.051),
           (.54*root+.46*elbow+.009*X,.048,.045),(.21*root+.79*elbow,.035,.034),
           (elbow,.033,.031,flesh,blend(arm,fore,.5))],24,material,elbow-root,Z)
    muscle(m,arm,root+.058*Y,root+.31*(elbow-root),.059,.063,flesh,material,Z,18)
    muscle(m,arm,root+.013*X,elbow+.012*X,.042,.041,flesh,material,Z)
    m.loft(fore,base if scaled else PLATE,[(elbow,.035,.038),
           (elbow*.87+hand*.13,.045,.04),(elbow*.7+hand*.3,.046,.042),
           (elbow*.52+hand*.48,.041,.039),(elbow*.27+hand*.73,.031,.029),
           (hand,.024,.026,base if scaled else INK,grip)],24,SCALES if scaled else LEATHER,hand-elbow,Y)
    muscle(m,fore,elbow-.02*X,elbow+.035*X,.033,.039,flesh,material)
    if scaled:
        for i in range(4):
            a = (.11+.145*i)*hand+(.89-.145*i)*elbow
            for j in range(3):
                d = unit(side*(1-.41*j)+Y*.61*j)
                leaf(m,fore,a+.037*d,a+.149*(hand-elbow)+.046*d,.012,d,base,'e4c9a8',SCALES,.19)
    else:
        trim = EDGE if elite else SLATE
        for i in range(3):
            a = root+v(.003,.051-i*.022,.006*s)
            b = root+v(-.049-.023*i,-.041-.032*i,.101*s)
            leaf(m,arm,a,b,.091-.013*i,Y+side,PLATE,trim,POLISH,.51,True)
            if elite:
                cord(m,arm,[a,a+v(-.065,.044,.058*s),a+v(-.17,.094-.018*i,.143*s)],
                     [.026,.02,.0009],SLATE,METAL,12,EDGE)
        d = unit(hand-elbow)
        wrap(m,fore,elbow+.21*(hand-elbow),elbow+.74*(hand-elbow),.052,.038,PLATE,trim)
        for j in range(3):
            t = (j-1)*.86
            out = side*cos(t)+Y*sin(t)
            p = .73*elbow+.27*hand+.051*out
            leaf(m,fore,p-.052*d,.079*elbow+.921*hand+.033*out,.028,out,
                 PLATE,trim,POLISH,.33,True)
            cabochon(m,fore,p+.011*out,out,.007,trim)
    if not witch:
        axis = (v(.46,.887) if s < 0 else Y) if scaled else v(cos(-.86 if s>0 else -.54),
                                                                         sin(-.86 if s>0 else -.54))
        fingers(m,grip,hand,s,axis,base if scaled else INK,.92,SCALES if scaled else LEATHER)
        return
    d = X if magic else -Y
    up = Y if magic else X
    muscle(m,grip,hand-.021*d,hand+.046*d,.038,.023,INK,LEATHER,side)
    for i in range(4):
        offset = (i-1.5)
        a = hand+.027*d+offset*.018*side
        b = a+d*(.049-.007*abs(offset))+.012*offset*side
        c = b+(.04 if magic else .007)*up+.012*d
        cord(m,grip,[a,.57*a+.43*b-.006*up,b,c,c+.019*up-.007*d],
             [.01,.009,.009,.007,.003],INK,LEATHER,10,SLATE)
        m.spike(grip,EDGE,c+.012*up,c+.038*up-.026*d,.006,POLISH,8)
    cord(m,grip,[hand,hand+.035*up-.026*side,hand+.057*up+.019*d-.033*side],
         [.015,.012,.005],INK,LEATHER)


def scimitar(m, chest, arm, sword, hand, d, u, s, elite):
    # Continuous sabre grind. The shallow groove down either face leaves
    # two polished flats between the black spine and the cutting edge.
    guard = hand+.083*d
    length = .513 if elite else .417
    wrap(m,sword,hand-.087*d,guard,.016,.018,BOOT,EDGE)
    muscle(m,sword,hand-.121*d,hand-.081*d,.023,.023,EDGE,METAL)
    cord(m,sword,[guard-.072*u+.034*d,guard-.059*u+.011*d,guard-.036*u,
         guard+.036*u,guard+.059*u+.011*d,guard+.072*u+.034*d],
         [.004,.01,.012,.012,.01,.004],EDGE,POLISH,12,PALE)
    section = [(-1,0),(-.83,-.63),(-.41,-.94),(-.23,-1),(-.121,-.62),(0,-.55),
               (.12,-.62),(.23,-1),(.48,-.93),(.8,-.81),(1,0)]
    section += [(x,-y) for x,y in section[-2:0:-1]]
    first = len(m.xyz)
    for i in range(39):
        t = i/38
        w = .001+.021*(1-t**6)
        center = guard+length*t*d+.081*t**3*u
        for x,y in section:
            color = SILVER if abs(x) > .818 else INK if abs(x)<.2 and elite else SLATE if elite else STEEL
            m.point(sword,center+x*w*u+y*(.0007+.33*w)*Z,color,POLISH)
        if i:
            m.join(first+(i-1)*len(section),len(section))
    close(m,first,len(section))
    for sign in SIDES:
        cabochon(m,sword,guard+.011*sign*Z,sign*Z,.013,EDGE)
        if elite:
            # Alternating cuts following the curved fuller.
            for j in range(14):
                t = .058+j*.041
                a = guard+length*t*d+.081*t**3*u+.008*sign*Z
                leaf(m,sword,a-.008*u,a+.013*d+.007*u,.002,sign*Z,STEEL,EDGE)
    for j in range(3):
        a = v(.044-.038*j,.894-.026*j,.194*s)
        leaf(m,arm,a,a+v(-.116,-.081-.036*j,.093*s),.056,s*Z,PLATE,EDGE if elite else INK,
             METAL if elite else LEATHER,.63,True)


def diadem(m, head, pony, p, tie, elite):
    wrap(m,pony,tie+.012*X,tie+v(-.061,.044),.037,.053,PLATE,EDGE)
    for j in range(31):
        f = j/15-1
        a = tie+v(-.017,.02,.041*f)
        cord(m,pony,[a,a+v(-.073,.048,.018*f),a+v(-.146,-.015,.031*f),
              a+v(-.219,-.204,.05*f),a+v(-.288+.039*cos(j),-.38,.027*f+.023*sin(j)),
              a+v(-.284,-.495+.055*sin(1.7*j),.089*f),a+v(-.238-.043*sin(j),-.625+.081*f,.092*f)],
              [.004,.01,.012,.011,.008,.004,.0003],
              ('b7a99f','d6ceca','e3ddd4')[j%3],FUR,7,PALE)
    if elite:
        # A continuous silver fillet seats the blades of the crown against
        # the swept hairline, including the deep recesses at the temples.
        for s in SIDES:
            path = [p+v(.072,.037), p+v(.066,.043,.031*s), p+v(.052,.044,.055*s),
                    p+v(.021,.036,.071*s), p+v(-.019,.031,.072*s),
                    p+v(-.063,.041,.061*s)]
            cord(m,head,path,[(.009,.006),(.008,.006),(.011,.009),
                 (.013,.009),(.011,.007),(.005,.004)],PLATE,POLISH,14,SLATE,Y)
            for h in (-.007,.007):
                cord(m,head,[q+h*Y+.004*X+.005*i*s*Z/3 for i,q in enumerate(path)],
                     [.002,.002,.002,.002,.002,.001],EDGE,METAL,8)
        for s in SIDES:
            for i in range(5):
                a = p+v(.068-.019*i,.023,.016*s*i)
                tip = a+v(-.102-.022*i,.197-.019*i,.042*s)
                leaf(m,head,a,tip,.023,X+.47*Y,PLATE,EDGE,POLISH,.84,True)
                cord(m,head,[a,.61*a+.39*tip+v(.021,.011),tip],
                     [.004,.005,.0004],EDGE,METAL,7)
        cabochon(m,head,p+v(.077,.041),X,.012,EDGE,IRIS)


def shadow_spell(m, grip, center, s):
    for j in range(5):
        path = []
        for i in range(16):
            t=i/15
            a = s*(tau*1.37*t+.37*j)
            r = .033+.013*cos(9.3*t+j*.51)
            path.append(center+v(r*cos(a)-.17*t*t,.206*t-.039,r*sin(a)))
        cord(m,grip,path,[.0007+.006*sin(tau*.5*i/15)**2 for i in range(16)],
             '52136c' if j%2 else IRIS,LIGHT,7,VIOLET,steps=2)


def coils(m, tail, flesh, belly, keys, widths, elite):
    # Offset every other row along the spine of the coil. Each scale is
    # a raised, diamond-shaped patch sharing its perimeter with its neighbours.
    sections = curved_sections([(p,r,r) for p,r in zip(keys,widths)],10,flesh)
    n = 48
    first = len(m.xyz)
    base = colour(flesh)*[.9,.85,.77]
    pale = colour(belly)
    for j,(p,u,w) in enumerate(sweep_frames([r[0] for r in sections])):
        r = sections[j][1]
        for k in range(n):
            angle = tau*k/n
            d = cos(angle)*u+sin(angle)*w
            scale = (.5+.5*cos(j*tau/4)*cos(k*tau/4))
            dye = base*(.63+.52*scale)
            if d[1]<-.47:
                dye = dye*.29+pale*(.46+.33*scale)
            offset = (.947+.035*scale)*r
            m.point(tail,p+offset*d,dye,16)
        if j:
            m.join(first+(j-1)*n,n)
    close(m,first,n)
    for j in range(1,len(sections)-2,2):
        for k in range(0,n,6):
            index = first+j*n+(k+j)%n
            p = m.xyz[index]
            d = unit(p-sections[j][0])
            r = sections[j][1]
            if d[1]<-.56 or r<.021:
                continue
            t = unit(sections[j+1][0]-sections[j-1][0])
            across = unit(np.cross(t, d))
            center = p+.036*r*d
            rim = 'b46e96' if elite else '73683a'
            # A shallow rhombus follows the cylinder. The rear corner
            # lies over the leading edge of the next row.
            m.loft(tail,flesh,[(center-.274*r*t,.013*r,.009*r,rim),
                   (center-.067*r*t,.224*r,.027*r),
                   (center+.038*r*t,.259*r,.023*r),
                   (center+.223*r*t,.095*r,.014*r),
                   (center+.289*r*t,.011*r,.005*r,rim)],12,16,t,across)
    for p in m.xyz[first:]:
        p[1] = max(.001, p[1])


def viper(m, snake, end, side, elite, i):
    hide = 'ac748b' if elite else '818337'
    m.loft(snake, hide, [(end+v(-.047,.014),.018,.017),(end-.024*X,.022,.03),
           (end,.025,.029),(end+v(.018,-.003),.013,.018),(end+v(.029,-.006),.008,.011)],
           16,SCALES,X,Y,smooth=3)
    m.loft(snake, MOUTH, [(end+v(-.013,-.009),.011,.019),(end+v(.007,-.014),.009,.017),
           (end+v(.023,-.019),.006,.012,BONE)],12,SKIN,X,Y)
    for s in SIDES:
        eye = end+v(.008,.004,.024*s)
        m.oval(snake,INK,eye,(.009,.01,.006),8)
        m.oval(snake,IRIS if elite else GOLD,eye+.004*s*Z,(.006,.006,.004),8,LIGHT)
        m.spike(snake,IVORY,end+v(.017,-.008,.013*s),end+v(.019,-.027,.011*s),.003,SKIN,7)
        a = end+v(.027,-.029)
        cord(m,snake,[end+v(.009,-.017),a,a+v(.014,-.017,.009*s)],
             [.002,.002,.0003],BLOOD,SKIN,6)
    if elite and i%2:
        muscle(m,snake,end+v(.018,-.039),end+v(.019,-.019),.004,.004,'cbff47',LIGHT,n=9)


def bow_limb(m, bow, hand, limb, axis, tip, elite):
    trim = 'dcb984' if elite else 'aa7757'
    side = unit(limb)
    wrap(m,bow,hand,hand+.081*side,.019,.022,BOOT,trim)
    for s in SIDES:
        out = Z*s
        cord(m,bow,[hand+.058*side+.015*out,hand+.236*limb+.003*axis+.026*out,
             hand+.49*limb-.027*axis+.014*out,hand+.71*limb-.11*axis+.013*out,
             tip-.031*axis-.132*limb+.011*out,tip],
             [.005,.008,.006,.004,.003,.001],trim,POLISH,8,GOLD)
        cabochon(m,bow,hand+.237*limb+.008*axis+.022*out,out,.019,trim,IRIS)
        for i in range(3):
            a = hand+(.208+.061*i)*limb+.021*out
            leaf(m,bow,a,a+.176*limb-.026*axis,.012,out,BRONZE,trim,POLISH,.23,True)
    if elite:
        for j in range(4):
            a = hand+(.51+.053*j)*limb-(.034+.019*j)*axis
            m.spike(bow,trim,a,a+.064*side+.022*axis,.012,METAL,9)
