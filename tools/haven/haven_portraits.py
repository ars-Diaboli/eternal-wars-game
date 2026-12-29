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
    hair = '966032' if angel else '694636' if bald else '482c1e'
    dark = '5f3827' if angel else '38211c'
    lip = 'bc6456' if spirit else 'ae6452'
    chin = {'zealot':1.07, 'inquisitor':1.08, 'archer':.90, 'guardian':.97,
            'marksman':1.03, 'seraph':1.02, 'radiant-spirit':.88}.get(m.name, 1.)
    beard = {'footman':.45, 'crusader':.22, 'marksman':.77, 'archer':.44, 'zealot':.15,
             'pikeman':.36, 'guardian':.32, 'inquisitor':.18}.get(m.name,.0)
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
            h = y+max(0., -y-32)*(.35*f**3+.24*min(1.,max(0.,(44-x)/50)))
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
                pigment = skin if bald or angel or y < 5 else hair
            idx = m.point(head, c+mm(x,h,z if i < 0 else -z), pigment, FLESH)
            u = .96-.84*f
            t = (.2 if bald else .145)-h/(93 if bald else 86)
            if t < .065:
                # Carry the forehead swatch over the scalp without folding
                # the UVs across the painted eye or stretching the brow.
                t = .015+.05*np.exp((t-.065)*2.8)
            if j > 9:
                u,t = .12+.06*abs(x)/74,min(t,.081)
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

    from haven_relief import expression
    expression(m,head,np.array(m.xyz[start:]).reshape((-1,102,3)),
               skin_point,bald,skin,shadow)
    if beard:
        whiskers(m,head,c,surface,beard)
    for s in SIDES:
        eye(m, head, c, s, spirit, skin, shadow, hair, dark, skin_point, soldier=True)
        ear(m, head, c, s, skin, shadow, lit)
        # Tighten the crease under the nose, where the cheek meets the muzzle.
        rim = [skin_point(y,z*s) for y,z in ((-28,8),(-27,11),(-24,12),(-20,10))]
        cord(m,head,rim,(.16,.33,.32,.13),shadow,FLESH,X,6)
        # Oblique fold from the wing of the nose past the mouth.
        if not angel:
            line = [skin_point(-25-24*t,s*(11+12*t-3*t*t)) for t in np.linspace(0,1,16)]
            cord(m, head,line,[.09+.28*sin(tau*i/30) for i in range(16)],
                 'ab7054', FLESH, X, 6)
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
        for y,z in (((41,34),(-7,30)) if m.name == 'zealot' else ((33,-32),(-9,-27))):
            line = [skin_point(y-23*t,z-6*t+.5*sin(17*t)) for t in np.linspace(0,1,15)]
            cord(m,head,line,[.16+.78*sin(tau*i/28) for i in range(15)],'a55a48',FLESH,X,7)
            cord(m,head,[p+.001*X+.00065*Z for p in line],
                 [.12+.44*sin(tau*i/28) for i in range(15)],'dda17f',FLESH,X,6)


