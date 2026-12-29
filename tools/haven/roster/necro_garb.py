"""Fitted shoulder mantles, hems, belts and tarnished dress fittings for the dead."""
from math import cos, sin, tau

import numpy as np

from skin import BELT, BOOT, CLOTH, METAL, SIDES, X, Y, Z, colour, unit, v
from .necropolis import (ASH, BLACK, BLOOD, BRASS, GUARD, IRON, LICH,
                         RISEN, RUST, SHADE, VAMPIRE, VOID, WRAP)
from .necro_sculpt import ball, collar, curve, ring, ribbon, tatter


def mantle(m,chest,cloth):
    """Short shoulder cape with a rolled edge. Gather the pleats at the throat."""
    ghost = m.name in SHADE
    rich = m.name in VAMPIRE+LICH
    mummy = m.name == 'mummy'
    light = m.name in ('peasant','bandit')
    trim = BRASS if m.name in ('vampire-lord','arch-lich','mummy') else IRON
    linen = ('8a7256' if light else 'd1b084' if mummy else
             '504d59' if ghost else trim)
    base = colour(cloth)
    n = 55
    rows = 21
    for s in SIDES:
        start = len(m.xyz)
        for k in range(rows):
            t = k/(rows-1)
            for i in range(n):
                u = i/(n-1)
                a = u*3.14+(.49 if rich else .08)*t*(1-u)
                fold = sin(17*a+2.6*t+.38*sin(31*a-3*t))
                ridge = .006*fold+.008*cos(6*a-2*t)
                r = .127+.148*t+.024*sin(t*3.14)+ridge
                x = (.078 if ghost else .007)*(1-t)+r*cos(a)*(.79 if rich else .86)
                z = s*(r+.026*t)*sin(a)
                dip = .051*cos(a)+(.068 if light else .045)*sin(a)**2
                y = .984-.084*t-.099*t*t-dip*(1-.38*t)
                y += .012*sin(9*a+3*t)+.015*t*fold-.057*t**4*max(0,-cos(a))
                if not mummy:
                    y += t**8*(.055 if ghost else .028 if not rich else .009)*sin(23*a)**2
                tone = base*(.63+.32*fold+.15*cos(6*a))
                if i < 2 or k == rows-2:
                    tone = colour(linen)*(.42 if light or ghost else .74)
                if i == 2 or k == rows-1:
                    tone = colour(BOOT if light else VOID)
                m.point(chest,v(x,y,z),tone,CLOTH)
                if i and k:
                    b = start+(k-1)*n+i-1
                    faces = ((b,b+1,b+n),(b+1,b+n+1,b+n))
                    m.tris.extend(faces if s>0 else [f[::-1] for f in faces])
        # Trace seam and folds directly on the draped surface.
        for j in (0,1,2):
            line = m.xyz[start+n*(rows-1-j):start+n*(rows-j)]
            curve(m,chest,line,2.1 if j!=1 else 3.4,linen if j==1 else cloth,
                  METAL if rich and j==1 else CLOTH,Y,n=6,smooth=1)
        if rich or mummy:
            for i in range(5,44,5):
                p=m.xyz[start+n*(rows-3)+i]
                ball(m,chest,p,(.005,.006,.005),trim,METAL,8,5)
        if ghost or light:
            for i in range(6,n-3,6):
                p = m.xyz[start+(rows-2)*n+i]
                q = p+v(-.121-.069*sin(i),-.14-.073*sin(4*i),.071*s)
                tatter(m,chest,p,q,s*Z,.031,cloth,BOOT if light else VOID,.036,.055)
        if rich:
            # Continuous inlaid scrolls follow the cut of each mantle.
            for k in (8,13):
                line=[]
                for i in range(1,n-1):
                    row=k+round(2.4*sin(i*.88))
                    a=i*3.14/(n-1)
                    line.append(m.xyz[start+row*n+i]+.003*v(cos(a),1,s*sin(a)))
                curve(m,chest,line,2.1,trim,METAL,Y,n=7,smooth=2)
                for q in line[2::6]:
                    ball(m,chest,q,(.005,.006,.005),trim,METAL,9,5)
            p = m.xyz[start+14*n+6]
            ball(m,chest,p,(.016,.031,.033),IRON,METAL)
            ring(m,chest,p+.012*X,Y,Z,.025,.025,3,trim)
            ball(m,chest,p+.017*X,(.008,.014,.014),BLOOD,METAL)
    if mummy or ghost:
        for i in range(4):
            path = []
            for a in np.linspace(-3.1,3.1,48):
                r = .166+.019*i
                h = .95-.021*i-.073*cos(a)+.012*sin(5*a+.75*i)
                path.append(v(.034+.83*r*cos(a),h,r*sin(a)))
            curve(m,chest,path,16,cloth if ghost else WRAP,CLOTH,Y,.44,12,1)
            curve(m,chest,[p+.013*Y for p in path],2,linen,CLOTH,Y,n=6,smooth=1)


