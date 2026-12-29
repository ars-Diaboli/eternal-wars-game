"""Close-combat hide, plumage and anatomy for the marsh creatures."""
from math import cos, sin, tau

import numpy as np
from . import swamp_hide as hide

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  SHADOW, SIDES, TEAM, X, Y, Z, blend, colour, unit, v)

SCALE, VEIN, FEATHER = 16, 9, 11
INK, BLOOD, MOSS = '181416', '69262d', '5c662f'


def strip(m, count, reverse=False):
    """Connect the last two rows of an open surface."""
    for k in range(len(m.xyz)-2*count, len(m.xyz)-count-1):
        a, b = k+count, k+count+1
        if reverse:
            m.tris.extend([(k, b, k+1), (k, a, b)])
        else:
            m.tris.extend([(k, k+1, b), (k, b, a)])


def plume(m, bone, a, b, width, normal, base, tip, bend=.32):
    """Lapped, asymmetric vanes with the quill standing proud of both webs."""
    edge = unit(np.cross(b-a, normal))
    face = unit(np.cross(edge, b-a))
    def put(p, colour, u, t):
        k = m.point(bone, p, colour, FEATHER)
        m.finish[k] = (FEATHER, u, t)
        return k
    for s in SIDES:
        root = put(a, base, .5, 0)
        for i, (t, r) in enumerate(((.13,.53),(.27,.85),(.44,1),(.62,.92),(.77,.74),(.92,.38))):
            q = a+t*(b-a)+width*4*t*(1-t)*bend*face
            first = len(m.xyz)
            for u in (-1, -.12, 0, .13, 1):
                h = r*(.19*(1-u*u)+s*(.035*(1-abs(u))+.066*(u==0)))
                w = u*r*(.88 if s*u < 0 else 1.03)
                p = q+width*(s*w*edge+h*face)
                put(p, tip if t>.5 or (u==0 and i>0) else base, .5+.5*s*u, t)
            if i:
                strip(m, 5)
            else:
                for j in range(first, first+4):
                    m.tris.append((root, j+1, j))
        last = put(b, tip, .5, 1)
        for j in range(first, first+4):
            m.tris.append((j, j+1, last))


def scute(m, bone, p, normal, along, length, width, paint, edge, finish=SCALE, n=10):
    """Raised scale. Large plates have a rolled rim and a shallow vaulted centre."""
    d = unit(normal)
    axis = unit(along-d*np.dot(along, d))
    r = min(length, width)
    if n < 12:
        rings = [(p-.14*r*d, .95*length,.96*width), (p, length,width,edge),
                 (p+r*(.29*d+.078*axis), .71*length,.68*width),
                 (p+r*(.39*d+.13*axis), .31*length,.29*width)]
    else:
        rings = [(p-.19*r*d, .88*length,.9*width,INK), (p-.065*r*d,length,width),
                 (p, length,width,edge), (p+.105*r*d,.94*length,.93*width,edge),
                 (p+.139*r*d,.91*length,.89*width), (p+.29*r*d,.7*length,.68*width),
                 (p+r*(.4*d+.093*axis),.42*length,.38*width),
                 (p+r*(.43*d+.121*axis),.18*length,.16*width)]
    m.loft(bone, paint, rings, n, finish, d, axis)


def stud(m, bone, p, normal, r, metal=GOLD, centre=BRONZE):
    d = unit(normal)
    axis = X if abs(d[0])<.9 else Y
    m.loft(bone, metal, [(p-.24*r*d,r,r,BOOT), (p,r,r), (p+.1*r*d,.96*r,.96*r,EDGE),
                         (p+.12*r*d,.77*r,.77*r), (p+.11*r*d,.64*r,.64*r,SHADOW),
                         (p+.26*r*d,.61*r,.61*r,centre), (p+.44*r*d,.34*r,.34*r,centre)],
           14, METAL, d, axis)


def eye(m, bone, p, d, radius, iris, slit=True, lid=None):
    """Convex iris, limbal ring and folded lids in the socket's local plane."""
    d = unit(d)
    w = unit(np.cross(Y, d))
    up = np.cross(d, w)
    owl = 'owlbear' in m.name
    amphibian = 'kappa' in m.name
    bull = 'gorgon' in m.name
    r = radius*(1.25 if owl else 1.16 if amphibian else 1.45 if 'wyvern' in m.name else 1.31)
    p = p+(.14*r if not amphibian else .037*r)*d
    slope = (.54 if owl else .036 if amphibian else .26)*np.sign(d[2])
    m.loft(bone, INK, [(p-.69*r*d,.72*r,.96*r), (p-.22*r*d,1.05*r,1.29*r),
                       (p+.15*r*d,.99*r,1.16*r), (p+.395*r*d,.802*r,.874*r)],
           28, CLOTH, d, up, smooth=3)
    pupil = (.62,.21) if bull else (.5,.54) if not slit else (.185,.665)
    hues = colour(iris)
    n = 48
    for i,(depth,t) in enumerate(((.294,0),(.431,.09),(.53,.21),(.65,.48),(.729,.78),(.755,.95),(.761,1))):
        for j in range(n):
            a = tau*j/n
            x = sin(a)*(.905*(1-t)+pupil[0]*t)
            y = cos(a)*(.856*(1-t)+pupil[1]*t)
            q = p+r*(depth*d+y*up-x*w)
            # Vary individual iris fibres under a soft, directional lid shadow.
            streak = 1+.17*sin(j*4.9+i*.18)+.115*sin(j*2.7-i*.23)
            tint = (.12,.42,1.1,1.62,1.12,.47,.12)[i]
            m.point(bone,q,hues*streak*tint*(1-.46*y),CLOTH)
        if i:
            m.join(len(m.xyz)-2*n,n)
    m.loft(bone,'0d0b0b',[(p+r*t*d,r*pupil[1]*f,r*pupil[0]*f)
                            for t,f in ((.67,1.23),(.763,1.03),(.794,.75),(.814,.24))],
           28, CLOTH, d,up)
    for x,y,z,size in ((-.16,.19,.81,.104),(-.32,.08,.742,.05),(.24,-.39,.71,.043)):
        m.oval(bone,'fff1cb',p+r*(z*d+y*up+x*w),(r*size,)*3,12,LIGHT)
    for s in SIDES:
        outer, fold, margin = [], [], []
        opening = 1.015 if amphibian else .56 if s==1 and owl else .68 if s==1 else .81
        for j in range(9):
            a = tau*j/16
            h = sin(a)
            height = s*opening*h-slope*cos(a)
            outward = s*up*h+w*cos(a)
            q = p+r*(1.31*cos(a)*w+height*up+(.095+.59*h)*d)
            b = r*(.068+(.21 if s==1 else .16)*h)
            margin.append((q+.045*r*d,.43*b))
            outer.append((q+.179*r*outward,b))
            fold.append((q+r*(.402*outward-.18*d),1.41*b))
        horn(m,bone,fold,lid,SHADOW,FUR if owl else SCALE,12)
        horn(m,bone,outer,lid,'996741' if amphibian else lid,FUR if owl else SCALE,12)
        horn(m,bone,margin,'241b16','593b28',CLOTH,12)


def nostril(m, bone, p, normal, axis, r, paint, rim):
    """Turn a raised nasal wing inward around a recessed, off-centre pit."""
    normal = unit(normal)
    side = unit(np.cross(normal,axis))
    sections = ((-.53,1.27,.81,paint),(-.11,1.49,.96,paint),(.22,1.29,.87,paint),
                (.39,1.08,.67,rim),(.35,.91,.56,'583426'),(.24,.79,.51,INK),(.15,.43,.32,'100d0b'))
    m.loft(bone,paint,[(p+r*(depth*normal+.13*size*side),size*r,b*r,c)
                       for depth,size,b,c in sections],20,SCALE,normal,axis,smooth=2)


