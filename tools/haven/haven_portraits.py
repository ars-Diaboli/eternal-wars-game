"""Close combat heads and millinery. Local measurements below use thousandths of a battle unit."""
from math import cos, sin, tau

import numpy as np

from skin import (BLUE, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LINEN, METAL,
                  PALE, SHADOW, SIDES, X, Y, Z, colour, unit, v)

FLESH = 10

# Half sections down the brow, sockets, alar wings, philtrum, lips and chin.
# Front ordinates sample a denser grid around the nose and mouth. The back
# closes with arcs to form a complete cranium even under an open helmet.
SECTIONS = (
    # y, width, nape, forward profile
    (-74, 23, -12, (38, 38, 37, 37, 36, 34, 30, 25, 16, 8, 1)),
    (-71, 31, -23, (53, 53, 52, 51, 49, 45, 37, 29, 21, 12, 0)),
    (-65, 36, -32, (61, 61, 60, 59, 57, 52, 45, 36, 25, 14, -2)),
    (-59, 39, -39, (62, 62, 61, 60, 57, 53, 46, 37, 26, 13, -3)),
    (-53, 41, -43, (59, 59, 59, 58, 56, 52, 46, 37, 27, 14, -4)),
    (-50, 42, -46, (59, 59, 59, 58, 55, 53, 46, 37, 27, 14, -4)),
    (-46, 43, -49, (64, 64, 63, 61, 58, 53, 47, 38, 28, 15, -4)),
    (-43, 43, -50, (65, 65, 64, 62, 58, 54, 48, 39, 29, 15, -4)),
    (-42, 43, -51, (62, 62, 61, 60, 57, 53, 48, 39, 29, 15, -4)),
    (-41, 43, -52, (65, 65, 64, 63, 59, 54, 48, 40, 29, 15, -4)),
    (-38, 43, -53, (65, 66, 65, 63, 60, 55, 49, 40, 30, 16, -4)),
    (-35, 44, -54, (63, 64, 63, 62, 59, 55, 50, 40, 30, 16, -3)),
    (-29, 45, -57, (64, 65, 63, 61, 58, 55, 51, 42, 31, 16, -3)),
    (-27, 45, -58, (72, 67, 64, 63, 58, 56, 52, 43, 32, 16, -3)),
    (-25, 46, -59, (77, 74, 68, 66, 59, 56, 52, 43, 33, 17, -2)),
    (-22, 46, -61, (81, 79, 71, 66, 59, 56, 53, 44, 34, 18, -1)),
    (-18, 47, -64, (81, 79, 70, 63, 58, 56, 54, 46, 35, 18, 0)),
    (-14, 48, -66, (78, 75, 66, 60, 57, 56, 55, 47, 36, 19, 1)),
    (-10, 48, -68, (73, 71, 63, 58, 55, 55, 54, 47, 36, 19, 1)),
    (-6, 48, -69, (70, 68, 62, 56, 54, 53, 52, 46, 36, 20, 2)),
    (0, 48, -70, (66, 64, 60, 54, 51, 49, 47, 44, 36, 20, 2)),
    (5, 49, -71, (65, 63, 59, 56, 53, 52, 50, 45, 37, 20, 2)),
    (10, 49, -72, (66, 65, 64, 63, 63, 62, 59, 53, 43, 24, 2)),
    (15, 50, -73, (66, 66, 66, 65, 65, 63, 60, 54, 43, 24, 1)),
    (21, 51, -74, (64, 64, 63, 63, 62, 61, 58, 52, 42, 25, 0)),
    (32, 52, -73, (62, 62, 62, 61, 60, 58, 55, 49, 39, 24, -2)),
    (44, 51, -70, (58, 58, 57, 56, 55, 53, 50, 43, 35, 20, -3)),
    (55, 47, -63, (51, 51, 50, 50, 48, 46, 42, 36, 29, 16, -6)),
    (66, 38, -55, (38, 38, 38, 37, 36, 34, 31, 27, 20, 12, -8)),
    (74, 25, -40, (21, 21, 21, 20, 19, 17, 15, 12, 8, 2, -10)),
    (78, 11, -25, (0, 0, 0, -1, -2, -3, -4, -5, -7, -9, -12)),
)
FRACTIONS = (0, .073, .144, .228, .312, .435, .562, .70, .83, .945, 1)


def mm(x, y, z=0):
    return .001*v(x, y, z)


def seal(m, start, n):
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])


def refine(m, start, n, along=2, around=2):
    """Uniform cubic splines around each section and along the uncapped profile.

    All points belong to one bone and field. Filter the colours and projected
    portrait coordinates with the same basis as the surface.
    """
    def cubic(values, steps, cyclic):
        size = len(values)
        t = np.arange(size*steps if cyclic else (size-1)*steps+1)/steps
        base = np.floor(t).astype(int)
        u = (t-base)[:,None,None]
        indices = np.array([base-1,base,base+1,base+2])
        a,b,d,e = values[indices%size if cyclic else indices.clip(0,size-1)]
        return ((1-u)**3*a+(4-6*u*u+3*u**3)*b+(1+3*u+3*u*u-3*u**3)*d+u**3*e)/6

    rows = (len(m.xyz)-start)//n
    data = np.column_stack((m.xyz[start:],m.colours[start:],m.finish[start:]))
    data = cubic(data.reshape((rows,n,-1)),along,False)
    data = cubic(data.swapaxes(0,1),around,True).swapaxes(0,1)
    new_rows, width, channels = data.shape
    data = data.reshape((-1,channels))
    m.xyz[start:] = list(data[:,:3])
    m.colours[start:] = list(data[:,3:6])
    field = m.finish[start][0]
    m.finish[start:] = [(field,*uv) for uv in data[:,7:]]
    for arr in (m.bones,m.weights):
        arr[start:] = [arr[start]]*len(data)
    del m.tris[-2*n*(rows-1):]
    for row in range(new_rows-1):
        m.join(start+row*width,width)
    seal(m,start,width)


