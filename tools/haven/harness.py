"""Close battle tailoring. Greaves, overlapping lames, leatherwork and embroidery."""
from math import cos, sin, tau

import numpy as np

from skin import (BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD,
                  METAL, SHADOW, SIDES, SKIN, X, Y, Z, unit, v)

LEATHER = 7


def fit_torso(m, first, angel, great, monk, zeal):
    """Tailor the harness, belt and drape together, keeping the collar seated."""
    p = np.asarray(m.xyz[first:])
    y = p[:, 1]
    spirit = m.name == 'radiant-spirit'
    # A short ribcage taper above the natural waist, then flare at the pelvis.
    # Long robes need enough room for both legs as the feet cross in motion.
    chest = .82 if spirit else .89 if angel or zeal else .94 if great else .91
    waist = .73 if spirit else .82 if angel or zeal else .87 if great else .89
    hip = .81 if spirit else .87 if angel else .93 if great or zeal else .96
    stations = [.0, .34, .49, .61, .685, .81, .88, .94, 1.]
    width = np.interp(y, stations, [1., .96, hip, waist, waist, chest, chest, .91, .94])
    depth = np.interp(y, stations, [1., .98, .93, waist+.03, waist+.02, chest+.024,
                                   .94, .94, .98])
    p[:, 0] *= depth
    p[:, 2] *= width
    # Lifting the belt lengthens the visible leg without changing the height
    # of the hips, feet, weapon grips or any of the animation pivots.
    y += np.interp(y, [.0,.28,.59,.63,.77,1.],
                   [0, .011, .031 if angel else .026, .024, 0, 0])
    if monk:
        p[:, 2] *= np.interp(y, [.0,.25,.5,.75], [1.01,.92,.95,1.])
    m.xyz[first:] = list(p)


def breast(m, chest, shell, mode, zeal):
    """Continuous sternum, clavicle and waist sections with local folds."""
    from math import exp
    # y, posture, sagittal radius, transverse radius
    sections = [
        (.585, .000, .092, .107), (.625, .001, .099, .119),
        (.643, .000, .107, .128), (.667, .001, .108, .131),
        (.695, .001, .101, .125), (.746, .006, .106, .134),
        (.787, .008, .117, .147), (.815, .007, .118, .153),
        (.856, .003, .115, .159), (.887,-.001, .100, .157),
        (.904,-.005, .081, .134), (.916,-.005, .067, .105),
        (.929, .001, .060, .078)]
    start = len(m.xyz)
    n = 72
    m.loft(chest, shell, [(v(x,y),d,w) for y,x,d,w in sections], n, mode, smooth=4)
    for i, p in enumerate(m.xyz[start:]):
        index = start+i
        a = tau*(i % n)/n
        u, y, z = cos(a), p[1], abs(p[2])
        front = max(0, u)
        if i < n:
            m.bones[index] = (0,0,0,0)
        if zeal:
            # Pectoral origin, shallow costal shelf and the channels over the ribs.
            pec = exp(-((y-.848+.09*z)/.045)**2-((z-.066)/.065)**4)
            sternum = exp(-(z/.011)**2-((y-.828)/.085)**2)
            shelf = exp(-((y-.801+.10*z)/.008)**2-((z-.066)/.072)**4)
            clavicle = exp(-((y-.888-.14*z)/.008)**2-((z-.059)/.066)**4)
            ribs = exp(-((y-.761)/.063)**2-((z-.095)/.045)**2)
            relief = .009*pec-.008*sternum-.005*shelf+.009*clavicle
            relief += .004*ribs*cos(184*y-72*z)
            p[0] += front*relief
            m.colours[index] *= 1+front*(9*relief-.16*shelf-.14*sternum)
        elif mode == METAL:
            # A breastplate is a smooth convex shell over a rib cage. The
            # central keel fades out at both neck and belt.
            dome = exp(-((y-.807)/.103)**2)
            p[0] += front*dome*(.010+.015*front**24)
            p[1] += .017*front**2*dome-.014*front**2*exp(-((y-.674)/.034)**2)
            m.colours[index] *= .96+.04*cos(a*8)*dome
        elif mode == CLOTH:
            # Compression gathers start under the belt, with tension creases
            # running diagonally from the waist up to the open sleeve.
            gather = exp(-((y-.663)/.054)**2)
            stretch = exp(-((y-.765)/.086)**2)
            ripple = sin(11*a+17*y)+.44*sin(17*a-28*y)
            tension = sin(72*y-4*cos(a)+.77*sin(3*a))
            fold = gather*(.008*ripple+.004*sin(191*y+cos(6*a)*2))
            fold += .006*stretch*tension*(1-.83*front**4)
            p += v(u*fold,.005*ripple*gather,-sin(a)*fold)
            m.colours[index] *= .94+13*fold
            m.finish[index] = (17,.5-.48*sin(a), min(1.,max(0.,(.906-p[1])/.27)))


