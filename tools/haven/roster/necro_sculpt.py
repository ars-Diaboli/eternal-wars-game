"""Anatomy, folded surfaces and metalwork used in the close Necropolis skins."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import cord
from skin import CLOTH, METAL, X, Y, Z, SIDES, colour, unit, v
from .necropolis import ASH, BONE, BRASS, IRON, VOID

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
    ball(m,bone,hand+depth*.026*size,np.array([.055,.052,.034])*size,flesh,field)
    for i in range(4):
        a = hand+size*axis*(.034-.022*i)
        line = [a+size*(x*edge+z*depth+dy*axis) for x,z,dy in (
            (-.033,.035,-.005),(.008,.045,0),(.035,.036,0),(.048,.016,0),
            (.045,-.012,.003),(.031,-.032,.005),(.013,-.034,.008))]
        scale = size*(.88 if i==3 else 1.)
        curve(m,bone,line,[w*scale for w in (11,14,12,10,12,10,7)],flesh,field,axis,.96,9)
        ball(m,bone,line[2],(.013*scale,.013*scale,.014*scale),flesh,field,8,5)
    line = [hand+size*(edge*x+depth*z+axis*h) for x,z,h in (
        (-.039,.028,.017),(-.036,.008,.044),(-.031,-.031,.051),(.004,-.046,.029),(.022,-.042,.016))]
    curve(m,bone,line,[size*w for w in (21,19,17,14,10)],flesh,field,axis)


def open_hand(m,bone,hand,s,paint,reach,nail,bony=False):
    """Fan the metacarpals and flex each knuckle down into a separate nail."""
    field = BONE_SURFACE if bony else SKIN_SURFACE
    if not bony:
        ball(m,bone,hand,(.053,.031,.061),paint,field)
    for i in range(5):
        h = i-2
        scale = (.76,.97,1.,.89,.71)[i]
        length = reach*scale
        side = s*(h*.018-.017*(i==0))
        root = hand-.027*X+Z*side*.59
        a = hand+v(.042,.009-.004*abs(h),side*1.31)
        b = a+v(length*.36,.026-.01*abs(h),side*.37)
        d = a+v(length*.67,-length*.11,side*.67)
        tip = d+v(.011,-length*.32,.009*s*h)
        curve(m,bone,[root,hand+v(.012,.026,side),a,b,d,tip],
              (11,9,10,11,8,5) if bony else (18,15,16,14,10,7),paint,field,Y,1.14,10,3)
        for p in (a,b,d):
            r = .012 if bony else .015
            ball(m,bone,p,(r,r*.94,r),paint,field,9,5)
        curl(m,bone,d,tip+v(-.009,-.007),v(.008,.003),9,paint,nail,field,8)