def skirt(m,cloth):
    """Overlapping skirt gores follow the belt and fall away from the hips."""
    name = m.name
    guard=name in GUARD
    broad=name=='flesh-golem'
    short=name=='halfling'
    rich=name in VAMPIRE
    length = .361 if name=='mummy' else .43 if rich else .221 if broad else .192
    width = .245 if broad else .173 if short else .148
    n = 8 if rich else 12
    for j in range(n):
        angle = tau*(j+.21)/n
        d = v(cos(angle),0,sin(angle))
        end = length*(1+.048*sin(8*j) if rich else 1+.18*sin(8*j))
        if rich and d[0]>.64:
            continue
        p = v(0,.558)+width*d
        q = p+v(-.019 if rich else -.044,-end)+(.044 if rich else .076)*d
        path = [p,p+.061*d-.33*end*Y,q+.021*d+.34*end*Y,q]
        tint = ('4c3933' if guard else '6b5744' if broad else '554531' if short else cloth)
        ribbon(m,0,path,[.053,.088,.089,.073],d,tint,VOID,
               steps=19,fray=.018 if rich or short else .069,
               piping=RUST if rich or guard else None)
        if name in RISEN+GUARD or name=='mummy':
            for i in range(3):
                side = np.cross(d,Y)*.052*(i-1)
                a = q+.056*Y+side
                b = q+side*.57+.011*d-.099*sin(i*4+j)**2*Y
                curve(m,0,[a,a*.63+b*.37+.005*d,b],(3.2,2,.48),ASH,CLOTH,X,n=6)
    if name in RISEN+GUARD+('peasant',):
        # The weathered rope has two strands twisted around each other.
        for s in SIDES:
            line = []
            for t in np.linspace(0,tau,217):
                d=v(cos(t),0,sin(t))
                y=.568+.006*s*sin(27*t)+.015*sin(t)
                line.append(v(0,y)+d*(width+.018+.006*s*cos(27*t)))
            curve(m,0,line,6,'987a52' if s>0 else '82643e',7,Y,n=7,smooth=1)
        p = v(width+.021,.565,.064)
        ring(m,0,p,Y,Z,.021,.027,8,'8f714c',7,18)
        for i in range(2):
            path = [p,p+v(.021,-.026,.018*i),
                    p+v(.039,-.093-.052*i,.028*i),p+v(.03,-.122-.072*i,.038*i)]
            curve(m,0,path,(9,8,7,5),'856643',7,Z,n=10,smooth=4)