def sample(path, steps):
    """Cubic centreline with a monotonic taper and interpolated neighbouring weights."""
    for i, (p, r, bone) in enumerate(path[:-1]):
        q, w, end = path[i+1]
        left = .5*(q-path[max(i-1, 0)][0])
        right = .5*(path[min(i+2, len(path)-1)][0]-p)
        for j in range(steps):
            t = j/steps
            u = 1-t
            center = p+t*t*(3-2*t)*(q-p)+t*u*(u*left-t*right)
            joint = bone if j==0 else interpolate(bone, end, t)
            yield center, u*r+t*w, joint
    yield path[-1]


def interpolate(a, b, t):
    if a==b:
        return a
    if isinstance(a, tuple):
        if isinstance(b, tuple):
            if a[:2] == b[:2]:
                return blend(*a[:2], a[2]*(1-t)+b[2]*t)
            return interpolate(a, a[1], 2*t) if t<.5 else interpolate(b[0], b, 2*t-1)
        if b in a[:2]:
            return blend(*a[:2], a[2]*(1-t)+int(a[1]==b)*t)
        return a if t<.5 else b
    if isinstance(b, tuple):
        return interpolate(b,a,1-t)
    return blend(a,b,t)


def snakeskin(m, control, paint, belly, ground):
    """Stagger individually bevelled scales along a transported frame.

    Shared corners close the seams at the flexing joints. Shorten each
    course as the coil narrows so the last scales still follow the tail.
    """
    royal = m.name == 'royal-haspid'
    fly = m.name == 'serpent-fly'
    count = 24 if fly else 36
    points = list(sample(control, 12))
    u = Z
    rows = []
    walked = 0
    for i, (p, r, joint) in enumerate(points):
        tangent = unit(points[min(i+1, len(points)-1)][0]-points[max(0, i-1)][0])
        u = unit(np.cross(tangent,Y)) if ground else unit(u-tangent*np.dot(tangent,u))
        w = np.cross(tangent, u)
        if i:
            walked += np.linalg.norm(p-points[i-1][0])
            if walked < max(.011, (.225 if fly else .158)*r) and i != len(points)-1:
                continue
        walked = 0
        rows.append((p, r, joint, u, w))
    first = len(m.xyz)
    rim = colour('fbc366' if royal else 'bf965b' if fly else 'dc9e60')
    shadow = .45*colour(paint)
    tone = colour('82603a' if royal else paint)
    lining = colour(belly)
    for i, (p, r, joint, u, w) in enumerate(rows):
        for j in range(count):
            angle = tau*j/count
            normal = cos(angle)*u+sin(angle)*w
            m.point(joint, p+r*normal, shadow, 13)
    for i, (p, r, joint, u, w) in enumerate(rows):
        row = first+i*count
        for j in range(i%2, count, 2):
            c = row+j
            a, b = row+(j+1)%count, row+(j-1)%count
            if i == 0:
                m.tris.extend([(b,c,c+count),(c,a,c+count)])
                continue
            if i == len(rows)-1:
                m.tris.extend([(a,c,c-count),(c,b,c-count)])
                continue
            centre = m.xyz[c]
            outer = centre-p
            tint = lining if sin(tau*j/count)>.71 else tone
            tint = tint*(1.16+.2*cos(3.47*i+j*4.77))
            m.colours[c] = tint
            m.xyz[c] = centre+.042*outer
            corners = [c-count, a, c+count, b]
            start = len(m.xyz)
            for k, node in enumerate(corners):
                top = (.32,.48,.88,.48)[k]
                q = .863*m.xyz[node]+.137*centre+top*.046*outer
                gold = (.018,.104,.414,.104)[k] if not fly else (.018,.055,.155,.055)[k]
                m.point(joint,q,tint*(1-gold)+rim*gold,13)
            # A second inset leaves a narrow bronze cutting edge rather
            # than spreading its highlight over half of each scale.
            for k, node in enumerate(corners):
                q = .734*m.xyz[node]+.266*centre+.034*outer
                m.point(joint,q,tint*(.81+.16*(k==2)),13)
            for k, node in enumerate(corners):
                l = (k+1)%4
                x, y = start+k, start+l
                m.tris.extend([(node,corners[l],x),(x,corners[l],y),
                               (x,y,x+4),(x+4,y,y+4),(x+4,y+4,c)])
    for i in [0,len(rows)-1]:
        p, r, joint, u, w = rows[i]
        mid = m.point(joint,p,shadow,13)
        for j in range(count):
            a, b = first+i*count+j, first+i*count+(j+1)%count
            m.tris.append((mid,a,b) if i else (mid,b,a))


def coil(m, bone, path, paint, belly, finish=SCALE, sections=None, adorn=True, ground=False):
    """Parallel transport the frame around a bent spine, horn or tail.

    The underside stays beneath the grounded coils. The sides of upright necks
    travel with the original joint weights, including their overlapping scales.
    """
    control = [(p, r, bind[0] if bind else bone) for p,r,*bind in path]
    radius = max(r for _, r, _ in control)
    broad = radius>.074
    if broad and adorn and finish == SCALE and ('haspid' in m.name or m.name == 'serpent-fly'):
        return snakeskin(m, control, paint, belly, ground)
    count = sections or (28 if broad else 16 if radius>.033 else 10)
    path = list(sample(control, 3 if len(control)>9 else 4))
    tangent = unit(path[1][0]-path[0][0])
    lateral = Z if abs(tangent[2])<.88 else Y
    stations = []
    first = len(m.xyz)
    length = 0
    for i, (p, r, joint) in enumerate(path):
        tangent = unit(path[min(i+1, len(path)-1)][0]-path[max(i-1, 0)][0])
        if i:
            length += np.linalg.norm(p-path[i-1][0])
        lateral = unit(np.cross(Y, tangent)) if ground else unit(lateral-tangent*np.dot(tangent,lateral))
        under = np.cross(tangent, lateral)
        if ground:
            under, lateral = (unit(np.cross(tangent,-lateral)), -lateral)
        start = len(m.xyz)
        for j in range(count):
            angle = tau*j/count
            d = cos(angle)*lateral+sin(angle)*under
            q = p+r*d
            shade = belly if sin(angle)>.58 else paint
            k = m.point(joint, q, shade, finish)
            if finish == SCALE:
                m.finish[k] = (SCALE, .62*j/count, length/5.6)
        if i:
            m.join(start-count, count)
        if broad and adorn and finish==SCALE and r>.018:
            stations.append((p, r, joint, lateral, under, tangent, length))
    for j in range(1, count-1):
        m.tris.extend(((first, first+j+1, first+j), (start, start+j, start+j+1)))
    if not stations:
        return
    motion = m.joints[bone][0].split('_')[0] if isinstance(bone,int) else ''
    if motion == 'Tail' and m.name != 'chaos-hydra':
        rows = 22 if 'hydra' in m.name or 'wyvern' in m.name else 17
        hide.courses(m,count,len(path),rows,12,paint,belly,extent=(.05,.88))
    if motion == 'Neck' and 'hydra' not in m.name:
        rows = 22 if 'wyvern' in m.name else 10
        hide.courses(m,count,len(path),rows,14,paint,belly,reverse=True,arc=(2.54,4.32))
    if motion == 'Neck' and m.name == 'hydra':
        hide.courses(m,count,len(path),11,9,paint,belly,reverse=True,arc=(2.57,4.25))
    haspid = 'haspid' in m.name
    neck = 'Neck' in m.joints[bone][0] if isinstance(bone,int) else False
    row, last = 0, -.2
    for p,r,joint,side,down,tangent,distance in stations:
        if distance-last < max(.025, .32*r):
            continue
        last = distance
        row += 1
        if haspid and not ground:
            continue
        n = 14 if ground else 10 if neck else 9
        for j in range(n):
            angle = tau*(j+.5*(row%2))/n
            d = cos(angle)*side+sin(angle)*down
            if sin(angle)>.52:
                continue
            edge = ('d29554' if haspid else paint if row%3 else belly)
            q = p+.972*r*d
            # One overlapping diamond between neighbouring scale rows.
            w = unit(np.cross(tangent,d))
            root = len(m.xyz)
            for x,y,z in ((.33,0,0),(.03,.297,.013),(-.39,0,.057),(.03,-.297,.013),(0,0,.13)):
                m.point(joint, q+r*(x*tangent+y*w+z*d), edge if x<0 or abs(y)>.2 else paint, SCALE)
            for k in range(4):
                m.tris.append((root+k,root+4,root+(k+1)%4))
        if neck and not haspid and ('hydra' in m.name or 'wyvern' in m.name):
            # Layer the nape while keeping a light, flexible throat shield.
            for s in SIDES:
                d=unit(s*side-.46*down)
                q=p+.966*r*d
                scute(m,joint,q,d,tangent,.58*r,.47*r,paint,belly,METAL,8)
                if row%2==0:
                    fang(m,joint,q+.09*r*d,q+r*(.61*d-.62*tangent),
                         .18*r,belly,-.14*r*tangent,METAL)
        if neck and not haspid:
            q = p+.976*r*down
            m.loft(joint, belly, [(q-.34*r*down-.74*r*side+.19*r*tangent,.18*r,.056*r,paint),
                                   (q-.047*r*down-.39*r*side,.29*r,.083*r),
                                   (q+.037*r*down-.071*r*tangent,.32*r,.094*r),
                                   (q-.047*r*down+.39*r*side,.29*r,.083*r),
                                   (q-.34*r*down+.74*r*side+.19*r*tangent,.18*r,.056*r,paint)],
                   8, SCALE, side, tangent)


