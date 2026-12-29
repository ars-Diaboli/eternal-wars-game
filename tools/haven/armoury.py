"""Close combat equipment for Haven. All distances and sockets are in bind space."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY, LIGHT,
                  LINEN, MAIL, METAL, PALE, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, blend, unit, v)

TIMBER, LEATHER, FLESH = 6, 7, 10
IRON, RUSSET, TARNISH = '585864', '84482c', '8b633d'


def radial(d, normal):
    """Project a preferred direction into the local section of a limb."""
    return unit(normal-d*np.dot(normal, d))


def sweep(m, bone, points, across, finish, n=10):
    """Turn sections at each knuckle, keeping the width axis in the finger plane."""
    first = len(m.xyz)
    for k, (p, width, depth, colour) in enumerate(points):
        tangent = unit(points[min(k+1, len(points)-1)][0] - points[max(k-1, 0)][0])
        a = radial(tangent, across)
        b = np.cross(tangent, a)
        for i in range(n):
            angle = i*tau/n
            m.point(bone, p+width*cos(angle)*a+depth*sin(angle)*b, colour, finish)
        if k:
            m.join(first+(k-1)*n, n)
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (end, end+i, end+i+1)])


def pin(m, bone, p, normal, radius, colour):
    m.loft(bone, colour, [(p-.42*radius*normal, radius, radius),
                          (p+.29*radius*normal, radius, radius),
                          (p+.7*radius*normal, .56*radius, .56*radius)],
           10, METAL, normal, Y if abs(normal[1]) < .9 else X)


def fingertip(m, bone, end, axis, across, normal, width, tint):
    """Curved nail plate inset into the end pad with a pale free margin."""
    m.loft(bone, tint, [(end+axis*x*width+normal*h*width, w*width, d*width, paint)
                        for x,h,w,d,paint in [
                            (-1.88,.75,.19,.04,'ad684e'), (-1.71,.76,.53,.083,tint),
                            (-1.33,.79,.64,.105,tint), (-.68,.74,.62,.094,'e5b595'),
                            (-.47,.685,.57,.082,'f0ceaa'), (-.34,.625,.36,.065,'efd3b2')]],
           10, FLESH, axis, across)


def digit(m, wrist, joints, width, cross, exposed, palette, finish):
    """A finger has a broad knuckle, compressed flexor creases and a soft pad."""
    skin, shadow, bright = palette
    root, middle, last, end = joints
    directions = [unit(b-a) for a,b in zip(joints,joints[1:])]
    # Positions on each phalanx. Colour changes at the joint stay subtle on
    # skin but darken in the gaps between gauntlet lames.
    sections = [
        (0,-.34,1.05,1.16,skin), (0,-.11,1.06,1.18,skin),
        (0,.03,1.1,1.16,bright), (0,.23,1.04,1.07,skin),
        (0,.67,.91,.96,skin), (0,.86,.97,1.04,skin),
        (0,1,1.01,1.07,bright), (1,.15,.96,.96,skin),
        (1,.24,.89,.93,shadow), (1,.35,.87,.91,skin),
        (1,.78,.85,.86,skin), (1,.97,.9,.91,bright),
        (2,.14,.86,.86,skin), (2,.23,.82,.8,shadow),
        (2,.42,.84,.83,skin), (2,.66,.84,.82,skin),
        (2,.83,.76,.72,skin), (2,.94,.58,.54,bright),
        (2,1,.28,.22,skin)]
    start = len(m.xyz)
    n = 14
    path = [(joints[i]+t*(joints[i+1]-joints[i]),w*width,h*width,paint)
            for i,t,w,h,paint in sections]
    sweep(m,wrist,path,cross,finish,n)
    # A fold forms only on the palm face. Flatten the nail bed locally.
    sign = -1 if np.dot(np.cross(directions[0],cross),exposed)<0 else 1
    normals = [sign*unit(np.cross(direction,cross)) for direction in directions]
    for i, p in enumerate(m.xyz[start:]):
        row = i//n
        center = path[row][0]
        outward = normals[sections[row][0]]
        facing = np.dot(outward,p-center)/width
        if row in (8,13):
            m.colours[start+i] *= 1+.43*max(0,facing)
            p += outward*width*.15*max(0,-facing)
        if row>=14 and facing>.58:
            p -= .27*width*(facing-.58)*outward
    if finish == FLESH:
        fingertip(m,wrist,end,directions[2],cross,normals[2],width,'d89d80')


def open_hand(m, wrist, p, side, palette):
    # The cleric offers the palm upwards. The spirit's unused arm hangs relaxed.
    relaxed = m.name == 'radiant-spirit'
    tint, shade, bright = palette
    d = unit(v(.72,.29,.69*side)) if m.name == 'seraph' else unit(v(1,.23))
    if relaxed:
        d = unit(v(.17,-1,.176))
    up = radial(d,-Z if relaxed else Y)
    span = -side*np.cross(d,up)
    # The hollow of the palm is bounded by the heel and two fleshy pads.
    first = len(m.xyz)
    n = 32
    m.loft(wrist,tint,[(p+x*d+y*up+z*span,w,h,paint)
                       for x,y,z,w,h,paint in [
                           (-.055,0,0,.020,.019,shade),(-.043,0,0,.023,.018,tint),
                           (-.031,.001,0,.028,.018,tint),(-.016,0,0,.034,.017,tint),
                           (-.002,-.001,0,.036,.015,tint),(.018,0,.001,.036,.013,bright),
                           (.025,.001,.001,.033,.011,tint),(.031,.002,0,.027,.008,shade)]],
           n,FLESH,d,span,smooth=3)
    for i, q in enumerate(m.xyz[first:]):
        lateral = np.dot(q-p,span)/.036
        long = np.dot(q-p,d)
        raised = max(0,1-((long+.009)/.043)**2)
        q += up*(.011*lateral**2-.003)*raised
        m.colours[first+i] *= 1-.22*raised*max(0,1-3*lateral**2)
    m.loft(wrist,tint,[(p+x*d+y*up+z*span,w,h) for x,y,z,w,h in [
        (-.045,0,-.008,.011,.01),(-.024,.007,-.016,.016,.014),
        (-.011,.010,-.021,.015,.013),(.005,.011,-.023,.013,.012),
        (.014,.01,-.023,.009,.006)]],16,FLESH,d,span,smooth=3)
    for i,length in enumerate((.058,.064,.059,.046)):
        across = i-1.42
        base = p+d*(.023-.001*i*i)+span*across*.015+up*(.002*across**2)
        spread = (.044 if relaxed else .119)*across
        curl = (.28 if relaxed else .027)+.076*i
        f = unit(d+spread*span)
        middle = base+length*.45*unit(f+(.05+.35*curl)*up)
        last = middle+length*.31*unit(f+(.17+1.3*curl)*up)
        end = last+length*.24*unit(f+(.26+2.7*curl)*up)
        digit(m,wrist,(base,middle,last,end),(.0078,.0078,.0073,.0066)[i],
              span,-up,palette,FLESH)
        # Tendons rise from the metacarpals into the four knuckles.
        m.loft(wrist,tint,[(p-.033*d+across*.009*span-.014*up,.001,.002),
                           (p-.009*d+across*.013*span-.015*up,.003,.003,bright),
                           (base-.004*d-.009*up,.004,.002,tint)],10,FLESH,d,span,smooth=3)
    # The thumb is rotated to oppose the index rather than lying in its plane.
    tip = p+.041*d-.054*span+.033*up
    if relaxed:
        tip += .008*span+.015*up
    digit(m,wrist,(p-.022*d-.019*span+.003*up,p-.039*span+.013*up,
                   p+.018*d-.05*span+.024*up,tip),.0118,up,-span,palette,FLESH)


def scale_plate(m,wrist,a,b,across,normal,width,trim):
    """Rolled steel finger lame with a recessed leather overlap."""
    tangent = unit(b-a)
    outer = radial(tangent,normal)
    m.loft(wrist,STEEL,[(a+(b-a)*t+h*width*outer,w*width,r*width,col)
                         for t,h,w,r,col in [
                             (-.16,.65,.76,.26,IRON),(-.10,.75,.99,.43,trim),
                             (.05,.81,1.,.51,PALE),(.34,.8,1,.43,STEEL),
                             (.78,.75,.95,.39,STEEL),(.88,.77,.94,.35,trim),
                             (.96,.66,.89,.26,IRON)]],12,METAL,tangent,across)


def hand(m, wrist, p, side, grip, plated, palm, forearm):
    glove = m.name == 'marksman'
    angel = m.name in ('radiant-spirit','seraph')
    # Articulated steel sits over a dark leather glove.
    finish = LEATHER if glove or plated else FLESH
    palette = (('493c36','241f20','694e3a') if plated else
               ('69442f','482b20','966344') if glove else
               ('da9a71','aa6748','efb992') if angel else
               ('c18a65','865138','d89b74') if m.name in ('pikeman','zealot','footman') else
               ('cd9068','985b41','e5aa80'))
    if palm or (side > 0 and m.name == 'radiant-spirit'):
        open_hand(m,wrist,p,side,palette)
        return
    if m.name == 'seraph':
        grip = v(.6*grip[0],grip[1],-.8*grip[0])
    shield = side < 0 and m.name in ('footman','crusader')
    pull = m.name == 'archer' and side > 0
    trigger = glove and side > 0
    if shield:
        grip = radial(unit(v(1,.035,-.122)),Y)
    if pull:
        p = p-.029*Z
    # Roll the wrist around the actual shaft to face the incoming forearm,
    # leaving a little pronation so the knuckles clear the wrist defence.
    field = np.cross(grip,radial(grip,side*Z))*side
    front = unit(.33*field+.67*radial(grip,forearm))
    if glove:
        front = field
    out = side*np.cross(front,grip)
    skin, shadow, bright = palette
    trim = GOLD if m.name in ('paladin','sacred-warrior','guardian') else 'ac8761'
    # Shaft radius varies from the monk's tiny relic to a leather-wrapped bow.
    radius = (.006 if pull else .011 if m.name == 'monk' else .023 if glove else
              .021 if m.name == 'archer' else .018 if angel or plated else .016)
    if glove:
        p = p-.015*grip
    heel = p-.044*forearm
    # A transverse arch winds diagonally through the palm. The ulnar border
    # curls toward the shaft while the radial border meets the thumb web.
    start = len(m.xyz)
    n = 28
    m.loft(wrist,skin,[(p+x*front+(radius+z)*out+h*grip,w,r,col)
                       for x,z,h,w,r,col in [
                           (-.047,-.005,-.004,.020,.013,shadow),
                           (-.039,.003,-.003,.024,.016,skin),
                           (-.026,.011,-.002,.031,.017,skin),
                           (-.012,.015,0,.035,.016,skin),
                           (.003,.016,.001,.036,.014,bright),
                           (.011,.014,0,.035,.012,skin),
                           (.016,.012,0,.029,.009,shadow)]],n,finish,front,grip,smooth=3)
    for i,q in enumerate(m.xyz[start:]):
        across = np.dot(q-p,grip)/.036
        along = (i//n)/18
        q += out*(.002-.006*across**2)*along
        q += front*(.005*across-.003*across**2)*along
        m.colours[start+i] *= .97-.12*abs(across)
        if finish == FLESH:
            # Roll the back of the hand into the knuckles instead of
            # ending the palm in a straight transverse lip.
            knuckle = sum(np.exp(-((across-h)/.19)**2) for h in (.69,.22,-.24,-.67))
            crown = max(0.,np.dot(q-p,out)-radius)
            q -= out*crown*(.15+.18*along**3-.12*knuckle*along)
            q -= front*along**3*(.007+.005*across**2-.003*knuckle)
            m.colours[start+i] *= 1-.08*along+.095*knuckle*along
    # The wrist is canted, especially on two-handed weapons. Fill the transition
    # into the forearm without changing either grip's bone or rest transform.
    mid = p-.022*front+(radius+.008)*out
    m.loft(wrist,skin,[(heel-.008*forearm,.021,.019,shadow),
                        (.63*heel+.37*mid,.025,.02,skin),(mid,.027,.014,skin)],
           18,finish,unit(mid-heel),grip,smooth=3)
    if plated:
        for i in range(3):
            x = -.039+.016*i
            a = p+x*front+(.032+.005*i)*out
            b = p+(x+.024)*front+(.043+.001*i)*out
            axis = unit(b-a)
            first = len(m.xyz)
            m.loft(wrist,STEEL,[(a+t*(b-a),(.027+.004*i)*w,.009*r,tone)
                                 for t,w,r,tone in [
                                     (-.1,.92,.72,IRON),(.04,1,1,STEEL),(.69,1.10,1.25,STEEL),
                                     (.76,1.11,1.32,trim),(.88,1.10,1.2,PALE),(1,1,.6,IRON)]],
                   22,METAL,axis,grip)
            for q in m.xyz[first:]:
                edge = np.dot(q-p,grip)/(.027+.004*i)
                q -= .009*edge**2*out
            for s in SIDES:
                pin(m,wrist,.32*a+.68*b+s*(.019+.002*i)*grip+.004*out,out,.0027,trim)
    for i in range(4):
        height = (.025,.008,-.0085,-.024)[i]
        width = (.0092,.0093,.0086,.0077)[i]
        lateral = out*(radius+.015-.0012*i)
        root = p+height*grip+lateral+(.013-.002*i*i)*front
        middle = p+(height-.0004*i)*grip+(.020-.0017*i)*out+(radius+.009-.001*i)*front
        last = p+height*grip-.004*out+(radius+.010-.0008*i)*front
        end = p+(height+.001*i)*grip-(radius+.005-.001*i)*out+(.010+.002*i)*front
        if trigger and not i:
            middle += .022*front-.017*grip
            last += .029*front-.019*grip
            end += .034*front-.022*grip
        elif pull:
            # Three fingers on the string with the little finger folded away.
            last -= .008*front
            end -= .013*front
            if i == 3:
                end += .010*out-.005*front
                last += .011*out-.003*front
        digit(m,wrist,(root,middle,last,end),width,grip,out+front,palette,finish)
        if plated:
            scale_plate(m,wrist,root,middle,grip,front+out,width,trim)
            scale_plate(m,wrist,middle,last,grip,front,width,trim)
            scale_plate(m,wrist,last,end,grip,front-out,width*.91,trim)
            pin(m,wrist,root+.010*out+.003*front,out,.0031,BRONZE)
        else:
            # Follow the back of the hand to the extensor knuckle.
            tendon = p+.66*height*grip+(radius+.015)*out-.028*front
            m.loft(wrist,skin,[(tendon,.0018,.001),(.5*(tendon+root)+.009*out,.003,.002,bright),
                               (root+.006*out,.004,.002,skin)],
                   10,finish,front,grip,smooth=3)
    # Thumb opposition. The base is fleshy and thick. The terminal pad rests
    # over the index finger beside the shaft, leaving the nail toward the viewer.
    a = p-.027*front+.013*grip+(radius+.007)*out
    b = p-(radius+.010)*front+.030*grip+.001*out
    c = p-.008*front+.037*grip-(radius+.009)*out
    end = p+.018*front+.024*grip-(radius+.014)*out
    if m.name == 'footman' and side > 0:
        # Show the thumb cocked against the guard under the downward-pointing blade.
        b += .007*grip+.005*out
        c += .010*grip+.004*out
        end += .006*grip+.003*front
    m.loft(wrist,skin,[(a-.009*out,.017,.013,shadow),((a+b)*.5,.018,.016,skin),
                        (b,.014,.013,skin)],14,finish,unit(b-a),grip,smooth=3)
    digit(m,wrist,(a,b,c,end),.0113,grip,-front,palette,finish)
    if plated:
        scale_plate(m,wrist,a,b,grip,-front,.013,trim)
        scale_plate(m,wrist,b,c,grip,-front-out,.012,trim)
        scale_plate(m,wrist,c,end,grip,-out,.011,trim)


def links(m, start, n, rows, axis, bone):
    """Space alternating courses by sleeve length, independent of loft spacing.

    A flattened wire has a rounded high point and two shoulders. Its buried
    underside needs no fourth facet. Keep all eight turns around the opening.
    """
    from skin import colour
    sections = np.asarray(m.xyz[start:start+n*(int(rows[-1])+2)]).reshape(-1,n,3)
    levels = sections.mean(axis=1)@axis
    span = np.interp([rows[0],rows[-1]],np.arange(len(levels)),levels)
    courses = np.interp(np.linspace(*span,len(rows)),levels,np.arange(len(levels)))
    wire = [colour('726d67'),colour('948b7f')]
    angles = np.arange(8)*tau/8
    c, s = np.cos(angles)[:,None], np.sin(angles)[:,None]
    for k, row in enumerate(courses):
        i = int(row)
        t = row-i
        a, b = sections[i:i+2]
        rim = a+t*(b-a)
        centre = rim.mean(axis=0)
        radius = np.linalg.norm(rim-centre, axis=1).mean()
        count = round(tau*radius/.014)
        pitch = (span[1]-span[0])/(len(rows)-1)
        long = np.clip(.62*pitch,.0068,.0091)
        for j in range(count):
            step = (j+.5*(k%2))*n/count
            u = int(step)
            p = rim[u]+(step-u)*(rim[(u+1)%n]-rim[u])
            out = unit(p-centre)
            normal = unit(out+(.37 if k%2 else -.37)*axis)
            along = radial(normal,axis)
            tangent = np.cross(normal,along)
            path = p+.0014*out+long*c*along+.00685*s*tangent
            width = .00163*(c*along+s*tangent)
            first = len(m.xyz)
            tint = wire[k%2]*(.92+.11*sin(j*14.3+k*3.4))
            for h in range(8):
                q = path[h]-.00072*normal
                m.point(bone,q+width[h],tint*.76,METAL)
                m.point(bone,path[h]+.00178*normal,tint*1.12,METAL)
                m.point(bone,q-width[h],tint*.65,METAL)
                a, b = first+3*h, first+3*((h+1)%8)
                for r in range(3):
                    r1 = (r+1)%3
                    m.tris.extend(((a+r,b+r,a+r1),(b+r,b+r1,a+r1)))


def bound_cuff(m, join, elbow, palm, side, cloth):
    """Rolled linen over the padding at the sleeve opening, tied with leather."""
    d = unit(palm-elbow)
    out = radial(d,side*Z)
    u = np.cross(d,out)
    start = len(m.xyz)
    rows = [(.795,.033,BOOT),(.804,.035,BELT),(.817,.034,BELT),
            (.831,.034,BOOT),(.848,.033,cloth),(.862,.034,LINEN),(.877,.029,BOOT)]
    m.loft(join,BOOT,[(elbow+t*(palm-elbow),r,r*.97,tone) for t,r,tone in rows],
           28,LEATHER,d,out)
    for i,p in enumerate(m.xyz[start:]):
        p += d*(.003*sin(5*tau*i/28)+.0015*cos(3*tau*i/28))
    c = elbow+.821*(palm-elbow)+.033*out
    for sign in SIDES:
        sweep(m,join,[(c-.011*d-.011*u*sign,.0019,.0019,BELT),
                      (c+.004*out,.0022,.0023,RUSSET),
                      (c+.009*d+.014*u*sign-.003*out,.0016,.0015,BELT)],out,LEATHER,7)


def vestment(m, upper, fore, wrist, hinge, join, root, elbow, palm, side, cloth):
    priest = m.name == 'priest'
    hem = GOLD if priest else 'ab7244'
    lining = '405d77' if priest else '4c2b1d'
    axis = unit(palm-elbow)
    limb = unit(elbow-root)
    fall = unit(axis-Y*axis[1])
    cuff = palm-.055*axis-(.151 if side < 0 else .109)*Y
    start = len(m.xyz)
    # Tension runs from shoulder to crook. Bias compression wrinkles toward
    # the inside of the elbow, leaving the long outside pleats uninterrupted.
    inner = radial(limb,axis)
    sections = [(-.043,.046,.054),(-.019,.068,.071),(.007,.079,.081),
                (.036,.085,.082),(.069,.084,.085),(.096,.079,.084)]
    length = np.linalg.norm(root-elbow)
    sections.extend((.096+t*(length-.096),.079+.009*sin(3*t),.084-.009*t)
                    for t in np.linspace(.075,1,14))
    m.loft(upper,cloth,[(root+h*limb,w,r,cloth,hinge if i>=18 else upper)
                        for i,(h,w,r) in enumerate(sections)],40,CLOTH,limb,Z)
    for i,p in enumerate(m.xyz[start:]):
        row,col = divmod(i,40)
        t = row/19
        a = tau*col/40
        q = p-root-sections[row][0]*limb
        press = max(0,np.dot(q,inner)/.087)
        gathers = sin(29*t+3.1*cos(a)+.9*sin(4*a))
        ridge = .083*cos(6*a-1.6*t)+.042*sin(9*a+3*t)+(.039+.096*press)*gathers*t
        p += q*ridge-.021*t*t*Y
        m.colours[start+i] *= .93+1.24*ridge-.09*press*t
    start = len(m.xyz)
    n = 72
    rings = [(elbow-.05*fall, .058, .079, cloth, hinge),
             (elbow-.041*fall-.039*Y, .076, .131, cloth, hinge),
             (elbow-.082*Y, .086, .172, cloth, hinge),
             (.73*elbow+.27*palm-.108*Y, .09, .187, cloth, hinge),
             (.54*elbow+.46*palm-.113*Y, .097, .191, cloth, fore),
             (cuff-.042*axis, .1, .216, cloth, join),
             (cuff-.038*axis, .101, .217, hem, join),
             (cuff-.032*axis, .102, .219, lining, join),
             (cuff-.009*axis, .102, .219, lining if priest else cloth, join),
             (cuff-.007*axis, .101, .219, hem, join),
             (cuff, .099, .218, hem, join),
             (cuff+.003*axis, .088, .211, lining, join),
             (cuff-.044*axis, .071, .183, lining, join),
             (cuff-.095*axis, .049, .106, BOOT, fore)]
    # Interpolate just the cloth between the shoulder and trim. Gather it into
    # sweeping folds near the elbow and release it at the hanging cuff.
    trim_start = 5
    folds = []
    for r in range(trim_start):
        a, b = rings[r:r+2]
        for i in range(4):
            t = i*.25
            p, w, h = ((1-t)*a[k]+t*b[k] for k in range(3))
            folds.append((p, w, h, cloth, a[4] if t < .5 else b[4]))
    rings = folds+rings[trim_start:]
    first = len(folds)
    m.loft(fore, cloth, rings, n, CLOTH, fall, np.cross(Y, fall))
    for i, p in enumerate(m.xyz[start:]):
        row, col = divmod(i, n)
        a = tau*col/n
        below = max(0, palm[1]-.086-p[1])
        t = min(first, row)/first
        wave = sin(6*a-1.86*t)+.53*cos(9*a+1.68*t)
        tension = sin(26*t+cos(3*a)*2)*sin(tau*.5*t)
        crease = max(0,cos(5*a+2.35*t))**6
        p += (p-rings[row][0])*(.064*wave+.084*tension-.071*crease)
        p[0] -= below*.42
        p[1] += .027*sin(3*a+.37)*min(1, below*6)
        p += fall*(.007*sin(4*a+.18)*t*t-.024*crease*t)
        m.colours[start+i] *= .86+.16*wave+.13*tension-.21*crease
    # Sew a continuous rolled edge onto the deformed cuff. Sampling the
    # actual hem also carries the edge around the underside of the sleeve.
    for row in (first+1,first+5):
        piping = []
        for i in range(n+1):
            point = m.xyz[start+row*n+i%n]
            out = unit(point-rings[row][0])
            piping.append((point+.001*out,.0029,.0031,
                           (GOLD if i%2 else EDGE) if priest else ('987045' if i%2 else 'b38959')))
        sweep(m,join,piping,fall,METAL if priest else CLOTH,6)
    if priest:
        for i in range(0, n, 2):
            a = m.xyz[start+(first+2)*n+i]
            b = m.xyz[start+(first+3)*n+(i+2)%n]
            mid = m.xyz[start+(first+2)*n+(i+1)%n]
            high = m.xyz[start+(first+3)*n+(i+1)%n]
            normal = unit(mid-rings[first+2][0])
            m.vane(join,a+.001*normal,high+.002*normal,.0026,normal,GOLD,EDGE,METAL,.34)
            m.vane(join,mid+.001*normal,b+.002*normal,.0026,normal,GOLD,EDGE,METAL,.34)
            pin(m,join,.5*(mid+high)+.002*normal,normal,.0029,GOLD)
    else:
        for i in range(n):
            p = m.xyz[start+(first+5)*n+i]
            d = unit(p-rings[first+5][0])
            m.vane(join, p-.005*axis, p+.004*d+.011*axis*(.93+.49*cos(i*13.47)),
                   .0036, d, '9f6836', 'a47147', CLOTH, .29)
    m.tube(join, SKIN, palm-.136*axis, palm, .034, .022, 10, FLESH, tip=wrist)


def harness(m, upper, hinge, fore, join, root, elbow, palm, side, metal, deep):
    """Nested shoulder lames, couter, tapering vambrace and flared wrist defence."""
    limb, d = unit(elbow-root), unit(palm-elbow)
    out = radial(limb, side*Z)
    front = np.cross(limb, out)
    if front[0] < 0:
        front = -front
    knight = m.name in ('paladin','sacred-warrior')
    angel = m.name in ('radiant-spirit','seraph')
    hub = root+(.021 if knight else .015)*out
    trim = 'be9967' if m.name == 'paladin' else 'cc9343' if not deep else GOLD
    layers = 4 if knight or m.name == 'guardian' else 3 if deep or m.name == 'inquisitor' else 2
    n = 36
    # A shallow, forged dome with turned lips. The dark returns under the
    # rolled edges separate each overlapping lame, even in a bright pose.
    rings = [(-.091,.011,metal),(-.088,.032,metal),(-.077,.056,metal),
             (-.06,.075,metal),(-.039,.089,metal),(-.015,.099,metal),
             (.009,.104,metal),(.019,.106,metal),(.021,.107,trim),
             (.024,.108,EDGE),(.027,.107,trim),(.028,.1,BRONZE),(.024,.094,DARK)]
    borders = [9]
    for k in range(layers-1):
        y = .028+.039*k
        r = .099-.009*k
        borders.append(len(rings)+4)
        rings.extend([(y,r-.006,IRON),(y+.013,r-.004,metal),
                      (y+.029,r-.001,metal),(y+.033,r,trim),
                      (y+.036,r+.001,EDGE),(y+.038,r,trim),
                      (y+.039,r-.009,IRON),(y+.035,r-.013,DARK)])
    start_cap = start = len(m.xyz)
    m.loft(upper, metal, [(hub+limb*y, r, r*1.09, tone) for y, r, tone in rings],
           n, METAL, limb, out)
    tangent = np.cross(limb,out)
    for i, p in enumerate(m.xyz[start:]):
        a = tau*(i%n)/n
        h,r,_ = rings[i//n]
        reach = np.clip((h+.091)/.113,0,1)
        outer = max(0,cos(a))
        inward = max(0,-cos(a))
        # Sweep the inner edge up to clear the armpit. Carry a central
        # ridge over the deltoid and flare the corners toward the chest.
        fall = .024*outer-.063*inward-.014*outer**5
        fall += (.018 if angel else .009)*cos(3*a)*outer
        p += limb*reach*(fall+.013*sin(a)*side)
        p += front*(.011*reach*abs(sin(a))**4)
        p += out*(.009*outer**10*reach+.003*reach*cos(4*a))
        if knight or angel:
            p += (p-hub-h*limb)*(.12*outer+.045)
        if angel:
            p += limb*reach*.008*cos(6*a)
    # Secure the lames along a single line of pivots on each side.
    for k,row in enumerate(borders):
        for j in (-7,7):
            point = m.xyz[start+(row-2)*n+j%n]
            normal = unit(out*cos(tau*j/n)+tangent*sin(tau*j/n))
            pin(m,upper,point,normal,.0059 if k==0 else .0044,trim)
        if k==0:
            for j in (-4,0,4):
                point = m.xyz[start+(row-2)*n+j%n]
                pin(m,upper,point,unit(point-hub),.0035,BRONZE)
    if deep or m.name in ('crusader', 'seraph', 'radiant-spirit'):
        point = m.xyz[start+6*n+round(n*.22*np.dot(front,tangent))%n]
        normal = unit(point-hub-.018*limb)
        m.sun(upper,point+.003*normal,normal,.033,rays=9)
        ring(m,upper,point+.004*normal,normal,.024,.0021,trim,limb,n=22,sides=5)
    if deep:
        for k in range(-2, 3):
            path = []
            for row in range(1,8):
                a = m.xyz[start+row*n+(2*k)%n]
                normal = unit(a-hub)
                path.append((a+.001*normal,.0024+.001*sin(row*.57),
                             .0017,trim if k==0 or angel else metal))
            sweep(m,upper,path,tangent,METAL,6)
        if m.name != 'seraph':
            m.loft(upper, metal, [(root+t*(elbow-root), r, r*1.04, colour)
                                  for t, r, colour in [(.29, .062, DARK), (.33, .069, trim),
                                                       (.41, .067, metal), (.57, .068, metal),
                                                       (.592, .07, trim), (.606, .067, DARK),
                                                       (.63, .064, metal), (.74, .065, metal),
                                                       (.765, .066, trim), (.79, .062, IRON)]],
                   24, METAL, limb, out)
    # A dark strap cinches the lower biceps behind the elbow cup.
    if not angel:
        m.loft(upper,BOOT,[(root+t*(elbow-root),r,1.04*r,tone) for t,r,tone in [
               (.706,.056,BOOT),(.716,.059,BELT),(.73,.06,RUSSET),
               (.782,.058,BELT),(.794,.056,BOOT)]],24,LEATHER,limb,out)
    m.loft(hinge, metal, [(elbow-.064*limb, .049, .051, DARK),
                          (elbow-.047*limb, .06, .062, trim),
                          (elbow-.041*limb, .059, .061),
                          (elbow+.008*limb, .062, .061),
                          (elbow+.031*limb, .056, .054),
                          (elbow+.051*limb, .035, .033, trim)], n, METAL, limb, out)
    wing = elbow+.058*out
    m.loft(hinge, metal, [(wing+limb*h, r, w, tone) for h, r, w, tone in [
        (-.076, .006, .004, trim), (-.059, .023,.007, trim),
        (-.045, .044, .01, trim), (-.041, .047, .012, EDGE),
        (-.038, .048, .012, metal), (-.019,.051,.016,metal),(.004, .052, .017, metal),
        (.024,.049,.015,metal),(.032, .046, .01, trim), (.063, .004, .002, trim)]],
           18, METAL, limb, front)
    pin(m, hinge, wing+.016*out, out, .014, trim)
    ring(m, hinge, wing+.016*out, out, .016, .0022, BRONZE, limb)
    start = len(m.xyz)
    m.loft(fore, metal, [(elbow+t*(palm-elbow), r, r*.94, colour, joint)
                         for t, r, colour, joint in (
                             (.13,.051,DARK,hinge),(.204,.057,metal,fore),
                             (.222,.057,trim,fore),(.233,.058,EDGE,fore),
                             (.246,.057,trim,fore),(.259,.055,metal,fore),
                             (.35,.055,metal,fore),(.47,.051,metal,fore),
                             (.61,.043,metal,fore),(.69,.04,metal,join),
                             (.701,.042,trim,join),(.715,.042,EDGE,join),
                             (.727,.041,trim,join),(.731,.037,DARK,join),
                             (.76,.036,metal,join),(.821,.037,metal,join),
                             (.869,.04,metal,join),(.892,.042,trim,join),
                             (.905,.043,EDGE,join),(.91,.037,IRON,join))],
           n, METAL, d, side*Z)
    for i, p in enumerate(m.xyz[start:]):
        t, col = divmod(i, n)
        angle = tau*col/n
        q = p-elbow
        offset = q-d*np.dot(q,d)
        ridge = max(0,cos(angle))**14
        p += offset*(.084*ridge+.022*cos(3*angle))
        if t < 7:
            p += d*(.013*sin(angle)-.011*ridge)
        elif t >= 15:
            p += d*(.009*cos(angle))
    for j in (-5,5):
        point = m.xyz[start+6*n+j%n]
        pin(m,fore,point,radial(d,point-elbow),.0042,trim)
    if deep:
        for k in (-1, 0, 1):
            a = m.xyz[start+5*n+(k*3)%n]
            b = m.xyz[start+9*n+(k*3)%n]
            m.vane(fore, a, b, .008, out, trim, metal, METAL, .4)
        if m.name != 'paladin':
            for s in SIDES:
                # Raised scrolls mirror one another along the top of the vambrace.
                for j in range(3):
                    angle = .62*j+.34
                    w = radial(d, side*Z)
                    t = np.cross(d, w)
                    scroll = []
                    for i in range(18):
                        u = i/17
                        a = s*(angle+(.28-.19*u)*cos(tau*1.35*u))
                        x = .42+.073*u+(.136-.077*u)*sin(tau*1.35*u)
                        r = .056-.036*(x-.3)
                        p = elbow+x*(palm-elbow)+r*(w*cos(a)+t*sin(a))
                        scroll.append((p,.0018,.0016,trim))
                    sweep(m,fore,scroll,radial(d,side*Z),METAL,5)
    if m.name in ('sacred-warrior', 'radiant-spirit', 'seraph'):
        # Acanthus leaves follow the actual outer curve of the cap and lower lames.
        for row in borders:
            for j in range(0,n,3):
                a = tau*j/n
                if cos(a) < -.5:
                    continue
                direction = cos(a)*out+sin(a)*tangent
                a = m.xyz[start_cap+(row-3)*n+j]
                b = m.xyz[start_cap+row*n+j]
                m.vane(upper,a+.002*direction,b+.001*direction,.0058,
                       direction,trim,EDGE,METAL,.33)


def sleeve(m, root, side, upper, elbow, fore, palm, wrist, grip, metal, cloth, plate, monk,
           open_palm, follow):
    """Seat the shoulder and elbow inside the silhouette; preserve both grip sockets."""
    angel = m.name in ('radiant-spirit', 'seraph')
    spirit = m.name == 'radiant-spirit'
    lean = spirit or m.name == 'archer'
    # Move the visual mass toward the chest. The rest bones stay fixed and the
    # forearm ends exactly on the weapon. Each fitting includes all of its trim.
    root = root-(.027 if spirit else .016 if lean else .011)*side*Z
    elbow = elbow-(.018 if spirit else .009 if plate or lean else .006)*side*Z
    first = len(m.xyz)
    if monk:
        hinge = blend(fore, wrist, .27) if follow else fore
        join = blend(fore, wrist, .76)
        vestment(m, upper, fore, wrist, hinge, join, root, elbow, palm, side, cloth)
        # Reduce the horizontal fullness without shortening the hanging cuffs.
        p = np.asarray(m.xyz[first:])
        axis = unit(palm-elbow)
        across = unit(np.cross(Y,axis))
        p -= (.16*((p-palm)@across))[:,None]*across
        m.xyz[first:] = list(p)
    else:
        fitted_arm(m, root, side, upper, elbow, fore, palm, wrist, metal, cloth, plate, follow)
        # Fit mail, every link, lames and the vambrace to the same arm. Shoulders
        # have a long cap, the forearm tapers more rapidly along the inside edge.
        p = np.asarray(m.xyz[first:])
        above = np.array([b[0] == upper for b in m.bones[first:]])
        for mask, a, b in ((above,root,elbow),(~above,elbow,palm)):
            u = b-a
            q = p[mask]-a
            t = q@u/np.dot(u,u)
            radial_offset = q-t[:,None]*u
            if a is root:
                shoulder = .65 if spirit else .78 if plate or lean else .85
                k = np.interp(t, [0,.38,.63,.94], [shoulder,shoulder+.02,
                               .73 if spirit else .88, .75 if spirit else .84])
            else:
                wrist_fit = .80 if spirit else .91 if plate else .94
                k = np.interp(t, [0,.25,.65,.82,1.], [.66 if spirit else .79,
                               .73 if spirit else .87,.75 if spirit else .83,wrist_fit,1.])
            p[mask] -= (1-k)[:,None]*radial_offset
        m.xyz[first:] = list(p)
    start = len(m.xyz)
    hand(m, wrist, palm, side, grip, plate and not angel, open_palm, unit(palm-elbow))
    # The palm stays closed around the shaft; scale about the point of contact.
    k = .82 if spirit else .9 if angel or monk or lean else .95
    m.xyz[start:] = list(palm+k*(np.asarray(m.xyz[start:])-palm))


def fitted_arm(m, root, side, upper, elbow, fore, palm, wrist, metal, cloth, plate, follow):
    hinge = blend(fore, wrist, .27) if follow else fore
    join = blend(fore, wrist, .76)
    angel = m.name in ('radiant-spirit', 'seraph')
    deep = angel or m.name in ('paladin', 'sacred-warrior')
    zeal = m.name == 'zealot'
    bare = zeal or m.name == 'seraph'
    limb, d = unit(elbow-root), unit(palm-elbow)
    tint = SKIN if bare else '45434a'
    start = len(m.xyz)
    n = 28
    scale = 1.02 if bare else 1
    # Deltoid, triceps and inner elbow occupy different planes of the arm.
    m.loft(upper, tint, [(root+t*(elbow-root)+.005*sin(4*t)*X, w*scale, r*scale,
                          tint, hinge if t >= 1 else upper)
                         for t, w, r in [(-.17, .029, .028), (-.05, .058, .059),
                                         (.13, .061, .067), (.31, .057, .059),
                                         (.46, .049, .055), (.64, .051, .059),
                                         (.77, .049, .053), (.93, .042, .043),
                                         (1, .04, .04), (1.11, .03, .031)]],
           n, FLESH if bare else MAIL, limb, Z)
    for i, p in enumerate(m.xyz[start:]):
        row, k = divmod(i, n)
        a = tau*k/n
        if bare:
            # Biceps faces the bend. Triceps runs lower along the back of the arm.
            inner = radial(limb,d)
            angle = np.dot(p-root,inner)/.06
            biceps = max(0,angle)**2*max(0,1-((row-4.9)/2.2)**2)
            triceps = max(0,-angle)**2*max(0,1-((row-5.3)/2.6)**2)
            p += inner*(.011*biceps-.006*triceps)
            m.colours[start+i] *= .95+.065*cos(a*3+row*.53)+.09*biceps
        else:
            p += limb*(.004*sin(a*3+row))
            m.finish[start+i] = (MAIL, np.dot(p-root, radial(limb, X)), np.dot(p-root, limb))
    if not bare and not deep:
        first = 4.38 if plate else 3.92 if m.name == 'marksman' else 1.27
        links(m, start, n, np.arange(first, 7.87, .42), limb, upper)
    if zeal:
        # Sample the actual deltoid rings so scars stay flush with the muscle.
        for i in range(2):
            previous = None
            for j in range(13):
                row = 1.72+1.79*i+.052*j
                at = start+int(row)*n+((j-6+(n//2 if side < 0 else 0))%n)
                p = m.xyz[at]+(row%1)*(m.xyz[at+n]-m.xyz[at])
                if previous is not None:
                    m.tube(upper,'ac6951',previous,p,.0016,.0016,7,FLESH)
                previous = p
    if m.name == 'marksman':
        first = len(m.xyz)
        m.loft(upper, cloth, [(root-.049*limb,.038,.034),(root-.02*limb,.071,.075),
                              (root+.012*limb,.076,.078),(root+.053*limb,.081,.082),
                              (root+.055*limb,.082,.083,LINEN),(root+.06*limb,.081,.082,BLUE),
                              (root+.078*limb,.082,.084,BLUE),(root+.081*limb,.083,.086,LINEN),
                              (root+.084*limb,.076,.079,BOOT)], 36,CLOTH,limb,Z,smooth=3)
        for i,p in enumerate(m.xyz[first:]):
            a = tau*(i%36)/36
            t = (i//36)/24
            q = p-root
            wave = .043*sin(6*a+2*t)+.028*cos(9*a-t)
            p += wave*(q-limb*np.dot(q,limb))+.019*t*side*cos(a)*limb
            m.colours[first+i] *= .96+2.7*wave
    start = len(m.xyz)
    radius = .89 if plate else 1
    m.loft(fore, tint, [(elbow+t*(palm-elbow), radius*w, radius*r, tint, bone)
                         for t, w, r, bone in [(-.09, .033, .033, hinge), (.08, .045, .044, hinge),
                                               (.20, .051, .053, fore), (.33, .05, .049, fore),
                                               (.45, .046, .044, fore), (.59, .04, .038, fore),
                                               (.7, .036, .034, join), (.79, .033, .03, join),
                                               (.9, .029, .028, join), (1, .023, .022, wrist)]],
           n, FLESH if bare else MAIL, d, Z)
    if not bare:
        across = radial(d, Z if abs(d[2]) < .86 else X)
        for i in range(start, len(m.xyz)):
            q = m.xyz[i]-elbow
            m.finish[i] = (MAIL, np.dot(q, across), np.dot(q, d))
        if not plate:
            short = m.name == 'marksman' or (m.name == 'archer' and side < 0)
            links(m, start, n, np.arange(1.07, 3 if short else 7.27, .46), d, fore)
    if plate:
        harness(m, upper, hinge, fore, join, root, elbow, palm, side, metal, deep)
    elif zeal:
        # Bias the wrappings diagonally across the wrist, with a tucked loose end.
        for i in range(9):
            t = .284+i*.07
            p = elbow+t*(palm-elbow)
            r = .072-.04*t
            axis = unit(d+.085*side*Z+.073*cos(1.7*i)*Y)
            first = len(m.xyz)
            m.loft(blend(fore,wrist,t),LINEN,[(p-.017*axis,r,r,'855936'),
                   (p-.013*axis,r+.002,r+.002,'b39269'),
                   (p-.011*axis,r+.003,r+.003,IVORY),
                   (p-.009*axis,r+.003,r+.003),
                   (p+.004*axis,r,r),(p+.013*axis,r,r,'8e704d')],32,CLOTH,axis,Z)
            for j,q in enumerate(m.xyz[first:]):
                a = tau*(j%32)/32
                wave = .024*cos(5*a+.6*i)+.01*cos(11*a+i)
                q += (q-p)*wave+.0027*sin(4*a+i)*d
                m.colours[first+j] *= .92+wave*3
        out = radial(d,side*Z)
        w = np.cross(d,out)
        for sign in SIDES:
            a = elbow+.61*(palm-elbow)+.046*out
            b = a+.013*d+sign*.026*w-.005*out
            sweep(m,join,[(a-.026*d,.006,.003,LINEN),(a+.007*out,.01,.004,IVORY),
                          (b,.009,.003,LINEN),(b-.028*d-.005*out,.005,.002,'b18e5d')],
                  out,CLOTH,8)
    elif m.name == 'marksman' or (m.name == 'archer' and side < 0):
        out = radial(d,side*Z)
        w = np.cross(d,out)
        m.loft(fore,BELT,[(elbow+t*(palm-elbow),r,r,tint,bone)
                          for t,r,tint,bone in [(.317,.055,BOOT,fore),(.33,.057,RUSSET,fore),
                         (.357,.056,BELT,fore),(.48,.05,BELT,fore),(.67,.043,'704127',fore),
                         (.805,.038,BELT,join),(.82,.039,RUSSET,join),(.83,.036,BOOT,join)]],
               24,LEATHER,d,out)
        for i,t in enumerate((.42,.73)):
            p = elbow+t*(palm-elbow)
            r = .055-.012*i
            bone = join if i else fore
            m.loft(bone,BOOT,[(p+h*d,r+b,r+b,tone) for h,b,tone in [
                (-.014,.001,BELT),(-.012,.003,RUSSET),(-.009,.003,BOOT),
                (.009,.001,BOOT),(.012,.002,RUSSET),(.014,-.002,BOOT)]],24,LEATHER,d,out)
            c = p+(r+.003)*out
            for sign in SIDES:
                m.tube(bone,BRONZE,c+sign*.013*d-.015*w,c+sign*.013*d+.015*w,.0025,n=7,finish=METAL)
                m.tube(bone,BRONZE,c+sign*.015*w-.013*d,c+sign*.015*w+.013*d,.0025,n=7,finish=METAL)
            m.tube(bone,BRONZE,c+.002*out-.015*w,c+.002*out+.004*w,.002,n=7,finish=METAL)
            pin(m,bone,p+(r-.003)*out-.023*w,out,.0037,BRONZE)
    elif not plate:
        bound_cuff(m,join,elbow,palm,side,cloth)


def ring(m, bone, p, normal, width, radius, metal=GOLD, across=Y, n=20, sides=6, stretch=1):
    """Oval forged links, raised borders and the pierced head of the crozier."""
    normal = unit(normal)
    u = radial(normal, across)
    w = np.cross(normal, u)
    start = len(m.xyz)
    for i in range(n):
        x, y = cos(tau*i/n), sin(tau*i/n)
        c = p+width*(stretch*x*u+y*w)
        d = unit(x*u+y*stretch*w)
        for j in range(sides):
            m.point(bone, c+radius*(d*cos(tau*j/sides)+normal*sin(tau*j/sides)), metal, METAL)
    for i in range(n):
        a = start+i*sides
        b = start+(i+1)%n*sides
        for j in range(sides):
            k = (j+1)%sides
            m.tris.extend([(a+j, b+j, a+k), (b+j, b+k, a+k)])


def turned(m, bone, centre, axis, rings, segments=20, finish=METAL):
    across = Z if abs(axis[2]) < .88 else X
    m.loft(bone, rings[0][2], [(centre+axis*h, r, r, metal) for h, r, metal in rings],
           segments, finish, axis, across)


def rosette(m, bone, p, normal, radius, bright=False, rays=8):
    u = radial(normal, Y if abs(normal[1]) < .88 else X)
    across = np.cross(normal, u)
    ring(m, bone, p, normal, radius*.46, radius*.059, BRONZE, u)
    for i in range(rays):
        d = cos(tau*i/rays)*u+sin(tau*i/rays)*across
        m.vane(bone, p+.26*radius*d, p+radius*d*(1 if i%2 == 0 else .79),
               radius*.136, normal, GOLD, EDGE, METAL, .21)
    turned(m, bone, p, normal, [(-.08*radius, .34*radius, BRONZE),
                                (.04*radius, .38*radius, GOLD),
                                (.13*radius, .26*radius, EDGE),
                                (.17*radius, .1*radius, IVORY)], 14, LIGHT if bright else METAL)


def relief(m, bone, path, normal, width, colour, highlight, finish=METAL):
    """Raised chase with two narrow ground bevels and a shaded return beneath."""
    start = len(m.xyz)
    for i, (p, r) in enumerate(zip(path,width)):
        tangent = unit(path[min(i+1,len(path)-1)]-path[max(0,i-1)])
        edge = unit(np.cross(normal,tangent))
        face = np.cross(tangent,edge)
        for x,y,tint in ((-1,0,colour),(-.32,-.28,colour),(.32,-.28,colour),
                         (1,0,colour),(.16,.41,highlight),(-.15,.42,highlight)):
            m.point(bone,p+r*(x*edge+y*face),tint,finish)
        if i:
            m.join(start+6*(i-1),6)
    last = len(m.xyz)-6
    for i in range(1,5):
        m.tris.extend([(start,start+i+1,start+i),(last,last+i,last+i+1)])


def binding(m, bone, a, b, radius, turns, paint, rim, finish=LEATHER):
    """Single continuous wrap. Darken under each turn of the leather strip."""
    axis = unit(b-a)
    u = radial(axis,Z if abs(axis[2]) < .92 else X)
    w = np.cross(axis,u)
    step = (b-a)/turns
    n = 12*turns
    start = len(m.xyz)
    for i in range(n+1):
        p = a+(b-a)*i/n
        d = u*cos(tau*i/12)-w*sin(tau*i/12)
        for x,r,col in ((-.48,.95,BOOT),(-.38,1.04,paint),(.16,1.065,paint),
                        (.38,1.06,rim),(.48,.97,BOOT),(.31,.87,paint)):
            m.point(bone,p+step*x+radius*r*d,col,finish)
        if i:
            m.join(start+6*(i-1),6)
    last = len(m.xyz)-6
    for i in range(1,5):
        m.tris.extend([(start,start+i+1,start+i),(last,last+i,last+i+1)])


def blade_fittings(m, bone, axis, edge, normal, guard, pommel, reach, trim, great, flame):
    foot = m.name == 'footman'
    patina, glint = (IRON, PALE) if trim != GOLD else (BRONZE, EDGE)
    for s in SIDES:
        centre = guard+s*edge*(reach-.006)
        if great or flame:
            centre += .018*axis
        turned(m,bone,centre,s*edge,[(-.013,.014,patina),(-.009,.019,trim),
                                     (.004,.022,trim),(.006,.023,glint),
                                     (.009,.021,patina),(.012,.017,trim)],12)
        p = pommel+s*normal*(.033 if not great else .04)-.005*axis
        turned(m,bone,p,s*normal,[(-.009,.019,trim),(-.001,.021,patina),
                                   (.002,.019,glint),(.004,.016,trim),(.006,.006,patina)],14)
        if foot:
            continue
        ring(m,bone,p+.002*s*normal,normal,.014,.0021,trim,axis,16,5)
        for t in SIDES:
            # Etched lancets traverse the ricasso without covering the fuller.
            w = .042 if great else .031 if flame else .023
            path = [guard+axis*h+t*w*x*edge+s*normal*z for x,h,z in (
                    (.57,.012,.008),(.41,.037,.010),(.32,.058,.011),
                    (.35,.08,.01),(.49,.107,.008),(.61,.116,.007))]
            relief(m,bone,path,s*normal,[.001,.002,.003,.0018,.001,.00043],patina,glint)
        if great:
            for t in SIDES:
                path = [guard+t*edge*x+s*normal*h+axis*y for x,y,h in (
                        (.016,.012,.018),(.035,.007,.015),(.059,.002,.012),
                        (.084,.006,.010),(.101,.012,.009),(.112,.015,.011))]
                relief(m,bone,path,s*normal,[.001,.003,.004,.003,.002,.0004],patina,glint)
                pin(m,bone,path[-2],s*normal,.0045,trim)
    for centre in (pommel+.032*axis,guard-.025*axis):
        turned(m,bone,centre,axis,[(-.008,.018,patina),(-.006,.021,trim),
                                   (-.002,.021,glint),(.001,.019,patina),
                                   (.004,.021,trim),(.007,.019,trim)],14)


def blade(m, bone, hand, axis, length, trim, great, flame):
    edge = unit(np.cross(Z, axis))
    normal = np.cross(axis, edge)
    guard = hand+(.154 if great else .082)*axis
    pommel = hand-(.212 if great else .102)*axis
    width = .042 if great else .031 if flame else .023
    reach = .133 if great else .116 if flame else .088
    m.tube(bone, BOOT, pommel, guard, .016, .017, 16, LEATHER)
    binding(m,bone,pommel+.034*axis,guard-.026*axis,.017,17 if great else 7,RUSSET,'b7794b')
    blade_fittings(m,bone,axis,edge,normal,guard,pommel,reach,trim,great,flame)
    if great:
        turned(m, bone, pommel, axis, [(-.041, .002, trim), (-.01, .044, trim),
                                       (-.003, .047, PALE), (.004, .047, trim),
                                       (.031, .026, trim), (.038, .025, DARK),
                                       (.047, .026, trim)], 8)
    else:
        turned(m, bone, pommel, axis, [(-.034, .012, trim), (-.024, .027, trim),
                                       (-.009, .034, trim), (.003, .034, STEEL if trim==DARK else EDGE),
                                       (.022, .027, trim), (.029, .019, trim)], 16)
    # A recessed fuller runs into a flat diamond point. Keep the two bevels
    # narrow and bright on both faces rather than painting a stripe down the blade.
    section = [(-1, 0, PALE), (-.87, .37, IVORY), (-.73, .49, STEEL),
               (-.28, 1, PALE), (-.24, .93, STEEL), (-.16, .64, IRON), (0, .61, STEEL),
               (.16, .64, IRON), (.24, .93, STEEL), (.28, 1, PALE), (.73, .49, STEEL),
               (.87, .37, IVORY), (1, 0, PALE)]
    profile = section+[(x, -y, c) for x, y, c in reversed(section[1:-1])]
    # Viewed along the length, wind from the edge through the underside.
    profile.reverse()
    n = len(profile)
    first = len(m.xyz)
    for i, (t, breadth, depth) in enumerate(((0, 1.09, .012), (.042, 1.07, .012),
                                            (.052, 1.025, .0116), (.104, 1, .011),
                                            (.22, .957, .0105), (.31, .931, .0102),
                                            (.57, .817, .009), (.71, .74, .008),
                                            (.746, .707, .0077), (.778, .676, .0075),
                                            (.862, .547, .006), (.911, .417, .005),
                                            (.949, .269, .004), (.979, .119, .002),
                                            (1, .013, .0003))):
        p = guard+axis*length*t
        for x, z, colour in profile:
            if abs(x) < .28:
                # The groove dies out into a stiff diamond point.
                z *= 1+min(1,max(0,(t-.71)/.068))*(.8-3*abs(x))
            m.point(bone, p+x*width*breadth*edge+z*depth*normal,
                    (IVORY if abs(x) < .17 else EDGE if abs(x) < .85 else 'ff9418') if flame else colour,
                    LIGHT if flame else METAL)
        if i:
            m.join(first+(i-1)*n, n)
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (end, end+i, end+i+1)])
    m.loft(bone, trim, [(guard+t*edge*reach+axis*(.021*abs(t)**3 if great or flame else 0), r, r*.8)
                         for t, r in [(-1, .018), (-.966, .021), (-.906, .014), (-.71, .012),
                                      (-.3, .017), (0, .026), (.3, .017), (.71, .012),
                                      (.906, .014), (.966, .021), (1, .018)]], 14, METAL, edge, axis)
    for s in SIDES:
        if great:
            for h in (.103, .197):
                p = guard+axis*h
                m.loft(bone, STEEL, [(p+edge*s*.026, .035, .009), (p+edge*s*.05, .019, .008),
                                     (p+edge*s*.063-axis*.012, .012, .007),
                                     (p+edge*s*.071-axis*.034, .001, .001, PALE)],
                       8, METAL, s*edge, axis)
        if great or flame:
            if flame:
                rosette(m,bone,guard+s*.019*normal,s*normal,.056,True)
            else:
                p = guard+s*.019*normal
                ring(m,bone,p,normal,.023,.0037,trim,axis,24)
                turned(m,bone,p,s*normal,[(-.008,.021,IRON),(.001,.022,trim),
                                          (.006,.019,PALE if trim == STEEL else EDGE),
                                          (.009,.015,trim),(.012,.004,trim)],18)
            for t in SIDES:
                a = guard+.014*t*normal+.016*s*edge
                m.vane(bone, a, a+s*edge*(reach-.024)+axis*.016, .006,
                       t*normal, BRONZE, trim, METAL, .23)
        if flame:
            # Irregular curling tongues on each side of the radiant blade.
            # Keep their warm outer rim distinct from the white-hot core.
            for i in range(12):
                h = .028+.047*i
                reach_tip = min(length-h,.123+.025*sin(i*3+s))
                for t in SIDES:
                    path = []
                    for j in range(11):
                        u = j/10
                        w = .86-.02*i+.18*sin(6*u+2*i*s)+.21*sin(i+4*u)
                        taper = min(1.,(length-h-u*reach_tip)/.176)
                        p = guard+(h+u*reach_tip)*axis+s*edge*width*taper*(w+.53*u)
                        path.append(p+t*normal*.006*taper*(1+sin(7*u+i)))
                    relief(m,bone,path,t*normal,
                           [.002,.009,.013,.014,.013,.011,.008,.006,.004,.002,.00065],
                           'f77821' if i%3 else 'ffa526',IVORY if i%2 else EDGE,LIGHT)
            hook = guard+.83*s*edge*reach
            m.loft(bone, GOLD, [(hook, .019, .015), (hook+.031*s*edge, .019, .011),
                                (hook+.054*s*edge-.022*axis, .014, .009),
                                (hook+.063*s*edge-.053*axis, .004, .003)], 10, METAL, s*edge-axis, normal)


def boards(m, wrist, centre, normal, right, up):
    """Split oak following the dish of the round shield, with inset iron rim."""
    tones = ('955631','ac7245','91512f','ae6941','935536',
             'b57446','9a5932','975834','b47543')
    cuts = [-.1835,-.153,-.111,-.069,-.021,.022,.069,.113,.154,.1835]
    for k,tint in enumerate(tones):
        x1,x2 = cuts[k:k+2]
        origin = len(m.xyz)
        for i in range(10):
            t = i/9
            for j,(u,z,col) in enumerate(((0,-.002,BOOT),(.027,.0004,RUSSET),
                                          (.08,.0013,tint),(.41,.002,tint),
                                          (.92,.0016,tint),(.98,.0004,BELT),
                                          (1,-.002,BOOT))):
                x = x1+u*(x2-x1)
                y = (2*t-1)*(.184**2-x*x)**.5
                d = .007-.012*(x*x+y*y)/.1995**2
                p = centre+x*right+y*up+(d+z+.00036*sin(4*i+j+k))*normal
                idx = m.point(wrist,p,col,TIMBER)
                m.finish[idx] = (TIMBER,.12+.7*u,.055+.89*t)
            if i:
                for j in range(6):
                    a = origin+7*(i-1)+j
                    m.tris.extend([(a,a+1,a+7),(a+1,a+8,a+7)])


def solar_shield(m,wrist,centre,normal,right,up,width):
    """Wavy rays follow the curvature of the shield face."""
    boss = centre+.012*normal+.042*up
    turned(m,wrist,boss,normal,[(-.007,.054,BRONZE),(.001,.057,GOLD),
                                 (.005,.055,EDGE),(.003,.05,BRONZE),
                                 (.009,.046,GOLD),(.016,.038,GOLD),
                                 (.022,.023,EDGE),(.024,.007,GOLD)],36)
    ring(m,wrist,boss+.006*normal,normal,.049,.0034,GOLD,right,36)
    for i in range(12):
        a = tau*i/12
        ray = cos(a)*right+sin(a)*up
        across = np.cross(normal,ray)
        length = .183-.017*abs(cos(a))
        path = []
        for j in range(19):
            u = j/18
            h = .039+u*(length-.039)
            shift = .008*sin(12*u+1)*sin(3.14*u)
            p = h*ray+shift*across
            path.append(boss+p-(.137*(np.dot(p,right)/width)**2+.004*u)*normal)
        widths = [.021*(1-(j/18)**.72)+.00075 for j in range(19)]
        relief(m,wrist,path,normal,widths,BRONZE,EDGE)
        relief(m,wrist,[q+.32*r*normal for q,r in zip(path,widths)],
               normal,[.31*r for r in widths],GOLD,EDGE)
        pin(m,wrist,boss+.046*ray+.008*normal,normal,.0034,BRONZE)


def shield(m, wrist, hand, kite):
    normal = unit(v(1, .035, -.122))
    centre = hand+(.098 if kite else .077)*normal-(.039 if kite else 0)*Y
    right = unit(np.cross(Y, normal))
    up = np.cross(normal, right)
    if kite:
        half = [(.013, 0), (.137, .042), (.32, .125), (.441, .181), (.49, .23),
                (.5, .31), (.477, .421), (.42, .56), (.335, .676), (.24, .78),
                (.112, .911), (.008, 1)]
        from wings import sample
        half = [sample(np.asarray(half),i/39) for i in range(40)]
        outline = [(x, y) for x, y in reversed(half)]+[(-x, y) for x, y in half]
        width, depth = .469, .715
    else:
        outline = [(.5*cos(tau*i/64), .5-.5*sin(tau*i/64)) for i in range(64)]
        width = depth = .399
    n = len(outline)
    rim = GOLD if kite else '8b8580'
    def point(x, y, scale, h):
        bend = (.137*x*x if kite else .012)*scale*scale
        return centre+scale*(width*x*right+depth*(.5-y)*up)+(h-bend)*normal
    # Domed central panel, open plank back, inset livery panel and rolled lip.
    profile = [(.15, -.026, BOOT), (.58, -.026, WOOD), (.87, -.026, BELT), (.91, -.028, BOOT),
               (.96, -.03, BRONZE), (.996, -.026, DARK), (1, -.02, rim), (1, .005, rim),
               (.993, .011, rim), (.968, .014, rim), (.937, .014, rim),
               (.931, .011, TARNISH), (.92, .011, rim), (.915, .007, DARK)]
    start = len(m.xyz)
    for k, (scale, offset, paint) in enumerate(profile):
        for x, y in outline:
            m.point(wrist, point(x, y, scale, offset), paint, METAL)
        if k:
            m.join(start+n*(k-1), n)
    rear = m.point(wrist, centre-.026*normal, BELT, METAL)
    panel = 'ebdfc4' if kite else BOOT
    face = m.point(wrist, centre+.007*normal, panel, CLOTH)
    code = CLOTH if kite else TIMBER
    m.finish[face] = (code, .5, .5)
    for i in range(n):
        j = (i+1)%n
        m.tris.extend([(face, face+1+i, face+1+j), (rear, start+j, start+i)])
    for k in range(1, 7):
        for x, y in outline:
            j = m.point(wrist, point(x, y, .915*k/6, .007), panel, CLOTH)
            m.finish[j] = (code, x*k/6+.5, .5+(y-.5)*k/6)
        if k > 1:
            # Panel rings grow outwards from the boss. Their winding is
            # opposite to the bevels which step inwards from the outer rim.
            first = face+1+(k-2)*n
            for i in range(n):
                a, b = first+i, first+(i+1)%n
                m.tris.extend([(a,a+n,b),(b,a+n,b+n)])
    for i in range(0, n, 3 if kite else 2):
        x, y = outline[i]
        pin(m, wrist, point(x, y, .96, .014), normal, .0048 if kite else .0057, BRONZE)
    if kite:
        solar_shield(m,wrist,centre,normal,right,up,width)
        # A narrow, dark-blue painted reveal follows the gilt rim.
        start = len(m.xyz)
        for k,r in enumerate((.908,.897,.885,.851,.847)):
            for x,y in outline:
                m.point(wrist,point(x,y,r,.008),
                        GOLD if k in (0,4) else '465061',METAL)
            if k:
                m.join(start+n*(k-1),n)
    else:
        boards(m,wrist,centre,normal,right,up)
        ring(m,wrist,centre+.014*normal,normal,.055,.0026,IRON,up,28,5)
        turned(m, wrist, centre, normal, [(.003, .067, DARK), (.009, .068, STEEL),
                                         (.014, .064, STEEL), (.0145, .056, IRON),
                                         (.023, .054, STEEL), (.039, .046, STEEL),
                                         (.05, .032, STEEL), (.056, .013, PALE)], 32)
        for i in range(8):
            p = centre+.061*(cos(tau*i/8)*up+sin(tau*i/8)*right)
            pin(m, wrist, p+.015*normal, normal, .0043, TARNISH)
    m.tube(wrist, BOOT, hand-.061*up, hand+.061*up, .016, .016, 12, LEATHER)
    for s in SIDES:
        a = hand+.055*s*up
        reach = .07 if kite else .049
        m.tube(wrist, BELT, a, a+(reach+.007)*normal+.023*s*up, .014, .022, 10, LEATHER)
        p = a+reach*normal+.025*s*up
        pin(m, wrist, p, -normal, .016, BRONZE)
        m.loft(wrist, BELT, [(p-.087*right, .023, .007), (p, .024, .008),
                             (p+.087*right, .023, .007)], 10, LEATHER, right, up)


def socket_blade(m, haft, top, axis, edge, normal, reach, angel):
    """Hollow-ground leaf blade with a reinforced central spine."""
    metal,shadow = (GOLD,BRONZE) if angel else (STEEL,IRON)
    section = [(-1,0,IVORY),(-.78,.2,PALE),(-.69,.28,metal),
               (-.29,.48,shadow),(-.17,.54,metal),(-.095,.91,PALE),
               (0,1,metal),(.095,.91,PALE),(.17,.54,metal),
               (.29,.48,shadow),(.69,.28,metal),(.78,.2,PALE),(1,0,IVORY)]
    shape = list(reversed(section))+[(x,-z,c) for x,z,c in section[1:-1]]
    first = len(m.xyz)
    n = len(shape)
    for k,(t,w,d) in enumerate(((0,.023,.019),(.09,.029,.018),(.12,.034,.018),
                                (.17,.033,.016),(.25,.029,.014),(.51,.019,.011),
                                (.72,.012,.008),(.89,.006,.004),(1,.00085,.00085))):
        p = top+(.035+t*(reach-.035))*axis
        for x,z,c in shape:
            m.point(haft,p+x*w*edge+z*d*normal,c,METAL)
        if k:
            m.join(first+(k-1)*n,n)
    last = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])


def shaft(m,haft,base,top,axis,edge,normal,angel,trim):
    """Lengthwise grain on the ash shaft. Turned collars seat the socket."""
    pitch = top-base-.033*axis
    count = 24
    first = len(m.xyz)
    for j in range(21):
        t = j/20
        p = base+.033*axis+t*pitch
        for i in range(count):
            a = tau*i/count+.032*sin(9*t+i)+.013*sin(23*t+i*.21)
            d = cos(a)*edge+sin(a)*normal
            r = (.017-.002*t)*(1+.013*sin(39*t+i))
            shade = (GOLD if i%4 else BRONZE) if angel else (
                WOOD if i%4 else '955429' if i%8 else 'b27038')
            m.point(haft,p+r*d,shade,METAL if angel else TIMBER)
        if j:
            m.join(first+(j-1)*count,count)
    last = len(m.xyz)-count
    for i in range(1,count-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])
    for h,r in ((-.122,.025),(-.052,.024),(.036,.029)):
        ring(m,haft,top+h*axis,axis,r,.0024,trim,edge,18,5)
    for side in SIDES:
        n = side*normal
        path = [top+axis*h+n*d for h,d in
                ((-.198,.015),(-.168,.016),(-.144,.016),(-.126,.018))]
        relief(m,haft,path,n,[.0007,.005,.009,.011],IRON,trim)
        pin(m,haft,path[1],n,.0034,trim)
    if angel:
        for t in (.19,.41,.76):
            turned(m,haft,base+t*pitch,axis,[(-.024,.016,BRONZE),(-.017,.021,GOLD),
                                            (-.012,.022,EDGE),(.01,.02,GOLD),
                                            (.013,.022,EDGE),(.02,.016,GOLD)])


def polearm(m, haft, base, top, axis, edge, trim, flag):
    angel = m.name == 'radiant-spirit'
    normal = np.cross(axis, edge)
    turned(m, haft, base, axis, [(0, .022, BRONZE), (.006, .025, trim),
                                 (.014, .025, trim), (.019, .023, BRONZE),
                                 (.058, .022, trim), (.063, .024, trim),
                                 (.071, .024, BRONZE), (.075, .017, trim)])
    shaft(m,haft,base,top,axis,edge,normal,angel,trim)
    turned(m, haft, top, axis, [(-.137, .019, trim), (-.128, .025, BRONZE),
                                (-.115, .024, trim), (-.109, .019, IRON), (-.08, .019, trim),
                                (-.076, .023, trim), (-.07, .024, BRONZE), (-.053, .023, trim),
                                (-.047, .03, trim), (.025, .03, DARK), (.039, .028, trim),
                                (.047, .031, trim), (.052, .024, trim)])
    if m.name == 'zealot':
        turned(m, haft, top, axis, [(0, .033, DARK), (.024, .036, IRON), (.077, .035, DARK),
                                    (.114, .026, STEEL), (.118, .026, IRON), (.134, .009, STEEL)])
        for i in range(7):
            d = cos(tau*i/7)*edge+sin(tau*i/7)*normal
            rings = [(-.017, .027), (-.004, .054), (.02, .059), (.041, .071),
                     (.054, .081), (.068, .069), (.087, .054), (.113, .043), (.123, .014)]
            m.loft(haft, IRON, [(top+y*axis+r*d*.68, r*.38, .011) for y, r in rings],
                   8, METAL, axis, d)
            # Welded flanges narrow sharply beneath the striking points.
            path = [top+y*axis+r*d for y,r in rings]
            relief(m,haft,path,d,[.006,.008,.006,.007,.012,.007,.006,.008,.006],IRON,PALE)
            for s in SIDES:
                n = s*np.cross(axis,d)
                path = [top+y*axis+.79*r*d+.01*n for y,r in rings]
                relief(m,haft,path,n,[.001,.005,.004,.003,.006,.004,.003,.005,.001],DARK,STEEL)
        turned(m,haft,top,axis,[(.107,.023,IRON),(.123,.025,STEEL),
                                 (.128,.022,DARK),(.135,.021,STEEL),(.141,.009,IRON)])
        binding(m,haft,top-.199*axis,top-.136*axis,.017,6,BELT,TARNISH)
    elif m.name == 'inquisitor':
        # Chamfer all eight corners, then set the striking plates into the brass frame.
        n = len(m.xyz)
        profile = [(-.115, .052, STEEL), (-.11, .061, IRON), (-.104, .061, GOLD),
                   (-.096, .064, GOLD), (-.093, .061, DARK), (.093, .061, DARK),
                   (.096, .064, GOLD), (.104, .061, GOLD), (.11, .061, IRON), (.115, .052, STEEL)]
        corners = [(1, .84), (.84, 1), (-.84, 1), (-1, .84),
                   (-1, -.84), (-.84, -1), (.84, -1), (1, -.84)]
        for i, (at, size, paint) in enumerate(profile):
            for x, z in corners:
                m.point(haft, top+at*edge+size*(x*normal+z*axis), paint, METAL)
            if i:
                m.join(n+8*(i-1), 8)
        end = len(m.xyz)-8
        for i in range(1, 7):
            m.tris.extend([(n, n+i+1, n+i), (end, end+i, end+i+1)])
        for s in SIDES:
            face = top+s*.061*normal
            rosette(m,haft,face,normal*s,.048,rays=10)
            ring(m,haft,face,s*normal,.023,.0026,BRONZE,axis)
            for j in SIDES:
                for k in SIDES:
                    p = face+.084*j*edge+.043*k*axis
                    pin(m,haft,p,normal*s,.005,GOLD)
                    relief(m,haft,[p,p-.03*j*edge-.002*k*axis,p-.057*j*edge-.017*k*axis],
                           normal*s,[.002,.0025,.0006],BRONZE,GOLD)
            # Raised steel lands on both poll faces.
            end = top+.115*s*edge
            for j in range(-3,4):
                p = end+.014*j*axis
                path = [p+t*normal for t in (-.044,-.035,.035,.044)]
                relief(m,haft,path,s*edge,[.003,.006,.006,.003],IRON,STEEL)
            for t in SIDES:
                a = top+s*.054*normal+t*.054*axis
                m.tube(haft, GOLD, a-.105*edge, a+.105*edge, .004, .004, 8, METAL)
    else:
        reach = .248 if angel else .201
        socket_blade(m,haft,top,axis,edge,normal,reach,angel)
        if angel:
            for s in SIDES:
                hub = top+.027*axis+.026*s*normal
                rosette(m,haft,hub,normal*s,.107,True)
                ring(m,haft,hub,normal,.045,.006,GOLD,axis,36)
                for j in range(12):
                    d = cos(j*tau/12)*edge+sin(j*tau/12)*axis
                    r = .127 if j%2==0 else .094
                    path = [hub+t*r*d+.005*normal*s for t in (.25,.4,.52,.71,.96,1)]
                    relief(m,haft,path,s*normal,[.012,.017,.013,.008,.0018,.0006],BRONZE,EDGE)
                for i in range(4):
                    a = top-.053*axis+.013*i*axis
                    m.vane(haft, a, a+.058*axis+s*(.043+.013*i)*edge, .014, normal, BRONZE, EDGE, METAL, .36)
            m.spike(haft, GOLD, base, base-.065*axis, .026, METAL, 10)
        if m.name == 'guardian':
            halberd(m, haft, top, axis, edge, normal)
        if flag is not None:
            tied = top-.083*axis
            for s in SIDES:
                m.vane(flag, tied+s*.012*axis, tied-.136*edge+(.019*s-.082)*axis,
                       .013, normal, BLUE, BLUE, TEAM, .48)


def halberd(m, haft, top, axis, edge, normal):
    first = len(m.xyz)
    profile = [(-.163, .069, .074), (-.135, .089, .115), (-.103, .092, .143),
               (-.078, .083, .16), (-.059, .070, .172), (-.046, .044, .178),
               (-.041, .016, .18), (-.021, .011, .182), (.019, .011, .182),
               (.039, .017, .178), (.045, .045, .175), (.057, .065, .171),
               (.081, .074, .155), (.106, .075, .132), (.127, .06, .092), (.14, .039, .044)]
    from wings import sample
    profile = [sample(np.asarray(profile),i/59) for i in range(60)]
    section = [(0, 0, STEEL), (.054, .64, PALE), (.10, .72, DARK), (.154, .79, IRON),
               (.63, .73, STEEL), (.72, .69, STEEL), (.741, .66, PALE),
               (.936, .2, PALE), (1, 0, IVORY)]
    shape = section+[(t, -z, c) for t, z, c in reversed(section[1:-1])]
    shape.reverse()
    n = len(shape)
    for i, (y, left, right) in enumerate(profile):
        for t, z, colour in shape:
            p = top+y*axis+(left+t*(right-left))*edge
            m.point(haft, p+z*min(.017, .28*(right-left))*normal, colour, METAL)
        if i:
            m.join(first+n*(i-1), n)
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (end, end+i, end+i+1)])
    for s in SIDES:
        for y in (-.032,.026):
            pin(m,haft,top+y*axis+.053*edge+.012*s*normal,s*normal,.005,BRONZE)
        for t in (.23,.27):
            path = [top+y*axis+(l+t*(r-l))*edge+s*normal*.0125 for y,l,r in profile[10:-10]]
            relief(m,haft,path,s*normal,[.0012]*len(path),IRON,STEEL)
    sweep(m, haft, [(top+x*edge+y*axis, r, d, colour)
                    for x, y, r, d, colour in [(-.014, 0, .016, .037, IRON),
                                               (-.037, .007, .015, .027, IRON),
                                               (-.058, .017, .012, .02, STEEL),
                                               (-.087, .008, .01, .018, STEEL),
                                               (-.108, -.016, .007, .011, STEEL),
                                               (-.124, -.052, .001, .001, PALE)]], normal, METAL, 10)


def thurible(m, censer, link, bowl):
    ring(m, censer, link, Z, .017, .0028, GOLD)
    for s in SIDES:
        end = bowl+.044*s*X
        # Alternate link orientation so both sides of the chain are legible.
        for i in range(13):
            p = link+(end-link)*(i+.54)/13
            ring(m, censer, p, Z if i%2 else X, .0053, .00165, GOLD,
                 unit(end-link), 10, 5, 1.76)
    turned(m, censer, bowl, Y, [(-.079, .008, BRONZE), (-.075, .029, GOLD),
                                (-.069, .027, GOLD), (-.063, .019, BRONZE),
                                (-.058, .027, GOLD), (-.046, .039, BRONZE),
                                (-.03, .047, GOLD), (-.019, .049, GOLD),
                                (-.017, .054, BRONZE), (-.011, .054, GOLD),
                                (-.007, .049, GOLD), (-.004, .049, BRONZE),
                                (.001, .045, GOLD), (.018, .035, GOLD),
                                (.032, .022, BRONZE), (.034, .016, GOLD),
                                (.041, .018, GOLD), (.047, .009, BRONZE)], 28)
    for i in range(12):
        d = X*cos(tau*i/12)+Z*sin(tau*i/12)
        p = bowl+.039*d+.011*Y
        # Dark recessed vents with gilded oval lips, plus a row of fluted
        # leaves following the widening lower hemisphere of the bowl.
        pin(m,censer,p,d,.0053,'392011')
        ring(m,censer,p+.002*d,d,.0058,.0012,GOLD,Y,12,5,1.19)
        path = [bowl+h*Y+w*d for h,w in ((-.06,.023),(-.048,.038),
                (-.036,.045),(-.024,.049),(-.018,.051))]
        relief(m,censer,path,d,[.002,.005,.006,.005,.001],BRONZE,EDGE)
        m.vane(censer, bowl-.063*Y+.018*d, bowl-.019*Y+.047*d,
               .006, d, BRONZE, EDGE, METAL, 1.23)


def relic(m, wrist, hand, priest):
    if not priest:
        centre = hand+.047*Y
        m.tube(wrist, BELT, hand, centre, .006, n=10, finish=LEATHER)
        turned(m, wrist, centre, X, [(-.011, .036, BRONZE), (-.008, .041, GOLD),
                                     (.006, .041, GOLD), (.009, .036, BRONZE)], 24)
        ring(m, wrist, centre+.011*X, X, .035, .0031, GOLD, Y, 28)
        rosette(m, wrist, centre+.01*X, X, .032, rays=10)
        ring(m, wrist, centre+.04*Y, Z, .008, .002, BRONZE)
        # Beaded edge and an embossed gilt sun on the devotional seal.
        ring(m,wrist,centre+.012*X,X,.029,.0018,BRONZE,Y,36,6)
        for i in range(24):
            d = cos(tau*i/24)*Y+sin(tau*i/24)*Z
            p = centre+.033*d+.013*X
            pin(m,wrist,p,X,.0019,EDGE)
            if i%2:
                relief(m,wrist,[centre+.012*X+t*d for t in (.008,.015,.022,.028)],
                       X,[.001,.002,.0016,.00039],BRONZE,GOLD)
        # The cord climbs out of the bail and disappears into the hood.
        for s in SIDES:
            path = [centre+.046*Y,centre+v(-.009,.055,.009*s),
                    centre+v(-.032,.073,.028*s),centre+v(-.07,.084,.071*s),
                    centre+v(-.113,.09,.093*s)]
            sweep(m,wrist,[(p,.0026,.0026,BELT) for p in path],Z,LEATHER,10)
            for i in range(6):
                j = 1 if i < 2 else 2
                segment = path[j+1]-path[j]
                a = path[j]+segment*((i+.5)/2 if i < 2 else (i-1.5)/4)
                d = unit(segment)
                turned(m,wrist,a,d,[(-.004,.003,BRONZE),(0,.0048,GOLD),
                                     (.004,.003,BRONZE)],10)
        return
    top = hand+.172*Y
    m.tube(wrist, WOOD, hand-.745*Y, top, .016, .013, 16, TIMBER)
    for h in (.06, .466, .637, .745):
        turned(m, wrist, top-h*Y, Y, [(-.028, .016, BRONZE), (-.024, .023, GOLD),
                                      (-.02, .025, GOLD), (-.015, .021, TARNISH),
                                      (-.01, .022, GOLD), (-.006, .025, GOLD),
                                      (.002, .024, GOLD), (.005, .017, BRONZE)])
    turned(m, wrist, top, Y, [(-.038, .016, TARNISH), (-.034, .026, GOLD), (-.029, .028, GOLD),
                              (-.024, .019, BRONZE), (-.019, .027, GOLD), (-.011, .033, GOLD),
                              (0, .034, GOLD), (.011, .023, BRONZE), (.017, .026, GOLD),
                              (.022, .026, GOLD), (.028, .021, BRONZE), (.033, .018, GOLD)])
    # Brass ferrule protects the lower end where the staff meets the ground.
    turned(m,wrist,hand-.745*Y,Y,[(0,.023,BRONZE),(.006,.026,GOLD),
                                  (.012,.026,EDGE),(.018,.021,BRONZE),
                                  (.061,.02,GOLD),(.066,.023,GOLD),(.071,.018,BRONZE)])
    binding(m,wrist,hand-.074*Y,hand+.07*Y,.016,9,BELT,TARNISH)
    centre = top+.111*Y
    normal = unit(v(.72, 0, 1))
    across = np.cross(normal, Y)
    ring(m, wrist, centre, normal, .083, .014, GOLD, Y, 44, 10)
    for s in SIDES:
        ring(m, wrist, centre+.009*s*normal, normal, .087, .004, BRONZE, Y, 44)
        for d in (s*Y, s*across):
            m.tube(wrist, GOLD, centre, centre+.102*d, .013, .011, 10, METAL)
            hub = centre+.083*d
            turned(m, wrist, hub, d, [(-.019, .014, BRONZE), (-.011, .021, GOLD),
                                      (.004, .022, GOLD), (.013, .017, BRONZE),
                                      (.018, .012, GOLD), (.042, .001, GOLD)], 10)
            for t in SIDES:
                pin(m, wrist, hub+.015*t*normal, t*normal, .011, GOLD)
        rosette(m,wrist,centre+.01*s*normal,s*normal,.053)
        ring(m,wrist,centre+.011*s*normal,normal,.078,.0028,EDGE,Y,40)
        for i in range(16):
            a = tau*(i+.5)/16
            d = cos(a)*Y+sin(a)*across
            pin(m,wrist,centre+.014*s*normal+.082*d,s*normal,.0043,GOLD)
        for d in (Y,-Y,across,-across):
            # Spindle flares with a pointed trefoil on each arm of the cross.
            path = [centre+.011*s*normal+t*d for t in (.008,.026,.043,.061,.075)]
            relief(m,wrist,path,s*normal,[.014,.011,.007,.008,.014],BRONZE,EDGE)
            for k in SIDES:
                q = np.cross(normal,d)*k
                path = [centre+s*.008*normal+t*d+r*q for t,r in
                        ((.099,.003),(.105,.014),(.092,.022),(.08,.017))]
                relief(m,wrist,path,s*normal,[.006,.005,.004,.0013],BRONZE,GOLD)


def lockwork(m, bow, origin, axis, up):
    """Rolling nut, trigger, brass side plates and inset loading channel."""
    nut = origin+.242*axis-.012*up
    turned(m,bow,nut,Z,[(-.038,.014,IRON),(-.033,.02,STEEL),
                         (-.029,.025,DARK),(.029,.025,STEEL),
                         (.033,.02,STEEL),(.038,.014,IRON)],18)
    for s in SIDES:
        pin(m,bow,nut+.038*s*Z,Z*s,.008,GOLD)
        rail = origin+.263*axis-.006*up+.014*s*Z
        relief(m,bow,[rail+t*axis for t in (0,.014,.078,.23,.287,.328)],
               up,[.002,.005,.006,.005,.004,.002],IRON,PALE)
        for t in (.067,.104):
            pin(m,bow,origin+t*axis+.035*s*Z-.055*up,s*Z,.0053,TARNISH)
        for i in range(3):
            p = origin+.031*s*Z-.035*up
            path = [p+x*axis-up*(.012*i+.004*sin(x*17)) for x in
                    (.286,.31,.351,.405,.495,.541)]
            relief(m,bow,path,s*Z,[.0007,.0015,.002,.001,.0017,.00046],BELT,'b87642',TIMBER)
    # A bent iron trigger, behind the oval guard.
    path = [(origin+t*axis-h*up,w,.005,c) for t,h,w,c in
            ((.246,.053,.011,IRON),(.246,.071,.009,STEEL),
             (.24,.09,.006,STEEL),(.228,.101,.005,IRON),(.217,.102,.003,PALE))]
    sweep(m,bow,path,Z,METAL,12)


def bow(m, bow, nock, origin, centre, string, axis, up, rear, stock):
    if stock:
        lockwork(m,bow,origin,axis,up)
        # Polygonal walnut stock, paired brass lock plates and a trigger guard.
        m.loft(bow, WOOD, [(origin+x*axis-h*up, y, z, tint)
                           for x, h, y, z, tint in (
                               (0, .057, .065, .033, BOOT), (.009, .057, .072, .038, BELT),
                               (.032, .057, .071, .038, WOOD), (.118, .054, .052, .031, WOOD),
                               (.151, .049, .041, .028, WOOD), (.236, .048, .042, .031, RUSSET),
                               (.369, .043, .035, .032, WOOD), (.536, .036, .031, .034, WOOD),
                               (.583, .036, .031, .034, WOOD), (.61, .04, .025, .029, BELT))],
               12, TIMBER, axis, up)
        m.tube(bow, STEEL, origin+.158*axis, centre+.061*axis, .016, .017, 10, METAL)
        for s in SIDES:
            p = origin+.242*axis-.035*up+.029*s*Z
            m.loft(bow, GOLD, [(p+h*axis, r, w, shade) for h, r, w, shade in [
                (-.078, .009, .006, BRONZE), (-.064, .018, .007, GOLD),
                (.002, .024, .008, TARNISH), (.087, .014, .009, GOLD),
                (.104, .004, .006, BRONZE)]], 10, METAL, axis, up)
            for t in (-.058, .015, .078):
                pin(m, bow, p+t*axis+.007*s*Z, Z*s, .0061, BRONZE)
            m.tube(bow, BRONZE, origin+.17*axis+.027*s*Z-.012*up,
                   centre+.055*axis+.027*s*Z-.012*up, .004, .005, 8, METAL)
        ring(m, bow, rear+.047*axis-.013*up, Z, .029, .005, TARNISH, axis, 22, 6, 1.36)
        m.tube(bow, IRON, rear+.041*axis, string+.019*axis, .006, .008, 8, METAL)
        turned(m, bow, centre, axis, [(-.031, .038, BRONZE), (-.028, .043, GOLD),
                                      (-.019, .042, TARNISH), (.009, .041, BRONZE),
                                      (.015, .043, GOLD), (.018, .039, BRONZE)])
    else:
        m.tube(bow, BOOT, centre-.067*up, centre+.067*up, .019, n=16, finish=LEATHER)
        binding(m,bow,centre-.063*up,centre+.063*up,.019,10,BELT,'9b5832')
    for s in SIDES:
        side = s*(Z if stock else up)
        tip = centre+side*(.365 if stock else .548)-axis*.169
        finish, colour = (METAL, STEEL) if stock else (TIMBER, WOOD)
        def at(t):
            # Leave both nocks at their animated sockets. The flattened
            # prod sweeps back later than the archer's round yew limbs.
            curve = .169*t*(1-t)*(1+.63*t if stock else 1+.34*t)
            return centre+(tip-centre)*t+axis*curve
        rings = []
        for i in range(21):
            t = i/20
            x = .015-.008*t*t
            y = (.029 if stock else .017)-(.02 if stock else .01)*t
            rings.append((at(t), x, y))
        m.loft(bow, colour, rings, 12, finish, side, axis)
        for i in (0, 1):
            # Narrow contrasting laminations along the limbs.
            m.loft(bow, IRON if stock else 'c38342',
                   [(p+axis*(w-.001)*(1 if i else -1), .0021, h*.49) for p, w, h in rings],
                   6, finish, side, axis)
        for sign in SIDES:
            path = [p+sign*axis*(r-.0005)+np.cross(side,axis)*w*.36 for p,r,w in rings]
            relief(m,bow,path,sign*axis,[.0029-.0017*t/20 for t in range(21)],
                   IRON if stock else '955029',PALE if stock else 'e6ad61',finish)
        m.tube(bow, LINEN, tip, string, .0021, .0021, 8, tip=nock)
        # Horn caps and a short serving under the string loop.
        tangent = unit(tip-at(.945))
        turned(m,bow,tip,tangent,[(-.013,.009,TARNISH),(-.008,.011,GOLD if stock else BELT),
                                   (-.004,.009,BRONZE),(.002,.009,DARK),
                                   (.006,.011,GOLD if stock else BELT),(.01,.008,TARNISH),
                                   (.014,.003,GOLD if stock else LINEN)],14)
        ring(m,bow,tip,tangent,.01,.0018,LINEN,axis,12,5)
        for t in (.086, .124, .942, .965):
            a, b = at(t-.012), at(t+.012)
            r = (.024 if not stock else .031)-(.014 if not stock else .02)*t
            m.tube(bow, BRONZE if stock else BOOT, a, b, r, r*.98, 12,
                   METAL if stock else LEATHER)
        m.tube(bow, GOLD if stock else BELT, tip, at(.945), .009, .011, 10,
               METAL if stock else LEATHER)
    # The battle view owns the flying projectile. Keep spare arrows in the quiver.
    base = v(-.072, .451, .139)
    lip = base+v(-.087, .188, .028)
    d = unit(lip-base)
    m.loft(0, BELT, [(base, .038, .036, BOOT), (base+.017*d, .043, .039),
                     (lip-.044*d, .047, .045), (lip, .051, .048), (lip+.009*d, .049, .047, BOOT),
                     (lip+.006*d, .043, .041, BOOT), (lip-.074*d, .038, .037, BOOT)],
           18, LEATHER, d, Z)
    for t in (.067, .795, .976):
        p = base+t*(lip-base)
        m.tube(0, TARNISH, p-.007*d, p+.007*d, .044+.009*t, .044+.009*t, 18, METAL)
    ring(m,0,lip,d,.05,.0032,TARNISH,Z,24,6)
    for j in range(12):
        normal = radial(d,cos(j*tau/12)*Z+sin(j*tau/12)*X)
        pin(m,0,lip-.023*d+.047*normal,normal,.0034,BRONZE)
    for i in range(5 if stock else 9):
        a = tau*i/9
        u = unit(v(-.46+.263*cos(a), 1, .151*sin(a)))
        root = lip+v(.029*cos(a), -.027, .024*sin(a))
        tail = root+u*(.103 if stock else .133-.003*i)
        m.tube(0, WOOD, root, tail, .0046, n=8, finish=TIMBER)
        m.tube(0, BOOT, tail-.016*u, tail-.011*u, .0053, n=7, finish=LEATHER)
        for j in range(3):
            f = unit(radial(u, Z*cos(a+j*tau/3)+X*sin(a+j*tau/3)))
            # Taper the feather to the shaft, leaving a clear notch at the nock.
            path = [tail-t*u+h*f for t,h in ((.069,.004),(.048,.007),
                    (.031,.009),(.017,.011),(.009,.011))]
            relief(m,0,path,np.cross(u,f),[.001,.004,.006,.007,.005],LINEN,IVORY,CLOTH)
