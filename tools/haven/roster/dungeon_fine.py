"""Bind-space fittings for the dark court and the other creatures of the deep."""
from math import cos, sin, tau

import numpy as np

from roster.academy_detail import face, hoop, tress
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
    """Pressed plate, soft lamellar skirt or overlapping reptile scute.

    Section through a folded rim. The hollow on the underside follows the
    crest, so the pointed edge has a thin return even on the large shells.
    """
    d = unit(b-a)
    u = unit(np.cross(normal, d))
    w = np.cross(d, u)
    first = len(m.xyz)
    cloth = finish in (CLOTH,LEATHER)
    shell = finish==SCALES
    n = 18 if width<.031 else 26 if width<.08 else 34
    rows = ((0,.17),(.039,.44),(.088,.633),(.17,.821),(.271,.961),(.375,1),
            (.485,.973),(.61,.888),(.744,.691),(.851,.46),(.916,.283),(.962,.143),(1,.027))
    face, edge = colour(base),colour(tip)
    phase = np.dot(a,v(53,29,81))
    for k, (t, r) in enumerate(rows):
        p = a+t*(b-a)+w*(bend*width*3.25*t*(1-t))
        for j in range(n):
            front = j<n//2
            x = ((j if front else n-1-j)/(n//2-1))*2-1
            lip = abs(x)>.98
            rail = max(0,1-abs(abs(x)-.77)*5)
            if cloth:
                wave = cos(x*5.2+phase+1.91*t)+.46*sin(x*11-4*t)
                h = .14*(1-x*x)+.121*wave
                shade = .8+.24*wave
            else:
                ridge = (1-abs(x))**5
                h = .26*(1-x*x)+.109*ridge+.044*rail+.054*lip
                shade = .81+.22*ridge-.23*rail+.12*cos(t*5+phase)
                if shell:
                    h += .038*(1-abs(x))*cos(17*t+4*x)
            thick = (.052 if cloth else .087)*max(.31,r)
            q = p+width*(x*r*u+(h*r+(thick if front else -thick))*w)
            dye = edge if (border and lip) or t>=.96 else face
            m.point(bone,q,dye*(shade if front else .59),finish)
        if k:
            # The face runs from the left return to the right along u.
            origin = first+(k-1)*n
            for j in range(n):
                p,q = origin+j,origin+(j+1)%n
                m.tris.extend(((p,p+n,q),(q,p+n,q+n)))
    for row in (0,len(rows)-1):
        for j in range(n//2-1):
            p,q = first+row*n+j,first+row*n+n-1-j
            for tri in ((p,p+1,q),(q,p+1,q-1)):
                m.tris.append(tri if not row else tri[::-1])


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
    muscle(m, bone, at(-.048,.024,.009), at(.043,.024,.013), .029*size, .022*size,
           paint, finish, out, 18)
    glove = finish == LEATHER
    tip = SLATE if glove else 'a07a65' if finish == SKIN else 'c2ab80'
    for j,(x,r,gap) in enumerate(((-.03,.0085,.007),(-.012,.0095,.002),
                                   (.008,.0101,0),(.029,.0096,.003))):
        # A continuous knuckle arc against the grip. Allow the little finger
        # to close less deeply, then foreshorten each terminal phalanx.
        path = [at(.72*x,.031,.018), at(.91*x,.019,.032-gap),
                at(x,-.004,.038-gap), at(x,-.023,.031-gap),
                at(x,-.032,.013), at(x,-.031,-.007), at(x,-.019,-.023+gap),
                at(x,-.004-gap,-.027+gap)]
        cord(m,bone,path,r*size*np.array([1.23,1.14,1.08,.93,.99,.83,.86,.54]),
             paint,finish,13,guide=d,steps=4)
        cord(m,bone,[at(.49*x,.041,.013),at(.74*x,.034,.027),
             path[1]+out*r*size*.77,path[2]+out*r*size*.82],
             size*np.array([.0011,.0028,.0032,.0014]),paint,finish,8,tip)
        muscle(m,bone,path[-2]-.006*size*out,path[-1]-.005*size*out,
               .005*size,.0023*size,tip,finish,d,10)
        if glove:
            leaf(m,bone,at(x,.009,.047-gap),at(x,-.019,.044-gap),.008*size,
                 out,PLATE,EDGE,POLISH,.21)
    path = [at(.01,.033,.007), at(.032,.026,-.009), at(.043,.012,-.021),
            at(.041,-.009,-.029), at(.026,-.026,-.025), at(.012,-.031,-.017)]
    cord(m, bone, path, size*np.array([.021,.019,.015,.013,.011,.007]),paint,finish,14)
    muscle(m,bone,path[-2]-.009*size*out,path[-1]-.007*size*out,
           .0065*size,.0028*size,tip,finish,Y,10)


def expression(m, start, pts, dye, x, y, z, elf, mask):
    """Contour the brow and nose on the shared face, keeping the eyelid and
    cornea together through the temple. Soften the jaw beneath the mouth."""
    side = abs(z)
    front = np.clip((x-18)/20,0,1)
    mature = m.name in ('shadow-matriarch','putrid-medusa','stalker','grim-raider')
    warrior = mask or 'raider' in m.name
    def field(a,b,ry,rz):
        return front*np.exp(-((y-a)/ry)**2-((side-b)/rz)**2)
    root = field(6,0,15,7)
    ridge = field(13+.17*(side-19),21,5,16)
    bridge = field(-12,0,10,6)
    mouth = field(-32,0,9,16)
    jaw = field(-43,30,15,17)
    chin = field(-51,0,9,15)
    bag = field(-1+.008*(side-20)**2,20,1.62,10)
    flare = field(-17,9,4,3.8)
    brow = field(12+.16*(side-19)+3.6*np.cos((side-26)*.133),21,1.8 if warrior else 1.41,16.3)
    pts[:,0] += .00124*((2.6 if warrior else 1.6)*ridge+(.94 if elf else -1.5)*root
                         +(1.6 if mature else -.85)*bridge-.67*flare
                         +(.16 if warrior else .84)*mouth+1.05*chin-.68*bag)
    pts[:,2] *= 1+(.09 if warrior else .042)*jaw
    pts[:,1] += .00124*(.97*chin+(.6 if mature else 1.02)*field(4,32,8,9))
    dye += (colour('443339' if elf else '56402f')-dye)*(.82*brow[:,None])
    dye *= (1-.11*ridge-.23*bag-.15*root-.13*flare)[:,None]
    if mature:
        fold = field(-26,13-.42*(y+22),8.6,1.72)
        pts[:,0] -= .00107*fold
        dye *= (1-.21*fold)[:,None]
    # Colour the swept-back hair to match the silver plume or snake roots.
    hair = (np.array([f[0] for f in m.finish[start:]])==FUR)&(y>15)
    if not mask:
        base = 'aaa3a8' if elf else 'b38295' if m.name=='putrid-medusa' else '787942'
        dye[hair] = .37*dye[hair]+.63*colour(base)


def eyebrows(m, head, p, points, feminine, elf):
    """Anchor individual hairs to the sculpt after the expression pass."""
    origin = p-.005*Y
    front = (points-origin)/.00124
    for s in SIDES:
        x,y,z = front.T
        samples = front[(x>33)&(y>3)&(y<27)&(s*z>5)&(s*z<42)]
        def surface(h,w):
            # Interpolate the actual expression, including its lifted temple.
            dist = (samples[:,1]-h)**2+(samples[:,2]-s*w)**2
            nearest = np.argpartition(dist,5)[:5]
            depth = np.average(samples[nearest,0],weights=1/(.4+dist[nearest]))
            return origin+.00124*v(depth,h,w*s)
        tone = '584552' if elf else '573632' if m.name=='putrid-medusa' else '51411e'
        for i in range(29):
            t=i/28
            w = 8.6+25*t
            y = 11.6+4.4*t+2.6*sin(3.2*t)+.64*sin(12*i)
            a = surface(y,w)
            b = surface(y+2.53-2.9*t,w+2.7+1.9*t)
            cord(m,head,[a-.00082*X,.6*a+.4*b+.00083*X,b+.0003*X],
                 [.00035,.00068,.00021],tone,FUR,7,SLATE,steps=3)
        for i in range(21):
            t = (i-10)/11
            w = (20.3 if feminine else 20.8)+(8.86 if feminine else 8.21)*t
            y = 6.05+1.9*t+2.4*(1-t*t)**.73+.68
            a = surface(y,w)
            d = unit(X+(.41+.16*t)*Y+(.59+.44*t)*s*Z)
            length = (.0039 if feminine else .0027)*(1+.22*cos(i*7.4))
            cord(m,head,[a-.001*X,a+.44*length*d,a+d*length+.0008*Y],
                 [.00039,.00041,.00016],INK,FUR,6,steps=3)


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
    if 'raider' in m.name:
        # The mounted rider's shoulder line is higher and farther back than
        # an infantryman's. Refit the blended neck into the gorget.
        neck = np.array([b[1]==head for b in m.bones[start:]])
        t = np.clip((pts[neck,1]-.875)/(p[1]-.89984),0,1)
        pts[neck,1] += .115*(1-t)
        pts[neck,0] -= .061-.018*t
        pts[neck,2] *= .79+.17*t
    iris = (x>56)&(((side-20.6)/3.3)**2+((y-6.1)/2.3)**2<1)&(dye[:,2]>.049)&(dye[:,0]<.4)
    dye[iris] *= [2.4,.72,1.52] if elf else [5.4,1.3,.21]
    expression(m,start,pts,dye,x,y,z,elf,mask)
    m.xyz[start:] = list(pts)
    m.colours[start:] = list(np.clip(dye,0,1))
    eyebrows(m,head,p,pts,feminine,elf)
    for s in SIDES:
        side = s*Z
        if elf and not hood:
            # Cup of the ear lies behind its raised helix and forward tragus.
            tip = p+v(-.073,.056,.153*s)
            a = p+v(.014,-.028,.06*s)
            leaf(m, head, a, tip, .023, X+.7*side, '855e71', ELF, SKIN, .18)
            cord(m, head, [a, p+v(.011,.005,.076*s), p+v(-.028,.025,.113*s), tip,
                 p+v(-.036,.01,.123*s), p+v(-.013,-.019,.096*s), a-.006*X],
                 [.011,.008,.006,.001,.005,.007,.006], flesh, SKIN, 9)
            hoop(m, head, a-.012*Y, Y, X+.3*side, .013, .002, EDGE)
        if not mask and not helm and elf:
            for j in range(12):
                wave = .009*sin(2.4*j+s)
                a = p+v(.054-.005*j, .046-.002*j, .046*s)
                tress(m,head,[a, a+v(.007,.009,.018*s),a+v(-.009,-.035,.029*s),
                      a+v(-.078,-.093,.039*s), a+v(-.124,-.141+wave,.058*s),
                      a+v(-.181+wave,-.211+.009*j,.041*s)],
                      [.001,.006,.007,.006,.004,.0004],'989097',PALE,j)
            for j in range(3):
                a = p+v(.051-.011*j, .046-.005*j, .045*s)
                cord(m, head, [a, a+v(-.016,.005,.017*s), a+v(-.05,-.036,.023*s),
                     a+v(-.106,-.112,.056*s), a+v(-.143,-.203+.026*j,.07*s)],
                     [.002,.006,.007,.004,.0003], STEEL, FUR, 7, PALE)
    if mask:
        m.loft(head, INK, [(p+v(.018,-.115),.052,.064),(p+v(.02,-.079),.078,.071,PLATE),
               (p+v(.018,-.049),.086,.072),(p+v(.018,-.018),.076,.071)], 28, LEATHER, smooth=3)
        for s in SIDES:
            for h in range(7):
                path = []
                for j in range(17):
                    t = j/16
                    drop = (.024+.011*h)+.007*t+.003*sin(5*t+h)
                    r = .083+.003*sin(3*t+h*1.6)
                    path.append(p+v(.021+r*cos(1.86*t),-drop,.89*r*s*sin(1.86*t)))
                cord(m,head,path,[(.0038,.0028)]*len(path),INK if h%2 else PLATE,
                     CLOTH,9,SLATE,Y,steps=2)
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
                # The peak projects toward the brow. The cowl flares over
                # the neck and breaks into narrower folds along each temple.
                peak = max(0,h)**3
                ruffle = .005*sin(9*t+i*.37)+.003*cos(15*t-i*.29)
                point = p+v(dx+peak*.073*i/8-.026*sag, (r+ruffle)*h-.051*sag-.036*peak*i/8,
                            (r+ruffle)*sin(t)*(.81+.55*sag))
                m.point(head, point, col, CLOTH)
            if i:
                m.join(start+n*(i-1), n)
        close(m,start,n)
        rim = m.xyz[start+n*5:start+n*6]
        # Rolled face opening with alternating stitches following the folds.
        for k in range(2):
            points = [q+(.002+k*.0015)*X+(q-p)*(.011-.04*k) for q in rim]
            cord(m,head,points+points[:1],[.0024]*(n+1),INK if k else SLATE,
                 LEATHER,10,PLATE,steps=3)
        for i,a in enumerate(rim):
            b=rim[(i+1)%n]
            cord(m,head,[a,.67*a+.33*b+.003*X,.36*a+.64*b+.003*X,.12*a+.88*b],
                 [.00081,.001,.001,.00077],'867575',CLOTH,6,SLATE,steps=2)
        for s in SIDES:
            for j in range(7):
                a = p+v(.044-.009*j,.044-.007*j,.055*s)
                tress(m,head,[a,a+v(.023,-.026,.018*s),a+v(.024,-.065,.017*s),
                      a+v(.012,-.109,.032*s), a+v(.029,-.161+.007*j,.041*s)],
                      [.002,.006,.004,.003,.0003],'877d74','d6c9c4',j)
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
    if m.name in ('scout','stalker'):
        # A bound edge runs over the undulating shoulders of the hood.
        # The scout's plainer cloak hangs in tattered overlapping strips.
        cloth = np.asarray(m.xyz[first:]).reshape(rows,2*n,3)
        for col in (0,1,n-2,n-1):
            line = cloth[:,col]-.001*X
            cord(m,bone,line,[.0024]*rows,SLATE if col%2 else INK,CLOTH,8,INK,steps=2)
        if m.name=='scout':
            for j in range(22):
                col = 2+j*4
                path = list(cloth[:14,col]-.003*X)[::-1]
                path.extend([path[-1]+v(-.009,-.024,.007*cos(j)),
                             path[-1]+v(-.018,-.042+.025*sin(3*j),.014*sin(j))])
                widths = [(.002+.012*sin(t*tau/30),.0021) for t in range(16)]
                cord(m,bone,path,widths,INK if j%2 else outside,CLOTH,9,SLATE,Z,steps=3)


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
    boot_start = len(m.xyz)
    m.loft(thigh, PLATE, [(knee-.029*Y,.031,.033,INK,blend(thigh,shin,.6)),
           (knee-.013*Y,.047,.044,INK,blend(thigh,shin,.43)),
           (knee+.015*Y,.054,.049), (.69*knee+.31*hip+.009*X,.064,.057),
           (.47*knee+.53*hip+.009*X,.074,.065), (.21*knee+.79*hip,.079,.075),
           (hip,.081,.076,INK), (hip+.041*Y,.079,.073,INK)], 28, LEATHER)
    # Draw stretch creases across the knee. The rear seam gathers where
    # the leather buckles. The upper leather stays under the split skirt.
    for i,point in enumerate(m.xyz[boot_start:]):
        row,col = divmod(i,28)
        t = row/7
        axis = .5*(hip+knee)
        radial = point-axis
        radial[1] = 0
        wave = sin(6*t+col*tau/7)
        point += (.031*wave)*radial+.0047*wave*Y
        m.colours[boot_start+i] *= .91+.13*wave
    boot_start = len(m.xyz)
    m.loft(shin, INK, [(ankle-.021*Y,.041,.039), (ankle+.027*Y,.039,.037),
           (.72*ankle+.28*knee,.037,.036), (.52*ankle+.48*knee-.009*X,.049,.043),
           (.35*ankle+.65*knee-.013*X,.058,.053,PLATE), (.12*ankle+.88*knee-.01*X,.051,.047),
           (knee,.054,.048), (knee+.025*Y,.05,.05,SLATE)], 24, LEATHER, smooth=3)
    calf = np.asarray(m.xyz[boot_start:]).reshape(-1,24,3)
    # A sewn split runs up the outer calf, between rows of lacing eyelets.
    col = -s*6
    for t in SIDES:
        seam = [row[col+t*2]+.001*side for row in calf]
        cord(m,shin,seam,[.0022]*len(seam),edge,LEATHER,8,SLATE,steps=2)
        for j in range(3,19,2):
            a = calf[j,col+t*2]
            b = calf[j+2,col-t*2]
            c = calf[j+1,col]+.003*side
            cabochon(m,shin,a+.001*side,side,.0033,edge)
            cord(m,shin,[a+.002*side,.5*(a+c)+.003*side,c+.002*t*side,
                 .5*(b+c)+.003*side,b+.002*side],[.0014,.0018,.0016,.0018,.0014],
                 '785854' if not elite else PLATE,LEATHER,8,INK)
    shoe_start = len(m.xyz)
    m.loft(shoe, INK, [(ankle+v(.045,-.077),.096,.049), (ankle+v(.048,-.068),.103,.051),
           (ankle+v(.048,-.061),.101,.051,edge), (ankle+v(.048,-.043),.089,.046,PLATE),
           (ankle+v(.026,-.028),.071,.043), (ankle+.008*Y,.047,.041),
           (ankle+.024*Y,.039,.04)], 22, LEATHER, smooth=3)
    shoe_rings = np.asarray(m.xyz[shoe_start:]).reshape(-1,22,3)
    for j in (2,6):
        points = list(shoe_rings[j])
        cord(m,shoe,points+points[:1],[.0023]*23,'443644' if j==2 else edge,
             LEATHER,8,PLATE,steps=3)
    for j in range(22):
        a = shoe_rings[7,j]
        b = shoe_rings[7,(j+1)%22]
        cord(m,shoe,[a,.69*a+.31*b+.003*Y,.23*a+.77*b+.003*Y],
             [.00081,.0011,.00072],edge,LEATHER,6,INK,steps=2)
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
    if medusa or witch:
        # A fitted neck guard dips toward the central jewel and rises behind
        # the jaw. Fit to the shoulder arc instead of a horizontal cylinder.
        n = 64
        start = len(m.xyz)
        for i,(y,x,z,col) in enumerate(((.853,.122,.147,INK),(.865,.127,.155,surface),
                   (.877,.128,.159,trim),(.881,.127,.158,surface),
                   (.899,.112,.156,surface),(.913,.103,.139,surface),
                   (.927,.082,.105,surface),(.938,.071,.084,trim),(.942,.069,.081,EDGE),
                   (.945,.064,.076,trim),(.941,.058,.07,INK))):
            for k in range(n):
                angle=tau*k/n
                toward=max(0,cos(angle))
                q=v(x*cos(angle),y-.048*toward**5+.011*cos(4*angle),z*sin(angle))
                m.point(chest,q,col,mat)
            if i:
                # Positive increments of angle go toward +Z around Y.
                for k in range(n):
                    a=start+(i-1)*n+k
                    b=start+(i-1)*n+(k+1)%n
                    m.tris.extend(((a,a+n,b),(b,a+n,b+n)))
        for k in range(n):
            a=start+10*n+k
            b=start+10*n+(k+1)%n
            m.tris.extend(((a,a-10*n,b),(b,a-10*n,b-10*n)))
        for k in range(-19,20):
            a=m.xyz[start+3*n+k%n]
            b=m.xyz[start+7*n+(k+1)%n]
            normal=v(cos(k*tau/n),0,sin(k*tau/n))
            c=m.xyz[start+5*n+k%n]
            cord(m,chest,[a,c+.001*normal,b],[.0007,.0019,.0007],
                 trim if k%3==0 else surface,mat,7,SLATE)
        cabochon(m,chest,v(.12,.858),X,.019,trim,IRIS)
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
        distal = c+(.014+.005*sin(2*i))*up-.008*d
        cord(m,grip,[a,.57*a+.43*b-.006*up,b,.53*b+.47*c,c,distal],
             [.01,.008,.009,.0067,.007,.004],INK,LEATHER,12,SLATE)
        cord(m,grip,[hand-.011*d-.017*up+.007*offset*side,a-.012*d-.018*up,
             a-.008*up,b+.006*d,c+.006*d], [.001,.003,.003,.0016,.0007],
             SLATE,LEATHER,7,EDGE)
        cord(m,grip,[c+.006*d,distal+.004*d,distal+.009*up-.011*d],
             [.003,.004,.00055],EDGE,POLISH,8,PALE)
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
    # The outer locks divide into fine sweeping strands. Offset the phase
    # along the ponytail so the lower half reads as falling silk.
    for s in SIDES:
        for j in range(39):
            f = .37+.63*j/38
            phase = j*4.77
            points = []
            for k in range(21):
                t=k/20
                y=.058*sin(t*5)-.55*t*t+.029*sin(6*t+phase)*t
                x=-.048-.279*sin(2.35*t)+.024*sin(7*t+phase)*t
                z=s*f*(.034+.079*t)+.016*sin(8*t+phase)*t
                points.append(tie+v(x,y,z))
            widths = [.00036+.0037*(1-k/21)**.77 for k in range(21)]
            cord(m,pony,points,widths,('a19ba6','d5c9c4','e7dad1')[j%3],
                 FUR,8,PALE,steps=2)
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
            path.append(center+v(r*cos(a)-.062*t*t,.199*t-.039,r*sin(a)))
        cord(m,grip,path,[.0005+.0042*sin(tau*.5*i/15)**2 for i in range(16)],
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
    start = len(m.xyz)
    m.loft(snake, hide, [(end+v(-.047,.014),.018,.017),(end-.024*X,.016,.029),
           (end,.016,.024),(end+v(.018,-.003),.013,.018),(end+v(.031,-.006),.007,.014)],
           16,SCALES,X,Y,smooth=3)
    brow = np.asarray(m.xyz[start:]).reshape(-1,16,3)
    # A shield of small scales over the forehead giving way to two
    # supraocular ridges and a pair of small recessed nostrils.
    for row in (2,5,8):
        for col in range(-2,3):
            normal = cos(col*tau/16)*Y+sin(col*tau/16)*Z
            a = brow[row,col]
            b = brow[row+3,col]
            cord(m,snake,[a-.001*normal,.5*(a+b)+.001*normal,b-.0005*normal],
                 [(.001,.0008),(.0045,.0017),(.0007,.00045)],
                 hide,SCALES,8,'c898a4' if elite else 'a2a259',np.cross(normal,X),steps=2)
    m.loft(snake, MOUTH, [(end+v(-.013,-.009),.011,.023),(end+v(.007,-.014),.008,.02),
           (end+v(.026,-.019),.004,.012,BONE)],12,SKIN,X,Y)
    for s in SIDES:
        eye = end+v(.008,.004,.021*s)
        p = end+v(.025,-.002,.015*s)
        muscle(m,snake,p-.004*X,p+.001*X,.0016,.0014,MOUTH,SKIN,n=12)
        m.oval(snake,INK,eye,(.007,.005,.004),8)
        m.oval(snake,IRIS if elite else GOLD,eye+.002*s*Z,(.005,.004,.003),8,LIGHT)
        m.oval(snake,INK,eye+.004*s*Z,(.0012,.0038,.0016),8,SKIN)
        cord(m,snake,[end+v(.024,.001,.012*s),eye+v(.004,.004,.001*s),
             eye+v(-.011,.008,.003*s),end+v(-.029,.006,.027*s)],
             [.001,.003,.004,.001],hide,SCALES,8)
        cord(m,snake,[end+v(.029,-.013),end+v(.013,-.009,.019*s),
             end+v(-.011,-.01,.026*s)], [.001,.002,.001],MOUTH,SKIN,7)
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