def horn(m, bone, path, paint, edge, finish=CLOTH, n=10):
    coil(m, bone, path, paint, edge, finish, n, False)


def fang(m, bone, p, q, r, shade=IVORY, bend=None, finish=CLOTH):
    axis = unit(q-p)
    across = Z if abs(axis[2])<.9 else X
    if bend is None:
        bend = r*X
    m.loft(bone, shade, [(p,r,r,'84623e'), (p+.18*(q-p)+.59*bend,1.05*r,.96*r),
                         (p+.54*(q-p)+bend,.73*r,.61*r),
                         (p+.82*(q-p)+.63*bend,.38*r,.31*r),
                         (q,.054*r,.046*r)], 9, finish, axis, across, smooth=2)


def paw(m, bone, p, paint, span, web):
    narrow = m.name in ('lizardman','lizard-warrior','shaman','witch-doctor')
    drake = 'wyvern' in m.name
    span *= .94 if narrow else 1
    m.loft(bone, paint, [(p-.056*X,.026,.037*span), (p-.017*X,.049,.061*span),
                         (p+.047*X,.044,.086*span), (p+.083*X,.035,.092*span),
                         (p+.107*X,.019,.066*span)], 16, SCALE, X, Y, smooth=3)
    tips = []
    for i in (-1.5,-.5,.5,1.5):
        d = unit(X+i*(.51 if web else .39)*Z)
        start = p+.034*X+.035*span*i*Z
        toe = p+span*v(.16-.021*abs(i), -.013, (.112 if web else .069)*i)
        arch = (.02 if web else .024)*Y
        r = span*(.022 if narrow or web else .03)
        m.loft(bone, paint, [(start,r,r), (.67*start+.33*toe+arch*.54,r*1.14,r*1.17),
                             (.44*start+.56*toe+arch*.76,r*.94,r*.96),
                             (.19*start+.81*toe+arch*.56,r*1.08,r*1.04),
                             (toe,.76*r,.81*r)], 11, SCALE, d, Y, smooth=3)
        tips.append(toe)
        for j in range(4):
            t = .25+.16*j
            q = start*(1-t)+toe*t+arch*(.63*sin(t*3.14))+r*.98*Y
            scute(m, bone, q, Y, d, .016*span, r*.76, paint, '90754c' if web else paint, n=7)
        if web:
            end = toe+.045*d-.021*Y
            m.loft(bone,'ad8550', [(toe,r*.76,r*.83),(end-.014*d,r*.43,r*.63),
                                    (end,.003,.006)], 9, SCALE, d, Y, smooth=2)
            tips[-1]=end
        else:
            tip = toe+(.067 if drake else .055)*d-.029*Y
            # The claw emerges through a fleshy cuticle. The hollow lower
            # edge and flattened sides leave the hook clear in profile.
            m.loft(bone,paint,[(toe+t*r*d,r*ry,r*rz,c) for t,ry,rz,c in (
                (-.71,.89,.86,paint),(-.21,1,.97,paint),(.18,.92,.89,'897155'),
                (.24,.77,.71,'3f3128'))],14,SCALE,d,Y,smooth=2)
            nail='443426' if narrow else '594638'
            delta=tip-toe
            m.loft(bone,nail,[(toe+t*delta+y*r*Y,a*r,b*r,c) for t,y,a,b,c in (
                (-.18,.06,.65,.64,INK),(.16,.3,.76,.62,nail),(.44,.8,.61,.41,'856746'),
                (.74,.73,.32,.22,'72543b'),(.93,.28,.134,.093,'b29869'),
                (1,0,.032,.029,INK))],14,METAL,delta,Y,smooth=3)
            for j in SIDES:
                pad=.54*start+.46*toe+.64*r*j*np.cross(d,Y)
                scute(m,bone,pad+.023*Y,j*np.cross(d,Y),d,.024*span,.012*span,paint,'735739',n=8)
        if web:
            m.loft(bone,'956638',[(end-.014*d,.009,.011),(end,.012,.017),
                                   (end+.011*d,.008,.013),(end+.016*d,.004,.006)],
                   12,SCALE,d,Y,smooth=2)
    if web:
        for a,b in zip(tips,tips[1:]):
            for i in range(13):
                t = i/12
                edge = a+t*(b-a)-(.064*X+.003*Y)*sin(3.14*t)
                for j in range(9):
                    u = j/8
                    q = p+u*(edge-p)-.018*sin(3.14*u)*Y+.004*sin(3.14*t)*Y
                    m.point(bone,q,'b98e54' if j==8 else '907442',SCALE)
                if i:
                    strip(m,9,True)