def regalia(m,chest,cloth):
    name = m.name
    if name in SHADE+VAMPIRE+LICH+('bandit','mummy','peasant'):
        mantle(m,chest,cloth)
    if name not in SHADE+LICH:
        skirt(m,cloth)
    if name == 'halfling':
        # Stitched suede vest over the green shirt.
        for s in SIDES:
            path=[v(.035,.925,.143*s),v(.191,.839,.133*s),
                  v(.213,.657,.029*s),v(.146,.543,.018*s)]
            start=len(m.xyz)
            ribbon(m,chest,path,[.05,.093,.088,.066],X,'67422b',BOOT,
                   7,28,.014,2,ASH)
            for i in (1,11):
                line=[m.xyz[start+j*13+i]+.002*X for j in range(29)]
                curve(m,chest,line,2.4,'98734e',7,X,n=6,smooth=1)
            for i in range(6):
                p=m.xyz[start+(i*4+3)*13+(9 if s>0 else 3)]
                ball(m,chest,p,(.006,.007,.006),BRASS,METAL,8,4)
        collar(m,chest,v(0,.923),Y,.117,.038,'675b3a',CLOTH,BOOT,22)
    if name in ('bandit','halfling','peasant'):
        # Shoulder strap and inset flap over the travel purse.
        path=[v(.026,.948,-.127),v(.224,.884,-.051),
              v(.227,.736,.041),v(.12,.524,.179)]
        start=len(m.xyz)
        ribbon(m,chest,path,[.029,.028,.027,.035],X,BELT,BOOT,7,26,0,1,RUST)
        for i in (1,11):
            edge=[m.xyz[start+k*13+i]+.002*X for k in range(27)]
            curve(m,chest,edge,2.4,ASH,7,X,n=7,smooth=2)
            for p,q in zip(edge[::2],edge[1::2]):
                curve(m,chest,[p,p+.003*X,q],(1,1.3,1),'b3986c',7,Z,n=6)
        center = m.xyz[start+16*13+6]+.009*X
        axis = unit(path[3]-path[1])
        cross = unit(np.cross(X,axis))
        ring(m,chest,center,axis,cross,.033,.039,4.2,BRASS)
        curve(m,chest,[center-.034*axis,center+.006*X,center+.024*axis],4,BRASS,METAL,X)
        for s in SIDES:
            p=v(.072,.511,.208*s)
            ribbon(m,0,[p,p+.075*X,p+.103*X-.052*Y,p+.07*X-.084*Y],
                   [.046,.057,.055,.041],s*Z,BELT,BOOT,7,16,0,1,ASH)
            ball(m,0,p+v(.076,-.049,.011*s),(.011,.013,.008),BRASS,METAL)
    if name=='zombie':
        for s in SIDES:
            for i in range(4):
                p=v(.015-.043*i,.956,.123*s)
                q=p+v(-.092,-.356+.067*sin(i),.168*s)
                ribbon(m,chest,[p,p+v(.047,.012,.123*s),q+.211*Y,q],
                       [.053,.076,.084,.016],s*Z,cloth,BOOT,fray=.086)
    if name=='flesh-golem':
        for s in SIDES:
            line = [v(.188+.029*cos(7*t),.636+.281*t,.061*s*sin(4*t))
                    for t in np.linspace(0,1,28)]
            curve(m,chest,line,6,'68342d',10,Z,n=11)
            for j,p in enumerate(line[1::2]):
                curve(m,chest,[p-.016*Z,p+.01*X+.006*Y,p+.017*Z],
                      (2,3,2),'331c18',7,Y,n=8)


def sling(m,arm,hand,stone):
    """Split cord and a curved leather cradle around the stone at the release socket."""
    ray = unit(stone-hand)
    up = unit(np.cross(Z,ray))
    ball(m,arm,stone+.029*Y,(.047,.048,.045),ASH,14,22,12)
    start = len(m.xyz)
    for i in range(13):
        t = i/6-1
        for j in range(19):
            u = j/9-1
            q = stone+.072*u*Z+.054*t*ray
            q += up*(.032*u*u+.013*t*t-.018)
            m.point(arm,q,RUST if abs(u)>.83 or abs(t)>.84 else BOOT,7)
            if i and j:
                a = start+(i-1)*19+j-1
                m.tris.extend([(a,a+1,a+19),(a+1,a+20,a+19)])
    for s in SIDES:
        path=[hand+(stone-hand)*t+.071*s*t*Z-.023*sin(t*3.14)*Y
              for t in np.linspace(0,1,39)]
        for j in SIDES:
            line=[p+.0034*j*(Z*cos(i*2.7)+up*sin(i*2.7)) for i,p in enumerate(path)]
            curve(m,arm,line,4.3,BELT if j>0 else '92623a',7,Z,n=7,smooth=1)
        collar(m,arm,path[-2],ray,.011,.035,BELT,7,ASH)
        curve(m,arm,[m.xyz[start+19*j+(18 if s>0 else 0)] for j in range(13)],
              3.4,BELT,7,Z,n=9,smooth=1)
