"""Combat dragons in bind space. The travel builder owns all joint locations."""
from math import cos, exp, pi, sin, tau

import numpy as np

from skin import LIGHT, METAL, TEAM, SIDES, X, Y, Z, blend, colour, curved_sections, unit, v
from roster.dragons import PAINT, BONE, DEAD, ICE, MEDIUM, SCALES, VEINS


# Neck lift, throat width at the poll, muzzle reach, skull depth and
# jaw breadth. Work around the fixed jaw hinge of the travel skeleton.
PROPORTIONS = {
    'red':       (.047, .82, .78, .68, .75),
    'green':     (.061, .79, .75, .67, .72),
    'gold':      (.045, .84, .70, .62, .68),
    'azure':     (.037, .81, .76, .64, .70),
    'black':     (.084, .78, .89, .66, .72),
    'dragonyte': (.057, 1.0, .87, .84, .89),
    'faerie':    (.082, .62, .78, .57, .64),
    'bone':      (.070, .82, .84, .73, .78),
    'ghost':     (.069, .87, .82, .71, .76),
    'lich':      (.076, .87, .75, .65, .71),
}


def close(m, start, n):
    end = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(start, start+j+1, start+j), (end, end+j, end+j+1)])


def spine_frame(path, guide):
    for i, (p, *_) in enumerate(path):
        d = unit(path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0])
        if abs(guide @ d) > .996:
            guide = Y if abs(d[1]) < .9 else X
        guide = unit(guide-d*(guide @ d))
        yield d, guide, np.cross(d, guide)


def spline(m, bone, paint, path, finish=BONE, n=10, steps=3, guide=Z, aspect=1, ridges=0):
    """Transport a section along a spine. Horns grow in tapering annular bands."""
    start = len(m.xyz)
    rows = curved_sections([(p, r, r*aspect, t[0] if t else paint) for p, r, *t in path], steps, paint)
    for i, ((p, r, h, tone), (_, across, depth)) in enumerate(zip(rows, spine_frame(rows, guide))):
        t = i/(len(rows)-1)
        ring = ((1+cos(tau*ridges*(t+.13*sin(pi*t))))*.5)**4 if ridges else 0
        for j in range(n):
            angle = tau*j/n
            fluting = 1+.067*ring+.028*sin(5*angle+.9*t)
            if ridges and n >= 14 and steps >= 7:
                # Large horns carry eccentric growth rings over raised keels.
                wave = cos(tau*ridges*(t+.13*sin(pi*t))+.47*sin(3*angle+t))
                ring = (.5+.5*wave)**3
                fluting = 1+.097*ring+.069*cos(3*angle+2*t)+.024*sin(9*angle+3*t)
            offset = r*cos(angle)*across+h*sin(angle)*depth
            joint = bone(t) if callable(bone) else bone
            m.point(joint, p+offset*fluting, tone*(1-.38*ring), finish)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)


def scute(m, bone, root, tip, normal, width, colour1, colour2, finish=SCALES, arch=.24):
    """Overlapping shield scales with a keel, turned bevel and a darker root."""
    d = unit(tip-root)
    side = unit(np.cross(normal, d))
    out = np.cross(d, side)
    first = len(m.xyz)
    section = [(-1,-.14),(-.98,-.035),(-.85,.01),(-.47,.077),(-.29,.16),
               (-.13,.185),(0,.29),(.13,.185),(.29,.16),(.47,.077),
               (.85,.01),(.98,-.035),(1,-.14),(.59,-.27),(0,-.26),(-.59,-.27)]
    dark, light = colour(colour1), colour(colour2)
    for i, (t,w) in enumerate(((0,.3),(.18,.76),(.34,.964),(.54,1),(.72,.79),
                               (.88,.393),(1,.042))):
        p = (1-t)*root+t*tip+width*arch*sin(t*pi)*out
        for u, h in section:
            # Raised median vane and recurved keratin margins. The two
            # flanks roll towards the tip at slightly different rates.
            f = .89 if t==1 else .61 if not u else .42 if abs(u)==.98 else .12
            y = h+.052*u*sin(t*4.9)+.09*(1-u*u)*sin(t*pi)
            tone = ((1-f)*dark+f*light)*(.62 if i == 0 or h < 0 else 1)
            m.point(bone, p+max(.00054, width*w)*(-side*u+out*y), tone, finish)
        if i:
            m.join(first+(i-1)*len(section), len(section))
    close(m, first, len(section))


def thorn(m, bone, root, delta, radius, base, tip, finish=BONE, bend=Y, n=9):
    spline(m, bone, base, [(root, radius), (root+.24*delta+.48*radius*bend, .91*radius),
            (root+.66*delta+.6*radius*bend, .44*radius, tip),
            (root+delta, .0014, tip)], finish, n=n)


# Worn cutting edge, pigment beneath the edge, width and height of a shield.
# Dragonyte's broad overlapping shields stand higher than the fine faerie hide.
CARAPACE = {
    'red':       ('a36950', '3b1715', .99, .90),
    'green':     ('969263', '1d2b1d', 1., .87),
    'azure':     ('93a9c5', '16253f', 1.06, 1.04),
    'gold':      ('ffda86', '56341f', 1.10, 1.03),
    'black':     ('716f7c', '0e0e14', 1.02, 1.10),
    'dragonyte': ('b3a493', '2b2526', 1.14, 1.24),
    'faerie':    ('a062ac', '2e112e', .89, .78),
}


def shield(m, kind, bone, seat, run, normal, width, seed):
    """A convex shield embedded in the underlying hide, with a folded rim.
    Draw each half up to a raised midrib, then bevel back under the free edge.
    Stagger the facets and tip wear so rows do not read as stamped metal."""
    worn, shade, breadth, height = CARAPACE[kind]
    light, dark, base = map(colour, (worn, shade, PAINT[kind][0]))
    axis = unit(run)
    across = unit(np.cross(axis, normal))
    out = np.cross(across, axis)
    width *= breadth*(1+.07*sin(8.43*seed))
    crest = height*width
    drift = .11*sin(seed*3.59)
    first = len(m.xyz)
    # Cross-section runs from a chipped lip across the crown and back
    # underneath. Keep the underside dark where the next scale emerges.
    section = ((-1,-.19,.04),(-.98,-.054,.45),(-.92,-.008,.19),(-.84,.01,.14),
               (-.55,.063,.03),(-.31,.097,.04),(-.16,.19,.09),(0,.31,.36),
               (.16,.19,.08),(.31,.097,.04),(.55,.063,.02),(.84,.01,.13),(.92,-.008,.19),
               (.98,-.054,.45),(1,-.19,.04),(.58,-.32,-1),
               (0,-.43,-1),(-.58,-.32,-1))
    rows = [(0,.24,-.44),(.22,.75,-.10),(.45,1,.054),(.67,.89,.13),
            (.86,.48,.21),(.96,.18,.27),(1,.028,.35)]
    if kind not in ('faerie','gold','dragonyte'):
        rows[3:3] = [(.56,.989,.098),(.607,.955,.085)]
    for i,(t,w,h) in enumerate(rows):
        center = seat+(t-.43)*run+crest*h*out+drift*t*t*width*across
        for u,y,f in section:
            # A growth check winds around the midrib. Vary the length of
            # the two bevels and let the exposed outer lip curl back.
            rake = .083*sin(seed+u*3)*abs(u)**3
            curl = .071*cos(2*seed+4*u)*abs(u)**5
            p = center+w*(width*(u*across+rake*axis)+crest*(y+curl)*out)
            wear = .65+.29*cos(seed*2.7+u*5+t*4)
            tone = dark if f < 0 else base+(light-base)*wear*(f+.31*t**9)
            if t==.607:
                tone *= .72+.18*abs(u)
            m.point(bone,p,tone*(.45+.53*min(1,t*1.93)+.1*sin(seed)),SCALES)
        if i:
            m.join(first+(i-1)*len(section),len(section))
    close(m,first,len(section))


def limb_shields(m, kind, s, rows, first, n, leg, shin, bulk, front):
    # Sample the actual deltoid and extensor surfaces including their
    # tendons. Drape the rows back over the rounded leg instead of floating
    # a flat plate across the belly of the muscle.
    surface = np.array(m.xyz[first:]).reshape(len(rows),n,3)
    for i,k in enumerate((5,8,11,14,17,20,23,26,29,32,35)):
        joint = blend(shin,leg,np.clip((k/3-5)/2,0,1))
        p = rows[k][0]
        upper = k >= 20
        for j in range(6 if upper else 5):
            angle = -.35+.535*j+.23*(i%2)
            index = round(-angle*s*n/tau)%n
            q = surface[k,index]
            depth = np.linalg.norm(q-p)
            normal = unit(q-p)
            # Angle each plate down the limb towards the back of the hock.
            tangent = v(-sin(angle),0,s*cos(angle))
            direction = surface[k-2,index]-surface[k+2,index]
            run = unit(unit(direction)+tangent*(.43 if upper else .21))
            width = max(.022*bulk,.32*depth)
            shield(m,kind,joint,q,run*width*(2.5 if upper else 2.95),
                   normal,width,19*i+7*j+s*.37)
    # Ivory spurs grow out of the side of the radius in diminishing pairs.
    # Faerie has a single delicate hook, while Dragonyte has heavy short ones.
    for i in range(1 if kind == 'faerie' else 3 if front else 2):
        k = 16-3*i
        q = surface[k,(-s*10)%n]
        size = bulk*(1-.18*i)*(.71 if kind in MEDIUM else 1)
        thorn(m,shin,q-.018*Z*s,v(-.12,.071,.061*s)*size,.032*size,
              PAINT[kind][0],CARAPACE[kind][0],bend=-Y,n=11)