def leg(m, leg, shin, hip, knee, foot, s, bulk, paint):
    z = s*Z
    knee_bone = blend(leg,shin,.45)
    m.loft(leg, paint, [(foot-.018*Y,.059,.046,paint,shin),
                         (foot+.026*Y-.009*X,.057,.048,paint,shin),
                         (foot+.065*Y-.011*X,.053,.054,paint,shin),
                         (knee-.051*Y,.073,.065,paint,shin),
                         (knee-.021*Y,.074,.071,paint,blend(leg,shin,.83)),
                         (knee,.071,.068,paint,knee_bone),
                         (knee+.034*Y,.076,.079), (.52*knee+.48*hip+.028*z,bulk*.97,bulk*.89),
                         (.31*knee+.69*hip+.041*z,bulk*1.13,bulk),
                         (hip+.013*Y,bulk*1.29,bulk*.96),
                         (hip+.084*Y,bulk*1.08,bulk*.89),
                         (hip+.112*Y,bulk*.71,bulk*.66)], 21, SCALE)
    if m.name == 'basilisk' or 'wyvern' in m.name:
        rows,cols=15,16
    elif m.name == 'chaos-hydra':
        rows,cols=8,10
    else:
        rows,cols=10,12
    hide.courses(m,21,12,rows,cols,paint,'68674b',reverse=True,extent=(.055,.95),
                 arc=(-s*tau/4-2.34,4.68))
    for side in (-1,1):
        path = [(hip+.077*Y+.067*z+.044*side*X,.031),
                (hip+.069*z+.054*side*X,.063),
                (.6*hip+.4*knee+.092*z+.034*side*X,.05),
                (knee+.032*Y+.044*z+.029*side*X,.026),
                (knee+.028*z,.012,knee_bone)]
        coil(m,leg,path,paint,paint,sections=13,adorn=False)
    for i in range(5):
        q = knee+(.085+i*.163)*(foot-knee)
        for j in range(5):
            a = -.37+.67*(j+.5*(i%2))
            d = cos(a)*X+sin(a)*z
            scute(m, shin, q+(.068-.005*i)*d,d,Y,.027,.023,paint,
                  '596448' if i%2 else paint, n=7)
    paw(m,shin,foot,paint,.94,False)


def gape(m, h, jaw, at, k, paint, throat, mass, drop, hunter):
    """A dark palate, gum line, and flexible skin from the mouth corner into the cheek."""
    m.loft(h,'491820',[(at(x,y),k*r,k*mass*w) for x,y,r,w in (
        (.049,-.03,.024,.099),(.102,-.031,.019,.106),(.153,-.03,.013,.096),
        (.214,-.029,.011,.081),(.267,-.028,.009,.06),(.286,-.025,.006,.034))],
           18,CLOTH,X,Y,smooth=3)
    if hunter:
        # A closed jaw with small external teeth and a barbel below the chin.
        m.loft(jaw,'39201d',[(at(x,y),k*r,k*w) for x,y,r,w in (
            (.028,-.033,.023,.127),(.13,-.033,.016,.111),(.237,-.035,.014,.078),
            (.278,-.033,.009,.051))],18,CLOTH,X,Y,smooth=3)
    else:
        for j in range(7):
            q=at(.114+j*.018,-.044+.0011*j)
            width=(.084-.006*j)*k*mass
            horn(m,h,[(q+width*t*Z+k*(.006*X+.008*Y)*t*t,.005*k)
                       for t in (-1,-.55,0,.55,1)],'6c2931','ae6253',CLOTH,8)
    for s in SIDES:
        z=s*Z
        for i,col in enumerate(('452728','ad7051' if not hunter else '988352')):
            path=[]
            for x,y,f,w,r in ((.009,-.038,0,.13,.013),(.06,-.035,.13,.126,.012),
                              (.129,-.034,.43,.112,.011),(.202,-.036,.81,.085,.009),
                              (.251,-.036,1,.064,.008),(.28,-.033,1,.03,.006),
                              (.283,-.032,1,0,.005)):
                q=at(x,y-drop*f-.006*i,w*s*mass)
                path.append((q,r*k))
            horn(m,jaw,path,col,throat if i else '683329',SCALE,12)
        for j in range(8):
            a=at(.098+.023*j,-.015-.0012*j,s*mass*(.123-.008*j))
            scute(m,h,a,z+.16*Y,X,.015*k,.009*k,paint,throat if hunter else paint,n=9)
            if hunter and j in (2,4,5,7):
                fang(m,h,a-.005*k*Y,a-k*v(.004,.029),.005*k,'c9b181',.002*k*X)
        if hunter:
            q=at(.223,-.076,.038*s)
            horn(m,jaw,[(q,.009*k),(q+k*v(-.004,-.043),.006*k),
                         (q+k*v(-.024,-.081),.001*k)],throat,'46351e',SCALE,12)
        else:
            for i in range(13):
                t=i/12
                x=.021+.108*t
                for j in range(11):
                    u=j/10
                    y=-.021-u*(.023+.46*t*drop)
                    w=mass*(.13-.024*t-.012*sin(3.14*u)*t+.003*sin(24*u+4*t))
                    q=at(x-.018*sin(3.14*u)*t,y,w*s)
                    m.point(blend(h,jaw,u),q,'8c423c' if i>9 else '542122',CLOTH)
                if i:
                    strip(m,11,s<0)


