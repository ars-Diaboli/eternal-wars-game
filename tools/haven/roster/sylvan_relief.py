"""Raised leaf ribs, embroidery, knots and fine strands on the woodland skins."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, FUR, LINEN, METAL, SIDES, X, Y, Z, blend, colour, unit, v


def tracery(m,bone,paths,radii,palette,finish,n=5):
    """Transport a round section along each path. The section follows the
    changing tangent, keeping the highlight on the same side of each turn."""
    paths = np.asarray(paths)
    count,steps,_ = paths.shape
    radius = np.broadcast_to(np.asarray(radii),(count,steps))
    tangent = np.gradient(paths,axis=1)
    tangent /= np.linalg.norm(tangent,axis=2,keepdims=True)
    ref = np.eye(3)[np.argmin(abs(tangent[:,0]),axis=1)]
    u = np.empty_like(paths)
    for i in range(steps):
        axis = tangent[:,i]
        ref = ref-axis*np.sum(ref*axis,axis=1,keepdims=True)
        ref /= np.linalg.norm(ref,axis=1,keepdims=True)
        u[:,i] = ref
    w = np.cross(tangent,u)
    angles = np.arange(n)*tau/n
    radial = u[:,:,None]*np.cos(angles)[:,None]+w[:,:,None]*np.sin(angles)[:,None]
    points = paths[:,:,None]+radial*radius[:,:,None,None]
    shades = [colour(code) for code in palette]
    for k,path in enumerate(points):
        first = len(m.xyz)
        base = shades[k%len(shades)]
        for i,row in enumerate(path):
            tint = (.71+.29*sin(.4+2.35*i/(steps-1)))*base
            for j,p in enumerate(row):
                m.point(bone,p,tint if j else np.minimum(1,1.28*tint),finish)
            if i:
                m.join(first+(i-1)*n,n)
        end = first+(steps-1)*n
        for j in range(1,n-1):
            m.tris.extend([(first,first+j+1,first+j),(end,end+j,end+j+1)])


def veins(m,bone,grid,normal,width,trim,body,finish):
    """Each overlapping panel has a bound hem and paired branching veins.
    Follow its actual cross-section, including the curl near the point."""
    scale = min(1.,width/.052)
    ribs = [grid[:,5]+.0007*normal]
    for s in SIDES:
        ribs.append(grid[:,5+s*4]+.0005*normal)
    tracery(m,bone,ribs,scale*np.array([1.7,2,2,1.9,1.8,1.7,1.5,1.2,.88,.36])*.001,
            (trim,trim,trim) if finish==METAL else (trim,body,body),finish,6)
    stems = []
    for s in SIDES:
        for i in (1,3,5):
            stems.append([grid[i,5],grid[i,5+s]+normal*.0005,
                          .5*(grid[i,5+2*s]+grid[i+1,5+2*s])+normal*.001,
                          grid[i+1,5+3*s],grid[i+2,5+4*s]])
    tracery(m,bone,stems,scale*np.array([.0008,.0016,.0014,.001,.00045]),
            (trim,body,trim),finish)


def wisps(m,bone,c,palette,goat,druid,high):
    """Unbound temple hairs, broken flyaways and tapered ends on the beard."""
    paths = []
    for s in SIDES:
        for i in range(36):
            a = i/35
            phase = i*2.39+1.6*s
            reach = 53+29*sin(phase)+39*a
            line = []
            for t in np.linspace(0,1,16):
                wave = sin(phase+9*t)
                x = 43-59*a-26*t-30*a*t+5*wave
                y = 41+14*a-t*reach+5*cos(phase+6*t)
                z = s*(38+19*sin(t*3.1)+8*t+6*a+4*wave)
                line.append(c+.001*v(x,y,z))
            paths.append(line)
    tracery(m,bone,paths,.00024+.0013*np.sin(np.linspace(.1,3.14,16))**.81,
            (palette[0],palette[1],palette[1],palette[2]),FUR)
    if not (goat or druid):
        return
    length = 116 if goat else 196 if high else 49
    paths = []
    for i in range(-58,59):
        u = i/58
        phase = i*2.39
        reach = length*(1-.38*u*u)+11*cos(phase)
        end = (np.sign(u)*26 if goat and high else 29*u)+6*cos(phase)
        line = []
        for t in np.linspace(0,1,15):
            x = 60+32*t-45*u*u*(1-t)+7*sin(phase+11*t)
            y = -49+35*u*u*(1-t)-t*(reach+15)
            z = 47*u*(1-t)+end*t+4.5*sin(phase+13*t)
            line.append(c+.001*v(x,y,z))
        paths.append(line)
    tracery(m,bone,paths,.00024+.00155*np.sin(np.linspace(.4,3.14,15)),
            (palette[0],palette[1],palette[0],palette[2],palette[1]),FUR)


def leaf_mask(m,head,c,high):
    """The dance masks have a fluted chin and fine embossed temple fans."""
    base,trim = ('977039','fff0b5') if high else ('6b6656','bcb697')
    for s in SIDES:
        paths = []
        for j in range(12):
            u = j/11
            line = []
            for t in np.linspace(0,1,17):
                x = 64-7*u-23*t*t-4*u*t
                y = -58+36*u+(67-17*u)*t**1.8
                z = 3+14*u+(42-11*u)*sin(t*1.52)
                line.append(c+.001*v(x,y,z*s))
            paths.append(line)
        tracery(m,head,paths,.00033+.00141*np.sin(np.linspace(0,3.14,17)),
                (trim,base,base),METAL,7)
        for i in range(4):
            p = c+v(.035,.014+.005*i,.047*s)
            q = c+v(-.026-.008*i,.069+.006*i,.055*s)
            m.vane(head,p,q,.008,Z*s,base,trim,METAL,.85)


def collar(m,chest,s,surface,fur,trim,druid):
    """Two rows of chain stitch on the yoke or a long, uneven bear pelt."""
    if fur:
        paths = []
        for i in range(93):
            a = (i+.35)/94
            h = .32+.55*(.5+.5*sin(i*2.4))
            line = []
            for t in np.linspace(0,1,12):
                p = surface(a+.005*sin(4*t+i),h*(1-t)+.014)
                d = unit(v(p[0],.09,p[2]))
                line.append(p+(.01+.018*sin(2.8*t)+.006*sin(i+6*t))*d
                            -(.037+.025*sin(i*7))*t*t*Y)
            paths.append(line)
        tracery(m,chest,paths,.00044+.0067*np.sin(np.linspace(.12,3.14,12)),
                ('634732','48301d','795338','524334','967c5f'),FUR)
    else:
        paths = []
        for i in range(36):
            for direction in SIDES:
                path = [surface((i+.5+direction*.46*sin(t*2.7))/36,
                                .031+.093*t)+.001*s*Z for t in np.linspace(0,1,8)]
                paths.append(path)
        tracery(m,chest,paths,[.001,.0016,.002,.0019,.0019,.0016,.0014,.0008],
                (trim,LINEN if druid else '9f814f'),CLOTH)


def cape(m,bone,fold,trim,druid):
    """Serpentine stem with mirrored gold leaves on a folded cloak."""
    for s in SIDES:
        paths = []
        for i in range(15 if druid else 9):
            for side in SIDES:
                line = []
                for t in np.linspace(0,1,12):
                    u = .885+.032*side*sin(t*3.14)+.017*sin(i*2.9+t*2)
                    h = .045+.89*(i+.79*t)/(15 if druid else 9)
                    line.append(fold(s*u,h)+.002*s*Z)
                paths.append(line)
        tracery(m,bone,paths,.0007+.0018*np.sin(np.linspace(0,3.14,12)),(trim,),CLOTH,6)
        for i in range(3):
            line = [fold(s*u,.032+.022*i+.011*sin(47*u+i*3))-.003*X
                    for u in np.linspace(0,1,83)]
            tracery(m,bone,[line],.0021,(trim if i!=1 else '73522a',),CLOTH)


def sleeve(m,arm,fore,grip,a,b,hand,cloth,trim,width,fey,archer,druid):
    """Deltoid, biceps, elbow and pronator follow the original grip axis.
    Woven sleeves gather at the elbow and open into suspended druid cuffs."""
    from .sylvan_detail import band, cord
    woven = archer or druid
    bare = fey or m.name == 'satyr'
    for lower in (False,True):
        joint = fore if lower else arm
        start,end = (b,hand) if lower else (a,b)
        axis = unit(end-start)
        side = unit(np.cross(axis,Y if abs(axis[1]) < .84 else X))
        normal = np.cross(axis,side)
        cloth_fold = woven and (druid or not lower)
        material = CLOTH if cloth_fold else 7 if lower and not bare else 10
        body = colour(cloth if material!=7 else '68503d')
        n = 48
        first = len(m.xyz)
        for i in range(34):
            t = i/33
            u = -.09+1.09*t if lower else -.17+1.2*t
            p = start+u*(end-start)
            if lower and druid:
                # The cuff hangs below the forearm, leaving the skin visible.
                p -= .093*t**1.6*Y+.029*t*axis
            elif not lower:
                p += X*.009*sin(t*3.14)**2
            pin = joint
            if not lower and u>.79:
                pin = blend(arm,fore,.48*(u-.79)/.24)
            elif lower and u<.15:
                pin = blend(arm,fore,.5+.5*(u+.09)/.24)
            elif lower and t>.84 and not druid:
                pin = blend(fore,grip,min(1.,(t-.84)/.16))
            r = width*np.interp(t,[0,.09,.19,.33,.51,.68,.85,.96,1],
                   [.73,.94,.98,1.,1.05,1.14,1.29,1.27,1.18] if lower and druid else
                   [.51,.68,.81,.82,.71,.61,.54,.49,.45] if lower else
                   [.34,.87,1.,.92,.86,.898,.73,.61,.52])
            for j in range(n):
                angle = tau*j/n
                d = side*cos(angle)+normal*sin(angle)
                if cloth_fold:
                    bias = .06*sin(9*angle+3*t)+.06*cos(5*angle-2*t)
                    bias += (.045+.045*t)*cos(10*tau*t+2*sin(4*angle))
                else:
                    bias = .05*cos(3*angle+3*t)+.044*sin(2*angle-2*t)
                    bias += .071*cos(4*angle+2*t)*sin(t*3.14)
                offset = r*(1+bias)*d
                if lower and druid:
                    offset += .024*t*t*d[1]*Y
                hue = trim if druid and lower and i in (27,30,31,33) else body*(1+1.35*bias)
                m.point(pin,p+offset,hue,material)
            if i:
                m.join(first+(i-1)*n,n)
        for i in range(1,n-1):
            last = first+n*33
            m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])
        if lower and druid:
            m.tube(fore,'d5a075',b+.26*(hand-b),hand,.034,.025,20,10,tip=grip)
            for j in range(0,n,2):
                path = [m.xyz[first+n*(26+k)+(j+min(k,6-k))%n] for k in range(7)]
                cord(m,fore,trim,path,.0022,CLOTH,6,2)
        elif lower and not bare:
            band(m,fore,trim,hand-.034*axis,axis,width*.588,.004,METAL,32)
