"""Combed locks fitted to the human skull, in thousandths of a bind unit."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import cord, mm, seal
from skin import FUR, SIDES, X, Y, Z, colour, unit, v


def lock(m, bone, c, controls, widths, guide, tint, phase, depth, sides, steps, fibres):
    """Transport a flattened section along a parting. Vary pigment along
    each ridge, and split the outside hairs away from the tapering end."""
    data = np.column_stack((controls,widths))
    t = np.linspace(0,len(data)-1,steps)
    k = np.minimum(t.astype(int),len(data)-2)
    s = (t-k)[:,None]
    a,b,d,e = data[(k-1).clip(0)],data[k],data[k+1],data[(k+2).clip(max=len(data)-1)]
    curve = b+.5*s*(d-a+s*(2*a-5*b+4*d-e+s*(3*(b-d)+e-a)))
    path = c+.001*curve[:,:3]
    tangents = np.gradient(path,axis=0)
    start = len(m.xyz)
    outer = []
    palette = np.array([colour(p) for p in tint])
    for j,(p,vec) in enumerate(zip(path,tangents)):
        tangent = unit(vec)
        across = unit(np.cross(tangent,guide))
        guide = np.cross(across,tangent)
        f = j/(steps-1)
        radius = max(.22,curve[j,3])
        outer.append((guide,across,radius))
        for i in range(sides):
            theta = tau*i/sides+.32*sin(phase+f*6)+.5*f
            variation = .5+.5*cos(i*2.7+phase+.3*sin(7*f))
            root = .46+.54*min(1,f*5)
            shade = palette[0]*(1-variation)+palette[1]*variation
            pos = cos(theta)*guide+depth*sin(theta)*across
            m.point(bone,p+pos*(radius*.001*(.92+.12*variation)),root*shade,FUR)
        if j:
            m.join(start+(j-1)*sides,sides)
    seal(m,start,sides)
    for j in range(fibres):
        strand, sizes = [], []
        for i,(p,(u,w,r)) in enumerate(zip(path,outer)):
            f = i/(steps-1)
            angle = tau*j/fibres+.46*sin(phase+5*f)+.32*j+.55*f
            split = f*f*(2+3*sin(j*4+phase+5*f))
            dist = r*(.96+.12*sin(5*f+j))+split
            strand.append(p+.001*dist*(cos(angle)*u+depth*sin(angle)*w))
            sizes.append(.19+(.55+.16*sin(j*7))*sin(f*tau*.5)**.63)
        cord(m,bone,strand,sizes,tint[(j+1)%3],FUR,outer[0][0],4,.67)


def campaign_hair(m,head,c,closed):
    """Trim the nape under the war helm and leave the archers' ears exposed."""
    tones,length,curl = {
        'footman':(('281811','684028','996037'),65,10),
        'pikeman':(('3f3028','827364','c9b8a2'),54,11),
        'guardian':(('39261e','80634b','baa084'),55,12),
        'archer':(('311b12','854f28','bd8050'),84,14),
        'marksman':(('251811','593924','a06e45'),78,16),
        'crusader':(('261812','523522','966642'),53,6),
    }[m.name]
    count = 10 if closed else 23
    for i in range(count):
        a = (2.31+1.65*i/(count-1)) if closed else 1.38+3.53*i/(count-1)
        outward = v(cos(a),0,sin(a))
        across = np.cross(outward,Y)
        phase = i*2.39+len(m.name)
        fall = length+11*sin(phase)+8*cos(3.2*i)
        radius = 51+21*cos(a)**2
        wave = curl*(.72+.35*cos(i*1.16))
        controls = []
        for t in (0,.25,.49,.71,.88,1.):
            r = radius+7*sin(3.8*t)+2*cos(5*t+phase)
            p = r*outward+(11-fall*t)*Y-(5+17*t*t)*X
            p += wave*(.64*sin(7*t+phase)*outward+sin(7*t+.44*phase)*across)*t
            controls.append(p)
        lock(m,head,c,controls,[5,10,9,7,4,.46],across,tones,phase,.6,9,14,4)
    if not closed:
        # Sweep from the temple over the ear. Taper some curls forward
        # into the beard and let others fan out from behind the helix.
        for s in SIDES:
            for i in range(7):
                t = i/6
                phase = s+2.42*i
                length = 30+15*t+9*sin(phase)+(11 if m.name=='archer' else 0)
                wave = 6*cos(phase)
                points = [(34-40*t,21,s*(43+6*t)),
                          (28-39*t,12,s*(48+8*t)),
                          (24-33*t+wave,3,s*(50+12*t)),
                          (19-37*t,-10,s*(51+10*t+wave*.5)),
                          (17-38*t+wave,-.68*length,s*(48+10*t)),
                          (15-48*t,-length,s*(40+12*t+wave))]
                lock(m,head,c,points,[2,6,6,4,2,.29],X,tones,phase,.6,8,12,2)