def reptile(m, h, jaw, at, k, paint, throat, iris, hunter, hydra, dragon):
    """Sculpt the upper jaw, palate and hinged mandible around the old bite pivot."""
    chaos = m.name=='chaos-hydra'
    greater = m.name=='greater-basilisk'
    king = m.name=='wyvern-monarch'
    drop = .111 if hydra else .012 if hunter else .036 if dragon else .115
    depth = .79 if dragon else .86 if hunter else 1
    mass = .74 if dragon else .91 if hydra else 1
    crest = '802237' if chaos else '1c8175' if hydra else '7e824d' if hunter else throat
    bars = 17 if hydra else 23
    m.loft(h, paint, [(at(x,y), ry*k*depth, rz*k*mass) for x,y,ry,rz in (
        (-.131,.009,.054,.072),(-.082,.021,.081,.114),(-.011,.029,.097,.142),
        (.057,.035,.092,.146),(.119,.038,.071,.122),(.173,.025,.052,.098),
        (.214,.019,.044,.087),(.256,.012,.046,.078),(.285,0,.034,.067),(.304,-.009,.019,.04))],
           bars, SCALE, X,Y,smooth=2)
    m.loft(h,'643331',[(at(x,y),ry*k,rz*k*mass) for x,y,ry,rz in (
        (.023,-.017,.028,.115),(.112,-.022,.021,.106),(.208,-.024,.012,.078),
        (.269,-.027,.007,.063),(.289,-.024,.005,.041))],12,CLOTH,X,Y,smooth=2)
    m.loft(jaw, throat if not hydra else paint, [(at(x,y-drop*f),ry*k,rz*k*mass)
           for x,y,f,ry,rz in ((-.058,-.039,0,.045,.089),(.02,-.058,0,.051,.13),
                    (.076,-.059,.18,.043,.124),(.152,-.056,.56,.029,.107),
                    (.219,-.054,.92,.022,.079),(.251,-.051,1,.019,.064),(.282,-.035,1,.01,.03))],
           bars,SCALE,X-.31*Y,Y,smooth=2)
    if not hunter:
        m.loft(jaw,BLOOD,[(at(x,y-drop*f),ry*k,rz*k*mass) for x,y,f,ry,rz in (
            (.004,-.028,0,.041,.092),(.063,-.025,.11,.039,.096),(.124,-.031,.41,.026,.088),
            (.178,-.031,.72,.016,.075),(.239,-.031,.98,.009,.053),(.26,-.033,1,.005,.04))],
               13,CLOTH,X-.36*Y,Y,smooth=2)
    gape(m,h,jaw,at,k,paint,throat,mass,drop,hunter)
    hide.face(m,h,jaw,at,k,paint,throat,mass,drop,hunter)
    for s in SIDES:
        z = s*Z
        socket = at(.101,.051,(.128*mass+.004)*s)
        if hunter:
            iris = 'a4d074' if m.name=='lizard-warrior' else '94ceb5'
        eye(m,h,socket,.35*X+z,(.019 if hunter else .017)*k,iris,True,paint)
        # A long cheek bridge grows from the adductor at the back of the jaw
        # and tapers into the front of the orbit rather than ending at the lip.
        m.loft(h,paint,[(at(x,y,b*mass*s),k*ry,k*rz) for x,y,b,ry,rz in (
            (-.106,.02,.081,.037,.025),(-.057,.027,.113,.054,.043),
            (.005,.032,.132,.052,.034),(.064,.015,.136,.025,.02),
            (.105,.012,.124,.016,.013),(.168,.011,.097,.008,.006))],
               13,SCALE,X,Y,smooth=2)
        m.loft(jaw,paint,[(at(x,y-drop*f,b*mass*s),k*ry,k*rz)
                          for x,y,f,b,ry,rz in ((-.058,-.029,0,.089,.033,.024),
                                (.012,-.048,0,.108,.042,.034),(.079,-.055,.25,.111,.038,.024),
                                (.14,-.058,.56,.091,.022,.021),(.23,-.048,.91,.063,.01,.009))],
               13,SCALE,X-.33*Y,Y,smooth=2)
        # Recessed eye overhung by a swept brow shield and a scalloped lip.
        m.loft(h,paint,[(at(x,y,b*mass*s),k*ry,k*rz) for x,y,b,ry,rz in (
            (-.163,.126,.159,.003,.004),(-.081,.113,.148,.019,.027),(.003,.101,.139,.032,.034),
            (.061,.09,.139,.025,.026),(.109,.079,.13,.017,.023),(.146,.058,.116,.016,.018),
            (.195,.025,.092,.006,.008))],12,SCALE,X-.36*Y,Y,smooth=2)
        lip = [(at(x,y,b*s*mass),k*r) for x,y,b,r in (
            (-.04,-.013,.126,.024),(.038,-.007,.14,.02),(.125,-.014,.112,.014),
            (.197,-.018,.085,.011),(.267,-.024,.069,.009),(.301,-.021,.029,.006))]
        horn(m,h,lip,paint,throat,SCALE)
        nostril(m,h,at(.261,.031,.057*s*mass),z+.86*Y+.35*X,X-.43*Y,.015*k,paint,throat)
        for i in range(5):
            q = at(.099-.037*i,.011+.006*cos(i*2),(.119+.016*sin(i*.8))*s*mass)
            scute(m,h,q,z,X,.042*k,.022*k,paint,throat if hunter else paint,n=9)
        if not hunter:
            for i in range(7):
                a = at(.25-i*.025,-.022,(.065+.009*i)*mass*s)
                size = .109 if i==0 and not dragon else .05 if i==0 else .035-.002*i
                fang(m,h,a,a+k*v(-.023,-size),(.015 if i==0 else .007)*k,
                     'e7d4a3',(.013 if i==0 else .003)*k*X)
                if i < 5:
                    q = at(.231-.023*i,-.039-drop*(.963-.116*i),(.068+i*.007)*s*mass)
                    fang(m,jaw,q,q+k*v(-.012,.025),.006*k,'d8bb86',.003*k*X)
        if hydra:
            # Thin turquoise or carmine membrane indented between the rays.
            def fin(u,t):
                x = .068-.417*t+.185*u*u*t+.019*sin(3.14*t)
                y = .106-.119*u+t*(.052-.236*u)+.086*sin(3.14*t)
                return at(x,y,s*(.087+.058*t+.022*u+.018*sin(3.14*u)))
            for rib in range(6):
                u = rib/5
                horn(m,h,[(fin(u,t),r*k) for t,r in ((0,.019),(.27,.025),(.52,.018),(.81,.011),(1,.001))],
                     paint,crest,SCALE,8)
            for i in range(41):
                u = i/40
                for j in range(10):
                    t = .019+.107*j*(1-.29*abs(sin(tau*2.5*u)))
                    q = fin(u,t)+k*.014*sin(t*3.14)*z
                    m.point(h,q,paint if j<4 or i%8==0 else crest,VEIN)
                    m.finish[-1]=(VEIN,u,t)
                if i:
                    strip(m,10,s<0)
            m.vane(h,fin(.1,.04),fin(.1,.68),.018*k,z,paint,crest,TEAM,.23)
            if chaos or s==1:
                q = at(.25,-.052-drop,.063*s)
                horn(m,jaw,[(q,.006*k),(q-.047*k*Y,.003*k),
                            (q-.095*k*Y+.004*k*X,.001*k)],'8ca338','c0d354',LIGHT,7)
                m.oval(jaw,'acc44b',q-.093*k*Y+.004*k*X,(.006*k,.013*k,.006*k),6,LIGHT)
        elif hunter or dragon:
            for i in range(4):
                root = at(.09-.038*i,.102-.035*i,.095*s*mass)
                t = root+k*v(-.224+.022*i,.039-.021*i,.049*s)
                if dragon:
                    t += k*v(-.053,.099-.025*i,.03*s)
                horn(m,h,[(root,.022*k),(.67*root+.33*t+.015*k*Y,.031*k),
                          (.24*root+.76*t+.018*k*Y,.017*k),(t,.001*k)],
                     paint,crest,SCALE if i!=2 else TEAM)
        elif not greater:
            a = at(.031,.085,.084*s)
            m.vane(h,a,at(-.172,.108,.107*s),.024*k,z,paint,throat,TEAM,.34)
    for i in range(6):
        x = .19-.048*i
        q = at(x,.051+.068*sin((i+.53)*.487)*depth)
        scute(m,h,q,Y+.21*X,X,.043*k,.038*k,paint,paint)
        for s in SIDES:
            p=at(x,.048+.061*sin((i+.53)*.487)*depth,.056*s*mass)
            scute(m,h,p,Y+.81*s*Z,X,.041*k,.025*k,paint,paint,n=7)
    if not (hunter or hydra):
        base = at(.136,-.028-.48*drop)
        split = at(.353,-.082-drop)
        horn(m,jaw,[(base,.019*k),(at(.209,-.024-.69*drop),.015*k),
                    (at(.289,-.044-.82*drop),.011*k),(split,.008*k)],
             '8f5047','b16e60')
        for s in SIDES:
            horn(m,jaw,[(split,.007*k),(at(.386,-.128-drop,.013*s),.006*k),
                        (at(.403,-.167-drop,.029*s),.004*k),(at(.438,-.201-drop,.047*s),.001*k)],
                 '8f5047','bb7b62')
    if king:
        for i in range(-2,3):
            q = at(.088,.063,.043*i)
            horn(m,h,[(q,.018*k),(q+k*v(-.119,.064,.017*i),.024*k),
                      (q+k*v(-.197,.168,.026*i),.018*k),(q+k*v(-.244,.236-.023*abs(i),.031*i),.01*k),
                      (q+k*v(-.222,.309-.035*abs(i),.026*i),.001*k)],'674f31','dfb577',METAL)