def whiskers(m,head,c,surface,density):
    """Distribute stubble by skin area, including both lips' curved boundaries."""
    origin = surface[:-1,:-1]
    du = surface[:-1,1:]-origin
    dv = surface[1:,:-1]-origin
    normals = np.cross(du,dv)
    area = np.linalg.norm(normals,axis=2)
    x,y,z = ((origin-c)*1000).transpose(2,0,1)
    w = abs(z)
    cheek = np.clip((-y-35+.56*(w-17))/10,0,1)
    upper = np.clip((y+39)/4,0,1)*np.clip((-y-29)/5,0,1)
    jaw = np.clip((-y-49)/6,0,1)
    growth = np.where(w<17,upper+jaw,cheek)*np.clip((x+1)/7,0,1)
    weights = (area*growth).ravel()
    rng = np.random.default_rng(59*sum(map(ord,m.name)))
    rows,cols = np.unravel_index(rng.choice(len(weights),round(3550*density),
                                  p=weights/weights.sum()),area.shape)
    length = 5.3 if m.name == 'marksman' else 2.8 if m.name in ('archer','footman') else 1.96
    for i,(r,j) in enumerate(zip(rows,cols)):
        u,t,d = rng.random(3)
        normal = normals[r,j]/area[r,j]
        p = origin[r,j]+du[r,j]*u+dv[r,j]*t
        outward = .68*normal-Y+.28*np.sign(z[r,j])*Z
        if y[r,j] < -48:
            outward -= .36*X
        if y[r,j] > -40 and w[r,j] < 17:
            outward += .66*np.sign(z[r,j])*Z+.12*X
        tip = p+.001*length*(.54+.71*d)*outward
        paint = ('523324','855739','4a3023','765642','aa876a')[i%5]
        m.spike(head,paint,p-.00018*normal,tip,.00022+.00012*d,FUR,3)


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
    x += arch*(1.4 if spirit else 3.2) + .63*bone*cheek - .60*hollows*hollow
    x -= 1.1*socket + .92*bags + (.72 if angel else 1.85)*crease
    x += (nose-3.1)*pad(-19,13,0,6) + 3.4*pad(-24,4,8,3.8)
    x -= 2.2*pad(-27,2.4,6,3) + 1.1*pad(-32,4,0,1.9)
    x += .41*chin*pad(-61,9,0,16) - (.4 if spirit else 1.1)*pad(-60,6,0,3)
    x += 2.7*pad(-18,10,17,7)-1.35*pad(-44,5,17,3.5)
    # Round off the broad lip shelf, indent the commissure, and connect
    # the paired peaks of the upper lip to the sides of the philtrum.
    bow = pad(-39,2.4,4.4,3.2)
    upper = pad(-39,3,7,9)
    lower = pad(-45,3.3,0,11)
    line = pad(-42,1.3,0,16)
    x += (2.35 if spirit else 1.38)*(upper+lower)+.82*bow-.73*line
    x -= .84*pad(-52,3.2,0,12)+1.55*pad(-43,6,15,4)
    y += .96*bow-.73*pad(-41,5,0,3)+.55*pad(-42,3,14,2)
    # Soften the jaw angle back into the masseter, with more fullness in
    # the younger archer and Spirit. Seat the ear just behind the cheek.
    # The visible mandibular angle belongs well behind the corner of the
    # mouth. Broaden the chin pads and lift the angle into the masseter.
    breadth = {'footman':.95,'guardian':1.02,'pikeman':.78,'crusader':1.2,
               'archer':.71,'marksman':1.16,'zealot':.96,'inquisitor':1.15,
               'radiant-spirit':.35,'seraph':.93}[m.name]
    y += (2.1-1.6*breadth)*pad(-69,8,24,16)
    y += (1.3+2.9*breadth)*pad(-72,5,0,15)
    z *= 1+.054*pad(-32,13,40,9)+breadth*(.11*pad(-57,13,31,18)+.115*pad(-67,8,18,14))
    # Sculpt the pear of the nose, flared alae and the two lobes of the
    # chin. The clerics have deep frown lines and a bony, receding temple.
    x += 1.45*pad(-22,3.8,5.9,3.7)-1.6*pad(-24,3.8,11.8,1.9)
    x += 1.1*pad(-31,5,3.7,1.6)-1.02*pad(-55,4,0,5)
    x += breadth*(.93*pad(-61,5,8,5)-.63*pad(-58,5,0,2.1))
    x += .8*pad(-6,3,23,11)-.94*pad(-9,2,23,9)
    if bald:
        x += 2.8*pad(12,6,12,10)-2.4*pad(19,10,3.9,1.7)
        x -= 1.2*pad(-42,10,19,3.6)+1.2*pad(-9,4,26,10)
        z *= 1-.057*pad(20,12,43,9)
        x -= np.clip((y-18)/48,0,1)*4.5*a
    if spirit or m.name == 'archer':
        x += 2.3*hollow+1.4*pad(-37,14,23,11)
        y += 2.1*pad(-60,20,0,25)
    elif m.name in ('guardian','pikeman'):
        x += 2.7*pad(-10,9,0,6) - 1.6*pad(-23,6,0,7)
        y -= 1.3*pad(-23,7,0,9)
    x += .8*np.sin(.137*z+.04*y)*pad(-20,46,21,22)
    y += .7*np.sin(z*.09)*pad(-40,10,10,16)
    y += (length-1.026)*np.minimum(y,0)
    # A flatter skull vault and narrower mandible remove the round doll silhouette.
    y -= np.maximum(y-26,0)*(.08 if bald else .055)
    z *= 1-.036*pad(-39,12,39,14) + .038*cheek
    z *= 1-.054*np.exp(-((y-28)/15)**2)
    m.xyz[start:] = list(c+.001*data)

    # Broken, warm colour at the cheeks and nose, cooler around the beard.
    rgb = np.array(m.colours[start:])
    warm = np.clip(upper*.42+.54*lower,0,.75)
    rgb = rgb*(1-warm[:,None])+colour('be6257' if spirit else 'a45a48')*warm[:,None]
    rgb *= (1-.38*line-.14*pad(-51,4,0,11))[:,None]
    sun = .68*cheek + .48*pad(-23,9,4,10) + .25*pad(-12,10,40,9)
    rgb *= 1 + sun[:,None]*np.array([.18,-.18,-.15])
    rgb *= (1+.12*arch-.19*hollow-.22*bags-.21*socket-.21*crease)[:,None]
    if bald:
        # A shaved scalp still has a cooler cast towards the occiput.
        scalp = np.clip((y+.34*(15-x)-25)/20,0.,1.)
        rgb *= 1.-scalp[:,None]*np.array([.27,.18,.10])
        rgb *= (1-.27*pad(17,9,4,2)-.23*pad(-9,2,22,10))[:,None]
    if not angel:
        pores = np.sin(z*1.72+y)*np.cos(z*.54-1.6*y)
        stain = np.sin(z*.31+y*.14)*np.cos(.19*y-z*.07)
        rgb *= (1.+.085*pores+.075*stain)[:,None]
        # Beard shadow runs below the lip, around the mouth and along the jaw.
        density = .58 if m.name in ('archer','footman','marksman') else .24 if bald else .34
        area = np.clip(pad(-36,4,9,9)+pad(-61,15,18,25)+pad(-46,16,36,13),0,1)
        rgb *= 1.-(density*area)[:,None]*np.array([.93,.84,.64])
    m.colours[start:] = list(np.clip(rgb,0.,1.))


