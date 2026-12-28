"""Travelling clothes and the Dawn Banner, traced over the inventory paintings."""
from math import cos, sin, pi

import numpy as np

from artifact_solids import angles


def boot(m, x, y, dx, dy, breadth, kind, near):
    # The foot points towards the viewer and left. The shaft flares into a deep
    # turned cuff. Vary the top angle independently of the toe and welt.
    def ring(u, v, z, w, h, slope=0):
        return [(x+u+breadth*w*cos(a), y+v+slope*cos(a)-4*sin(a),
                 z+h*sin(a)-6*cos(a)) for a in angles(12)]

    shaft = [
        ring(dx,dy+17,-4,19,12,-4), ring(dx,dy,-4,20,13,-4),
        ring(dx,dy-1,-4,24,16,-4), ring(dx,dy+3,-4,25,17,-4),
        ring(dx*.67,dy*.68,-3,21,16,-3), ring(4,-19,0,18,14,-3),
        ring(2,-13,1,20,16,-1), ring(0,-8,0,17,14),
        ring(-1,1,1,19,17), ring(-2,20,3,18,16)]
    m.loft(shaft)
    # Carry the wider instep through the toe cap. Separate rolled sole.
    outline = [(-51,28),(-42,14),(-25,7),(-10,1),(8,-3),(17,-12),
               (18,-21),(11,-24),(-12,-19),(-27,-11),(-46,0),(-54,14)]
    def foot(r, v, curve):
        return [(x-17+(u+17)*r, y+v+curve*(u+17), z*r+6) for u,z in outline]
    m.loft([foot(.45,1,-.28),foot(.77,5,-.35),foot(.97,14,-.27),
            foot(1,21,-.24),foot(.96,24,-.24)])
    m.loft([foot(1,21,-.24),foot(1.05,23,-.24),foot(1.04,28,-.24),foot(.94,29,-.24)])
    m.loft([ring(1,18,3,17,14),ring(1,25,3,17,14),ring(1,28,3,16,14)])
    m.loft([ring(1,-8,1,20,17,6),ring(1,-7,1,21,18,6),
            ring(1,-1,1,21,18,6),ring(1,0,1,20,17,6)])
    if kind == 'speed':
        m.bezel(x+8,y,15,4,5,4,8)
        for k in range(3):
            m.sweep([(x+7,y-2,15,3),(x+18,y-9+k*3,14,4),
                     (x+32-k*4,y-24+k*6,7,1)],6)
    if kind == 'pilgrim' and near:
        m.sweep([(x+10,y-7,14,2),(x+9,y+8,22,2),(x+6,y+17,24,2)],6)
        m.bezel(x+8,y+18,26,10,9,6,9)
    if kind == 'wheel':
        for k in range(4):
            m.sweep([(x-16+k*2,y-17-12*k,13,1.8),
                     (x-7+k*2,y-23-12*k,19,1.8),(x+1+k*2,y-28-12*k,15,1.6)],5)
        if near:
            m.sweep([(x+6,y+2,1,3),(x+22,y-8,3,2),(x+29,y-17,5,2)],6)
            m.bezel(x+29,y-16,6,8,10,3,9)


def pair(m, kind, back, front):
    boot(m,*back,kind,False)
    for p,_ in m.parts:
        p[:,2] -= 47
    boot(m,*front,kind,True)


def gloves(m):
    # Narrow fingers curl away from the back of the hand. The thumb lies
    # towards the inside of the pair and the straps stand proud of the cuffs.
    for x,y,z,d in ((66,62,-17,1),(109,83,12,-1)):
        def ring(u,v,w,h):
            return [(x+u+w*cos(a),y+v+10*cos(a)+6*sin(a),z+h*sin(a))
                    for a in angles(10)]
        m.loft([ring(13,-18,20,12),ring(20,-39,23,14),ring(20,-40,28,17),
                ring(18,-35,27,17),ring(6,-8,21,13),ring(0,0,18,12),
                ring(-10,17,20,12),ring(-23,32,24,10),ring(-32,45,19,8)])
        m.loft([ring(3,-7,22,15),ring(2,-4,22,15),ring(-2,3,21,14)])
        m.bezel(x+d*-7,y-2,z+15,8,5,3,8,.45)
        for k in range(4):
            u,v = x-46+9*k, y+32+5*k
            length = (24,33,35,28)[k]
            m.sweep([(u,v,z,5),(u-6,v+11,z+3,5),(u-13,v+length-4,z-1,4.5),
                     (u-14,v+length,z-6,2.4)],7)
        m.sweep([(x-9+d*11,y+12,z-3,8),(x-22+d*23,y+28,z-5,7),
                 (x-31+d*23,y+44,z-9,4)],7)


def mantle(m, rows, flare, rag, waves, n=36):
    # Wrap one continuous, lined panel around an open centre. The throat
    # gathers into a single clasp. The far hem is visible through the slit.
    cloth = []
    for k,(x,y,width,depth,gap) in enumerate(rows):
        t = k/(len(rows)-1)
        outer,inner = [],[]
        for j in range(n+1):
            u = 2*j/n-1
            a = u*(pi-gap)
            radius = 1+.115*sin(waves*a+1.6*t)+.06*cos(3*a-t)
            yy = y + t**4*(flare*cos(a) + rag*(sin(13*a)+.7*cos(18*a)))
            for layer,r in ((outer,0),(inner,2.2)):
                layer.append((x+(width*radius-r)*sin(a), yy,
                              -(depth*radius-r)*cos(a)+.11*width*sin(2*a+t)))
        cloth.append(outer+inner[::-1])
    m.loft(cloth,sheet=True)