def sunburst(m, chest, center, size, shell):
    """Individual stamped rays follow the curvature of the sternum."""
    first = len(m.xyz)
    for i in range(24):
        a = i*tau/24
        axis = v(0,cos(a),sin(a))
        end = size*(.58 if i%2 else .85 if i%3 else 1.05)
        p = center + .21*size*axis
        q = center + end*axis
        m.vane(chest,p,q,size*(.064 if i%2 else .092),X,BRONZE,GOLD,METAL,.32)
        if not i%2:
            m.vane(chest,p+.004*X,q,size*.022,X,GOLD,EDGE,METAL,.72)
    m.loft(chest,GOLD,[(center+size*x*X,r*size,r*size,tint) for x,r,tint in [
        (-.27,.31,BRONZE),(.02,.34,GOLD),(.05,.33,EDGE),(.065,.30,BRONZE),
        (.059,.265,BRONZE),(.075,.24,GOLD),(.124,.18,GOLD),(.143,.10,EDGE),
        (.15,.03,EDGE)]], 36,METAL,X,Y)
    # Project onto the fitted garment so the rays cannot float off the tunic.
    # Intersect against only the forward-facing half of the chest in bind space.
    triangles = np.asarray(m.xyz)[np.asarray(shell)]
    triangles = triangles[triangles[:, :, 0].mean(1) > 0]
    a,b,c = triangles.transpose(1,0,2)
    u,w = b-a,c-a
    det = u[:,1]*w[:,2]-u[:,2]*w[:,1]
    valid = abs(det) > 1e-10
    for p in m.xyz[first:]:
        r = p-a
        x = (r[:,1]*w[:,2]-r[:,2]*w[:,1])/np.where(valid,det,1.)
        y = (u[:,1]*r[:,2]-u[:,2]*r[:,1])/np.where(valid,det,1.)
        inside = valid & (x>=-1e-6) & (y>=-1e-6) & (x+y<=1.000001)
        if inside.any():
            height = (a[:,0]+u[:,0]*x+w[:,0]*y)[inside].max()
            p[0] += height+.002-center[0]


def girdle(m, belt, plated, priest):
    # Stitched webbing or chased metal, with pierced keepers and a tongue.
    trim = GOLD if plated or priest else '96704c'
    m.loft(0,belt,[(v(0,y),d,w,c) for y,d,w,c in [
        (.589,.111,.130,BOOT),(.592,.115,.134,trim),(.595,.115,.134,trim),
        (.597,.114,.133,belt),(.622,.112,.131,belt),(.626,.113,.132,trim),
        (.628,.113,.132,trim),(.631,.109,.13,BOOT)]],64,METAL if plated else LEATHER)
    for i in range(20):
        a = (i+.5)*tau/20
        normal = v(cos(a),0,sin(a))
        p = v(.113*cos(a),.61,.132*sin(a))
        fastener(m,0,p,normal,.005 if plated else .003,trim)
        if i%5 == 2:
            m.loft(0,belt,[(p+t*Y,.008,.015) for t in (-.023,.022)],
                   12,LEATHER,Y,normal)
        for side in SIDES:
            for j in range(3):
                angle = a+j*tau/60
                mid = v(.115*cos(angle),.61+.01*side,.133*sin(angle))
                tangent = v(-sin(angle),0,cos(angle))
                m.tube(0,trim,mid-.004*tangent,mid+.004*tangent,.0012,n=6,
                       finish=METAL if plated else CLOTH)
    for sign in SIDES:
        p = v(.118,.61,sign*.028)
        m.tube(0,trim,p-.019*Y,p+.019*Y,.004,n=12,finish=METAL)
        p = v(.118,.61+.018*sign,0)
        m.tube(0,trim,p-.029*Z,p+.029*Z,.004,n=12,finish=METAL)
    m.tube(0,GOLD,v(.121,.61,-.028),v(.125,.61,.007),.0025,n=10,finish=METAL)