def eye(m, head, c, s, spirit, skin, shadow, hair, dark, skin_point, *, soldier=False):
    '''An almond cut by two lid margins, with the iris under the top lid.'''
    start = len(m.xyz)
    ice = m.name in ('guardian','pikeman','seraph','inquisitor','radiant-spirit')
    # Sylvan heads share this patch and fit their own canthus and brow to
    # its original sampling grid. Keep the two eye shapes independent.
    iris = colour('719198' if ice else '886340') if soldier else colour('65858c' if ice else '846345')
    white, rim = colour('d7c6b3'), colour('874f3c')
    warm, low = colour(skin), colour(shadow)
    ink = colour('211919')
    cols,samples = (61,20) if soldier else (49,12)
    rows = samples+12
    squint = {'zealot':.78,'archer':.85,'pikeman':.87,'guardian':.9,
              'inquisitor':.83,'marksman':.84,'crusader':.93}.get(m.name,1.)
    lashes = []
    for i in range(cols):
        t = i/(cols-1)*2-1
        if soldier:
            z = s*(20.1+9.7*t)
            r = (1-t*t)**.94*squint
            center = .18+(.92 if spirit else .52)*t+.18*s-.14*t*t
        else:
            z = s*(20.1+10.2*t)
            r = (1-t*t)**1.17
            center = .18+(.92 if spirit else .66)*t+.18*s
        low_lid = center-(2.22 if spirit else 1.63)*r*(1+.19*t)
        high_lid = center+(2.75 if spirit else 2.20)*r*(1-.20*t)
        # Lay the moist cornea over the socket. Blend the far edges of the
        # lower lid and upper fold into the head so no eyeball protrudes.
        base = skin_point(center,z)[0]
        depth = .21+2.38*r
        def put(y,d,pigment):
            # Sink both corners of the eyelid patch smoothly below the
            # underlying surface, including the upper and lower folds.
            if abs(t) > .67:
                w = min(1.,(abs(t)-.67)/.33)
                w = w*w*(3-2*w)
                d = (1-w)*d+w*(1000*(skin_point(y,z)[0]-base)-.48)
            m.point(head,v(base+.001*d,c[1]+.001*y,c[2]+.001*z),pigment,FLESH)
        for h,delta,paint in ((-7,-.85,warm),(-4.4,.15,low),(-3.3,1.3,warm),
                              (-1.6,1.1,low),(-.78,.52,warm),(-.25,.22,rim)):
            y = low_lid+h
            surface = 1000*(skin_point(y,z)[0]-base)
            f = min(1.,-h/6.)
            put(y, (1-f)*(depth+delta)+f*(surface+delta),paint)
        for j in range(samples):
            u = j/(samples-1)
            y = (1-u)*low_lid+u*high_lid+.055*(u-.5)
            if not soldier:
                d = ((abs(z)-19.7)**2+(y-.72)**2)**.5
                shadowing = .5+.5*sin(u*2.7+.23)
                paint = white*shadowing*(.18+.63*r)
                if d < 3.95:
                    paint = iris*(.78+.22*cos(27*t+3*u)) if d < 3.48 else ink
                    if d < 1.91:
                        paint = ink*.51
                    paint = paint*shadowing
                if (z-s*19.7+1.24)**2+(y-1.46)**2 < .29:
                    paint = colour('f6e1bf')
                put(y,depth+.46*r*sin(3.14*u),paint)
                continue
            dz,dy = abs(z)-19.62,y-.49
            d = (dz**2+dy**2)**.5
            shadowing = .52+.48*sin(u*2.75+.43)
            paint = white*shadowing*(.21+.53*r)
            if t < -.61:
                paint = paint*(1.61+t)+rim*(-.61-t)
            if d < 3.87:
                ray = np.arctan2(dy,dz)
                paint = iris*(1+.28*cos(21*ray+2*d)-.15*dy) if d < 3.4 else ink
                if d < 1.72:
                    paint = ink*.51
                paint = paint*shadowing
            if (z-s*19.62+1.13)**2+(y-1.21)**2 < .34:
                paint = colour('f6e1bf')
            put(y,depth+.46*r*sin(3.14*u)+.29*max(0,1-d*d/16),paint)
        for h,delta,paint in ((.21,.39,ink),(.8,1.24,colour(dark)),(1.7,1.97,warm),
                              (3.3,2.26,low),(4.1,.42,rim),(8.3,-1.2,warm)):
            y = high_lid+h
            surface = 1000*(skin_point(y,z)[0]-base)
            f = min(1.,h/6.)
            put(y,(1-f)*(depth+delta)+f*(surface+delta),paint)
            if soldier and h == .8 and -.62 < t < .85:
                lashes.append((m.xyz[-1],t))
        if i:
            for j in range(rows-1):
                a = start+(i-1)*rows+j
                b = a+rows
                m.tris.extend([(a,a+1,b),(a+1,b+1,b)] if s>0 else
                              [(a,b,a+1),(a+1,b,b+1)])
    for i,(p,t) in enumerate(lashes):
        length = (1.96 if spirit else 1.43)*(.88+.34*t+.12*sin(2.4*i))
        q = p+mm(length,-.41,s*length*(.49+.43*t))
        cord(m,head,[p-.00019*X,p,q,q+mm(.42,.51,s*.35)],
             (.13,.21,.132,.065),dark,FUR,Y,4,.79)
    brow = []
    for t in np.linspace(0,1,16):
        if soldier:
            h = (8.3 if spirit else 3.3 if m.name in ('zealot','archer') else 5.2)
            h += (5.7 if spirit else 4.8)*sin(t*2.83)+.65*s*t
        else:
            h = (8.3 if spirit else 5.2)+5.7*sin(t*2.55)+.65*s*t
        brow.append(skin_point(h,(7+33*t)*s)+.00085*X)
    radius = [.23+(1.43 if spirit else 2.2)*sin(.38+i*.181)**.79 for i in range(16)]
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
    # Antihelix folds back from the lobe and separates into two crura.
    ridge = [c+mm(x,y,z*s) for x,y,z in
             [(1,-20,52),(-3,-16,54),(-5,-11,55),(-5,-6,56),(-6,0,55),(-8,3,53)]]
    cord(m,head,ridge,(.6,1.3,1.6,1.5,1.2,.35),skin,FLESH,X,8,1,3)
    cord(m,head,[ridge[2],ridge[3],c+mm(-2,-3,56*s),c+mm(1,-2,54*s)],
         (.8,1.2,.9,.42),skin,FLESH,X,7,1,3)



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
    cap = 100 if closed else 85 if not hide else 79
    # The front of the brim tilts upward just clear of the brows. The skirt of
    # the enclosed helmet rolls down behind the ear, then out over the gorget.
    rows = ((51,-4,SHADOW),(wide-9,-6,DARK),(wide-3,-7,seam),
            (wide,-5,edge),(wide,-2,seam),(wide-4,0,shell),(77,9,shell),
            (76,11,seam),(77,14,edge),(76,20,seam),(74,22,shell),
            (73,33,shell),(69,48,shell),(61,cap*.722,shell),(49,cap*.839,shell),
            (32,cap*.934,shell),(15,cap*.985,shell),(6,cap,edge if closed else shell))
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
                rise = 10+.122*radius*cos(a)
            drift = -4 - max(0,h-33)*.123
            z = -sin(a)*radius*(.895 if not closed else .925)
            x = radius*cos(a)+drift
            if hide:
                # Panels settle between the four leather seams.
                dip = sin((k-10)*.45) if k > 10 else 0
                x += 2.4*dip*cos(a)*cos(4*a)
                z -= 2.4*dip*sin(a)*cos(4*a)
            m.point(head,c+mm(x,h+rise,z),tone,finish)
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n)
    n *= 2
    from haven_relief import brim
    brim(m,head,np.array(m.xyz[start:]).reshape((-1,n,3)),hide,closed,trim)
    if closed or trim:
        for i in (0, n//2):
            line = [m.xyz[start+2*n*k+i]+.0007*Y for k in range(10,len(rows))]
            cord(m,head,line,(2.7,3,3,3,3,3,3,2),seam,METAL,Z,6)
    if hide:
        for i in (4,12,20,28):
            path = [m.xyz[start+2*n*k+2*i] for k in range(10,len(rows))]
            cord(m,head,path,(1.6,1.9,1.9,1.7,1.6,1.4,1.4,.4),'593224',7,Z,4)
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
        from haven_hair import campaign_hair
        campaign_hair(m, head, c, closed)


def angel_hair(m, head, c):
    from haven_hair import windblown
    plume = m.bone('Plume',head,c-.054*X)
    spirit = m.name == 'radiant-spirit'
    windblown(m,head,plume,c,spirit)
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
            radius = (.031 if angel else .037)+.026*(1-t)**3+.004*tendon+.004*throat
            p = v(-.002+.029*t+radius*cos(a),y,-radius*sin(a))
            tone = colour(pigment)*(.77+.21*tendon+.1*throat+.065*sin(4*a+5*t))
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
            if 5 <= k < 13:
                # Shallow fluting below the eye slit tapers into the rim.
                wave = 1.65*sin((k-5)*tau/16)*cos(24*angle)*max(0,f)
                x += wave*f
                z -= wave*sin(angle)
            if plume and k >= 22:
                # Sacred Warrior's dome rises from a brow band, leaving
                # the lower visor and its hinge in place.
                h0 = max(0.,(h-31)/54)
                x *= 1-.105*h0*h0
                z *= 1-.105*h0*h0
            y = h-.22*x*max(0.,(-h-16)/65)+.17*x*max(0.,(h-34)/52)
            if plume and k >= 22:
                y += 14*h0+8*max(0.,1-r/80)
            # The eye slit narrows at the temples. The fluted faceplate
            # turns in below the cheek instead of hanging straight down.
            if 12 <= k <= 21:
                y += (6-h)*.38*abs(sin(angle))**2
            taper = max(0.,(-h-16)/65)
            x -= max(h,0)*.112+6*taper*taper
            z *= 1-.108*taper+.026*max(0,f)**2
            m.point(head,c+mm(x,y,z),paint,METAL)
        if 8 <= k <= 10:
            for i in range(n):
                if min(i,n-i-1) in (1,2,4,5,7,8,10,11):
                    continue
                a = start+n*(k-1)+i
                b = start+n*(k-1)+(i+1)%n
                m.tris.extend([(a,b,a+n),(b,b+n,a+n)])
        elif k:
            m.join(start+n*(k-1),n)
    seal(m,start,n)

    def anchor(row, index, offset=0):
        a = tau*index/n
        return m.xyz[start+n*row+index%n]+mm(offset*cos(a),0,-offset*sin(a))

    from haven_relief import ventail
    ventail(m,head,start,n,anchor,steel,plume)
    for s in SIDES:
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
    from haven_hair import lock
    for i in range(30):
        a = tau*i/30
        drift = .033*sin(a)
        reach = .366+.03*cos(a*7)+.028*sin(a*5)
        fall = .268+.065*cos(a*3)+.029*sin(a*5)
        points = []
        for j in range(18):
            t = j/17
            arc = sin(t*tau*.5)
            sway = t*sin(13*t+2*a)
            x = -.023-reach*(t+.15*arc)-.029*sway+.037*t*sin(9*t+a*.22)
            y = (.117+.043*cos(a))*arc-fall*t*t+.019*cos(a)+.022*sway
            z = drift*(1+1.44*arc)+.034*t*sin(9*t+a)
            points.append(v(x,y,z)*1000)
        widths = [(9+16*sin(t*tau*.5))*(1-t**5)+.52 for t in np.linspace(0,1,18)]
        lock(m,tuft,root,points,widths,Y,('a58d68',IVORY,'fff6dd'),a,.66,10,38,7)


def combat_hood(m, head, chest, cloth):
    """Fold back a stitched opening into the dark lining, with gathered shoulders."""
    priest = m.name == 'priest'
    trim, band = (GOLD,BLUE) if priest else ('b37842','69381f')
    shade = '8d795f' if priest else '3e2113'
    black = '0b0c10' if priest else '100906'
    start = len(m.xyz)
    n = 96
    rows = ((-120,1061,12,12,shade),(-118,1065,32,28,cloth),(-110,1071,58,51,cloth),
            (-94,1077,79,67,cloth),(-76,1076,96,79,cloth),(-48,1070,112,88,cloth),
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
            gathering = (9*cos(angle*5+.38*k)+4*sin(angle*10+.24*k)
                         +3*cos(angle*13-.31*k)+1.4*sin(angle*19+.22*k))*tension
            # Cloth lies flat over the crown and creases where it pools.
            gathering *= 1.-.75*max(0.,up)
            gathering += tension*(1-up)*2.1*sin(7*angle+.6*k)
            h = (r+gathering)*up-14*abs(side)*min(1.,k/5)
            if k >= 18 and h < -51:
                h += min(1.,(k-17)/3)*(-51-h)*.48
            depth = (d+gathering)*side*(1-.11*up)
            overhang = min(1.,k/8)*(h*.31+17*max(0,up)**9)
            p = mm(x+overhang,y+h,depth)
            idx = m.point(head,p,paint,CLOTH)
            m.colours[idx] *= .91+.022*gathering
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n,3,1)

    def edge(k,i,offset=0):
        a = tau*i/n
        return m.xyz[start+k*3*n+i%n]+mm(0,offset*cos(a),offset*sin(a))

    # Line the cowl from the hem into the recess so the bright collar
    # cannot show through the lower face when the wearer turns.
    for point in m.xyz[start+19*3*n:]:
        if point[1] < 1.01:
            point[1] += .017*min(1.,(1.01-point[1])/.045)
    m.loft(head,'060403',[(mm(x,y),r,r*.80) for x,y,r in
           [(-21,1035,.024),(9,1031,.081),(32,1031,.09),(48,1036,.078),
            (59,1038,.06),(61,1040,.032)]],32,CLOTH,X,Y,smooth=3)
    # Carry the overlap below the opening and bury its ends under the
    # shoulder rolls so the lining has an uninterrupted dark silhouette.
    for s in SIDES:
        line = [mm(36+46*t,969-52*t+2*sin(7*t)+4*s,
                   s*(72-93*t)) for t in np.linspace(0,1,24)]
        widths = [7+10*sin(t*2.7) for t in np.linspace(0,1,24)]
        cord(m,head,line,widths,black,
             CLOTH,Y,14,.82,2)
    # Rolled piping, a second thread at the fold and the folded return
    # seam over the crown. Each follows the uneven cloth under the braid.
    for k,r,paint in ((10,1.58,trim),(12,.88,shade),(14,.93,trim),
                      (16,1.82,trim),(17,.74,shade)):
        path = [edge(k,i,.64) for i in range(n+1)]
        cord(m,head,path,[r]*(n+1),paint,CLOTH,X,8)
    for i in (0,1):
        path = [edge(k,i,.36) for k in range(1,11)]
        cord(m,head,path,[1.45 if not i else .82]*10,cloth if not i else shade,CLOTH,Y,7,1,3)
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
                if k==2:
                    sag += 27*max(0,cos(a))**4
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
