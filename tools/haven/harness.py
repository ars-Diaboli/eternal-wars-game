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
    n = 144 if zeal else 112 if mode==METAL else 90
    m.loft(chest, shell, [(v(x,y),d,w) for y,x,d,w in sections], n, mode, smooth=7 if zeal else 5)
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
            relief += .003*ribs*cos(184*y-72*z)
            # External obliques run under the costal arch, a broken pair of
            # rectus columns taper beneath the rope. Keep a softer flank.
            belly = exp(-((y-.704)/.086)**4)
            furrow = exp(-((z-.054+.20*(y-.66))/.007)**2)
            column = exp(-((z-.026)/.022)**4)
            relief += belly*(.0036*column*(.8+.41*cos(157*y+.28*sin(67*p[2])))
                             -.002*furrow-.003*exp(-(z/.005)**2))
            relief += .004*exp(-((y-.70+.63*(z-.085))/.018)**2)*exp(-((z-.085)/.026)**2)
            relief -= .004*exp(-((y-.68)/.006)**2-(z/.006)**2)
            p[0] += front*relief
            m.colours[index] *= 1+front*(9*relief-.16*shelf-.14*sternum)
        elif mode == METAL:
            # A breastplate is a smooth convex shell over a rib cage. The
            # central keel fades out at both neck and belt.
            dome = exp(-((y-.807)/.103)**2)
            p[0] += front*dome*(.010+.015*front**24)
            p[1] += .017*front**2*dome-.014*front**2*exp(-((y-.674)/.034)**2)
            # Fluted ribs fan out from the plackart toward each armhole.
            band = exp(-((y-.803)/.091)**4)*exp(-((z-.105)/.053)**4)
            flutes = (.5+.5*cos(251*z-32*y+1.3*sin(24*y)))**4
            p[0] += front*band*(.0035*flutes-.0009)
            m.colours[index] *= .96+.04*cos(a*8)*dome+band*.17*(flutes-.38)
        elif mode == CLOTH:
            # Compression gathers start under the belt, with tension creases
            # running diagonally from the waist up to the open sleeve.
            gather = exp(-((y-.663)/.054)**2)
            stretch = exp(-((y-.765)/.086)**2)
            ripple = sin(11*a+17*y)+.44*sin(17*a-28*y)
            tension = sin(72*y-4*cos(a)+.77*sin(3*a))
            fold = gather*(.008*ripple+.004*sin(191*y+cos(6*a)*2))
            fold += .006*stretch*tension*(1-.83*front**4)
            # Pinch the seam under each arm, opening into diagonal folds.
            bias = exp(-((y-.766+.55*(z-.113))/.064)**2)
            fold -= .0055*bias*(1-front**3)*(.5+.5*cos(156*y-38*z+sin(5*a)))**3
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
        # Ridge, bevel and dark undercut along each tapered, repoussé ray.
        tangent = np.cross(X,axis)
        start = len(m.xyz)
        for j,t in enumerate(np.linspace(0,1,11)):
            w = size*(.062 if i%2 else .09)*(.08+.92*sin(.67+2.46*t)**1.5)
            mid = (1-t)*p+t*q+.024*size*sin(t*tau)*tangent
            for h,z,tint in [(0,-.07,BRONZE),(.41,-.04,BRONZE),(.55,.14,BRONZE),
                             (.44,.21,GOLD),(0,.88,EDGE),(-.39,.26,EDGE),
                             (-.56,.19,GOLD),(-.42,-.01,BRONZE)]:
                m.point(chest,mid+w*(h*tangent+z*X),tint,METAL)
            if j:
                m.join(start+(j-1)*8,8)
        end_ring = len(m.xyz)-8
        for k in range(1,7):
            m.tris.extend([(start,start+k+1,start+k),(end_ring,end_ring+k,end_ring+k+1)])
    m.loft(chest,GOLD,[(center+size*x*X,r*size,r*size,tint) for x,r,tint in [
        (-.27,.31,BRONZE),(.02,.34,GOLD),(.05,.33,EDGE),(.065,.30,BRONZE),
        (.059,.265,BRONZE),(.075,.24,GOLD),(.124,.18,GOLD),(.143,.10,EDGE),
        (.15,.03,EDGE)]], 36,METAL,X,Y)
    # Project onto the fitted garment so the rays cannot float off the tunic.
    # Intersect against only the forward-facing half of the chest in bind space.
    triangles = np.asarray(m.xyz)[np.asarray(shell)]
    triangles = triangles[triangles[:, :, 0].mean(1) > 0]
    # Bin the surface by the two projection axes. Only triangles touching
    # this cell can affect its embossing depth.
    cell = .012
    bins = {}
    low = np.floor(triangles[:,:,1:].min(1)/cell).astype(int)
    high = np.floor(triangles[:,:,1:].max(1)/cell).astype(int)
    for i,((y,z),(top,right)) in enumerate(zip(low,high)):
        for row in range(y,top+1):
            for col in range(z,right+1):
                bins.setdefault((row,col),[]).append(i)
    a,b,c = triangles.transpose(1,0,2)
    u,w = b-a,c-a
    det = u[:,1]*w[:,2]-u[:,2]*w[:,1]
    valid = abs(det) > 1e-10
    det[~valid] = 1
    for p in m.xyz[first:]:
        idx = bins.get(tuple(np.floor(p[1:]/cell).astype(int)))
        if not idx:
            continue
        r = p-a[idx]
        x = (r[:,1]*w[idx,2]-r[:,2]*w[idx,1])/det[idx]
        y = (u[idx,1]*r[:,2]-u[idx,2]*r[:,1])/det[idx]
        inside = valid[idx] & (x>=-1e-6) & (y>=-1e-6) & (x+y<=1.000001)
        if inside.any():
            height = (a[idx,0]+u[idx,0]*x+w[idx,0]*y)[inside].max()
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
    """Last, layered welt, heel and upper. Dimensions in millimetres before fitting."""
    base = ankle-.055*Y
    angel = m.name in ('radiant-spirit', 'seraph')
    gilded = angel or m.name == 'sacred-warrior'
    leather, edge = {
        'monk': ('62412c','846042'), 'priest': ('4f3428','9f7243'),
        'archer': ('734c31','a97449'), 'marksman': ('633d25','996746'),
        'crusader': ('684630','8a5a38'), 'zealot': ('452f22','74523a'),
    }.get(m.name, ('583b29','8d6546'))
    # x, height above ground and width across the last. The ball extends a
    # little farther on the great-toe side. The toe stays almost level.
    profile = np.array([
        (-56,27,4),(-54,42,15),(-49,57,25),(-39,78,33),(-23,96,39),
        (-7,104,40),(10,100,39),(23,91,37),(34,80,36),(43,71,35),
        (54,62,36),(64,56,39),(73,52,42),(85,49,44),(96,48,44),
        (108,47,43),(119,46,39),(130,44,32),(137,41,24),(142,36,13),(144,29,5)])
    def measure(x):
        return (np.interp(x,profile[:,0],profile[:,1]), np.interp(x,profile[:,0],profile[:,2]))

    def point(x, a, k=1., rise=0):
        h,w = measure(x)
        top = max(0,cos(a))
        # A rounded top transitions into nearly vertical sides above the welt.
        y = 16+(h-16)*top**1.13 + min(0,cos(a))*6
        return base+.001*v(x,y+top*rise,w*k*sin(a)*(1+.103*min(0,cos(a))))

    # Separate sole layers, slightly raised through the instep. Keeping the
    # heel and ball as level contact patches avoids balancing on a single edge.
    start = len(m.xyz)
    n = 48
    m.loft(foot,SHADOW,[(base+.001*v(44,y),.001*(101+d),.001*(44+d),c)
        for y,d,c in ((0,-2,'251918'),(2,0,'39251e'),(6,.5,'422f22'),(7,0,SHADOW),
                      (9,.4,'5e4129'),(11,.8,edge),(13,.7,edge),(15,-.4,BOOT))],n,LEATHER)
    for i,p in enumerate(m.xyz[start:]):
        x = (p[0]-base[0])*1000
        # Broader heel and ball, pinched waist, sloping heel breast.
        p[2] += (p[2]-base[2])*(.41*np.exp(-((x+38)/28)**2)
                -.155*np.exp(-((x-34)/27)**2)+.212*np.exp(-((x-111)/28)**2))
        u = np.clip((x-3)/10,0.,1.)*np.clip((72-x)/39,0.,1.)
        p[1] += .007*u*(1-.83*(i//n)/7)

    def shell(rows, finish, n=24):
        start = len(m.xyz)
        for j,(x,k,rise,col) in enumerate(rows):
            for i in range(n):
                a = tau*i/n
                pos = point(x,a,k,rise)
                if finish==METAL:
                    # Flared instep. Each plate's narrow binding turns down
                    # toward the sole. Give the crown a slight central arris.
                    pos[0] += .0028*max(0,cos(a))**3
                    pos[1] += .0022*max(0,cos(a))**14
                m.point(foot,pos,col,finish)
            if j:
                m.join(start+n*(j-1),n)
        last = len(m.xyz)-n
        for i in range(1,n-1):
            m.tris.extend([(start,start+i+1,start+i),(last,last+i,last+i+1)])

    shell([(x,1.,0,leather if not plated else DARK) for x in profile[:,0]],LEATHER)
    if plated:
        if angel:
            steel = 'd2b178'
        bright = 'ebce88' if gilded else 'd7c6a9'
        rim = 'bb8a4d' if gilded else '948066'
        # One enclosing heel cup and six progressively flatter sliding lames.
        # All are measured on the same last so leather cannot break through.
        shell([(x,1.052,3,steel if x<4 else rim) for x in (-56,-54,-49,-39,-23,-7,4,8)],METAL)
        for i,(rear,front) in enumerate(((1,33),(28,51),(46,70),(65,89),(84,108),(103,126))):
            shell([(rear,1.019,1,DARK),(rear+2,1.036,2,steel),
                   ((rear+front)/2,1.065,4,steel),(front-3.1,1.087,5,steel),
                   (front-2.3,1.093,5.6,rim),(front-.6,1.093,5.6,bright),
                   (front,1.063,4,BRONZE),(front+.4,1.02,1,DARK)],METAL,22)
            if i<5:
                fastener(m,foot,point(front-7,1.39*s,1.073,4),s*Z,.0028,rim)
        shell([(x,k,d,col) for x,k,d,col in (
            (120,1.024,2,DARK),(124,1.049,3,steel),(130,1.08,4,steel),
            (137,1.105,4,steel),(142,1.128,4,steel),(144,1.13,3,rim))],METAL)
    else:
        # A folded tongue beneath two stitched eyestays. The laces cross
        # in three sections following the curvature of the vamp.
        for sign in SIDES:
            for a,b in zip((22,32,43,54,65),(32,43,54,65,77)):
                m.tube(foot,edge,point(a,sign*.679),point(b,sign*.679),
                       .0025,n=7,finish=LEATHER)
            for i in range(4):
                x = 26+10*i
                a = point(x,.55*sign,1.032,2)
                b = point(x+4,.28*sign,1.03,4)
                c = point(x+7,-.21*sign,1.03,4)
                d = point(x+10,-.55*sign,1.032,2)
                for u,vv in ((a,b),(b,c),(c,d)):
                    m.tube(foot,'af8053' if sign>0 else '815c3d',u,vv,.0019,n=6,finish=LEATHER)
                fastener(m,foot,a,unit(Y+sign*Z),.0027,'8d6949')
        for i in range(2):
            for j in range(14):
                a = -1.42+.2*j
                x = 89+i*3-9*cos(a)
                m.tube(foot,edge if i else BOOT,point(x,a,1.01,1),
                       point(89+i*3-9*cos(a+.2),a+.2,1.01,1),.0014,n=5,finish=LEATHER)
        # Short contrasting stitches sit on the welt, not on the floor.
        for i in range(n):
            a = m.xyz[start+5*n+i]
            b = m.xyz[start+5*n+(i+1)%n]
            m.tube(foot,'bf9464',a+.19*(b-a),b-.19*(b-a),.00115,n=4,finish=LEATHER)
    for p in m.xyz[start:]:
        t = p[0]-ankle[0]
        p[2] += (.36 if s > 0 else -.13)*t - s*.004*np.exp(-((t-.108)/.033)**2)
        p[1] += .005*max(0,(t-.096)/.056)**2


def lame(m, bone, p, axis, depth, width, length, steel, flare=.008):
    """Raised binding over a rolled lower edge, with a central crease."""
    start = len(m.xyz)
    royal = m.name=='paladin'
    n = 128 if royal else 36
    u = unit(X - axis*np.dot(axis,X))
    m.loft(bone, steel, [(p+axis*h, depth+k, width+k, tint) for h,k,tint in [
        (-.003,flare-.005,DARK), (0,flare,BRONZE),(.002,flare+.001,EDGE),
        (.005,flare,GOLD),(.007,flare-.001,BRONZE),(.008,flare-.002,steel),
        (length*.66,.002,steel),(length,0,DARK)]], n, METAL, axis, u)
    for j, q in enumerate(m.xyz[start:]):
        front = max(0,cos(tau*j/n))
        q += .006*front**15*u - .013*front**4*axis
    if royal:
        # Roped borders curl over the rolled lip. Fit both strands to
        # the actual crease so they meet cleanly under the poleyn.
        for strand in SIDES:
            begin = len(m.xyz)
            for i in range(n):
                a = tau*i/n
                normal = cos(a)*u+sin(a)*np.cross(axis,u)
                mid = m.xyz[start+3*n+i]+.0007*normal
                mid += strand*.0012*(sin(23*a)*axis+cos(23*a)*normal)
                for j in range(8):
                    b = tau*j/8
                    pos = mid+.00112*(cos(b)*axis+sin(b)*normal)
                    m.point(bone,pos,EDGE if strand>0 else BRONZE,METAL)
                for j in range(8):
                    v1,v2 = begin+i*8+j,begin+i*8+(j+1)%8
                    step = 8 if i<n-1 else 8*(1-n)
                    m.tris.extend([(v1,v2,v1+step),(v2,v2+step,v1+step)])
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
    front = unit(X-axis*(X@axis))
    outside = unit(np.cross(front,axis))*s
    if plate:
        # Keep the gold to rolled bindings on ordinary armour. Celestial
        # harnesses carry a larger field of warm, chased metal.
        gilt = angel or m.name=='sacred-warrior'
        rim = 'dfb35c' if gilt else 'cfa971'
        base = 'cfab6b' if angel else steel
        m.loft(thigh, steel, [(knee+t*(hip-knee), x, z, tint) for t,x,z,tint in [
            (-.06,.044,.042,DARK),(.14,.055,.052,steel),(.38,.063,.057,steel),
            (.72,.067,.062,steel),(1,.06,.062,DARK)]], 24, METAL, upper, smooth=3)
        start = len(m.xyz)
        # The calf rises behind an almost straight shin. A flared bell
        # sweeps over the instep and dips to cover the ankle at each side.
        n = 88 if great else 54 if angel else 48
        m.loft(shin,base,[(ankle+calf*t+dx*front,r,w,c) for t,dx,r,w,c in (
            (-.021,0,.052,.045,DARK),(-.009,0,.057,.048,BRONZE),
            (.004,0,.058,.049,rim),(.017,0,.058,.048,rim),
            (.026,0,.057,.047,BRONZE),(.041,0,.054,.045,base),
            (.096,0,.049,.043,base),(.172,0,.044,.039,base),
            (.227,0,.043,.037,base),(.34,-.001,.046,.039,base),
            (.48,-.004,.052,.044,base),(.605,-.007,.06,.049,base),
            (.697,-.007,.062,.05,base),(.756,-.005,.059,.049,base),
            (.819,-.003,.055,.047,base),(.903,0,.05,.046,DARK),
            (1,0,.047,.046,DARK))], n,METAL,axis,front,smooth=2)
        for i,p in enumerate(m.xyz[start:]):
            a = tau*i/n
            u = max(0,cos(a))
            rim_weight = max(0,1-(i//n)/14)**2
            # The ridge narrows into a long central keel. Shallow channels
            # on either side pick up the reflected light of adjacent armour.
            channel = (.5+.5*cos(17*a+.04*(i//n)))**5
            ridge = .006*u**16-.0017*u**5+.0014*cos(a*8)
            ridge += (.0024 if great else .0012)*channel*u**2*sin(tau*.5*(i//n)/32)
            p += front*ridge + axis*rim_weight*(.016*u**3-.009*sin(a)**6)
            m.colours[start+i] *= .97+.07*cos(8*a)
        for i in range(3 if great or angel else 2):
            lame(m,thigh,knee+(.18+i*.185)*(hip-knee),upper,
                 .06+i*.003,.056+i*.003,.062,base)
        lame(m,shin,knee-.066*axis,axis,.055,.052,.04,base)
        # The upper and lower lames nest beneath a sculpted poleyn. Lift
        # the leading point and taper the back to clear a flexed knee.
        hub = knee+.011*front
        start = len(m.xyz)
        m.loft(shin,base,[(hub+axis*t,d,w,col) for t,d,w,col in (
            (-.05,.043,.045,DARK),(-.048,.047,.051,BRONZE),(-.045,.049,.053,rim),
            (-.043,.049,.053,rim),(-.04,.049,.053,base),(-.026,.055,.059,base),
            (-.01,.062,.064,base),(.002,.065,.065,base),(.017,.062,.064,base),
            (.033,.056,.06,base),(.044,.049,.055,base),(.047,.05,.056,BRONZE),
            (.049,.05,.056,rim),(.051,.049,.055,rim),(.054,.046,.052,DARK))],
            n,METAL,axis,front,smooth=2)
        for i,p in enumerate(m.xyz[start:]):
            a = tau*i/n
            u = max(0,cos(a))
            t = (i//n)/28
            p += front*(.011*u**11+.003*u**3)
            p += axis*(-.019*u**6*(1-t)**2+.013*u**5*t*t+.004*sin(a)**4)
            if great:
                # The embossed fan closes at the central knee boss.
                ray = (.5+.5*cos(18*a*(.48+abs(t-.49))))**4
                p += front*(.0038*u*ray*sin(2*tau*t)**2)
        if great:
            normal = unit(outside*.49+front)
            point = hub+.062*normal
            m.loft(shin,BRONZE,[(point+normal*lift,r,r,col) for lift,r,col in (
                (-.009,.016,base),(.001,.017,BRONZE),(.005,.016,rim),
                (.006,.014,EDGE),(.004,.012,DARK),(.007,.009,BRONZE),
                (.011,.008,rim),(.013,.003,EDGE))],32,METAL,normal,axis)
        # Articulated side wing, folded away from the head of the hinge.
        pivot = hub+.062*outside
        start = len(m.xyz)
        m.loft(shin,base,[(pivot+t*outside-.031*front,d,w,c) for t,d,w,c in (
            (-.011,.052,.036,DARK),(-.001,.063,.044,BRONZE),
            (.003,.064,.045,rim),(.005,.061,.042,rim),(.006,.057,.039,base),
            (.012,.044,.03,base),(.015,.021,.014,base))],24,METAL,outside,front)
        for p in m.xyz[start:]:
            aft = max(0,(pivot-p)@front/.095)
            p += outside*.007*aft - axis*.012*aft*aft - front*.014*aft**6
        fastener(m,shin,pivot+.012*outside,outside,.012,BRONZE)
        fastener(m,shin,pivot+.02*outside,outside,.006,rim)
        # A long back seam and its two catches sit on the lateral edge.
        seam = [ankle+t*calf+dx*front+r*outside for t,dx,r in (
            (.046,0,.045),(.096,0,.043),(.172,0,.039),(.227,0,.037),
            (.34,-.001,.039),(.48,-.004,.044),(.605,-.007,.049),
            (.697,-.007,.05),(.756,-.005,.049),(.795,-.004,.048))]
        for a,b in zip(seam,seam[1:]):
            m.tube(shin,BRONZE if gilt else DARK,a,b,.0016,n=6,finish=METAL)
        for t,dx,r in ((.202,0,.038),(.636,-.007,.05)):
            p = ankle+t*calf+dx*front+r*outside
            for z in (-.011,.011):
                a = p+z*front
                m.tube(shin,BRONZE,a-.009*axis,a+.009*axis,.0034,n=8,finish=METAL)
                fastener(m,shin,a+.002*outside,outside,.0027,rim)
            m.tube(shin,BRONZE,p-.012*front,p+.012*front,.0031,n=8,finish=METAL)
        if great or angel:
            for i in range(5):
                p = pivot+.013*outside
                m.vane(shin,p,p-(.06+.008*cos(i))*front+.014*(i-2)*axis,
                       .008,outside,GOLD,BRONZE,METAL,.24)
            for sign in SIDES:
                # Palm-like engraving branches out of the embossed rib.
                for j in range(7 if gilt else 3):
                    t = .25+.056*j
                    a = ankle+t*calf+(.048+.011*(t-.25))*front
                    b = a+.026*axis+.026*sign*outside-.005*front
                    m.vane(shin,a,b,.0045,front,BRONZE,rim,METAL,.67)
        return

    bare = m.name=='zealot'
    wrap = m.name=='pikeman'
    cloth = '4d3e35' if m.name in ('footman','pikeman') else '473529'
    # Keep the thigh light under the tunic. Gathers over the knees and
    # ankles carry the silhouette when the stride opens.
    m.loft(thigh, SKIN if bare else cloth, [(knee+t*(hip-knee),x,w) for t,x,w in (
        (-.11,.043,.038),(.01,.056,.049),(.14,.054,.049),(.29,.057,.053),
        (.62,.064,.057),(1,.061,.06))],16,10 if bare else CLOTH,upper,smooth=2)
    if monk:
        m.loft(shin,cloth,[(ankle+t*calf,r,w) for t,r,w in (
            (0,.043,.038),(.29,.04,.034),(.57,.049,.044),(1,.052,.046))],
            16,CLOTH,axis,smooth=2)
    else:
        start = len(m.xyz)
        n = 40 if bare else 34
        m.loft(shin,SKIN if bare else cloth,[(ankle+t*calf+d*front,r,w) for t,d,r,w in (
            (.03,0,.038,.033),(.17,0,.041,.035),(.29,0,.046,.041),
            (.44,-.002,.048,.043),(.56,-.004,.053,.046),(.635,-.005,.055,.048),
            (.7,-.004,.053,.047),(.77,-.002,.049,.044),(.835,0,.048,.044),
            (.93,.003,.052,.047),(1,.005,.054,.049),(1.04,.005,.051,.047),
            (1.089,.001,.04,.039))],n,10 if bare else CLOTH,axis,front,smooth=3)
        for i,p in enumerate(m.xyz[start:]):
            a = tau*i/n
            u = (p-ankle)@axis/np.linalg.norm(calf)
            if bare:
                # Patella above a shallow tendon hollow.
                p += front*max(0,cos(a))**4*(.006*np.exp(-((u-.983)/.088)**2)
                                            -.004*np.exp(-((u-.861)/.064)**2))
            else:
                crease = sin(39*u+3.1*cos(a+5*u)+.31*s)
                pinch = (.64*crease+.44*sin(41*u-2.27*cos(a-4*u))+.13*cos(9*a))
                pinch -= .76*(.5+.5*cos(57*u+4*cos(2*a)-s))**3
                p += .0048*pinch*(front*cos(a)-outside*s*sin(a))
                m.colours[start+i] *= .92+.26*pinch
    if wrap:
        # Bias-cut linen spirals, each turn overlapping the one below it.
        for i in range(8):
            t = .16+.079*i
            r = .044+.014*t
            start = len(m.xyz)
            col = 'ae9572' if i%2 else 'bba47f'
            n = 32
            m.loft(shin,col,[(ankle+t*calf+d*axis,r+dr,r-.003+dr,c) for d,dr,c in (
                (-.014,-.001,'69553c'),(-.012,.003,'826748'),(-.009,.004,'d1b993'),
                (.013,.003,col),(.02,.001,'937351'))],n,CLOTH,axis,front)
            for j,q in enumerate(m.xyz[start:]):
                a = tau*j/n
                q += axis*(.008*sin(a+i*.93)+.002*cos(3*a+i*.37))
                q -= front*(.005*i/7)
    # The boot shaft has a wrapped cuff and two gathered folds. Keep
    # its upper edge low enough to expose linen or trouser cloth above it.
    height = {'footman':.24,'pikeman':.19,'archer':.32,'marksman':.47,
              'zealot':.457,'monk':.39,'priest':.43}[m.name]
    n = 36
    boot = '724b30' if m.name in ('archer','marksman') else '573a27'
    start = len(m.xyz)
    m.loft(shin,boot,[(ankle+t*height*calf,r,w,c) for t,r,w,c in (
        (-.085,.041,.038,BOOT),(.003,.047,.042,boot),(.161,.048,.043,boot),
        (.23,.045,.041,BOOT),(.36,.049,.044,boot),(.49,.047,.042,BOOT),
        (.59,.05,.045,boot),(.722,.052,.046,boot),(.76,.054,.048,SHADOW),
        (.785,.056,.049,'835636'),(.91,.055,.048,boot),
        (.952,.056,.05,'956947'),(1,.055,.048,BOOT),(1.014,.05,.044,SHADOW))],
        n,LEATHER,axis,front)
    for i,p in enumerate(m.xyz[start:]):
        a = tau*i/n
        row = i//n
        p += axis*(.0047*sin(2*a+.42*row)+.002*cos(5*a))
        if row>7:
            p += axis*.005*sin(a+.84*s)
    if monk:
        return
    if not wrap:
        # A pair of narrow, counter-wound leather thongs. The crossed ends
        # tuck under the rolled top of the boot or bite into the trousers.
        for side in SIDES:
            for i,t in enumerate(np.linspace(0,1,86)):
                a = side*(.19+tau*t*1.67)
                radial = cos(a)*front+sin(a)*outside
                rise = (.15+t*(.57 if m.name=='footman' else .45))
                mid = ankle+rise*calf-.003*t*front
                r = .049+.005*t+.002*sin(6*t)+.0011*side
                for j,(d,lift,c) in enumerate(((-.004,0,BOOT),(-.003,.002,'b68859'),
                                             (.002,.002,'805034'),(.004,-.001,BOOT))):
                    k = m.point(shin,mid+(r+lift-.004*sin(a)**2)*radial+d*axis,c,LEATHER)
                    if i and j:
                        pair = [(k-5,k-1,k),(k-5,k,k-4)]
                        m.tris.extend(pair if side*s < 0 else [tri[::-1] for tri in pair])
    # A thin crossing ankle tie sits on the leather ridges.
    for sign in SIDES:
        start = len(m.xyz)
        m.loft(shin,'8e6544',[(ankle+height*.425*calf+t*axis,r,r-.005,c) for t,r,c in (
            (-.004,.05,BOOT),(-.002,.052,'966648'),(.002,.052,'855436'),(.004,.05,BOOT))],
            n,LEATHER,axis,front)
        for j,q in enumerate(m.xyz[start:]):
            q += axis*height*.056*sin(tau*j/n)*sign
    if m.name in ('zealot','marksman','archer'):
        center = ankle+height*.875*calf+.049*outside
        for sign in SIDES:
            p = center+.011*sign*front
            m.tube(shin,BRONZE,p-.009*axis,p+.009*axis,.002,n=8,finish=METAL)
            q = center+.008*sign*axis
            m.tube(shin,BRONZE,q-.012*front,q+.012*front,.002,n=8,finish=METAL)
        m.tube(shin,BRONZE,center-.011*front,center+.006*front,.002,n=8,finish=METAL)