def windblown(m,head,plume,c,spirit):
    """Asymmetric swept forelocks over the temples, then a trailing mane.
    Roots follow the skull, wind-drawn waves keep the existing plume bone."""
    gold = ('8f4e1f','e6a544','ffdd91') if spirit else ('a0662e','f2c578','fff1c1')
    m.loft(head,gold[0],[(c+mm(-38,-40),.032,.043),(c+mm(-39,-6),.046,.055),
           (c+mm(-24,32),.068,.060,gold[1]),(c+mm(-12,58),.068,.055),
           (c+mm(-19,77),.047,.042),(c+mm(-24,82),.019,.016)],28,FUR,smooth=3)
    for side in SIDES:
        if not spirit:
            for i in range(13):
                t = i/12
                phase = 2.4*i+side
                lift = 9*sin(phase)+5*side
                controls = [(48-30*t,44-38*t,side*(3+43*t)-5),
                            (61-32*t,57-40*t,side*(5+48*t)-5),
                            (52-38*t,69-42*t+lift,side*(10+49*t)-4),
                            (17-33*t,79-49*t+lift,side*(21+41*t)),
                            (-27-21*t,78-61*t+lift,side*(28+34*t)),
                            (-75,64-82*t+lift,side*(37+27*t)),
                            (-116,52-97*t+lift,side*(48+35*t)),
                            (-167+13*sin(phase),34-103*t+lift,side*(37+48*t))]
                lock(m,head,c,controls,[3,8,11,12,12,10,6,.35],Z,gold,phase,.72,12,27,5)
            # A broken hairline with short swept hairs growing from the
            # temples. Carry one narrow curl down in front of each ear.
            for i in range(22):
                f = i/21
                phase = 2.4*i+side
                root = v(56-24*f*f,42-32*f+2*cos(phase),side*(2+43*f)-4)
                path = [root, root+v(6,7,side*3),root+v(10-7*f,15,side*6),
                        root+v(5-8*f,22+5*sin(phase),side*13),root+v(-10,36,side*19)]
                cord(m,head,[c+.001*p for p in path],(.33,1.35,1.53,1.1,.26),
                     gold[i%3],FUR,Z,5,.65,3)
            lock(m,head,c,[(20,23,side*48),(28,12,side*49),(22,-1,side*53),
                           (17,-11,side*51),(22,-21,side*49)],
                 [2,5,4,2,.25],X,gold,side,.6,9,18,4)
        # Loose tendrils cross the orderly parting, then turn down over
        # the near shoulder. Carry the roots on the skull.
        for i in range(5 if spirit else 8):
            phase = i*2.35+side
            w = 5*sin(phase)
            reach = 54+8*i+14*cos(phase)
            p = [(15,24,side*46),(20,6,side*49),(15+w,-15,side*(53+w)),
                 (3+w,-29,side*(59+w)),(-5,-41,side*64),
                 (-22+w,-.68*reach,side*(72+w)),(-29-6*i,-reach,side*(74+3*i))]
            lock(m,head,c,p,[2,3.8,4,3.5,2.4,1.8,.24],X,gold,phase,.57,8,17,2)
        for i in range(19):
            phase = i*2.39+side*.82
            f = i/18
            length = (333 if spirit else 306)+61*sin(phase*3)
            controls = []
            for j in range(11):
                t = j/10
                wave = sin(phase+11*t)*t
                x = 4-50*f-length*t+19*wave
                y = 52-70*f-121*t**1.6+39*wave+14*sin(phase+5*t)
                z = 9+42*f+56*t+47*f*t+24*t*cos(phase+9*t)
                controls.append((x,y,side*z))
            scale = .84+.22*sin(phase)
            lock(m,plume,c,controls,np.array([6,14,19,17,16,14,13,10,8,4,.45])*scale,
                 Y,gold,phase,.68,11,33,5)