def hood(m, neck, flaps, p, k, paint, rim, royal):
    """Arch a cobra hood back from the temples, rolling the lip over the ribs."""
    stations = ((-.547,.131,-.166),(-.434,.22,-.237),(-.32,.306,-.304),(-.217,.377,-.362),
                (-.114,.412,-.379),(-.015,.411,-.341),(.065,.367,-.226),(.116,.294,-.091),
                (.132,.144,.016))
    controls = [(v(x,y,z),1,0) for y,z,x in stations]
    rows = [q for q,_,_ in sample(controls,5)]
    # Fill the occipital sweep with a close-fitting mantle that bridges
    # the vertebrae and the mobile edges of the hood.
    stations=((- .395,-.099,.088,.096),(-.335,-.181,.119,.149),
              (-.244,-.243,.146,.172),(-.139,-.255,.148,.204),
              (-.031,-.209,.151,.208),(.063,-.143,.136,.175),
              (.121,-.086,.092,.146),(.142,-.042,.057,.091))
    m.loft(neck,paint,[(p+k*v(x,y),k*rx,k*rz) for y,x,rx,rz in stations],
           25,SCALE,smooth=3)
    for s in SIDES:
        flap = flaps[s]
        cobra = 'haspid' in m.name
        def surface(i, t, face):
            x,y,z = rows[i]
            depth = (.049-.037*t*t)*face
            return p+k*v(x-.151*(1-t*t)+depth+.012*cos(7*t),
                         y-.056*t*t+.029*sin(3*t),z*t*s)
        start = len(m.xyz)
        border = []
        for i in range(len(rows)):
            for face in (-s,s):
                for j in (range(25) if face==-s else reversed(range(25))):
                    t = j/24
                    q = surface(i,t,face)
                    tint = rim if j>=24 or i>39 else paint
                    joint = blend(neck,flap,t)
                    m.point(joint,q,tint,SCALE)
                    if j==24 and face==1:
                        border.append((q,.016*k,joint))
            if i:
                m.join(len(m.xyz)-100,50)
        end = len(m.xyz)-50
        for j in range(1,49):
            m.tris.extend(((start,start+j+1,start+j),(end,end+j,end+j+1)))
        coil(m,flap,border,rim,'f4c278' if royal else '9b8361',METAL,10,False)
        for side in SIDES:
            d = unit(side*X+.37*s*Z)
            for i in range(4,39,4):
                path = []
                for j in range(15):
                    t = .13+.86*j/14
                    q = surface(i,t,side)
                    q += .009*k*d+.018*k*sin(3.14*t)*Y
                    r = k*(.018+.016*sin(t*3.14))
                    path.append((q,r,.009*k,paint if j<14 else rim,blend(neck,flap,t)))
                m.loft(flap,paint,path,12,SCALE,s*Z+.5*X,Y)
                for j in range(1,14,2):
                    q,_,_,_,joint = path[j]
                    scute(m,joint,q+.006*k*d,d,Y,.021*k,.024*k,paint,rim if royal else paint,n=8)
        # Arched hood ribs form layered flanges, tapering into the throat.
        for i in range(5,39,4):
            path=[]
            for j in range(20):
                t=.05+.947*j/19
                joint=blend(neck,flap,t)
                q=surface(i,t,1)+k*v(.032+.013*sin(3*t),.029*sin(3*t),.006*s)
                path.append((q,.043*k,.016*k,paint,joint))
                if j%2 and not cobra:
                    scute(m,joint,q+.014*k*X,X,Y,.049*k,.039*k,paint,rim,13,12)
            m.loft(flap,paint,path,14,13,s*Z+.5*X,Y)
            edge=[(q-.038*k*Y,.005*k,joint) for q,_,_,_,joint in path]
            coil(m,flap,edge,rim,'eab871',METAL,7,False)
        if cobra:
            # Sweep the mantle from the cheeks to a flexible rim. Each course
            # rolls over the previous one, with a bright edge on the royal hood.
            bronze=colour('efbb62' if royal else 'bf8754')
            shell=colour('a76c2e' if royal else '48565b')
            for side in SIDES:
                for i in range(2,40,2):
                    for j in range(12):
                        t=.038+.081*(j+.45*(i%4==0))
                        q=surface(i,t,side)
                        across=surface(i,t+.015,side)-surface(i,t-.015,side)
                        growth=surface(i-1,t,side)-surface(i+1,t,side)
                        d=unit(s*side*np.cross(across,growth))
                        offset=.045 if side==1 else .018
                        w=.021+.007*sin(.083*i)
                        pigment=shell*(.97+.19*cos(2.6*i+4.9*j))
                        hide.scale(m,blend(neck,flap,t),q+k*offset*d,d,growth+1.4*across,
                                   k*(.048-.01*t),w*k,pigment,bronze,finish=13)
        a = p+k*v(-.283,-.105,.202*s)
        m.vane(flap,a,a+k*v(.103,-.242,.091*s),.03,-X+s*Z,paint,rim,TEAM)
        if royal:
            horn(m,flap,[(p+v(x,y,z*s),r) for x,y,z,r in (
                (.067,.092,.119,.042),(-.126,.153,.204,.054),(-.28,.141,.266,.045),
                (-.39,.102,.292,.036),(-.471,.036,.313,.021),(-.503,-.082,.318,.002))],
                'b57a38',EDGE,METAL,18)
        if cobra:
            for i in range(10):
                q=surface(37-3*i,.94,1)
                end=q+k*v(-.125-.064*royal,-.066-.013*i,.046*s)
                m.loft(flap,paint,[(q-.049*k*s*Z,.02*k,.041*k),
                                 (q,.049*k,.027*k,rim),
                                 (.57*q+.43*end+.028*k*Y,.034*k,.019*k),
                                 (.26*q+.74*end+.033*k*Y,.021*k,.013*k),
                                 (end,.001*k,.001*k,rim)],16,13,end-q,Y,smooth=4)


def cobra(m, h, jaw, p, paint, bronze, royal):
    """Engraved scales over the brow, nasal pits, gums and the bones of the jaw."""
    for s in SIDES:
        z = s*Z
        eye(m,h,p+v(.129,.051,.145*s),.45*X+z,.021,'e89523',True,paint)
        # A heavy plated brow curves across the socket into the nasal horn.
        for j in range(3):
            path=[(p+v(x,y+.017*j,(r-.013*j)*s),size) for x,y,r,size in (
                  (-.161,.077,.152,.014),(-.062,.116,.144,.024),
                  (.022,.114,.146,.022),(.116,.083,.15,.015),
                  (.162,.064,.136,.012),(.226,.038,.103,.007))]
            horn(m,h,path,paint,bronze,SCALE,12)
        m.loft(h,paint,[(p+v(x,y,s*r),a,b) for x,y,r,a,b in (
            (-.102,.037,.105,.041,.046),(-.015,.034,.141,.064,.041),
            (.056,.013,.149,.032,.031),(.14,.009,.139,.017,.021),
            (.213,.003,.101,.015,.016))],15,SCALE,X,Y,smooth=3)
        for j in range(6):
            a = p+v(.282-.043*j,.024+.009*j,(.065+.017*j)*s)
            scute(m,h,a,z+.45*Y,X,.041,.024,paint,bronze)
        for j in range(6):
            q = p+v(.236-.036*j,-.256+.029*j+.002*j*j,(.073+.011*j)*s)
            scute(m,jaw,q,z,X-Y,.031,.018,paint,bronze)
        nostril(m,h,p+v(.287,.032,.067*s),Y+z+.25*X,X-.36*Y,.019,bronze,EDGE)
        for i in range(11):
            t=i/10
            q=p+v(.056+.245*t,-.029-.017*t,s*(.156-.081*t))
            scute(m,h,q,z-.18*Y,X-.26*Y,.022,.015,bronze,'d6a461',n=12)
        # The cheek at full gape stretches between the upper and lower mandibles.
        for i in range(15):
            t=i/14
            for j in range(13):
                u=j/12
                q=p+v(.034+.118*t-.019*sin(3.14*u),-.03-u*(.026+.113*t),
                      s*(.138-.032*t-.024*sin(3.14*u)+.003*cos(u*21)))
                m.point(blend(h,jaw,u),q,'773b36' if i>11 else '4d2022',CLOTH)
            if i:
                strip(m,13,s<0)
        horn(m,jaw,[(p+v(x,y,r*s),size) for x,y,r,size in (
            (.036,-.049,.132,.019),(.112,-.116,.114,.014),(.159,-.173,.094,.012),
            (.233,-.23,.077,.009),(.268,-.233,.039,.006))],'a05546','df9572')
        if royal:
            for j in range(7):
                q = p+v(.13-.058*j,.085+.039*j,(.045+.018*j)*s)
                if j<3:
                    scute(m,h,q,Y+.6*z,X,.051,.031,'c99240',EDGE)
    for i in range(7):
        x = .245-.054*i
        q = p+v(x,.076+.074*sin(.427*i))
        scute(m,h,q,Y+.3*X,X,.045,.055,paint,bronze,n=12)