def cord(m, bone, points, radii, paint, finish, guide, count=5, depth=1, smooth=1):
    """Sweep a strand through the supplied centres with a transported section."""
    start = len(m.xyz)
    for i, p in enumerate(points):
        tangent = unit(points[min(i+1, len(points)-1)]-points[max(i-1, 0)])
        side = unit(np.cross(tangent, guide))
        guide = np.cross(side, tangent)
        for k in range(count):
            angle = tau*k/count
            m.point(bone, p+.001*radii[i]*(cos(angle)*guide + depth*sin(angle)*side),
                    paint[i] if isinstance(paint, tuple) else paint, finish)
        if i:
            m.join(start+count*(i-1), count)
    if smooth > 1:
        refine(m,start,count,smooth,1)
    else:
        seal(m,start,count)


def features(m, head, c, angel, bald):
    spirit = m.name == 'radiant-spirit'
    field = 20 if bald else 21 if spirit else 22 if angel else 16
    skin, shadow, lit = ('efbd93', 'a36145', 'ffddb2') if angel else ('ce926b', '8a503d', 'f1b58b')
    hair = 'a56e43' if angel else '603c2b' if bald else '46261a'
    dark = '5f3827' if angel else '38211c'
    lip = 'bc6456' if spirit else 'ae6452'
    chin = {'zealot':1.16, 'inquisitor':1.12, 'archer':.92, 'guardian':.97,
            'marksman':1.05, 'seraph':1.06, 'radiant-spirit':.79}.get(m.name, 1.)
    beard = {'footman':.49, 'crusader':.3, 'marksman':.44, 'archer':.41, 'zealot':.28,
             'pikeman':.37, 'guardian':.29, 'inquisitor':.24}.get(m.name,.0)
    jaw = colour('5e4336')
    # Treat the face as the front of a curved surface. Keep painted UVs
    # stable across the brow, but do not stretch the eye across the ear.
    start = len(m.xyz)
    half = 17
    for k, (y, width, back, row) in enumerate(SECTIONS):
        taper = max(0., min(1., (-y-18)/35))
        width *= 1+(chin-1)*taper
        contour = [(x, width*f) for x, f in zip(row, FRACTIONS)]
        for t in range(1, 8):
            a = tau*t/28
            contour.append((row[-1]+(back-row[-1])*sin(a), width*cos(a)))
        for i in range(-half, half):
            j = abs(i)
            x, z = contour[j]
            f = z/width
            if j >= 5 and -57 <= y <= -19:
                # Blend the planes of the cheek continuously past the denser
                # lip sections. Prevent lip creases extending to the ear.
                t = (y+57)/38
                plane = (1-t)*SECTIONS[3][3][min(j,10)]+t*SECTIONS[16][3][min(j,10)]
                if j <= 10:
                    x = .18*x+.82*plane
                width0 = (39+8*t)*(1+(chin-1)*taper)
                z += f*(width0-width)*min(1.,(j-4)*.36)
            h = y+max(0., -y-32)*.49*f**3
            if j <= 5 and -48 <= y <= -35:
                h -= (f/.44)**2*2 if not spirit else -.42
            if j < 5 and -28 <= y < 0:
                x += (x-57)*(-.22 if spirit else .052 if bald else 0)
            x += taper*(1.9 if bald else -3.2 if spirit else 0)
            pigment = skin
            if -46 <= y <= -38 and j < 5:
                pigment = '572421' if y == -42 else lip if y >= -43 else 'd48672'
            elif -4 <= y <= 6 and 2 <= j <= 8 or -28 <= y <= -25 and j in (1, 2):
                pigment = shadow
            elif -22 <= y <= -18 and j == 0 or y in (-14,-10) and 4 <= j <= 7:
                pigment = lit
            elif j > 9:
                pigment = 'b87952' if bald or angel else hair
            idx = m.point(head, c+mm(x,h,z if i < 0 else -z), pigment, FLESH)
            u = .96-.84*f
            t = (.2 if bald else .145)-h/(93 if bald else 86)
            if j > 9 or t < .01:
                # Stay above the painted brow on the scalp and behind the ears.
                u,t = .24+.032*f,.038+.009*cos(.12*h)
            m.finish[idx] = (field,u,min(.98,t))
            if pigment == skin and -70 <= y < -22 and j < 11:
                coverage = min(1., max(0., (-y-27)/20 + (f-.63)*1.57))
                amount = beard*coverage*(1+.28*cos(i*83+y*6))
                m.colours[idx] = (1-amount)*m.colours[idx]+amount*jaw
        if k:
            m.join(start+2*half*(k-1),2*half)
    refine(m,start,2*half,3,3)
    likeness(m,start,c,angel,spirit,bald)
    # Sample the finished skin so scars and laughter lines follow the cheek,
    # including the regions where the width changes towards the jaw.
    surface = np.array(m.xyz[start:]).reshape((-1,102,3))[:,21:82]
    def skin_point(y,z):
        y += c[1]*1000
        z += c[2]*1000
        row = np.searchsorted(surface[:,30,1],y*.001)
        p = surface[max(0,row-5):row+6]
        xz = np.array([np.interp(-z*.001,-r[:,2],r[:,0]) for r in p])
        ys = np.array([np.interp(-z*.001,-r[:,2],r[:,1]) for r in p])
        return v(np.interp(y*.001,ys,xz)+.0001,y*.001,z*.001)

    if beard:
        # Plant individual beard hairs on the cheek, jaw and underside of the chin.
        rng = np.random.default_rng(len(m.name)*97)
        for i in range(round(3600*beard)):
            k = rng.integers(1,38)
            j = rng.integers(1,20)
            if j < 11 and 15 <= k <= 32 or k > 28 and j < 5:
                continue
            s = 1 if i%2 else -1
            idx = start+102*k+51-s*round(j*1.5)
            p = m.xyz[idx]
            a,b = m.xyz[idx+1]-p,m.xyz[idx+102]-p
            normal = unit(np.cross(a,b))
            u,w = rng.random(2)
            root = p+a*u+b*w+.0001*normal
            end = root+.00094*normal-.0015*Y-.0005*X+.00055*(u-.5)*Z
            m.spike(head,'603e30' if i%4 else 'a36a4c',root,end,.00039,FUR,3)
    for s in SIDES:
        eye(m, head, c, s, spirit, skin, shadow, hair, dark, skin_point)
        ear(m, head, c, s, skin, shadow, lit)
        a = skin_point(-26.7 if spirit else -27.6,6.6*s)
        m.oval(head,'40201b',a,(.00165,.00128,.00265),9,FLESH)
        # Tighten the crease under the nose, where the cheek meets the muzzle.
        rim = [skin_point(y,z*s) for y,z in ((-28,8),(-27,11),(-24,12),(-20,10))]
        cord(m,head,rim,(.16,.33,.32,.13),shadow,FLESH,X,6)
        # Oblique fold from the wing of the nose past the mouth.
        if not angel:
            line = [skin_point(-25-24*t,s*(11+12*t-3*t*t)) for t in np.linspace(0,1,16)]
            cord(m, head,line,[.15+.66*sin(tau*i/30) for i in range(16)],
                 '9f6047', FLESH, X, 6)
        if bald:
            for i in range(3):
                line = [skin_point(-4-i-t*(3+1.6*i),s*(29+t*10))
                        for t in np.linspace(0,1,7)]
                cord(m,head,line,(.1,.32,.5,.5,.46,.32,.1),'ac6648',FLESH,X,5)
    if bald:
        for i in range(3):
            y = 22+6*i
            line = [skin_point(y+.7*cos(9*t+i)+2.5*t*t, (23+i*2)*t) for t in np.linspace(-1,1,32)]
            cord(m,head,line,[.10+.17*sin(tau*j/62) for j in range(32)],'b77959',FLESH,Y,5)
        # Diagonal scar cuts across one temple and reappears below the eye.
        for y,z in ((41,34),(-7,30)):
            line = [skin_point(y-23*t,z-6*t+.5*sin(17*t)) for t in np.linspace(0,1,15)]
            cord(m,head,line,[.22+1.68*sin(tau*i/28) for i in range(15)],'a55a48',FLESH,X,7)
            cord(m,head,[p+.001*X+.00065*Z for p in line],
                 [.12+.91*sin(tau*i/28) for i in range(15)],'e4a181',FLESH,X,6)


