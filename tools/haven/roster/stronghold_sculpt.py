"""Fine hair, feather, leather and anatomical relief on Stronghold combat skins."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY, LINEN, METAL,
                  PALE, SHADOW, SIDES, STEEL, X, Y, Z, blend, colour, unit, v)

FLESH, LEATHER, FEATHER = 10, 7, 11


def normal_to(d, n):
    if abs(unit(n) @ d)>.987:
        n = X if abs(d[0])<.9 else Y
    return unit(n-d*(d@n))


def fibres(m, bone, path, normal, width, count, base, tip, weight=.09):
    """Part the hairs at the roots and comb them into loose, tapered curls.
    The tips flare by different amounts on each clump. Keep the centre
    lock beneath them to hold the silhouette when viewed from a distance.
    """
    points = np.asarray(path)
    d = unit(points[-1]-points[0])
    facing = normal_to(d,normal)
    cross = np.cross(d,facing)
    phase = points[0]@v(63,142,117)
    t = np.linspace(0,1,6)
    u = t*(len(path)-1)
    i = np.minimum(u.astype(int),len(path)-2)
    mid = points[i]+(points[i+1]-points[i])*(u-i)[:,None]
    root_colour,end_colour = colour(base),colour(tip)
    for k in range(count):
        a = phase+k*2.399
        offset = (k+.5)/count-.5
        wave = np.sin(a+4.8*t)+.46*np.cos(8.7*t+.76*a)
        height = width*(.36+.56*np.sin(t*3.13)+.18*wave)
        drift = width*(offset*(1.71-.57*t)+.29*np.cos(t*7+a)+.21*wave)
        spine = (mid+height[:,None]*facing+drift[:,None]*cross
                 +(.146*sin(a)*t**2)[:,None]*(points[-1]-points[0]))
        r = np.maximum(.00026,width*weight*(.92+.19*cos(a))*(1-t**2))
        shade = .81+.32*cos(3.1*a)
        start = len(m.xyz)
        for j,q in enumerate(spine):
            shade_j = shade*(.91+.1*sin(a+j*.83))
            pigment = shade_j*((1-t[j])*root_colour+t[j]*end_colour)
            for x,y in ((1,0),(.31,.82),(-.81,.59),(-.81,-.59),(.31,-.82)):
                m.point(bone,q+r[j]*(x*facing+y*cross),pigment,FUR)
            if j:
                m.join(start+5*(j-1),5)
        for j in range(1,4):
            m.tris.extend([(start,start+j+1,start+j),(start+25,start+25+j,start+26+j)])


def guard_hair(m, bone, root, tip, width, normal, dark, light, kink):
    name = m.name
    if name in ('harpy','fury','roc','thunderbird'):
        return
    if name=='mammoth':
        count = 3 if width>=.03 else 2
    elif name.endswith('behemoth'):
        count = 5
    elif name.startswith('wolf-'):
        count = 2 if name=='wolf-raider' else 3
    elif name=='ogre':
        count = 7
    elif name=='ogre-mage':
        count = 4
    elif name in ('troll','centaur','centaur-warchief','gnoll'):
        count = 3
    else:
        count = 4
    d = tip-root
    n = normal_to(unit(d),normal)
    cross = np.cross(unit(d),n)
    path = [root,root+.28*d+width*(.79*n+kink*cross),
            root+.66*d+width*(.91*n-.29*kink*cross),tip]
    fibres(m,bone,path,n,width,count,dark,light,.118)


def barbs(m, bone, first, steps, pitch, face, short):
    """Overlapping vane splits follow the camber and share the original
    feather UVs. The longer flight feathers have more widely spaced gaps.
    """
    raptor = m.name in ('roc','thunderbird')
    count = (15 if short else 22) if raptor else (5 if short else 8)
    half = pitch//2
    for side in SIDES:
        for j in range(count):
            t = .16+.746*(j+.41)/count
            row = t*steps
            start = len(m.xyz)
            for k in range(5):
                f = k*.25
                a = first+pitch*int(row)+half+k*side
                b = a+pitch
                q = m.xyz[a]+(row-int(row))*(m.xyz[b]-m.xyz[a])
                col = m.colours[a]*(.79+.18*sin(4*j+k*.6)+.19*(side>0))
                # Lift the exposed barb slightly at its fraying tip.
                q = q+face*(.00036+.0017*f**2*(1+.47*cos(j*.89)))
                for shift in (-1,1):
                    vtx = q+shift*(m.xyz[b]-m.xyz[a])*.068*(1-.846*f)
                    idx = m.point(bone,vtx,col if shift<0 else col*1.17,FEATHER)
                    m.finish[idx] = (FEATHER,.5+.5*side*f,t+shift*.002)
                if k:
                    a = start+2*(k-1)
                    triangles = [(a,a+2,a+3),(a,a+3,a+1)]
                    m.tris.extend(triangles if side<0 else [t[::-1] for t in triangles])


def welts(m,bone,p,axis,r,h,paint,trim,finish):
    """Two raised beads and a centred row of saddle stitch or chasing."""
    if r<.032 or h<.019 or r<.04 and m.name in ('orc-berserker','ogre-mage'):
        return
    u = normal_to(axis,Z)
    v1 = np.cross(axis,u)
    for side in SIDES:
        q = p+axis*(.32*h*side)
        start = len(m.xyz)
        for j in range(26):
            t = tau*j/26
            n = u*cos(t)+v1*sin(t)
            c = q+r*1.016*n
            for k in range(5):
                a = tau*k/5
                m.point(bone,c+.059*h*(cos(a)*n-sin(a)*axis),trim,finish)
        for j in range(26):
            a = start+5*j
            b = start+5*((j+1)%26)
            for k in range(5):
                l = (k+1)%5
                m.tris.extend([(a+k,a+l,b+k),(b+k,a+l,b+l)])
    for j in range(19):
        t = tau*j/19
        n = u*cos(t)+v1*sin(t)
        c = p+r*1.011*n
        tangent = .086*r*np.cross(axis,n)+.071*h*axis
        m.vane(bone,c-tangent,c+tangent,.045*h,n,paint,trim,finish,.47)


def muscle(m, bone, paint, rows, part, axis=Y, ref=X, leather=False, horse=False):
    """Build the tendons, skin folds and cut lines directly into the limb.
    All relief fades out at both ends of a muscle to avoid separation.
    """
    giant = m.name.startswith('cyclops')
    big = giant or m.name in ('ogre','ogre-mage','troll')
    if part=='trunk':
        sides,steps = (156,12) if giant else (124,10) if big else (108,9)
    elif part in ('calf','thigh'):
        sides,steps = (78,9) if giant else (56,6) if big else (44,5)
        if m.name.startswith('orc') and part=='calf':
            # Wrapped boots cover all but the inside ankle.
            sides,steps = 26,3
    else:
        sides,steps = (95,9) if giant else (75,8) if big else (72,7)
        if m.name in ('orc-berserker','ogre-mage'):
            sides,steps = (58,6) if part=='forearm' else (66,6)
    if horse:
        sides,steps = (48,6) if m.name.endswith('warchief') else (58,7)
    start = len(m.xyz)
    m.loft(bone,paint,rows,sides,FUR if horse else LEATHER if leather else FLESH,
           axis,ref,smooth=steps)
    points = np.array(m.xyz[start:]).reshape(-1,sides,3)
    delta = points-points.mean(axis=1,keepdims=True)
    t = np.linspace(0,1,len(points))[:,None]
    a = tau*np.arange(sides)[None,:]/sides
    x,y,z = points.transpose(2,0,1)
    side = np.sin(a)
    front = np.cos(a)
    def ridge(d,width):
        return np.exp(-(d/width)**2)

    if leather:
        # Seams against the ribs pull the rawhide into fan-shaped folds.
        bias = y+.073*abs(side)-.035*front+.008*np.sin(9*a)
        fold = np.sin(102*bias+2*np.sin(41*y))+.53*np.cos(157*bias)
        r = .024*fold-.033*ridge(side-.29,.062)-.022*ridge(side+.31,.054)
        shade = 1+.115*fold-.34*ridge(abs(side)-.30,.026)
    elif part=='trunk':
        belly = ridge(y-.654,.132)
        spine = ridge(z,.018)
        flank = abs(z)-(.146 if big else .108)
        serratus = ridge(flank,.051)*ridge(y-.734,.118)
        ribs = np.sin(108*(y+.42*abs(z))+.55*np.cos(7*a))
        r = .032*serratus*ribs-.054*spine+.037*ridge(abs(z)-.049,.037)
        r += belly*(.023*np.cos(85*y+4*abs(side))-.073*ridge(y-.605+.11*abs(z),.009))
        r -= .12*ridge(y-.632,.011)*spine*np.maximum(front,0)
        r += .052*ridge(abs(z)-.134,.043)*ridge(y-.854,.123)
        shade = 1+1.93*r-.16*spine
    else:
        # Two long muscle bellies separated by a twisting groove, and
        # shorter tendons at the wrist, elbow and ankle.
        turns = {'biceps':(.81,.37),'forearm':(-1.3,.66),
                 'thigh':(-.71,.42),'calf':(1.09,.61)}
        twist,peak = turns[part]
        wrap = a+twist*(t-peak)
        belly = ridge(t-peak,.28)
        flex = np.cos(3*wrap)+.64*np.sin(5*wrap-.48)
        sinew = np.sin(4*wrap+.42*np.cos(7*t))
        vein = ridge(np.sin(wrap-.79+.14*np.sin(13*t)+.019*np.cos(32*t)),.053)
        folds = np.cos(74*t+4*np.sin(a))*(ridge(t-.16,.091)+ridge(t-.82,.10))
        r = .041*flex*belly+.032*ridge(sinew,.29)*(1-.9*belly)+.022*folds+.031*vein
        shade = 1+.113*flex*belly+.07*folds+.12*vein
    mottling = np.sin(91*x-163*z)*np.cos(138*y-70*x)+.67*np.cos(181*x+138*y-66*z)
    damage = np.sin(129*x+51*y+36*z+1.36*np.sin(61*y-99*z))
    taper = np.sin(t*np.pi)**.64
    points += (taper*(r+.006*mottling-.013*ridge(damage,.24)))[...,None]*delta
    light = np.clip(shade+.057*mottling,.48,1.26)
    col = np.array(m.colours[start:])*light.reshape(-1,1)
    if m.name=='gnoll' and not leather:
        # Dark rosettes in the short ochre coat on the limbs.
        spots = np.cos(116*x+17*z-58*y)*np.sin(133*z+42*x+81*y)
        col *= (1-.68*np.clip((spots-.54)*3,0,1).reshape(-1,1))
    if giant:
        # Ash-grey basalt with a warm reddish undertone in the creases.
        col *= v(.83,.94,1.07)
    m.xyz[start:] = list(points.reshape(-1,3))
    m.colours[start:] = list(col)


def granite(m,bone,points,a,b,c,origin,size):
    """Cut intersecting beds, quartz inclusions and recessed faults into
    one broken rock face. Sample in shared stone space across hard edges.
    """
    n = 17 if m.name.endswith("king") else 18
    start = len(m.xyz)
    u,vv = np.tril_indices(n+1)
    bary = np.column_stack((n-u,u-vv,vv))/n
    pos = bary@np.asarray([points[i][0] for i in (a,b,c)])
    dye = bary@np.asarray([colour(points[i][1]) for i in (a,b,c)])
    x,y,z = ((pos-origin)/size).T
    bed = y-.22*x+.18*z+.032*np.sin(8*z+11*x)
    joint = x+.41*y-.37*z+.018*np.cos(17*y+8*z)
    fault = np.exp(-28*np.abs(np.sin(9*bed)))+.81*np.exp(-25*np.abs(np.sin(7*joint)))
    grain = np.sin(38*z+14*y)*np.cos(61*x-19*z)+.61*np.cos(59*y+22*x)
    seam = np.exp(-12*np.abs(np.sin(6*joint+.38*np.cos(bed*9))))
    flake = np.cos(34*bed+1.8*grain)+np.sin(21*joint+grain)
    relief = .012*grain+.015*flake-.061*fault+.009*seam
    pos += (pos-origin)*relief[:,None]
    dye *= np.maximum(.25,1+.11*grain+.13*flake-.56*fault+.74*seam)[:,None]
    for q,tint in zip(pos,dye):
        m.point(bone,q,tint,14)
    for i in range(n):
        for j in range(i+1):
            p = start+i*(i+1)//2+j
            m.tris.append((p,p+i+1,p+i+2))
            if j<i:
                m.tris.append((p,p+i+2,p+1))


def patina(m,first,p,woman,scale=None):
    # Shape the soft tissue under the socket, pinch radiating creases at
    # its outer corner, and add local colour around the mouth and eyelids.
    human = scale is None
    single = m.name.startswith('cyclops')
    unit_scale = .001*(scale or 1)
    mesh = np.array(m.xyz[first:])
    x,y,z = ((mesh-p)/unit_scale).T
    gain = np.clip((x-20)/45,0,1)
    h = y-(0 if human else 22 if single else 16)
    u = abs(z)-(30 if human else 0 if single else 68)
    w = 17 if human else 46 if single else 31
    socket = np.exp(-((h+2)/(.72*w))**2-(u/(w*1.1))**2)
    crow = np.exp(-((u-w)/(.59*w))**2-((h+1)/(.66*w))**2)
    wrinkle = np.sin(h*1.23-u/(w*.23)+.41*np.sin(u*.87))
    frown = np.exp(-((abs(z)-.39*w-.17*h)/(.13*w))**2-((h-w)/w)**2)
    cheek = np.exp(-((h+w*1.35)/w)**2-((u-.35*w)/w)**2)
    crinkle = crow*wrinkle-frown
    pores = np.cos(.43*z+.49*y)*np.sin(.74*x+.25*y)
    mesh[:,0] += unit_scale*gain*((.61 if woman else 1.32 if human else 2.61)*crinkle
        +(.17 if human else .42)*pores+1.6*cheek)
    shade = gain*(-.48*socket+.12*crinkle+.056*pores-.11*cheek)
    skin = np.array(m.colours[first:])*(1+shade[:,None])
    skin[:,0] *= 1+.227*cheek*gain
    m.colours[first:] = list(skin)
    m.xyz[first:] = list(mesh)


def scutes(m,toe,palm,extent,forward,paint):
    # Keratin shields articulate in an overlapping fan on each digit.
    across = np.cross(forward,Y)
    for i in range(8):
        t = .105+i*.111
        p = palm+t*extent*forward+Y*(.003-.012*t)
        r = .031-.005*t
        start = len(m.xyz)
        for j in range(6):
            f = j/5
            height = r*(.92+.113*f+.084*sin(3.14*f))
            for k in range(15):
                a = (k-7)*.213
                n = Y*cos(a)+across*sin(a)
                q = p+height*n+extent*(.17*f+.053*cos(a))*forward
                tint = colour(paint)*(.52+.92*f+.18*cos(i*4))
                m.point(toe,q,tint,LEATHER)
                if j and k:
                    b = start+15*j+k
                    m.tris.extend([(b-16,b,b-1),(b-16,b-15,b)])


def wrinkles(m, first, n, ivory):
    # The same contour as the skin, displaced along its radii, preserves
    # the complete original curl. Follow the longitudinal grain of ivory.
    q = np.array(m.xyz[first:]).reshape(-1,n,3)
    r = q-q.mean(axis=1,keepdims=True)
    t = np.linspace(0,1,len(q))[:,None]
    a = tau*np.arange(n)[None,:]/n
    if ivory:
        line = np.sin(23*a+3.1*t)+.64*np.sin(32*a-4.1*t)
        wear = np.sin(141*t+2*np.sin(a))**7
        offset = .009*line+.011*wear
        pigment = 1+.067*line+.11*wear-.13*np.exp(-6*t)
    else:
        wave = np.sin(202*t+.91*np.sin(3*a+9*t)+1.2*np.cos(2*a))
        crease = np.exp(-7*(wave+1))
        offset = .029*wave-.037*crease+.014*np.sin(9*a+3*t)
        pigment = 1+.121*wave-.22*crease
    q += r*offset[...,None]
    m.xyz[first:] = list(q.reshape(-1,3))
    m.colours[first:] = list(np.array(m.colours[first:])*pigment.reshape(-1,1))


def wood(m,bone,hand,head,axis,edge,side):
    n = 96
    start = len(m.xyz)
    for j in range(50):
        t = j/49
        u = .167+.827*t
        centre = hand+u*(head-hand)
        for i in range(n):
            a = tau*i/n
            grain = 17*a+t*3+.69*sin(7*a-6*t)+.26*cos(20*t+3*a)
            chip = sin(6*a+2*t)+.38*sin(8*a+23*t)
            high = .5+.5*cos(grain)
            r = .049+.084*u+.016*high+.007*chip
            q = centre+r*(edge*cos(a)-side*sin(a))
            dye = colour('5e3926')*(.71+.52*high+.19*chip)
            m.point(bone,q,dye,6)
        if j:
            m.join(start+n*(j-1),n)