def fastener(m, bone, p, normal, radius=.004, metal=GOLD):
    d = unit(normal)
    m.loft(bone, metal, [(p-d*radius*.5, radius, radius, BRONZE),
                          (p+d*radius*.23, radius, radius),
                          (p+d*radius*.72, radius*.68, radius*.68, EDGE),
                          (p+d*radius*.83, radius*.3, radius*.3)], 10, METAL, d,
           Z if abs(d[2]) < .8 else Y)


def shoe(m, foot, ankle, s, steel, plated):
    # Transverse sections follow the instep. A separate welt runs around the toe.
    first = len(m.xyz)
    m.loft(foot, BOOT, [(ankle+v(.043, y), x, z, col) for y, x, z, col in [
        (-.055,.097,.043,SHADOW), (-.052,.101,.046,'35251c'),
        (-.046,.102,.046,'483729'), (-.043,.101,.046,'906645'),
        (-.041,.099,.044,'4e3929')]], 40, LEATHER)
    start = len(m.xyz)
    shape = [(-.054,-.02,.022,.012),(-.044,-.008,.037,.031),
             (-.019,.001,.044,.04),(.012,.008,.051,.041),
             (.041,-.005,.039,.037),(.068,-.014,.028,.039),
             (.10,-.021,.021,.042),(.127,-.024,.018,.032),
             (.14,-.024,.013,.017),(.142,-.024,.009,.005)]
    m.loft(foot, '684930', [(ankle+v(x,y), ry, rz) for x,y,ry,rz in shape],
           24, LEATHER, X, Y, smooth=4)
    for p in m.xyz[start:]:
        p[1] = max(p[1], ankle[1]-.044)
    if plated:
        for i in range(5):
            x = .023+i*.021
            y = .005-.009*i
            h = .051-.008*i
            w = .045-.002*cos(i)
            m.loft(foot, steel, [(ankle+v(x+dx,y-.005*j), h*k, w*k, tint)
                                 for j,(dx,k,tint) in enumerate([
                                     (-.008,.92,DARK),(-.005,1,steel),
                                     (.011,1.04,steel),(.015,1.05,GOLD),(.017,.99,BRONZE)])],
                   28, METAL, X, Y)
            fastener(m, foot, ankle+v(x,y-.006,s*w), s*Z, .003)
        m.loft(foot, steel, [(ankle+v(.117,-.026),.019,.043,BRONZE),
                             (ankle+v(.135,-.024),.017,.036),
                             (ankle+v(.145,-.022),.013,.018),
                             (ankle+v(.149,-.021),.008,.004)], 26, METAL, X, Y, smooth=3)
    else:
        for i in range(4):
            x, y = .038+.01*i, .036-.008*i
            for sign in SIDES:
                m.tube(foot,'ad865a',ankle+v(x,y-.009,.023*sign),
                       ankle+v(x+.01,y-.015,-.022*sign),.0025,n=8,finish=LEATHER)
        for i in range(28):
            a = tau*i/28
            p = ankle + v(.043+.101*cos(a),-.043,.046*sin(a))
            u = v(-.101*sin(a),0,.046*cos(a))
            m.tube(foot,'c09c71',p-.052*u,p+.052*u,.0013,n=6)
    if plated:
        # Roll the lower edge of articulated sabatons under the welt. Compress
        # the hidden portion instead of flattening its cap into zero-area faces.
        for p in m.xyz[start:]:
            p[1] += .87*max(ankle[1]-.041-p[1],0)
    for p in m.xyz[first:]:
        t = p[0]-ankle[0]
        p[2] += (.36 if s > 0 else -.13)*t
        p[1] += .008*max(0,(t-.088)/.06)