def likeness(m, start, c, angel, spirit, bald):
    '''Shape the orbital rim, malar plane, jaw hinge and soft tissue together.

    Lengths are thousandths of the bind unit. The soldier portraits share a
    kit, but have different noses, cheek hollows and lower facial heights.
    '''
    nose, hollows, bone, chin, length = {
        'footman':    (2.1, 3.8, 3.7, 3.4, 1.05),
        'pikeman':    (6.2, 6.7, 5.2, 6.2, 1.09),
        'guardian':   (5.0, 5.4, 5.1, 5.9, 1.07),
        'archer':     (1.8, 4.1, 3.0, 3.1, 1.04),
        'marksman':   (3.3, 5.3, 4.5, 4.6, 1.08),
        'crusader':   (2.5, 4.4, 4.2, 4.3, 1.06),
        'zealot':     (3.5, 7.1, 6.5, 6.7, 1.08),
        'inquisitor': (3.7, 6.8, 6.5, 6.8, 1.07),
        'seraph':     (2.4, 4.3, 4.7, 5.1, 1.05),
        'radiant-spirit': (1.8, 2.4, 3.0, 2.2, 1.03),
    }[m.name]
    data = (np.array(m.xyz[start:])-c)*1000
    x,y,z = data.T
    w = np.abs(z)
    a = np.clip((x+3)/32,0.,1.)
    def pad(h,r,d,b):
        return a*np.exp(-((y-h)/r)**2-((w-d)/b)**2)

    # Concave temples, sloping brows and cheek bones catching the key light.
    arch = pad(9+.17*w,5.6,18,17)
    cheek = pad(-16+.18*w,8,32,12)
    hollow = pad(-34+.1*w,15,34,11)
    crease = pad(-34,13,12-.47*(y+26),2.6)
    bags = pad(-6+.1*(w-20),3,20,10)
    socket = pad(1,6,21,14)
    x += arch*(2.3 if spirit else 4.8) + .82*bone*cheek - .87*hollows*hollow
    x -= 1.7*socket + 1.4*bags + (1. if angel else 2.4)*crease
    x += (nose-2.6)*pad(-19,13,0,6) + 2.9*pad(-24,4,8,3.8)
    x -= 2.2*pad(-27,2.4,6,3) + 1.1*pad(-32,4,0,1.9)
    x += .72*chin*pad(-61,9,0,16) - (1 if spirit else 1.8)*pad(-60,6,0,3)
    x += 2.3*pad(-18,10,17,7)-1.9*pad(-44,5,17,3.5)
    x += .8*np.sin(.137*z+.04*y)*pad(-20,46,21,22)
    y += .7*np.sin(z*.09)*pad(-40,10,10,16)
    y += (length-1.026)*np.minimum(y,0)
    # A flatter skull vault and narrower mandible remove the round doll silhouette.
    y -= np.maximum(y-26,0)*(.11 if bald else .055)
    z *= 1-.06*pad(-39,12,39,14) + .038*cheek
    z *= 1-.054*np.exp(-((y-28)/15)**2)
    m.xyz[start:] = list(c+.001*data)

    # Broken, warm colour at the cheeks and nose, cooler around the beard.
    rgb = np.array(m.colours[start:])
    sun = .68*cheek + .48*pad(-23,9,4,10) + .25*pad(-12,10,40,9)
    rgb *= 1 + sun[:,None]*np.array([.18,-.18,-.15])
    rgb *= (1+.16*arch-.24*hollow-.29*bags-.31*socket-.27*crease)[:,None]
    if not angel:
        pores = np.sin(z*1.72+y)*np.cos(z*.54-1.6*y)
        stain = np.sin(z*.31+y*.14)*np.cos(.19*y-z*.07)
        rgb *= (1.+.085*pores+.075*stain)[:,None]
        # Beard shadow runs below the lip, around the mouth and along the jaw.
        density = .58 if m.name in ('archer','footman','marksman') else .24 if bald else .34
        area = np.clip(pad(-36,4,9,9)+pad(-61,15,18,25)+pad(-46,16,36,13),0,1)
        rgb *= 1.-(density*area)[:,None]*np.array([.93,.84,.64])
    m.colours[start:] = list(np.clip(rgb,0.,1.))