def cowl(m, x, y, w, high):
    # Hood surrounds a recessed hollow and tapers back to its crown.
    rings = []
    for s,z,lift in ((.57,-15,0),(.72,16,0),(.78,25,1),(.89,26,1),
                     (1,13,1),(.89,-9,0),(.50,-22,-3)):
        rings.append([(x+w*s*cos(a),y+high*s*sin(a)+lift-4*cos(2*a)+3,
                       z+6*sin(3*a)) for a in angles(19)])
    m.loft(rings)


def weathered(m):
    mantle(m,[(97,31,25,17,.10),(96,41,35,26,.06),(96,60,40,28,.15),
              (94,97,51,32,.21),(90,124,59,39,.2),(89,157,63,46,.13)],-6,6,9)
    cowl(m,94,23,31,17)
    m.bezel(99,47,30,7,8,4,10)


def grove(m):
    mantle(m,[(95,45,24,19,.14),(93,58,38,26,.14),(92,84,48,30,.19),
              (91,109,58,37,.31),(89,129,66,44,.39),(88,151,69,46,.49)],-7,5,8)
    cowl(m,96,31,36,25)
    for x,y,z in [(76,69,27),(117,76,30),(58,93,26),(137,111,30),(48,126,31)]:
        m.bezel(x,y,z,6,7,5,7)


def recanter(m):
    mantle(m,[(84,28,20,15,.07),(85,40,23,21,.05),(85,62,31,22,.20),
              (83,98,43,29,.28),(80,124,53,35,.30),(89,152,69,41,.19)],-8,5,8)
    cowl(m,88,24,22,18)
    m.bezel(84,43,22,6,5,5,11)


def crystal(m):
    mantle(m,[(104,37,23,15,.10),(108,49,35,21,.06),(104,70,43,30,.11),
              (98,96,58,36,.12),(94,114,71,40,.18),(91,129,75,47,.23)],14,7,8)
    cowl(m,94,27,39,20)
    m.bezel(114,51,28,9,9,6,12)
    for x,y,z,w,h in [(25,132,27,8,19),(45,126,34,7,15),(72,124,44,6,11),
                      (94,111,47,7,18),(140,124,32,6,12),(156,132,26,5,10),
                      (47,150,30,5,12),(23,106,20,6,11)]:
        m.sweep([(x+6,y-h,z,1),(x+2,y-h*.32,z,w),(x-2,y+h*.32,z,w*.82),
                 (x-7,y+h,z,1)],5)


def conjuring(m):
    mantle(m,[(92,36,27,17,.1),(92,49,41,25,.07),(92,77,52,30,.34),
              (91,104,64,35,.47),(90,128,73,42,.53),(90,147,78,43,.65)],11,1,7,32)
    mantle(m,[(92,28,21,21,.11),(92,35,41,27,.13),(92,54,51,35,.25)],2,0,5,20)
    mantle(m,[(92,19,22,18,.17),(92,27,23,19,.22),(92,42,22,22,.17)],1,0,3,16)
    for y in (40,51):
        m.bezel(94,y,32,13,4,4,9)


def velocity(m):
    # The wind lifts the right side into a succession of scalloped points.
    rings = []
    for t in (0,.16,.37,.65,.87,1):
        outside,inside = [],[]
        for u in np.linspace(0,1,35):
            a = u*2.36-.18
            l = 10 + 107*t + 14*sin(14*a)*t**4
            x = 43+l*cos(a)*.89 + t*26
            y = 52+l*sin(a)*.78
            z = (4+17*t)*sin(9*a-2*t)+7*t*sin(a)
            outside.append((x,y,z))
            inside.append((x,y,z-3))
        rings.append(outside+inside[::-1])
    m.loft(rings,sheet=True)
    cowl(m,48,36,21,14)
    m.bezel(42,52,19,6,4,4,8)


def dawn(m):
    m.lathe((36,30,0),(36,171,0),[(0,5),(.11,6),(.14,4),(.85,4),(.96,5),(1,4)],12)
    m.lathe((36,9,0),(36,47,0),[(0,.6),(.66,10),(.78,5),(.91,5),(1,8)],7)
    for y in (46,53,128,161):
        m.lathe((36,y-2,0),(36,y+2,0),[(0,5),(.45,7),(1,5)],10)
    for y in (52,123):
        m.sweep([(44,y,0,3),(37,y+3,6,3),(26,y+11,8,2),(21,y+25,3,1)],7)
    rows = []
    for k in range(11):
        t = k/10
        front,back = [],[]
        for j in range(13):
            u = j/12
            # A rip in the fly and a lower streamer torn by the fire.
            x = 36+u*(118-21*sin(t*pi)+14*sin(3*pi*t)+7*sin(10*pi*t)*t)
            y = 52+70*t+u*(6*sin(8*u)+14*t**4+4*cos(15*u+t))
            z = min(1,4*u)*(13*sin(u*10-t)+6*cos(6*t+u)+4*sin(t*17)*u)
            front.append((x,y,z))
            back.append((x,y,z-2))
        rows.append(front+back[::-1])
    m.loft(rows,sheet=True)


CLOTH = {
    "pilgrims-boots": lambda m: pair(m,'pilgrim',(77,110,8,-88,1.08),(131,131,3,-97,1.30)),
    "boots-of-the-wheel-runner": lambda m: pair(m,'wheel',(74,112,11,-94,1.05),(126,129,1,-101,1.1)),
    "boots-of-speed": lambda m: pair(m,'speed',(79,116,2,-98,1.07),(113,131,13,-101,1.09)),
    "equestrians-gloves": gloves,
    "dawn-banner": dawn,
    "weathered-cloak": weathered,
    "recanters-cloak": recanter,
    "everflowing-crystal-cloak": crystal,
    "cape-of-conjuring": conjuring,
    "mantle-of-the-last-grove": grove,
    "cape-of-velocity": velocity,
}
