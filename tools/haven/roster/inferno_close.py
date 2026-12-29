"""Musculature, faces, metalwork and skin for Inferno's close battle view."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  SHADOW, SIDES, STEEL, X, Y, Z, blend, colour, unit, v)

COAL, SLATE, COPPER = '241e2a', '463843', 'bd7544'
EMBER, FIRE, HOT = 'ff4218', 'ff9c23', 'ffdf69'
HORN, ASH, WINE = 'dbae77', '7e6970', '6e1827'
HIDE, WEB, FLESH, INLAY, BASALT = 7, 9, 10, 13, 14


def fit_anatomy(m):
    """Fit the entire dressed figure in bind space. Apply the same fields to jaws
    and crania, boots and greaves, and adjoining muscle groups at moving seams.
    Leave weapon grips, release points and all control bones on their old marks.
    """
    horse = m.name in ('hell-charger', 'nightmare')
    wolf = m.name in ('wolf', 'dire-wolf')
    hound = m.name in ('hell-hound', 'cerberus')
    horned = m.name.startswith('horned-')
    stone = m.name in ('juggernaut', 'ravager')
    devil = m.name in ('devil', 'arch-devil')
    witch = m.name.startswith('succubus')
    rake = m.name in ('tormentor', 'lacerator')
    pit = m.name.startswith('pit-')
    p = np.asarray(m.xyz)
    owners = np.asarray(m.bones)[:,0]
    pivots = {tag: centre for tag, _, centre in m.joints}

    def peak(a, centre, span):
        return np.exp(-((a-centre)/span)**2)

    for i, (tag, _, pivot) in enumerate(m.joints):
        bone, side, *_ = tag.split('_')
        s = {'L':-1, 'R':1, 'C':0}[side]
        selected = owners == i
        q = p[selected]
        x, y, z = q.T
        if bone in ('Skull','Jaw'):
            hinge = pivots['Skull_'+side]
            if horse:
                # Broad parotid region, concave bridge, compact muzzle.
                along = x-.407+.93-y
                z *= .9+.07*peak(along,.08,.105)-.084*peak(along,.258,.081)
                y -= .012*peak(along,.267,.096)*np.clip((x+y-1.315)*7,0,1)
                x += .017*peak(along,.415,.187)
            elif wolf or hound:
                # Compact, forward-facing skull. The lateral hound heads
                # narrow around their own centre lines, retaining their splay.
                dx = x-hinge[0]
                z -= (z-hinge[2]-.37*dx*s)*(.139+.087*peak(dx,.246,.086))
                y -= (.13 if wolf else .077)*(y-hinge[1])
                x -= (.109 if wolf else .086)*dx
                if bone=='Jaw':
                    # Open from the hinge. Keep the chain on the moving cheek.
                    y -= (.012 if wolf else .064)*np.clip(dx-.043,0,.26)/.26
                    x -= (.018 if wolf else .044)*np.clip(dx-.043,0,.26)/.26
                if wolf:
                    y -= .021
                else:
                    y -= .041*np.clip(dx-.084,0,.24)/.24
            elif horned or stone:
                # Seat the curl and brow in the shoulder girdle. The ram has
                # a long overshot muzzle, the stone demon a wider nasal plane.
                z *= .862 if horned else .911
                muzzle = np.clip((x-hinge[0]-.13)/.16,0,1)
                z *= 1-.141*muzzle
                y -= .041*muzzle
                if stone:
                    y += .055*np.clip((abs(z)-.107)/.122,0,1)
                y -= (.167 if horned else .214)*(y-hinge[1])
                x -= (.026 if horned else .135)*(x-hinge[0])
                if bone=='Jaw':
                    y -= (.041 if horned else .019)*muzzle
                    x -= .016*muzzle
                y += .012 if horned else .031
            elif pit or rake:
                z *= .732 if rake else .78
                z *= 1-.18*np.clip((x-hinge[0]-.178)/.17,0,1)
                y -= (.234 if rake else .191)*(y-hinge[1])
                x += (.162 if pit else -.069)*(x-hinge[0])
                if bone=='Jaw':
                    openness = np.clip((x-hinge[0]-.08)/(.16 if rake else .31),0,1)
                    y -= (.07 if rake else .038)*openness
                    x -= .022*openness
                y += .014 if rake else -.024
            else:
                scale = .793 if witch else .871 if devil else .884
                q[:] = hinge+(q-hinge)*v(scale,scale+.04,scale-.015)
                y += .009 if witch else .004
        elif horse or wolf or hound:
            # Tuck behind the last rib then open into deep brisket and withers.
            if bone == 'Body':
                taper = peak(x,-.171,.116)
                y += (.033 if horse else .046)*taper*np.clip((.601-y)*4,0,1)
                z *= 1-.16*taper
                y += .021*peak(x,.134,.139)*np.clip((y-.491)*5,0,1)
            if bone in ('Foreleg','Haunch','Hock','Hoof'):
                front = bone in ('Foreleg','Hoof')
                joint = pivots[('Hoof_' if front else 'Hock_')+side]
                hip = pivots[('Foreleg_' if front else 'Haunch_')+side]
                axis = np.clip((y-joint[1])/(hip[1]-joint[1]),0,1)
                centre = joint[2]+(hip[2]-joint[2])*axis
                amount = .24 if wolf else .135 if horse else .097
                z -= amount*(z-centre)*(.6+.4*peak(y,.239,.123))
                if front:
                    x -= amount*(x-joint[0])*peak(y,.207,.112)
            if bone in ('Bite','Neck'):
                z -= (.122 if wolf else .084)*(z-pivot[2])
            if wolf:
                # The reference wolves stand taller through the shoulder.
                # Preserve the toe contact and the entire hock bend.
                y += (.076 if m.name == 'wolf' else .057)*np.clip((y-.052)/.362,0,1)
                z *= .924 if m.name == 'dire-wolf' else .898
            if horse:
                y += .039*np.clip((y-.077)/.343,0,1)
                z *= .934
        elif horned or stone:
            if bone == 'Fist':
                elbow = pivot+v(.006,-.342,.107*s)
                palm = v(.413-.051*s,.184 if stone else .115,elbow[2]-.03*s)
                # Reduce the boxing-glove silhouette. Narrow the carpus and
                # draw the knuckles in under the forearm on the weight-bearing pair.
                line = np.clip((y-elbow[1])/.342,0,1)
                lower = np.clip((elbow[1]-y)/(elbow[1]-palm[1]),0,1)
                centre = elbow[2]+line*(pivot[2]-elbow[2])+lower*(palm[2]-elbow[2])
                pinch = (.116 if stone else .16)+.133*peak(y,elbow[1],.116)
                z -= (z-centre)*pinch
                x -= (x-pivot[0])*.147*peak(y,pivot[1]-.153,.179)
                x -= (x-palm[0])*.176*peak(y,palm[1],.135)
                if horned:
                    y -= .001*np.clip((.27-y)/.202,0,1)
            elif bone in ('Body','Spine'):
                z *= 1-.115*peak(y,.512,.127)
                x -= .061*peak(x,.021,.214)*peak(y,.816,.212)
                y += (.047 if horned else .018)*peak(x,-.066,.242)*peak(y,.911,.159)
            else:
                z -= .137*(z-pivot[2])
        elif bone in ('Thigh','Shin','Hoof','Spine','Body'):
            if bone in ('Thigh','Shin','Hoof'):
                # Keep the opposing weight shift, taper the crook of the knee
                # and the junction of the calf with the Achilles tendon.
                knee = pivots['Shin_'+side]
                ankle = pivots['Hoof_'+side]
                hip = pivots['Thigh_'+side]
                above = np.clip((y-knee[1])/(hip[1]-knee[1]),0,1)
                below = np.clip((knee[1]-y)/(knee[1]-ankle[1]),0,1)
                taper = (.235 if rake else .139 if witch else .092)+.08*peak(y,.129,.054)
                for a, column in ((x,0),(z,2)):
                    axis = knee[column]+above*(hip[column]-knee[column])+below*(ankle[column]-knee[column])
                    a -= taper*(a-axis)
                if witch:
                    z *= .878
            else:
                taper = (.216 if rake else .148 if witch else .109)*peak(y,.726,.15)
                z *= 1-taper
                x -= (x+.021)*taper
                if witch:
                    z *= 1-.085*peak(y,.951,.14)
                    x *= 1-.145*peak(y,.941,.105)
                if rake or pit:
                    z *= 1-.169*peak(y,.928,.148)
            if witch or devil:
                y += (.053 if witch else .035)*np.clip((y-.082)/.421,0,1)*np.clip((.913-y)/.379,0,1)
        elif bone in ('UpperArm','Cast'):
            elbow = pivots[('Grip_' if bone == 'Cast' else 'Elbow_')+side]
            axis = np.clip((pivot[1]-y)/(pivot[1]-elbow[1]),0,1)
            taper = (.22 if rake else .141 if witch or pit else .074)*peak(y,pivot[1]-.114,.139)
            for a, column in ((x,0),(z,2)):
                a -= taper*(a-pivot[column]-axis*(elbow[column]-pivot[column]))
        p[selected] = q
    m.xyz = list(p)


def radial(d, across):
    p = across-d*np.dot(d, across)
    if np.linalg.norm(p) < .001:
        p = np.cross(d, Z if abs(d[2]) < .9 else Y)
    return unit(p)


def close(m, start, n):
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def spline(points, t):
    u = t*(len(points)-1)
    k = min(int(u), len(points)-2)
    f = u-k
    a, b = points[k:k+2]
    d0 = (b-points[k-1])*.5 if k else b-a
    d1 = (points[k+2]-a)*.5 if k+2 < len(points) else b-a
    return a+(b-a)*f*f*(3-2*f)+f*(1-f)*((1-f)*d0-f*d1)


def curve(m, bone, path, radii, tones, finish, n=10, depth=1, across=Z, steps=3, ribs=0, fibres=False, enamel=False):
    """Transport a changing oval section along a spine. Horn ridges taper at the point."""
    paint = [colour(c) for c in tones]
    count = (len(path)-1)*steps
    start = len(m.xyz)
    for k in range(count+1):
        t = k/count
        point = spline(path, t)
        tangent = unit(spline(path, min(1, t+.001))-spline(path, max(0, t-.001)))
        across = radial(tangent, across)
        b = np.cross(tangent, across)
        r = max(.00026, spline(radii, t))
        pigment = np.clip(spline(paint, t), .001, 1)
        for i in range(n):
            a = tau*i/n
            scale = 1.

            if fibres:
                # A rolled edge descends obliquely to the insertion. Three
                # bundles twist into a common cord as the tendon flattens.
                u = a + .63*t + .14*sin(4*t+a)
                flex = sin(.5*tau*t)
                sulcus = (.5+.5*cos(3*u+.37*sin(5*t)))**6
                stria = sin(9*u+1.3*sin(6*t))*.014
                scale = 1 + flex*(.069*sin(2*u)-.122*sulcus+stria)
                scale += .22*cos(2*u)*(1-flex)**2
                tone = pigment*(.84+.24*flex-.21*flex*sulcus+stria*4)
            elif ribs:
                # Older layers grow wider towards the poll, with short
                # diagonal furrows and a sharp raised step on the distal lip.
                u = ribs*tau*(.89*t+.11*t*t)+.62*sin(3*a+5*t)+.17*sin(9*a+8*t)
                notch = (.5+.5*cos(u))**3*(1-t*t)
                lip = (.5+.5*cos(u-1.6))**4*(1-t*t)
                flute = sin(7*a+.83*sin(5*t))+.39*cos(14*a-3*t)
                scale = 1-.126*notch+.05*lip+.036*flute
                tone = pigment*(1-.46*notch+.18*lip+.073*flute)
            elif enamel:
                fold = (.5+.5*cos(4*a+1.3*t))**3
                scale = 1-.057*fold+.085*cos(2*a)*t
                tone = pigment*(1-.144*fold+.065*sin(a+t))
            else:
                tone = pigment
            m.point(bone, point+scale*r*(depth*cos(a)*across+sin(a)*b), tone, finish)
        if k:
            m.join(start+n*(k-1), n)
    close(m, start, n)


def horn(m, bone, path, radii, dark, tip, depth=1, ribs=12):
    colours = [dark]+[tip]*(len(path)-1)
    if ribs>=22:
        colours = [dark]+['826044' if i%3 else 'a77a57' for i in range(len(path)-2)]+['c5a176']
        for sign in SIDES:
            ridge = [p+sign*Z*r*.97 for p,r in zip(path,radii)]
            curve(m,bone,ridge,np.maximum(.0004,.051*np.asarray(radii)),colours,
                  HIDE,6,across=Y,steps=2)
    flutes, rings = ((64,11) if ribs>=22 else (36,8) if ribs>=8 else (26,6))
    curve(m, bone, path, radii, colours, HIDE, flutes, depth, Z,
          max(4, round(ribs*rings/(len(path)-1))), ribs)


def knot(m, bone, p, size, tint, finish=FLESH, n=14):
    a, h, b = size
    m.loft(bone, tint, [(p+h*sin(t)*Y, a*cos(t), b*cos(t))
                        for t in (-1.46, -1.05, -.59, 0, .59, 1.05, 1.46)], n, finish)


def muscle(m, bone, a, peak, end, size, tint, depth=1, finish=FLESH, across=Z):
    """An asymmetrical belly running into the tendon at either end."""
    if m.name.startswith('horned-') or m.name in ('juggernaut','ravager'):
        sides, steps = 38, 8
    elif m.name in ('hell-charger','nightmare','hell-hound'):
        sides, steps = 36, 7
    elif m.name in ('wolf', 'dire-wolf'):
        sides, steps = 20, 4
    elif m.name in ('tormentor','lacerator') or m.name.startswith('pit-'):
        sides, steps = 30, 6
    else:
        sides, steps = 32, 6
    curve(m, bone, [a, .37*a+.63*peak, peak, .46*peak+.54*end, end],
          [size*.16, size*.84, size, size*.65, size*.092], [tint]*5,
          finish, sides, depth, across, steps, fibres=True)


def ring(m, bone, p, r, tint, normal=Z, along=Y, stretch=1., segments=22, wire=.24):
    along = unit(along)
    normal = radial(along, normal)
    other = np.cross(normal, along)
    first = len(m.xyz)
    for i in range(segments):
        x, y = cos(tau*i/segments), sin(tau*i/segments)
        c = p+r*(stretch*x*along+y*other)
        d = unit(x*along+stretch*y*other)
        for j in range(8):
            m.point(bone, c+r*wire*(d*cos(tau*j/8)+normal*sin(tau*j/8)), tint, METAL)
    for i in range(segments):
        a = first+i*8
        b = first+(i+1)%segments*8
        for j in range(8):
            k = (j+1)%8
            m.tris.extend([(a+j, b+j, a+k), (b+j, b+k, a+k)])


def chain(m, bone, path, count, radius, tint, other=None):
    for i in range(count):
        t = i/(count-1)
        p = spline(path, t)
        d = unit(spline(path, min(t+.01, 1))-spline(path, max(t-.01, 0)))
        normal = radial(d, Z)
        if i%2:
            normal = np.cross(normal, d)
        b = blend(bone, other, t) if other is not None else bone
        ring(m, b, p, radius, tint, normal, d, 1.36, 12, .31)


def fire(m, bone, p, h):
    for j in range(5):
        a = tau*j/5
        side = v(cos(a), 0, sin(a))
        q = p+side*h*.105
        curve(m, bone, [q-.037*h*Y, q+h*(.21*Y+.11*side),
                        q+h*(.43*Y-.08*X), q+h*(.57*Y+.14*side-.09*X),
                        q+h*(Y*(.84+.16*cos(j*1.7))+.22*side-.245*X)],
              h*np.array([.096, .154, .102, .058, .003]),
              [EMBER, HOT, FIRE, EMBER, 'b5291c'], LIGHT, 6, .48, side, 2)


def seam(m, bone, a, b, normal, radius):
    """Jagged, branching vein with a fine hot centre inside a dark rim."""
    q = np.cross(normal, b-a)
    points = [a+(b-a)*t+q*.079*sin(19*t+.64) for t in np.linspace(0, 1, 8)]
    for i, (p, end) in enumerate(zip(points, points[1:])):
        m.vane(bone, p-.011*(b-a), end+.011*(b-a), radius*2.7,
               normal, '9e2217', EMBER, FLESH, .31)
        m.vane(bone, p+normal*radius, end+normal*radius, radius,
               normal, EMBER, FIRE if i%2 else HOT, LIGHT, .26)
        if i in (2, 5):
            m.vane(bone, p, p+q*(.24 if i==2 else -.273)+.05*(b-a),
                   radius*.69, normal, FIRE, EMBER, LIGHT, .23)


def lock(m, bone, root, tip, width, tint, edge, normal, wave=0):
    """A tapered clump with a parting ridge and two darker furrows."""
    normal = radial(unit(tip-root), normal)
    side = unit(np.cross(tip-root, normal))
    start = len(m.xyz)
    pigment = colour(tint)
    light = colour(edge)
    # Offset the guard hairs from the undercoat and split the centre
    # along the grain. Different lengths break up regular rows on the flanks.
    canine = m.name in ('wolf', 'dire-wolf')
    n, rows = (12,8) if canine else (8,6)
    phase = float(root @ v(101,77,189))
    if canine:
        tip = tip + width*(.36*sin(phase)*side+.38*cos(phase*3)*normal)
    for i in range(rows):
        t = i/(rows-1)
        p = (root+t*(tip-root)+normal*width*(.72*sin(3*t)+.26*t)
             +side*width*wave*sin(t*5))
        r = width*spline([.55, .91, 1., .74, .41, .024], t)
        for j in range(n):
            a = j*tau/n
            x = sin(a)
            strand = cos(7*x + .84*sin(4*t+phase))
            y = cos(a)*(.44+.14*strand)
            offset = (.13*x*t*t*sin(phase+2*x)) if canine else 0
            paint = (pigment*(1-t)+light*t)*(.81+.22*strand)
            m.point(bone,p+r*(x*side+y*normal)+offset*(tip-root),paint,FUR)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)


def strands(m, bone, path, width, dark, tone, glint, normal, count):
    """Wind-swept asymmetric wisps along a thicker lock or crest."""
    across = radial(unit(path[-1]-path[0]),normal)
    transverse = unit(np.cross(path[-1]-path[0],across))
    t = np.linspace(0,1,len(path))
    for j in range(count):
        a = j*2.399
        offset = (.91*cos(a)*across+.81*sin(a)*transverse)*width
        pts = [p+(.47+sin(u*2.3))*offset
               +width*.37*sin(u*8+a)*transverse
               +u*u*.18*sin(a)*(path[-1]-path[0]) for u,p in zip(t,path)]
        curve(m,bone,pts,np.maximum(.0004,width*(.12+.053*np.sin(5*t))*np.sqrt(1-t)),
              [dark,tone,glint if j%3!=2 else tone],FUR,6,.71,across,2)


def eye(m, bone, centre, normal, width, base, iris, slit=False):
    """A recessed almond with separate rim, iris, pupil and catchlight."""
    n = unit(normal)
    up = radial(n, Y)
    w = np.cross(up, n)
    u = w if w[0] > 0 else -w
    def at(x, y, z):
        height = .825
        return centre+width*(x*u+(height*y-.134*x)*up+z*n)
    for t in SIDES:
        path = [at(x, t*h, z) for x, h, z in
                [(-1.25, .043, -.08), (-.69, .41, .034), (0, .49, .106),
                 (.58, .36, .061), (1.09, .033, -.09)]]
        curve(m, bone, path, width*np.array([.14, .21, .19, .143, .039]),
              [base, base, SHADOW, SHADOW, base], FLESH, 9, 1, n, 2)
        # A thin wet margin and converging angular folds hug the orbital rim.
        for j in range(3):
            lift = (.53+.18*j)*t
            pts = [at(x,lift*h,z-.047*j) for x,h,z in [
                (-1.38-.12*j,.34,-.24),(-.83, .77, .09),(-.35,1,.16),
                (.26,.92,.13),(.81,.55,.06),(1.2,.23,-.21)]]
            curve(m,bone,pts,width*np.array([.013,.09,.11,.08,.063,.017]),
                  [base,SHADOW if j==0 else base,base,base],FLESH,11,.66,n,4)
    for x, y, z, h, length, tint, finish in (
            (0, 0, -.046, .511, 1.069, SHADOW, HIDE),
            (.06, 0, .105, .38, .79, iris, LIGHT),
            (.25, 0, .245, .342, .096 if slit else .251, SHADOW, HIDE),
            (.05, .157, .336, .078, .085, IVORY, LIGHT)):
        p = at(x, y, z)
        m.loft(bone, tint, [(p+width*shift*n, width*length*r, width*h*r)
                            for shift, r in ((-.23, .79), (-.05, 1), (.061, .79), (.12, .34))],
               16, finish, n, u)


def ear(m, bone, a, tip, normal, w, coat, inner):
    axis = unit(tip-a)
    n = radial(axis, normal)
    u = np.cross(axis, n)
    centre = (a+tip)*.5
    m.loft(bone, coat, [(a-.11*w*axis, w*.64, w*.48), (a+.33*w*axis, w, w*.53),
                        (centre, w*.77, w*.44), (tip-.29*w*axis, w*.34, w*.23),
                        (tip, .001, .001)], 16, FUR, axis, u, smooth=3)
    m.vane(bone, a+.42*w*n, tip-.1*w*axis+.14*w*n, w*.66, n, inner, SHADOW, HIDE, .35)
    for s in SIDES:
        curve(m, bone, [a+w*(s*.76*u+.25*n), centre+w*(s*.61*u+.31*n), tip],
              w*np.array([.27, .14, .024]), [coat, coat, inner], FUR, 9)


def tooth(m, bone, a, end, radius, tint=IVORY):
    # A stained cervical shoulder and translucent-looking enamel point.
    span = end-a
    path = [a-.091*span,a+.14*span+.13*radius*X,
            a+.43*span+.39*radius*X,a+.72*span+.34*radius*X,end]
    curve(m,bone,path,[radius*.81,radius,radius*.73,radius*.41,.0005],
          ['663022','b78456','d4b68c',tint,tint],HIDE,16,.83,steps=3,enamel=True)


def flyaways(m,bone,path,phase,width,count,ember):
    """Wind a fine second layer of differently curled hair over the mane and switch."""
    direction = unit(path[-1]-path[0])
    out = radial(direction,Z)
    up = np.cross(direction,out)
    for i in range(count):
        theta = phase+2.399*i
        points = []
        for j,q in enumerate(path):
            t = j/(len(path)-1)
            offset = (.91*cos(theta+1.9*t)+.47*sin(11*t+theta))*out
            offset += (.99*sin(theta+1.9*t)+.55*cos(13*t+phase))*up
            # A tousled edge at the tips where shorter hairs curl free.
            tip = t**3*(.16*cos(4.1*theta)-.054)*(path[-1]-path[0])
            points.append(q+width*(.32+t)*offset+tip)
        tint = [COAL,'413433','524144',COAL,'695654']
        if ember and i==0:
            tint = [COAL,WINE,'b63512',EMBER,FIRE]
        curve(m,bone,points,[.0029,.0047,.004,.0021,.00038],tint,FUR,7,.54,out,3)


def charger_leg(m, leg, shank, hip, knee, ankle, front, coat, s, wild):
    out = s*Z
    knee_bend = -.032 if front else .084
    # Extensor and flexor on either side of the cannon, with the fetlock below.
    for i in SIDES:
        m.loft(shank, coat, [(ankle+.027*i*X, .011, .018),
                             ((ankle+knee)/2+.023*i*X, .007, .01),
                             (knee+.028*i*X, .016, .017)], 12, FUR, knee-ankle, Z, smooth=3)
        root = hip+v(.054*i, .093, .032*s)
        muscle(m, leg, root, hip+v(knee_bend*.51+.047*i, -.049, .072*s),
               knee+v(.019*i, .017, .024*s), .064 if front else .079, coat, .58, FUR)
    knot(m, leg, knee+.009*out, (.043, .048, .038), '443335', FUR)
    base = ankle+v(.037,-.073)
    m.loft(shank, COAL, [(base, .06, .048, EMBER), (base+.013*Y, .062, .05, '794133'),
                          (base+.029*Y-.007*X, .057, .046),
                          (ankle-.016*Y, .043, .037, '59423e'),
                          (ankle+.009*Y, .037, .033, coat)], 24, HIDE, smooth=3)
    # Dished coronet band fading into the hoof wall and fine feathering.
    m.loft(shank,COAL,[(base-.002*X+h*Y,r,.814*r,paint) for h,r,paint in
              ((.003,.061,COAL),(.005,.063,EMBER),(.009,.064,'bd5830'),
               (.013,.062,'593f39'),(.017,.059,COAL))],28,HIDE)
    # A ribbed horn wall inset under the coronet. Dark outer flutes
    # taper into heated laminae above the ground-contact line.
    for i in range(20):
        t = i*tau/20
        d = v(cos(t),0,.814*sin(t))
        p = base+.061*d+.007*Y
        curve(m,shank,[p,p+.012*Y-.003*X-.001*d,p+.026*Y-.008*X-.006*d,
                       p+.044*Y-.025*X-.012*d],[.0014,.0027,.002,.0005],
              [FIRE if wild else EMBER,'704233',SLATE,COAL],HIDE,7,.62,d,3)
    for i in range(28):
        t = i*tau/28
        n = v(cos(t),0,sin(t))
        a = ankle+.03*n+.02*Y
        b = a+.011*n-.037*Y
        c = b+.016*n-.029*Y-.008*X
        strands(m,shank,[a,b,c],.008,coat,'443537','655248',n,2)
    for i in range(8):
        d = X*cos(tau*i/8)+Z*sin(tau*i/8)
        p = base+v(.054*d[0], .01, .047*d[2])
        m.vane(shank, p, p+.029*Y+.004*d-.006*X, .004, d, EMBER, FIRE, LIGHT, .33)
        a = ankle+.03*d
        lock(m, shank, a+.016*Y, a+.019*d-.031*Y, .012, coat, SLATE, d)


def charger(m, neck, skull, jaw, tail, coat, wild):
    for s in SIDES:
        out = s*Z
        eye(m, skull, v(.514, .946, .087*s), v(.47, .12, s), .0195, COAL, EMBER, True)
        curve(m, skull, [v(.557,.929,.067*s),v(.527,.958,.085*s),
                          v(.488,.973,.094*s),v(.442,.993,.089*s)],
              [.005,.009,.014,.003], [coat,'534747',coat,COAL], FUR, 14)
        curve(m, skull, [v(.526,.923,.083*s),v(.513,.93,.091*s),
                          v(.493,.944,.093*s),v(.484,.955,.091*s)],
              [.002,.004,.004,.002],[coat,'564846',coat,COAL],HIDE,12)
        ear(m, skull, v(.381, 1.019, .064*s), v(.329, 1.153, .093*s),
            X+.5*out, .036, coat, '604446')
        # Deep, flared nostrils with soft rolled lips and a raised nasal ridge.
        n = unit(v(.8, .26, s))
        p = v(.644, .798, .059*s)
        ring(m, skull, p, .013, SLATE, n, v(-.7, 1), 1.34, 20, .39)
        knot(m, skull, p, (.014, .016, .011), SHADOW, HIDE)
        muscle(m, skull, v(.489, .997, .075*s), v(.563, .875, .061*s),
               p-.016*X, .014, '483b39', .71, FUR)
        muscle(m, skull, v(.413, .995, .081*s), v(.464, .927, .089*s),
               v(.506, .818, .055*s), .046, coat, .62, FUR)
        curve(m, jaw, [v(.508,.817,.063*s), v(.561,.763,.058*s), v(.607,.732,.047*s)],
              [.005, .006, .004], [SHADOW, WINE, SLATE], HIDE, 12)
        # Lower lip, soft nostril wings and the rolled upper margin.
        curve(m,skull,[v(.606,.777,.054*s),v(.642,.782,.068*s),
                       v(.661,.806,.061*s),v(.649,.829,.047*s),v(.622,.85,.042*s)],
              [.004,.007,.008,.006,.003],[coat,SLATE,coat,'514448',coat],HIDE,12)
        curve(m,jaw,[v(.52,.793,.045*s),v(.567,.752,.059*s),
                     v(.599,.732,.055*s),v(.626,.734,.024*s)],
              [.004,.009,.012,.008],[coat,'433435',coat,COAL],HIDE,12)
        for i in range(7):
            a = v(.593+.009*i,.769+.007*sin(i*1.9),(.061-.003*i)*s)
            curve(m,skull,[a,a+v(.012,-.003,.009*s),
                           a+v(.041,-.021+.009*cos(i),.023*s)],
                  [.0014,.001,.0004],[SLATE,COAL,ASH],FUR,5,steps=2)
        # Part the forelock at the poll. Curve over the brow, tapering at
        # the outer canthus so the eyes remain visible from a combat angle.
        for i in range(13):
            t = i/13
            a = v(.381+.036*t,1.036,.051*t*s)
            path = [a,a+v(.026,.034,.013*s),v(.464,1.059,(.017+.054*t)*s),
                    v(.498,1.006,(.032+.046*t)*s),
                    v(.543-.066*t,.932+.042*t+.026*cos(i),(.067+.028*t)*s)]
            curve(m,skull,path,[.008,.012,.013,.008,.0006],
                  [COAL,'43383b',COAL,'574141',COAL],FUR,9,.53,Z,3)
            strands(m,skull,path,.011,COAL,'453d40',SLATE,out,3)
        if wild:
            for i in range(4):
                a = v(.588-.016*i, .746+.018*i, s*.053)
                tooth(m, skull, a, a-v(.01, .039), .008)
        for i in range(4):
            a = v(.391-.029*i, .95, .073*s)
            b = v(.333-.052*i, .746, .122*s)
            muscle(m, neck, a, b, v(.228-.031*i, .528, .126*s), .036, coat, .46, FUR)
        for i in range(6):
            a = v(.192-.035*i, .657, .124*s)
            muscle(m, 0, a, a+v(-.082, -.132, .044*s), a+v(-.109, -.225, -.038*s),
                   .038, coat, .41, FUR)
        for i in range(37):
            t = i/36
            root = v(.373-.232*t, 1.021-.265*t, s*(.04+.04*sin(t*2)))
            h = .073*cos(i*2.02)
            path = [root, root+v(-.11, .069, .059*s), root+v(-.207, .036+h*.4, .115*s),
                    root+v(-.293+.065*sin(i), -.049+h, .139*s),
                    root+v(-.369+.08*sin(i), -.12+h, (.133-.032*cos(i))*s)]
            curve(m, neck, path, [.012, .021, .016, .011, .0006],
                  [COAL, '473838', COAL, '312429', FIRE if wild and i%7==0 else SLATE],
                  FUR, 8, .44, Z, 2)
            flyaways(m,neck,path,i*.97,.029,2 if wild else 3,wild and i%6==0)
            strands(m,neck,path,.021,COAL,'514048',
                    FIRE if wild and i%7==0 else '766063',out,4)
        if wild:
            for x in (-.31, .213):
                for j in range(3):
                    # An overlapping arched lame with gilded turned lip.
                    # Wrap the croup and shoulder rather than floating a
                    # flat strip of metal across the leg.
                    start = len(m.xyz)
                    profile = [(-.009,-.008,COAL),(-.003,0,BRONZE),
                               (.001,.005,GOLD),(.007,.005,'d5a25e'),
                               (.012,.001,'63381c'),(.016,0,COAL),
                               (.024,.003,'59423c'),(.052,.009,'745649'),
                               (.061,.006,'4d3936'),(.079,.001,'2e2429')]
                    for i,t in enumerate(np.linspace(-.19,3.33,37)):
                        span = (.157-.012*j)*cos(t)
                        arch = .123*sin(t)
                        for height,lip,tint in profile:
                            p = v(x-.011*j+span*(1-.79*height),.435+.061*j+arch+height,
                                  s*(.173+.014*j+.059*sin(t)+lip+.014*cos(3*t)))
                            m.point(0,p,tint,INLAY)
                        if i:
                            for k in range(len(profile)-1):
                                a = start+(i-1)*len(profile)+k
                                b = a+len(profile)
                                faces = [(a,b,a+1),(b,b+1,a+1)]
                                m.tris.extend(faces if s<0 else [f[::-1] for f in faces])
                    for i in range(2,36,4):
                        p = m.xyz[start+10*i+7]
                        q = m.xyz[start+10*i+3]
                        m.tube(0,BRONZE,p,p+.007*out,.007,.005,9,METAL)
                        m.vane(0,q+.003*out,p+.008*out,.008,out,BRONZE,'d6a461',INLAY,.58)
                # Raised gilt arcs separate the sections of the breastplate.
                if x>0:
                    for j in range(3):
                        path = [v(.255,.642-.055*j,.176*s),v(.338,.625-.053*j,.146*s),
                                v(.413,.604-.051*j,.089*s),v(.441,.557-.045*j,0)]
                        curve(m,0,path,[.037,.042,.036,.03],
                              [COAL,'58413c','422e28',SLATE],INLAY,14,.49,across=X)
                        curve(m,0,[q+v(.015,-.031,.006*s) for q in path],
                              [.005,.007,.006,.003],[BRONZE,GOLD,COPPER,BRONZE],INLAY,9)
                    for j in range(5):
                        a = v(.221+.032*j,.605+.066*j,(.131-.014*j)*s)
                        b = a+v(.088,.032,.016*s)
                        c = a+v(.116,.059,-.012*s)
                        curve(m,neck,[a,b,c],[.052,.043,.006],
                              ['513939',COAL,'7b604d'],INLAY,14,.58,across=out)
                        curve(m,neck,[a+.044*Y,b+.04*Y,c],[.006,.007,.002],
                              [BRONZE,'dbaf6d',GOLD],INLAY,9)
                for j in range(3):
                    a = v(x-.011*j, .435+.061*j, (.155+.015*j)*s)
                    for i in range(9):
                        t = tau*(i+.58)/18
                        p = a+(.157-.012*j)*cos(t)*X+.125*sin(t)*Y+(.021+.058*sin(t))*out
                        knot(m, 0, p, (.006, .006, .007), COPPER, INLAY, 9)
                for i in range(3):
                    a = v(x+.088*(i-1), .683, .217*s)
                    horn(m, 0, [a, a+v(-.013,.051,.035*s), a+v(-.068,.132,.066*s)],
                         [.023, .017, .001], BRONZE, GOLD, ribs=4)
        else:
            for j in range(20):
                f = j/20
                a = v(.373-.163*f,1.016-.16*f,.029*s)
                path = [a,a+v(-.099,.091,.077*s),a+v(-.217,.073,.116*s),
                        a+v(-.329,-.077+.064*sin(j),.158*s),
                        a+v(-.431+.04*cos(j),-.165+.067*sin(j),.143*s)]
                strands(m,neck,path,.024,COAL,'554545','745954',out,5)
    for i in range(56):
        a = tau*i/56
        p = v(-.396, .636, .042*sin(a))
        h = cos(7*a)
        path = [p, v(-.538, .568+.076*cos(a), .099*sin(a)),
                        v(-.642+.062*cos(a), .423+.061*h, .097*sin(a)),
                        v(-.677+.086*cos(a), .277+.038*h, .091*sin(a)),
                        v(-.739+.083*cos(a), .164+.055*h, .081*sin(a)),
                        v(-.823+.057*cos(a), .104+.067*h, .057*sin(a))]
        flyaways(m,tail,path,a,.031,5 if wild else 7,wild and i%7==0)
        curve(m, tail, path,
              [.021, .026, .019, .017, .014, .001],
              [COAL, '403435', COAL, SLATE, WINE if wild else COAL,
               FIRE if wild and i%3==0 else '44353a'], FUR, 8, .47, Z, 2)


def shard(m, bone, a, end, normal, width, hot=False):
    """Fractured tile with a low red reflection under the overlapping edge."""
    axis = unit(end-a)
    normal = radial(axis, normal)
    u = np.cross(normal, axis)
    # Faceted lower flanges, tapering into an obsidian keel. Offset the
    # two bordering chips independently to avoid a repetitive scale pattern.
    for sign in SIDES:
        side = sign*u*width
        path = [a+.24*side,.74*a+.26*end+.78*side+.31*width*normal,
                .45*a+.55*end+.61*side+.58*width*normal,
                .19*a+.81*end+.23*side+.62*width*normal,end+.47*width*normal]
        curve(m,bone,path,width*np.array([.112,.135,.086,.057,.006]),
              ['4c302d','694234','382c31','64423a','a07958'],BASALT,7,.54,normal,2)
    # Grow a thin broken stone shelf from the skin. The central keel
    # ruptures a pair of flaking laminae. Small cracks follow the grain.
    if m.name == 'hell-hound':
        n, rows = 36, 20
    elif m.name == 'cerberus':
        n, rows = 20, 13
    else:
        n, rows = 28, 17
    start = len(m.xyz)
    phase = float(a @ v(12,53,39))
    base = [colour(c) for c in (WINE,'301f24','362a30',COAL,'724938')]
    for j in range(rows):
        t = j/(rows-1)
        p = a+(end-a)*t+normal*width*spline([0,.21,.49,.41],t)
        w = max(.0012,width*spline([.41,.84,.83,.57,.239,.018],t))
        h = max(.00084,width*spline([.13,.37,.31,.013],t))
        col = spline(base,t)
        for i in range(n):
            angle = tau*i/n
            x, y = cos(angle), sin(angle)
            keel = max(0,y)**21
            notch = (.5+.5*cos(9*angle+phase+2.6*t))**4
            fault = (.5+.5*cos(15*t+4*abs(x)+phase+.43*sin(9*angle)))**6
            r = 1+.43*keel-.115*notch-.11*fault
            paint = col*(.97+.51*keel-.34*fault+.19*sin(8*angle+phase))
            m.point(bone,p+w*x*u*(1-.092*fault)+h*y*r*normal,paint,BASALT)
        if j:
            m.join(start+n*(j-1),n)
    # The fractured profile is concave. A centre fan avoids slivers
    # crossing the tip and keeps the normals stable as the arm flexes.
    for ring_start,centre in ((start,a),(start+(rows-1)*n,p)):
        c = m.point(bone,centre,COAL,BASALT)
        for i in range(n):
            l, r = ring_start+i,ring_start+(i+1)%n
            m.tris.append((c,r,l) if ring_start==start else (c,l,r))
    if hot:
        seam(m, bone, .83*a+.17*end+.49*width*normal,
             .26*a+.74*end+.78*width*normal, normal, width*.047)


def pit_tail(m,bone,path,skin):
    """Counter-curved scutes around the spiked, articulated pit demon tail."""
    hot = m.name=='pit-lord'
    radii = [.122,.099,.075,.058,.046,.032]
    curve(m,bone,path,radii,[skin,skin,WINE if hot else skin,COAL,SLATE,COAL],
          FLESH,30,.97,Z,10, fibres=True)
    for i in range(12):
        t = .064+.074*i
        p = spline(path,t)
        r = spline(radii,t)
        axis = unit(spline(path,t+.006)-spline(path,t-.006))
        normal = radial(axis,Z)
        crest = np.cross(axis,normal)
        for side in SIDES:
            out = .68*crest+side*.74*normal
            a = p+.81*r*out
            b = spline(path,t+.091)+1.08*r*out
            shard(m,bone,a,b,out,.57*r,hot and i%2==0)
        a = p+.84*r*crest
        curve(m,bone,[a,a+r*(.52*axis+.72*crest),a+r*(1.21*axis+.97*crest)],
              [.47*r,.31*r,.0009],[COAL,'604539',EMBER if hot else SLATE],
              BASALT,14,.77,normal,5)
    tip = path[-1]
    curve(m,bone,[tip-.052*Y,tip,tip+v(.025,.069,.021),tip+v(.086,.124,.041)],
          [.035,.051,.041,.001],[SLATE,COAL,EMBER if hot else ASH,FIRE if hot else COAL],
          BASALT,24,.47,Z,7)


def canine(m, tail, coat, saddle, ruff, wolf, dire, triple, lift):
    # Feather coat colours in separate layers around the rib basket. Leave
    # the underside off-white on the timber wolf and charcoal on the dire wolf.
    for s in SIDES:
        if wolf:
            for i in range(13):
                x = .308-.055*i
                weight = (.85 if i in (0,1) else 1) if i < 7 else .72
                for j in range(11):
                    a = .239*j+.047*sin(2.4*i)
                    d = v(0, cos(a), s*sin(a))
                    origin = v(x, .464+lift*max(0,1-i*.1))
                    p = origin+(.198+lift)*weight*d
                    end = p+v(-.102-.032*sin(1.7*i+2*j), .035*cos(a)-.05,
                              s*(.015+.025*sin(i*.46+j)))
                    # Close-lying guard coat over the shoulder and flanks.
                    end = p+.83*(end-p)
                    lock(m,0,p-.021*d,end,.026+.005*cos(i+j),
                         saddle if j<5 else coat,ruff if j>6 or i<3 else coat,d,.26)
                    strands(m,0,[p-.008*d,.56*p+.44*end+.018*d,end+.003*d],
                            .017,saddle,coat,ruff,d,1)
        else:
            for i in range(7):
                p = v(.281-.103*i, .589+lift-.013*i, s*(.094+lift-.003*i))
                for j in range(3):
                    d = unit(v(0,.945-.36*j,s*(.42+.26*j)))
                    a = p+v(.037*j,.018-.064*j,.037*s*j)
                    shard(m, 0, a, a+v(-.174,.062-.021*j,.049*s), d, .074, i%2==0)
    if wolf:
        for i in range(49):
            t = i/49
            a = i*2.39
            d = v(-.7*cos(a), .7*cos(a), sin(a))
            root = v(-.415-.261*t, .505-.265*t)+.039*d
            end = root+v(-.149-.049*sin(t*9), -.161+.05*sin(i))+.049*d
            lock(m, tail, root, end, .043, saddle, coat if i%3 else ruff, d, .43)
    else:
        if not triple:
            for i in range(10):
                a = v(.294-.059*i,.642-.004*i)
                tip = a+v(-.094,.12+.041*cos(i*.62))
                curve(m,0,[a-.061*Y,a,tip+.034*X-.054*Y,tip],
                      [.041,.057,.032,.001],[WINE,COAL,'48383a',SLATE],
                      BASALT,20,.61,Z,6,enamel=True)
        for i in range(8):
            a = i*.41
            p = v(-.532-.144*sin(a), .641-.148*cos(a))
            d = v(-sin(a), -cos(a))
            shard(m, tail, p, p+v(-.053*cos(a), .053*sin(a))+.044*d, d, .019, triple)


def dog_leg(m, leg, shank, hip, knee, ankle, paw, coat, front, s, wolf):
    outside = s*Z
    # A bent thigh and separate Achilles run into a planted metapodial pad.
    for i in SIDES:
        p = .58*hip+.42*knee+v(-.046 if front else .083, .013, .055*s)
        muscle(m, leg, hip+v(.074*i, .07, .034*s), p+.036*i*X,
               knee+v(.023*i, .042, .027*s), .05 if front else .061, coat, .58, FUR)
        muscle(m, shank, knee+v(.021*i,.01,.029*s), (knee+ankle)*.5+v(.024*i,0,.026*s),
               ankle+v(.021*i,.009,.038*s), .019, paw, .55, FUR)
    knot(m, shank, ankle+v(.034,.001), (.091, .054, .081), paw, FUR, 20)
    for i in range(4):
        x = i-1.5
        p = ankle+v(.101-.017*abs(x), -.017, .042*x)
        m.loft(shank, paw, [(p-.036*Y, .043, .023, SHADOW),
                            (p-.012*Y, .054, .025), (p+.014*Y, .053, .026),
                            (p-.025*X+.04*Y, .036, .021),
                            (p-.049*X+.046*Y, .021, .016)], 14, FUR, smooth=3)
        size = .91 if wolf else 1.24
        claw_path = [p+.028*X,p+v(.045,.015,.006*x),p+v(.066,.011,.008*x),
                     p+v(.081,-.008,.011*x),p+v(.091,-.033,.013*x)]
        curve(m,shank,claw_path,size*np.array([.017,.016,.012,.008,.0006]),
              [COAL,SLATE,'88766a' if wolf else '5d3d37',SHADOW,'ac9378'],HIDE,14,.77)
        for side in SIDES:
            curve(m,shank,[p+v(.013,.029,.016*side),p+v(.042,.019,.013*side),
                           p+v(.052,.006,.014*side)],
                  [.004,.006,.003],[paw,coat,COAL],FUR if wolf else HIDE,7)
        if wolf:
            for j in range(3):
                a = p+v(-.047,.042,.012*j-.014)
                lock(m, shank, a, a+v(.075,-.022,.003*sin(j)),
                     .009, paw, '8e7c68', Y, .34)
        else:
            seam(m, shank, p+v(-.043,.044), p+v(.04,.018), Y, .003)
    if wolf:
        for i in range(11):
            t = i/12
            a = hip+(knee-hip)*t+v(.067*sin(t*tau*.5) if not front else -.024,
                                   0, (.081-.032*t)*s)
            for j in (-1, 0, 1):
                root = a+.034*j*X
                lock(m, leg, root, root+v(-.062-.013*cos(i), -.069, .021*s),
                     .026, coat, '938272' if m.name=='wolf' else '473f39', outside, .28)
    else:
        # Build the exposed cords between the ragged plates of the
        # hell-hound. Cerberus has a thinner layer of molten fissures.
        for j in range(5 if m.name=='hell-hound' else 2):
            dz = (.096-.003*j)*outside
            x = .037*cos(.97*j)
            path = [hip+dz+x*X+.051*Y,hip+.93*dz+(x+.031)*X-.029*Y,
                    .4*hip+.6*knee+.91*dz+(x-.021)*X,knee+.66*dz+.62*x*X]
            curve(m,leg,path,[.014,.028,.016,.005],
                  [coat,'5c3531',coat,COAL],HIDE,17,.51,outside,5,fibres=True)
            seam(m,leg,path[1]+.014*outside,path[2]+.01*outside,outside,.0028)
        if m.name=='hell-hound':
            for j in range(4):
                p = hip+v(.076-.051*j,.035-.011*j,.13*s)
                shard(m,leg,p,p+v(-.088,.097+.027*sin(j),.017*s),outside,.042,j%2==0)
        for i in range(5):
            p = hip+v(.115-.045*i, .041-.009*i, .116*s)
            shard(m, leg, p, p+v(-.091, -.184, .018*s), outside, .051, True)
        for i in range(3):
            p = knee+.05*outside-.031*i*X
            shard(m, shank, p, ankle+.065*outside+.06*X-.021*i*X, outside, .032, i==1)


def dog_head(m, skull, jaw, neck, at, s, coat, ruff, wolf, dire, triple):
    axis = unit(X+.37*s*Z)
    muzzle = ruff if wolf else '6b3b32'
    m.loft(skull, coat, [(at(x,y), h, w, shade) for x,y,h,w,shade in [
        (-.145,.009,.082,.107,coat),(-.082,.021,.135,.141,coat),(-.038,.018,.144,.146,coat),
        (.032,.021,.128,.139,coat),(.083,.012,.097,.116,coat),(.126,.002,.07,.084,muzzle),
        (.163,.002,.063,.078,muzzle),(.204,-.004,.061,.079,muzzle),
        (.244,-.022,.048,.067,muzzle),(.268,-.024,.033,.052,muzzle)]],
           28, FUR if wolf else HIDE, axis, Y, smooth=3)
    m.loft(jaw, muzzle, [(at(-.033,-.071), .061, .084), (at(.023,-.082), .072, .096),
                         (at(.102,-.112), .04, .078), (at(.178,-.136), .028, .063),
                         (at(.225,-.139), .029, .055), (at(.251,-.138), .016, .034)],
           20, FUR if wolf else HIDE, axis, Y, smooth=3)
    m.loft(jaw, '672626', [(at(.013,-.086),.047,.064), (at(.088,-.079),.031,.066),
                           (at(.172,-.103),.017,.041), (at(.235,-.119),.009,.029)],
           18, FLESH, axis, Y, smooth=3)
    knot(m, skull, at(.268,.002), (.038,.031,.062), SHADOW, HIDE, 20)
    if dire:
        # Carved pale-wood collar with rope borders and a chevron inlay.
        a = at(-.152,-.17)
        b = at(-.086,-.073)
        d = unit(b-a)
        m.loft(neck, HORN, [(a,.244,.24,BRONZE),(a+.004*d,.258,.256,LINEN),
                             (a+.009*d,.255,.253,'73503a'),(a+.014*d,.254,.252),
                             (b-.014*d,.236,.234),(b-.009*d,.235,.234,'72563e'),
                             (b-.004*d,.236,.236,IVORY),(b,.228,.226,BRONZE)],
               36, INLAY, d, Z)
        for i in range(33):
            angle = tau*i/33
            out = Z*cos(angle)+np.cross(d,Z)*sin(angle)
            p = a+.254*out+.012*d
            q = b+.236*out-.012*d
            lateral = np.cross(d,out)
            for sign in SIDES:
                path = [p,.72*p+.28*q+.014*sign*lateral,
                        .5*(p+q)+.019*sign*lateral,.28*p+.72*q+.014*sign*lateral,q]
                curve(m,neck,path,[.001,.002,.003,.002,.001],
                      ['997450',LINEN,'745137',IVORY,'97714c'],INLAY,5,across=out,steps=1)
            m.vane(neck,p,q,.008,out,'745137',LINEN,INLAY,.24)
            m.vane(neck, .5*(p+q), q+.021*np.cross(d,out), .006, out, LINEN, HORN, INLAY, .28)
    for t in SIDES:
        out = unit(v(-.37*s,0,1))*t
        n = unit(axis+.47*out)
        ring(m, skull, at(.297,.004,.026*t), .009, '39292b', n, Y, 1.24, 16, .37)
        knot(m, skull, at(.3,.004,.026*t), (.006,.012,.01), '100f11', HIDE)
        eye(m, skull, at(.106,.037,.103*t), .62*axis+out, .023 if wolf else .021,
            coat, 'ad823d' if wolf else EMBER, not wolf)
        muscle(m, skull, at(.145,.044,.071*t), at(.068,.073,.119*t),
               at(-.059,.083,.101*t), .023, coat, .74, FUR if wolf else FLESH)
        muscle(m, skull, at(.152,.007,.084*t), at(.03,-.023,.135*t),
               at(-.088,-.061,.124*t), .031, ruff if wolf else coat, .76, FUR if wolf else HIDE)
        # Tension folds over the canine root run up into the bridge.
        for i in range(3):
            x = .149+.024*i
            curve(m,skull,[at(x+.033,-.027,.069*t),at(x+.019,.011,.074*t),
                           at(x,.047,.049*t),at(x-.012,.059,.006*t)],
                  [.003,.006,.006,.003], [muzzle,muzzle,muzzle,coat], FUR if wolf else HIDE,14)
        # Fold the upper lip back and expose the gum line in front of the
        # masseter. The nostril crease follows the lifted muzzle pad.
        curve(m,skull,[at(.291,.006,.022*t),at(.281,.017,.05*t),
                       at(.25,.012,.064*t),at(.226,-.012,.077*t)],
              [.004,.009,.008,.003],[SHADOW,COAL,COAL,muzzle],HIDE,11)
        curve(m,skull,[at(.266,-.045,.047*t),at(.238,-.036,.069*t),
                       at(.201,-.033,.08*t),at(.16,-.042,.084*t),
                       at(.104,-.041,.098*t),at(.042,-.067,.109*t)],
              [.014,.023,.025,.02,.018,.009],[muzzle,ruff if wolf else '884b36',
               muzzle,muzzle,coat,SHADOW],FUR if wolf else FLESH,14,.79,out)
        for i in range(6):
            a = at(.186+.014*(i%3)+.011*(i//3),-.016-.014*(i//3),.079*t)
            if wolf:
                curve(m,skull,[a,a+.012*axis+.026*out,a-.027*axis+.07*out-.022*Y],
                      [.0013,.00085,.00028],[SHADOW,SLATE,ASH],FUR,6,steps=3)
            knot(m,skull,a,(.003,.003,.003),SHADOW,HIDE)
        # Dark lip margins and two rows of teeth follow the hinge independently.
        curve(m, skull, [at(x,y,z*t) for x,y,z in
                         [(.041,-.058,.111),(.113,-.049,.092),(.193,-.046,.078),(.254,-.056,.056)]],
              [.016,.014,.013,.01], [SHADOW,WINE,'7b3b31',SHADOW], FLESH)
        curve(m, jaw, [at(x,y,z*t) for x,y,z in
                       [(.029,-.076,.105),(.109,-.1,.084),(.188,-.124,.069),(.239,-.128,.041)]],
              [.014,.013,.011,.007], [SHADOW,WINE,WINE,SHADOW], FLESH)
        for bone,y,z,shade in ((skull,-.061,.068,'842b2a'),(jaw,-.124,.059,'7c2d30')):
            curve(m,bone,[at(.254,y,.001*t),at(.24,y,.047*t),at(.211,y+.006,z*t),
                          at(.139,y+.009,(z+.013)*t),at(.056,y+.012,(z+.029)*t)],
                  [.011,.014,.017,.014,.011],[WINE,shade,shade,'4b1818'],FLESH,11)
            for i in range(3):
                a = at(.253-.002*i,y,(.006+.012*i)*t)
                tooth(m,bone,a,a+v(-.005,(-1 if bone==skull else 1)*(.024+.005*i)),
                      .0069)
        for i in range(8):
            a = at(.225-i*.021,-.054,(.062+.006*i)*t)
            length = (.077 if wolf else .137) if i==1 else .043-.014*sin(1.34*i)
            tooth(m, skull, a, a-.012*X-length*Y, .015 if i==1 else .009)
            b = at(.221-i*.019, -.128+i*.004, (.051+.004*i)*t)
            tooth(m, jaw, b, b+v(.009,.058 if i==0 else .03), .011 if i==0 else .0074)
        if wolf:
            ear(m, skull, at(-.042,.089,.073*t), at(-.061,.227,.118*t),
                axis+.32*out, .059, coat, '845947')
            for i in range(27):
                u = i/27
                a = at(.108-.014*sin(i),.041+.089*u,(.073-.043*u)*t)
                b = at(.042,.078+.073*u,(.11-.052*u)*t)
                c = at(-.059+.023*sin(i),.086+.074*u,(.138-.083*u)*t)
                strands(m,skull,[a,b,c],.012,SHADOW,coat,ruff,out,5)
            for i in range(24):
                a = at(.045-.012*(i%4), .103-i*.008, (.083+.047*sin(.4+i*.089))*t)
                lock(m, skull, a, a+v(-.147+.015*sin(i),-.044-.043*(i%3),.063*t),
                     .025, coat, ruff if i%3 else '615046', out, .43)
                tip = a+v(-.147+.015*sin(i),-.044-.043*(i%3),.063*t)
                strands(m,skull,[a,.53*a+.47*tip+.026*out,tip],.019,coat,ruff,
                        '766857' if dire else 'd7c6ad',out,6)
            for j in range(3):
                for i in range(18):
                    a = at(-.069-.049*j, .156-.018*i, (.071+.096*sin(i*.175))*t)
                    lock(m, neck, a, a+v(-.161+.031*cos(i),-.063-.103*j/3,(.042+.017*j)*t),
                         .027+.007*cos(i), coat, ruff, out, .42)
                    tip = a+v(-.161+.031*cos(i),-.063-.103*j/3,(.042+.017*j)*t)
                    strands(m,neck,[a,.57*a+.43*tip+.032*out,tip],.026,coat,ruff,
                            '625852' if dire else 'b5aaa2',out,4)
            if dire:
                scar = at(.137,.044,.079*t)
                m.vane(skull, scar, scar+v(.062,-.122,-.009*t), .007, out, ASH, '935648', FLESH, .31)
            for i in range(7):
                p = at(.182+.009*i,-.028-.009*(i%3),.071*t)
                curve(m, skull, [p,p+.022*out,p+.081*out-v(.034,.022)],
                      [.0016,.0011,.0004],[SHADOW,ASH,LINEN],FUR,5,steps=2)
        else:
            ear(m, skull, at(-.049,.079,.087*t), at(-.192,.143,.213*t),
                axis+.34*out, .047, coat, WINE)
            # Charred sockets and narrow streaks of heat behind the eye.
            for i in range(4):
                a = at(.123-.007*i,.056+.017*i,(.076-.009*i)*t)
                path = [a,at(.078,.074+.018*i,(.119-.011*i)*t),
                        at(-.016,.098+.015*i,(.126-.012*i)*t),
                        at(-.13,.145+.014*i,(.187-.014*i)*t)]
                curve(m,skull,path,[.006,.017,.021,.0007],
                      ['64352f','39262a',COAL,'503b35'],BASALT,12,.76,out,4)
                if i%2==0:
                    seam(m,skull,path[1]+.016*out,path[2]+.017*out,out,.002)
            for i in range(5 if triple else 4):
                a = at(.118-.048*i,.053+.015*i,(.058+.014*i)*t)
                d = unit(out+.6*Y)
                shard(m, skull, a, a+v(-.193,.081-.023*i,.083*t), d, .061, True)
                curve(m, skull, [a,a+v(-.061,.056,.031*t), a+v(-.181,.119-.018*i,.063*t)],
                      [.041,.029,.0006], [COAL,'593533',SLATE],BASALT,12)
            for i in range(4):
                a = at(-.103-.046*i, .029+.023*(i%2), .121*t)
                shard(m, neck, a, a+v(-.148,.109,.066*t), out+.35*Y, .084, True)
            if triple:
                anchor = at(.014,-.079,.126*t)
                ring(m, jaw, anchor, .035, '594236', out)
                chain(m, jaw, [anchor-.033*Y, anchor+v(-.05,-.135,.018*t),
                               anchor+v(-.176,-.163,.03*t), at(-.256,-.056,.182*t)],
                      11,.017,'514344',neck)


def maw(m, head, jaw, p, w, length, skin, tusks, glow, eyes):
    # A saddle over the snout, high cheeks and a much deeper lower jaw on
    # the charging brutes. The eyeless rake has teeth almost back to the ears.
    pit = m.name.startswith('pit-')
    m.loft(head, skin, [(p+v(x,y), h, width*w) for x,y,h,width in [
        (-.131, 0, .071, .54), (-.069,.003,.121,.91),
        (-.013,.009,.126,1.04), (.036,.015,.118,1),
        (.07,.019,.099,.97), (.098,.011,.078,.867),
        (length*.8,-.012,.059,.731), (length,-.024,.049,.686),
        (length+.01,-.036,.022,.541)]], 32, FLESH, X, Y, smooth=4)
    m.loft(jaw, skin, [(p+v(-.053,-.064),.056,w*.61),
                       (p+v(.016,-.079),.071,w*.97),
                       (p+v(.48*length,-.113),.056,w*.858),
                       (p+v(.78*length,-.124),.047,w*.721),
                       (p+v(length,-.123),.029,w*.643),
                       (p+v(length+.01,-.122),.013,w*.39)],
           28,FLESH,X,Y,smooth=3)
    m.loft(jaw,WINE,[(p+v(.018,-.073),.058,w*.73),(p+v(.57*length,-.087),.038,w*.715),
                     (p+v(.81*length,-.092),.03,w*.61),(p+v(length,-.09),.021,w*.53)],
           18,FLESH,X,Y,smooth=3)
    for s in SIDES:
        side = Z*s
        if eyes:
            centre = p+v(.106,.028,w*.812*s)
            eye(m, head, centre, .71*X+side, .024 if not pit else .021, skin, FIRE, True)
            # Deep medial canthus, arched brow and cheekbone, with a second
            # folded rim over the temple. Carry the hollow out under the eye.
            for j in range(3):
                path = [centre+.025*X-.011*side-.006*Y,
                        centre+.002*X+.006*side-(.012+.006*j)*Y,
                        centre-.038*X+.019*side-(.004+.007*j)*Y,
                        centre-.083*X+.025*side+(.034-.013*j)*Y]
                curve(m,head,path,[.001,.0035,.005,.0015],
                      [WINE,'48191b' if j==0 else skin,skin,skin],FLESH,9,across=Y)
            # Upper brows form a single chevron across the snout.
            curve(m, head, [p+v(length-.006, .005,.029*s), p+v(.113,.041,.096*s),
                            p+v(.067,.079,w*.897*s), p+v(-.091,.097,.077*s)],
                  [.017,.019,.029,.026],[skin,skin,skin,'632d29'],FLESH,16,.91)
            muzzle = p+v(length+.007,-.021,.044*s)
            n = unit(X+.46*side)
            ring(m, head, muzzle, .011, skin, n, v(0,1,-.38*s), 1.37, 17,.46)
            knot(m, head, muzzle, (.008,.016,.009), SHADOW,HIDE)
            muscle(m, head, muzzle+.012*Y, p+v(.153,.027,.039*s),
                   p+v(.044,.094,.035*s), .021, skin)
        else:
            for i in range(5):
                a = p+v(.153,.013-.011*i, (.039+.012*i)*s)
                b = p+v(.073,.073-.019*i,(.071+.014*i)*s)
                muscle(m, head, a, b, p+v(-.106,.102-.017*i,.105*s),
                       .018, 'ae4237' if not glow else '781f20')
            # The rakes' upper jaw continues into the long crest. Split
            # dark ridges expose the heated blade tips on the Lacerator.
            for i in range(4):
                a = p+v(.148-.026*i,.014+.017*i,(.058+.012*i)*s)
                path = [a,a+v(-.068,.064,.043*s),
                        a+v(-.179,.093+.006*i,.057*s),
                        a+v(-.256-.031*i,.059+.017*i,.069*s)]
                curve(m,head,path,[.011,.023,.014,.0008],
                      [WINE,'761c1b',EMBER if glow else '9f5536',FIRE if glow else HORN],
                      HIDE,22,.61,side,8,enamel=True)
        # Muzzle wrinkles converge toward the lifted root of each fang.
        for j in range(5):
            x = length-.011-.016*j
            z = .012*j
            path = [p+v(x-.009,.021+.015*j,.005*s),
                    p+v(x,.013+.012*j,(.041+.42*z)*s),
                    p+v(x+.005,-.014+.009*j,(.085+.49*z)*s),
                    p+v(x-.019,-.041+.004*j,(.096+.44*z)*s)]
            curve(m,head,path,[.004,.012,.013,.003],
                  [skin,skin,'713025' if eyes else '82151a',WINE],FLESH,12,.71,X)
            curve(m,head,[q+v(.006,.004,.004*s) for q in path],
                  [.001,.002,.003,.001],[skin,'421416',skin],HIDE,7,across=X)
        # A lifted upper lip, corded masseter, folded jowl and bright gums.
        muscle(m, head, p+v(.112,-.018,.102*s), p+v(.031,-.018,.136*s),
               p+v(-.07,-.071,.102*s), .038, skin, .62)
        for i in range(3):
            curve(m, jaw, [p+v(-.029,-.021-.028*i,.109*s),
                           p+v(.015,-.086-.021*i,.131*s),
                           p+v(.076,-.131-.008*i,.099*s)],
                  [.014,.018,.006],[skin,'6f3028',skin],FLESH,10)
        def line(t, upper):
            x = length*(1.025-.14*t-.83*t*t)
            snarl = .017*np.exp(-((t-.404)/.235)**2)
            y = (-.058+snarl if upper else -.112-.004*sin(t*4))+.019*t**3
            z = w*s*(.016+.891*(1-(1-t)**3))
            return p+v(x,y,z)
        for upper in (True, False):
            bone = head if upper else jaw
            gum = [line(i/7, upper) for i in range(8)]
            curve(m,bone,gum,[.014,.016,.018,.019,.016,.015,.017,.024],
                  ['4f191b','7c2524','9a3730','491518','301010'],FLESH,14)
            # Inner mouth shadow behind the spaces between teeth.
            inner = [a-.013*side-.011*X for a in gum]
            curve(m,bone,inner,[.017,.021,.022,.021,.023,.024,.027,.039],
                  ['270f13','341418','230d12'],HIDE,11,across=Y)
            offset = (.012*Y if upper else -.015*Y)+.008*side
            curve(m, bone, [a+offset for a in gum],
                  [.009,.011,.012,.014,.017,.019,.018,.027],
                  ['5e2521',skin,skin,skin,skin,'572421','622623',skin], FLESH, 12)
            count = 11 if pit else 10 if not eyes else 8
            for i in range(count):
                t = (i+(.19 if upper else .68))/count
                a = line(t, upper)
                large = i in (2,4) and not tusks
                width = (.013 if large else .009)+.0018*sin(1.46*i+s)
                h = (.037+.014*abs(sin(i*1.77+s))+.009*t+(.034 if large else 0))
                h *= .86 if tusks else 1.24 if not eyes else 1.02
                direction = v(-.011-.009*t,-h,.006*s) if upper else v(.01,.74*h,-.004*s)
                knot(m,bone,a,(.97*width,.96*width,1.14*width),'692325',FLESH,10)
                tooth(m,bone,a,a+direction,width)
        if tusks:
            a = p+v(length-.009, -.047, .084*s)
            curve(m, head, [a,a+v(.027,-.039,.019*s),a+v(.043,-.092,.034*s),
                            a+v(.038,-.16,.031*s),a+v(.011,-.214 if glow else -.187,.018*s)],
                  [.032,.029,.021,.011,.0006],['844c2d',HORN,HOT if glow else IVORY,
                  FIRE if glow else LINEN,IVORY], HIDE, 16, steps=4)
        if pit:
            for i in range(6):
                a = p+v(.132-.046*i, .044+.009*i, .072*s)
                shard(m, head, a, a+v(-.189,.071-.012*i,.069*s), Y+.77*side, .047, glow)
        if glow:
            seam(m, head, p+v(.071,.109,.04*s), p+v(-.069,.086,.091*s), side, .003)
        if m.name=='horned-overseer':
            for i in range(42):
                a = p+v(.163-.0031*i,-.134-.02*sin(i*1.42),(.008+.0024*i)*s)
                lock(m, jaw, a, a+v(-.041,-.189+.036*sin(1.82*i)+.0023*i,.018*s),
                     .014,'584038','ac8f72',X+.62*side,.84)


def hind(m, thigh, leg, ankle, hip, knee, hock, foot, skin, s, size, rocky):
    pit = m.name.startswith('pit-')
    rake = m.name in ('tormentor','lacerator')
    out = s*Z
    k = size
    mid = .55*hip+.45*knee
    # Distinct thigh bellies tuck under the skin at the hip and patella.
    for i in (-1,0,1):
        a = hip+v(.029*i, .02, .041*k*s)
        muscle(m, thigh, a, mid+v((.041*i+.018)*k,.009,.06*k*s),
               knee+v(.017*i,.009,.032*k*s), .044*k, skin, .68)
    knot(m, leg, knee+v(.031,0,.014*s), (.05*k,.056*k,.046*k), skin)
    for i in SIDES:
        q = .32*knee+.68*hock
        muscle(m, leg, knee+.041*i*Z, .64*knee+.36*hock+v(-.025,.016,.029*i*k),
               q+.027*i*Z, .035*k, COAL if rocky else skin, .71)
        curve(m, leg, [knee+.028*i*Z,q+.021*i*Z,hock+.018*i*Z],
              [.013,.021,.011], [skin]*3, FLESH,12)
    if m.name.startswith('horned') or rocky:
        for i in SIDES:
            p = foot+v(.028,-.062,.046*i)
            m.loft(ankle, '392a29', [(p,.102,.045,SHADOW),(p+.011*Y,.104,.047),
                                      (p+.031*Y,.099,.046,'594139'),
                                      (p+v(-.017,.063,-.008*i),.083,.041),
                                      (p+v(-.049,.091,-.021*i),.046,.029,SLATE)],
                   22,HIDE,smooth=3)
            for j in range(6):
                a = p+v(.091-.009*j,.048,.025*sin(j))
                m.vane(ankle, a, a+v(.008,-.041,.012*i), .004,X,SLATE,ASH,HIDE,.34)
        if rocky:
            for i in range(7):
                d = cos(tau*i/7)*out+sin(tau*i/7)*X
                shard(m,leg,hock+.051*d,knee+.074*d,d,.052,i%2==0)
        if m.name=='horned-overseer':
            for i in range(35):
                d = unit(v(cos(2.4*i),0,sin(2.4*i)))
                a = knee+(hock-knee)*(.13+.015*i)+.055*d
                q = a+v(-.043,-.119)+.043*d
                lock(m,leg,a,q,.022,'665447','88725e',d,.31)
                strands(m,leg,[a,a-.034*Y+.031*d,q],.014,'594940','726051','a38f77',d,4)
    else:
        k = 1.26 if pit else 1
        knot(m, ankle, foot+.022*X, (.087*k,.06,.062*k),skin)
        for i in range(4):
            z = .044*(i-1.5)*k
            root = foot+v(.036, -.002, z*.56)
            end = foot+v(.122-.018*abs(i-1.5),-.022,z)
            curve(m, ankle, [root,.34*root+.66*end+.021*Y,end],
                  [.026*k,.029*k,.018*k], [skin,skin,WINE], FLESH,14)
            curve(m, ankle, [end-.013*X, end+v(.028,.017,.05*z),
                             end+v(.062,.009,.18*z),end+v(.083,-.038,.36*z)],
                  [.019*k,.018*k,.013*k,.001],
                  [WINE, HORN if rake else COAL, FIRE if m.name=='lacerator' else SLATE,
                   HOT if m.name=='lacerator' else LINEN if rake else COAL], HIDE, 12)
    if rake or pit:
        for j in range(4):
            q = knee+v(.021-.016*j,.008*j,(.06+.008*j)*s)
            tip = q+v(-.072-.023*j,.115-.003*j,.011*s)
            if pit:
                shard(m,leg,q,tip,out,.039,m.name=='pit-lord' and j%2==0)
            else:
                horn(m,leg,[q,.53*q+.47*tip+.019*out,tip],
                     [.022,.017,.0007],'681619',FIRE if m.name=='lacerator' else HORN,ribs=4)
        for j in range(5):
            a = mid+v(.023*j-.026,.023,.064*k*s)
            muscle(m, thigh, hip+.056*k*out, a, knee+.042*k*out, .012*k,
                   '9a3626' if rake else '843a28')


def brute(m, spine, arm, shoulder, root, elbow, palm, cuff, s, skin, rock, big):
    out = Z*s
    # The shoulder carries the weight into the back. A separate brachialis and
    # supinator turn the silhouette into a much narrower wrist.
    # Tuck the anterior deltoid under the outer head, then lay the
    # long extensors over the ulna and merge them into the carpal fold.
    for i in (-1,0,1):
        a = root+v(.057*i,.127,.072*s)
        b = root+v(.074*i,.042,(.177-.022*abs(i))*s)
        c = .53*root+.47*elbow+v(.047*i,.017,.127*s)
        curve(m,arm,[a,b,c],[.037,.048,.009],
              [skin,skin,'672e22'],FLESH,26,.76,out,9,fibres=True)
        a = elbow+v(.077*i,.034,.102*s)
        b = .65*elbow+.35*palm+v(.061*i,.008,.152*s)
        c = cuff+v(.053*i,.021,.108*s)
        curve(m,arm,[a,b,c],[.016,.031,.009],[skin,skin,skin],
              FLESH,22,.58,out,8,fibres=True)
        if not rock and not big:
            for j in range(3):
                q = b+.016*out+.014*(j-1)*X
                curve(m,arm,[a+.014*(j-1)*X,q,c],[.002,.007,.002],
                      [skin,'a75332',skin],FLESH,12,.46,out,6)
    if not rock:
        # Friction folds on the bare, load-bearing knuckles.
        for i in range(4):
            q = palm+v(.128-.003*i,-.023,(i-1.5)*.064)
            for j in range(4):
                p = q-.009*j*Y
                curve(m,arm,[p-.016*X-.031*Z,p+.014*X-.011*Z,
                             p+.013*X+.014*Z,p-.017*X+.031*Z],
                      [.002,.006,.005,.001],[skin,'86432d',skin],
                      FLESH,10,.63,X,4)
        if not big:
            for i in range(4):
                p = shoulder+v(-.18-.057*i,.159-.051*i,.045*s)
                curve(m,spine,[p-.066*Y,p,p+v(-.047,.063,.029*s)],
                      [.021,.032,.001],[skin,'80452f','d0a477'],HIDE,24,.81,Z,10,enamel=True)
    muscle(m, spine, shoulder+v(.076,.11,.036*s), shoulder+v(-.097,.126,.159*s),
           shoulder+v(-.311,-.094,.12*s), .095,skin)
    for i in range(4):
        a = shoulder+v(-.152,-.019-.039*i,.227*s)
        muscle(m,spine,a+.117*X,a,a+v(-.134,-.076,-.096*s),.051,skin,.84)
    knot(m,arm,root+v(-.038,.072,.054*s),(.157,.141,.145),skin,n=22)
    for i in (-1,0,1):
        muscle(m, arm, root+v(.074*i,.087,.109*s),
               .59*root+.41*elbow+v(.113*i,-.031,(.112-.034*abs(i))*s),
               elbow+v(.061*i,-.033,.071*s),.098,skin,.714)
        p = .58*elbow+.42*palm
        muscle(m, arm, elbow+v(.044*i,.024,.061*s),
               p+v(.061*i,.044*i,(.126-.021*abs(i))*s),cuff+.088*out,.076,skin,.66)
    muscle(m,arm,root+v(.115,-.04),.5*(root+elbow)+.127*X,
           elbow+.079*X,.076,skin,1.43)
    d = unit(palm-elbow)
    if rock:
        for i in range(4):
            for j in range(4):
                dr = radial(d,out*cos(j*1.21-.48)+Y*sin(j*1.21-.48))
                a = palm+(elbow-palm)*(.01+.24*i)+dr*(.118+.02*sin(i))
                shard(m,arm,a,a-.17*d+.037*dr,dr,.093,True)
        for j in range(7):
            normal = radial(d,out*cos(j*.897)+Y*sin(j*.897))
            a = palm+.116*normal
            b = .57*elbow+.43*palm+.151*normal
            c = elbow+.115*normal
            curve(m,arm,[a,b,c],[.019,.032,.007],
                  ['422828','352932','63412f'],BASALT,12,.54,across=normal)
            seam(m,arm,a+.021*normal,b+.019*normal,normal,.0029)
        if big:
            for i in range(6):
                p = root+v(.092-.044*i,.112,.091*s)
                shard(m,arm,p,p+v(-.115,.141+.041*cos(i),.091*s),out+.5*Y,.083,True)
            seam(m,arm,root+v(.121,-.059,.13*s),elbow+v(.066,.011,.158*s),out,.008)
    else:
        m.loft(arm, '624339', [(cuff+h*d,r,r,c) for h,r,c in
                              [(-.095,.157,COAL),(-.09,.171,ASH),(-.084,.174,'845844'),
                               (-.079,.17,SLATE),(-.022,.162,'543936'),(-.016,.164,ASH),
                               (-.009,.16,SLATE),(-.006,.151,COAL)]], 28,METAL,d,Z)
        for i in range(7):
            dr = radial(d,out*cos(tau*i/7)+Y*sin(tau*i/7))
            knot(m,arm,cuff-.047*d+.166*dr,(.012,.012,.012),'977466',METAL)
        for j in range(12):
            along = radial(d,out)
            normal = along*cos(j*tau/12)+np.cross(d,along)*sin(j*tau/12)
            q = cuff+.17*normal
            m.tube(arm,'a37d64',q-.071*d,q-.026*d,.0035,.003,8,METAL)
        if big:
            p = cuff-.043*d+.172*out
            m.tube(arm,'5e473b',p,p+.029*out,.036,.024,17,METAL)
            ring(m,arm,p+.061*out,.047,'82634e',X,d,1.08,22,.29)
            ring(m,arm,p+.024*out,.019,'594138',Y,out,1.21,16,.39)
    for i in range(4):
        z = (i-1.5)*.064
        a = palm+v(.058-.004*i+.008*sin(1.7*i),.029+.007*sin(i*1.7),z)
        path = [a-.084*X+.04*Y,a,a+v(.038,-.038),a+v(.028,-.088),
                a+v(-.029,-.105),a+v(-.071,-.059)]
        curve(m,arm,path,[.054,.051,.048,.043,.039,.037],
              [COAL,SLATE,COAL,'503634',SLATE,COAL] if rock else
              [skin,skin,skin,'873c29',skin,'6b3228'], BASALT if rock else FLESH,
              16,.71,steps=4)
        paint = SLATE if rock else skin
        for joint,radius in ((a,.049),(path[2],.043),(path[3],.038)):
            knot(m,arm,joint,(radius*1.13,radius,.79*radius),paint,BASALT if rock else FLESH,16)
        # Paired extensor crests from the wrist meet at each knuckle.
        for h in SIDES:
            curve(m,arm,[palm+v(-.048,.149,z*.51),palm+v(.019,.084,z*.93+.016*h),
                         a+v(.031,.039,.013*h),path[2]+v(.038,.013)],
                  [.009,.015,.011,.003],[paint,paint,skin if not rock else COAL,paint],
                  BASALT if rock else FLESH,10)
        if rock:
            shard(m,arm,a+.029*X,a+.082*X+.054*Y,X,.041,True)
        else:
            for j in range(3):
                p = a+v(.075,-.033-.011*j)
                m.vane(arm,p-.021*Z,p+.023*Z,.003,X,skin,'6c3528',FLESH,.3)
    nail = palm+.067*X-.101*out-.054*Y
    curve(m,arm,[nail+.047*Y+.031*out,nail+.014*Y+.04*out,nail-.019*Y+.029*out],
          [.011,.026,.008],[COAL,'664940',SLATE],HIDE,12,.37,out)
    curve(m,arm,[palm-.067*X-.071*out,palm-.125*out,palm+.063*X-.109*out,
                 palm+.067*X-.101*out-.054*Y], [.059,.056,.053,.041],
          [COAL]*4 if rock else [skin]*4,BASALT if rock else FLESH,16,across=Y)


def wing(m, arm, hand, spine, root, elbow, wrist, s, span, tips, rib, hot, skeletal):
    """Five knuckled rays. Webbing sags between the bones and hollows along the edge."""
    out = s*Z
    imp = m.name in ('imp','familiar')
    # The imp has particularly large thin membranes, with long folds
    # appearing as fingers spread on the downstroke.
    radial_steps, bays = (62,49) if m.name=='familiar' else (68,52) if imp else (54,44)
    stride = bays+1
    muscle(m, arm, root, .52*root+.48*elbow+.008*Y, elbow, .039, rib, 1, HIDE)
    muscle(m, arm, elbow, .47*elbow+.53*wrist+.009*out, wrist, .031, rib, .83, HIDE)
    knot(m, arm, elbow, (.039,.041,.039),rib,HIDE)
    knot(m, hand, wrist, (.044,.047,.046),rib,HIDE)
    tone = SLATE if skeletal else '8d332a' if imp else '471923'
    previous = None
    for i, (x,y,z) in enumerate(tips):
        tip = root+span*v(x,y,z*s)
        joint = wrist+.57*(tip-wrist)+span*v(-.063 if imp else -.022,.085,.047*s)
        middle = .52*wrist+.48*joint+span*v(-.013,.018,.012*s)
        outer = .52*joint+.48*tip+span*v(-.023,.022,.021*s)
        path = [wrist,middle,joint,outer,tip]
        r = (.024-.0026*i)*(1.33 if skeletal else 1)
        curve(m, hand, path, r*np.array([1.13,.91,1,.62,.045]),
              [rib,tone,rib,tone,COAL],HIDE,16,.91,X,5)
        knot(m,hand,joint,(1.27*r,1.34*r,1.24*r),tone,HIDE)
        for u in (-1,1):
            curve(m,hand,[wrist+.009*u*X,middle+.017*u*X,joint+r*u*X,outer+.009*u*X,tip],
                  [.005,.006,.005,.004,.0004],[rib,tone,COAL,rib,tone],HIDE,8)
        if i==0:
            horn(m,hand,[.87*tip+.13*outer,tip,tip+v(.036,.039,.023*s),tip+v(.088,.009,.038*s)],
                 [.022,.018,.012,.001],rib,SLATE,ribs=4)
        if skeletal:
            if previous is not None:
                # Bone struts meet at separate knuckles with empty arches between them.
                for t in (.35,.71):
                    a,b = spline(previous,t),spline(path,t)
                    curve(m,hand,[a,.57*a+.43*b+.026*X,b],[.018,.012,.017],
                          [SLATE,COAL,SLATE],HIDE,12)
                    q = spline(path,t)
                    horn(m,hand,[q,q+v(-.057,.042,.026*s),q+v(-.081,.093,.041*s)],
                         [.018,.011,.0006],COAL,SLATE,ribs=3)
            # Forked osteoderms brace the otherwise bare finger bones.
            for j in range(3):
                t = .25+.24*j
                a = spline(path,t)
                b = spline(path,t+.11)
                curve(m,hand,[a-.014*out,a+.03*out,b+.014*out,b],
                      [.013,.021,.014,.006],[COAL,'604c46',SLATE,COAL],HIDE,9)
                knot(m,hand,a+.018*out,(.008,.009,.011),'614a43',HIDE,10)
            if hot and i%2==0:
                fire(m,hand,joint,.117)
        elif previous is not None:
            # Use exactly the same spline for the visible finger and its two flanking membranes.
            def web(t, f):
                a = spline(previous,t)
                b = spline(path,t)
                drape = sin(f*tau*.5)*t
                p = (1-f)*a+f*b
                p += drape*(.027+.011*cos(8*t))*v(-1,.11,-.62*s)
                p += .351*drape*t**3*(wrist-p)
                ripple = sin(25*f+5*t)+.38*sin(53*f+3*t+i)
                p += .008*ripple*drape*out
                # Shorter ripples run out to a ragged, tensioned trailing edge.
                p += .021*t**6*drape*(wrist-p)*sin(31*f+i)
                return p
            first = m.point(hand,wrist,rib,WEB)
            for j in range(1,radial_steps+1):
                row = len(m.xyz)
                t = j/radial_steps
                for k in range(stride):
                    f = k/bays
                    paint = '86251c' if imp else '7b251f' if hot else '572027'
                    if k in (0,bays):
                        paint = rib
                    if hot and j >= radial_steps-2:
                        paint = ('aa2112',EMBER,FIRE)[j-radial_steps+2]
                    pigment = colour(paint)*(.71+.33*sin(13*f+4*t)**2+.13*cos(37*f+7*t))
                    m.point(hand,web(t,f),pigment,WEB)
                    if k:
                        q = row+k
                        if j==1:
                            m.tris.append((first,q-1,q))
                        else:
                            m.tris.extend([(q-stride-1,q-1,q),(q,q-stride,q-stride-1)])
            for k in range(3):
                pts = [web(.18+.076*j,.28*k+.17+.053*sin(j*.78+k)) for j in range(11)]
                curve(m,hand,pts,np.linspace(.0044,.001,11),
                      ([WINE,EMBER,FIRE,EMBER]*3)[:11] if hot else [rib]*11,
                      LIGHT if hot else HIDE,6,steps=1)
                if hot:
                    for j in (3,6):
                        q = web(.18+.076*(j+1),.28*k+.04)
                        m.vane(hand,pts[j],q,.003,X,EMBER,FIRE,LIGHT,.32)
            if imp or m.name.endswith('devil'):
                for j in range(6):
                    f = (j+.3)/6.1
                    points = [web(t,f+.025*sin(9*t+j)) for t in np.linspace(.21,1,13)]
                    curve(m,hand,points,np.linspace(.0028,.0006,len(points)),
                          [rib,'94271b' if imp else '843126',WINE],HIDE,5,steps=1)
                    for k in (3,7):
                        b = web(.21+.066*(k+2),f+.045)
                        m.vane(hand,points[k],b,.0016,X,WINE,'6b1516',HIDE,.22)
            # Branching capillaries run in shallow valleys between the
            # main finger veins rather than ending at the wrist.
            for j in range(5):
                def fork(t):
                    return web(t,.095+.202*j+.039*sin(8*t+i+j))
                pathlets = [fork(t) for t in np.linspace(.3,.997,16)]
                curve(m,hand,pathlets,np.linspace(.0028,.00038,16),
                      [rib,'731e19' if imp else WINE,EMBER if hot else rib],
                      HIDE,6,steps=1)
                for k in (5,10):
                    t = .3+.697*k/15
                    branch = [pathlets[k],web(t+.06,.112+.202*j),web(t+.15,.179+.202*j)]
                    curve(m,hand,branch,[.0017,.0013,.00029],
                          [rib,WINE,EMBER if hot else rib],HIDE,5,steps=2)
            edge = [web(1,j/bays) for j in range(stride)]
            curve(m,hand,edge,[.005 if not hot else .006]*stride,
                  [FIRE if hot else rib]*stride,LIGHT if hot else HIDE,7,steps=1)
        previous = path
    if not skeletal:
        # A skinned inner membrane from the fifth finger back to the shoulder.
        # Pressure bows the membrane away from the torso. Paint radial
        # striations and a warmer edge independently from the supporting spar.
        fold = m.point(hand,wrist,rib,WEB)
        for i in range(1,radial_steps+1):
            t = i/radial_steps
            a = spline([wrist,elbow,root,root+v(-.04,-.144)],t)
            b = spline(path,t)
            for j in range(stride):
                f = j/bays
                p = (1-f)*a+f*b
                p += t*sin(f*tau*.5)*v(-.041,.087*t**3,-.069*s)
                p += .014*t*sin(9*f*tau*.5)*sin(f*tau*.5)*out
                bone = blend(arm,hand,f) if t <= .43 else blend(spine,hand,f)
                # The inside surface is strongly backlit at rest. Ochre
                # veins fan from the elbow into deep garnet, as on the
                # outer scallops. The denser root is nearly opaque.
                tint = '7d1f15' if imp else '802117' if hot else '53131c'
                if hot and i==radial_steps:
                    tint = EMBER
                paint = colour(tint)*(.32+.45*t+.12*sin(15*f+.9*t))
                paint *= .67+.28*sin(36*f+.7*t)**2+.12*cos(56*f+3*t)
                q = m.point(bone,p,paint,WEB)
                if j:
                    if i==1:
                        m.tris.append((fold,q-1,q))
                    else:
                        m.tris.extend([(q-stride-1,q-1,q),(q,q-stride,q-stride-1)])


    if not skeletal:
        for j in range(1,6):
            k = round(bays*j/6)
            for i in range(2,radial_steps):
                p = m.xyz[fold+1+(i-1)*stride+k]
                q = m.xyz[fold+1+i*stride+k]
                if i == int(.43*radial_steps):
                    continue
                owner = blend(arm if i/radial_steps<=.43 else spine,hand,k/bays)
                m.vane(owner,p,q,.0019,X,'481114','93251b',HIDE,.15)


def portrait(m, head, face, skin, devil, witch, elite):
    """Sculpt brow, orbit, nose, lips and chin into a continuous facial surface."""
    start = len(m.xyz)
    n = 148
    profile = []
    # Concentrate the meridians around the nose and the section rings between
    # the chin and the brow. The broad mandible narrows on the two sorceresses.
    angle = np.arange(n)*tau/n
    angle -= .63*np.sin(angle)
    front = np.cos(angle)
    side = -np.sin(angle)
    base = colour(skin)
    shade = colour('66222a' if witch else '35131a')
    for section in range(112):
        t = section/111
        y = -.103+.211*t**1.35
        mid, depth, width = spline(np.array([
            [.044,.014,.014],[.029,.047,.039],[.009,.070,.057 if witch else .067],
            [.004,.076,.064 if witch else .073],[.003,.078,.073],[-.002,.08,.076],
            [-.005,.087,.078],[-.01,.094,.079],[-.014,.085,.074],
            [-.017,.063,.059],[-.022,.017,.017]]),(y+.103)/.211)
        z = side*width
        a = abs(z)
        def mound(height, span, centre, radius):
            return np.exp(-((y-height)/span)**2-((a-centre)/radius)**2)
        temple = mound(.024,.024,.064,.012)
        chin = mound(-.083,.011,.011,.011)
        frown = mound(.022,.02,.008+.17*y,.0025)
        orbit = mound(.001+.16*(a-.032),.012,.032,.018)
        brow = mound(.014+.24*(a-.02),.009,.034,.029)
        malar = mound(-.019,.015,.045,.02)
        fold = mound(-.048,.018,.021-.39*(y+.047),.0035)
        bridge = mound(-.012,.025,0,.009)
        bulb = mound(-.029,.009,0,.011)
        ala = mound(-.033,.0055,.012,.005)
        nostril = mound(-.036,.0024,.01,.004)
        mouth = -.061+.003*np.exp(-((a-.009)/.008)**2)+(.006 if not witch else .001)*(a/.028)**2
        upper = mound(mouth+.003,.003,0,.022)
        lower = mound(mouth-.005,.004,0,.021)
        line = mound(mouth,.0019,0,.029)
        displacement = ((.006 if witch else .013)*brow-.006*orbit+.006*malar
                        -.004*temple+.0027*chin-(.0005 if witch else .0021)*frown
                        +(.013 if witch else .018)*bridge+.014*bulb+.008*ala-.004*nostril
                        +.002*mound(-.044,.009,.005,.002)-.0014*fold
                        +.003*mound(-.061,.014,.011,.023)
                        +.005*upper+.005*lower-.002*line+.005*mound(-.086,.008,0,.018))
        x = mid+front*depth+np.maximum(0,front)*displacement
        # Save the positive half of the face for placing anatomy on the skin.
        visible = np.arange(np.argmax(z), n+1) % n
        profile.append((y, z[visible][::-1], x[visible][::-1]))
        eyebrow = mound(.018+.005*np.cos((a-.043)*94),.0032,.034,.025)
        dark = np.clip(.49*orbit+.15*fold+.13*temple+.09*frown+.98*nostril+line+.9*(upper+lower)
                       +(1.48 if witch else .34)*eyebrow,0,1)*np.maximum(0,front)
        for xx, zz, tint in zip(x,z,dark):
            m.point(head,face+v(xx,y,zz),base*(1-tint)+shade*tint,FLESH)
        if section:
            m.join(len(m.xyz)-2*n,n)
    close(m,start,n)
    levels = [row[0] for row in profile]
    for s in SIDES:
        out = s*Z

        def surface(z, y, rise=0):
            j = int(np.clip(np.searchsorted(levels, y), 1, len(levels)-1))
            a, b = profile[j-1:j+1]
            u = (y-a[0])/(b[0]-a[0])
            x = (1-u)*np.interp(z, a[1], a[2])+u*np.interp(z, b[1], b[2])
            return face+v(x+rise,y,z*s)

        # The opening, eyelid folds and brows follow the cheek rather than
        # floating in front of it. A convex cornea occupies the centre only.
        w = .014 if witch else .016
        def lid(t, h):
            arch = (1-t*t)*(.32 if h>0 else .222)
            return surface(.031+w*t,.001+w*(.19*t+h*arch),.0004+.0014*(1-t*t))
        curve(m,head,[lid(t,0)+.00045*X for t in np.linspace(-1,1,9)],
              w*np.array([.02,.16,.25,.303,.32,.28,.22,.141,.02]),
              [WINE,'b18c74' if witch else EMBER,'eac196' if witch else FIRE,WINE],
              HIDE if witch else LIGHT,16,.47,X,2)
        iris = lid(-.128,0)+.002*X
        knot(m,head,iris,(.0015,.0043,.0046),'9c421c' if witch else HOT,LIGHT,18)
        knot(m,head,iris+.0012*X,(.001,.0035,.00245 if witch else .0012),'190e0f',HIDE)
        knot(m,head,iris+v(.0021,.0013,-.0009),(.00086,)*3,IVORY,LIGHT,10)
        for h in SIDES:
            edge = [lid(t,h) for t in np.linspace(-1,1,9)]
            curve(m,head,edge,[.0004,.001,.0011,.0012,.0012,.0012,.0011,.001,.0005],
                  [WINE,COAL if h>0 else '8b3933',SHADOW],HIDE,9,across=X,steps=2)
            roll = [p+h*.002*Y-.001*X for p in edge]
            curve(m,head,roll,[.0003,.001,.0016,.0018,.0018,.0016,.0015,.001,.0003],
                  [skin,'9c4036' if witch and h>0 else skin,skin],FLESH,10,steps=2)
        for j in range(6):
            def brow(t):
                return surface(.011+.045*t,.013+.008*sin(2.42*t)+j*.00076-.003*t*t,.00045)
            curve(m,head,[brow(t) for t in np.linspace(0,1,7)],
                  [.0003,.001,.001,.0009,.00085,.0007,.0003],
                  ['552225',SHADOW,COAL if witch else skin],FUR,6,steps=2)
        if witch:
            for j in range(12):
                t = -.24+.107*j
                a = lid(t,1)
                curve(m,head,[a,a+.002*X+.001*out,a+v(.002,.002+.001*t,.004*t*s)],
                      [.0006,.00045,.00026],[SHADOW,COAL],FUR,5,steps=1)
        else:
            for j in range(3):
                path = [surface(.002+.007*i,.03+.007*j+.004*sin(i*.88+j*.46),.0002)
                        for i in range(7)]
                curve(m,head,path,[.0004,.001,.0016,.0016,.0014,.001,.0003],
                      [skin,skin,WINE],FLESH,7,steps=2)
        knot(m,head,surface(.01,-.036,.00035),(.0013,.0014,.0032),SHADOW,HIDE)
        if witch:
            for h in SIDES:
                path = [surface(z,-.061+.0026*np.exp(-((z-.009)/.008)**2)
                                +.001*(z/.028)**2+h*.0032,.0002)
                        for z in np.linspace(0,.026,8)]
                curve(m,head,path,[.002,.0026,.0028,.0027,.0025,.0018,.001,.0003],
                      ['8f2732','af3741' if h<0 else '821c2a','631521'],FLESH,10,steps=2)
        if not witch:
            # Curl the lip up over the two elongated canines.
            curve(m,head,[face+v(.081,-.055,0),face+v(.084,-.053,.01*s),
                          face+v(.079,-.05,.021*s),face+v(.067,-.056,.031*s)],
                  [.004,.005,.005,.001],[WINE,skin,skin,WINE],FLESH,across=X)
        ear(m,head,face+v(-.009,-.008,.062*s),face+v(-.074 if witch else -.119,.067,.142*s),
            X+.34*out,.027,skin,'54201d')
        # The imp has short points, the familiar has a long ridged crescent,
        # and the arch-devil's swept horns turn upwards behind the crown.
        a = face+v(.027,.069,.056*s)
        if devil:
            reach = 1.15 if elite else .86
            path = [a,a+reach*v(-.071,.078,.073*s),a+reach*v(-.167,.106,.101*s),
                    a+reach*v(-.239,.156,.097*s),a+reach*v(-.236,.214,.062*s),
                    a+reach*v(-.199,.263,.039*s)]
            widths = [.043,.045,.037,.026,.014,.001]
        elif witch:
            reach = 1.08 if elite else .91
            path = [a,a+reach*v(-.053,.052,.044*s),a+reach*v(-.139,.058,.081*s),
                    a+reach*v(-.216,.024,.094*s),a+reach*v(-.24,-.05,.087*s),
                    a+reach*v(-.205,-.098,.081*s)]
            widths = [.035,.034,.027,.02,.012,.001]
        elif elite:
            path = [a,a+v(-.031,.078,.014*s),a+v(-.119,.166,.031*s),
                    a+v(-.224,.23,.041*s),a+v(-.316,.206,.067*s)]
            widths = [.033,.03,.021,.011,.001]
        else:
            path = [a,a+v(-.012,.045,.007*s),a+v(-.041,.083,.012*s)]
            widths = [.027,.019,.001]
        horn(m,head,path,widths,COAL,'7e513a' if not devil else SLATE,ribs=16 if elite else 11)
        if devil and elite:
            for t in (.27,.401,.56):
                d = unit(spline(path,t+.01)-spline(path,t-.01))
                ring(m,head,spline(path,t),spline(widths,t),GOLD,d,Y,wire=.146)
            for i in range(4):
                q = face+v(.072-.021*i,.061,(.012+.019*i)*s)
                curve(m,head,[q,q+v(-.006,.051,.003*s),q+v(-.027,.158-.021*i,.019*s)],
                      [.022,.015,.001],[BRONZE,GOLD,COAL],INLAY,12)
        if not witch:
            for j in range(3):
                q = face+v(.084-.003*j,-.054,(.005+.009*j)*s)
                tooth(m,head,q,q+v(.002,-.011-.005*(j%2),.001*s),.0042)
        if devil:
            # Long forked chin tuft, short cheek whiskers and receding
            # sideburns. The beard stays clear of the upper lip and fangs.
            for i in range(21):
                t = i/21
                q = surface(.042*t,-.072+.022*t*t)
                end = q+v(.021-.036*t,-.104+.067*t+.01*sin(2.3*i),(.008-.027*t)*s)
                lock(m,head,q,end,.009,COAL,SLATE,X+.68*out,.76)
                strands(m,head,[q,.55*q+.45*end+.012*X,end],.008,COAL,'402833',SLATE,X,4)
            for i in range(16):
                q = face+v(-.059,.046-.004*i,.053*s)
                end = q+v(-.159+.021*sin(i),-.179+.04*cos(i),.064*s)
                lock(m,head,q,end,.026,COAL,SLATE,out,.77)
                strands(m,head,[q,.63*q+.37*end+.037*out,.27*q+.73*end+.018*out,end],
                        .022,COAL,'40313a',SLATE,out,3)
        if witch:
            # Off-centre parting, lifted roots and loose temple curls.
            for i in range(26):
                t = i/26
                a = face+v(.067-.03*t,.045+.018*sin(3*t),(.056*t-.004)*s)
                path = [a,a+v(-.024,.055,.015*s),a+v(-.091,.081,.017*s),
                        a+v(-.167,.043,.039*s),a+v(-.222,-.006,.07*s)]
                curve(m,head,path,[.005,.014,.017,.013,.0004],
                      ['5c1612','a63018','c94628','881d17',WINE],FUR,8,.62,Z,3)
            for i in range(15):
                a = face+v(.039-.004*i,.041,(.054+.002*i)*s)
                path = [a,a+v(-.016,.005,.028*s),a+v(-.046,-.06,.04*s),
                        a+v(-.018,-.115,.046*s),a+v(-.057,-.178,.072*s),
                        a+v(-.021,-.233+.034*cos(i),.053*s)]
                curve(m,head,path,[.004,.012,.014,.011,.007,.0004],
                      ['6d1710','bd3919','731411','b1341d',WINE],FUR,8,.64,Z,4)
            for i in range(36):
                t = i/36
                root = face+v(.061-.108*t,.061+.034*cos(4.5*t),(.019+.048*sin(t*2))*s)
                end = face+v(-.343+.102*sin(i*1.76),-.172-.131*t+.061*sin(i),(.149+.05*cos(i))*s)
                curve(m,head,[root,root+v(-.082,.031,.017*s),.52*root+.48*end+.085*Y,
                              .31*root+.69*end-.017*Y,.14*root+.86*end+.028*Y,end],
                      [.015,.027,.023,.019,.012,.0006],
                      ['781a14','ae3020','911915','be351b',EMBER if elite else WINE,
                       FIRE if elite else '501413'],FUR,8,.6,steps=2)
            if elite:
                for i in range(5):
                    p = face+v(-.189-.038*i,.01-.034*i,.104*s)
                    fire(m,head,p,.073)


    # Raise the expression and lengthen the facial oval, fading to zero
    # along the trailing mane so that the shoulders keep their clearance.
    local = np.asarray(m.xyz[start:])-face
    x,y,z = local.copy().T
    weight = np.clip((x+.2)/.14,0,1)
    local[:,0] -= .159*y*weight
    local[:,1] += (.17*x+.059*y)*weight
    local[:,2] *= 1-(.058 if witch else .031)*weight
    m.xyz[start:] = list(face+local)


def band(m, bone, p, axis, radius, width, tint, trim):
    rings = [(-.5,.95,COAL),(-.42,1.04,trim),(-.34,1.04,trim),(-.29,.99,tint),
             (.27,.99,tint),(.34,1.04,trim),(.42,1.04,trim),(.5,.94,COAL)]
    m.loft(bone,tint,[(p+width*h*axis,radius*r,radius*r,c) for h,r,c in rings],
           22,INLAY,axis,Z if abs(axis[2])<.9 else X)


def boot(m, thigh, leg, foot, hip, knee, hock, s, skin, devil, elite):
    out = s*Z
    axis = unit(knee-hock)
    trim = GOLD if devil else COPPER if elite else SLATE
    first = len(m.xyz)
    n = 24
    profile = [(-.02,.04),(.069,.041),(.172,.033),(.37,.042),(.58,.061),(.78,.066),
               (.82,.069),(.845,.062),(.96,.065),(1.05,.069),(1.22,.058)]
    m.loft(leg,COAL,[(hock+t*(knee-hock),r,.94*r,trim if i in (0,5,6,9,10) else SLATE)
                     for i,(t,r) in enumerate(profile)],n,INLAY,axis,X)
    for i, p in enumerate(m.xyz[first:]):
        row, col = divmod(i,n)
        p += axis*.022*cos(tau*col/n)*min(1,row/5)
        if col==0:
            p += .011*X
    for i in range(5):
        t = .19+.143*i
        p = hock+t*(knee-hock)
        r = .037+.033*t
        for j in SIDES:
            a = p+(r+.008)*X
            curve(m,leg,[a-.014*Y,p+.71*r*X+.87*r*j*Z,p+.036*Y+r*j*Z-.017*X],
                  [.005,.006,.003],[trim,trim,SLATE],INLAY,8)
        if not devil:
            q = p+out*r
            curve(m,leg,[q,q+v(-.026,.018,.018*s),q+v(-.042,.059,.034*s)],
                  [.016,.009,.001],[COAL,SLATE,EMBER if elite else SLATE],INLAY,10)
    # Raise a polished spine down the shin and a pair of fluted channels
    # either side. Trace the existing greave so knee flexion stays clear.
    for sign in SIDES:
        path = [m.xyz[first+n*row+(sign*2)%n]+.0015*X for row in range(1,len(profile))]
        curve(m,leg,path,[.001,.002,.003,.003,.002,.003,.004,.003,.002,.0008],
              [SLATE,trim,'9b643e' if devil else '5c3631',trim,COAL],INLAY,6,across=Z,steps=2)
    if devil:
        # Gilded overlapping poleyn. The point rides above the shin
        # while the rolled lower border turns toward the outside.
        for j in range(2):
            cap = knee+v(.038,-.012+.027*j)
            start = len(m.xyz)
            m.loft(leg,SLATE,[(cap+y*Y,r,w,c) for y,r,w,c in (
                    (-.052,.027,.059,BRONZE),(-.046,.031,.064,GOLD),
                    (-.04,.031,.067,'5b4235'),(-.027,.034,.071,'906340'),
                    (.009,.036,.065,SLATE),(.024,.027,.052,'523b2b'))],
                   22,INLAY,smooth=2)
            for a in m.xyz[start:]:
                a[1] -= .017*max(0,(a[0]-cap[0])/.035)**2
            for sign in SIDES:
                p = cap+.057*sign*Z
                m.tube(leg,BRONZE,p,p+.01*sign*Z,.008,.006,8,INLAY)
            if elite:
                curve(m,leg,[cap-.039*Y+.031*X,cap+.037*X,cap+.014*Y+.024*X],
                      [.003,.005,.002],[GOLD,BRONZE,GOLD],INLAY,8)
    if not devil:
        # A smoke-coloured branching sigil over the outer thigh.
        p = (hip+knee)/2+.069*out
        for i in range(3):
            root = p+.018*(i-1)*X
            m.vane(thigh,root-.032*Y,root+.068*Y,.005,out,'63372d',SHADOW,HIDE)
            for sign in SIDES:
                m.vane(thigh,root,root+.023*X+.021*sign*Y,.003,out,SHADOW,'673127',HIDE)
    # Burnished sabaton with a continuous turned sole below the lames.
    m.loft(foot,COAL,[(hock+v(x,y),r,w,col) for x,y,r,w,col in (
             (.043,-.063,.093,.042,'20181d'),(.046,-.06,.095,.044,'4d3130'),
             (.047,-.057,.096,.045,trim),(.048,-.053,.094,.045,'392322'),
             (.049,-.041,.09,.042,COAL),(.033,-.027,.067,.041,SLATE))],
           24,INLAY,smooth=2)
    band(m,foot,hock-.013*Y,Y,.045,.024,COAL,trim)
    for i in range(4):
        p = hock+v(.029+.029*i,-.021-.006*i)
        m.loft(foot,SLATE,[(p-.027*X,.033,.042,COAL),(p,.027,.046),
                          (p+.012*X,.024,.044,trim),(p+.021*X,.019,.041,COAL)],
               16,INLAY,X,Y)
        if not devil:
            a = hock+v(.109,-.036,(i-1.5)*.021)
            curve(m,foot,[a,a+v(.032,.009),a+v(.056,-.032)], [.014,.013,.001],
                  [COAL,SLATE,COAL],HIDE,10)


def skirt(m, thighs, elite):
    """Bias-cut outer skirt over a ragged crimson lining, gilt seams and chain belt."""
    for s in SIDES:
        for layer in (0,1):
            n = 56
            first = len(m.xyz)
            for i in range(n+1):
                f = i/n
                a = .171+2.99*f
                d = v(cos(a),0,s*sin(a))
                hem = .287-.184*f+.037*sin(27*f)+.052*layer+.018*cos(63*f)
                for j in range(20):
                    t = j/19
                    drop = (.594-hem)*t
                    bow = sin(27*f+2*t)*.023+.014*cos(51*f+3*t)+.006*sin(91*f-2*t)
                    r = .146+(.27+.163*layer)*drop+bow*(.51+.65*t)
                    p = v(-.021-.94*drop**2, .594-drop)+r*d
                    pigment = ('422428' if layer else 'a52726')
                    if j in (1,18) or i in (0,1,n):
                        pigment = GOLD if elite else COPPER
                    if layer and i%7==3:
                        pigment = '5d2422'
                    m.point(blend(0,thighs[s],t*.62),p,colour(pigment)*(.97+6*bow),
                            HIDE if layer else CLOTH)
                    if i and j:
                        k = len(m.xyz)-1
                        tris = [(k-21,k-1,k),(k-21,k,k-20)]
                        m.tris.extend(tris if s>0 else [t[::-1] for t in tris])
            if layer:
                for i in range(1,n):
                    for row in (2,17):
                        a = m.xyz[first+i*20+row]
                        b = m.xyz[first+(i+1)*20+row]
                        m.tube(blend(0,thighs[s],.62*row/19),BRONZE,a,b,.0027,n=6,finish=INLAY)
                    p = m.xyz[first+i*20+18]
                    q = m.xyz[first+i*20+16]
                    d = unit(v(p[0],0,p[2]))
                    m.vane(blend(0,thighs[s],.55),p,q,.009,d,BRONZE,GOLD,INLAY,.39)
        chain(m,0,[v(.138,.587),v(.107,.517,.112*s),v(.012,.562,.163*s)],12,.011,BRONZE)
    for i in range(-1,2):
        a = v(.141,.602,.037*i)
        curve(m,0,[a,a+v(.043,-.092,.013*i),a+v(.057,-.266,.021*i),
                   a+v(.063,-.392+.063*abs(i),.028*i)],
              [.034,.042,.029,.001],[BRONZE,COAL,'562f21',GOLD],INLAY,12,.21,X,5)


def mask(m, bone, p, scale, trim):
    """A small horned skull buckle."""
    m.loft(bone,trim,[(p+y*scale*Y,w*scale,d*scale) for y,w,d in
                       [(-.9,.26,.4),(-.31,.53,.74),(.22,.71,.89),(.6,.48,.68),(.73,.21,.38)]],
           14,INLAY,smooth=2)
    for s in SIDES:
        knot(m,bone,p+scale*v(.56,.05,.41*s),(.19*scale,.19*scale,.24*scale),COAL,HIDE)
        curve(m,bone,[p+scale*v(.09,.39,.57*s),p+scale*v(.14,.81,.94*s),
                      p+scale*v(-.05,1.31,.89*s)],scale*np.array([.31,.18,.011]),
              [BRONZE,trim,COPPER],INLAY,10)
        for j in range(2):
            a = p+scale*v(.29,-.51,(j*.21+.08)*s)
            m.spike(bone,trim,a,a-.36*scale*Y,.109*scale,INLAY,8)


def torso(m, spine, shoulder, belly, width, r, skin, style, elite):
    witch,devil = style=='witch',style=='devil'
    imp,rake,pit = style=='imp',style=='rake',style=='pit'
    if witch or devil:
        band(m,0,v(-.023,.577),Y,.147 if devil else .123,.068,COAL,GOLD if devil else COPPER)
        mask(m,0,v(.137,.581),.052 if devil else .036,GOLD if devil else COPPER)
    if imp:
        # Concentric folds protect the base of each wing and the nape.
        for sign in SIDES:
            for i in range(6):
                a = shoulder+v(.032-.013*i,.029-.011*i,(.062+.006*i)*sign)
                b = shoulder+v(-.046-.011*i,.014-.013*i,.117*sign)
                q = shoulder+v(-.117-.016*i,.049-.019*i,.109*sign)
                curve(m,spine,[a,b,q],[.006,.015,.001],
                      [skin,'672420','42191b'],HIDE,10,.63,across=Y)
    if imp and elite:
        band(m,spine,shoulder+.052*Y,Y,.103,.057,'663a2a',COPPER)
        for i in range(12):
            p = shoulder+.052*Y+.103*(X*cos(tau*i/12)+Z*sin(tau*i/12))
            knot(m,spine,p,(.009,.009,.009),GOLD,INLAY)
        ring(m,spine,shoulder+v(.112,.019),.025,COPPER,X)
        for j in (-1,1):
            ring(m,spine,shoulder+(.052+.021*j)*Y,.105,'c28b56',Y,X,wire=.026)
        chain(m,spine,[shoulder+v(.107,.043),shoulder+v(.142,.017),
                       shoulder+v(.151,-.047)],5,.01,'715243')
    for s in SIDES:
        out = s*Z
        if witch:
            # Pointed hip mouldings and a laced leather placket.
            for i in range(3):
                q = v(.066-.044*i,.604-.014*i,.109*s)
                path = [q,q+v(.006,-.039,.028*s),q+v(-.022,-.102,.058*s),
                        q+v(-.092,-.163,.066*s)]
                curve(m,0,path,[.009,.013,.008,.001],
                      [COAL,'764234',COPPER if elite else ASH,COAL],INLAY,8,.51,out,2)
            for i in range(5):
                p = shoulder+v(.146-.009*i,-.083-.049*i,.031*s)
                q = p+v(-.006,-.049,-.062*s)
                curve(m,spine,[p,.5*(p+q)+.009*X,q],[.003,.002,.003],
                      [BRONZE,'381f21',COPPER],HIDE,7,steps=2)
            for i in range(5):
                a = shoulder+v(.124-.009*i,-.082-.053*i,.021*s)
                mid = shoulder+v(.114-.011*i,-.036-.057*i,(.11-.008*i)*s)
                end = shoulder+v(-.043,-.013-.061*i,(.13-.011*i)*s)
                curve(m,spine,[a,mid,end],[.027,.049,.036],
                      [SLATE,'513637',COAL],INLAY,16,.47,across=X,steps=6)
                curve(m,spine,[a+.026*X,mid+.014*X+.012*out,end+.017*out],
                      [.007,.005,.002],[COPPER,EMBER if elite else '996647',SLATE],INLAY,9)
            for i in range(3):
                p = v(.033-.034*i,.607-.019*i,.109*s)
                shard(m,0,p,p+v(-.091,-.177,.074*s),out,.072,elite)
        else:
            # Pectoral fan, serratus, abdominal segments and rear scapula.
            pec = shoulder+v(.86*r,-.074,.44*width*s)
            muscle(m,spine,pec-.36*width*out,pec,shoulder+.83*width*out,
                   .442*width,skin,.79,FLESH,X)
            for i in range(5):
                t = .23+.093*i
                p = shoulder*(1-t)+t*belly
                a = p+v(.26*r,.028,(.93-.058*i)*width*s)
                b = p+v(.82*r,-.023,(.44-.043*i)*width*s)
                muscle(m,spine,a,(a+b)*.5+.017*out,b,.129*width,skin,.83,FLESH,X)
            for i in range(3):
                t = .46+.168*i
                p = shoulder*(1-t)+t*belly+v((.98-.097*i)*r,0,.22*width*s)
                knot(m,spine,p,(.22*width,.224*width,.246*width),skin)
            muscle(m,spine,shoulder+v(-.046,.043,.66*width*s),
                   shoulder+v(-r,-.017,.53*width*s),.49*shoulder+.51*belly-.69*r*X,
                   .343*width,skin,.79)
            if rake:
                for i in range(12):
                    t = .16+.051*i
                    p = (1-t)*shoulder+t*belly
                    curve(m,spine,[p+v(-.07,.021,.131*s),p+v(.007,-.021,.151*s),
                                   p+v(.113,-.067,.049*s)],[.01,.016,.006],
                          [WINE,'b54a3a',skin],FLESH,10)
            if elite and (imp or pit):
                for i in range(4):
                    p = shoulder-.051*i*Y+(.88-.047*i)*width*out
                    seam(m,spine,p+.064*X,p+v(-.033,-.052),out,.003)
        if devil:
            # Tapered brocade hip lames cover the top of the split skirt.
            for j in range(3):
                p = v(.018,.513-.043*j,(.118+.02*j)*s)
                a = p+v(.102,-.017,.014*s)
                b = p+v(.031,-.052,.051*s)
                q = p+v(-.086,-.041,.059*s)
                path = [a,b,q,p+v(-.159,-.008,.031*s)]
                curve(m,0,path,[.009,.041,.039,.006],
                      [BRONZE,'694739',SLATE,COAL],INLAY,14,.41,out,4)
                curve(m,0,[a,b-.036*Y+.009*out,q-.036*Y+.009*out,path[-1]],
                      [.004,.006,.006,.002],[BRONZE,GOLD,'b3753f',COPPER],INLAY,8)
            a = shoulder+v(.067,.017,.168*s)
            b = shoulder+v(.19,-.126,.018*s)
            curve(m,spine,[a,(a+b)*.5+v(.037,-.018,.032*s),b],
                  [.019,.024,.018],[BRONZE,'693423',GOLD],INLAY,12)
            for i in range(6):
                t = i/6
                p = a+t*(b-a)+sin(t*tau*.5)*v(.05,-.018,.043*s)
                knot(m,spine,p,(.012,.011,.011),GOLD,INLAY)


def arm(m, arm, hand, root, elbow, palm, skin, r, style, elite, s, holding):
    out = Z*s
    devil,witch = style=='devil',style=='witch'
    rake,pit = style=='rake',style=='pit'
    d = unit(palm-elbow)
    # Brachialis and triceps overlap underneath the deltoid cap.
    for j in (-1,1):
        p = .49*root+.51*elbow+.68*r*j*X
        muscle(m,arm,root+.57*r*j*X,p,elbow+.32*r*j*X,
               .64*r,skin,1.08)
        a = elbow+.41*r*j*X+.39*r*out
        muscle(m,hand,a,.61*elbow+.39*palm+.69*r*out+.36*r*j*Y,
               .123*elbow+.877*palm+.33*r*out,.45*r,skin,.83)
    knot(m,arm,root,(1.27*r,1.31*r,1.28*r),skin,n=20)
    knot(m,hand,elbow,(.81*r,.84*r,.81*r),skin)
    if rake or pit:
        for i in range(7):
            a = root+v(.22*r*(i-3),0,.87*r*s)
            muscle(m,arm,a,.49*root+.51*elbow+v(.27*r*(i-3),0,.923*r*s),
                   elbow+v(.09*r*(i-3),0,.57*r*s),.21*r,skin)
            b = .62*elbow+.38*palm
            muscle(m,hand,elbow+.55*r*out,b+.94*r*out+.179*r*(i-3)*Y,
                   palm+.31*r*out,.148*r,skin)
        if elite:
            seam(m,hand,elbow+.85*r*out,palm+.46*r*out,out,.004)
    if rake:
        # Pale chitin caps curl over the exposed deltoid and taper into
        # recurved spurs, with fiery edges on the Lacerator.
        for j in range(3):
            p = root+v(.041-.039*j,.039,.043*s)
            end = p+v(-.159-.045*j,.143+.042*j,.065*s)
            path = [p-.107*Y,p+.032*out,p+v(-.055,.087,.042*s),
                    end+.077*X+.018*Y,end-.017*Y]
            curve(m,arm,path,[.008,.031,.023,.012,.0006],
                  ['671319','b68157',HORN,'d78c47',HOT if elite else IVORY],
                  HIDE,14,.62,across=out,steps=5)
            if elite:
                curve(m,arm,[p+.04*out,path[2]+.022*out,path[3]+.012*out,path[4]],
                      [.004,.006,.003,.0004],[WINE,EMBER,FIRE,HOT],LIGHT,8)
        for j in range(2):
            a = elbow+.053*out+.026*j*X
            curve(m,hand,[a-.023*Y,a-.045*X+.027*out,a-.127*X+.076*out,
                          a-.193*X+.12*out+.059*Y],
                  [.014,.026,.016,.001],[WINE,'7d4138',HORN,FIRE if elite else IVORY],
                  HIDE,12,.69,across=Y,steps=4)
    elif pit:
        for j in range(5):
            a = root+v(.051-.043*j,.078,.035*s)
            tip = a+v(-.147,.07+.033*sin(j),.115*s)
            shard(m,arm,a,tip,out+Y,.054,elite)
        for j in range(4):
            a = .46*elbow+.54*palm+.084*out+v(.02*j,0)
            shard(m,hand,a,elbow+v(-.055+.013*j,.019,.123*s),out,.041,elite and j%2==0)
    if witch or devil:
        # Pierced shell pauldrons with raised scalloped lip.
        for j in range(3):
            p = root-j*r*.48*Y+.13*j*r*out
            metal = GOLD if devil else COPPER if elite else SLATE
            begin = len(m.xyz)
            n = 32
            m.loft(arm, COAL,[(p+h*r*Y,a*r,a*r*.96,tint) for h,a,tint in
                               [(-.24,1.64,metal),(-.14,1.68,metal),(-.06,1.61,SLATE),
                                (.26,1.51,COAL),(.61,1.36,SLATE),(.97,.94,COAL),(1.22,.43,metal)]],
                   n,INLAY,smooth=3)
            for i,q in enumerate(m.xyz[begin:]):
                t = tau*i/n
                q += Y*r*(.213*cos(6*t)+.18*s*sin(t))*max(0,1-i/(9*n))
            if devil:
                # Chased fluting follows the raised outer shell.
                for i in range(0,n,2):
                    q = [m.xyz[begin+n*k+i] for k in (2,6,10,14,17)]
                    normal = radial(Y,q[0]-p)
                    curve(m,arm,[a+normal*.002 for a in q],
                          [.004,.003,.005,.003,.001],
                          [BRONZE,'8a4c26',GOLD if elite else COPPER,BRONZE,COAL],
                          INLAY,6,across=normal,steps=2)
            for i in range(0,n,4):
                q = m.xyz[begin+n*2+i]
                knot(m,arm,q,(.095*r,)*3,metal,INLAY,12)
        if devil:
            # Continuous domed cap over the shoulder, scalloped like the
            # three smaller lames below it. Raised rays reach the spurs.
            cap = root+.019*Y
            m.loft(arm,SLATE,[(cap+r*h*Y,r*w,r*w*.96,c) for h,w,c in (
                   (-.21,1.58,COAL),(-.13,1.88,BRONZE),(-.05,1.89,GOLD),
                   (.03,1.78,'5b4232'),(.23,1.76,'725344'),(.71,1.62,'654a37'),
                   (1.11,1.38,SLATE),(1.39,.96,ASH),(1.57,.48,COPPER),
                   (1.62,.14,BRONZE))],32,INLAY,smooth=3)
            for i in range(15):
                n = X*cos(tau*i/15)+out*sin(tau*i/15)
                path = [cap+r*(h*Y+w*n) for h,w in
                        ((-.06,1.87),(.26,1.78),(.76,1.61),(1.2,1.28),(1.59,.48))]
                curve(m,arm,path,[.006,.009,.005,.007,.002],
                      [GOLD,BRONZE,'b3834d',GOLD,BRONZE],INLAY,9,.67,across=n)
            if elite:
                mask(m,arm,cap+.129*X+.03*Y,.041,GOLD)
        if witch:
            for i in range(3):
                a = root+v(-.023*i,.052,.044*s)
                curve(m,arm,[a,a+v(-.049,.011,.021*s),a+v(-.136,.045-.027*i,.064*s)],
                      [.021,.012,.001],[COAL,SLATE,EMBER if elite else COAL],INLAY,12)
        if devil or s>0 or elite:
            for j in range(4):
                p = elbow+(.26+.158*j)*(palm-elbow)
                band(m,hand,p,d,(1.26-.126*j)*r,.042,SLATE,GOLD if devil else COPPER)
                q = p+.91*r*out
                curve(m,hand,[q,q+v(-.018,.012,.029*s),q+v(-.089,.091,.077*s)],
                      [.026,.017,.001],[SLATE,COAL,GOLD if devil else SLATE],INLAY,12)
    if holding:
        shaft = unit(v(.087,-.996)) if pit else unit(v(-.66,-.81)) if witch else unit(Y+.18*X)
        f = unit(np.cross(shaft,Z))
        if f[0]<0:
            f = -f
        scale = r*17.4
        glove = witch or (devil and elite)
        hide, crease = (COAL,'151319') if glove else (skin,'62251d')
        finish = HIDE if glove else FLESH
        # The palm is r deep. Arch the proximal joints over its outer
        # surface, then fold the distal phalanges around the haft.
        for j in range(4):
            q = palm+(.044-.029*j)*scale*shaft
            curl = (1.,1.048,.984,.878)[j]
            path = [q+scale*(curl*x*f+z*out+y*shaft) for x,z,y in
                    [(-.041,.019,-.009),(-.007,.043,0),(.025,.046,.001),
                     (.048,.029,.001),(.053,.003,0),(.042,-.023,-.001),
                     (.024,-.032,-.005),(.009,-.029,-.006)]]
            curve(m,hand,path,scale*curl*np.array([.019,.02,.018,.016,.015,.014,.013,.008]),
                  [hide,hide,hide,crease,hide,hide,crease,hide],finish,14,.86,shaft)
            for k,normal in ((2,unit(out+.25*f)),(3,unit(f+.51*out)),(5,unit(f-out))):
                p = path[k]
                knot(m,hand,p,(.017*scale,.014*scale,.017*scale),hide,finish)
                fold = p+scale*.0164*normal
                curve(m,hand,[fold+.009*scale*shaft-.003*scale*normal,fold,
                              fold-.009*scale*shaft-.003*scale*normal],
                      scale*np.array([.0006,.001,.0006]),[hide,crease,hide],finish,6,steps=2)
            nail = path[6]-.011*scale*out
            curve(m,hand,[nail+.011*scale*f,nail,nail-.016*scale*f+.002*scale*out],
                  scale*np.array([.004,.01,.001]),[crease,SLATE,COAL],HIDE,9,.36,out)
            curve(m,hand,[palm-.077*scale*f+.021*scale*out,
                          path[1]+.014*scale*out-.017*scale*f,path[2]+.01*scale*out],
                  scale*np.array([.004,.007,.002]),[hide,hide,crease],finish,9)
        path = [palm+scale*(x*f+y*shaft+z*out) for x,y,z in
                [(-.033,.001,.024),(-.044,.036,.012),(-.023,.053,-.026),
                 (.011,.041,-.044),(.028,.017,-.048),(.029,.002,-.046)]]
        curve(m,hand,path,scale*np.array([.026,.025,.023,.021,.017,.007]),
              [hide,hide,hide,crease,hide,hide],finish,14,.91,shaft)
        knot(m,hand,path[3],(.022*scale,)*3,hide,finish)
        curve(m,hand,[path[3]-.017*scale*out,path[4]-.016*scale*out,path[5]-.007*scale*out],
              scale*np.array([.006,.013,.003]),[crease,SLATE,COAL],HIDE,10,.36,out)


def claw(m, bone, palm, s, length, skin, bright):
    rake = length>.18
    pit = m.name.startswith('pit-')
    witch = m.name.startswith('succubus')
    k = 1.44 if pit else .76 if witch else 1.09 if rake else 1
    for j in range(4):
        i = j-1.5
        q = palm+k*v(.019,-.009,.024*i)
        end = q+k*v(.103-.014*abs(i),-.044-.017*abs(i),(.048 if rake else .024)*i)
        extension = (1.03,1.15,1.,.817)[j if s>0 else 3-j]
        end = q+extension*(end-q)+k*.006*sin(j*2.7)*Y
        knuckle = q+k*v(.032,.014-.007*abs(i),.006*i)
        middle = .51*knuckle+.49*end+k*v(.018,.012,.003*i)
        path = [q-.027*k*X,knuckle,.5*(knuckle+middle)+.004*k*Y,middle,
                .5*(middle+end)+.002*k*X,end]
        curve(m,bone,path,k*np.array([.019,.017,.012,.014,.011,.014]),
              [skin,skin,skin,'713025',skin,WINE],FLESH,14,.85)
        for p,radius in ((knuckle,.017),(middle,.014),(end,.016)):
            knot(m,bone,p,(radius*k,radius*k,.89*radius*k),skin)
        start = palm+k*v(-.023,.032,.011*i)
        curve(m,bone,[start,start+k*v(.036,.007,.01*i),knuckle+.014*k*Y,middle+.008*k*Y],
              k*np.array([.003,.006,.003,.001]),[skin,skin,skin,WINE],FLESH,9)
        for h in SIDES:
            curve(m,bone,[end+k*v(-.009,.006,.013*h),end+k*v(.009,-.002,.015*h),
                          end+k*v(.024,-.022,.009*h)],
                  k*np.array([.002,.005,.001]),[skin,WINE,COAL],HIDE,8)
        if rake:
            # Folds on the gripping side and the tapered carapace over
            # each proximal joint. Rotate the tendon with the splayed ray.
            for phalanx in (knuckle,middle):
                for f in (-1,0,1):
                    p = phalanx+k*v(.005*f,.012,0)
                    curve(m,bone,[p-.016*k*Z-.011*k*Y,p+.006*k*Y,
                                  p+.016*k*Z-.011*k*Y],
                          [.001,.0035,.001],[WINE,skin,WINE],FLESH,10,.71,X,5)
            for f in SIDES:
                path = [start+.006*f*Z,knuckle+.014*Y+.008*f*Z,
                        middle+.01*Y+.01*f*Z,end+.008*Y+.009*f*Z]
                curve(m,bone,path,[.003,.006,.004,.002],
                      [WINE,skin,'ac4933',WINE],FLESH,14,.62,Y,5,fibres=True)
        arc = length*(1-.12*abs(i))
        curve(m,bone,[end,end+arc*v(.156,-.104,.068*i),
                      end+arc*v(.22,-.354,.141*i),end+arc*v(.117,-.614,.153*i),
                      end+arc*v(-.159,-.792,.144*i)],
              k*np.array([.017,.019,.015,.009,.0005]),
              [WINE,'743325',EMBER,FIRE,HOT] if bright else
              [WINE,'76543b',HORN,LINEN,IVORY] if rake else [COAL,SLATE,'69524b',SLATE,COAL],
              LIGHT if bright else HIDE,32 if rake else 14,.79,
              steps=11 if rake else 5,enamel=rake)
        if rake:
            for sign in SIDES:
                pts = [end+.012*sign*Z,
                       end+arc*v(.156,-.104,.068*i)+.015*sign*Z,
                       end+arc*v(.22,-.354,.141*i)+.013*sign*Z,
                       end+arc*v(.117,-.614,.153*i)+.006*sign*Z,
                       end+arc*v(-.159,-.792,.144*i)]
                curve(m,bone,pts,[.003,.004,.003,.0015,.00034],
                      [WINE,'703126',EMBER if bright else '996339',FIRE if bright else LINEN],
                      HIDE,10,.44,Z,5)
    q = palm+k*v(.038,.021,-.054*s)
    curve(m,bone,[palm,q,q+k*v(.058,-.017,-.057*s),q+k*v(.072,-.084,-.057*s)],
          k*np.array([.023,.021,.016,.001]),[skin,skin,COAL,FIRE if bright else HORN],HIDE,14)


def forged(m, bone, axis, edge, rows, gold=False, hot=False):
    """A continuous thick spine and a polished bevel ending in a keen edge."""
    normal = np.cross(unit(axis), unit(edge))
    section = [(-1,0,HOT if hot else EDGE if gold else STEEL),
               (-.89,.38,EMBER if hot else GOLD if gold else ASH),
               (-.77,.54,COAL),(-.32,.82,SLATE),(-.24,.91,BRONZE),
               (-.17,.69,'3b2420'),(0,.61,COAL),(.23,.91,SLATE),
               (.42,1,ASH),(.71,.81,COAL),(.91,.42,SLATE),(1,0,GOLD if gold else STEEL)]
    profile = section+[(x,-z,c) for x,z,c in reversed(section[1:-1])]
    # Wind from the cutting edge towards the underside. The ring must
    # turn in the same sense as edge x normal for outward bevel normals.
    profile.reverse()
    n = len(profile)
    start = len(m.xyz)
    # Subdivide each forging between changes of section, preserving both
    # the sharp transition to the tang and the original strike point.
    samples = []
    points,widths,depths = zip(*rows)
    for i in range(4*(len(rows)-1)+1):
        t = i/(4*(len(rows)-1))
        samples.append((spline(points,t),max(.001,spline(widths,t)),
                        max(.0009,spline(depths,t))))
    for i,(p,w,d) in enumerate(samples):
        for x,z,tint in profile:
            g = .86+.096*cos(i*.49+x*7)+.031*sin(i*1.51+x*19)
            m.point(bone,p+w*x*edge+z*d*normal,colour(tint)*g,INLAY if gold else METAL)
        if i:
            m.join(start+n*(i-1),n)
    # A centre fan keeps both fluted ends watertight without spanning
    # concave bevels or forming a sliver at the tip.
    for index in (0,len(samples)-1):
        p = samples[index][0]
        c = m.point(bone,p,SLATE,INLAY if gold else METAL)
        base = start+index*n
        for i in range(n):
            a,b = base+i,base+(i+1)%n
            m.tris.append((c,a,b) if index else (c,b,a))
    for sign in SIDES:
        # Keep the inlaid stripe seated on the fuller, fading before
        # the narrow end of the blade and the start of the tang.
        path = [p-.238*w*edge+sign*.91*d*normal for p,w,d in samples[1:-2]]
        thickness = [.155*d for _,_,d in samples[1:-2]]
        curve(m,bone,path,thickness,
              [BRONZE,EMBER if hot else GOLD if gold else ASH,
               FIRE if hot else COPPER if gold else SLATE,COAL],
              LIGHT if hot else INLAY,7,.54,normal,1)


def pole(m, haft, palm, axis, butt, crown, metal, scythe, little):
    trim = COPPER if little else GOLD
    axis = unit(axis)
    m.tube(haft,metal,butt,crown,.019,.016,24,METAL)
    # Fluted shaft, turned ferrules and overlapping leather binding.
    across = unit(np.cross(axis,Z))
    for j in range(7):
        a = tau*j/7
        out = Z*cos(a)+across*sin(a)
        for t0,t1 in ((.083,.293),(.307,.451),(.602,.788),(.804,.918)):
            p = butt+(crown-butt)*t0+out*(.019-.003*t0)
            q = butt+(crown-butt)*t1+out*(.019-.003*t1)
            curve(m,haft,[p,.5*(p+q),q],[.001,.002,.001],
                  [metal,'6b4230' if little else SLATE,metal],METAL,6,across=out,steps=2)
    m.loft(haft,metal,[(butt+h*axis,w,w,c) for h,w,c in (
            (-.079,.004,trim),(-.069,.018,BRONZE),(-.052,.018,metal),
            (-.046,.028,trim),(-.04,.031,COPPER),(-.027,.023,metal),
            (-.015,.026,trim),(.006,.021,metal))],21,INLAY,axis,Z,smooth=2)
    ring(m,haft,butt-.044*axis,.029,trim,axis,Z,wire=.087)
    for i in (.009,.078,.297,.463,.586,.795,.922,.996):
        p = butt+i*(crown-butt)
        band(m,haft,p,axis,.025 if i<.9 else .033,.027,metal,trim)
    for i in range(10):
        p = palm+(.018*i-.092)*axis
        m.tube(haft,'542f27',p-.008*axis,p+.008*axis,.021,.019,12,HIDE)
    path = [palm+(.168*t-.094)*axis+.021*(Z*cos(9*t*tau)+across*sin(9*t*tau))
            for t in np.linspace(0,1,118)]
    curve(m,haft,path,[.0018]*len(path),['2f1715','88523b','39211d'],HIDE,6,across=axis,steps=1)
    m.loft(haft,metal,[(crown+t*axis,r,r,col) for t,r,col in
                       [(-.107,.023,trim),(-.088,.029,BRONZE),(-.062,.021,metal),
                        (-.046,.029,metal),(-.036,.035,trim),(-.025,.034,metal),
                        (-.017,.041,BRONZE),(.024,.043,trim)]],18,INLAY,smooth=2,axis=axis,across=Z)
    if scythe:
        rows = [(crown+v(x,y),w,d) for x,y,w,d in
                [(-.142,0,.026,.016),(-.057,-.003,.067,.028),(0,0,.081,.033),
                 (.112,.054,.083,.027),(.25,.079,.08,.024),(.398,.059,.073,.021),
                 (.526,.001,.059,.017),(.63,-.099,.036,.01),(.696,-.239,.002,.002)]]
        forged(m,haft,X,Y,rows,True,True)
        for s in SIDES:
            path = [p+s*w*Y for p,w,_ in rows]
            curve(m,haft,path,np.linspace(.011,.003,len(path)),
                  ([FIRE]*len(path)) if s<0 else [GOLD]*len(path), LIGHT if s<0 else INLAY,10)
            mask(m,haft,crown+.039*s*Z,.069,trim)
            for i in range(6):
                p,w,d = rows[i+2]
                seam(m,haft,p+.76*w*Y+d*s*Z,p-.67*w*Y+d*s*Z,Z*s,.003)
        for i in range(4):
            p = crown+v(.039,.067-.041*i)
            curve(m,haft,[p,p+v(-.088,.026),p+v(-.153,.016),p+v(-.201,-.047)],
                  [.032,.021,.014,.001],[BRONZE,GOLD,COAL,COPPER],METAL,12)
        for i in range(39):
            t = i/39
            p = spline([c+w*Y for c,w,_ in rows[2:]],t)
            height = .052+.029*cos(i*1.87)+.015*sin(i*2.7)
            curve(m,haft,[p-.008*Y,p+.016*Y,p+v(-.015,.72*height),
                          p+v(.004*sin(i)-.012,height+.012,.006*cos(i))],
                  [.01,.009,.005,.0004],[HOT,FIRE,EMBER,'ab2219'],LIGHT,7,.45,Z,3)
        for j in range(2):
            for i in range(1,21):
                t = i/23
                p = spline([c for c,w,d in rows[2:]],t)
                w = spline([w for c,w,d in rows[2:]],t)
                d = spline([d for c,w,d in rows[2:]],t)
                a = p+.37*w*Y+(1-2*j)*d*Z
                m.vane(haft,a-.012*X-.22*w*Y,a+.012*X+.18*w*Y,.004,Z,
                       '5b301f',GOLD,INLAY,.51)
    else:
        for i in (-1,0,1):
            w = i*(.111 if little else .128)
            p = crown+v(w,.063)
            if i:
                curve(m,haft,[crown-.03*Y,crown+.36*w*X,crown+.83*w*X,p],
                      [.037,.024,.021,.017],[metal,metal,trim,metal],INLAY,14,steps=5)
                curve(m,haft,[crown+.24*w*X,crown+v(.64*w,-.02),crown+v(.81*w,-.072)],
                      [.022,.018,.001],[trim,metal,trim],INLAY,12)
            else:
                m.tube(haft,metal,crown,p,.023,.019,14,INLAY)
            peak = .207 if i else .28
            band(m,haft,p+.057*Y,Y,.019,.016,metal,trim)
            for sign in SIDES:
                curve(m,haft,[p+.014*sign*Z,p+v(.006*i,.065,.014*sign),
                              p+v(.002*i,.093,.017*sign),p+v(0,peak*.81,.005*sign)],
                      [.002,.004,.003,.0006],[COPPER,trim,GOLD,BRONZE],INLAY,8,across=X)
            forged(m,haft,Y,X,[(p+t*Y,r,d) for t,r,d in
                   [(-.019,.017,.016),(.064,.015,.013),(.084,.017,.011),
                    (.093,.036,.018),(.113,.029,.015),(peak,.001,.001)]],True)
            for sign in SIDES:
                a = p+v(.019*sign,.108)
                curve(m,haft,[a,a+v(.018*sign,-.023),a+v(.025*sign,-.054)],
                      [.012,.009,.001],[metal,BRONZE,trim],INLAY,10)


def sword(m, blade, palm, guard, d, burning):
    edge = v(.996,.087)
    m.tube(blade,COAL,palm-.165*d,palm+.113*d,.029,.031,16,HIDE)
    band(m,blade,palm-.142*d,d,.039,.037,SLATE,COPPER)
    band(m,blade,palm+.105*d,d,.043,.039,SLATE,COPPER)
    m.spike(blade,COAL,palm-.114*d,palm-.254*d,.055,METAL,12)
    ring(m,blade,guard,.078,COPPER,Z,Y,wire=.26)
    for i in range(15):
        a = tau*i/15
        normal = cos(a)*edge+sin(a)*d
        p = guard+.079*normal
        for sign in SIDES:
            q = p+sign*.02*Z
            m.tube(blade,'a97143',q,q+.006*sign*Z,.007,.004,9,METAL)
    for i in range(7):
        t = i/7
        p = palm+(.22*t-.124)*d
        band(m,blade,p,d,.032,.029,'4b3225','774932')
    ring(m,blade,palm-.155*d,.052,'925d37',d,Z,wire=.17)
    for sign in SIDES:
        ring(m,blade,guard+.013*sign*Z,.079,'764836',Z,Y,wire=.103)
        a = guard+.079*sign*edge
        curve(m,blade,[a,guard+.147*sign*edge-.016*d,guard+.214*sign*edge,
                       guard+.242*sign*edge+.069*d],
              [.044,.028,.021,.001],[SLATE,COAL,SLATE,COPPER],METAL,16)
        for i in range(4):
            p = guard+(.173+.054*i)*d+sign*(.09-.008*i)*edge
            curve(m,blade,[p-.016*sign*edge,p+.012*sign*edge,p+.037*sign*edge-.047*d],
                  [.018,.012,.001],[COAL,SLATE,EMBER if burning else ASH],METAL,10)
    forged(m,blade,d,edge,[(guard+t*d,w,z) for t,w,z in
            [(.068,.063,.029),(.107,.102,.034),(.142,.112,.041),(.174,.096,.038),
             (.348,.078,.033),(.445,.059,.027),(.573,.002,.002)]],hot=burning)
    for s in SIDES:
        a = guard+.118*d
        if burning:
            curve(m,blade,[a+.036*s*Z,a+.18*d+.036*s*Z,a+.43*d+.004*s*Z],
                  [.008,.006,.001],[EMBER,FIRE,HOT],LIGHT,10)
            fire(m,blade,palm+.061*s*Z,.154)
        for i in range(15):
            height = .146+.02*i
            width = np.interp(height,[.142,.174,.348,.445],[.112,.096,.078,.059])
            depth = np.interp(height,[.142,.174,.348,.445],[.041,.038,.033,.027])
            for sign in SIDES:
                p = guard+height*d+.53*width*sign*edge+.93*depth*s*Z
                m.vane(blade,p-.007*d,p+.011*d+sign*.013*edge,.004,Z*s,
                       '713e2c' if burning else '31262a',FIRE if burning else STEEL,
                       LIGHT if burning else METAL,.34)
        for i in range(2):
            start = a+(.037+.139*i)*d
            chain(m,blade,[start-(.099-.017*i)*edge,start+.054*s*Z+.041*d,
                           start+(.097-.02*i)*edge+.086*d],10,.011,'726661')


def sickle(m, blade, palm, elite):
    d = unit(v(-.66,-.81))
    m.tube(blade,COAL,palm-.062*d,palm+.082*d,.014,.013,16,HIDE)
    band(m,blade,palm+.055*d,d,.022,.025,SLATE,COPPER)
    for sign in SIDES:
        p = palm+.051*d
        across = sign*unit(np.cross(Z,d))
        curve(m,blade,[p,p+.023*across,p+.042*across-.019*d,p+.047*across-.057*d],
              [.008,.011,.007,.001],[BRONZE,SLATE,COPPER,GOLD],INLAY,9,.63,across=Z)
        m.tube(blade,GOLD,p+.018*sign*Z,p+.023*sign*Z,.007,.004,8,METAL)
    edge = unit(np.cross(Z,d))
    rows = [(palm+v(x,y),w,h) for x,y,w,h in [(-.041,-.052,.011,.008),(-.084,-.091,.028,.011),
             (-.133,-.128,.027,.009),(-.169,-.183,.023,.008),
             (-.196,-.236,.014,.005),(-.201,-.297,.001,.001)]]
    forged(m,blade,d,edge,rows,False,elite)
    for i,(p,w,h) in enumerate(rows[:-1]):
        a = p-w*edge
        curve(m,blade,[a,a-.018*edge,a-.034*edge-.036*d],
              [.012,.008,.001],[COAL,SLATE,COPPER],INLAY,10)
    if elite:
        curve(m,blade,[p+w*edge for p,w,_ in rows],
              [.004]*len(rows),[EMBER,EMBER,FIRE,FIRE,EMBER,FIRE],LIGHT,10)