def eye(m, head, c, s, spirit, skin, shadow, hair, dark, skin_point):
    '''An almond cut by two lid margins, with the iris under the top lid.'''
    start = len(m.xyz)
    ice = m.name in ('guardian','pikeman','seraph','inquisitor','radiant-spirit')
    iris = colour('527071' if ice else '755131')
    white, rim = colour('b39c87'), colour('713c31')
    warm, low = colour(skin), colour(shadow)
    ink = colour('211919')
    cols = 49
    rows = 24
    for i in range(cols):
        t = i/(cols-1)*2-1
        z = s*(20.1+9.3*t)
        r = (1-t*t)**.72
        center = .28+1.26*t+.23*s
        low_lid = center-(1.96 if spirit else 1.46)*r
        high_lid = center+(2.72 if spirit else 1.86)*r*(1-.16*t)
        # Lay the moist cornea over the socket. Blend the far edges of the
        # lower lid and upper fold into the head so no eyeball protrudes.
        base = skin_point(center,z)[0]
        depth = .34+2.55*r
        def put(y,d,pigment):
            m.point(head,v(base+.001*d,c[1]+.001*y,c[2]+.001*z),pigment,FLESH)
        for h,delta,paint in ((-7,-.85,warm),(-4.4,.15,low),(-3.3,1.3,warm),
                              (-1.6,1.1,low),(-.78,.52,warm),(-.25,.22,rim)):
            y = low_lid+h
            surface = 1000*(skin_point(y,z)[0]-base)
            f = min(1.,-h/6.)
            put(y, (1-f)*(depth+delta)+f*(surface+delta),paint)
        for j in range(12):
            u = j/11
            y = (1-u)*low_lid+u*high_lid+.055*(u-.5)
            d = ((abs(z)-19.7)**2+(y-.72)**2)**.5
            shadowing = .5+.5*sin(u*2.7+.23)
            paint = white*shadowing*(.18+.63*r)
            if d < 4.05:
                paint = iris*(.75+.17*cos(27*t+3*u)) if d < 3.58 else ink
                if d < 1.94:
                    paint = ink*.51
                paint = paint*shadowing
            if (z-s*19.7+.94)**2+(y-.91)**2 < .21:
                paint = colour('f6e1bf')
            put(y,depth+.46*r*sin(3.14*u),paint)
        for h,delta,paint in ((.21,.39,ink),(.8,1.24,colour(dark)),(1.7,1.97,warm),
                              (3.3,2.26,low),(4.1,.42,rim),(8.3,-1.2,warm)):
            y = high_lid+h
            surface = 1000*(skin_point(y,z)[0]-base)
            f = min(1.,h/6.)
            put(y,(1-f)*(depth+delta)+f*(surface+delta),paint)
        if i:
            for j in range(rows-1):
                a = start+(i-1)*rows+j
                b = a+rows
                m.tris.extend([(a,a+1,b),(a+1,b+1,b)] if s>0 else
                              [(a,b,a+1),(a+1,b,b+1)])
    brow = []
    for t in np.linspace(0,1,16):
        h = (7.5 if spirit else 4.9)+6.2*sin(t*2.39)+.65*s*t
        brow.append(skin_point(h,(7+33*t)*s)+.00085*X)
    radius = [.32+(1.86 if spirit else 2.55)*sin(.45+i*.176)**.78 for i in range(16)]
    cord(m,head,brow,radius,hair,FUR,Y,7,.6,2)
    for i in range(54):
        j = i//4
        p = brow[j]+(brow[j+1]-brow[j])*(i%4)/4
        q = p+mm(.9,.84*sin(i*3.6),.5*s)
        m.spike(head,dark if i%3 else hair,q,q+mm(-.14*j,2.3-j*.29,3.4*s),.00042,FUR,4)


