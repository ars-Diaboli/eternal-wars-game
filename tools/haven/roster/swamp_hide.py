"""Surface anatomy laid onto the bind-space cross sections of marsh creatures."""
from math import cos, sin, tau

import numpy as np

from skin import FUR, METAL, SIDES, X, Y, Z, blend, colour, unit, v


def _shield(kind):
    """Local coordinates for a domed tubercle or swept, keeled reptile scale."""
    soft = kind == 'wart'
    n = 12
    phase = tau*np.arange(n)/n
    x, y = np.cos(phase), np.sin(phase)
    if not soft:
        # Pinch the free end and sharpen the folded midrib.
        y *= .96-.29*x-.17*abs(x)
    points = []
    for r, h in ((.8, -.37), (1, -.02), (.92, .16), (.67, .39), (.32, .52)):
        u = r*x
        z = h + .14*u
        if soft:
            z = z + .14*(1-r*r)
        else:
            z += .31*np.maximum(u,0)**3 + .24*(1-r*y*y)*(1-r)*(.7+.5*x)
            u += .48*h
        points.extend(zip(u, r*y, z))
    return np.array(points)


KERATIN = _shield('scale')
GLAND = _shield('wart')


def scale(m, bone, p, normal, direction, length, width, tint, edge, soft=False, finish=16):
    """A sloping buried root, dark seam and a lip turning over the next row."""
    n = unit(normal)
    u = unit(direction-n*np.dot(direction,n))
    w = np.cross(n,u)
    shell = GLAND if soft else KERATIN
    points = p + shell @ (length*u, width*w, width*n)
    start = len(m.xyz)
    for i, c in enumerate((.47*tint, .69*tint, edge, tint, 1.14*tint)):
        for q in points[12*i:12*i+12]:
            m.point(bone, q, c, finish)
        if i:
            m.join(start+12*(i-1),12)
    for j in range(1,11):
        m.tris.extend(((start,start+j+1,start+j),(start+48,start+48+j,start+49+j)))


def courses(m, sides, rings, rows, columns, paint, rim, *, soft=False, reverse=False,
            arc=(0,tau), extent=(0,1), size=1, finish=16):
    """Drape staggered courses over a just-built loft, following its skinning.

    The first index runs along the limb. Spacing around the girth follows its
    actual radius, so the scales narrow into the wrist and ankle.
    """
    start = len(m.xyz)-sides*rings
    shell = np.asarray(m.xyz[start:]).reshape(rings,sides,3)
    centres = shell.mean(axis=1)
    tone, edge = colour(paint), colour(rim)
    step = (extent[1]-extent[0])*(rings-1)/rows
    pitch = arc[1]/columns
    for i in range(rows):
        t = extent[0]*(rings-1)+step*(i+.5)
        a = int(t)
        f = t-a
        row = (1-f)*shell[a]+f*shell[a+1]
        mid = (1-f)*centres[a]+f*centres[a+1]
        base = start+sides*round(t)
        parent, child = m.bones[base][:2]
        bone = blend(parent,child,m.weights[base][1]) if m.weights[base][1] else parent
        for j in range(columns):
            wave = sin(7.7*j+4.19*i)
            pos = (arc[0]+pitch*(j+.48*(i%2)+.07*wave))*sides/tau
            k = int(np.floor(pos))
            u = pos-k
            q = (1-u)*row[k%sides]+u*row[(k+1)%sides]
            axis = shell[a+1,k%sides]-shell[a,k%sides]
            radial = q-mid
            w = np.linalg.norm(radial)*pitch
            height = min(1.48*w, max(.61*w,np.linalg.norm(axis)*step))
            tint = tone*(.93+.26*wave)
            fringe = (.34+.21*cos(i*2.7+j*3.1)) if soft else .36
            breadth = (.37+.16*wave if soft else .675+.041*wave)*w*size
            scale(m,bone,q,radial,-axis if reverse else axis,
                  breadth*1.1 if soft else .81*height*size,breadth,
                  tint,tint*(1-fringe)+fringe*edge,soft,finish)


