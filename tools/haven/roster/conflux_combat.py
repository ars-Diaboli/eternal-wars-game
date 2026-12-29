"""Close combat sculpts. All distances and bone names follow the travel rig."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, METAL, PALE,
                  SIDES, STEEL, TEAM, Skin, X, Y, Z, blend, colour, unit, v)


def sculpt(guard):
    # Reuse the exact rig, including asymmetric arm pivots and release sockets.
    m = Skin(guard.name, guard.metres, True)
    m.joints = guard.joints
    joints = {name: i for i,(name,_,_) in enumerate(m.joints)}
    if m.name in ('wisp', 'worldwatcher'):
        armillary(m,joints)
    elif m.name in ('psychic-elemental','magic-elemental','specter','banshee'):
        vestments(m,joints)
    elif m.name in ('gog','magog'):
        artillery(m,joints)
    elif m.name in ('breeder','fel-breeder'):
        brood(m,joints)
    else:
        incarnate(m,joints)
    return m


def bulb(m,b,c,r,paint,field=10,n=16):
    x,y,z = r if not np.isscalar(r) else (r,r,r)
    m.loft(b,paint,[(c+Y*y*sin(a),x*cos(a),z*cos(a))
           for a in np.linspace(-1.48,1.48,max(6,n//2+2))],n,field)


def path(m,b,points,widths,paint,field=CLOTH,n=8,steps=3,tip=None,flat=1.):
    """Parallel transport along a cubic spline, e.g. a lock, ripple, tendon or fillet."""
    if np.isscalar(widths):
        widths = [widths]*len(points)
    nodes = np.column_stack((points,widths))
    slope = np.gradient(nodes,axis=0)
    t = np.linspace(0,len(nodes)-1,steps*(len(nodes)-1)+1)[:,None]
    i = np.minimum(t.astype(int).ravel(),len(nodes)-2)
    u = t-i[:,None]
    arr = nodes[i]+u*u*(3-2*u)*(nodes[i+1]-nodes[i])+u*(1-u)*((1-u)*slope[i]-u*slope[i+1])
    centers = arr[:,:3]
    tangents = np.gradient(centers,axis=0)
    tangents /= np.linalg.norm(tangents,axis=1)[:,None]
    across = X if abs(tangents[0,0])<.8 else Z
    angles = np.arange(n)*tau/n
    first = len(m.xyz)
    base,light = colour(paint),colour(tip or paint)
    for k,(p,d) in enumerate(zip(centers,tangents)):
        across = unit(across - d*(d@across))
        normal = np.cross(d,across)
        radius = max(.00016,arr[k,3])
        tone = base+(light-base)*(k/(len(arr)-1))
        ring = p+radius*(np.cos(angles)[:,None]*across+flat*np.sin(angles)[:,None]*normal)
        for q in ring:
            m.point(b,q,tone,field)
        if k:
            m.join(first+(k-1)*n,n)
    last = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])


def hoop(m,b,c,u,w,radius,width,paint,field=METAL,count=32):
    path(m,b,[c+radius*(cos(a)*u+sin(a)*w) for a in np.linspace(0,tau,count+1)],
         width,paint,field,8,1)


def fleuron(m,b,c,across,up,r,paint=GOLD):
    """Four chased petals around a stud."""
    for side in SIDES:
        for vertical in SIDES:
            path(m,b,[c+r*(side*x*across+vertical*y*up) for x,y in
                 ((0,0),(.27,.46),(.66,.59),(.95,.11),(.65,.19),(.35,.07),(0,0))],
                 .055*r,paint,13,5,2)
    bulb(m,b,c,.18*r,EDGE,13,8)


def armillary(m,j):
    large = m.name=='worldwatcher'
    body,eye = j['Spine_C'],j['Skull_C']
    c = m.joints[body][2]
    r = .347 if large else .266
    # A cloudy, nacreous shell. Distort the eddies in Cartesian space so the
    # same whorls close smoothly over the poles and behind the moving eye.
    n = 296
    a = -tau*np.arange(n)/n
    pearl = colour('eeb378' if large else 'edc89e')
    milk = colour('fff4d4')
    directions = np.column_stack((np.cos(a),np.zeros(n),np.sin(a)))
    first = len(m.xyz)
    for k,t in enumerate(np.linspace(-1.532,1.532,178)):
        d = directions*cos(t)+Y*sin(t)
        x,y,z = d.T
        knot = np.sin(7*x+4*z+np.sin(9*y))+np.sin(5*y-4*z)
        wave = 17*(y+.29*z)+2.5*knot
        thread = np.cos(3.2*wave+1.3*np.sin(23*z+knot))
        glint = (.5+.5*np.cos(wave))**2
        radius = r*(1+.013*knot+.009*glint+.0023*thread)
        shade = np.clip(.52+.19*knot+.37*glint+.065*thread,0,1)
        tint = (.71+.17*y[:,None])*(pearl+(milk-pearl)*shade[:,None])
        for p,col in zip(c+d*radius[:,None],tint):
            m.point(body,p,col,LIGHT if not large else 15)
        if k:
            m.join(first+(k-1)*n,n)
    for sign,ring in ((-1,first),(1,first+177*n)):
        pole = m.point(body,c+sign*r*Y,milk,LIGHT if not large else 15)
        for i in range(n):
            a,b = ring+i,ring+(i+1)%n
            m.tris.append((pole,a,b) if sign>0 else (pole,b,a))
    # A bright nucleus and spiralling corona suspended in the open shell.
    if not large:
        # Broad rolling eddies surround the pearl. Finer threads split from the
        # edge of each current as it climbs past a rotating petal.
        for i in range(12):
            line = []
            rim = []
            for t in np.linspace(0,1,55):
                a = t*2.9+i*2.4
                d = unit(v(cos(a),sin(1.7*a+i),sin(a)))
                w = r*(1.025+.17*sin(3.14*t)**2+.066*cos(9*t+i))
                line.append(c+w*d)
                rim.append(c+(w+.01+.009*sin(18*t+i))*d+.011*sin(i+6*t)*Y)
            widths = .00045+.014*np.sin(np.linspace(0,3.14,55))**1.4
            path(m,body,line,widths,'f6a046',LIGHT,9,1,'fff6d8',.47)
            path(m,body,rim,widths*.16,'ffcc77',LIGHT,6,1,'ffeed6')
        for i in range(8):
            line = []
            for t in np.linspace(0,1,42):
                a = t*4.85+i*.786
                d = unit(v(1.34-t,t*cos(a),t*sin(a)))
                line.append(c+(r+.011+.013*sin(9*t+i))*d)
            path(m,eye,line,.008*np.linspace(1,.04,42),'fff6d2',LIGHT,8,2,'e09a48')
    # Wisps of moving light skim the pearl inside its three rotating petals.
    for i in range(11 if not large else 4):
        axis = unit(v(cos(i),sin(i),cos(i*4)))
        across = unit(np.cross(axis,Y))
        normal = np.cross(axis,across)
        points = []
        widths = []
        for t in np.linspace(0,1,39):
            a = 4.7*t+.82*i
            d = unit(cos(a)*across+sin(a)*normal+.26*sin(t*8+i)*axis)
            points.append(c+(r+.004+.019*sin(8*t+i)**2)*d)
            widths.append(.0006+.0047*sin(t*3.14)**2)
        path(m,body,points,widths,'fda935',LIGHT,8,1,'fff4de')
    if large:
        # Domed honey-coloured iris with individual dark and bright striae.
        face = c+.324*X
        m.loft(eye,'c58632',[(face-.016*X,.15,.15,IVORY),(face+.023*X,.113,.113,'fff0b5'),
               (face+.038*X,.087,.087,'feb63c'),(face+.045*X,.046,.046,'db982b'),
               (face+.046*X,.034,.034,'301700')],64,13,X,Y,smooth=3)
        # Layered amber limbus and radial fibres recessed under the cornea.
        # Keep the striations directly on the iris so they survive oblique views.
        n = 192
        start = len(m.xyz)
        for k,t in enumerate(np.linspace(0,1,18)):
            r0 = .032+.058*t
            for i in range(n):
                a = -tau*i/n
                ray = sin(57*a+.76*sin(19*a+t*7))+cos(29*a+sin(t*5))
                d = Y*cos(a)+Z*sin(a)
                p = face+(.0495-.011*t*t+.00032*ray)*X+r0*d
                m.point(eye,p,'d39030',13)
                m.colours[-1] *= (.88+.34*ray)*(.28+1.35*sin(3.14*t)**.73)
            if k:
                m.join(start+n*(k-1),n)
        bulb(m,eye,face+.047*X,(.011,.036,.036),'311b13',10,40)
        bulb(m,eye,face+v(.056,.026,.015),.009,IVORY,LIGHT,18)
        bulb(m,eye,face+v(.052,.037,.005),.003,IVORY,LIGHT,12)
        for s in SIDES:
            line = [c+v(.277+.082*sin(t),s*.093*sin(t),.189*cos(t))
                    for t in np.linspace(0,tau/2,36)]
            path(m,eye,line,[.003+.013*sin(i*tau/70) for i in range(36)],'a55d1f',13,10,1,EDGE)
    for i,name in enumerate(('Train_C','Mantle_C','Neck_C')):
        band = j[name]
        u,w = ((unit(v(.81,-.43,0)),Z),(unit(v(.43,.11,.84)),Y),
               (unit(v(.38,0,-.87)),unit(v(.58,.8,.327))))[i] if large else (unit(v(.48,0,-.87)),Y)
        w = unit(w-u*(u@w))
        normal = np.cross(u,w)
        radius = .387+i*.019 if large else .356
        n = 152 if large else 96
        start = len(m.xyz)
        lips = [[],[]]
        stamps = []
        for k in range(n+1):
            t = k/n
            a = tau*t if large else i*tau/3-.74+1.53*t
            direction = u*cos(a)+w*sin(a)
            tangent = -u*sin(a)+w*cos(a)
            p = c+direction*radius
            width = .034 if large else .004+.107*sin(t*tau/2)**1.39
            sections = ((-1,0,BRONZE),(-.94,.008,GOLD),(-.84,.011,EDGE),(-.76,.007,BRONZE),
                        (-.65,.006,'6e412b'),(0,.009,'975f33'),(.65,.006,'8a5123'),
                        (.76,.007,BRONZE),(.84,.011,EDGE),(.94,.008,GOLD),(1,0,BRONZE),
                        (.88,-.012,'583110'),(0,-.015,'3f2213'),(-.88,-.012,'48230f'))
            for z,h,paint in sections:
                m.point(band,p-normal*(z*width)+direction*h,paint,13)
            if k:
                m.join(start+(k-1)*len(sections),len(sections))
            for s in SIDES:
                lips[int(s>0)].append(p+direction*.01+normal*s*width*.84)
            if k%(12 if large else 9)==5 and width>.023:
                stamps.append((p+.012*direction,tangent,normal,min(.032,width*.75)))
        if not large:
            end = len(m.xyz)-len(sections)
            for k in range(1,len(sections)-1):
                m.tris.extend([(start,start+k+1,start+k),(end,end+k,end+k+1)])
        for stamp in stamps:
            fleuron(m,band,*stamp)
        # A track of gold leaves on each cheek of the plate. On an intact
        # instrument these become a circular scale of solar and lunar marks.
        marks = 13 if large else 10
        def stamp_at(a,offset,h):
            return c+(radius+h)*(u*cos(a)+w*sin(a))+offset*normal
        for k in range(marks):
            t = (k+.5)/marks
            angle = tau*t if large else i*tau/3-.74+1.53*t
            width = .034 if large else .004+.107*sin(t*tau/2)**1.39
            p = stamp_at(angle,0,.012)
            bulb(m,band,p,.007 if large else width*.12,'ffce72',13,17)
            for s in SIDES:
                for side in ((1,) if large else SIDES):
                    leaf = []
                    for phase in np.linspace(0,tau,36 if large else 26):
                        arc = (.096 if large else .047)*side*(1-cos(phase))
                        across = s*width*(.32+.25*sin(phase)-.095*cos(phase))
                        leaf.append(stamp_at(angle+arc,across,.01+.0016*cos(phase)))
                    path(m,band,leaf,.00165 if large else .0022,EDGE,13,9,1,GOLD)
        # Recessed gold knotwork follows each curved plate, with curled edges
        # and a bright rolled lip. Keep every detail on its rotating band.
        for s,lip in zip(SIDES,lips):
            path(m,band,lip,.0023,'ffdc8a',13,6,1)
            scroll = []
            for k,pt in enumerate(lip):
                t = k/n
                width = .034 if large else .004+.107*sin(t*tau/2)**1.39
                a = t*tau*(18 if large else 6)
                scroll.append(pt-s*width*(.32+.177*cos(a))*normal)
                if width>.022 and k%6==0:
                    bulb(m,band,pt-s*.148*width*normal,.0036,EDGE,13,8)
            path(m,band,scroll,.00185,EDGE,13,6,2)
            if not large:
                # The Wisp keeps three broken fragments of the same cage.
                root = 42
                line = lip[root:root+13]
                path(m,band,line,.0052,BRONZE,13,10,2,GOLD)
        p = c+radius*(u*cos(i*tau/3)+w*sin(i*tau/3))
        axis = unit(p-c)
        m.loft(band,BRONZE,[(p+x*axis,d,d,h) for x,d,h in
               ((-.009,.021,BRONZE),(.007,.032,BRONZE),(.012,.036,GOLD),
                (.017,.033,EDGE),(.018,.022,BRONZE),(.025,.022,GOLD))],
               28,13,axis,normal)
        bulb(m,band,p+.024*axis,.018,EDGE,TEAM,18)
        for k in range(6):
            a = tau*k/6
            out = cos(a)*normal+sin(a)*np.cross(normal,axis)
            bulb(m,band,p+.018*axis+.026*out,.0043,EDGE,13,9)
        axis = unit(v(0,.48*(-1)**i,1))
        path(m,band,[c+(r+.033+i*.036)*(X*cos(a)+axis*sin(a))
                      for a in np.linspace(i*2.08,i*2.08+2.01,48)],.0037,IVORY,LIGHT,8,1)
        bulb(m,band,c+(r+.033+i*.036)*(X*cos(i*2.08)+axis*sin(i*2.08)),.019,IVORY,LIGHT)


def cloth_panel(m,b,rows,paint,trim,frayed=False,body=False,braid=False):
    """Gravity folds tapering into the shoulders. Additional silhouette tabs share the hem."""
    wail = m.name=='banshee'
    ghost = wail or m.name=='specter'
    psychic = m.name=='psychic-elemental'
    if wail:
        n,layers = (188 if body else 148),9
    elif ghost:
        n,layers = (282 if body else 228),12
    else:
        n = (380 if body else 304) if psychic else (314 if body else 230)
        layers = 16 if psychic else 13
    start = len(m.xyz)
    rows = np.array(rows)
    slope = np.gradient(rows,axis=0)
    count = (len(rows)-1)*layers
    for h in range(count+1):
        j = min(h//layers,len(rows)-2)
        t = h/layers-j
        y,x,r,w,slit = (rows[j]+t*t*(3-2*t)*(rows[j+1]-rows[j])
                        +t*(1-t)*((1-t)*slope[j]-t*slope[j+1]))
        bone = blend(0,b,min(1,y/.61)) if body and y<.61 else b
        for i in range(n+1):
            u = i/n
            a = slit+(tau-2*slit)*u
            sway = sin(a*3+2*y)+.62*sin(a*5+5*y)
            k = 15*a+1.12*sway+.52*sin(y*8)
            pinch = (.5-.5*cos(k))**3
            # Narrow gathers emerge from under the collar, flatten and
            # fan into diagonal tension wrinkles along the parted seams.
            gather = 2*k+1.6*sin(11*y+3*a)+.35*sin(17*a)
            pull = (1-abs(2*u-1))*6.4+16*y+1.7*sin(a*3+9*y)
            wrinkle = .026*sin(gather)+.013*sin(3*k+.7*cos(pull))
            ridge = .079*cos(k)-.064*pinch-.044*sin(a*8+y*3)+wrinkle
            ridge += (.031*cos(pull)+.021*sin(2.2*pull))*(1 if not body else .5)
            twist = a+.21*(1-y)*sin(a*2+3*y)*sin(u*tau/2)
            hem = (1-h/count)**4
            height = y+hem*(.025*sin(k*.5)**2+.02*sin(a*3)**2)
            if frayed:
                height += hem*(.097*sin(35*u+sin(7*a))**8+.026*sin(87*u)**4)
            p = v(x+r*(1+ridge)*cos(twist),height,w*(1+ridge)*sin(twist))
            if ghost:
                p[0] -= (.196 if frayed else .088)*(1-y)**2
            edge = not body and min(i,n-i) in (0,2)
            m.point(bone,p,trim if h==0 or edge else paint,CLOTH)
            m.colours[-1] *= max(.13,.86+2.07*ridge-.131*pinch+.054*sin(8*y+5*a))
            if h and i:
                a0 = start+(h-1)*(n+1)+i-1
                m.tris.extend([(a0,a0+n+1,a0+1),(a0+1,a0+n+1,a0+n+2)])
    if body and not wail:
        # A diagonal fold falls beneath the clasp into a pointed front panel.
        # Trace the surface through each row so the brow of the pleat remains
        # attached while the chest leans independently of the skirt.
        first = len(m.xyz)
        width = 17
        for h in range(3,count-4):
            t = (h-3)/(count-8)
            for i in range(width):
                u = 2*i/(width-1)-1
                col = (n*(.039*u+.012*sin(6*t)))%n
                idx = start+h*(n+1)+int(col)
                p = m.xyz[idx]+(col-int(col))*(m.xyz[idx+1]-m.xyz[idx])
                out = v(cos(tau*col/n),0,sin(tau*col/n))
                p = p+out*(.01+.009*cos(8*u+t*4))+Y*(.109*abs(u)**1.3*(1-t)**3)
                dye = '89716a' if not ghost and i in (0,width-1) else paint
                m.point(blend(0,b,min(1,p[1]/.61)),p,dye,CLOTH)
                if i and h>3:
                    j = first+(h-4)*width+i-1
                    m.tris.extend([(j,j+width,j+1),(j+1,j+width,j+width+1)])
    if not body:
        edges = [m.xyz[start:start+n+1]]
        for k in (0,n):
            edges.append([m.xyz[start+i*(n+1)+k] for i in range(count+1)])
        for i,line in enumerate(edges):
            if frayed and i==0:
                continue
            path(m,b,line,.0039 if braid else .0027,trim,13 if braid else CLOTH,8,2)
        if braid and not wail:
            for s in SIDES:
                scroll = []
                for i in range(n+1):
                    p = m.xyz[start+i]
                    q = m.xyz[start+i+n+1]
                    out = unit(v(p[0]-rows[0,1],0,p[2]))
                    scroll.append(p+.005*out+(.58+.23*s*sin(tau*i/12))*(q-p))
                path(m,b,scroll,.00165,trim,13,6,1,GOLD)
        if braid:
            for i in range(3,n-2,6 if wail else 4):
                p = m.xyz[start+i+n+1]
                up = unit(m.xyz[start+i+2*(n+1)]-p)
                right = unit(m.xyz[start+i+n+2]-p)
                fleuron(m,b,p+.004*unit(np.cross(up,right)),right,up,.0095,trim)
        if frayed:
            # Torn selvedges hang free, curling back towards the cloth.
            for i in range(3,n-3,6):
                p = edges[0][i]
                out = unit(v(p[0]-rows[0,1],0,p[2]))
                reach = min(p[1]-.006,.034+.061*cos(i*4)**2)
                line = [p+reach*t*(out*.35-Y-.32*t*X)+.006*sin(6*t)*out
                        for t in np.linspace(0,1,16)]
                path(m,b,line,.00042+.008*np.linspace(1,0,16)**1.4,
                     paint,CLOTH,7,1,trim,.29)


def stone(m,b,c,paint,magic=False):
    """A faceted pectoral in a deep double collet."""
    for q,r,dy,tint,f in ((0,.074,.108,'7d512f',13),(.008,.066,.094,EDGE,13),
                          (.016,.059,.084,'33213a',METAL),(.023,.055,.079,paint,LIGHT)):
        p = c+q*X
        m.loft(b,tint,[(p-dy*Y,.003,.001),(p,.027,r),(p+dy*Y,.003,.001)],6,f)
    for i in range(8):
        a = i*tau/8
        p = c+v(.025,.079*cos(a),.056*sin(a))
        if magic:
            m.vane(b,c+.051*X,p,.014,X,('2c96f9','82ffaf','ffde48','f78d1b',
                                         'd11141','763ce6','3f1cd1','f34ab1')[i],IVORY,LIGHT,.13)
        bulb(m,b,p,.006,EDGE,13,9)
    # Pierced bezels and radiating filigree between the gemstone and cloak.
    for s in SIDES:
        path(m,b,[c+v(.025,-.111,0),c+v(.025,0,s*.081),c+v(.025,.111)],
             [.003,.005,.003],GOLD,13,8,2)
        for i in range(5):
            p = c+v(.02,.019*(i-2),s*(.083-.011*abs(i-2)))
            line = [p,p+v(-.009,.013,s*.024),p+v(-.024,.031,s*.029),
                    p+v(-.019,.044,s*.019),p+v(-.015,.035,s*.013)]
            path(m,b,line,[.002,.003,.003,.002,.001],BRONZE,13,7,5,GOLD)
    bulb(m,b,c+v(.03,-.103),(.009,.025,.013),IVORY,TEAM)


def face(m,head,c,tint,hair,shade,dead=False,jaw=None):
    """Continuous facial planes with an inset orbit and projected muzzle."""
    strong = m.name=='efreet'
    chin = head if jaw is None else jaw
    # From the underside of the mandible to the crown. The lateral jaw
    # angle is much more pronounced on the Efreet than on either queen.
    rows = [(-.096,.051,.011,.014),(-.088,.044,.032,.03),
            (-.074,.031,.047,.05 if strong else .039),
            (-.059,.019,.061,.057 if strong else .048),
            (-.036,.01,.071,.061),(-.018,.005,.078,.068),
            (.002,0,.081,.065),(.019,-.002,.087,.068),
            (.044,-.007,.086,.07),(.071,-.011,.069,.061),
            (.087,-.014,.042,.038),(.094,-.014,.011,.01)]
    first = len(m.xyz)
    m.loft(head,tint,[(c+v(x,y),depth,width) for y,x,depth,width in rows],
           106 if dead else 166,10,smooth=8 if dead else 12)
    points = np.array(m.xyz[first:])-c
    x,y,z = points.T
    z = abs(z)
    def bump(h,k,ry,rz):
        return np.exp(-((y-h)/ry)**2-((z-k)/rz)**2)
    socket = bump(.003,.029,.012,.019)
    cheek = bump(-.017,.041,.013,.021)
    hollow = bump(-.04,.046,.017,.024)
    brow = bump(.015+.18*z,.026,.008,.024)
    # Blend the bridge into the alae, the two philtral columns into the lip
    # and the cheek mound into a fold curving down to the corner of the mouth.
    wing = bump(-.028,.01,.005,.006)
    fold = bump(-.041,.018-.48*(y+.038),.014,.003)
    lip = bump(-.056,0,.012,.024)
    relief = ((.006 if strong else .004)*cheek-.011*socket+(.006 if strong else .003)*brow
              -(.012 if dead else .005)*hollow+.005*lip
              +(.009 if strong else .006)*bump(-.079,0,.012,.019)
              -.003*bump(-.066,0,.004,.014)+.0017*bump(-.042,.005,.008,.003)
              +(.014 if strong else .011)*bump(-.007,0,.026,.009)+.021*bump(-.025,0,.009,.011)
              +.009*wing-.002*fold+.002*bump(.021,0,.012,.01)
              -.002*bump(.019,.007,.01,.002))
    if dead:
        relief -= .021*bump(-.065,0,.022,.021)
        y -= .018*bump(-.094,0,.019,.043)
    elif strong:
        points[:,2] *= 1+.08*np.exp(-((y+.049)/.032)**2)
    # Turn the eyelid back into the socket. Carry that shadow round the
    # cheekbone, and roll the upper lip over the philtral columns.
    crease = bump(.01+.21*(z-.03),.029,.0018,.015)
    tear = bump(-.006-.43*(z-.026),.025,.0023,.012)
    cupid = bump(-.051+.002*np.cos(305*z),.009,.0034,.011)
    relief += .0021*cupid-.0017*crease-.0012*tear
    relief += .0031*bump(-.018,.046,.006,.012)-.0022*bump(-.058,.023,.004,.003)
    if strong:
        # Deep glabellar furrows and branching creases beneath the temple.
        relief += .004*bump(.013+.19*z,.024,.009,.023)
        relief -= .0027*bump(.024,.005+.14*(y-.023),.013,.0022)
        for i in range(3):
            relief -= .0016*bump(.006+(z-.043)*(.41*i-.37),.047,.0013,.008)
    elif not dead:
        # A narrow, overhanging facial shield on the two brood queens.
        relief -= .0032*bump(-.033,.038,.016,.013)
        relief += .004*bump(.016+.37*z,.041,.009,.023)
        points[:,2] *= 1-.073*bump(-.065,.033,.021,.024)
    facing = np.clip((x-.027)/.027,0,1)
    x += facing*relief
    shade_plane = .1*cheek-.61*socket-.24*hollow-.17*fold-.21*bump(-.066,0,.006,.02)
    shade_plane += .12*cupid-.19*crease-.18*tear
    for i,p in enumerate(points,first):
        k = i-first
        m.xyz[i] = c+p
        m.colours[i] *= 1+facing[k]*shade_plane[k]
        if jaw is not None and p[1]<-.056:
            opening = min(1.,(-.056-p[1])/.022)
            m.bones[i] = (head,jaw,0,0)
            m.weights[i] = (1-opening,opening,0,0)
    for s in SIDES:
        def q(x,y,z):
            return c+v(x,y,s*z)
        # Recessed eyes taper to both canthi, under a weight-bearing brow.
        bulb(m,head,q(.065,.003,.029),(.01,.007 if not dead else .013,.015),'281617',10,24)
        if not dead:
            bulb(m,head,q(.07,.003,.028),(.006,.0044,.011),'a46a37',10,24)
            bulb(m,head,q(.075,.003,.027),(.002,.0036,.004),shade,LIGHT,18)
            bulb(m,head,q(.077,.003,.027),(.0006,.0029,.0015),'1c0c14',10,12)
            bulb(m,head,q(.0774,.004,.026),.00085,'ffe3b2',LIGHT,10)
        for t in SIDES:
            scale = 1.94 if dead else 1.
            line = [q(.076,.001,.013),q(.076,.002+t*.0044*scale,.024),
                    q(.073,.004+t*.0037*scale,.034),q(.066,.007,.044)]
            path(m,head,line,[.001,.002,.0018,.0006],tint,10,11,6)
            path(m,head,[p-.001*t*Y+.0017*X for p in line],
                 [.0004,.0008,.0006,.00024],hair,10,7,5)
            path(m,head,[p+.006*t*Y for p in line],
                 [.0004,.0016,.0011,.00023],tint,10,9,5)
        for i in range(7):
            h = i*.00072
            path(m,head,[q(.086,.011+h,.009),q(.084,.014+h,.024),q(.075,.02+h,.039),
                 q(.057,.016+h*.44,.054)],[.0005,.0012,.001,.00023],hair,FUR,7,5,tint)
        path(m,head,[q(.084,.008,.006),q(.092,-.009,.007),q(.099,-.025,.006),
             q(.093,-.031,.011)],[.001,.003,.004,.001],tint,10,11,6)
        bulb(m,head,q(.091,-.029,.01),(.008,.005,.007),tint)
        bulb(m,head,q(.096,-.032,.009),(.003,.0019,.004),'321518')
        path(m,head,[q(.092,-.031,.013),q(.083,-.037,.018),q(.076,-.049,.025),
             q(.069,-.06,.029)],[.001,.0017,.0013,.0004],tint,10)
        path(m,head,[q(.086,-.035,.004),q(.085,-.042,.005),q(.087,-.049,.007)],
             [.0006,.0015,.0007],tint,10)
        bulb(m,head,q(-.009,-.011,.066),(.013,.025,.008),tint)
        path(m,head,[q(-.004,-.027,.072),q(-.018,-.015,.075),q(-.019,.01,.075),
             q(-.006,.012,.073),q(-.001,-.003,.071)],[.001,.003,.003,.003,.001],tint,10)
        if not strong:
            # Swept roots under the crown join the hanging locks at the nape.
            for i in range(13):
                a = i/12
                line = [q(.052-.015*a,.061-.029*a*a,.058*a),
                        q(.029,.086-.049*a*a,.068*a),
                        q(-.012,.094-.065*a*a,.074*a),
                        q(-.061,.074-.055*a*a,.069*a),
                        q(-.101,.035-.046*a,.068*a),
                        q(-.122,-.031-.041*a,.063*a)]
                path(m,head,line,[.003,.009,.012,.014,.017,.007],
                     'a5988e' if dead else '401e19',FUR,8,3,
                     'd0c4bd' if dead else '672e23',.71)
        # Sternomastoid reaches from the mastoid to the suprasternal notch.
        path(m,head,[q(-.018,-.029,.052),q(-.028,-.078,.049),
             q(-.014,-.114,.029),q(.006,-.145,.009)],[.004,.012,.009,.002],tint,10,12,5)
    mouth = c+v(.081 if dead else .083,-.071 if dead else -.055)
    bulb(m,chin,mouth,(.008,.031 if dead else .0018,.025),'1c1018',10,32)
    for side in SIDES:
        line = []
        for u in np.linspace(-1,1,25):
            rise = .032*(1-u*u)**.6 if dead else .0039*(1-u*u)**.6
            peak = .0013*np.exp(-((abs(u)-.28)/.18)**2) if side>0 else 0
            line.append(mouth+v(.006-.012*u*u,side*rise-.003*u*u+peak,.025*u))
        path(m,head if side>0 else chin,line,[.0007+.003*sin(i*tau/48)**1.2 for i in range(25)],
             '87716c' if dead else '822f1d' if strong else '873829',10,12,2,flat=.87)
    if dead:
        for i in range(-3,4):
            p = mouth+v(.006-.0006*i*i,.027-.001*i*i,.0054*i)
            bulb(m,head,p,(.002,.004+.001*sin(i),.0025),'d8cbb1',8,10)
            bulb(m,chin,p-v(.002,.052-.0015*i*i),(.002,.003,.0024),'b9a98c',8,10)


def fibres(m,b,line,r,seed,base,tip):
    """Overlapping finer strands follow a swept lock, peeling away near the tips."""
    for k in range(4):
        strand = []
        radii = []
        for i,p in enumerate(line):
            t = i/(len(line)-1)
            a = seed+1.57*k+1.2*sin(4*t+seed*.55)
            strand.append(p+r*((1-.48*t)*(Y*cos(a)+Z*sin(a))+.42*sin(11*t+a)*Y
                               -t*t*(.3+1.6*cos(a)**2)*X))
            radii.append(.00027+r*(.08+.07*sin(k*2)**2)*(1-t)**.74)
        path(m,b,strand,radii,base,FUR,6,2,tip,.72)


def vestments(m,j):
    ghost = m.name in ('specter','banshee')
    wail = m.name=='banshee'
    mage = m.name=='magic-elemental'
    chest,cape,head = j['Spine_C'],j['Mantle_C'],j['Gaze_C' if ghost else 'Skull_C']
    cloth = ('463339' if wail else '676269') if ghost else ('272632' if mage else '2b252b')
    trim = ('8c643e' if wail else '96928e') if ghost else ('93111f' if mage else '641724')
    border = '987049' if wail or mage else 'a7a4a0' if ghost else '994638'
    cloth_panel(m,chest,[(.008,-.064,.293,.311,0),(.048,-.056,.271,.283,0),
                (.154,-.037,.213,.231,0),(.304,-.013,.177,.211,0),(.494,-.01,.14,.164,0),
                (.634,0,.117,.141,0),(.805,.003,.125,.166,0),(.913,0,.121,.156,0),
                (.967,0,.081,.087,0)],cloth,cloth,body=True)
    if mage or ghost:
        cloth_panel(m,cape,[(.012,-.196,.401,.352,.74),(.11,-.139,.337,.329,.76),
              (.29,-.091,.262,.275,.76),(.526,-.063,.206,.246,.65),
              (.785,-.014,.183,.22,.46),(.91,0,.155,.191,.19),(.99,0,.104,.112,.12)],
              cloth if ghost else trim,border,frayed=ghost,braid=mage)
    for i in range(2):
        cloth_panel(m,cape,[(.621+.104*i,-.041,.214,.312+.01*i,.73-.14*i),
              (.728+.081*i,-.031,.207,.28,.59-.11*i),(.814+.054*i,-.014,.194,.258,.36),
              (.896+.023*i,-.009,.173,.219,.24),(.943+.021*i,0,.134,.173,.15),
              (.978+.018*i,0,.118,.128,.09)],cloth if ghost else trim,border,
              frayed=ghost,braid=not ghost or wail)
    if not ghost:
        stone(m,chest,v(.164,.826),'77edfc' if mage else 'a639c2',mage)
    c = v(.049,1.068)
    if wail:
        face(m,head,v(.105,1.079),'c5bdb3','6d5e5e','29222a',True,j['Jaw_C'])
        m.tube(head,'a19691',v(.003,.916),c,.056,.055,20,10)
        for i in range(42):
            a = tau*i/42
            p = c+v(.052+.068*cos(a),.057,.069*sin(a))
            flow = sin(4.79*i)
            line = [p+v(-.037-.518*t-.061*t*i/42,.137*t*flow-.19*t+.049*sin(9*t+i)*t,
                        .131*sin(i)*t+.023*sin(13*t+i)) for t in np.linspace(0,1,13)]
            fibres(m,head,line,.019,i,'867978' if i%2 else 'b5aaa5','dfd4c8')
            path(m,head,line,[.001+.025*(1-k/12)**1.37 for k in range(13)],
                 '716765' if i%2 else 'b2a7a1',FUR,8,2,'dad2ca',.57)
        hoop(m,head,c+v(.054,.059),X,Z,.086,.011,'633928',13)
        for i in range(16):
            p = c+v(.054+.086*cos(tau*i/16),.062,.086*sin(tau*i/16))
            m.spike(head,'8c5a35',p,p+v(-.026,.041+.042*(i%2)),.013,13,12)
        for s in SIDES:
            p = v(.02,.933,.15*s)
            # Shingled iron with a weathered bronze roll at the shoulder.
            m.loft(cape,'54372f',[(p-.047*Y,.128,.129),(p-.037*Y,.129,.124,BRONZE),
                   (p-.028*Y,.124,.119),(p,.119,.108,'56312b'),
                   (p+.043*Y,.088,.078),(p+.063*Y,.031,.029)],24,13,smooth=3)
            for i in range(8):
                a = tau*i/8
                bulb(m,cape,p+v(.128*cos(a),-.032,.121*sin(a)),.0056,BRONZE,13,8)
            fleuron(m,cape,p+.125*X,Z,Y,.035)
    else:
        hood = '61575b' if ghost else '837370' if mage else trim
        m.loft(head,hood,[(v(-.005,.939),.135,.121),(v(0,1.009),.116,.123),
               (c,.111,.111),(c+.053*Y,.102,.107),(c+.094*Y,.088,.084),
               (c+.114*Y,.058,.063),(c+.123*Y,.022,.021)],36,METAL if mage else CLOTH,smooth=4)
        # The opening narrows at the chin and grows into the crown. A cloth
        # visor folds over the brow, a forged one has a rigid centre ridge.
        opening = c+.079*X
        bulb(m,head,opening,(.035,.093,.069),'120d13',CLOTH,32)
        for k in range(4):
            lip = []
            for a in np.linspace(0,tau,64):
                t = cos(a)
                point = (.017 if not mage else .006)*max(0,t)**12
                lip.append(opening+v(.026-.014*k+.013*t+point,
                           (.104+.005*k)*t+point-.008,
                           (.07+.009*k)*sin(a)*(.92+.19*t)))
            path(m,head,lip,.008 if k==1 else .014,
                 border if k==1 else hood,METAL if mage else CLOTH,12,1)
            # Raised interlaced piping rolls over the rim of the cowl.
            if k==0:
                for s in SIDES:
                    braid = []
                    for t in np.linspace(0,63,253):
                        h = min(62,int(t))
                        p = lip[h]+(t-h)*(lip[h+1]-lip[h])
                        a = tau*t/63
                        out = v(0,cos(a),sin(a))
                        braid.append(p+.012*X+s*.003*(sin(28*a)*X+cos(28*a)*out))
                    path(m,head,braid,.002,border if ghost else 'b3824b',13 if mage else 7,7,1)
                for p in lip[2:-1:4]:
                    bulb(m,head,p+.014*X,.0039,border,13 if mage else 7,9)
        # Draped welts fan over the hood; on the plated helm they become
        # fine raised flutes and two flanged visor rails.
        for s in SIDES:
            for k in range(4):
                line = [c+v(.095-.012*k,.072-.022*k,.059*s),
                        c+v(.061,.087-.022*k,s*(.064+.011*k)),
                        c+v(-.014,.085-.025*k,s*(.078+.011*k)),
                        c+v(-.076,.016-.026*k,s*(.098+.006*k)),
                        c+v(-.139,-.086-.015*k,s*.102)]
                size = .0052 if mage else .012
                path(m,head,line,size*np.array([.22,.91,1,.84,.13]),
                     BRONZE if mage else hood,13 if mage else CLOTH,10,7,
                     GOLD if mage else border,.66)
        if mage:
            for s in SIDES:
                for i in range(-5,6):
                    row = []
                    for z in np.linspace(-.082,.082,28):
                        y = i*.031+.96*z*s
                        k = (y/.091)**2+(z/.061)**2
                        if k<1.:
                            row.append(opening+v(.014+.029*(1-k)**.5,y,z))
                    if len(row)>2:
                        path(m,head,row,.0038,'d2a475',13,8,1)
        if ghost:
            for s in SIDES:
                bulb(m,head,opening+v(.035,.014,s*.028),(.005,.003,.008),'62e2ff',LIGHT)
                path(m,head,[opening+v(.04,.011,s*.022),opening+v(.039,.015,s*.031),
                     opening+v(.036,.024,s*.04)],[.001,.002,.0003],'61b6ba',LIGHT,8,5)
    if ghost:
        for s in SIDES:
            arm = j['Prayer_R' if s>0 else 'Prayer_L']
            wrist = v(.19,.664+s*.03,s*.026)
            elbow = v(.041,.651,s*.175)
            path(m,arm,[v(.01,.858,s*.151),elbow,wrist],[.081,.089,.038],cloth,CLOTH,24,9)
            base = len(m.xyz)
            cloth_panel(m,arm,[(.259,-.019,.129,.072,.59),(.43,.042,.127,.089,.62),
                        (.597,.093,.092,.084,.35),(.694,.121,.077,.075,.11)],
                        cloth,border,True)
            for q in m.xyz[base:]:
                q[2] += (.14+.064*(1-q[1]))*s
            bulb(m,arm,wrist,(.032,.035,.041),'858181',10,24)
            for k in range(4):
                p = wrist+v(.023,.023-.014*k,s*.022)
                line = [p,p+v(.015,.003,-.024*s),p+v(.021,-.004,-.047*s),
                        p+v(.018,-.015,-.067*s),p+v(.009,-.026,(-.082+.005*abs(k-1))*s)]
                path(m,arm,line,[.009,.008,.007,.006,.003],'b5aea9',10,12,5)
                for i in (1,2):
                    bulb(m,arm,line[i],.0084-.0008*i,'a9a09b',10,12)
                path(m,arm,[wrist+v(-.029,.016-.011*k,.055*s),p,line[1]+.005*X],
                     [.002,.003,.001],'978e88',10,9,6)
                path(m,arm,[line[3]+.005*X,line[4]+.004*X,line[4]-.006*Y],
                     [.004,.003,.0004],'877168',16,8,4,'5e4d44')
            path(m,arm,[wrist+.015*Y,wrist+v(.014,.037,s*.008),wrist+v(.019,.046,-.017*s),
                 wrist+v(.01,.038,-.038*s)],[.016,.013,.01,.005],'ada19b',10,12,5)
            p = v(.114,.921,s*.119)
            m.vane(chest,p,v(.163,.856,s*.039),.013,X,trim,border,TEAM)
        for i in range(17):
            a = .72+i*(tau-1.44)/16
            d = v(cos(a),0,sin(a))
            points = []
            for t in np.linspace(0,1,12):
                p = v(-.039-.289*t*t,.821-t*(.61+.16*sin(i*1.347)**2))
                points.append(p+d*(.199+.189*t+.028*sin(11*t+i)))
            path(m,cape,points,[.001+.054*sin(t*tau/2)**.62 for t in np.linspace(0,1,12)],
                 cloth,CLOTH,8,2,'99878c' if wail else 'ada6a0',.32)


def embers(m,b,root,size,n,phase=0):
    """Nested flames blown backwards. The inner filament remains gold."""
    for k in range(n):
        a = phase+tau*k/n
        off = v(cos(a),0,sin(a))
        curl = v(-sin(a),0,cos(a))
        h = size*(.61+.56*sin(17*a+2)**2)
        pts = []
        radii = []
        for t in np.linspace(0,1,16):
            p = root+size*(.15+.19*t)*off+Y*h*t
            p += size*(t**1.3*(.114*sin(a+8*t)-.46)*X+.088*sin(9*t+a)*curl)
            pts.append(p)
            radii.append(size*(.027+.138*sin(t*3.1))*(1-t**.83)+.0005)
        path(m,b,pts,radii,'ffb11b' if k%3 else 'ffe688',LIGHT if k%3 else CLOTH,
             8,2,'db2c02' if k%2 else 'f8740a',.51)
        # The hot inner flame separates and folds over a darker outer sheet.
        # Its two trailing edges peel in opposite directions in the updraft.
        for side in SIDES:
            fold = []
            for j,(p,width) in enumerate(zip(pts,radii)):
                t = j/15
                angle = side*(.5+3*t)+sin(9*t+a)
                edge = cos(angle)*off+sin(angle)*curl
                drift = .12*sin(11*t+a)*curl+.19*Y-.21*X
                fold.append(p+1.23*width*edge+size*t*t*side*drift)
            path(m,b,fold,np.array(radii)*(.68 if side>0 else .44),
                 'fff59a' if side>0 else 'e44203',LIGHT if side>0 else 10,
                 9,2,'ff6702' if side>0 else 'b62208',.46)
        if size>.19:
            # Thin backward curls bend around the main rising tongue of fire.
            for j in SIDES:
                strand = []
                for i,(p,r) in enumerate(zip(pts,radii)):
                    t = i/15
                    drift = size*t**1.6*(.113*sin(12*t+a+j)*X+.048*cos(15*t+a)*Y)
                    strand.append(p+r*(off*.71+curl*j)+drift-X*size*t*t*.14)
                path(m,b,strand,np.array(radii)*(.44 if j>0 else .15),
                     'ffd357',LIGHT,7,2,'ec3f0b',.58)
        if k%2==0:
            strand = [p+r*(off+.32*curl) for p,r in zip(pts,radii)]
            path(m,b,strand,np.array(radii)*.126,IVORY,LIGHT,5,1,'ff6506')


def flash(m,b,p,q,hue,seed,size=.005):
    """A streamer that forks twice, with a bright line at the centre."""
    d = unit(q-p)
    u = unit(np.cross(d,X if abs(d[0])<.87 else Z))
    w = np.cross(d,u)
    line = []
    for i,t in enumerate(np.linspace(0,1,21)):
        k = i*4.77+seed
        line.append((1-t)*p+t*q+size*(.17+2.7*sin(3.14*t))*
                    (u*(sin(k*.13)+.29*sin(k*2))+w*(.54*cos(k*.73)+.21*cos(k*4))))
    widths = size*(.04+np.sin(np.linspace(.1,3.01,21)))
    path(m,b,line,widths,hue,LIGHT,6,1,'ffeaae' if hue=='ffb42c' else 'ebfaff')
    for i in (6,13):
        g = line[i]
        side = 1 if i==6 else -1
        fork = [g+size*(d*(13*t+sin(11*t))+side*u*(9*t+.8*sin(7*t))+
                w*sin(18*t)*.76) for t in np.linspace(0,1,10)]
        path(m,b,fork,size*np.linspace(.56,.05,10),hue,LIGHT,5,1)


def swirl(m,b,c,size,seed,kind):
    # A roll of condensed air, storm cloud or sea foam. Its hollow underside
    # follows the same current as the tighter curl on the outside.
    water = kind=='water'
    paint,lit = {'water':('0f9093','85fff0'),'storm':('4b405e','968ba3'),
                 'air':('b7bdc8','fff9ec'),'efreet':('392d3c','804732')}[kind]
    a = seed*1.733
    d = v(cos(a),0,sin(a))
    w = v(-sin(a),0,cos(a))
    # A continuous bank of vapour beneath each curl. Air is drawn out into
    # a long wake, water crests into a bright lip, storm rolls up in clumps.
    # The efreet's coals appear through the breaks in a dark smoke plume.
    cloud = kind in ('storm','efreet')
    n,rows = (32,15) if kind=='storm' else (44,23) if kind=='air' else (36,18)
    if kind=='efreet':
        n,rows = 48,24
    first = len(m.xyz)
    base,high = colour(paint),colour(lit)
    field = 15 if water else 18 if kind=='efreet' else CLOTH
    theta = -tau*np.arange(n)/n
    circle = np.cos(theta)[:,None]*d+np.sin(theta)[:,None]*w
    for k,t in enumerate(np.linspace(-1.41,1.41,rows)):
        local = cos(t)*circle+Y*sin(t)
        x,y,z = local.T
        puff = np.sin(4*x-3*z+seed+2*y)+.73*np.cos(6*y+3*z+2*np.sin(4*x+seed))
        ripple = np.sin(12*y+6*z-2*x+puff*2)
        surf = (.5+.5*ripple)**3
        radius = (.96 if cloud else .79)+(.147 if cloud else .069)*puff+.047*ripple
        bank = local*radius[:,None]
        bank[:,0] -= (.47 if cloud else .83)*(.5+.5*x*x)+.21*y
        if not cloud:
            bank[:,1] = .68*bank[:,1]+.23*np.sin(2.4*x+seed)
        shade = np.clip(.21+.21*y+.14*puff+(.36 if water else .075)*surf,0,1)
        for p,col in zip(c+size*bank,base+(high-base)*shade[:,None]):
            m.point(b,p,col,field)
        if k:
            m.join(first+(k-1)*n,n)
    for sign,ring in ((-1,first),(1,len(m.xyz)-n)):
        cap = m.point(b,np.mean(m.xyz[ring:ring+n],axis=0)+.025*sign*size*Y,
                      high if sign>0 else base,field)
        for i in range(n):
            u,v1 = ring+i,ring+(i+1)%n
            m.tris.append((cap,u,v1) if sign>0 else (cap,v1,u))
    pts = []
    radii = []
    for t in np.linspace(0,1,13):
        angle = 6.4*t-.84
        p = c+size*((.59+.24*t)*cos(angle)*d+(.72-.42*t)*sin(angle)*Y
                    +.26*cos(angle*1.3)*w-1.11*(1-t)**2*X)
        pts.append(p)
        radii.append(size*(.008+.56*sin(t*3.14)**1.11))
    path(m,b,pts,radii,paint,15 if water else CLOTH,10,2,lit,.76)
    path(m,b,[p+r*(.7*d+.6*w) for p,r in zip(pts,radii)],np.array(radii)*.12,
         paint,15 if water else CLOTH,5,1,lit)


def tornado(m,j,kind,broad):
    """The funnel has no straight centreline. The whole outer layer rotates
    from the tail joint up into the spine, including the fine trailing edges."""
    chest,tail = j['Spine_C'],j['Tail_C']
    air = kind in ('air','storm')
    smoke = kind=='efreet'
    hot = kind=='fire'
    width = .188 if broad else .106
    base = {'air':'afb9c4','storm':'413851','efreet':'3c3140','fire':'ec4204'}[kind]
    lit = {'air':'f9f2ed','storm':'8a8493','efreet':'754233','fire':'ffb214'}[kind]
    samples = 84
    slices = 96 if smoke else 68
    first = len(m.xyz)
    for k,t in enumerate(np.linspace(0,1,slices)):
        u = 14.7*t if smoke else 9.2*t
        center = v((.076 if smoke else .034)*sin(u)-.097*(1-t),.018+(.631 if smoke else .747)*t,.054*cos(u*.78)*(1-t))
        radius = .003+width*(t**.8)*(.96+.105*sin(u*1.77))
        for i in range(samples):
            a = -tau*i/samples
            twist = a+u+.15*sin(t*8)
            fold = sin(4*a+sin(7*t))+.26*sin(11*a-4*t)+.18*cos(9*a+10*t)
            r = radius*(1+.168*fold)
            q = center+r*v(cos(twist),.097*cos(4*a),sin(twist))
            m.point(blend(tail,chest,t*t),q,lit if fold>.76 else base,18 if smoke else CLOTH)
            m.colours[-1] *= .91+.18*fold
        if k:
            m.join(first+(k-1)*samples,samples)
    last = first+(slices-1)*samples
    for i in range(1,samples-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])
    for i in range(13):
        line = []
        widths = []
        for k,t in enumerate(np.linspace(0,1,slices)):
            q = m.xyz[first+k*samples+(i*6)%samples]
            line.append(q)
            widths.append(.0005+.024*t*(.83+.24*sin(i*1.4+k*.63)))
        root = len(m.xyz)
        hue = 'ff671d' if smoke and i%2==0 else lit
        finish = LIGHT if hot or (smoke and i%2==0) else CLOTH
        path(m,tail,line,np.array(widths)*(.24 if finish==LIGHT else .68),hue,finish,7,1,
             'ffdd49' if finish==LIGHT else base)
        # Distribute every longitudinal sample onto the same joints as the vortex.
        for idx in range(root,len(m.xyz)):
            t = ((idx-root)//7)/(slices-1)
            m.bones[idx] = (tail,chest,0,0)
            m.weights[idx] = (1-t*t,t*t,0,0)
    if smoke or air:
        for i in range(32 if broad else 17):
            tier = 9+i*(slices-15)//(32 if broad else 17)
            p = m.xyz[first+tier*samples+(i*31)%samples]
            swirl(m,blend(tail,chest,(tier/slices)**2),p,
                  width*tier/slices*(.32+.34*cos(i)**2),i,kind)
    else:
        for i in range(6):
            embers(m,tail,m.xyz[first+(14+i*6)*samples+9*i],.23,3,i)


def breaker(m,j):
    """A low wave replaces the legs. Its lip rolls back over a hollow barrel."""
    tail,chest = j['Tail_C'],j['Spine_C']
    m.loft(tail,'08717a',[(v(.012,.009),.473,.357),(v(-.063,.036),.328,.258),
           (v(-.089,.143),.158,.213),(v(-.104,.263),.125,.159),(v(-.077,.371),.088,.143),
           (v(-.043,.467),.119,.162),(v(-.043,.587),.162,.184)],44,15,smooth=5)
    # Sweep a breaking crest along the back of the advancing wave. The leading
    # edge of the surge is a thin sheet, split into asymmetric fingers of foam.
    def wave(u,t):
        roll = .41+3.46*t+.26*sin(4*u+7*t)
        radius = (.148-.056*t)*(1-.32*u*u)
        dx = .025*sin(7*u+2*t)+.014*cos(16*u-t)
        x = -.071-.069*cos(roll)-radius*sin(roll)+dx
        y = .023+(.12+.082*sin(4*u+1.4)**2)*(1-.41*u*u)*sin(2.26*t)
        y += .064*sin(t*3.1)+.011*t*sin(19*u+4*t)
        z = (.327-.059*t)*u+.022*sin(7*t+3*u)
        return v(x,y,z)
    for i in range(41):
        u = 2*i/40-1
        line = [wave(u,t) for t in np.linspace(0,1,18)]
        widths = [.002+.033*sin(.66+2.42*t)**.86*(1-.37*u*u)
                  for t in np.linspace(0,1,18)]
        path(m,tail,line,widths,'076970',15,10,2,'84d9ce',.87)
        if i%2:
            tip = line[-1]
            spray = [line[-3],tip,tip+v(.029,.011,.007*sin(i)),
                     tip+v(.062,-.017,.014*sin(i)),tip+v(.079,-.048,.02*sin(i))]
            path(m,tail,spray,[.009,.013,.008,.003,.0004],'26afa5',15,7,3,'b5fff8')
            bulb(m,tail,spray[-1]+v(.01,-.023),.004+.005*cos(i)**2,'85d5d4',15,10)
    for i in range(11):
        a = i*tau/11
        line = []
        for t in np.linspace(0,1,32):
            r = .073+.347*t
            angle = a+.86*(1-t)+.19*sin(t*5+i)
            line.append(v(-.067+.04*t,.023+.093*(1-t)**2)+r*v(cos(angle),0,.76*sin(angle)))
        widths = .001+.011*np.sin(np.linspace(.02,3.14,32))
        path(m,tail,line,widths,'0d827d',15,8,1,'93ece6',.55)
    for i in range(19):
        line = []
        rim = []
        width = []
        for t in np.linspace(0,1,33):
            a = tau*i/19+2.7*t+.31*sin(6*t+i)
            outward = v(cos(a),0,sin(a))
            r = .127+.042*cos(5.8*t)+.014*cos(16*t+i)+.022*t
            p = v(-.105+.094*t,.096+.65*t)+r*outward
            w = .00064+(.016+.032*sin(4*i)**2)*sin(3.14*t)**1.11
            line.append(p)
            rim.append(p+.9*w*outward)
            width.append(w)
        path(m,blend(tail,chest,.26),line,width,'056374',15,10,1,'1ce0c7',.63)
        path(m,blend(tail,chest,.26),rim,np.array(width)*.105,'35bcb6',15,6,1,'a2f5e1')


def glacier(m,b,c,r,seed):
    """Fracture planes run the height of each block. Edges bevel into
    the crown, where trapped air turns the transparent blue ice milky."""
    first = len(m.xyz)
    n = 7
    corners = []
    for i in range(n):
        a = -tau*i/n+.16*sin(seed)
        corners.append(v(cos(a),0,sin(a))*(1+.124*cos(5*i+seed)))
    # Follow the same plane from deep blue shadow to the bleached lip.
    # Samples cluster on both sides of the break in the cleavage.
    section = ((-.83,.56),(-.75,.71),(-.67,.76),(-.55,.81),(-.41,.84),
               (-.29,.88),(-.16,.93),(.01,.96),(.211,1.),(.332,1.016),
               (.367,1.01),(.42,.94),(.608,.51),(.68,.33),(.71,.21))
    count = n*6
    deep,blue,white = map(colour,('225884','66bed9','e9ffff'))
    skew = v(.31*cos(seed*7),0,.41*sin(seed*11))
    tilt = v(.17*cos(seed*1.7),0,.16*sin(seed*2.7))
    for k,(h,w) in enumerate(section):
        for i,p in enumerate(corners):
            q = corners[(i+1)%n]
            for u in (0.,.07,.23,.48,.76,.927):
                rim = (1-2*u)**8
                plane = p+u*(q-p)
                crack = .5+.5*cos(17*h+4*sin(4*u+seed)+i)
                frost = crack**5
                cut = plane*(w-.027*rim+.009*frost)+skew*h
                cut[1] = h+tilt@plane+.025*sin(2*i+seed+2*u)+.007*frost
                point = c+r*cut
                point[1] = max(.004+.0009*cos(i+u+k),point[1])
                depth = .56+.28*h+.19*sin(7*i+seed)
                tint = deep+depth*(blue-deep)
                snow = .072*frost+.22*rim+.46*max(0,h+.25)**2
                snow += .205 if k in (9,10) else 0
                m.point(b,point,tint+(white-tint)*snow,15)
        if k:
            m.join(first+(k-1)*count,count)
    # Fan to an interior point so straight sides do not create slivers.
    for sign,ring in ((-1,first),(1,len(m.xyz)-count)):
        center = np.mean(m.xyz[ring:ring+count],axis=0)
        cap = m.point(b,center+.02*r*Y,white if sign>0 else deep,15)
        for i in range(count):
            a,d = ring+i,ring+(i+1)%count
            m.tris.append((cap,a,d) if sign>0 else (cap,d,a))


def rock(m,b,c,r,i,ice):
    """An uneven shelf of earth or a cleaved crystal with a paler upper edge."""
    if ice:
        glacier(m,b,c,r,i)
        return
    start = len(m.xyz)
    n = 16
    base = '412419'
    mid = '75462f' if i%3 else '593220'
    lit = '966745'
    for k,(y,w,paint) in enumerate(((-.75,.41,base),(-.39,.86,base),(-.21,.98,mid),
                                    (-.072,.84,base),(.017,.98,base),(.17,1,mid),
                                    (.37,.91,mid),(.61,.43,lit),(.67,.26,mid))):
        for h in range(n):
            angle = -tau*h/n
            drift = 1+.17*sin(h*5+i)+.075*cos(k*3+h+i)+.058*sin(3*angle+i)
            p = c+r*(v(cos(angle)*w*drift,.79*y+.101*sin(i+h*2)+.052*sin(3*angle+i),
                        sin(angle)*w*drift)+y*v(.35*cos(i*7),0,.41*sin(i*11)))
            p[1] = max(p[1],.005+.001*sin(i*2+k+h))
            m.point(b,p,paint,14)
            m.colours[-1] *= .83+.38*cos(i+angle*3)
        if k:
            m.join(start+n*(k-1),n)
    end = len(m.xyz)-n
    for k in range(1,n-1):
        m.tris.extend([(start,start+k+1,start+k),(end,end+k,end+k+1)])


def outcrop(m,b,c,r,seed,ice):
    if ice:
        for i in range(3):
            a = i*tau/3+seed
            d = v(cos(a),0,sin(a))
            rock(m,b,c+r*.48*d,r*.68,i+seed,True)
            if i==0:
                m.loft(b,'378db2',[(c,.44*r,.36*r),(c+r*(.81*d+.21*Y),.27*r,.3*r,'83e9ee'),
                      (c+r*(1.3*d+.99*Y),.019*r,.018*r,'e9ffff')],6,15,axis=d+Y,across=Y)
    else:
        rock(m,b,c,r,seed,False)
        for i in range(7):
            a = seed+tau*i/7
            t = .19*sin(4*i+seed)
            p = c+r*v(.85*cos(a),t,.84*sin(a))
            rock(m,b,p,r*(.11+.19*cos(i*7+seed)**2),i+seed,False)


def fingers(m,b,c,s,paint,field,r,claw=False,open_hand=False):
    """Metacarpal arch, flexing interphalangeal joints and an opposed thumb."""
    size = r/.061
    forward = X if open_hand else -Y
    spread = s*Z if open_hand else X
    palm = Y if open_hand else -s*Z
    def q(t,u,w):
        return c+size*(forward*t+spread*u+palm*w)
    rows = [(-.054,.031,.024),(-.035,.04,.031),(-.008,.049,.026),
            (.021,.054,.022),(.041,.051,.019),(.052,.044,.014)]
    m.loft(b,paint,[(q(t,0,0),size*w,size*h) for t,w,h in rows],
           22,field,forward,spread,smooth=4)
    for i in range(4):
        u = (.025*i-.038)*(1 if not open_hand else -1)
        bend = (.009 if i!=1 else 0)+(.018 if i==0 else 0)
        length = .111-bend
        curl = .46+.07*i
        line = [q(.026,.95*u,.002),q(.046,u,.002),q(.046+.43*length,1.26*u,-.005),
                q(.046+.78*length,1.43*u,.012),q(.044+.91*length,1.51*u,.032),
                q(.039+.94*length,1.5*u,curl*.079)]
        radii = size*np.array([.013,.014,.0117,.0105,.009,.006])
        path(m,b,line,radii,paint,field,14,5,flat=.87)
        path(m,b,[q(-.04,.5*u,-.02),q(-.014,.66*u,-.025),q(.018,.83*u,-.021),
             line[1]-.011*size*palm],size*np.array([.001,.0035,.0031,.002]),paint,field,8,4)
        for k in (1,2,3):
            bulb(m,b,line[k]-.002*size*palm,radii[k]*.97,paint,field,12)
        if claw:
            p = line[-1]
            path(m,b,[line[-2],p,p+size*(.018*palm-.008*forward),
                 p+size*(.036*palm-.029*forward)],size*np.array([.009,.008,.004,.0005]),
                 '301a14',16,10,5,'b58b63')
        elif open_hand:
            path(m,b,[line[-2]-.008*size*forward,line[-2]+.009*size*forward,
                 line[-1]+.005*size*forward],size*np.array([.003,.007,.004]),'702620',10,10,3,flat=.35)
    sign = -1 if open_hand else 1
    line = [q(-.034,.008*sign,.011),q(-.005,.036*sign,.019),q(.019,.063*sign,.026),
            q(.041,.074*sign,.044),q(.061,.066*sign,.057)]
    path(m,b,line,size*np.array([.023,.022,.015,.013,.008]),paint,field,15,5)
    if claw:
        path(m,b,[line[-2],line[-1],q(.074,.05,.058)],size*np.array([.011,.007,.0006]),
             '311815',16,10,5,'c18c63')


def contours(m,b,p,q,r,kind,paint,lit,finish,lower=False):
    """Model the flexor bulge and the narrow tendons at the wrist or ankle."""
    d = unit(q-p)
    u = unit(np.cross(d,X if abs(d[0])<.9 else Z))
    w = np.cross(d,u)
    living = kind in ('demon','efreet','fire','energy','void')
    electric = kind in ('energy','void')
    sides,steps = (108,13) if electric else (68,10) if living else (24,4)
    first = len(m.xyz)
    m.loft(b,paint,[(p-.016*d,.74*r,.74*r),(p+.09*(q-p),.92*r,.88*r),
           (p+.29*(q-p),r*1.05,r,lit),(p+.52*(q-p),.92*r,.89*r),
           (p+.84*(q-p),.66*r,.61*r),(q,.55*r,.57*r),(q+.022*d,.45*r,.5*r)],
           sides,finish,d,u,smooth=steps)
    if living:
        # A long extensor wraps around the two shorter heads of the flexor.
        # Wind the distal fibres towards the carpal/tarsal insertion. Shape
        # both banks of the sulcus directly in the underlying skin.
        points = np.array(m.xyz[first:])
        t = ((points-p)@d)/np.linalg.norm(q-p)
        out = points-p-t[:,None]*(q-p)
        out /= np.linalg.norm(out,axis=1)[:,None]
        a = np.arctan2(out@w,out@u)
        a += (.79 if lower else -.43)*t+.21*np.sin(4*t)
        mid = np.exp(-((t-(.32 if lower else .43))/.25)**2)
        split = np.exp(-((t-.59)/.32)**2)
        tendon = np.exp(-((t-.83)/.18)**2)
        delta = (.087+.079*np.cos(3*a)+.031*np.sin(5*a))*mid
        delta -= .066*(.5+.5*np.cos(5*a+.95*t))**4*split
        delta += .041*np.cos(7*a-2*t)*tendon
        value = 1+1.31*delta
        if kind=='demon':
            # Dry, overlapping scales around the crook of the demon's limb.
            fold = np.sin(52*t+2.7*np.sin(a*7)+.77*np.cos(4*a-3*t))
            delta += .022*fold
            value += .14*fold
        else:
            # Fire and lightning gather along the strongest tendons.
            pulse = np.cos(4*a-5.2*t+1.08*np.sin(3*a+9*t))
            delta += .029*pulse
            value += .22*pulse+.46*(.5+.5*pulse)**9
        for i,(point,tint) in enumerate(zip(points+r*delta[:,None]*out,value),first):
            m.xyz[i] = point
            m.colours[i] *= tint
        if electric:
            # Branching seams run from the joint to the skin of the limb.
            grid = np.array(m.xyz[first:]).reshape(-1,sides,3)
            for i in range(7):
                points = []
                for k in range(4,len(grid)-3):
                    phase = tau*k/len(grid)
                    col = sides*i/7+14*sin(.48*phase+2*i)+3.6*sin(3*phase+i)
                    col += 1.1*cos(k*1.7+i)
                    j = int(col%sides)
                    points.append(grid[k,j]+.0009*(u*cos(tau*j/sides)+w*sin(tau*j/sides)))
                radius = .00032+.0018*np.sin(np.linspace(.03,3.1,len(points)))**1.5
                path(m,b,points,radius,'90ceff' if kind=='energy' else 'b47ad8',
                     LIGHT,7,1,'3668fe' if kind=='energy' else '4e2763')
    for i in range(5):
        h = i*tau/5
        a = u*cos(h)+w*sin(h)
        path(m,b,[p+.44*r*a,.64*p+.36*q+.83*r*a,.35*p+.65*q+.65*r*a,q+.34*r*a],
             np.array([.19,.25,.16,.07])*r,paint,finish,9,5,lit,.6)
    if kind in ('void','energy','fire'):
        charged = kind=='energy'
        for i in range(3):
            seam = []
            for t in np.linspace(0,1,18):
                a = .44+2.42*i+2.8*t+.082*sin(12*t+i)
                factor = .79+.326*sin(4.05*t)-.083*t
                seam.append(p+t*(q-p)+r*factor*(u*cos(a)+w*sin(a)))
            path(m,b,seam,.004 if not charged else .006,'5893ff' if charged else
                 'ffba17' if kind=='fire' else '774397',LIGHT,7,2)
            if charged and lower:
                flash(m,b,seam[7],seam[-1]+.067*w,'66adff',i,.0029)
    if kind in ('air','water','storm'):
        for i in range(7):
            a = i*tau/7
            f = r*(cos(a)*u+sin(a)*w)
            line = [p+.82*f,.7*p+.3*q+f,.3*p+.7*q+.92*f,q+.73*f,q+.46*f-.037*Y]
            path(m,b,line,r*np.array([.34,.4,.36,.19,.003]),paint,finish,10,5,lit,.64)
            # Draw out individual filaments over the muscular bulge. In water
            # these carry aerated foam, in storm clouds dark banks of vapour.
            for k in range(3):
                trail = []
                for t in np.linspace(0,1,19):
                    angle = a+.18*k+.31*sin(4*t+i)+.084*cos(13*t+k)
                    offset = r*(.98+.26*sin(t*4.15)+.061*sin(i+11*t))
                    trail.append(p+t*(q-p)+offset*(cos(angle)*u+sin(angle)*w))
                widths = .00035+r*(.126 if k==0 else .026)*np.sin(np.linspace(0,3.14,19))
                path(m,b,trail,widths,paint if k==0 else lit,finish,7,1,
                     '9de6d9' if kind=='water' else lit,.71)
            if i%2==0:
                swirl(m,b,line[1],r*.47,i,kind)
    if kind=='fire':
        embers(m,b,p,.174,4)
    if kind in ('ice','earth'):
        for i in range(5 if kind=='earth' else 4):
            t = i/(4 if kind=='earth' else 3)
            outcrop(m,b,p+(q-p)*t,r*(1.21-.25*t),13*i+1,kind=='ice')


def torso(m,chest,r,h,kind,paint,lit,finish):
    """Sternum, costal arch, obliques and pelvis share a single skin."""
    first = len(m.xyz)
    living = kind in ('fire','efreet','void','energy')
    sides,steps = (196,16) if living else (88,8)
    m.loft(chest,paint,[(v(-.024,.421),r*.56,r*.75),(v(-.018,.477),r*.78,r*1.03),
           (v(-.018,.546),r*.82,r*1.12),(v(-.019,.623),r*.72,r*.84),
           (v(-.016,.698),r*.83,r*1.02),(v(-.012,h-.071),r*1.02,r*1.33),
           (v(-.008,h-.013),r*1.05,r*1.52,lit),(v(.008,h+.036),r*.83,r*1.13),
           (v(.018,h+.074),r*.52,r*.64),(v(.028,h+.114),r*.38,r*.39)],sides,finish,smooth=steps)
    if kind in ('water','storm'):
        # Ease the coalescing lower ribs into the wave or storm funnel.
        for point in m.xyz[first:]:
            taper = 1-.34*np.exp(-((point[1]-.488)/.149)**2)
            point[0] *= taper
            point[2] *= taper
    if not living:
        return
    x,y,z = np.array(m.xyz[first:]).T
    z = abs(z)/r
    v0 = (y-h)/r
    def bulge(yc,zc,yr,zr):
        return np.exp(-((v0-yc)/yr)**2-((z-zc)/zr)**2)
    pec = bulge(-.48+.1*z,.6,.44,.55)
    abs0 = sum(bulge(-1.16-.37*i,.24,.207,.22) for i in range(4))
    ribs = sum(bulge(-.97-.23*i+.43*(z-.64),.8-.08*i,.117,.29) for i in range(4))
    oblique = bulge(-1.69,.67,.67,.21)
    groove = np.exp(-(z/.071)**2)*np.exp(-((v0+1)/1.31)**4)
    arch = bulge(-.93+.26*(z-.4)**2,.48,.052,.59)
    front = np.clip(x/(.49*r),0,1)
    clavicle = bulge(-.036+.24*z-.15*z*z,.59,.071,.51)
    fan = bulge(-.49+.26*z,.71,.25,.71)*np.sin(29*v0-6*z)
    navel = bulge(-2.39,0,.063,.078)
    relief = front*(.34*pec+.181*abs0+.117*ribs+.13*oblique-.049*groove-.061*arch)
    relief += front*(.089*clavicle+.015*fan-.062*navel)
    # Trapezius, scapular shelf and paired spinal erectors break the back
    # silhouette, including views from behind the formation.
    spine = bulge(-1.34,.219,1.52,.194)
    scapula = bulge(-.59+.35*z,.81,.45,.45)
    lat = bulge(-1+.96*(z-.71),.91,.37,.45)
    back = np.clip(-x/(.54*r),0,1)
    relief -= back*(.139*spine+.153*scapula+.134*lat-.044*groove)
    for i,(dx,crease) in enumerate(zip(relief,front*(groove+arch)),first):
        m.xyz[i][0] += r*dx
        m.colours[i] *= 1+.55*abs(dx)-.2*crease
    if kind in ('void','energy'):
        # Trace light over the actual ribs so it stays flush on the flanks.
        grid = np.asarray(m.xyz[first:]).reshape(-1,sides,3)
        for s in SIDES:
            for i in range(12):
                branch = []
                for k in range(51):
                    u = k/50
                    row = 80+u*(8.1*i-74)+1.3*sin(16*u+i)
                    col = s*((.31+.22*cos(i*4))*u*sides+2*sin(12*u+i)+.58*cos(k*2))%sides
                    x0,y0 = int(col),int(row)
                    edge = grid[y0:y0+2,x0]*(1-col+x0)+grid[y0:y0+2,(x0+1)%sides]*(col-x0)
                    branch.append(edge[0]+(row-y0)*(edge[1]-edge[0]))
                path(m,chest,branch,.00027+.0029*np.linspace(1.,0.,51)**.82,
                     'aaf0ff' if kind=='energy' else 'edbaff',LIGHT,8,1,
                     '3c77dd' if kind=='energy' else '562567')
    for s in SIDES:
        path(m,chest,[v(r*.86,h-.043,s*r*.068),v(r*.91,h-.024,s*r*.55),
             v(r*.57,h-.001,s*r*1.05),v(.004,h-.009,s*r*1.36)],
             [.003,.009,.012,.003],lit,finish,12,6)
        path(m,chest,[v(.027,h+.057,s*r*.36),v(-.036,h+.038,s*r*.68),
             v(-.043,h+.007,s*r*1.21),v(-.016,h-.038,s*r*1.43)],
             [.019,.031,.042,.022],paint,finish,16,6)


def crest(m,head,c,kind,paint,lit,finish):
    """Long currents follow the skull, folding back to merge with the mantle."""
    r = {'air':.08,'storm':.13,'water':.118}[kind]
    for i in range(23):
        a = i*tau/23
        d = v(0,cos(a),sin(a))
        trail = []
        widths = []
        for t in np.linspace(0,1,24):
            p = c+r*(X*(.84-3.1*t)+d*(.43+.58*sin(3.43*t)))
            p += r*t*v(-.52*sin(3*i)**2,.36*sin(7*t+2*a)-.68,.37*sin(7*t+a))
            trail.append(p)
            widths.append(.0005+r*(.08+.15*sin(i)**2)*sin(3.14*t)**1.17)
        path(m,head,trail,widths,paint,finish,9,2,lit,.68)
        # Interleaved wakes break up the comb-like edge of the primary crest.
        for k in SIDES:
            flow = []
            for t,p,w in zip(np.linspace(0,1,24),trail,widths):
                angle = a+.28*sin(8*t+i)
                flow.append(p+(w+r*(.049+.068*sin(t*11+i)))*v(0,cos(angle),sin(angle))+
                            r*t**2*v(-.39,.31*cos(t*8+k+i),.29*sin(9*t+k)))
            path(m,head,flow,np.array(widths)*(.34 if k>0 else .09),
                 paint,finish,7,2,'bee0d8' if kind=='water' else lit,.65)
        path(m,head,[p+w*d*.73 for p,w in zip(trail,widths)],
             np.array(widths)*.115,lit,finish,6,1,paint)


def crags(m,head,c,ice):
    """Overlapping stone brows, cleaved cheeks, veins and splintered rims."""
    base,light = ('548dad','bde8fc') if ice else ('392318','784934')
    field = 15 if ice else 14
    for s in SIDES:
        def q(x,y,z):
            return c+v(x,y,s*z)
        line = [q(.125,-.014,.003),q(.136,.008,.042),q(.108,.035,.092),
                q(.031,.055,.116),q(-.073,.049,.097)]
        path(m,head,line,[.019,.025,.033,.031,.009],base,field,7,3,light,.61)
        path(m,head,[q(.129,-.058,.01),q(.113,-.054,.05),q(.093,-.035,.093),
             q(.027,-.004,.122),q(-.075,.019,.121)],[.018,.027,.029,.021,.005],
             base,field,8,3,light,.63)
        for k in range(14):
            a = .051+k*.203
            d = v(cos(a),0,s*sin(a))
            t = v(-sin(a),0,s*cos(a))
            for i in range(3):
                p = c+d*(.112-.024*i)+Y*(.013+.033*i+.009*sin(k*7+i))
                r = .024+.021*sin(a*7+i)**2
                if ice:
                    direction = unit(.46*d+1.3*Y-.98*X+.18*t)
                    h = .07+.049*sin(k*7+3*i)**2
                    m.loft(head,base,[(p-.017*Y,r,r*.75),(p+.42*h*direction,r*.76,r*.63,light),
                       (p+h*direction,r*.06,r*.04,'f2fcff')],6,15,direction,t)
                else:
                    rock(m,head,p,r,5*k+i,False)
                    for j in range(3):
                        drift = r*(.71*d+.38*(j-1)*t+.26*Y*sin(k*3+j))
                        rock(m,head,p+drift,r*.28,j+5*k,False)


def elemental_mantle(m,b,c,r,s,kind,paint,lit,finish):
    """Build the shoulder defence from the substance of the elemental."""
    side = s*Z
    if kind in ('ice','earth'):
        ice = kind=='ice'
        # Overlapping strata break over the deltoid. The vertical faces of the
        # shelves are darker than the wind-worn or ice-cleaved edges.
        for layer in range(3):
            start = len(m.xyz)
            n = 72
            for k,(h,radius,dye) in enumerate((
                    (-.25,.78,paint),(-.19,1.08,paint),(-.089,1.12,lit),
                    (.03,.98,paint),(.22,.88,lit),(.41,.44,lit))):
                for i in range(n):
                    a = -tau*i/n
                    d = cos(a)*X+sin(a)*Z
                    drift = .078*sin(5*a+layer)+.059*sin(11*a+.6*k)+.027*cos(23*a)
                    center = c+r*(Y*(.84-.5*layer)+side*.23*layer-X*.24)
                    p = center+r*(d*(radius+drift)+Y*(h-.32*s*sin(a)+drift+.04*cos(9*a)))
                    m.point(b,p,dye,finish)
                    m.colours[-1] *= .86+.17*cos(a*7+layer)+.1*sin(17*a)
                if k:
                    m.join(start+n*(k-1),n)
            end = len(m.xyz)-n
            for i in range(1,n-1):
                m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
            for i in range(15):
                a = i*tau/15+.73*layer
                root = m.xyz[start+n+round(i*n/15)]
                d = unit(v(cos(a),0,-sin(a)))
                if ice:
                    axis = unit(d+v(-.68,1.33+.36*sin(i*7),.38*s))
                    length = r*(.64+.47*sin(3*i+layer)**2)
                    m.loft(b,'398eb3',[(root-r*.18*axis,.32*r,.28*r),
                           (root+.46*length*axis,.26*r,.23*r,'81d1dd'),
                           (root+.76*length*axis,.14*r,.15*r,'bdf5ff'),
                           (root+length*axis,.01*r,.01*r,'f9ffff')],6,15,axis,d)
                else:
                    for k in range(3):
                        p = root+r*(.081*k*d+.12*Y*sin(k*2+i))
                        rock(m,b,p,r*(.31-.093*k),i+layer*7+k,False)
        return
    if kind in ('air','storm','water'):
        # Windward shoulder flows into a bank of cloud rather than a stack of
        # round boulders. Water crests over the same bank in ripples of spray.
        water = kind=='water'
        for i in range(15):
            phase = i*.49
            strip = []
            rim = []
            widths = []
            for t in np.linspace(0,1,25):
                a = .71+2.01*t+.23*sin(6*t+phase)
                direction = cos(phase*.42)*Y+sin(phase*.42)*side
                p = c+r*(1.68*cos(a)*X+sin(a)*1.21*direction)
                p += r*v(-1.04*t*t,-.34*t+.29*sin(7*t+phase),s*.32*t)
                radius = .00045+r*(.14+.15*cos(i)**2)*sin(3.14*t)**.86
                strip.append(p)
                rim.append(p+.84*radius*direction)
                widths.append(radius)
            path(m,b,strip,widths,paint,finish,9,2,lit,.68)
            path(m,b,rim,np.array(widths)*.15,lit,finish,6,1,'b6fbf3' if water else paint)
        return
    if kind in ('energy','void'):
        # Fractured circlets follow the upper arm. Preserve the negative space
        # through each arc and expose a bright edge at the two broken ends.
        for j in range(2):
            axis = unit(v(.22,-1,.48*s))
            u = unit(np.cross(axis,X))
            w = np.cross(axis,u)
            hub = c+r*axis*(.61+1.41*j)
            for i in range(3):
                start = len(m.xyz)
                edges = [[],[]]
                n = 8
                for k in range(25):
                    t = k/24
                    a = i*tau/3+1.58*t+.74*j
                    out = cos(a)*u+sin(a)*w
                    p = hub+r*(1.37-.17*j)*out
                    section = ((-.21,.0),(-.19,.06),(-.16,.038),(.16,.038),
                               (.19,.06),(.21,.0),(.17,-.045),(-.17,-.045))
                    for h,d in reversed(section):
                        q = p+r*(axis*(h+.046*sin(8*t+i))+d*out)
                        m.point(b,q,BRONZE if abs(h)<.17 else GOLD,13)
                    if k:
                        m.join(start+n*(k-1),n)
                    for edge,sign in zip(edges,SIDES):
                        edge.append(p+r*(.061*out+(.19*sign+.046*sin(8*t+i))*axis))
                end = len(m.xyz)-n
                for k in range(1,n-1):
                    m.tris.extend([(start,start+k+1,start+k),(end,end+k,end+k+1)])
                for edge in edges:
                    path(m,b,edge,.0017,EDGE,13,6,1)
                glint = [(p+q)*.5 for p,q in zip(*edges)]
                path(m,b,glint,.0017,'8bcdff' if kind=='energy' else 'c998f3',LIGHT,6,1)
        return
    if kind in ('fire','efreet'):
        # A guard of updrafts streams from the elbow and shoulder into the
        # flame crest. Efreet keeps a bank of cinders behind his bare torso.
        smoke = kind=='efreet'
        for k in range(19):
            a = tau*k/19
            d = cos(a)*X+sin(a)*Z
            trail = []
            for t in np.linspace(0,1,22):
                p = c+r*(d*(.89+.31*sin(4*t+k)) + Y*(-.61+1.79*t))
                p += r*t*v(-.87-.26*sin(11*t+a),.43*cos(7*t+a),.21*sin(k+11*t))
                if smoke:
                    p -= .98*r*X
                trail.append(p)
            widths = .00048+r*(.09+.18*sin(2*k)**2)*np.sin(np.linspace(.1,3.14,22))**1.23
            path(m,b,trail,widths,'463641' if smoke else 'fca512',
                 CLOTH if smoke else LIGHT,8,2,'81412b' if smoke else 'f4430a',.57)
            if not smoke or k%4==0:
                path(m,b,[p+w*d for p,w in zip(trail,widths)],widths*.099,
                     'fff6ac',LIGHT,6,1,'ff5403')


def incarnate(m,j):
    kind = m.name.split('-')[0]
    hot = kind=='fire'
    upgraded = m.name.endswith('elemental')
    giant = kind in ('water','ice','earth')
    spectral = kind in ('void','energy')
    paint,lit,glow,finish = {
        'air':('b3bfca','e1e2ef','fff8ed',CLOTH),'storm':('3a384b','726680','ffe482',CLOTH),
        'water':('046569','158e8d','42ffe2',15),'ice':('73b7d4','c8f2fe','6af8ff',15),
        'earth':('492d21','75492e','ffb326',14),'efreet':('a73c22','c3552d','ff7c15',10),
        'fire':('f44402','ff8c07','fff496',10),'void':('1b1524','2b2037','b293e2',10),
        'energy':('0c1027','182958','a1cdff',10)}[kind]
    chest,head = j['Spine_C'],j['Skull_C']
    c = m.joints[head][2]+.091*Y
    h = .849 if giant and kind!='ice' else .92
    r = .181 if giant or kind=='storm' else .086 if kind=='air' or (hot and not upgraded) else .138
    torso(m,chest,r,h,kind,paint,lit,finish)
    if 'Tail_C' in j:
        if kind=='water':
            breaker(m,j)
        else:
            tornado(m,j,kind,kind in ('storm','efreet'))
    if kind=='earth' and not upgraded:
        mantle = j['Mantle_C']
        m.loft(mantle,paint,[(v(-.009,.008),.476,.437),(v(-.019,.084),.342,.351,lit),
           (v(-.01,.217),.247,.233),(v(-.045,.427),.16,.182),(v(-.036,.579),.157,.191)],
           48,14,smooth=4)
        for k in range(6):
            y = .05+.08*k
            r0 = .301-.033*k
            for i in range(17):
                a = tau*i/17+.31*k
                p = v(r0*cos(a)-.028,y+.031*sin(4*a),r0*sin(a))
                rock(m,mantle,p,.147-.011*k,i*5+k,False)
        for k in range(91):
            a = tau*k/91
            p = v(.449*cos(a),.024,.427*sin(a))
            rock(m,mantle,p,.033+.038*sin(4*k)**2,k,False)
    # The coalescing crest of air, water and smoke flows past the shoulders.
    if kind in ('air','storm','water'):
        for k in range(46 if kind=='storm' else 26):
            a = k*2.39
            y = .572+(h-.505)*k/46 if kind=='storm' else .61+(h-.56)*k/26
            p = v(r*.81*cos(a),y,1.26*r*sin(a))
            swirl(m,chest,p,r*(.32+.31*cos(a*.7)**2),k,kind)
        crest(m,head,c,kind,paint,lit,finish)
    if kind=='efreet':
        face(m,head,c,paint,'64231f',glow)
        path(m,head,[v(.009,.896),c-.087*Y,c-.033*Y],[.079,.054,.047],paint,10,22,6)
    else:
        skull = .131 if giant else .109 if kind=='storm' else .074
        scalp = len(m.xyz)
        m.loft(head,paint,[(c-v(.029,.171),skull*.85,.77*skull),(c-.094*Y,skull*.72,.61*skull),
                   (c+v(.021,-.067),skull*.83,.69*skull),(c+v(.013,-.012),skull*.96,.91*skull),
                   (c+.036*Y,skull,skull,lit),(c+.066*Y,.84*skull,.84*skull),
                   (c+.09*Y,.52*skull,.51*skull),(c+.1*Y,.23*skull,.22*skull)],64,finish,smooth=8)
        # Grow streams directly out of the cranium. Each path is sampled from
        # the skin so the aura tracks the temple and nape without a visible gap.
        if kind not in ('earth','ice'):
            count = 11 if spectral else 19
            for i in range(count):
                flow = []
                for k in range(10,55):
                    a = tau*i/count+.38*sin(.104*k+2*i)+.1*cos(k*.29+i)
                    col = round(64*a/tau)%64
                    p = m.xyz[scalp+64*k+col]
                    flow.append(p+.002*v(cos(a),0,-sin(a)))
                widths = .00034+(.0014 if spectral else .0042)*np.sin(np.linspace(0,3.14,len(flow)))**.84
                path(m,head,flow,widths,lit,finish,7,1,glow if spectral or hot else paint)
        else:
            crags(m,head,c,kind=='ice')
    if hot:
        embers(m,head,c-.014*Y,.276,15)
        embers(m,chest,v(-.04,h-.134),.195,8)
    if kind in ('earth','ice'):
        ice = kind=='ice'
        for i in range(9):
            a = i*tau/9
            p = c+v(.065*cos(a),.047*cos(a*3),.084*sin(a))
            if ice:
                outcrop(m,head,p,.047,i,True)
            else:
                rock(m,head,p,.052,i,False)
        for i in range(21):
            a = 2.4*i
            p = v(-.022+.129*cos(a),.482+(h-.421)*i/21,.162*sin(a))
            if ice:
                outcrop(m,chest,p,.114,i,True)
            else:
                rock(m,chest,p,.116,i,False)
                for k in range(4):
                    rock(m,chest,p+.095*v(cos(a),.72*sin(k),sin(a)),.03,i*5+k,False)
    for s in SIDES:
        side = Z*s
        suffix = '_R' if s>0 else '_L'
        if 'Thigh'+suffix in j:
            thigh,shin = j['Thigh'+suffix],j['Shin'+suffix]
            hip,knee = m.joints[thigh][2],m.joints[shin][2]
            foot = v(-.027+.105*s,.081,s*.186)
            contours(m,thigh,hip,knee,.117 if giant else .089,kind,paint,lit,finish)
            contours(m,shin,knee,foot,.095 if giant else .061,kind,paint,lit,finish,True)
            width = .113 if giant else .052
            m.loft(shin,paint,[(foot+v(.055,-.076),.117,width),
                  (foot+v(.055,-.048),.112,width*.93),(foot+v(.048,-.014),.098,width*.79,lit),
                  (foot+.019*Y,.062,width*.68),(foot+.046*Y,.048,width*.67)],26,finish,smooth=3)
            for i in range(5):
                toe = foot+v(.151-.009*i,-.058,(i-2)*width*.36*s)
                bulb(m,shin,toe,(.038-i*.004,.02,width*.22),lit,finish,12)
            if hot:
                embers(m,shin,foot,.143,5)
            if giant:
                for k in range(5):
                    rock(m,shin,foot+v(.145,0,(k-2)*.049),.082,k,kind=='ice')
        arm = j[('Cast' if 'Cast'+suffix in j else 'UpperArm')+suffix]
        hand = j['Elbow'+suffix]
        a,b = m.joints[arm][2],m.joints[hand][2]
        palm = (v(.259+.038*s,h-.311,s*(r*1.43+.124)) if kind in ('earth','efreet') else
                v(.116+.051*s,h-.386,s*(r*1.43+.154)))
        t = r*(.66 if giant else .52 if spectral or hot else .59)
        bulb(m,arm,a,(1.09*t,1.14*t,1.03*t),lit,finish,24)
        bulb(m,hand,b,(.67*t,.74*t,.68*t),paint,finish,16)
        elemental_mantle(m,arm,a,t,s,kind,paint,lit,finish)
        contours(m,arm,a,b,t,kind,paint,lit,finish)
        contours(m,hand,b,palm,t*.91,kind,paint,lit,finish,True)
        if kind in ('earth','ice'):
            outcrop(m,hand,palm,.107,31,kind=='ice')
            for i in range(4):
                p = palm+v(.074,-.039,(i-1.5)*.047)
                for k,offset in enumerate((v(-.024,.045),v(.008,.002),v(.014,-.044),
                                            v(-.021,-.077))):
                    rock(m,hand,p+offset,.041-.002*k,i*7+k,kind=='ice')
                path(m,hand,[p-.016*X,p+.022*X,p+v(.009,-.058),p+v(-.037,-.079)],
                     [.029,.026,.023,.013],paint,finish,7,3,lit)
                if kind=='earth':
                    for k in range(3):
                        bulb(m,hand,p+v(.008*k,-.078-.025*k,.003*i),.007-.0017*k,paint,14,9)
            thumb = palm+v(.006,-.04,-s*.098)
            for i in range(3):
                rock(m,hand,thumb+v(.034*i,-.023*i,.014*s*i),.053-.004*i,7*i,kind=='ice')
            if kind=='earth':
                # Molten fissures beneath a projecting brow, recessed into the
                # split face rather than two luminous balls stuck to the stone.
                path(m,head,[c+v(.135,-.028,.025*s),c+v(.143,-.022,.044*s),
                     c+v(.132,-.016,.063*s)],[.0007,.0038,.0006],glow,LIGHT,10,5)
        else:
            fingers(m,hand,palm,s,lit,finish,min(.061,t*.69),open_hand=kind=='efreet')
        if spectral or hot or kind=='efreet':
            p = v(r*.76,h-.095,.61*r*s)
            if spectral:
                for i in range(4):
                    target = p+v(.008,.028*i-.049,.124*s)
                    flash(m,chest,v(.179,h-.098),target,glow,i*7,.0019)
                for k in range(3):
                    g = b+side*.086+v(.04,-.062*k)
                    flash(m,hand,g,g+v(.03,.129,.034*s),glow,k,.0027)
                # Curved fragments of the ancient armillary surround the arm,
                # each accompanied by minute slivers of the same broken metal.
                for k in range(3):
                    q = a+v(-.082,.071-.194*k,s*.115)
                    arc = [q+v(.063*sin(t),.056*cos(t),s*.041*sin(t))
                           for t in np.linspace(-.73,.74,12)]
                    path(m,arm,arc,[.001+.009*sin(i*3.14/11) for i in range(12)],
                         'a18d6a',13,8,2,'6d5f48',.6)
                    for i in (0,8):
                        p0 = arc[i]+v(.013,.006,s*.008)
                        m.spike(arm,'8f744c',p0,p0+.012*Y,.005,13,6)
        if kind=='efreet':
            chain = j['Censer'+suffix]
            p = m.joints[chain][2]
            d = unit(palm-b)
            m.loft(hand,BRONZE,[(p+d*offset,radius,radius,tint) for offset,radius,tint in
                   ((-.062,.083,BRONZE),(-.057,.093,GOLD),(-.049,.093,EDGE),(-.045,.085,BRONZE),
                    (-.04,.086,'278fa1'),(.025,.081,'176574'),(.03,.081,BRONZE),
                    (.031,.091,GOLD),(.039,.091,EDGE),(.044,.075,BRONZE))],32,METAL,d,Z)
            across = unit(np.cross(d,Z))
            # Raised cloisonné bands frame the turquoise enamel and sit
            # proud of the chain's articulated eye.
            tangent = np.cross(d,across)
            for k in SIDES:
                line = []
                for theta in np.linspace(0,tau,181):
                    out = cos(theta)*across+sin(theta)*tangent
                    height = .018*k*sin(10*theta)-.007
                    line.append(p+(.084-.084*height)*out+height*d)
                path(m,hand,line,.0028,GOLD,13,7,1)
                hoop(m,hand,p+(.028*k-.007)*d,across,tangent,.085-.002*k,.003,GOLD,13,58)
            for i in range(10):
                out = cos(i*tau/10)*across+sin(i*tau/10)*tangent
                u = np.cross(d,out)
                hub = p+.086*out-.007*d
                bulb(m,hand,hub,.008,EDGE,13,12)
                hoop(m,hand,hub,u,d,.011,.002,BRONZE,13,18)
            hoop(m,chain,p-.082*Y,Y,X,.027,.008,GOLD,13,24)
            for i in range(5):
                hoop(m,chain,p-Y*(.097+.041*i),Y,X if i%2 else Z,.028,.006,BRONZE,13,19)
                if i%2==0:
                    bulb(m,chain,p-Y*(.093+.041*i)-.028*X,.008,GOLD,13,9)
        if kind=='storm':
            flash(m,chest,v(.153,h-.03),a+.117*X,glow,7*s,.006)
            flash(m,arm,a+.117*X,b+.108*X,glow,9*s,.006)
            flash(m,hand,b+.108*X,palm+.059*X,glow,11*s,.005)
        if hot:
            embers(m,hand,palm-.031*Y,.188,7)
        if kind=='water':
            for i in range(9):
                angle = tau*i/9
                p = a+.144*v(cos(angle),.21,sin(angle))
                swirl(m,arm,p,.096,3*i+7,kind)
                bulb(m,hand,palm+v(.014*i,-.18-.062*sin(i*3),.043*s*cos(i)),
                     .006+.009*cos(i)**2,'7fdfde',15,10)
    p = v(1.28*r,h-.077)
    if kind in ('water','storm','ice'):
        # A submerged beacon shines through the current. On the storm form
        # the same centre feeds branching forks that cross the cloud bank.
        p = v(.236 if kind!='ice' else .219,h-.048)
        m.loft(chest,lit,[(p-.175*X,.121,.118,paint),(p-.067*X,.111,.094),
               (p-.013*X,.089,.073),(p,.074,.048,glow)],12,finish,X,Y,smooth=3)
        m.loft(chest,glow,[(p-.081*Y,.003,.003),(p,.036,.053,'e6fffb'),
               (p+.081*Y,.003,.003)],6,LIGHT)
        for s in SIDES:
            path(m,chest,[p-.092*Y,p+v(.004,0,.068*s),p+.092*Y],
                 [.002,.007,.002],glow,LIGHT,7,3)
            if kind=='storm':
                flash(m,chest,p,v(.192,.926,.332*s),glow,37*s,.005)
                flash(m,chest,p,v(.184,.671,.29*s),glow,19*s,.006)
                flash(m,chest,p,v(.191,.541,.123*s),glow,7*s,.004)
            elif kind=='water':
                for i in range(3):
                    path(m,chest,[p-.04*i*Y,p+v(-.028,.016-.025*i,.098*s),
                         p+v(-.083,.062-.029*i,.168*s),p+v(-.167,.067-.041*i,.252*s)],
                         [.006,.007,.003,.001],glow,LIGHT,6,6,'289ba5')
    elif kind not in ('air','efreet'):
        if kind=='earth':
            p = v(.213,h-.077)
            for i in range(15):
                angle = tau*i/15
                d = v(0,cos(angle),sin(angle))
                g = p+(.054+.009*sin(i*3))*d-.028*X
                rock(m,chest,g,.032+.018*sin(i*3)**2,i,False)
            for s in SIDES:
                path(m,chest,[p+.039*Y,p+v(.001,0,s*.029),p-.044*Y],
                     [.002,.007,.002],'b85f24',14,8,4,'643221')
        scalar = .36 if giant else .39
        m.loft(chest,glow,[(p-.123*scalar*Y,.003,.003),
               (p,.046*scalar,.079*scalar),(p+.125*scalar*Y,.003,.003)],8,LIGHT)
    m.vane(chest,v(-.091,.661),v(-.133,.562),.022,-X,lit,paint,TEAM)


def horn(m,b,p,s,h,r,sweep):
    """Grooved swept horn, keels curving back from the socket to an ivory tip."""
    def curve(t):
        return p+v(-sweep*(.84*t+.16*sin(2.7*t)**2),
                   h*(.76*t+.16*sin(5.9*t)+.34*t**4),s*.098*sin(1.95*t))
    # Growth rings crowd together towards the point. Keep the two cutting
    # edges dark and the abraded ridges progressively warmer near the tip.
    start = len(m.xyz)
    samples = np.linspace(0,1,52)
    path(m,b,[curve(t) for t in samples],
         [max(.0003,r*(1-t**1.45)*(1+.084*cos(52*t+26*t*t))) for t in samples],
         '341c1b',16,24,2,'be8a57',.87)
    for k in range(103):
        t = k/102
        for i in range(24):
            idx = start+k*24+i
            a = tau*i/24
            tooth = .13*sin(52*t+26*t*t+.48*sin(3*a))+.16*cos(7*a+.86*t)
            m.colours[idx] *= 1+tooth-.2*sin(a)**8
    for k in range(3):
        a = tau*k/3
        line = []
        for t in np.linspace(.01,.973,26):
            d = unit(curve(t+.001)-curve(t-.001))
            u = unit(np.cross(d,Z))
            line.append(curve(t)+r*(1-t**1.45)*(u*cos(a)+np.cross(d,u)*sin(a)))
        path(m,b,line,np.linspace(.07*r,.0004,len(line)),'543121',16,6,1,'bd9768')


def artillery(m,j):
    large = m.name=='magog'
    chest,head,jaw = j['Spine_C'],j['Skull_C'],j['Jaw_C']
    throw = j['Cast_C' if large else 'Prayer_C']
    paint,lit = ('73211e','a6382b') if large else ('923121','bd5033')
    shade = '501d1b'
    ball = m.joints[j['Grip_C_muzzle']][2]
    # High humped spine flowing into the short neck.
    bulb(m,0,v(-.096,.399),(.144,.105,.139),paint,10,26)
    first = len(m.xyz)
    m.loft(chest,paint,[(v(-.105,.398),.11,.107),(v(-.131,.493),.084,.089),
           (v(-.129,.562),.101,.102),(v(-.118,.652),.125,.137),
           (v(-.064,.75),.18,.167),(v(-.031,.821),.19,.159),
           (v(.027,.897),.159,.119),(v(.082,.941),.094,.079),
           (v(.11,.953),.049,.045)],96,10,smooth=12)
    # The concave abdomen on Gog stretches into the rib basket. Magog has
    # thicker, scarred pectorals between the two weight-bearing shoulders.
    points = np.array(m.xyz[first:])
    x,y,z = points.T
    side = np.abs(z)
    front = np.clip((x-.42*y+.326)/.12,0,1)
    ribs = np.exp(-((y-.637)/.121)**2)*np.sin(127*y-23*side+5*x)
    pec = np.exp(-((y-.735-.24*side)/.057)**2-((side-.072)/.064)**2)
    pinch = np.exp(-(side/.011)**2-((y-.67)/.13)**2)
    spine = np.exp(-((side-.042)/.021)**2-((y-.68)/.23)**2)
    x += front*((.052 if large else .037)*pec-.012*pinch+.009*ribs)
    x -= (1-front)*.017*spine
    z *= 1+.067*ribs+.089*pec
    for i,point in enumerate(points):
        m.xyz[first+i] = point
        m.colours[first+i] *= 1+.22*ribs[i]+.13*pec[i]-.33*pinch[i]
    c = v(.191,.883)
    first = len(m.xyz)
    m.loft(head,paint,[(c+v(.025,-.075),.051,.053),
           (c+v(.024,-.042),.098,.089),(c+v(.018,-.015),.111,.108),
           (c+v(.003,.011),.111,.104),(c+v(-.009,.041),.13,.098),
           (c+v(-.022,.066),.111,.084),(c+v(-.032,.084),.079,.054),
           (c+v(-.037,.091),.023,.024)],96,10,smooth=11)
    points = np.array(m.xyz[first:])-c
    x,y,z = points.T
    side = np.abs(z)
    brow = np.exp(-((y-.037-.27*side)/.014)**2)
    temple = np.exp(-((y-.021)/.027)**2-((x-.045)/.045)**2)
    furrow = np.cos(245*y-66*side+1.6*np.cos(71*x))
    front = np.clip((x-.016)/.07,0,1)
    x += front*(.014*brow+.0032*furrow-.008*np.exp(-((y-.014)/.009)**2))
    z *= 1-.102*temple+.037*furrow
    for i,point in enumerate(points):
        m.xyz[first+i] = c+point
        m.colours[first+i] *= 1+.18*furrow[i]-.19*temple[i]
    bulb(m,head,c+v(.09,-.049),(.075,.049,.081),'2c1015')
    bulb(m,jaw,c+v(.083,-.085),(.084,.033,.081),paint,10,20)
    bulb(m,head,c+v(.102,-.017),(.067,.034,.077),lit,10,22)
    for i,(x,y) in enumerate(((.184,.97),(.12,.95),(.064,.938),(-.003,.923),
                              (-.068,.89),(-.116,.853),(-.173,.812),(-.208,.76),(-.232,.68))):
        p = v(x,y)
        d = v(-.082,.106 if large else .073)
        path(m,head if i<2 else chest,[p-.016*Y,p,p+.57*d+.018*X,p+d],
             [.024,.027,.014,.0005],shade,16,13,5,'cf9a73')
    for s,side in zip(SIDES,('L','R')):
        def q(x,y,z):
            return c+v(x,y,s*z)
        # Recessed eyes tucked between overlapping orbital crests.
        bulb(m,head,q(.103,.016,.06),(.026,.02,.033),'331015')
        bulb(m,head,q(.122,.017,.058),(.012,.008,.021),'ff8721',LIGHT)
        bulb(m,head,q(.133,.017,.058),(.004,.006,.003),'ffda53',LIGHT,10)
        bulb(m,head,q(.137,.017,.058),(.0015,.006,.0017),'381912',10,12)
        for t in SIDES:
            path(m,head,[q(.131,.012,.038),q(.134,.016+t*.007,.055),
                 q(.128,.022+t*.005,.072),q(.113,.029,.081)],
                 [.0017,.004,.004,.001],shade,10,10,5,paint)
        # Horn sheaths diminish into low ridges over the ears and spine.
        for i in range(15):
            h = i/14
            p = q(.049-.211*h,.051-.102*h*h,.089+.041*h+.01*sin(i*7))
            line = [p,p+v(-.028,.012,.011*s),p+v(-.054,.021,.015*s),
                    p+v(-.082-.017*sin(i*2),.044,.021*s)]
            path(m,head if i<6 else chest,line,[.013,.018,.009,.0004],paint,16,10,4,shade)
            fibres(m,head if i<6 else chest,line,.01,i,shade,'b35234')
        path(m,head,[q(.119,.021,.009),q(.115,.037,.055),q(.087,.054,.084),
             q(.026,.07,.111),q(-.04,.082,.122)],[.016,.02,.017,.014,.002],lit,10,14,5,paint)
        path(m,head,[q(.119,-.011,.036),q(.113,-.009,.076),q(.061,.007,.107),
             q(.015,.006,.124)],[.009,.022,.021,.005],paint,10,12,4,lit)
        path(m,head,[q(.043,-.021,.091),q(.017,-.015,.13),q(-.08,.026,.172)],
             [.027,.023,.001],paint,10,10,5,shade,.44)
        bulb(m,head,q(.165,-.013,.018),(.006,.011,.008),'351015')
        # A long nasolabial fold runs into the canine, with a second
        # tendon turning under the cheek and back to the jaw hinge.
        path(m,head,[q(.153,-.016,.025),q(.149,-.005,.044),q(.12,-.009,.066),
             q(.104,-.029,.074),q(.099,-.037,.08)],
             [.003,.009,.012,.008,.001],lit,10,12,6,paint)
        path(m,head,[q(.106,-.025,.066),q(.082,-.036,.084),q(.05,-.03,.099),
             q(.009,-.011,.108),q(-.041,-.027,.081)],
             [.004,.013,.014,.011,.003],paint,10,12,6,shade)
        for i in range(3):
            path(m,head,[q(.128-.006*i,.033+.006*i,.007),
                 q(.114-.007*i,.046+.006*i,.032),q(.082-.01*i,.058+.006*i,.052),
                 q(.037-.008*i,.062+.006*i,.069)],
                 [.001,.004,.006,.001],lit,10,8,6,paint)
        horn(m,head,q(.016,.052,.077),s,.219 if large else .106,
             .042 if large else .031,.234 if large else .16)
        # A scalloped gum line seats each root under the lip.
        for bone,height in ((head,-.033),(jaw,-.081)):
            gum = [q(.081+.084*cos(a),height+.014*sin(a)+.002*sin(30*a),.084*sin(a))
                   for a in np.linspace(0,1.67,48)]
            path(m,bone,gum,.0075,'732423',10,10,1,shade)
            path(m,bone,[p+v(.002,.006 if bone==head else -.006,.003*s) for p in gum],
                 .006,paint,10,10,1,shade)
        # Stagger the lower teeth so the two rows interlock.
        for i in range(8):
            a = .105+i*.211
            d = v(cos(a),0,s*sin(a))
            u = c+v(.081,-.037+.014*sin(a))+.084*d
            l = c+v(.081,-.077+.013*sin(a))+.08*v(cos(a-.09),0,s*sin(a-.09))
            h = .043 if i==4 else .016+.01*sin(2*i+.25*s)**2
            for b,p,k in ((head,u,-1),(jaw,l,1)):
                root = p+.002*d
                reach = h*(1 if k<0 else .8)
                path(m,b,[root-k*.009*Y,root,root+k*reach*.51*Y+.004*d,
                     root+k*reach*Y-.003*d+.002*sin(i+s)*X],
                     [.006,.007,.004,.00032],'9a6840',16,12,4,'f3d9aa')
        path(m,jaw,[q(.087,-.103,.036),q(.122,-.134,.028),q(.133,-.177,.036)],
             [.035,.017,.001],shade,16,10,5,'b48566')
        # Serratus and oblique muscles crossing the ribs.
        for i in range(5):
            p = v(-.038+.026*i,.559+.04*i,s*(.064+.013*i))
            path(m,chest,[p,p+v(-.033,.014,.033*s),p+v(-.099,.044,.04*s),
                 p+v(-.149,.099,.023*s)],[.008,.021,.019,.004],lit,10,12,4,paint,.59)
        thigh,shin = j['Thigh_'+side],j['Shin_'+side]
        hip,knee = m.joints[thigh][2],m.joints[shin][2]
        ankle = v(-.086+s*.146,.101,s*.181)
        hock = .3*knee+.7*ankle-.069*X
        contours(m,thigh,hip,knee,.078,'demon',paint,lit,10)
        bulb(m,shin,knee,(.049,.051,.041),paint)
        contours(m,shin,knee,hock,.047,'demon',paint,lit,10)
        path(m,shin,[hock,ankle,ankle+v(.023,-.05),ankle+v(.092,-.069)],
             [.038,.034,.048,.024],paint,10,20,6)
        for k in (-1,0,1):
            p = ankle+v(.127,-.056,.044*k)
            path(m,shin,[ankle-.03*Y,p-.038*X,p,p+.014*X],[.023,.031,.024,.014],paint,10,12,4,lit)
            path(m,shin,[p,p+v(.024,0,.009*k),p+v(.042,-.011,.016*k),p+v(.053,-.037,.019*k)],
                 [.022,.017,.011,.001],'774533',16,12,4,'e0b389')
        a = v(.012,.758,s*.146)
        elbow = v(.151,.553,s*.241) if large or s<0 else v(-.218,.693,.267)
        hold = large or s>0
        hand = ball+v(-.046,-.074,s*(.11 if large else 0)) if hold else v(.356,.434,-.296)
        arm = throw if hold else j['UpperArm_L']
        bulb(m,arm,a,(.077,.081,.075),paint,10,24)
        contours(m,arm,a,elbow,.067,'demon',paint,lit,10)
        contours(m,arm,elbow,hand,.049,'demon',paint,lit,10)
        bulb(m,arm,hand,(.052,.045,.038),paint)
        for k in range(5):
            if hold:
                # The thumb and fingers curl around opposite sides of the actual
                # projectile, sharing its release joint without moving its pivot.
                radius = .127 if large else .079
                axis = unit(hand-ball)
                across = unit(np.cross(axis,X))
                tangent = np.cross(across,axis)
                delta = (k-1.5)*.37
                finger = (cos(delta)*tangent+sin(delta)*across) if k<4 else -.7*tangent-.71*across
                span = 1.21-.06*abs(k-1.5)
                line = [hand+.017*finger]
                for a in (.28,.61,.90,1.14):
                    ang = a*span
                    line.append(ball+(radius+.011)*(cos(ang)*axis+sin(ang)*finger))
                tip = line[-1]+.028*(cos(ang)*finger-sin(ang)*axis)
            else:
                d = v(cos((k-2)*.32),sin((k-2)*.32),0)
                p = hand+.034*d
                reach = .118-.009*abs(k-2)
                line = [p,p+.21*reach*d,p+.5*reach*d,p+.86*reach*d-.018*Y,
                        p+reach*d-.052*Y]
                tip = line[-1]-v(.017,.041,.013*s)
            path(m,arm,line,[.019,.016,.014,.011,.008],paint,10,14,5,lit)
            # Paired sinews ridge the backs of the fingers where they meet
            # the palm. Bend all five with the thrower's projectile joint.
            outside = unit(hand-ball) if hold else s*Z
            for edge in SIDES:
                across = unit(np.cross(line[2]-line[0],outside))
                tendon = [p+r*(.9*outside+.38*edge*across)
                          for p,r in zip(line,(.018,.016,.014,.011,.008))]
                path(m,arm,tendon,[.001,.0027,.0025,.0016,.0004],
                     shade,10,7,5,lit)
            for i in (1,2,3):
                bulb(m,arm,line[i],.018-.0017*i,paint,10,12)
            path(m,arm,[line[-2],line[-1],.5*(line[-1]+tip)+.004*X,tip],
                 [.011,.009,.006,.0006],shade,16,12,4,'dba57d')
        if large:
            u = unit(hand-elbow)
            w = unit(np.cross(Z,u))
            y = np.cross(u,w)
            path(m,arm,[elbow+t*(hand-elbow) for t in (.32,.48,.67,.794)],
                 [.059,.057,.055,.052],BRONZE,METAL,32,3)
            for t in (.321,.37,.747,.791):
                hoop(m,arm,elbow+t*(hand-elbow),w,y,.064-.014*t,.004,GOLD)
            for t in np.linspace(0,tau,7)[:-1]:
                fleuron(m,arm,.433*elbow+.567*hand+.056*(w*cos(t)+y*sin(t)),
                        y*cos(t)-w*sin(t),u,.036)
            # Fine rolled edges, peened studs and deep umber patina.
            for k in range(10):
                a = tau*k/10
                out = w*cos(a)+y*sin(a)
                for t in (.36,.76):
                    p = elbow+t*(hand-elbow)+(.065-.014*t)*out
                    bulb(m,arm,p,.0047,EDGE,13,8)
            path(m,chest,[v(-.012,.799,s*.151),v(.071,.729,s*.133),v(.119,.683)],
                 [.016,.024,.017],BRONZE,METAL,13,8,GOLD)
        else:
            # Sinewy forearm, with bony hooked guards on the outer edge.
            axis = unit(hand-elbow)
            out = unit(s*Z-axis*(axis@(s*Z)))
            cross = np.cross(axis,out)
            for tooth in range(5):
                p = elbow+.097*tooth*(hand-elbow)+.039*out
                q = p-.071*axis+.026*out+.02*sin(2*tooth)*cross
                path(m,arm,[p+.023*axis,p,.56*p+.44*q,q],
                     [.008,.015,.008,.001],paint,16,9,5,shade)
    if large:
        hoop(m,chest,v(.133,.652),Y,Z,.039,.008,GOLD)
    # A heavily worn leather belt supports the weighted strips. Its wide
    # outline follows the hips, leaving room for the high forward thigh.
    waist = v(-.096,.44)
    m.loft(0,'402820',[(waist+Y*h,x,z,paint) for h,x,z,paint in
           ((-.061,.159,.162,'301c17'),(-.055,.165,.161,'7b4d2e'),
            (-.042,.156,.154,'604331'),(-.014,.14,.139,'493123'),
            (.009,.131,.126,'72432e'),(.016,.123,.114,'342117'))],32,7,smooth=2)
    for k in range(14):
        a = tau*k/14
        out = v(cos(a),0,sin(a))
        p = waist+.151*out-.031*Y
        m.tube(0,BRONZE,p-.006*out,p+.006*out,.009,.006,8,13)
    for k in (0,1):
        p = waist+v(.157,-.038,.052*k-.026)
        hoop(m,0,p,Y,Z,.023,.004,BRONZE,13,16)
    for i in range(3):
        line = [waist+.137*v(cos(t),0,sin(t))+.009*Y*sin(18*t+i*tau/3)
                for t in np.linspace(0,tau,121)]
        path(m,0,line,.009,'70442b',7,7,1)
    for i in range(19):
        t = i*tau/19
        d,w = v(cos(t),0,sin(t)),v(-sin(t),0,cos(t))
        line = [waist+d*(.132+.058*u)+Y*u*(-.192+.07*sin(3*i))+w*.02*sin(i+5*u)
                for u in np.linspace(0,1,9)]
        # With the grain of the hide: convex fluting, a curled return at
        # each side, a split point, and darkened edges cut by hand.
        start = len(m.xyz)
        section = ((-1,0),(-.83,.12),(0,.22),(.83,.12),(1,0),(.72,-.09),(-.72,-.09))
        for k,p in enumerate(line):
            width = (.027+.009*sin(2*i+1)**2)*(1-.91*(k/8)**5)
            direction = unit(w+.37*sin(2*i+k*.41)*d)
            for x,z in section:
                col = '43281e' if z<=0 else '815337' if i%2 else '64402b'
                m.point(0,p+width*(x*direction+z*d)+.021*abs(x)*Y*(k/8)**4,
                        col,TEAM if i in (0,10) else 7)
            if k:
                m.join(start+(k-1)*len(section),len(section))
        last = len(m.xyz)-len(section)
        for k in range(1,len(section)-1):
            m.tris.extend([(start,start+k+1,start+k),(last,last+k,last+k+1)])
        if i%2:
            path(m,0,[p+.009*d for p in line],.0017,'8b6441',7,5,1,'523024')
    r = .127 if large else .079
    bulb(m,throw,ball,r,'ff9816',LIGHT,32)
    # Flames sweep around the cupped palm and lash outwards toward the shot.
    # Limit the highest tongues near the Magog's lower jaw.
    embers(m,throw,ball-.52*r*Y,r*(1.55 if large else 2.45),15)
    for i in range(17):
        line = []
        for t in np.linspace(0,1,16):
            a = 2.4*i+1.6*t+.31*sin(t*7+i)
            d = v(cos(a),0,sin(a))
            q = ball+r*(d*(.82+.26*sin(t*3.14))+(.02+.39*t)*X+(1.45*t-.6)*Y)
            line.append(q+r*t*t*v(.27*sin(2*i),.31*sin(i),.42*sin(i+6*t)))
        widths = .0004+r*(.022+.101*sin(i*7)**2)*np.sin(np.linspace(.03,3.14,16))**1.31
        path(m,throw,line,widths,'ffe8a3',LIGHT,7,1,'ff3b0a',.58)
    for k in range(8):
        line = [ball+r*v(cos(t)*sin(u),-cos(u),sin(t)*sin(u))
                for u in np.linspace(.1,2.95,30) for t in (tau*k/8+u*1.41,)]
        path(m,throw,line,.006,'ffe783',LIGHT,7,2,'fc5006')


def hatchling(m,b,p,d):
    """A small horned imp walking across an abdominal plate."""
    red = '953624'
    z = unit(np.cross(X,d))
    def loc(x,y,k):
        return p+x*X+y*d+k*z
    bulb(m,b,p,(.062,.046,.048),red,10,14)
    head = loc(.049,.04,0)
    bulb(m,b,head,.042,'ac422b',10,16)
    bulb(m,b,loc(.078,.029,0),(.025,.013,.024),'6b2119',10,12)
    for s in SIDES:
        path(m,b,[head+.02*s*z,loc(.031,.091,s*.026),loc(-.004,.112,.033*s)],
             [.015,.012,.001],'602315',16,8,4,'e4aa74')
        bulb(m,b,loc(.085,.045,.016*s),.007,'ffa41a',LIGHT,8)
        for k in (-1,1):
            a = .046*k
            path(m,b,[loc(a,.013,.022*s),loc(a-.011,.029,.052*s),
                 loc(a+.01,-.013,.071*s),loc(a+.039,-.041,.079*s)],
                 [.017,.015,.013,.006],red,10,9,3,'b75333')
    path(m,b,[loc(-.043,0,0),loc(-.098,.023,0),loc(-.12,.071,0),loc(-.099,.089,.015),
         loc(-.087,.071,.015),loc(-.093,.062,.015)],
         [.013,.009,.006,.004,.003,.001],red,10,8,6)


def brood(m,j):
    fel = m.name=='fel-breeder'
    chest,sac,head = j['Spine_C'],j['Tail_C'],j['Skull_C']
    shell = '5f2b1d' if fel else '704229'
    paint = '9a5640' if fel else 'b17f65'
    light = 'c9815a' if fel else 'd39e77'
    belly = 'ae3224' if fel else 'a9685b'
    # Six swollen lobes with recessed sutures. The crests arch up behind the
    # waist while the underside remains close to the floor.
    def surface(t,a):
        h = .018+(.345 if fel else .279)*sin(t*2.83)**.85
        r = h*(1.025-.091*(.5+.5*cos(t*tau*6))**4)
        # Elastic folds gather towards each suture. A second family of veins
        # spreads over the inflated lobe, thinning around the hatchlings.
        fold = sin(87*t+2.7*sin(5*a+11*t)+.64*cos(13*a))
        veins = (.5+.5*cos(21*a+2.61*sin(23*t+4*a)+sin(58*t)))**5
        r *= 1+.016*fold+.012*veins+.009*sin(18*a+6*t)
        p = v(-.793+1.052*t,.048+.92*h+.19*t)
        p += r*v(-.231*sin(a),-sin(a),.94*cos(a))
        return p
    first = len(m.xyz)
    n = 136
    for k,t in enumerate(np.linspace(0,1,253)):
        for i in range(n):
            a = i*tau/n
            p = surface(t,a)
            crease = cos(t*tau*6)
            m.point(sac,p,shell if crease>.93 else belly,14)
            m.colours[-1] *= (.81-.29*sin(a))*(1.07-.24*crease)
            vessel = (.5+.5*cos(21*a+2.61*sin(23*t+4*a)+sin(58*t)))**5
            m.colours[-1] *= 1-.26*vessel+.081*cos(11*a+27*t)
            if fel:
                glow = max(0,-sin(a))*(1-crease)**2
                m.colours[-1] += glow*v(.072,.014,.002)
        if k:
            m.join(first+(k-1)*n,n)
    last = len(m.xyz)-n
    for k in range(1,n-1):
        m.tris.extend([(first,first+k+1,first+k),(last,last+k,last+k+1)])
    for k in range(1,6):
        t = k/6
        line = [surface(t,a) for a in np.linspace(0,tau,71)]
        path(m,sac,line,.009,'704422' if fel else '824036',METAL if fel else 14,9,1)
        # Paired ridges protect the flexible membrane between successive
        # lobes. The Fel variant carries linked bronze collars and eyelets.
        for side in SIDES:
            line = [surface(t+.013*side,a)+.005*v(0,-sin(a),cos(a))
                    for a in np.linspace(0,tau,71)]
            path(m,sac,line,.0045,GOLD if fel else shell,13 if fel else 14,6,1)
        if fel:
            for s in SIDES:
                p = surface(t,0 if s>0 else tau/2)+.016*s*Z
                hoop(m,sac,p,X,Y,.035,.007,GOLD,count=22)
                bulb(m,sac,p+.035*Y,.012,BRONZE,METAL,10)
    m.loft(chest,paint,[(v(.161,.27),.127,.16,shell),(v(.2,.372),.184,.174,shell),
           (v(.224,.493),.168,.155,shell),(v(.234,.596),.13,.131,shell),
           (v(.231,.697),.087,.093),(v(.251,.804),.093,.118),
           (v(.268,.863),.121,.129),(v(.259,.916),.091,.134),
           (v(.267,.951),.055,.061),(v(.298,1.024),.042,.046)],30,10,smooth=4)
    c = v(.326,1.057)
    face(m,head,c,paint,'49231d','ff8626',jaw=j['Jaw_C'])
    bulb(m,head,c+v(-.039,.021),(.075,.075,.069),'3f1e1b',FUR,26)
    for s,side in zip(SIDES,('L','R')):
        def q(x,y,z):
            return c+v(x,y,s*z)
        # Crown tines fan above the temples, the lower horns turning outwards.
        for i in range(3 if fel else 2):
            horn(m,head,q(.036-.031*i,.065-.021*i,.048+.015*i),s,
                 (.257 if fel else .129)-.043*i,.019+.003*i,.163+.04*i)
            path(m,head,[q(.081,.033-.012*i,.018+i*.009),q(.056,.05-i*.011,.055),
                 q(.023-i*.03,.074-.019*i,.062+i*.01)],
                 [.001,.009,.016],'472019',16,9,5,shell)
        path(m,head,[q(-.011,0,.071),q(-.038,.017,.106),q(-.088,.043,.159)],
             [.024,.017,.001],paint,10,10,5,shell,.56)
        for i in range(11):
            a = i*.291
            k = .052*sin(i*7)
            line = [q(-.058-.025*cos(a),.044,.069*sin(a)),q(-.103,-.042,.072*sin(a)),
                    q(-.142+k*.34,-.127,.079*sin(a)+k*.38),
                    q(-.191+k*.72,-.196,.099*sin(a)),q(-.236,-.225+k,.087*sin(a)),
                    q(-.333+k,-.286,.106*sin(a)+.19*k),q(-.422+k,-.309+k,.131*sin(a))]
            fibres(m,head,line,.021,i,'472120' if i%2 else '36201a','803d2f')
            path(m,head,line,[.019,.025,.023,.017,.012,.008,.001],
                 '2b1817' if i%2 else '4d2620',FUR,10,4,'723822',.59)
        # Overlapping chitin around the ribs with polished bevels.
        for i,(x,y,r) in enumerate(((.375,.859,.125),(.371,.811,.12),(.341,.765,.105),
               (.324,.717,.098),(.341,.663,.109),(.367,.605,.131),(.389,.546,.156),
               (.401,.481,.168),(.394,.414,.178),(.367,.354,.17))):
            p = v(x,y)
            line = [p,p+v(-.016,.021,s*r*.56),p+v(-.067,.049,s*r*.92),
                    p+v(-.119,.067,s*r),p+v(-.183,.074,s*r*.82)]
            # Each ridge caps a scalloped thoracic plate. The suture below
            # stays visible between plates, narrowing as the carapace bends.
            first = len(m.xyz)
            n = 40
            for y in range(14):
                t = y/13
                for x in range(n):
                    u = x/(n-1)
                    a = min(3,int(4*u))
                    q = line[a]+(line[a+1]-line[a])*(4*u-a)
                    out = v(cos(1.95*u),0,s*sin(1.95*u))
                    crest = sin(t*3.14)
                    stria = sin(72*u+2.2*sin(4*t+i))
                    lift = .007+.009*crest+.003*sin(5*u+i)+.002*cos(34*u+i)+.0017*stria
                    q += lift*out+v(0,-t*(.049+.008*cos(6*u+i)+.014*(1-u)**5))
                    q += .019*t*(1-u)*X*(1 if i>3 and i<8 else -.44)
                    m.point(chest,q,shell if y in (0,13) else paint,16)
                    m.colours[-1] *= .57+.39*crest+.11*cos(21*u+i)+.13*stria
                    if x and y:
                        k = first+(y-1)*n+x-1
                        faces = [(k,k+1,k+n),(k+1,k+n+1,k+n)]
                        m.tris.extend(faces if s>0 else [f[::-1] for f in faces])
            path(m,chest,line,[.009,.014,.013,.012,.004],shell,16,14,5,paint,.67)
            path(m,chest,[u+v(.012,-.009,s*.006) for u in line],
                 [.004,.007,.006,.004,.001],light,16,8,5,shell)
            if fel and i%2==0:
                path(m,chest,[u+v(.006,-.022,s*.007) for u in line],
                     [.001,.004,.003,.002,.001],'f4561a',LIGHT,7,3)
        path(m,chest,[v(.321,.931,.1*s),v(.356,.906,.06*s),v(.382,.863)],
             [.006,.007,.002],shell,TEAM,10,6)
        upper,hand = j['UpperArm_'+side],j['Elbow_'+side]
        a,b = m.joints[upper][2],m.joints[hand][2]
        wrist = b+v(.182,-.101,.051*s)
        bulb(m,upper,a,(.046,.047,.044),paint,10,18)
        contours(m,upper,a,b,.039,'demon',paint,light,10)
        contours(m,hand,b,wrist,.031,'demon',paint,light,10)
        fingers(m,hand,wrist,s,shell,16,.041,True)
        # Shell epaulettes follow the deltoid and crook of the elbow.
        for joint,p,q,r in ((upper,a,b,.052),(hand,b,wrist,.037)):
            axis = unit(q-p)
            for k in range(7):
                angle = tau*k/7
                u = unit(np.cross(axis,X))
                out = u*cos(angle)+np.cross(axis,u)*sin(angle)
                line = [p+r*(.4*out-.57*axis),p+r*out,
                        p+.27*(q-p)+.96*r*out,p+.46*(q-p)+.69*r*out]
                path(m,joint,line,[.006,.013,.011,.0007],shell,16,9,5,light,.59)
        # Each pair has its own diagonal stride. The centre pair alternates
        # left and right labels on the inherited rig.
        for i in range(3):
            suffix = ('L' if s*(1 if i!=1 else -1)<0 else 'R')+'_'+str(i)
            joint,shin = j['Haunch_'+suffix],j['Hock_'+suffix]
            a,b = m.joints[joint][2],m.joints[shin][2]
            d = v(.418-.32*i,.107,s*.398)
            tip = d+v(.086-.056*i,-.096,.044*s)
            path(m,joint,[a,.57*a+.43*b+.026*Y,b],
                 [.05,.046,.032],shell,16,18,6,paint)
            bulb(m,shin,b,.042,shell,16,16)
            # Joined carapace plates taper towards the spurred insect feet.
            axis = unit(d-b)
            out = unit(s*Z-axis*(axis@(s*Z)))
            for k in range(5):
                t = .027+.113*k
                point = b+t*(d-b)
                size = .047-.0041*k
                m.loft(shin,shell,[(point+axis*h,size*r,size*r,col) for h,r,col in
                       ((-.022,.88,shell),(-.006,1.04,shell),(.004,1.1,light),
                        (.022,1.,paint),(.05,.71,shell))],14,16,axis,out)
                path(m,shin,[point+.7*size*out,point+size*out,
                     point+1.52*size*out-.019*axis],
                     [.009,.012,.0006],shell,16,8,4,light)
            path(m,shin,[b,.71*b+.29*d,.33*b+.67*d,d,tip],
                 [.041,.043,.019,.023,.008],paint,16,18,6,shell)
            for k in SIDES:
                off = unit(np.cross(d-b,Z))*k
                path(m,shin,[b+.028*off,.71*b+.29*d+.04*off,.33*b+.67*d+.017*off,d+.018*off],
                     [.008,.011,.007,.002],light,16,8,5,shell)
                path(m,shin,[tip+.021*Y,tip+.018*k*X,tip+v(.041*k,-.007,s*.019)],
                     [.011,.008,.001],shell,16,8,4,'cb975f')
            for k in range(5):
                p = b+k*.15*(d-b)+.02*Z*s
                path(m,shin,[p,p+v(-.009,.017,.02*s),p+v(-.023,.041,.039*s)],
                     [.016,.011,.0006],shell,16,8,4,light)
        for k in range(1,5):
            t = (k+.5)/6
            a = -.34 if s>0 else tau/2+.34
            if fel:
                p = surface(t,a)-.009*s*Z
                bulb(m,sac,p,(.043,.056,.019),'d04a1b',14,16)
                bulb(m,sac,p+.015*s*Z,(.022,.025,.01),'ff701a',LIGHT,16)
            for i in range(4):
                line = [surface(t+.045*cos(5*u+i),a+s*(.73*u-.72+.29*i))
                        for u in np.linspace(0,1,17)]
                path(m,sac,line,[.001+.005*sin(u*tau/32) for u in range(17)],
                     'bd5939' if fel else '8e473a',14,6,1)
            if k in ((3,4) if fel else (1,3)):
                hatchling(m,sac,surface(t,a),unit(.82*s*Z+.38*Y))
    if not fel:
        hatchling(m,sac,surface(.58,-tau/4)+.023*Y,Y)