def lame(m, bone, p, axis, depth, width, length, steel, flare=.008):
    """Raised binding over a rolled lower edge, with a central crease."""
    start = len(m.xyz)
    n = 36
    u = unit(X - axis*np.dot(axis,X))
    m.loft(bone, steel, [(p+axis*h, depth+k, width+k, tint) for h,k,tint in [
        (-.003,flare-.005,DARK), (0,flare,BRONZE),(.002,flare+.001,EDGE),
        (.005,flare,GOLD),(.007,flare-.001,BRONZE),(.008,flare-.002,steel),
        (length*.66,.002,steel),(length,0,DARK)]], n, METAL, axis, u)
    for j, q in enumerate(m.xyz[start:]):
        front = max(0,cos(tau*j/n))
        q += .006*front**15*u - .013*front**4*axis
    for side in SIDES:
        normal = .32*u + side*.947*unit(np.cross(u, axis))
        fastener(m,bone,p+.014*axis + (width+flare-.002)*normal,normal,.0036)


def leggings(m, thigh, shin, foot, s, steel, plate, angel, great, monk):
    hip, knee, ankle = [m.joints[b][2] for b in (thigh, shin, foot)]
    start = len(m.xyz)
    shoe(m, foot, ankle, s, steel, plate and m.name != 'crusader')
    lean = angel or m.name == 'archer'
    # Keep the heel grounded while narrowing the leather last under the arch.
    p = np.asarray(m.xyz[start:])
    delta = p-ankle
    along = delta[:,0]
    splay = (.36 if s > 0 else -.13)*along
    arch = np.exp(-((along-.045)/.037)**2)
    p[:,2] -= (delta[:,2]-splay)*((.17 if lean else .09)+.09*arch)
    p[:,0] -= along*(.115 if lean else .065)
    p[:,1] += .003*np.maximum(0,arch-.1)
    m.xyz[start:] = list(p)
    start = len(m.xyz)
    leg(m, thigh, shin, s, steel, plate, angel, great, monk, hip, knee, ankle)
    # The calf peaks high behind the knee and tapers into the ankle. Preserve
    # the knee poleyn and the leg axis through even the longest lunging stance.
    p = np.asarray(m.xyz[start:])
    top = np.array([b[0] == thigh for b in m.bones[start:]])
    for mask, a, b in ((top,knee,hip),(~top,ankle,knee)):
        u = b-a
        q = p[mask]-a
        t = q@u/np.dot(u,u)
        if a is knee:
            widths = np.interp(t,[0,.26,.54,1.],[.89,.92,.99,1.])
            line = np.zeros_like(t)
        else:
            widths = np.interp(t,[0,.16,.28,.59,.78,1.],[.91,.83,.80,.97,.94,.87])
            line = -.006*np.exp(-((t-.62)/.21)**2)
        if lean:
            widths *= .90
        p[mask] += (widths-1)[:,None]*(q-t[:,None]*u)+line[:,None]*X
    m.xyz[start:] = list(p)