def moss(m, bone, p, length, s, count=4):
    for i in range(count):
        r = .006+.005*abs(cos(4.1*i))
        q = p+v(.015*(i-count*.5),0,s*.01*sin(4*i))
        end = q+v(.024*cos(5.4*i),-length*(.77+.23*sin(i*1.7)),s*.021*sin(i))
        m.loft(bone,MOSS,[(q,r,r),(.63*q+.37*end+.016*s*Z,r*1.3,r,'7c772c'),
                          (.38*q+.62*end+.019*X,r*.76,r*.81),
                          (end,r*.12,r*.17,'a29b45')], 6,FUR,end-q,X,smooth=2)


def dorsal(m, paint, lining, hydra=False):
    greater = m.name=='greater-basilisk'
    chaos = m.name=='chaos-hydra'
    for i in range(13):
        t = i/12
        q = v(.094-.421*t,.53-.055*t) if hydra else v(.387-.76*t,.569-.044*t)
        if not hydra:
            h = (.123-.065*t)*(.52 if greater else 1)
            horn(m,0,[(q-.049*Y,.034),(q,.029),(q+v(-.026,.64*h),.021),
                      (q+v(-.073,h),.011),(q+v(-.129,h+.008),.001)],paint,'a29364',SCALE,14)
        for s in SIDES:
            z = s*Z
            d = unit(Y+.88*z)
            width = .183 if hydra else .134
            a = q+width*z-.025*Y
            if hydra:
                colour = 'b1a380' if chaos else '566449'
                m.loft(0,paint,[(a+.067*X,.024,.038),
                                 (a+.029*d,.075,.026,colour),
                                 (a-.061*X+.048*d,.065,.016),
                                 (a-.132*X+.035*d,.041,.013,colour),
                                 (a-.183*X+.017*d,.002,.003)],
                       12,METAL if chaos else SCALE,-X,Y-z,smooth=2)
            else:
                scute(m,0,a,d,X,.069,.056,paint,lining)
            if greater and i in (0,3,6,9,12):
                stud(m,0,a+.037*d,d,.044,'ac7848','507466')
            if i%3==2:
                moss(m,0,a+.044*d,.094+.047*t,s)
    # Overlapping side plates above the shoulders and rear haunches.
    for s in SIDES:
        z=s*Z
        for i in range(9):
            t=i/8
            x=(.212-.524*t) if hydra else (.314-.635*t)
            for row in range(2 if hydra else 3):
                d=unit(z+(.97-.36*row)*Y)
                q=v(x,(.497 if hydra else .532)-.049*row-.025*t)
                q+=(.221+.019*row if hydra else .169+.017*row)*z
                scute(m,0,q,d,X-.38*Y,.084,.063,paint,
                      '8b8161' if chaos else '687550',METAL,10 if hydra else 14)
                if row==1 and i%2==0:
                    moss(m,0,q+.021*d,.121+.026*sin(i),s,3)
    if greater:
        for s in SIDES:
            strap=[]
            for j in range(18):
                t=j/17
                q=v(.499-.221*t*t,.366+.21*t,s*(.026+.186*sin(1.48*t)))
                strap.append((q,.028,.012))
                if j%3==0:
                    stud(m,0,q+.012*X,X+s*Z,.014,'cc9e60','5f4421')
            m.loft(0,'654729',strap,16,7,Y-X,Z)
            for side in SIDES:
                path=[(q+side*.021*unit(Y-s*Z),.005) for q,_,_ in strap]
                horn(m,0,path,'896233','d4a563',METAL,8)
        stud(m,0,v(.487,.363),X,.067,'b17e4b','446f5b')
        for s in SIDES:
            z=s*Z
            for i in range(6):
                t = i/6
                q = v(.454-.2*t,.356+.19*t)+(.043+.163*t)*z
                d = unit(X+.47*Y+z)
                stud(m,0,q,d,.023,'cc9e60','4b8a73')
                fang(m,0,q-.014*Y,q+v(.022,-.107+.047*t)+.019*z,.016,LINEN,.012*X)
            for i in range(3):
                bone = next(j for j,(n,_,_) in enumerate(m.joints) if
                            n.endswith(('_R_' if s>0 else '_L_')+str(i)) and not n.startswith('Hock'))
                hip, knee = m.joints[bone][2],m.joints[bone+1][2]
                d = unit(knee-hip)
                x = unit(np.cross(d,z))
                lateral = np.cross(x,d)
                m.loft(bone,'457463',[(knee-.071*d,.098,.098,BRONZE),
                                       (knee-.061*d,.1,.1,'ca9a62'),(knee-.052*d,.096,.096),
                                       (knee-.012*d,.091,.091),(knee-.006*d,.099,.099,'ca9a62'),
                                       (knee+.003*d,.097,.097,BRONZE)],
                       25,METAL,d,X)
                for j in range(8):
                    a = .44*(j-3.5)
                    n = sin(a)*x+cos(a)*lateral
                    stud(m,bone,knee-.032*d+.095*n,n,.016,'c4955e','805332')