def ear(m, head, c, s, skin, shade, high):
    # Tapered lobe, concha in shadow and rolled helix.
    start = len(m.xyz)
    tri_start = len(m.tris)
    for k,(w,h,depth,tone) in enumerate(((3,4,43,shade),(10,16,46,skin),
                                         (11,18,53,skin),(9,16,58,high),
                                         (6,13,57,skin),(4,7,51,shade),(1,3,50,shade))):
        for i in range(13):
            a = tau*i/13
            y = h*sin(a)
            x = w*cos(a)*(1+.23*sin(a))-.24*y
            m.point(head,c+mm(x-2,y-9,s*(depth+y*.13)),tone,FLESH)
        if k:
            m.join(start+13*(k-1),13)
    refine(m,start,13)
    if s<0:
        for i in range(tri_start,len(m.tris)):
            m.tris[i] = m.tris[i][::-1]
    m.oval(head,skin,c+mm(4,-11,53*s),(.004,.006,.0035),6,FLESH)



def field_helm(m, head, c, angel, plate):
    """The kettle, leather cap and cheeked war helm all have a full inner lip."""
    hide = m.name == 'archer'
    closed = m.name in ('crusader','radiant-spirit')
    trim = plate or m.name == 'marksman'
    shell = '8a492b' if hide else 'dcc28d' if angel else 'a5a3a1'
    seam = '593224' if hide else GOLD if trim else '766657'
    edge = 'c38555' if hide else EDGE if trim else PALE
    finish = 7 if hide else METAL
    wide = {'footman':109,'pikeman':113,'guardian':106,'marksman':108}.get(m.name,78)
    cap = 97 if closed else 88 if not hide else 83
    # The front of the brim tilts upward just clear of the brows. The skirt of
    # the enclosed helmet rolls down behind the ear, then out over the gorget.
    rows = ((51,-4,SHADOW),(wide-9,-6,DARK),(wide-3,-7,seam),
            (wide,-5,edge),(wide,-2,seam),(wide-4,0,shell),(77,9,shell),
            (76,11,seam),(77,14,edge),(76,20,seam),(74,22,shell),
            (73,33,shell),(69,49,shell),(61,64,shell),(49,74,shell),
            (32,cap-6,shell),(15,cap-1,shell),(6,cap,edge if closed else shell))
    n = 32
    start = len(m.xyz)
    for k,(radius,h,tone) in enumerate(rows):
        for i in range(n):
            a = tau*i/n
            rise = 13+14*cos(a)
            if closed and k <= 6:
                curtain = min(1.,max(0.,(.85-cos(a))*2.7))
                rise -= (66 if k < 6 else 31)*curtain
                if k < 6:
                    rise += 6*cos(a)
            elif k >= 7:
                rise = 10+9*cos(a)
            drift = -4 - max(0,h-33)*.123
            z = -sin(a)*radius*(.895 if not closed else .925)
            x = radius*cos(a)+drift
            if closed and k > 13:
                rise += 7*(k-13)
            m.point(head,c+mm(x,h+rise,z),tone,finish)
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n)
    n *= 2
    # Sunk rivets paced along the head band, and the comb over the skull.
    for i in range(16):
        a = i*tau/16
        outward = v(cos(a),0,-sin(a))
        p = m.xyz[start+17*n+4*i]
        m.tube(head,seam,p-.001*outward,p+.0017*outward,.0028,.002,5,finish)
    if closed or trim:
        for i in (0, n//2):
            line = [m.xyz[start+2*n*k+i]+.0007*Y for k in range(10,len(rows))]
            cord(m,head,line,(2.7,3,3,3,3,3,3,2),seam,METAL,Z,6)
    if hide:
        for i in (4,12,20,28):
            path = [m.xyz[start+2*n*k+2*i] for k in range(10,len(rows))]
            cord(m,head,path,(1.6,1.9,1.9,1.7,1.6,1.4,1.4,.4),'593224',7,Z,4)
        for i in range(0,n,2):
            a = m.xyz[start+15*n+i]
            b = m.xyz[start+18*n+i+1]
            m.vane(head,a,b,.0013,Y,LINEN,BRONZE,CLOTH)
    if closed:
        center = c+mm(70,50)
        m.sun(head,center,X,.022 if angel else .027,rays=10)
        for s in SIDES:
            for i in range(3 if angel else 1):
                line = [c+mm(x,y-i*10,s*z) for x,y,z in
                        ((65,19,32),(48,23,53),(22,15,68),(-13,10,75),(-58,38,64))]
                cord(m,head,line,(2,6,6,6,.41),GOLD,METAL,Y,5,.57)
                if angel:
                    m.vane(head,c+mm(42,13-i*11,52*s),c+mm(-88,89-i*26,74*s),
                           .019,s*Z,GOLD,EDGE,METAL,1.07)
    if not angel:
        # Distinct waves at the temple and longer curling locks under the archer's cap.
        long = hide or m.name == 'marksman'
        for i in range(14 if not closed else 6):
            a = 1.26+3.78*i/13 if not closed else 2.35+.31*i
            out = v(cos(a),0,sin(a))
            u = np.cross(Y,out)
            length = (.073 if long else .047)+.013*sin(5*i)
            root = c+.051*out+.014*Y
            shade = '5e3821' if i%2 else '4a281d'
            points = [root, root+out*.003-.018*Y,
                      root+out*.012-.66*length*Y-.008*X-.006*u,
                      root+out*.011-.96*length*Y-.021*X+.008*u,
                      root+out*.002-1.11*length*Y-.031*X]
            cord(m,head,points,(5,11,11,7,.35),(shade,'70492f',shade,'5c3a24',shade),FUR,u,9,.7,4)
            for s in SIDES:
                wisp = [p+mm(0,4*sin(k*3+i),0)+.0065*(s*u+out) for k,p in enumerate(points)]
                cord(m,head,wisp,(2,4,5,4,.28),'71492e' if s>0 else '36271c',FUR,u,6,.86,2)
            for k in range(3):
                curl = [p+mm(0,4*cos(i+k+2*j),0)+.011*out+u*(.006*(k-1)+.004*sin(j*3+i))
                        for j,p in enumerate(points)]
                cord(m,head,curl,(.7,1.9,1.7,1.1,.19),
                     ('8b5938','4a2d21','704a32')[k],FUR,u,5,.65,3)


def angel_hair(m, head, c):
    plume = m.bone('Plume',head,c-.054*X)
    spirit = m.name == 'radiant-spirit'
    m.loft(head,'bd7532',[(c+mm(-49,-47),.03,.052),(c+mm(-44,-7),.051,.061),
           (c+mm(-31,34),.074,.067,'de9a4f'),(c+mm(-17,68),.083,.062,'f5cb75'),
           (c+mm(-19,86),.059,.05),(c+mm(-26,95),.024,.029,'ffe4a3')],16,FUR)
    for s in SIDES:
        if not spirit:
            for i in range(14):
                t = i/13
                points = [c+mm(x,y,s*z) for x,y,z in (
                    (53-25*t,51-42*t,7+34*t),(70-24*t,68-43*t,19+31*t),
                    (46-21*t,92-53*t,30+32*t),(14-19*t,101-69*t,37+32*t),
                    (-24-25*t,82-67*t,46+26*t),(-87,57-82*t,65+12*t),
                    (-132,26-87*t,84+17*t),(-159,8-72*t,104+13*t))]
                cord(m,head,points,(4,9,10,11,12,10,8,1),
                     ('a76b3a','ebbf6a','ffe6ac','e5ac5c','b57238','edbd72','ffd784','a9652e'),
                     FUR,Y,7,.8,3)
                for k in range(2):
                    edge = [p+mm(8*cos(.51*j)+2*sin(i+j),7*sin(.51*j)+4*cos(2*i+3*j+k),
                                 s*(k*5+2+4*sin(1.7*j+i))) for j,p in enumerate(points)]
                    cord(m,head,edge,(1.,2.,2.7,3.,2.2,2.,1.4,.15),
                         ('ffe9a7','ba8547','fff3c6','dca362')[(i+2*k)%4],FUR,Y,6,.71,3)
        for i in range(13):
            phase = i*1.35+s*.53
            length = (.351 if spirit else .31)+.063*sin(phase*4)
            depth = i/12
            colors = ('ebb55d','ffe3a3','eeb961','b1732f','d29347','ffd575','cd8231',
                      'eabb59','f8d68e','ac692b')
            points = []
            for j in range(10):
                t = j/9
                q = t*t*(3-2*t)
                x = .059-(.059+length)*t-.046*depth*(1-t)
                y = .064-.062*depth-.123*q+.024*sin(phase+9*t)*t
                y += .028*sin(3.14*min(t*2.7,1))-.035*q*depth
                z = (.009+.052*depth+.035*min(1,t*3)+q*(.12*depth+.017*cos(phase+12*t)))
                points.append(c+v(x,y,s*z))
            radius = .75+.27*cos(.67*i)
            cord(m,plume,points,tuple(radius*j for j in (5,19,23,20,18,16,12,9,6,.5)),colors,FUR,Y,8,.69,3)
            if i%2:
                line = [p+mm(0,6*sin(j*1.26),s*11) for j,p in enumerate(points)]
                cord(m,plume,line,(1,4,6,5,4,4,4,2,2,.4),'ffe3a4',FUR,Y,5,.63,2)
    if spirit:
        # The Spirit wears a tall gilt comb. Bend the feather tips back toward the hair.
        for i in range(15):
            a = i/14
            root = c+mm(42-105*a,96-32*a)
            reach = 95+32*sin(a*3.14)
            end = root+mm(-142*a,reach*(1-a)-26*a,11*cos(i*4))
            mid = root+mm(4-93*a,reach*(1-a)*.86+41*a,6*cos(i))
            cord(m,head,[root,.5*(root+mid)+.009*X,mid,.5*(mid+end)+.009*Y,end],
                 (9,18,21,16,1.2),(BRONZE,GOLD,EDGE,GOLD,BRONZE),METAL,Z,8,.73)


def throat(m, head, angel):
    """Blend the tendons below the ears into the neck at the collar."""
    chest = m.joints[head][1]
    pigment = 'da9f74' if angel else 'b97854'
    base = .923 if m.name == 'zealot' else .944
    start = len(m.xyz)
    n = 48
    for k in range(21):
        t = k/20
        y = base+(1.038-base)*t
        for j in range(n):
            a = tau*j/n
            # Sternomastoid is narrow under the jaw and broad at the clavicle.
            tendon = np.exp(-((cos(a)-.86+.92*t)/.19)**2)
            throat = max(0.,cos(a))**10*sin(t*tau*.5)**4
            radius = (.034 if angel else .037)+.024*(1-t)**3+.006*tendon+.005*throat
            p = v(-.002+.027*t+radius*cos(a),y,-radius*sin(a))
            tone = colour(pigment)*(.62+.29*tendon+.18*throat+.10*sin(4*a+5*t))
            m.point((chest,head,t),p,tone,FLESH)
        if k:
            m.join(start+n*(k-1),n)
    seal(m,start,n)


def combat_face(m, head, c, angel, plate, bald):
    features(m,head,c,angel,bald)
    if angel:
        angel_hair(m,head,c)
    if not bald and m.name != 'seraph':
        field_helm(m,head,c,angel,plate)


def combat_helm(m, head, c, steel, trim, plume):
    """Great helm with a recessed sight, pitched ventail and spun gilt edges."""
    start = len(m.xyz)
    n = 96
    rows = ((-80,76,71,DARK),(-79,82,76,BRONZE),(-77,85,78,GOLD),
            (-74,85,78,EDGE),(-72,84,77,BRONZE),(-69,82,76,steel),
            (-62,83,76,steel),(-53,84,77,steel),(-40,86,78,steel),
            (-29,88,78,steel),(-13,90,78,steel),(-6,91,78,steel),
            (-4,92,78,trim),(-2,91,78,EDGE),(0,85,78,SHADOW),(2,81,78,'090809'),
            (10,82,78,'090809'),(12,85,78,'151315'),(13,93,78,GOLD),
            (15,96,79,EDGE),(18,97,79,BRONZE),(22,94,78,steel),
            (31,90,77,steel),(49,84,74,steel),(64,81,72,steel),
            (73,80,71,steel),(75,81,72,BRONZE),(77,82,73,GOLD),
            (80,81,72,EDGE),(82,78,69,GOLD),(83,71,64,steel),
            (84,54,46,steel),(85,23,20,steel),(85,10,9,steel))
    for k,(h,r,d,tone) in enumerate(rows):
        for i in range(n):
            paint = tone
            angle = tau*i/n
            f = cos(angle)
            mask = max(0.,min(1.,(f-.31)*10))
            x = r*f
            z = -d*sin(angle)
            if 12 <= k <= 21:
                x = (1-mask)*89*f+mask*x
                if mask < .5:
                    paint = steel
            if h < 70:
                x += max(0.,1-abs(sin(angle)))**3*max(f,0.)*(16-max(0,h-20)*.20)
            y = h-.22*x*max(0.,(-h-16)/65)+.17*x*max(0.,(h-34)/52)
            x -= max(h,0)*.112
            m.point(head,c+mm(x,y,z),paint,METAL)
        if k:
            m.join(start+n*(k-1),n)
    seal(m,start,n)

    def anchor(row, index, offset=0):
        a = tau*index/n
        return m.xyz[start+n*row+index%n]+mm(offset*cos(a),0,-offset*sin(a))

    for s in SIDES:
        # Vent slots crimped into both sides of the raised ridge.
        for i in range(2,12,2):
            line = [anchor(k,s*i,1.) for k in (7,8,9,10)]
            line[0] += .004*Y
            line[-1] -= .004*Y
            normal = unit(X-.105*i*s*Z)
            cord(m,head,line,(2.,3.3,3.3,2.),BRONZE,METAL,normal,8,1.,2)
            cord(m,head,[p+.0015*normal for p in line],(1.,2.8,2.8,1.),'151310',METAL,
                 normal,8,.93,2)
        for i in range(2,48,3):
            for row in (6,24):
                a = anchor(row,i*s,-1.)
                b = anchor(row,i*s,2.7)
                m.tube(head,BRONZE,a,b,.0027,.0024,9,METAL)
                m.oval(head,trim,b,(.0022,.0023,.0021),9,METAL)
        hinge = c+mm(-4,7,78*s)
        m.tube(head,BRONZE,hinge-s*.003*Z,hinge+s*.004*Z,.017,.016,24,METAL)
        m.sun(head,hinge+s*.004*Z,s*Z,.016,rays=9)
        for idx in (19,29):
            line = [anchor(k,idx*s,.55) for k in (5,8,11,15,20,23,26)]
            cord(m,head,line,(1.8,1.4,1.4,1.4,1.4,1.3,2.1),trim,METAL,Y,8)
        if plume:
            # Gilded vine scrolls wind across the crown and curl above the hem.
            for row in (6,23):
                for i in range(2,46,4):
                    trace = []
                    for j in range(19):
                        angle = j*tau/18
                        a = anchor(row,s*(i+j//5),1.)
                        b = anchor(row,s*(i+j//5+1),1.)
                        p = a+(b-a)*((j%5)/5)
                        trace.append(p+.006*sin(angle)*Y)
                    cord(m,head,trace,[1.15]*19,GOLD,METAL,Y,5)
    line = [anchor(k,0,1.5) for k in (4,7,10,12,13,19,21,23,26)]
    cord(m,head,line,(3,4,4,5,6,6,4,3,2),GOLD,METAL,Z,10,.55)
    if not plume:
        return
    root = c+v(-.076,.038)
    tuft = m.bone('Plume',head,root)
    m.loft(tuft,BRONZE,[(root+.03*X,.026,.026),(root,.036,.036,GOLD),
           (root-.017*X,.032,.032,BRONZE),(root-.032*X,.039,.039,GOLD),
           (root-.038*X,.041,.041,EDGE)],24,METAL,-X,Y,smooth=3)
    for i in range(30):
        a = tau*i/30
        drift = .033*sin(a)
        reach = .366+.03*cos(a*7)+.028*sin(a*5)
        fall = .268+.065*cos(a*3)+.029*sin(a*5)
        points = []
        radii = []
        colors = []
        for j in range(18):
            t = j/17
            arc = sin(t*tau*.5)
            sway = t*sin(13*t+2*a)
            x = -.023-reach*(t+.15*arc)-.029*sway+.037*t*sin(9*t)
            y = (.117+.043*cos(a))*arc-fall*t*t+.019*cos(a)+.012*sway
            z = drift*(1+1.44*arc)+.024*t*sin(9*t+a)
            points.append(root+v(x,y,z))
            radii.append((11+23*arc)*(1-t**6)+.48)
            colors.append(IVORY if j%5 and i%3 else LINEN if i%3 else PALE)
        cord(m,tuft,points,radii,tuple(colors),FUR,Y,8,.70,2)


def combat_hood(m, head, chest, cloth):
    """Fold back a stitched opening into the dark lining, with gathered shoulders."""
    priest = m.name == 'priest'
    trim, band = (GOLD,BLUE) if priest else ('b37842','69381f')
    shade = '8d795f' if priest else '3e2113'
    black = '0b0c10' if priest else '100906'
    start = len(m.xyz)
    n = 96
    rows = ((-156,1072,8,7,shade),(-148,1087,21,19,cloth),(-116,1113,35,34,cloth),
            (-83,1100,63,59,cloth),(-79,1076,96,79,cloth),(-48,1070,112,88,cloth),
            (-13,1059,118,93,cloth),(20,1055,121,99,cloth),(45,1047,124,104,cloth),
            (61,1040,123,101,cloth),(65,1039,123,100,trim),(68,1038,122,99,trim),
            (70,1038,121,98,band),(81,1036,119,96,band),(92,1034,117,94,band),
            (95,1033,116,93,trim),(99,1032,114,92,trim),(101,1032,112,90,trim),
            (102,1032,109,88,shade),(100,1032,107,86,shade),(94,1032,106,84,black),
            (79,1032,102,81,black),(52,1033,93,73,'050405'),
            (22,1035,81,63,'050405'),(-10,1035,57,48,'050405'))
    for k,(x,y,r,d,paint) in enumerate(rows):
        tension = min(1.,k/6)*max(.31,1.-max(0,k-8)*.16)
        for i in range(n):
            angle = tau*i/n
            up, side = cos(angle),sin(angle)
            gathering = (11*cos(angle*5+.38*k)+5*sin(angle*10+.24*k)
                         +4*cos(angle*13-.31*k)+2*sin(angle*19+.22*k))*tension
            h = (r+gathering)*up-14*abs(side)*min(1.,k/5)
            if k >= 18 and h < -51:
                h += min(1.,(k-17)/3)*(-51-h)*.48
            depth = (d+gathering)*side*(1-.18*up)
            overhang = min(1.,k/8)*(h*.34+26*max(0,up)**19)
            p = mm(x+overhang,y+h,depth)
            idx = m.point(head,p,paint,CLOTH)
            m.colours[idx] *= .91+.022*gathering
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n,3,1)

    def edge(k,i,offset=0):
        a = tau*i/n
        return m.xyz[start+k*3*n+i%n]+mm(0,offset*cos(a),offset*sin(a))

    # Contrasting blanket stitches and figured braid.
    for i in range(n):
        line = [edge(k,i+j,1.3) for k,j in ((12,0),(13,1),(14,0))]
        cord(m,head,line,(.86,1.38,.86),trim if priest else 'a16b41',CLOTH,
             v(0,cos(i*tau/n),sin(i*tau/n)),6)
        if priest and i%3==0:
            m.oval(head,EDGE,edge(13,i,1.5),(.002,.002,.002),6,METAL)
    # Rolls telescope into each other and gather under the throat.
    for k in range(3):
        start = len(m.xyz)
        for j,(r,h,col) in enumerate(((110,-12,shade),(132,-10,shade),(141,-1,cloth),
                                      (144,7,cloth),(137,15,cloth),(119,19,shade),
                                      (98,15,black if k==2 else shade))):
            for i in range(n):
                a = tau*i/n
                sag = -29*cos(a)+13*sin(3*a+k*2)+7*sin(6*a-k)
                radius = r+6*cos(5*a+k)+4*sin(11*a+.38*j)-9*k
                p = mm(radius*cos(a),914+21*k+h+sag,-1.04*radius*sin(a))
                m.point(chest,p,col,CLOTH)
            if j:
                m.join(start+(j-1)*n,n)
        refine(m,start,n,3,1)
    if priest:
        centre = v(.155,.904)
        m.tube(chest,BRONZE,centre-.013*X,centre,.034,.033,32,METAL)
        m.tube(chest,GOLD,centre,centre+.005*X,.033,.031,32,METAL)
        m.sun(chest,centre+.005*X,X,.029,rays=12)
        for i in range(24):
            p = centre+mm(5,30*cos(tau*i/24),30*sin(tau*i/24))
            m.oval(chest,EDGE,p,(.002,.0022,.0022),7,METAL)
