"""Small surface forms sampled from each soldier's fitted face and armour."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import FLESH, cord, mm, seal
from skin import BRONZE, CLOTH, EDGE, FUR, GOLD, METAL, SIDES, X, Y, Z, colour, unit, v


def expression(m, head, grid, surface, bald, skin, shade):
    """Bend the alae, vermilion border and orbital folds over the actual skin."""
    spirit = m.name == 'radiant-spirit'
    older = bald or m.name in ('guardian','pikeman','marksman')
    for s in SIDES:
        # A recessed, tilted aperture beneath a raised wing, including the
        # columella on its inner side. Fit to the longer noses individually.
        height = -26.6 if spirit else -29.4 if m.name in ('pikeman','guardian') else -28.1
        start = len(m.xyz)
        n = 24
        for j,(w,h,depth,tone) in enumerate(((3.7,2.1,-.38,skin),(3.3,1.8,.52,skin),
                (2.8,1.5,.87,shade),(2.4,1.1,.5,'552d20'),(1.7,.73,.34,'351f1b'),
                (.65,.36,.25,'301b19'))):
            for i in range(n):
                a = -tau*i/n
                z = 6.85+s*w*cos(a)
                y = height+h*sin(a)+.21*(z-7)
                p = surface(y,s*z)
                m.point(head,p+mm(depth,0),tone,FLESH)
            if j:
                m.join(start+n*(j-1),n)
        seal(m,start,n)
        for layer in range(2 if older else 1):
            fold = []
            u = np.linspace(0,1,18)
            for t in u:
                z = 11+23*t
                y = -2.6-4.1*sin(t*3.1)-1.9*t-layer*2.35
                fold.append(surface(y,z*s))
            thick = (.42 if older else .27)-layer*.09
            width = [.095+thick*sin(t*tau*.5) for t in u]
            cord(m,head,fold,width,shade,FLESH,Y,6,.83)
            cord(m,head,[p+.00063*Y for p in fold],width,skin,FLESH,Y,6)
        if older:
            path = [surface(9+20*t,s*(3+6*t*t)) for t in np.linspace(0,1,13)]
            cord(m,head,path,[.11+.28*sin(i*tau/24) for i in range(13)],
                 '9b5b40',FLESH,Z,6)
    if bald:
        # Hair clipped to the skin over the occiput. Keep the shaved top
        # visible, with short, sparse hairs receding at the temples.
        rng = np.random.default_rng(128 if m.name == 'zealot' else 122)
        for a,t,r in rng.random((1750,3)):
            row = int(59+27*t)
            col = int((87+30*a)%102)
            section = grid[row,col]
            tangent = grid[row,(col+1)%102]-section
            rise = grid[row+1,col]-section
            p = section+(a*30%1)*tangent+(27*t%1)*rise
            normal = unit(np.cross(tangent,rise))
            m.spike(head,'8b573b' if r>.5 else '664333',p-.00015*normal,
                    p+.00066*normal-.00075*Y,.00018,FUR,3)


def brim(m,head,grid,hide,closed,trim):
    """Bound leather or rolled steel lip and a punched brow band."""
    n = len(grid[0])
    seam = '532915' if hide else BRONZE if trim else '726657'
    glint = 'c99761' if hide else EDGE if trim else 'c2bab0'
    kind = 7 if hide else METAL
    for row,r,pigment in ((6,1.64,seam),(7,.81,glint),(14,.86,seam),(19,.78,glint)):
        path = list(grid[row])+[grid[row,0]]
        cord(m,head,path,[r]*(n+1),pigment,kind,Y,8)
    # Each boss seats in a darker washer. Leave a thumbnail of light where
    # the fastener turns over the stamped ridge.
    for i in range(0,n,4):
        a = i*tau/n
        d = v(cos(a),0,-sin(a))
        p = grid[17,i]
        m.loft(head,glint,[(p-.0006*d,.0038,.0038,seam),
               (p+.0008*d,.0037,.0037,seam),(p+.0011*d,.0027,.0027,glint),
               (p+.0021*d,.0023,.0023),(p+.00275*d,.0011,.0011)],
               10,kind,d,Y)
    if hide:
        for i in range(n):
            p = grid[15,i]
            q = grid[18,(i+1)%n]
            d = unit(v(p[0]-.035,0,p[2]))
            cord(m,head,[p-.0005*d,p,.5*(p+q)+.001*d,q,q-.0005*d],
                 (.36,.62,.72,.62,.36),'d09c64',CLOTH,Y,5)
    elif trim:
        for i in range(2,n,4):
            p = grid[17,i]
            normal = unit(v(p[0]-.035,0,p[2]))
            m.sun(head,p+.0003*normal,normal,.0045,rays=6)
    if closed:
        for s in SIDES:
            path = [grid[k,s*10] for k in range(5,18)]
            cord(m,head,path,[1.3]*len(path),GOLD,METAL,X,8)


def ventail(m,head,start,n,anchor,steel,plume):
    """Turn each aperture into the plate, then close it with a dark inset."""
    for s in SIDES:
        for i in range(2,12,3):
            mid = i*s
            normal = unit(X-.105*mid*Z)
            border = [(7,-1),(7,0),(7,1),(8,1),(9,1),
                      (10,1),(10,0),(10,-1),(9,-1),(8,-1)]
            ring = [start+n*k+(mid+j)%n for k,j in border]
            for width,height,depth,paint in ((.89,.94,.71,BRONZE),(.68,.89,1.1,GOLD if plume else steel),
                                             (.56,.86,.54,BRONZE),(.53,.85,-2.5,'24180e'),
                                             (.51,.84,-5.5,'0f0b0a')):
                inner = []
                for k,j in border:
                    p = anchor(k,mid+j)
                    center = anchor(k,mid)
                    corner = not j or k in (8,9)
                    p = center+(p-center)*width*(1 if corner else .68)
                    p += mm(0,(8.5-k)*14*(1-height))
                    inner.append(m.point(head,p+.001*depth*normal,paint,METAL))
                for j,a in enumerate(ring):
                    b = (j+1)%10
                    m.tris.extend([(a,ring[b],inner[j]),(ring[b],inner[b],inner[j])])
                ring = inner
            # Use both interior vertices of the original patch as the back
            # plane so the imported mesh has no dangling vertex samples.
            a,b = [start+n*k+mid%n for k in (8,9)]
            for index in (a,b):
                m.xyz[index] -= .007*normal
                m.colours[index] = colour('080707')
            for j in range(10):
                m.tris.append((ring[j],ring[(j+1)%10],a if j in (0,1,2,9) else b))
            m.tris.extend([(a,ring[3],b),(b,ring[9],a)])

        # Chased lips above and below the sight; punched bosses at either
        # end and a locking stud to the rear of the sun pivot.
        for row in (12,19):
            path = [anchor(row,i*s,.65) for i in range(19)]
            cord(m,head,path,[1.16]*19,EDGE if plume else GOLD,METAL,Y,9,1,2)
            p = path[-1]
            d = unit(.37*X-.91*s*Z)
            m.loft(head,BRONZE,[(p-.002*d,.005,.005),(p+.001*d,.0048,.0048),
                   (p+.002*d,.0035,.0035,GOLD),(p+.003*d,.002,.002,EDGE)],16,METAL,d,Y)
        p = anchor(17,s*29,1.5)
        d = unit(-.32*X-.96*s*Z)
        m.loft(head,BRONZE,[(p-.002*d,.008,.008),(p+.001*d,.008,.008,GOLD),
               (p+.002*d,.006,.006),(p+.005*d,.005,.005,EDGE)],16,METAL,d,Y)
    for row in (3,27):
        path = [anchor(row,i,.6) for i in range(n+1)]
        cord(m,head,path,[1.31]*(n+1),GOLD,METAL,Y,8)