def trunk(m, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    if dead:
        if kind == 'lich':
            reliquary(m)
        for i in range(9):
            x = -.256+i*.066
            p = v(x, .682+.34*x)
            vertebra(m, 0, p, unit(X+.34*Y), .062, kind)
    else:
        thin = .70 if kind == 'faerie' else 1.09 if kind == 'dragonyte' else .94
        # The ribcage widens into a powerful chest before the waist tucks up.
        sections = [(-.51, .478, .104, .111), (-.437, .487, .171, .171),
                    (-.352, .508, .195, .191), (-.241, .55, .157, .157),
                    (-.176, .568, .148, .158), (-.093, .575, .177, .177),
                    (.042, .593, .232, .221), (.163, .615, .276, .259),
                    (.29, .622, .239, .223), (.393, .628, .18, .16), (.461, .647, .07, .08)]
        first = len(m.xyz)
        n = 48
        rows = curved_sections([(v(x, y), r*thin, w*thin) for x, y, r, w in sections], 4, hide)
        for i, (p, r, w, tone) in enumerate(rows):
            for j in range(n):
                y, z = cos(tau*j/n), sin(tau*j/n)
                lat = exp(-((p[0]-.028)/.157)**2-((y-.34)/.42)**2)
                pec = exp(-((p[0]-.194)/.12)**2-((abs(z)-.47)/.38)**2) if y < 0 else 0
                rib = .009*lat*cos(110*p[0]+y*5)
                m.point(0, p+v(0, r*y-.021*pec, w*z*(1+.112*lat)+rib*z),
                        belly if y < -.79 else hide, SCALES)
            if i:
                m.join(first+n*(i-1), n)
        close(m, first, n)
        surface = np.asarray(m.xyz[first:]).reshape(len(rows),n,3)
        for s in SIDES:
            for i in range(12):
                for j in range(7):
                    k = 3+i*3+j%2
                    p, r, w, _ = rows[k]
                    idx = (s*(18-3*j-i%2))%n
                    normal = unit(surface[k,idx]-p)
                    run = unit(surface[k-2,idx]-surface[k+2,idx]-.025*Y)
                    shield(m,kind,0,surface[k,idx],.144*run,normal,
                           .266*(r+w)/2,i*11+j+3*s)
    for i in range(11):
        x = -.472+i*.067
        y = .682+.34*x if dead else .738+x*.29+.031*cos(i*.702)
        if kind == 'faerie':
            y -= .048
        a = v(x, y)
        length = .231 if kind == 'dragonyte' else .103 if not dead else .143
        height = (.119+.039*cos(i*.58))*(.47 if kind == 'faerie' else 1.38 if kind == 'dragonyte' else 1)
        if kind == 'dragonyte':
            spline(m,0,hide,[(a-.054*Y,.079),(a+v(-.015,.035),.076),
                   (a+v(-.094,height*.84),.041,edge),
                   (a+v(-.176,height+.028),.02,horn),
                   (a+v(-length,height+.018),.001,edge)],BONE,n=16,steps=7,
                   aspect=1.28,ridges=6)
            for s in SIDES:
                shield(m,kind,0,a+v(-.035,.001,.061*s),v(-.179,.055,.054*s),
                       v(0,.71,s*.71),.064,i*s)
            continue
        thorn(m, 0, a-.046*Y, v(-length, height+.036), .041,
              hide, edge, BONE if dead else SCALES, n=12)


def reliquary(m):
    # Woven brass cage around the phylactery, hung between the two necks.
    p = v(.369, .518)
    for i in range(7):
        a = i*tau/7
        out = v(cos(a), 0, sin(a))
        spline(m, 0, '92724b', [(p+out*r+y*Y, .005, shade) for y, r, shade in
              [(-.122, .008, '6e4531'), (-.087, .026, 'a28054'), (-.01, .066, '6e4531'),
               (.018, .068, 'cab082'), (.074, .042, 'a28054'), (.107, .011, '6e4531')]], METAL, n=7)
    for s in SIDES:
        def collar(t):
            return p+v(-.113*t*t, .105+.131*t, s*.153*t)
        chain(m,collar,13,.014,X)
        # A frayed brocade mantle sweeps back from the radius of the wing.
        def cloth(u, t):
            wave = .031*sin(43*u+4*t)+.011*sin(76*u-2*t)
            drop = .648-.09*u+.027*cos(14*u)+.016*sin(54*u)
            cut = abs(sin(pi*u*8))**5*(.128+.076*cos(21*u))
            fall = t*drop-(cut+.027*sin(181*u))*t**6
            # Lift the outer fold off the iliac crest and trailing hock.
            x = .261-.62*u-.48*t+.045*t*sin(12*u+4*t)
            lift = .062*exp(-((x+.317)/.186)**2-((t-.46)/.33)**2)
            return v(x,
                     .792-.054*u-.079*u*u-fall,
                     s*(.157+.241*sin(t*1.92)+wave+lift))
        for i in range(129):
            u = i/128
            for j in range(37):
                t = j/36
                tone = '54252a' if cos(26*u) > .41 else '231b22'
                if i%32 in (0,2) or j in (32,34):
                    tone = '926049'
                k = m.point(0, cloth(u, t), tone, 0)
                if i and j:
                    if s == 1:
                        m.tris.extend([(k-38,k-1,k), (k-38,k,k-37)])
                    else:
                        m.tris.extend([(k-38,k,k-1), (k-38,k-37,k)])
        for i in range(5):
            path = [(cloth(i/4, t)+.008*s*Z, .004-.002*t) for t in np.linspace(.1, 1, 18)]
            spline(m, 0, 'ab8358', path, METAL, n=7, steps=1)
        # A long loose chain drapes onto the outer fold. Split iron scales
        # shade the lining, leaving the phylactery clear between the ribs.
        def drape(t):
            return cloth(.031+.50*t,.237+.56*t+.151*sin(pi*t))+.016*s*Z
        chain(m,drape,33,.018,Z)
        for i in reversed(range(5)):
            a = cloth(.054+.143*i, .242)+.026*s*Z
            tip = a+v(-.205, -.129+.015*i, .039*s)
            scute(m,0,a+v(.072,.103,-.026*s),tip,s*Z,.099,'16161b','585051',METAL,.33)
            spline(m,0,'70523b',[(a+v(.017,.044,.018*s),.007),
                   (a+v(-.092,.007,.063*s),.006,'ba9763'),
                   (tip,.003)],METAL,n=7)
            thorn(m,0,a+.037*s*Z,v(-.164,.089-.011*i,.026*s),
                  .028,'322729','82705d',BONE,bend=-Y)
            m.oval(0,'bb8850',a+v(-.031,.02,.061*s),(.011,.013,.008),10,METAL)


def chain(m,path,count,radius,guide):
    """Interlocking elliptical links following the hanging cloth."""
    for i in range(count):
        t = i/(count-1)
        p = path(t)
        tangent = unit(path(t+.005)-path(t-.005))
        across = unit(np.cross(tangent,guide))
        if i%2:
            across = np.cross(across,tangent)
        outline = [(p+radius*(cos(a)*tangent+.61*sin(a)*across),
                    radius*.211,'b9956c' if sin(a)>.6 else '796044')
                   for a in np.linspace(0,tau,13)]
        spline(m,0,'73533c',outline,METAL,n=6,steps=1,guide=np.cross(tangent,across))


def thorax(m, bone, paint, path, finish, n, guide=Z):
    """Flared costal heads taper into a flattened shaft with a subcostal groove."""
    first = len(m.xyz)
    shaft = len(path)>=5
    count = 22 if m.name=='lich-dragon' else 32
    rings = 9 if shaft else 11
    spline(m,bone,paint,path,finish,count,rings,guide,1.27 if shaft else .71)
    pts = np.asarray(m.xyz[first:]).reshape(-1,count,3)
    centers = pts.mean(1)
    for k,p in enumerate(m.xyz[first:]):
        i,j = divmod(k,count)
        t = i/(len(pts)-1)
        a = tau*j/count
        groove = (.5+.5*cos(a+1.16+.48*t))**12 * sin(pi*t)
        flare = .35*exp(-((t-.18)/.074)**2)+.18*exp(-((t-.91)/.042)**2)
        grain = .047*cos(7*a+.5*sin(22*t))+.021*sin(11*a-16*t)
        p += (p-centers[i])*(flare+grain-.22*groove)
        m.colours[first+k] *= .93-.34*groove+grain+.11*flare


def vertebra(m, bone, p, axis, r, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    # The neural process and transverse wings grow from a pinched centrum.
    first = len(m.xyz)
    # The lich carries two cervical columns beneath linked bone plates.
    # Reserve its relief for the exposed vertebrae at the tail.
    encased = kind=='lich' and isinstance(bone,int)
    n = 16 if encased else 26
    m.loft(bone, hide, [(p+x*r*axis, r*h, r*w, c) for x, h, w, c in
           [(-.66,.61,.62,belly),(-.58,.85,.86,hide),(-.49,.89,.92,edge),
            (-.39,.84,.83,hide),(-.21,.68,.71,hide),(.06,.61,.64,belly),
            (.23,.66,.68,hide),(.42,.79,.84,hide),(.53,.87,.94,edge),
            (.59,.84,.88,hide),(.63,.67,.67,belly)]], n,BONE,axis,Z,smooth=2)
    side = unit(Z-axis[2]*axis)
    dorsal = unit(np.cross(side,axis))
    for j,q in enumerate(m.xyz[first:]):
        a = tau*j/n
        # Paired hollows, worn rims and the rough ventral keel.
        pit = exp(-((j//n-10)/4.3)**2)*cos(a)**8
        radius = q-p-axis*((q-p)@axis)
        q += radius*(.044*sin(7*a+j//n*.17)-.18*pit)
        m.colours[first+j] *= .96-.34*pit+.062*cos(5*a)
    for s in SIDES:
        d = side*s
        spline(m, bone, hide, [(p+d*.27*r, r*.46), (p+d*.91*r, r*.45, edge),
               (p+r*(d*1.23-axis*.25),r*.33), (p+r*(d*1.57-axis*.83),r*.14,hide)],
               BONE,n=12 if encased else 14,steps=3 if encased else 4,guide=Y,aspect=.72)
        if encased:
            continue
        # The paired articular processes bridge adjacent vertebrae without
        # fusing the joint. Carry the chipped tips on the original bone.
        base = p+r*(.45*d+.38*dorsal)
        tip = p+r*(.76*d+.71*dorsal+.69*axis)
        spline(m,bone,hide,[(base,r*.28),(base+r*.37*dorsal,r*.36,edge),
               (tip-.16*r*axis,.238*r),(tip,.26*r,edge),(tip+.09*r*axis,.17*r,belly)],
               BONE,n=14,steps=3,aspect=.74)
        if kind!='lich':
            # A cleft between the spur and the arch catches the light on
            # the otherwise bare neck and tail of the skeletal dragons.
            a = p+r*(.73*d+.52*dorsal-.19*axis)
            spline(m,bone,hide,[(base,.28*r),(a,.31*r,edge),
                   (a+.33*r*(dorsal-axis),.16*r),(a+.73*r*(dorsal-axis),.028*r,edge)],
                   BONE,n=12,steps=4,aspect=.63)


def tail_skin(m, kind, base, tip, rings):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    blade = kind in ('black', 'azure', 'gold')
    if not dead:
        height = .068 if blade else .035
        rings = [(p-height*min(1, i/4)*Y, r) for i, (p, r) in enumerate(rings)]
        if blade:
            rings[-2:] = [(v(-.204, .112, .652), .044), (v(-.034, .065, .555), .014)]
    # The long taper shares continuously varying weights across the return arc.
    steps = 8
    rows = curved_sections([(p, r, r*.91) for p, r in rings], steps, hide)
    frames = list(spine_frame(rows, Y))
    def joint(i):
        return blend(base, tip, np.clip((i/steps-3)/2, 0, 1))
    first = len(m.xyz)
    n = 16 if dead else 32
    for i, ((p, r, w, tone), (axis, up, side)) in enumerate(zip(rows, frames)):
        for j in range(n):
            angle = tau*j/n
            q = p+up*r*cos(angle)+side*w*sin(angle)
            q[1] = max(.001, q[1])
            m.point(joint(i), q, belly if dead or cos(angle) < -.71 else hide, BONE if dead else SCALES)
        if i:
            m.join(first+(i-1)*n, n)
    close(m, first, n)
    for i in range(2, len(rows)-1, 3):
        p, r, w, tone = rows[i]
        axis, up, side = frames[i]
        b = joint(i)
        if dead:
            vertebra(m, b, p, axis, r*1.16, kind)
        else:
            for j in range(-2, 3):
                angle = .62*j+.24*(i%2)
                out = up*cos(angle)+side*sin(angle)
                q = p+.88*r*out
                if q[1] < .034:
                    continue
                scute(m, b, q-axis*.023, q+axis*(.061+.43*r)+out*r*.32,
                      out, .38*r, hide, edge)
        h = (.98 if kind == 'dragonyte' else .58)*r+.018
        if kind != 'faerie' or i%2:
            thorn(m, b, p+.67*r*up, axis*h+up*(.28*r+h), h*.35,
                  hide, edge, BONE if dead else SCALES, bend=up, n=7)
        if kind == 'gold' and i < 36 and i%2:
            for s in SIDES:
                q = p+.63*r*up+.047*s*side
                spline(m, b, 'd7a456', [(q, .012), (q+.075*up+.086*axis, .019, 'ffe1a0'),
                      (q+.176*axis+.026*up+.071*s*side, .011),
                      (q+.259*axis-.013*up+.055*s*side, .001)], METAL, n=7)
        elif kind == 'ghost' and i%2:
            spline(m, b, web, [(p, .56*r), (p+.048*up+.06*axis, .69*r, edge),
                   (p+.143*axis+.068*side, .43*r), (p+.21*axis+.047*up, .001)],
                   ICE, n=9, guide=up, aspect=.61)
    p = rows[-1][0]
    if blade:
        for i in (-1, 0, 1):
            scute(m, tip, p-.097*X+.024*Y, p+v(.131-.057*abs(i), -.031, -.052+.042*i),
                  Y, .039, hide, edge, BONE)
    else:
        spline(m, tip, horn, [(rows[-4][0], .022), (p, .017, edge), (p+v(-.038, .052, -.026), .012),
               (p+v(-.102, .067, -.057), .001)], BONE, n=12, steps=4)


def shoulder_bone(m,kind,s,front,hip,knee,leg):
    """A flared acetabulum over the femur and a scapular shelf in front.
    Leave the centre of the socket recessed between the two bony lips."""
    hide, belly, horn, web, eye, edge = PAINT[kind]
    center = hip+s*.077*Z
    axis = unit(knee-hip)
    side = unit(np.cross(Z,axis))
    radius = .11 if front else .09
    first = len(m.xyz)
    count = 40
    for i,(r,h,c) in enumerate(((.14,-.26,belly),(.61,-.58,hide),(.93,-.33,hide),
              (1,-.12,horn),(.99,.06,hide),(.91,.18,edge),(.78,.24,edge),
              (.66,.20,hide),(.57,.037,horn),(.49,-.066,belly),(.2,-.12,belly))):
        for j in range(count):
            a = s*tau*j/count
            u = cos(a)
            bulge = 1+.08*cos(4*a)+.026*sin(9*a)
            rim = .07*cos(a*3+1.6)+.11*u
            q = center+radius*(r*bulge*(axis*u*(.88-.17*u)+side*sin(a))+s*(h+rim*r)*Z)
            m.point(leg,q,c,BONE)
        if i:
            m.join(first+(i-1)*count,count)
    close(m,first,count)
    # The long crest runs beyond the articular surface and forks over
    # the upper arm. Shallow grooves edge the broad chalk-white lobe.
    for j in (-1,0,1):
        outer = center+.067*axis+.052*j*side
        end = .41*hip+.59*knee+s*.051*Z+j*.022*side
        spline(m,leg,hide,[(outer,.022,horn),
               (.69*outer+.31*end+.008*s*Z,.023,edge),
               (.34*outer+.66*end,.012,hide),(end,.005,horn)],
               BONE,n=10,steps=4,guide=side,aspect=.51)
    if kind == 'bone':
        for j in range(3):
            p = center+v(-.039-.019*j,.07-.048*j,-.014*s)
            thorn(m,leg,p,v(-.117+.011*j,.068-.031*j,.033*s),.029,hide,horn,bend=-Y)
    elif kind == 'ghost':
        # Two layers of smoke roll off the socket and curl back around
        # the arm. Keep a window to the underlying bones.
        for j in range(5):
            path = []
            for i in range(30):
                t = i/29
                phase = t*9+1.1*j
                q = center+v(.054-.031*j-.126*t+.042*sin(phase)*t,
                        .079-.025*j-.285*t+.056*sin(phase)*t*t,
                        s*(.093*sin(pi*t)+.018*cos(phase)-.021*t))
                path.append((q,.021*(1-t*t)+.001,edge if i>17 else web))
            spline(m,leg,web,path,ICE,n=9,steps=1,guide=X,aspect=.38)
            spline(m,leg,edge,[(q+r*s*.37*Z,.19*r) for q,r,c in path],
                   ICE,n=5,steps=1,guide=X)
    elif front:
        # Antique embossed boss that closes the outer mantle strap.
        p = center+.034*s*Z
        m.loft(leg,'8a6946',[(p+d*s*Z,r,r,c) for d,r,c in
               ((-.05,.069,'251d21'),(-.016,.098,'462e28'),(-.004,.096,'b39669'),
                (.002,.084,'5b4235'),(.009,.058,'312328'),(.027,.021,'876746'))],
               24,METAL,s*Z,X,smooth=2)
        for j in range(8):
            a = j*tau/8
            direction = X*sin(a)+Y*cos(a)
            scute(m,leg,p+.021*s*Z,p+.085*direction+.004*s*Z,s*Z,
                  .014,'59362c','d2ad71',METAL)
        m.oval(leg,eye,p+.026*s*Z,(.017,.02,.012),10,LIGHT)


def limb(m, kind, s, front, hip, knee, ankle, leg, shin, paw, bulk):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    # A straighter radius under the chest and a raised heel behind the
    # stifle. Fit the flesh around the bone without moving the pivots.
    if front:
        knee = knee+v(.054, .009, .008*s)
        hip = hip+v(.024, .022, .019*s)
    else:
        knee = knee+v(.026, .024)
        hip = hip+v(-.014, .012)
    if kind != 'dragonyte':
        bulk *= .88 if front else .94
    if dead:
        shoulder_bone(m,kind,s,front,hip,knee,leg)
        for a, b, bone in ((hip, knee, leg), (knee, ankle, shin)):
            axis = unit(b-a)
            out = s*Z
            spline(m, bone, hide, [(a, .057, belly), (.9*a+.1*b, .061, edge),
                   (.74*a+.26*b-.018*X, .038), (.39*a+.61*b-.011*X, .026),
                   (.18*a+.82*b, .035), (.064*a+.936*b, .048, edge), (b, .041, horn)],
                   BONE, n=16, steps=4)
            # The ulna splays away from the thinner radius before meeting at
            # two ball-shaped condyles. Leave daylight through the gap.
            spline(m, bone, hide, [(a+.021*out, .028), (.77*a+.23*b+.059*out, .021, edge),
                   (.5*a+.5*b+.063*out+.018*X, .013), (.18*a+.82*b+.057*out, .018),
                   (b+.034*out, .026, edge)], BONE, n=10)
            for sign in SIDES:
                p = b+.032*sign*Z
                m.loft(bone, hide, [(p+axis*t, r, r*.94, c) for t, r, c in
                       [(-.038, .021, hide), (-.012, .037, edge), (.014, .038, hide), (.032, .023, horn)]],
                       12, BONE, axis, Z, smooth=3)
            if kind == 'ghost':
                for i in range(3):
                    q = a+i*.021*out
                    spline(m, bone, web, [(q, .023), (q+v(-.064, -.074, .039*s), .052, edge),
                          (.62*b+.38*q+v(-.071, .009, .067*s), .034),
                          (b+v(-.16-.031*i, -.044, .086*s), .001, edge)], ICE, n=8)
        thorn(m, shin, knee-.014*X, v(-.137, .065, .011*s), .047, hide, edge)
    else:
        hock = .38*knee+.62*ankle+(-.112*X+.031*Y if not front else .008*X)
        width = (.145 if front else .167)*bulk
        # The haunch bulges over the hip. The rear quarter turns inward
        # above a very narrow Achilles tendon, then widens over the toes.
        profile = [(ankle-.024*Y, .064*bulk, .066*bulk),
                   (ankle+.014*Y, .07*bulk, .069*bulk),
                   (.39*ankle+.61*hock, .052*bulk, .048*bulk),
                   (hock, .059*bulk, .056*bulk),
                   (.69*hock+.31*knee, .079*bulk, .069*bulk),
                   (.31*hock+.69*knee, .104*bulk, .089*bulk),
                   (knee, .091*bulk, .085*bulk),
                   (.82*knee+.18*hip, .66*width, .61*width),
                   (.54*knee+.46*hip+.019*X, .95*width, .83*width),
                   (.18*knee+.82*hip+.008*X, width, .92*width),
                   (hip+.027*Y, .99*width, .92*width),
                   (hip+.093*Y, .76*width, .74*width),
                   (hip+.126*Y, .47*width, .41*width),
                   (hip+.14*Y, .116*width, .11*width)]
        rows = curved_sections(profile, 3, hide)
        first = len(m.xyz)
        n = 32
        for i, (p, rx, rz, tone) in enumerate(rows):
            t = i/3
            joint = blend(shin, leg, np.clip((t-5)/2, 0, 1))
            for j in range(n):
                x, z = cos(tau*j/n), -sin(tau*j/n)
                deltoid = exp(-((t-9.83)/1.69)**2-((x-.23)/.57)**2)
                biceps = exp(-((t-8.06)/1.16)**2-((x-.71)/.29)**2)
                crease = exp(-((t-8.9-.76*x)/.246)**2)
                sinew = exp(-((t-3.1)/1.03)**2-((x+.73)/.18)**2)
                triceps = exp(-((t-8.5)/1.44)**2-((x+.64)/.31)**2)
                groove = exp(-((t-8.85)/1.92)**2-((x+.16+.16*(t-8.7))/.14)**2)
                relief = .22*deltoid+.14*biceps-.057*crease+.11*sinew+.18*triceps-.064*groove
                q = p+v(rx*x, 0, rz*z)*(1+relief)
                m.point(joint, q, tone*(1-.34*crease-.25*groove), SCALES)
            if i:
                m.join(first+n*(i-1), n)
        close(m, first, n)
        limb_shields(m,kind,s,rows,first,n,leg,shin,bulk,front)
    paw_skin(m, kind, s, paw, ankle, bulk)
    if front:
        m.tube(shin, '4789a6', .30*knee+.70*ankle, .251*knee+.749*ankle,
               .045 if dead else .064*bulk, .042 if dead else .06*bulk, 16, TEAM)


def paw_skin(m, kind, s, paw, ankle, bulk):
    """Four splayed digits carry the weight. The dewclaw curls up behind the wrist."""
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    w = bulk*(.78 if dead else 1)
    if dead:
        # Open spaces between the metacarpals lead to separate condyles.
        m.loft(paw,hide,[(ankle+Y*y, w*r, w*h, col) for y,r,h,col in (
               (-.051,.045,.036,horn),(-.033,.061,.063,edge),
               (-.007,.065,.066,hide),(.032,.042,.041,hide))], 18,BONE,smooth=3)
    else:
        p = ankle+v(.016*w,-.028)
        m.loft(paw,hide,[(p+Y*t,w*rx,w*rz,col) for t,rx,rz,col in (
               (-.056,.042,.059,web),(-.049,.069,.074,web),(-.032,.078,.084,hide),
               (-.009,.079,.086,hide),(.022,.071,.074,hide),
               (.038,.059,.063,hide),(.056,.05,.05,hide))], 26,coat,smooth=4)
    for i in (-1.5, -.5, .5, 1.5):
        root = ankle+v(-.009,-.007,.029*i)*w
        knuckle = ankle+v(.068-.016*abs(i),-.023,.054*i)*w
        toe = ankle+v((.152-.022*abs(i)-.006*i*s)*bulk,-.041,.068*i*bulk)
        axis = unit(v(1,0,.37*i+.07*s))
        side = np.cross(axis,Y)
        if dead:
            for a,b in ((root,knuckle),(knuckle,toe)):
                spline(m,paw,hide,[(a,.021*w,horn),(.85*a+.15*b,.028*w,edge),
                       (.52*a+.48*b,.017*w),(.28*a+.72*b,.016*w),
                       (.13*a+.87*b,.026*w,edge),(b,.019*w,belly)], BONE,n=12)
        else:
            spline(m,paw,hide,[(root,.025*w),(knuckle-.018*axis,.029*w),
                   (knuckle,.033*w),(.61*knuckle+.39*toe,.028*w),
                   (.38*knuckle+.62*toe,.023*w), (toe-.013*axis,.029*w),
                   (toe,.026*w)],coat,n=16,guide=side)
            # Flattened pads touch the same plane even on the slender faerie.
            m.loft(paw,web,[(v(toe[0],y,toe[2])-.022*w*axis,w*r,w*d,c)
                   for y,r,d,c in ((.001,.03,.016,web),(.009,.042,.022,web),
                                   (.026,.044,.026,hide),(.046,.032,.02,hide))],
                   16,coat,Y,axis,smooth=3)
            for j in range(5):
                t = j*.21
                q = (1-t)*knuckle+t*toe+(.024+.004*cos(t*tau))*w*Y
                scute(m,paw,q-.018*w*axis,q+.014*w*axis+.002*Y,Y,.022*w,
                      hide,edge,arch=.23)
            # Bony folds on the palm converge at the joint of each digit.
            spline(m,paw,hide,[(root+.034*w*Y,.008*w),
                   (.46*root+.54*knuckle+.034*w*Y,.012*w,edge),
                   (knuckle+.027*w*Y,.01*w)],coat,n=9,guide=side,aspect=.67)
        # A recurved keratin sheath grows out of a dark cuticle. Section depth
        # follows the arc rather than cutting a cone through the floor.
        tip = toe+(.094-.009*abs(i))*bulk*axis
        ivory = {'ghost':'cadada','azure':'bec4ca','gold':'daba7e',
                 'black':'655e6a','faerie':'896b75'}.get(kind,'c8b59c' if dead else '967960')
        # A dark socket and hooked tip contrast with the abraded ivory belly.
        # Carry the hard dorsal ridge down into the curled, cutting point.
        start = len(m.xyz)
        spline(m,paw,horn,[(toe-.012*w*axis,.023*w,web),
               (toe,.024*w,edge),(toe+.008*w*axis,.022*w,web),
               (.68*toe+.32*tip+.012*Y,.023*w,horn),
               (.34*toe+.66*tip+.008*Y,.017*w,ivory),
               (.07*toe+.93*tip-.013*Y,.009*w,horn),
               (tip-.039*Y,.0014,'261e1b')], BONE,n=16,steps=4,guide=side,aspect=1.18,ridges=5)
        claw = np.array(m.xyz[start:])
        crest = np.exp(-(((claw-toe)@side)/(.005*w))**2)*np.clip((claw[:,1]-.035)/.022,0,1)
        claw += (.008*w*crest)[:,None]*(Y+.32*axis)
        m.xyz[start:] = list(claw)
        m.colours[start:] = list(np.array(m.colours[start:])+.34*colour(ivory)*crest[:,None])
    q = ankle-.03*w*X+.043*w*s*Z
    spline(m,paw,hide,[(q,.023*w),(q+v(-.03,.01,.024*s)*w,.028*w,edge),
           (q+v(-.057,.005,.041*s)*w,.018*w,horn),
           (q+v(-.081,-.019,.044*s)*w,.011*w,horn),
           (q+v(-.08,-.053,.048*s)*w,.0012,web)],BONE,n=12,steps=4)


def throat(m, kind, neck, skull, spine, side):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    lift, poll, *_ = PROPORTIONS[kind]
    def centre(t):
        # Sweep the nape back into an S before reaching the jaw.
        return spine(t)+v(-.024*sin(pi*t)**2, lift*t)
    if dead:
        for i in range(10):
            t = (i+.5)/10
            a = centre(t)
            axis = unit(centre(t+.05)-centre(t-.05))
            r = .059*poll+.024*(1-t)
            vertebra(m, neck, a, axis, r, kind)
            thorn(m, neck, a-.031*X, v(-.135, .059+.022*cos(i)), .035, hide, edge)
            if kind == 'lich':
                out = v(.078, 0, .063*side)
                scute(m, neck, a+.61*out, a+out-.098*Y, out, .076, hide, edge, BONE)
                for s in SIDES:
                    p = a+s*r*Z
                    scute(m, neck, p+.033*Y, p+v(-.093, -.061, .026*s),
                          Z*s, .046, hide, edge, BONE)
                if i%2 == 0:
                    spline(m, neck, eye, [(a+Z*side*.051, .006), (a+X*.078, .009),
                           (a+v(.056, .061), .002)], LIGHT, n=6)
        spline(m, neck, belly, [(centre(i/10), .047-.0018*i) for i in range(11)], BONE, n=12)
        if kind == 'ghost':
            for s in SIDES:
                for i in range(8):
                    q = centre(.095+.108*i)+s*.049*Z
                    spline(m, neck, web, [(q, .033), (q+v(-.1, .032, s*.04), .043, edge),
                           (q+v(-.2, .009, s*.067), .024),
                           (q+v(-.294, .037-.036*(i%3), s*.088), .001)],
                           ICE, n=9, guide=Y, aspect=.51)
        return
    thin = .58 if kind == 'faerie' else 1.06 if kind == 'dragonyte' else .94
    def radius(t):
        return .096*poll+(.263*thin-.096*poll)*max(0, 1-t)**2.1
    def joint(t):
        # A flared breast shield can reach past the top of the neck.
        # Finish the handoff at the skull rather than extrapolating its weight.
        return blend(neck, skull, np.clip((t-.81)*3,0,1))
    def point(t, a, lift=0):
        r = radius(t)
        x = cos(a)*(r+lift)
        z = sin(a)*(.89*r+lift)
        return centre(t)+v(x, 0, z)
    start = len(m.xyz)
    n = 48
    for i in range(49):
        t = i/48
        for j in range(n):
            angle = -tau*j/n
            relief = .013*thin*exp(-((cos(angle)-.27+.21*t)/.17)**2)
            m.point(joint(t), point(t, angle, relief), hide, SCALES)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)
    # The long pointed ends of the breast plates stand proud of the next row.
    # Roll the lower edge under so every overlap casts a narrow shadow.
    for i in range(-5, 13):
        t = .091+.067*i
        start = len(m.xyz)
        width = 25
        for row, (offset, height, tone) in enumerate(((.086, -.009, hide), (.043, .006, belly),
               (.009, .014, belly), (-.019, .018, belly), (-.029, .021, edge),
               (-.035, .014, horn), (-.038, -.007, hide))):
            for j in range(width):
                a = (j/12-1)*1.23
                # The exposed edge angles down into a separate spear point
                # below each collar. Two flutes flank its raised midrib.
                peak = exp(-(a/.19)**2)
                flute = exp(-((abs(a)-.36)/.12)**2)
                roll = max(0,1-abs(offset+.021)/.064)
                u = t+offset+.146*abs(a)**.81-.024*peak*roll
                k = height*(.65+.38*cos(a))-.007*abs(a)**4+(.017*peak-.006*flute)*roll
                if u < .05:
                    # The keel turns under the chest between the front legs.
                    z = .05-u
                    rise = (.029+.045*(1-thin))*sin(z*12.7)
                    p = point(.05, a, thin*k)+v(rise-1.24*z*z, -.79*z, -.154*z*sin(a))
                else:
                    p = point(u, a, thin*k)
                # The sternum projects farther forward than the throat.
                # Keep the breast shields outside the pectoral muscles
                # where the two lofts overlap, rolling in at the flanks.
                keel = .136 if kind == 'faerie' else .069
                p += X*keel*exp(-((u-.024)/.215)**2)*cos(a)**1.4
                c = tone if j not in (0, width-1) else hide
                shade = (.32+.47*cos(a)**2+.21*peak-.16*flute)*(.8 if row == 5 else 1)
                m.point(joint(u), p, colour(c)*shade, BONE)
                if j and row:
                    f = len(m.xyz)-1
                    m.tris.extend([(f-width-1, f-width, f), (f-width-1, f, f-1)])
        if i < 0:
            continue
        a = centre(t)-.74*radius(t)*X
        h = (.179 if kind == 'dragonyte' else .106)*thin
        thorn(m, neck, a, v(-h-.047, .082), .032*thin, hide, edge, SCALES)
        for s in SIDES:
            for j in range(3):
                angle = s*(1.09+j*.68+.2*(i%2))
                out = v(cos(angle), 0, sin(angle))
                p = point(t, angle)
                run = v(-.105, -.075-.018*j, .024*s)*thin
                shield(m,kind,joint(t),p+.012*Y,run,out,.041*thin,i*8+j+.3*s)
            if kind == 'black':
                p = point(t, 2.38*s)
                thorn(m, neck, p, v(-.153, -.092, .047*s), .029, hide, horn)
    if kind == 'gold':
        # Locks roll around a common wave. The lighter guard hairs trail
        # farther than the broad, flattened underlayers over the shoulder.
        for s in SIDES:
            for i in range(21):
                q = centre(.953-.025*i)+s*.071*Z
                phase = i*1.33+.21*s
                for layer in range(3):
                    path = []
                    for j in range(29):
                        t = j/28
                        a = 10.1*t+phase+layer*.27
                        t1 = t*(1+.07*layer)
                        pos = q+v(-(.392+.103*cos(phase))*t1+.047*sin(a)*t,
                                  .071*sin(t*pi)-(.301+.124*sin(i*.75))*t1+.064*sin(a)*t,
                                  s*(.147*t+.091*sin(t*pi)+.038*sin(a)+layer*.018))
                        r = (.024,.007,.003)[layer]*(1-.29*t)*(1-t**2)+.0008
                        path.append((pos,r,('b98043','e5ad61','f5d490')[layer] if j < 24 else 'ffe6ab'))
                    spline(m,neck,edge,path,METAL,n=8,steps=1,guide=Y,aspect=.44)


def mask(m, kind, skull, jaw, p):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    face = len(m.xyz)
    # Deep temporal fossae, raised parietal vault and a long hooked upper bill.
    thin = .87 if kind == 'faerie' else 1.07 if kind == 'dragonyte' else 1
    sections = [(-.146, .008, .039, .037), (-.109, .011, .078, .091),
                (-.054, .012, .102, .127), (.012, .009, .109, .137),
                (.069, .004, .098, .126), (.112, -.004, .088, .109),
                (.157, -.012, .07, .092), (.204, -.025, .054, .083),
                (.247, -.034, .051, .081), (.276, -.039, .056, .084),
                (.314, -.049, .054, .069), (.345, -.062, .043, .049),
                (.362, -.076, .035, .027), (.363, -.105, .016, .009)]
    rows = curved_sections([(p+v(x, y), h*thin, w*thin) for x, y, h, w in sections], 3, hide)
    start = len(m.xyz)
    n = 56
    for i, (q, h, w, tone) in enumerate(rows):
        x = q[0]-p[0]
        for j in range(n):
            angle = tau*j/n
            y, z = cos(angle), sin(angle)
            orbit = exp(-((x-.093)/.066)**2-((y-.09)/.47)**2)
            ridge = exp(-((x-.068)/.083)**2-((y-.51)/.22)**2)
            nose = exp(-((x-.297)/.035)**2-((y-.19)/.38)**2)
            orbit_depth = .034 if dead else .021
            cheek = exp(-((x-.013)/.074)**2-((y+.44)/.29)**2)
            hollow = exp(-((x-.184)/.048)**2-((y+.18)/.28)**2)
            surface = w-orbit*orbit_depth+.012*ridge-.016*nose+.023*cheek-(.027 if dead else .009)*hollow
            q0 = q+v(0, h*y+.009*max(0, y)**9, surface*z)
            shade = 1-.87*orbit-.63*nose+.33*ridge+.19*cheek-(.91 if dead else .29)*hollow
            m.point(skull, q0, tone*max(.07, shade), coat)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)
    # A row of raised shields continues over the bridge of the snout.
    for i in range(7):
        a = p+v(.308-.042*i, .004+.018*i)
        scute(m, skull, a, a+v(-.095, .045+.004*i), Y, .026+.006*i,
              hide, edge, coat, arch=.068)
        if i in (0, 3, 6) and kind not in ('gold', 'azure', 'faerie'):
            thorn(m, skull, a, v(-.038, .052+.006*i), .017, hide, horn)
    mandible(m, kind, skull, jaw, p, thin)
    for s in SIDES:
        eye_socket(m, kind, skull, p, s, thin)
        # Recessed nostril on an inclined oval rim.
        out = unit(v(.284, .46, s))
        along = unit(np.cross(Y, out))*s
        up = np.cross(out, along)*s
        width = .032 if dead else .022
        q = p+v(.299, -.031, s*.068*thin)
        # A sunken, teardrop-shaped nasal cup with a raised outer fold.
        n = 36
        start = len(m.xyz)
        for i, (z,r,col) in enumerate(((.004,.06,'0b090f'),(.006,.76,'130e14'),
                  (.011,.92,web),(.014,1.04,hide),(.013,1.15,edge),
                  (.009,1.31,hide),(-.009,1.61,hide))):
            for j in range(n):
                a = tau*j/n
                x = cos(a)
                y = .56*sin(a)*(1+.39*x)-.18*x
                pos = q + width*r*(x*along+s*y*up)+out*(z-.004*x*x+.003*s*sin(a))
                m.point(skull,pos,colour(col)*(.86+.23*s*sin(a)),coat)
            if i:
                # The surface spreads outward from the centre of the cup.
                idx = start+(i-1)*n
                for j in range(n):
                    a,b = idx+j,idx+(j+1)%n
                    m.tris.extend([(a,a+n,b+n),(a,b+n,b)])
        for j in range(1,n-1):
            m.tris.append((start,start+j,start+j+1))
        for i in range(4):
            q = p+v(.177-.053*i, .027+.019*i, s*(.064+.008*i))
            scute(m, skull, q, q+v(-.153, .086+.016*i, .053*s), v(.2, .8, s),
                  .034, hide, edge, coat)
        if not dead:
            for i in range(5):
                q = p+v(.196-.042*i, -.058+.004*i, s*(.063+.012*i))
                thorn(m, skull, q, v(-.065-.009*i, -.064+.008*i, .055*s),
                      .017+.002*i, hide, horn)
            # Imbricated scales narrow as they run toward the nostril.
            for row in range(3):
                for i in range(8):
                    x = .166+.017*i+.007*(row%2)
                    y = -.048+.019*row-.13*(x-.166)
                    z = .083-.057*(x-.217)-.012*max(0,row-1)
                    q = p+v(x,y,s*z*thin)
                    scute(m,skull,q+.014*X-.006*s*Z,q+v(-.016,.005,.006*s),
                          v(.1,.34*row,s),.011+.002*cos(i+row),hide,edge,arch=.23)
        else:
            # Open arch of the jugal below the hollow cheek.
            spline(m, skull, hide, [(p+v(.021, -.048, .11*s), .021),
                   (p+v(.116, -.062, .103*s), .012, edge),
                   (p+v(.198, -.066, .076*s), .008),
                   (p+v(.253, -.056, .064*s), .014, edge)], BONE, n=11)
            # The antorbital opening separates the nasal bone and maxilla.
            q = p+v(.209,-.024,s*.071)
            m.loft(skull,'211b20',[(q+s*Z*z,w,h,col) for z,w,h,col in (
                   (-.019,.028,.022,web),(.004,.035,.021,web),(.009,.028,.015,'120f15'))],
                   22,0,s*Z,X,smooth=3)
            spline(m,skull,hide,[(q+v(-.042,-.031,s*.019),.008),
                   (q+v(-.024,.018,s*.012),.009,edge),
                   (q+v(.006,.022,s*.007),.006,edge),
                   (q+v(.046,-.002,s*.006),.012)],BONE,n=12,steps=5)
        horns(m, kind, skull, p, s)
    if kind == 'lich':
        coronet(m, skull, p)
    # Fit the whole articulated head together, including horns and teeth.
    # The long back-swept crests retain their reach behind the smaller face.
    lift, _, length, depth, width = PROPORTIONS[kind]
    points = np.asarray(m.xyz[face:])-p
    x, y, z = points.T
    crest = np.clip(-x/.38, 0, 1)
    nose = np.clip((x-.13)/.24, 0, 1)
    z *= (width+.025)*(1-.11*nose)
    y *= depth+.035+.09*crest
    y += lift-(.024 if dead or kind == 'dragonyte' else .012)*nose
    x *= length+.038+.09*crest
    m.xyz[face:] = list(points+p)


def eye_socket(m, kind, skull, p, s, thin):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    out = unit(v(.433, .136, s))
    along = unit(np.cross(Y, out))*s
    up = np.cross(out, along)*s
    c = p+v(.096, .008, .102*s*thin)
    # The pale bone rim wraps around a dark orbit. The living eye sits farther
    # forward with an iris, a narrow vertical pupil and separate lid margins.
    h = .041 if dead else .021
    m.loft(skull, '151219', [(c+z*out, w, h*r) for z, w, r in
           [(-.024, .031, .58), (-.006, .068, 1), (.009, .058, .88), (.013, .029, .43)]],
           22, 0, out, along, smooth=3)
    orb = c+.012*out
    iris = .017 if kind == 'lich' else .022 if dead else .015
    m.loft(skull, eye, [(orb+out*z, iris*w, iris*t, col) for z, w, t, col in
           [(-.008, 1.35, 1, eye), (.001, 1.16, .94, eye), (.006, .91, .81, eye),
            (.009, .67, .59, 'e9ffff' if dead else eye), (.01, .12, .16, 'ffffff' if dead else eye)]],
           18, LIGHT, out, along, smooth=2)
    if not dead:
        m.loft(skull, '120d15', [(orb+out*z, w, h0) for z, w, h0 in
               [(.006, .004, .014), (.011, .003, .012), (.012, .001, .005)]], 18, 0, out, along)
        m.oval(skull, 'ffffec', orb+.011*out+.005*up+.004*along, (.003, .003, .003), 8, LIGHT)
        # Segmented radial fibres underneath the pupil and limbal ring.
        for i in range(32):
            a = tau*i/32
            d = cos(a)*along+.91*sin(a)*up
            if abs(cos(a))<.28:
                continue
            spline(m,skull,eye,[(orb+.005*d+.0091*out,.00035),
                   (orb+.009*d+.0084*out,.00071,'fff1aa' if i%3 else eye),
                   (orb+.014*d+.0055*out,.00025)],LIGHT,n=6,steps=2,guide=out)
    else:
        # The necromantic glow trails toward the temple through the empty orbit.
        q = orb+.003*out
        spline(m, skull, eye, [(q+.021*along-.01*up, .002), (q, .013, 'b9fff8'),
               (q-.027*along+.015*up, .006), (q-.056*along+.049*up, .001)], LIGHT, n=9)
        if kind != 'lich':
            spline(m, skull, '4aeae0', [(q, .006), (q-.056*along+.038*up, .009),
                   (q-.104*along+.059*up, .004), (q-.137*along+.103*up, .001)], ICE, n=7)
    # A thin dark margin turns over into a raised fold at the brow. Follow
    # the globe from temple to tear duct, tapering at both corners.
    folds = ((-.003,-.009,'151219'),(0,0,web),(.003,.003,hide),(.006,.004,edge),
             (.009,.002,hide),(.013,-.002,web),(.018,.001,hide),
             (.025,.003,hide),(.034,-.012,hide),(.038,-.038,hide))
    for sign in SIDES:
        for j in range(57):
            t = j/56
            arc = sin(pi*t)**.84
            y = (.5-t)*.036+sign*h*(1 if dead else .57)*arc
            x = (t-.5)*(.148 if dead else .106)
            pos = c+along*x+up*y+out*(.006+.012*arc)
            for k,(rise,d,col) in enumerate(folds):
                flare = rise*(.59+.49*arc)*(1.3 if dead else 1)
                q = pos+sign*flare*up+(.65*t-.32)*rise*along+d*out
                q += out*(.0028*sin(37*t+2*sign+rise*41)*arc*min(1,abs(rise)*46))
                m.point(skull,q,colour(col)*(1 if sign > 0 else .7),coat)
                if j and k:
                    d0 = len(m.xyz)-1
                    a,b,e = d0-len(folds)-1,d0-len(folds),d0-1
                    if sign*s > 0:
                        m.tris.extend([(a,e,d0),(a,d0,b)])
                    else:
                        m.tris.extend([(a,d0,e),(a,b,d0)])
    if not dead:
        for i in range(7):
            t = i/6
            q = c+(.058-.133*t)*along+(.013+.062*t)*up+.015*out
            scute(m,skull,q-.009*out,q+v(-.046-.037*t,.023+.026*t,.022*s),
                  out,.013+.006*t,hide,edge,arch=.28)
    spline(m, skull, hide, [(p+v(.21, -.019, s*.081), .011),
           (c+.036*up+.013*along, .022, edge), (p+v(.014, .079, s*.135), .037),
           (p+v(-.103, .103, s*.18), .022, edge), (p+v(-.214, .146, s*.222), .001, horn)],
           coat, n=12, steps=4)
    spline(m, skull, hide, [(p+v(.181, -.048, s*.077), .013),
           (p+v(.099, -.044, s*.109), .017, edge), (p+v(.012, -.037, s*.134), .024),
           (p+v(-.092, -.008, s*.167), .018, edge), (p+v(-.225, .022, s*.221), .001, horn)],
           coat, n=12, steps=4)


def mandible(m, kind, skull, jaw, p, thin):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    gape = {'green':.008, 'gold':.007, 'azure':.006, 'red':.014,
            'black':.198, 'faerie':.165, 'dragonyte':.127}.get(kind, .174)
    def lower(t):
        return p+v(.052+(.281-.27*gape)*t, -.092-(.031+gape)*t+.009*t**6)
    def upper(t, side):
        x = .086+.261*t
        y = -.082-.017*t+.008*sin(pi*t)-.003*sin(4*pi*t)
        z = (.103-.042*t+.004*sin(3*pi*t)-.024*t**8)*thin
        return p+v(x,y,z*side)
    if not dead:
        # The tongue, gums and chin move with the jaw. Keep the palate and
        # upper teeth on the cranium so that the roar exposes both rows.
        m.loft(jaw, hide, [(lower(t)-.016*Y, .038-.011*t, .093-.055*t**2)
               for t in (0, .23, .47, .71, .88, 1)], 22, coat, X, Y, smooth=3)
        m.loft(jaw, '511a27', [(lower(t)+.011*Y, .016-.008*t, .075-.047*t)
               for t in (0, .23, .47, .71, .91)], 18, 0, X, Y, smooth=3)
        if gape < .1:
            m.loft(jaw, '301a22', [(lower(t)+(.012+gape*t*.31)*Y, .016+.003*t, .066-.041*t)
                   for t in (.08, .27, .54, .79, .96)], 16, 0, X, Y, smooth=2)
            if kind == 'red':
                m.loft(jaw, 'e94414', [(lower(t)+.019*Y, .006, .071-.039*t)
                       for t in (.14,.32,.49,.63,.88)],16,LIGHT,X,Y,smooth=2)
        else:
            spline(m, jaw, '922b48', [(lower(.17), .018), (lower(.58)+.015*Y, .024),
                   (lower(.75)+.047*Y, .014), (lower(.93)+.02*Y, .004)], 0, n=12)
    else:
        spline(m, jaw, hide, [(lower(.86)-.061*Z, .013), (lower(.99)-.037*Z, .025),
               (lower(1.02), .019, edge), (lower(.99)+.037*Z, .025), (lower(.86)+.061*Z, .013)], BONE)
    chin = .126 if dead or kind == 'dragonyte' else .082
    thorn(m, jaw, lower(.95)-.019*Y,v(-.014,-chin,.002),.029,hide,horn,bend=X,n=14)
    for s in SIDES:
        q = p+v(.022, -.032, s*.091)
        path = [(q, .045), (q+v(-.012, -.058, s*.014), .049, edge)]
        for t in (.19, .48, .69, .83, .97, 1.02):
            path.append((lower(t)+v(0, -.013, s*(.083-.049*t**2)), .025-.004*t, hide))
        spline(m, jaw, hide, path, coat, n=14, steps=4)
        for i in range(3):
            a = q+v(.031*i, -.031-.023*i, .016*s)
            thorn(m, jaw, a, v(-.113+.014*i, -.074, .039*s), .024-i*.003, hide, horn)
        # A scalloped maxilla wraps around the sockets of the larger fangs.
        # Each lower tooth passes inside the upper row as the jaw closes.
        lip = []
        gum = []
        for i in range(19):
            t = i/18
            r = (.011 if dead else .016)*(.93+.12*cos(t*tau*4))
            lip.append((upper(t,s)+Y*.006,r,edge if dead and i%3==0 else hide))
            gum.append((lower(t)+v(0,.001,(.084-.047*t*t)*s),r*.76))
        spline(m,skull,hide,lip,coat,n=16,guide=Y,aspect=1.11)
        spline(m,jaw,hide,gum,coat,n=12,guide=Y,aspect=1.24)
        if not dead:
            for i in range(16):
                t = (i+.4)/16
                q = upper(t,s)+s*.014*Z
                out = unit(v(.13+.69*t**5,-.28,s))
                scute(m,skull,q+v(.006,.026,-.011*s),q+v(-.009,-.011,.001*s),
                      out,.012,hide,edge,arch=.23)
            for i in range(11):
                t = (i+.42)/11
                q = lower(t)+v(0,-.013,(.102-.047*t*t)*s)
                scute(m,jaw,q+v(.018,.014,-.006*s),q+v(-.022,-.021,.001*s),
                      v(.16,-.31,s),.017,hide,edge,arch=.34)
            for i in range(6):
                t = .19+i*.119
                q = lower(t)+v(0,-.031,s*(.079-.047*t*t))
                thorn(m,jaw,q,v(-.091+.062*t,-.072+.019*sin(i*3.5),s*.034),
                      .019-.009*t,hide,horn,bend=X,n=11)
        else:
            # Sparse bone spurs follow the lower mandibular arch.
            for i in range(4):
                t = .28+.2*i
                q = lower(t)+v(0,-.019,s*(.091-.047*t*t))
                thorn(m,jaw,q,v(-.067+.036*t,-.048+.025*cos(i*4.8),s*.021),
                      .015,hide,edge,bend=X,n=10)
        for row in (0, 1):
            count = 11 if row else 13
            for i in range(count):
                t = (i+.47+.12*cos(i*3.1+s))/count
                fang = i in (3,count-2)
                if row:
                    root = lower(t)+v(0, .003, (.079-.044*t**2)*s)
                    length = .027+.024*fang
                    delta = v(-.003, length, -.002*s)
                else:
                    root = upper(t,s)-.003*Y
                    length = .038+.038*fang
                    delta = v(-.015,-length,-.003*s)
                if gape < .1:
                    delta *= .65 if kind == 'red' else .51
                delta *= .95+.26*cos(4.2*i+row+s*.21)
                r = .011 if fang else .0068+.001*sin(i)
                if gape < .1:
                    r *= .72
                spline(m, jaw if row else skull, 'baa582',
                       [(root,r*.84,'745947'),(root+.17*delta+.002*X,r,'927059'),
                        (root+.34*delta+.005*X,r*.83),
                        (root+.68*delta+.005*X,r*.47,'dac9ae'),
                        (root+delta,.0007,'f1dfc7')], BONE,n=12,steps=3)


def horns(m, kind, skull, p, s):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    b = p+v(-.036, .061, .084*s)
    if kind == 'green':
        frill(m, skull, p, s)
        return
    if kind == 'faerie':
        for i in range(3):
            a = b+v(.054*i, 0, -.022*i*s)
            path = [(a, .034), (a+v(-.181, .065, .078*s), .024),
                    (a+v(-.304, .141, .129*s), .017, edge),
                    (a+v(-.411, .18+.081*i, .176*s), .009),
                    (a+v(-.536, .186+.122*i, .205*s), .004, edge),
                    (a+v(-.624, .263+.092*i, .235*s), .0008)]
            spline(m, skull, horn, path, BONE, n=12, steps=6, ridges=6)
        # Twin tapered barbels curl away from the jaw hinge.
        for i in range(2):
            q = p+v(.059-.026*i, -.073, .082*s)
            path = [(q,.009), (q+v(.048, -.11, (.089+.022*i)*s),.006),
                    (q+v(.133-.029*i,-.192,.153*s),.004,edge),
                    (q+v(.159-.076*i,-.282,.097*s),.003),
                    (q+v(.116-.079*i,-.417,.047*s),.0017,eye),
                    (q+v(.187-.098*i,-.493+.073*i,.096*s),.0006,eye)]
            spline(m, skull, horn, path, BONE, n=10, steps=8)
    elif kind == 'red':
        # The main ram horn descends behind the ear, then curls back toward the sky.
        profile = [(0, 0, 0, .057), (-.081, .011, .061, .071), (-.195, -.009, .12, .064),
                   (-.28, -.022, .141, .05), (-.345, .012, .149, .046),
                   (-.366, .091, .149, .034), (-.325, .168, .135, .022),
                   (-.327, .203, .127, .013), (-.354, .214, .114, .008), (-.391, .19, .096, .001)]
        spline(m, skull, horn, [(b+v(x, y, s*z), r) for x, y, z, r in profile],
               BONE, n=26, steps=13, ridges=12)
        spline(m, skull, horn, [(b, .048), (b+v(-.072, .09, .037*s), .033),
               (b+v(-.152, .152, .04*s), .016, edge), (b+v(-.229, .136, .049*s), .001)],
               BONE, n=12, steps=8, ridges=5)
        for i in range(4):
            q = b+v(-.058-.046*i, .053, .062*s+i*.021*s)
            thorn(m, skull, q, v(-.062, .056, .008*s), .016, hide, horn)
    elif kind == 'gold':
        spline(m, skull, horn, [(b, .061), (b+v(-.118, .053, .094*s), .051, edge),
              (b+v(-.182, .148, .118*s), .036), (b+v(-.136, .247, .097*s), .018),
              (b+v(-.045, .293, .036*s), .001, 'ffeaba')], METAL, n=16, steps=11, ridges=9)
        for i in range(5):
            q = b+v(.037*i, -.023, .018*s)
            spline(m, skull, edge, [(q, .019), (q+v(-.122, .096, .023*s), .011),
                   (q+v(-.171, .156, .036*s), .008, horn),
                   (q+v(-.26, .162, .062*s), .001)], METAL, n=9, steps=3)
    elif kind == 'black':
        for i in range(2):
            q = b-.043*i*Y
            spline(m, skull, horn, [(q, .059), (q+v(-.136, .083, .101*s), .056, edge),
                  (q+v(-.235, .108-.057*i, .135*s), .044),
                  (q+v(-.345, .179-.107*i, .192*s), .037),
                  (q+v(-.474, .226-.138*i, .235*s), .018),
                  (q+v(-.587, .203-.178*i, .279*s), .001)],
                  BONE, n=24, steps=15, ridges=9)
    else:
        height = .059 if kind == 'azure' else .171 if kind == 'dragonyte' else .223
        length = .421 if kind == 'dragonyte' else .371
        path = [(b, .056), (b+v(-.068, .022, .059*s), .07, edge),
                (b+v(-.154, .035, .126*s), .054),
                (b+v(-.22, .04+height*.31, .156*s), .046),
                (b+v(-.301, .034+height*.46, .189*s), .032),
                (b+v(-length, .046+height, .177*s), .0012)]
        if kind == 'azure':
            path.insert(-1, (b+v(-.347, .059, .19*s), .021))
            path[-1] = (b+v(-.453, .141, .179*s), .001)
        spline(m, skull, horn, path, ICE if kind == 'azure' else BONE,
               n=24, steps=14, ridges=8)
        if kind == 'azure':
            for i in (2, 4):
                q = path[i][0]
                spline(m, skull, horn, [(q, .027), (q+v(-.059, .061, .031*s), .021),
                       (q+v(-.049, .109, .04*s), .002, 'e8faff')], ICE, n=10, steps=5)
        if kind != 'lich':
            q = b+v(.067, .009, -.026*s)
            spline(m, skull, horn, [(q, .034), (q+v(-.085, .087, .042*s), .03, edge),
                   (q+v(-.19, .114, .067*s), .018), (q+v(-.257, .211, .075*s), .001)],
                   BONE, n=12, steps=7, ridges=5)
        if kind in DEAD:
            q = b-.059*Y
            spline(m, skull, horn, [(q, .041), (q+v(-.175, .04, .119*s), .031),
                   (q+v(-.337, .096, .202*s), .019, edge),
                   (q+v(-.476, .077, .235*s), .001)], BONE, n=11, steps=7, ridges=6)
        elif kind == 'dragonyte':
            for i in range(8):
                q = b+v(-.032*i, .009+.011*i, .052*s+.017*s*i)
                scute(m, skull, q, q+v(-.116, .038, .045*s), s*Z, .048, hide, edge, BONE)
    for i in range(4):
        q = p+v(-.022, .031-.027*i, .101*s)
        d = v(-.238+.015*i, .054-.061*i, (.105+.022*i)*s)
        if kind in DEAD:
            if i%2 == 0:
                thorn(m, skull, q, 1.22*d, .036, hide, edge, n=10)
        elif kind == 'gold':
            for j in range(5):
                path = []
                for k in range(22):
                    t = k/21
                    phase = 7*t+.82*i+.21*j
                    pos = q + d*t*(1.59+.1*j)+v(.041*t*sin(phase),
                          .019*j+.057*t*cos(phase)-.116*t*t,.034*s*sin(phase)*t)
                    path.append((pos,(.018 if not j else .006)*(1-t**2)+.0008,
                                 'f3cf86' if j%2 else 'b67937'))
                spline(m,skull,edge,path,METAL,n=9,steps=1,guide=Y,aspect=.51)
        else:
            scute(m, skull, q, q+d, s*Z, .041, hide, edge, BONE, .56)
            for j in range(3):
                start = q+v(.017,-.008*j,.023*s)
                tip = q+(.81-.15*j)*d+v(0,-.013*j,.046*s)
                scute(m,skull,start,tip,s*Z,.021,hide,edge,SCALES,.36)
    if kind == 'ghost':
        # Slivers of frost spill from the temporal arch beside the empty orbit.
        for i in range(5):
            q = p+v(.047,.031-.021*i,.123*s)
            spline(m,skull,edge,[(q,.004),(q+v(-.093,.027,.063*s),.009),
                   (q+v(-.221,.084-.032*i,.11*s),.014,'96bec3'),
                   (q+v(-.333,.047-.039*i,.126*s),.006),
                   (q+v(-.511+.037*i,.112-.073*i,.132*s),.0007,'d3fdf8')],
                   ICE,n=9,steps=8,guide=Y,aspect=.27)


def frill(m, skull, p, s):
    # A scalloped frill spreads radially behind the cheek. The recessed
    # membrane follows the root and tip of each projecting ray exactly.
    def spoke(i, t):
        root = p+v(.023-.021*i, .061-.025*i, s*.109)
        reach = v(-.346+.009*i, .249-.09*i, s*(.158+.01*i))
        return root+t*reach+sin(t*pi)*v(-.026, .041-.014*i, .026*s)
    for i in range(7):
        path = [(spoke(i, t), .002+.024*(1-t), '83714d' if t > .77 else '52603a')
                for t in np.linspace(0, 1, 16)]
        spline(m, skull, '52603a', path, BONE, n=10, steps=1)
        if i == 0:
            continue
        for j in range(13):
            f = j/12
            arc = sin(f*pi)
            for k in range(15):
                t = k/14
                r = t*(.921-.264*arc*t*t)
                q = spoke(i-1+f, r)-.033*s*arc*Z*sin(t*pi)
                colour = 'a0894b' if k == 14 else '293725' if not j or j == 12 else '556434'
                u = m.point(skull, q, colour, VEINS)
                if j and k:
                    m.tris.extend([(u-16, u-15, u), (u-16, u, u-1)])


def coronet(m, skull, p):
    c = p+v(-.013, .079)
    m.loft(skull, '745436', [(c+t*Y, w, w*.96, col) for t, w, col in
           [(0, .119, '3c291f'), (.006, .129, 'b08a54'), (.014, .127, '683e29'),
            (.033, .125, '52382a'), (.039, .132, '9e7749'), (.045, .127, '37231b')]], 36, METAL)
    for i in range(9):
        a = i*tau/9
        out = v(cos(a), 0, sin(a))
        q = c+.122*out+.029*Y
        tip = q+v(-.058, .113+.043*cos(3*a))+.019*out
        scute(m, skull, q-.017*Y, tip, out, .023, '735435', 'd0ad7b', METAL)
        thorn(m, skull, q, tip-q, .013, '88633d', 'c4a06a', METAL, bend=out, n=7)
    for j in range(2):
        q = c+.139*X+.048*Y+.012*j*X
        r = .044-.015*j
        m.loft(skull, 'af905a' if not j else '36ffeb',
               [(q, .71*r, r), (q+.011*X, .6*r, .85*r), (q+.021*X, .23*r, .36*r)],
               4, LIGHT if j else METAL, X, Z)


def pinion(m, kind, s, shoulder, ulna, fan, joints, root, elbow, wrist, lift):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    # Lift the carpus and taper into it along a swept leading edge.
    wrist = wrist+v(.054, .068 if kind != 'black' else .023)
    # Deltoid and triceps swell at the shoulder. The forearm has a narrow
    # second shaft and a pronounced wrist with a recurved thumb claw.
    spline(m, shoulder, hide, [(root, .087), (.81*root+.19*elbow, .069 if dead else .105, edge),
            (.55*root+.45*elbow, .033 if dead else .076), (.19*root+.81*elbow, .041),
            (elbow, .067, edge)], coat, n=16, steps=4)
    spline(m, ulna, hide, [(elbow, .061), (.82*elbow+.18*wrist, .043 if dead else .063),
            (.47*elbow+.53*wrist, .028 if dead else .05),
            (.21*elbow+.79*wrist, .022 if dead else .035), (wrist, .054, edge)],
            coat, n=14, steps=4)
    spline(m, ulna, hide, [(elbow-.02*X, .026), (.63*elbow+.37*wrist-.054*X, .018, edge),
            (.28*elbow+.72*wrist-.05*X, .014), (wrist-.019*X, .031)], coat, n=10)
    spline(m, ulna, horn, [(wrist-.018*Y, .041), (wrist+v(.028,.039),.038,hide),
            (wrist+v(.051, .059), .029,edge),(wrist+v(.089,.062),.018),
            (wrist+v(.128, .045), .011),(wrist+v(.15, .009), .001)],
            BONE, n=16, steps=8,ridges=6)
    thorn(m, ulna, elbow, v(-.164, -.054, .047*s), .051, hide, horn)
    if not dead:
        # Interlocking carpal plates wrap around the exposed leading edge.
        for i in range(10):
            t = .078+.092*i
            q = (1-t)*elbow+t*wrist
            r = .065-.031*t
            direction = unit(elbow-wrist)
            for j in range(3):
                normal = unit(s*Z*cos(.94*j)+X*sin(.94*j))
                normal = unit(normal-direction*(normal@direction))
                shield(m,kind,ulna,q+r*normal,.101*direction+.011*normal,
                       normal,r*.61,i+5*j)
        for i in range(7):
            t = .16+.117*i
            q = (1-t)*root+t*elbow+.053*s*Z
            scute(m, shoulder, q, q+v(-.147, -.093, .049*s), Z*s, .049, hide, edge)
    fold = .16 if kind == 'black' else .034
    if dead:
        ribs = [v(-.898, 1.18+lift, s*.999), v(-1.036, .893+lift*.87, s*.878),
                v(-1.056, .594+lift*.71, s*.692), v(-.919, .407+lift*.58, s*.493),
                v(-.61, .408+lift*.36, s*.312)]
    else:
        ribs = [v(-.893, .968+lift, s*(.97-fold)), v(-1.004, .748+lift*.71, s*(.891-fold)),
                v(-.98, .463+lift*.48, s*(.778-fold)), v(-.841, .362+lift*.44, s*(.596-fold)),
                v(-.604, .448+lift*.27, s*.403)]
    fingers = [joints[2], joints[2], joints[1], joints[0], joints[0]]
    def curve(i, t):
        if i == len(ribs):
            return (1-t)*wrist+t*elbow
        arc = v(-.046, .044, s*.049) if dead else v(-.054, .052, s*.079)
        return (1-t)*wrist+t*ribs[i]+arc*sin(pi*t)
    for i, bone in enumerate(fingers):
        path = []
        for j in range(25):
            t = j/24
            knuckle = exp(-((t-.36)/.044)**2)+exp(-((t-.73)/.038)**2)
            r = (.024-.016*t+.013*knuckle) if dead else (.034-.026*t+.006*knuckle)
            path.append((curve(i, t), r*(1.36 if not i else .89), edge if knuckle > .41 else hide))
        spline(m,bone,hide,path,coat,n=24 if dead else 16,steps=2 if dead else 1)
        end = ribs[i]
        thorn(m, bone, end, unit(end-curve(i, .93))*.104, .018, edge, horn)
        if i == 0:
            for j in range(5):
                q = curve(0, .15+j*.095)
                thorn(m, bone, q, v(-.101, .027, .059*s), .023, hide, horn)
        if dead:
            for t in (.36, .73):
                q = curve(i, t)
                thorn(m, bone, q, v(-.055, -.046, -.06*s), .026, hide, edge)
                axis = unit(curve(i,t+.03)-curve(i,t-.03))
                # The two knuckles taper towards the articular groove. An
                # oblique tendon ridge joins each one to the next phalanx.
                m.loft(bone,hide,[(q+axis*x,r,r*.93,tone) for x,r,tone in [
                    (-.057,.012,belly),(-.032,.024,hide),(-.022,.032,edge),
                    (-.011,.036,hide),(-.005,.028,belly),(.003,.031,horn),
                    (.012,.037,edge),(.023,.033,hide),(.049,.017,belly)]],
                    16 if kind=='lich' else 22,BONE,axis,Y if abs(axis[1])<.9 else X,
                    smooth=2 if kind=='lich' else 3)
                for side in (SIDES if kind!='lich' else (s,)):
                    d = unit(np.cross(axis,Z))*side
                    line = [(curve(i,t+dt)+d*r,w,col) for dt,r,w,col in [
                        (-.145,.013,.003,hide),(-.062,.018,.006,edge),
                        (-.013,.029,.009,hide),(.009,.028,.007,edge),
                        (.049,.019,.005,hide),(.141,.011,.002,belly)]]
                    spline(m,bone,hide,line,BONE,n=10,steps=3,guide=Z,aspect=.57)
    # Use the same parametric boundary for ribs, membranes and veins so
    # the whole assembly stretches with its two neighbouring finger bones.
    fingers.append(ulna)
    for i in range(4 if dead else 5):
        if kind == 'bone' and i != 0:
            # A few petrified tendons still span the weathered knuckles.
            # Each attaches to its own digit as the wing folds.
            for t in (.36,.73):
                if i == 3 and t > .5:
                    continue
                a = curve(i,t)
                b = curve(i+1,t+.021)
                def tendon(u):
                    return (1-u)*a+u*b+v(-.016,-.026,.018*s)*sin(u*pi)
                path = [(tendon(u),.004+.023*(2*u-1)**6,edge if u<.1 else hide)
                        for u in np.linspace(0,1,17)]
                spline(m,lambda u: blend(fingers[i],fingers[i+1],u),hide,
                       path,BONE,n=8,steps=1,aspect=.42)
                # Shredded cords of desiccated tissue pull taut across
                # the wide gaps. Their fibres share the joint transition.
                for strand in range(6):
                    offset = (strand-2.5)*.0046
                    line = []
                    for j in range(31):
                        u = j/30
                        taut = sin(pi*u)
                        pos = tendon(u)+v(offset*1.6,offset,.003*sin(5*u+strand))
                        pos += taut*v(.003*sin(13*u+strand),-.004*strand,.006*cos(4*u))
                        r = .0017+.0031*(2*u-1)**4
                        line.append((pos,r,edge if strand%3 else hide))
                    spline(m,lambda u: blend(fingers[i],fingers[i+1],u),hide,
                           line,BONE,n=7,steps=1,aspect=.73)
                scute(m,fingers[i],a,a+v(-.046,-.104-.037*cos(12*t+i),.021*s),
                      s*Z,.019,hide,horn,BONE,.28)
            continue
        def surface(t, f):
            arc = sin(t*pi)
            if dead:
                depth = .17*arc+.236*abs(sin(t*pi*4))**.61
                if kind == 'bone':
                    depth = .43*arc+.223*abs(sin(t*pi*5))**.52
            else:
                depth = .224*arc**.74+.024*abs(sin(t*pi*5))
            r = f-depth*f**4
            q = (1-t)*curve(i, r)+t*curve(i+1, r)
            billow = arc*sin(f*pi)
            wrinkle = .013*arc*sin(t*31+2*f)*f
            wrinkle += .006*arc*f**3*sin(t*52-13*f+.6*i)
            q += v(.033, -.048, -.048*s)*billow+s*wrinkle*Z
            return q
        def weight(t):
            return blend(fingers[i], fingers[i+1], t)
        steps = 20 if kind=='bone' else 42
        apex = m.point(fan, wrist, hide, VEINS)
        grid = {}
        def corner(k, j):
            if j == 0:
                return apex
            if (k, j) not in grid:
                t = k/20
                tone = edge if j == steps else web
                grid[k, j] = m.point(weight(t), surface(t, j/steps), tone, VEINS)
            return grid[k, j]
        across = 20 if kind=='bone' else 34
        for k in range(across+1):
            t = k/across
            for j in range(1, steps+1):
                # Emit only referenced corners around the two open windows.
                if kind == 'bone':
                    if not k or (k-5)**2+(j-13)**2 < 6 or (k-14)**2+(j-8)**2 < 7:
                        continue
                    m.tris.append((corner(k-1, j), corner(k, j-1), corner(k, j)))
                    if j > 1:
                        m.tris.append((corner(k-1, j), corner(k-1, j-1), corner(k, j-1)))
                    continue
                f = j/steps
                tone = web
                if k in (0,across) or j == 1:
                    tone = hide
                elif j == steps:
                    tone = edge
                elif f>=.9 and k%5:
                    tone = belly if kind == 'gold' else web
                if kind == 'ghost' and (k in (1,across-1) or f>.9):
                    tone = 'aedddb'
                # Thin amber light between heavy fingers. Darken the roots
                # and the bands of fibrous web adjacent to each arm.
                tint = colour(tone)
                if not dead:
                    light = sin(pi*t)**.73*sin(pi*f*.86)
                    tint *= .23+.49*light+.05*sin(43*t+6*f)
                u = m.point(weight(t), surface(t, f), tint, VEINS)
                if not k:
                    continue
                m.tris.append((u-steps, apex if j == 1 else u-1, u))
                if j > 1:
                    m.tris.append((u-steps, u-steps-1, u-1))
        if kind == 'bone':
            continue
        # Narrow veins fork out of the web and terminate in the scallops.
        for j in range(3):
            start = .24+.17*j
            target = .23+.216*j
            def vein_t(t):
                return .012+(target-.012)*t**1.36
            path = [(surface(vein_t(t), start+(1-start)*t), .0038-.0024*t)
                    for t in np.linspace(0, 1, 13)]
            spline(m, lambda t: weight(vein_t(t)), hide if kind != 'ghost' else edge,
                   path, VEINS, n=5, steps=1)
            # At the outer third the radial veins branch into finer
            # capillaries. Their anchors use the same two digit weights.
            for a in (.37,.68):
                t0 = vein_t(a)
                def branch(t):
                    return t0+t*(.21+.068*cos(i+j))+t*.019*sin(8*t+i)
                branch_path = [(surface(branch(t),start+(1-start)*(a+(1-a)*t)),
                                .00252-.0017*t) for t in np.linspace(0,1,16)]
                spline(m,lambda t: weight(branch(t)),edge if dead else hide,
                       branch_path,VEINS,n=6,steps=1)
        path = [(surface(t,1),.004+.002*abs(sin(5*pi*t))) for t in np.linspace(0,1,across+1)]
        spline(m, weight, edge if kind == 'ghost' else horn, path, VEINS, n=6, steps=1)
        if kind == 'ghost':
            for j in range(1+i%2):
                k = (.25,.51,.73,.47)[i]-.25*j
                q = surface(k,1)
                phase = 2.71*i+1.81*j
                reach = .127+.051*cos(phase)
                path = []
                for t in np.linspace(0,1,27):
                    wave = sin(7*t+phase)
                    p = q+v(-reach*t-.021*t*wave,.028*t*wave-.036*t,.034*s*t)
                    path.append((p,.024*(1-t*t)+.0009,edge if t>.77 else web))
                spline(m,weight(k),web,path,ICE,n=8,steps=1,guide=Y,aspect=.28)


def moth(m, bone, pos, face, lobe):
    # The silken wing is framed by a broad dark rim and a branching vein
    # network. Violet ocelli grow lighter in the centre of each cell.
    def surface(h, t):
        end = .93-.169*h*h-.071*abs(sin(2*pi*h))**.61
        return pos(.019+t*end, h)+face*(.017*sin(t*pi)*sin(4*pi*h))
    for j in range(49):
        h = j/24-1
        for i in range(31):
            t = i/30
            q = surface(h, t)
            spot = exp(-((t-.63)/.099)**2-((abs(h)% .5-.25)/.107)**2)
            rim = exp(-((t-.878)/.027)**2)
            brightness = .6+.42*sin(t*pi)+.31*abs(sin(2*pi*h))
            paint = colour('682371')*brightness+colour('cc73db')*(spot+.18*rim)
            if i < 4 or i >= 29 or abs(h) > .96:
                paint = colour('38143d')
            u = m.point(bone, q, paint, VEINS)
            if i and j:
                m.tris.extend([(u-32, u-1, u), (u, u-31, u-32)])
    for i in range(5):
        h = i*.5-1
        spline(m, bone, '3e143e', [(surface(h, t), .016-.011*t) for t in np.linspace(0, 1, 26)],
               BONE, n=8, steps=1)
        q = surface(h, 1)
        thorn(m, bone, q, .106*unit(q-surface(h, .9)), .013, '602661', '321534')
        if i == 4:
            continue
        for j in range(3):
            for branch in SIDES:
                start = .14+.16*j
                path = []
                for t in np.linspace(0, 1, 13):
                    x = h+.25+branch*.25*(1-t**.93)
                    y = start+(.38-.079*j)*t
                    path.append((surface(x, y)+.006*face, .007-.003*t))
                spline(m, bone, '381631', path, VEINS, n=5, steps=1)
    spline(m, bone, '361232', [(surface(h, 1), .006) for h in np.linspace(-1, 1, 49)], BONE, n=7, steps=1)