def bat(m, fan, wrist, elbow, knuckle, tips, paint, lining, s, monarch):
    """Cambered membrane passes continuously through the knuckles and ribs."""
    z = s*Z
    bone = '62472f' if not monarch else '463934'
    light = '886c42' if not monarch else '685543'
    lining = '6b502e' if not monarch else '433938'
    for i,tip in enumerate(tips):
        delta = tip-knuckle
        lateral = unit(np.cross(z, delta))
        bend = (.061-.005*i)*lateral+.023*z
        def rib(t):
            return knuckle+t*delta+bend*t*(1-t)*4
        coil(m,fan,[(rib(t),r) for t,r in ((0,.034),(.08,.03),(.29,.023),(.53,.018),
                                                    (.69,.016),(.83,.013),(1,.007))],
             bone,light,SCALE,14,False)
        for t in (.11,.54,.79):
            p = rib(t)
            r = .029-.016*t
            scute(m,fan,p+.52*r*z,z,delta,r*1.6,r,paint,light)
        fang(m,fan,tip-.034*unit(delta),tip-.057*X+.016*Y,.015,'987450',.012*Y)
        if i:
            # Consecutive ribs bound each cell. The membrane recedes from the
            # free edge and wrinkles across the load lines nearer the root.
            border=[]
            def membrane(u,r):
                bow=sin(.5*tau*u)
                edge=(1-u)*(knuckle+r*prev+4*r*(1-r)*arch)+u*rib(r)
                gather=.041+.004*sin(9*tau*u+4*r)*r+.003*cos(7*tau*r+3*u)
                return edge-z*(gather*bow*sin(r*3.14)+.008*bow*r)
            for j in range(32):
                u = j/31
                bow = sin(.5*tau*u)
                for a in range(38):
                    r = (.024+.976*a/37)*(1-.194*bow)
                    q = membrane(u,r)
                    shade = lining if 2<j<29 else bone
                    m.point(fan,q,shade if a<36 else light,VEIN)
                    m.finish[-1]=(VEIN,u,r)
                border.append((q,.005+.004*bow))
                if j:
                    strip(m,38,s<0)
            horn(m,fan,border,bone,light,METAL,7)
            # Vessels fork out of the hollow fingers, thinning to almost
            # translucent threads before the free edge of the flight skin.
            for j in range(8):
                root=.2+.061*j
                side=j%2
                def vein(u):
                    return membrane(side+(1-2*side)*(.48*u+.052*sin(5*u+j)),root+.141*u)
                horn(m,fan,[(vein(t),.0042-.0033*t) for t in np.linspace(0,1,7)],
                     bone,light,VEIN,7)
                horn(m,fan,[(membrane(side+(1-2*side)*(.25+.082*t+.052*sin(2.5+j)),
                                      root+.071+.083*t),.0025-.0019*t)
                             for t in np.linspace(0,1,4)],bone,light,VEIN,6)
            for sign in SIDES:
                for t in (.19,.32,.49,.66):
                    q=rib(t)+.018*sign*z
                    tip=q+.052*lateral+.025*delta
                    horn(m,fan,[(q,.006),(.5*(tip+q)+.012*delta,.003),(tip,.0008)],
                         bone,light,VEIN,6)
        prev,arch = delta,bend
    for j in range(27):
        t = j/26
        for i in range(23):
            r = .019+.981*i/22
            border = (1-t)*rib(r)+t*((1-r)*wrist+r*elbow)
            q = border-v(.013,.031*t,.071*s*t)*sin(tau*r/2)
            m.point(fan,q,lining if i<19 else paint,VEIN)
            m.finish[-1]=(VEIN,t,r)
        if j:
            strip(m,23,s<0)
    for i in range(13):
        q = wrist+(.059+.067*i)*(knuckle-wrist)
        scute(m,fan,q+.038*z,z,knuckle-wrist,.049,.039,paint,bone)
    for d in (-1,1):
        a,b = wrist+.024*d*X,knuckle+.021*d*X
        horn(m,fan,[(a,.012),(.67*a+.33*b+.035*z,.022),
                     (.33*a+.67*b+.023*z,.016),(b,.008)],paint,bone,SCALE,13)
    for i in range(4):
        q = knuckle+.026*(i-1.5)*Y
        scute(m,fan,q+.051*z,z,X,.042,.026,paint,light)


def reptile_build(m):
    """Fit the creature silhouette in bind space without moving animated sockets."""
    hydra='hydra' in m.name
    drake='wyvern' in m.name
    serpent='haspid' in m.name
    if hydra:
        chaos=m.name=='chaos-hydra'
        colour='343329' if chaos else '334835'
        for i,(name,_,origin) in enumerate(m.joints):
            if not name.startswith('Neck_'):
                continue
            sign=np.sign(origin[2])
            breadth=abs(origin[2])
            # Sweep the neck up from the sternum; the lowest shield is bound
            # to the breast and the top follows the original neck joint.
            m.loft(i,colour,[(origin+v(.092,-.167),.072,.081,colour,0),
                            (origin+v(.093,-.064),.143,.139,colour,blend(0,i,.09)),
                            (origin+v(.086,.053,.29*sign*breadth),.151,.14,colour,blend(0,i,.32)),
                            (origin+v(.057,.148,.64*sign*breadth),.134,.115,colour,blend(0,i,.71)),
                            (origin+v(.06,.232,sign*breadth),.101,.098),
                            (origin+v(.076,.29,1.12*sign*breadth),.072,.08)],19,SCALE)
        for s in SIDES:
            for j in range(7):
                q=v(-.042-.06*j,.519-.014*j)+(.2-.005*j)*s*Z
                scute(m,0,q,Y+s*Z,X,.084,.081,colour,'646344' if chaos else '415945')
                if j%2==0:
                    moss(m,0,q+.043*s*Z,.136+.08*cos(j),s)
    pts=np.asarray(m.xyz)
    x,y,z=pts.T
    joints=np.asarray(m.bones)[:,0]
    names=np.array([n.split('_')[0] for n,_,_ in m.joints])
    bone=names[joints]
    head=np.isin(bone,('Skull','Jaw','Pennon'))
    if serpent:
        scale=v(.94,.89,.86)
    elif hydra:
        scale=v(.91,.83,.8)
    elif drake:
        scale=v(.81,.8,.82)
    else:
        scale=v(.88,.9,.85)
    for i,(name,_,p) in enumerate(m.joints):
        if not name.startswith('Skull_'):
            continue
        jaw=i+1
        mask=(joints==i)|(joints==jaw)
        if serpent:
            mask |= bone=='Pennon'
        pts[mask]=p+(pts[mask]-p)*scale
    if serpent:
        hood=(bone=='Plume')
        z[hood]*=1.114
        x[head]+=.022
        y[head]-=.094*(x[head]-.178)
        tail=bone=='Train'
        z[tail]*=.93
        return list(pts)
    tail=bone=='Tail'
    if drake:
        # The whipping tail lies across the ground, clear of the wing elbow.
        y[tail]=.257+.38*(y[tail]-.32)+.096*np.clip((x[tail]+.39)/.14,0,1)
        x[tail]-=.35*np.clip((-.247-x[tail])/.69,0,1)
        wing=bone=='Wrist'
        h=np.clip((y[wing]-.38)/1.16,0,1)
        x[wing]-=.134*h
        y[wing]+=.118*h
        x[head]+=.021
        y[head]-=.198*(x[head]-.48)
        y+=.043*np.clip(y/.5,0,1)
    elif hydra:
        root=bone=='Body'
        x[root]-=.142*np.clip((x[root]-.073)/.32,0,1)
        y[root]-=.058*np.clip((x[root]-.043)/.36,0,1)
        x[tail]-=.084
        y[tail]+=.093
        crest=np.isin(bone,('Skull','Jaw','Neck'))
        # Vary the reach of individual heads rather than stacking the jaws.
        x[crest]+=(.043+.078*z[crest])*np.clip((y[crest]-.43)/.56,0,1)
        z[crest]*=1+.206*np.clip((y[crest]-.402)/.54,0,1)
        y[crest]+=.133*np.clip((y[crest]-.411)/.81,0,1)
    else:
        greater=m.name=='greater-basilisk'
        if greater:
            y[tail]=.34+.76*(y[tail]-.34)
            x[tail]-=.22*np.clip((-.38-x[tail])/.66,0,1)
        y+=.12*np.clip(y/.34,0,1)
        neck=np.isin(bone,('Skull','Jaw','Plume','Neck'))
        weight=np.clip((y[neck]-.52)/.36,0,1)
        x[neck]+=.048*weight
        y[neck]+=(.067 if greater else .046)*weight
    return list(pts)


def mane(m, neck, path, paint, lining):
    for j in range(4,17):
        i = j//2
        q = .5*(path[i][0]+path[i+1][0]) if j%2 else path[i][0]
        tangent = unit(path[i+1][0]-path[i-1][0])
        normal = np.cross(Z,tangent)
        for s in SIDES:
            d = unit(normal+.48*s*Z)
            root = q+.049*d
            reach = .127*(1-.38*cos(6.28*j/17))
            tip = root+reach*(.52*d-tangent)
            horn(m,neck,[(root,.013),(.78*root+.22*tip+.012*d,.017),
                         (.4*root+.6*tip+.022*d,.009),(tip,.001)],paint,lining,SCALE,9)