def face(m, head, jaw, at, k, paint, throat, mass, drop, hunter):
    """Supralabial shields, jaw hinges and a saw-edged temporal fan."""
    tone, rim = colour(paint), colour(throat)
    chaos = m.name=='chaos-hydra'
    for s in SIDES:
        z=s*Z
        for i in range(11):
            t=i/10
            d=z+(.21+.41*t**6)*X
            p=at(.041+.238*t,-.006-.014*t,s*(.155-.076*t-.009*t*t)*mass)
            scale(m,head,p,d,-X+.12*Y,.017*k,.012*k,
                  tone*.85+.15*rim,tone*.53+.47*rim)
            p=at(.008+.215*t,-.054-drop*t,s*(.141-.031*t-.035*t*t)*mass)
            scale(m,jaw,p,d,-X+drop*4*Y,.017*k,.014*k,tone,tone*.72+.28*rim)
        for i in range(4 if hunter else 3):
            p=at(-.011,.056-.028*i,.15*mass*s)
            tip=at(-.189+.016*i,.099-.057*i,.202*mass*s)
            m.loft(head,paint,[(p+.049*k*X,.016*k,.012*k),
                              (p+.016*k*z,.029*k,.018*k),
                              (.56*p+.44*tip+.019*k*z,.027*k,.011*k),
                              (.21*p+.79*tip+.014*k*Y,.014*k,.007*k,throat),
                              (tip,.001*k,.001*k,'95354a' if chaos else throat)],
                   13,16,tip-p,Y,smooth=2)
        for row in range(3):
            for i in range(6):
                p=at(.069-.023*i,.016+.018*row+.003*cos(3*i),
                     s*(.159+.015*sin((i+row*.27)*.62)-.004*row)*mass)
                scale(m,head,p,z,-X,.022*k,.014*k,tone,.83*tone+.17*rim)


def lock(m,bone,p,delta,out,r,start,end):
    """Guard hairs gather into a flattened lock, turning out at the tip."""
    m.loft(bone,start,[(p-.33*r*out,.47*r,.76*r),
                       (p+.18*delta+.63*r*out,.71*r,1.08*r),
                       (p+.39*delta+.98*r*out,.67*r,.96*r),
                       (p+.68*delta+.92*r*out,.37*r,.54*r,end),
                       (p+.86*delta+.41*r*out,.19*r,.25*r,end),
                       (p+delta,.033*r,.048*r,end)],7,FUR,delta,out)


def sleeves(m,bone,a,b,s,coat,elder,distal):
    """Broken bars at the wrist merge with short fur underneath the paw."""
    axis=unit(b-a)
    z=s*Z
    front=unit(np.cross(axis,z))
    for row in range(5 if distal else 9):
        for i in range(18 if distal else 28):
            wave=sin(7.43*i+4.83*row)
            angle=(.26 if distal else .154)*(i+.49*(row%2)) - 2.16
            d=cos(angle)*z+sin(angle)*front
            t=(.159*row if distal else .137*row-.33)+.037*wave
            if distal:
                r=.132+.019*sin(5*t)
                end='eedcc4' if elder and (row+i//5)%3 else '88624c' if elder else '784e33'
            else:
                r=.175-.053*max(0,t)+.019*sin(2.7*t+.64)
                end='ccae90' if elder and row>5 else '8e5732' if wave>.26 else coat
            p=a+t*(b-a)+(r-.012)*d
            delta=.062*d+(.086+.023*wave)*axis+.023*wave*front
            lock(m,bone,p,delta,d,.012+.003*wave,coat,end)


def tortoise_plate(m,bone,p,normal,direction,length,width,paint,edge):
    """Irregular domed gorgon plate, with an inset double growth line."""
    n=unit(normal)
    u=unit(direction-n*np.dot(direction,n))
    w=np.cross(n,u)
    start=len(m.xyz)
    phase=p@v(17,11,23)
    # Rise from an undercut, roll the keratin rim and graduate the rings
    # into the worn central boss. Shift their centre toward the shoulder.
    contour=((.89,-.27,.41),(.97,-.14,.68),(1,-.04,.74),(.99,.026,.87),
             (.94,.09,1.18),(.916,.137,1.14),(.87,.147,.63),(.848,.162,.76),
             (.829,.193,.94),(.78,.218,1.07),(.72,.241,1.13),(.701,.233,.82),
             (.677,.256,1.03),(.58,.299,1.12),(.45,.352,1.1),(.32,.403,1.17),
             (.21,.421,1.21),(.13,.43,1.23),(.07,.438,1.26))
    pigment=colour(paint)
    glint=colour(edge)
    for i,(r,h,light) in enumerate(contour):
        for j in range(42):
            a=tau*j/42
            span=r*(1+.043*cos(6*a+phase)+.019*sin(11*a+phase))
            crown=h+.021*sin(7*a+phase+3*r)*r
            q=p+width*(n*crown+span*sin(a)*w)+length*(span*cos(a)+.21*h)*u
            tint=glint if i in (4,5) else pigment
            m.point(bone,q,tint*light,METAL)
        if i:
            m.join(start+42*(i-1),42)
    end=len(m.xyz)-42
    for j in range(1,41):
        m.tris.extend(((start,start+j+1,start+j),(end,end+j,end+j+1)))
