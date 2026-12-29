"""Anatomy, folded surfaces and metalwork used in the close Necropolis skins."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import cord
from skin import CLOTH, METAL, X, Y, Z, SIDES, colour, unit, v
from .necropolis import ASH, BONE, BRASS, IRON, LICH, VAMPIRE, VOID

BONE_SURFACE = 14
SKIN_SURFACE = 10


def ball(m, bone, c, size, paint, field=CLOTH, n=12, steps=7):
    """Rounded globe, compressed along any principal axis."""
    rings = []
    for angle in np.linspace(-1.43, 1.43, steps):
        rings.append((c+size[1]*sin(angle)*Y, size[0]*cos(angle), size[2]*cos(angle)))
    m.loft(bone, paint, rings, n, field)


def curve(m, bone, line, radii, paint, field=CLOTH, guide=Z, width=1., n=9, smooth=2):
    """Section radii are thousandths of a battle unit along the guide vector."""
    if isinstance(radii, (float, int)):
        radii = [radii]*len(line)
    if abs(np.dot(unit(line[1]-line[0]), unit(guide))) > .97:
        guide = Y if abs(np.dot(unit(line[1]-line[0]),Y)) < .9 else X
    cord(m,bone,line,radii,paint,field,guide,n,width,smooth)


def collar(m, bone, origin, axis, radius, length, paint, field=METAL, trim=IRON, n=18):
    """A turned and bevelled band around a limb or haft."""
    axis = unit(axis)
    guide = Z if abs(axis[2]) < .91 else X
    m.loft(bone,paint,[(origin+t*length*axis,r*radius,r*radius,tone)
           for t,r,tone in ((-.5,.91,trim),(-.39,1.,trim),(-.25,.98,paint),
                            (.26,.98,paint),(.4,1.,trim),(.5,.91,trim))],n,field,axis,guide)


def curl(m, bone, a, end, bend, radius, paint, tip, field=BONE_SURFACE, n=12):
    path = [a+(end-a)*t+4*t*(1-t)*bend for t in (0,.16,.37,.59,.78,1)]
    curve(m,bone,path,[radius*w for w in (1,1.05,.81,.56,.27,.043)],
          (paint,paint,paint,tip,tip,tip),field,n=n)


def ribbon(m, bone, points, widths, normal, paint, shadow, field=CLOTH, steps=14,
           fray=.008, folds=2, piping=None):
    """Sweep a pleated, ragged open strip. Longitudinal sections follow a cubic."""
    n = 13
    base = len(m.xyz)
    low, high = colour(shadow), colour(paint)
    path = np.array(points)
    radii = np.array(widths)
    for k in range(steps+1):
        t = k/steps
        u = 1-t
        weights = np.array([u**3,3*t*u*u,3*t*t*u,t**3])
        center = weights@path
        tangent = unit((u*u*(path[1]-path[0])+2*u*t*(path[2]-path[1])+t*t*(path[3]-path[2])))
        side = unit(np.cross(normal,tangent))
        face = np.cross(tangent,side)
        w = weights@radii
        for i in range(n):
            x = i/6-1
            crest = cos(x*folds*tau*.5+t*2.7+.23*sin(i))
            offset = side*w*x+face*w*(.125*crest-.23*x*x)
            tear = fray*t**6*(sin(i*17)**2+.31*sin(i*3))
            pigment = (.65+.29*crest)*(1-.23*t)
            tone = piping if piping and i in (0,n-1) else low+(high-low)*pigment
            m.point(bone,center+offset-tangent*tear,tone,field)
            if i and k:
                a = base+(k-1)*n+i-1
                m.tris.extend([(a,a+n,a+1),(a+1,a+n,a+n+1)])


def tatter(m, bone, a, b, normal, width, paint, shade, twist=0., fray=.028):
    d = b-a
    ribbon(m,bone,[a,a+d*.33+normal*.032,a+d*.58+normal*twist-.03*X,b],
           [width*.71,width*1.22,width*.89,width*.26],normal,paint,shade,fray=fray)


def bony_joint(m, bone, a, end, radius, paint=BONE):
    d = end-a
    guide = unit(np.cross(d, Z if abs(unit(d)[2]) < .9 else X))
    line = [a+d*t+guide*.007*sin(t*tau*.5) for t in (0,.06,.12,.19,.36,.53,.74,.87,.94,.98,1)]
    curve(m,bone,line,[radius*w for w in (1.1,1.61,1.34,.9,.76,.72,.83,1.,1.64,1.47,.85)],
          (ASH,paint,paint,paint,paint,ASH,paint,paint,paint,paint,ASH),
          BONE_SURFACE,guide,.92,14,2)
    for s in SIDES:
        r = radius*.001
        ball(m,bone,end+s*r*.82*guide,(1.13*r,1.17*r,1.08*r),paint,BONE_SURFACE)


def ring(m,bone,c,u,w,rx,ry,radius,paint,field=METAL,n=24):
    normal = unit(np.cross(u,w))
    line = [c+rx*cos(tau*i/n)*u+ry*sin(tau*i/n)*w for i in range(n+1)]
    curve(m,bone,line,radius,paint,field,normal,n=7,smooth=1)


def rivets(m,bone,c,u,w,rx,ry,r,paint=BRASS,n=12):
    for i in range(n):
        p = c+rx*cos(tau*i/n)*u+ry*sin(tau*i/n)*w
        m.oval(bone,paint,p,(r,r,r),8,METAL)


def finger_grip(m,bone,hand,axis,s,flesh,size=1.,field=SKIN_SURFACE):
    """Opposed thumb and four curled digits around the grip axis."""
    axis = unit(axis)
    depth = Z*s
    edge = unit(np.cross(axis,Z))
    skeletal = field==BONE_SURFACE
    armour = field==METAL
    if not skeletal:
        ball(m,bone,hand+depth*.029*size,np.array([.043,.05,.028])*size,flesh,field,16,10)
    else:
        ball(m,bone,hand+depth*.025*size-.033*edge,(.019,.028,.021),flesh,field)
    for i in range(4):
        a = hand+size*axis*(.034-.022*i)
        offset = (.001,.005,.002,-.006)[i]
        line = [a+size*(x*edge+z*depth+dy*axis) for x,z,dy in (
            (-.039,.028,-.004),(-.003,.045,0),(.032+offset,.038,0),(.041+offset,.021,0),
            (.043+offset,-.006,.002),(.032,-.023,.003),(.018,-.033,.005),(-.004,-.035,.006))]
        scale = size*(.84 if i==3 else 1.)*(.74 if skeletal else 1.)
        curve(m,bone,line,[w*scale for w in (12,9,14,11,13,9,11,7)],flesh,field,axis,1.08,13,4)
        for j in (2,4,6):
            p = line[j]
            r = (.013 if j==2 else .011)*scale
            ball(m,bone,p,(r,r,r),flesh,field,12,7)
            d = unit(line[j+1]-line[j-1])
            if armour:
                collar(m,bone,p,d,r*1.19,.015,IRON,METAL,'716972',14)
            elif not skeletal:
                out = unit(np.cross(d,axis))*s
                curve(m,bone,[p+r*(k*axis+out*(1-.64*k*k)) for k in (-.77,-.4,0,.4,.77)],
                      (.24,.61,.8,.62,.27),'674033',field,d,n=7)
        if not skeletal and not armour:
            p = line[-1]-.006*depth*size
            m.loft(bone,'ad7967',[(p-.003*edge,.004*size,.002*size),
                   (p+.005*edge,.007*size,.003*size),(p+.011*edge,.005*size,.002*size)],
                   12,field,edge,axis,smooth=3)
            p = line[2]
            curve(m,bone,[hand-.04*edge+.031*depth,line[1]+.01*depth,p+.01*depth],
                  (1,3,1),flesh,field,axis,n=9,smooth=4)
    line = [hand+size*(edge*x+depth*z+axis*h) for x,z,h in (
        (-.039,.028,.017),(-.036,.008,.044),(-.031,-.031,.051),(.004,-.046,.029),(.022,-.042,.016))]
    curve(m,bone,line,[size*w*(.68 if skeletal else 1) for w in (21,19,17,14,10)],
          flesh,field,axis,n=14,smooth=4)
    ball(m,bone,line[-2],(.015*size,.015*size,.013*size),flesh,field)


def open_hand(m,bone,hand,s,paint,reach,nail,bony=False):
    """Fan the metacarpals and flex each knuckle down into a separate nail."""
    field = BONE_SURFACE if bony else SKIN_SURFACE
    start = len(m.xyz)
    if not bony:
        m.loft(bone,paint,[(hand+X*x,h,w) for x,h,w in (
               (-.039,.022,.021),(-.021,.031,.039),(.007,.032,.046),(.038,.023,.049),
               (.053,.014,.032))],18,field,X,Y,smooth=4)
    else:
        for i in range(3):
            ball(m,bone,hand+v(-.017,0,.017*(i-1)),(.022,.016,.014),paint,field)
    for i in range(4):
        h = i-1.5
        scale = (.92,1.,.96,.79)[i]
        length = reach*scale
        side = s*h*.023
        root = hand-.027*X+Z*side*.5
        a = hand+v(.046,.008-.005*abs(h),side*1.13)
        b = a+v(length*.37,.017-.012*sin(i*3+s),side*.48)
        d = a+v(length*.63,-length*.14,side*.96)
        tip = d+v(.007,-length*.27,.005*s*h)
        points = [root,hand+v(.012,.019,side),a,.5*(a+b),b,.5*(b+d),d,tip]
        curve(m,bone,points,(11,6,11,6,11,6,9,5) if bony else (15,14,14,11,13,10,11,7),
              paint,field,Y,1.,13,3)
        for j,p in enumerate((a,b,d)):
            r = (.011 if bony else .013)-.001*j
            ball(m,bone,p,(r,r*.94,r),paint,field)
            if not bony:
                curve(m,bone,[p+r*v(t*.11,1-.5*t*t,t) for t in (-.76,-.38,0,.38,.76)],
                      (.24,.61,.85,.66,.28),'875e51',field,X,n=7)
        nail_end = tip+v(-.023,-.031) if m.name in VAMPIRE or bony else tip-.008*Y
        curl(m,bone,d,nail_end,v(.015,.002),8,paint,VOID if m.name in VAMPIRE else nail,field,12)
        if not bony:
            curve(m,bone,[root+.026*Y,hand+v(.02,.031,side),a+.011*Y,b+.008*Y],
                  (1,3,2,.8),paint,field,Z,n=10,smooth=3)
    thumb = [hand+v(x,y,z*s) for x,y,z in
             ((-.025,-.003,-.012),(.007,-.009,-.041),(.026,-.024,-.067),
              (.054,-.032,-.081),(.074,-.051,-.079))]
    curve(m,bone,thumb,(11,12,9,12,7) if bony else (21,19,13,14,8),paint,field,Y,n=14,smooth=4)
    curl(m,bone,thumb[-2],thumb[-1]+v(.009,-.017,.006*s),.007*X,8,paint,nail,field)
    # Let the relaxed hands hang from their wrists, the casting hand cupped upward.
    pitch = (-1.13 if m.name in VAMPIRE or m.name=='skeleton' else .28 if m.name in LICH
             else -.73 if m.name=='mummy' and s>0 else 0)
    for p in m.xyz[start:]:
        x,y,z = p-hand
        p[:] = hand+v(x*cos(pitch)-y*sin(pitch),x*sin(pitch)+y*cos(pitch),z)