def leg(m, thigh, shin, s, steel, plate, angel, great, monk, hip, knee, ankle):
    calf = knee-ankle
    axis = unit(calf)
    upper = unit(hip-knee)
    if plate:
        m.loft(thigh, steel, [(knee+t*(hip-knee), x, z, tint) for t,x,z,tint in [
            (-.06,.044,.042,DARK),(.14,.055,.052,steel),(.38,.063,.057,steel),
            (.72,.067,.062,steel),(1,.06,.062,DARK)]], 32, METAL, upper, smooth=4)
        start = len(m.xyz)
        m.loft(shin, steel, [(ankle+t*calf+dx*X, x, z, tint) for t,dx,x,z,tint in [
            (-.03,0,.053,.045,DARK),(.0,0,.055,.047,BRONZE),(.022,0,.054,.047,GOLD),
            (.05,0,.051,.045,steel),(.23,0,.041,.035,steel),(.44,-.004,.05,.042,steel),
            (.62,-.008,.059,.048,steel),(.76,-.006,.058,.048,steel),(.92,0,.05,.047,DARK),
            (1,0,.047,.046,DARK)]], 40, METAL, axis, smooth=3)
        for i, p in enumerate(m.xyz[start:]):
            a = tau*i/40
            p[0] += .008*max(0,cos(a))**14 + .002*cos(a*8)
            m.colours[start+i] *= .94+.12*cos(8*a)
        for i in range(3 if great or angel else 2):
            lame(m, thigh, knee+(.18+i*.185)*(hip-knee), upper,
                 .06+i*.003,.056+i*.003,.062,steel)
        lame(m,shin,knee-.066*axis,axis,.055,.052,.04,steel)
        # Domed poleyn with an outer wing at the hinge.
        hub = knee+.015*X
        start = len(m.xyz)
        m.loft(shin, steel, [(hub+axis*t, d,w,col) for t,d,w,col in [
            (-.049,.043,.046,BRONZE),(-.046,.048,.051,GOLD),(-.042,.048,.051,steel),
            (-.016,.059,.062,steel),(.006,.061,.064,steel),(.032,.056,.06,steel),
            (.046,.048,.055,BRONZE),(.049,.049,.056,GOLD),(.052,.047,.055,EDGE)]],
            36, METAL,axis,smooth=3)
        for j, p in enumerate(m.xyz[start:]):
            a = tau*j/36
            p[0] += .01*max(0,cos(a))**9
            p[2] -= .015*sin(a)**9
        pivot = hub+s*.076*Z
        fastener(m,shin,pivot,s*Z,.014)
        if great or angel:
            for i in range(5):
                m.vane(shin,pivot,pivot+v(-.057-.008*cos(i),.019*(i-2),-.007*s),
                       .009,s*Z,GOLD,BRONZE,METAL,.24)
            for sign in SIDES:
                m.vane(shin,ankle+.049*X+.04*calf,ankle+.048*X+.79*calf+.023*sign*Z,
                       .004,X,BRONZE,GOLD,METAL,1.6)
        return
    bare = m.name == 'zealot'
    wrap = m.name == 'pikeman'
    m.loft(thigh, SKIN if bare else '524033', [(knee+t*(hip-knee),x,w) for t,x,w in [
        (-.15,.046,.043),(.0,.055,.049),(.25,.054,.052),(.69,.069,.061),(1,.061,.06)]],
        24, 10 if bare else CLOTH, upper, smooth=4)
    start = len(m.xyz)
    m.loft(shin,BOOT,[(ankle+calf*t,rx,rz,col) for t,rx,rz,col in [
        (-.01,.047,.042,BOOT), (.12,.043,.039,'77543b'),(.28,.044,.038,BOOT),
        (.51,.051,.044,'694d39'),(.65,.056,.048,'4e3928'),(.83,.049,.042,SKIN if bare else BOOT),
        (1,.054,.049,SKIN if bare else '534132')]],32,LEATHER,axis,smooth=5)
    for j,p in enumerate(m.xyz[start:]):
        a = tau*j/32
        t = (j//32)/30
        pinch = sin(33*t+.91*sin(2*a+11*t)+.2*s)
        p += .0038*pinch*v(cos(a),0,-sin(a))
        m.colours[start+j] *= .85+.21*pinch
    if monk:
        return
    for i in range(7 if wrap else 4):
        t = .09+.093*i if wrap else (.09,.2,.39,.61)[i]
        p = ankle+t*calf
        r = .046+.014*t
        start = len(m.xyz)
        tint = 'b29979' if wrap else '77543a'
        m.loft(shin,tint,[(p-.011*axis,r+.002,r-.002,'604935'),(p-.008*axis,r+.003,r-.001),
                           (p+.008*axis,r+.001,r-.002),(p+.011*axis,r,r-.004)],28,
               CLOTH if wrap else LEATHER,axis)
        for j,q in enumerate(m.xyz[start:]):
            q += axis*(.009*sin(tau*j/28+i*.84)+.002*cos(tau*j/7))
        if not wrap:
            fastener(m,shin,p+(r-.001)*s*Z,s*Z,.004,BRONZE)
