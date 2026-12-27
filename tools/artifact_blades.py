"""Blades, hilts and the winged Alliance crest in the inventory painting's frame."""
from math import cos, sin

import numpy as np

from artifact_solids import angles


def grip(m, a, b, r, rings=5):
    # A leather grip swelling between its two ferrules.
    if rings == 2:
        m.lathe(a,b,[(0,r*1.25),(.12,r*1.23),(.19,r),(.52,r*1.07),
                     (.82,r),(.88,r*1.22),(1,r*1.23)],8)
        return
    profile = [(0,r*1.25),(.065,r*1.23),(.09,r*.91)]
    for i in range(rings):
        t = .12+i*(.76/rings)
        profile.extend([(t,r*1.06),(t+.038,r*.93)])
    profile.extend([(.88,r),(.91,r*1.26),(1,r*1.28)])
    m.lathe(a,b,profile,8 if r <= 7 else 10)


def link(m, x, y, z, w, h, wire, roll=0, n=14, along=(0,1)):
    # Tilt alternate links out of the picture plane.
    dx,dy = np.asarray(along)/np.linalg.norm(along)
    a = np.array([dy*cos(roll),-dx*cos(roll),sin(roll)])
    b = np.array([dx,dy,0])
    c = np.cross(a,b)
    hoop = []
    for t in angles(n):
        centre = np.array([x,y,z])+w*cos(t)*a+h*sin(t)*b
        hoop.append([centre+wire*((cos(t)*a+sin(t)*b)*cos(v)+c*sin(v))
                     for v in angles(4 if n<=8 else 6)])
    m.loft(hoop,True)


def blade(m, path):
    # A peaked spine and two honed cutting edges on each side.
    section = [(1,0),(.62,.67),(.19,.85),(0,1.1),(-.19,.85),(-.62,.67),
               (-1,0),(-.51,-.72),(0,-1),(.51,-.72)]
    m.sweep(path,section=section)


def rusted(m):
    grip(m,(19,164,-1),(52,129,0),5,3)
    m.ball((19,164,0),(8,8,7),9,6)
    m.sweep([(33,114,0,3.8,5),(38,118,0,3,4),(51,130,0,4.5,6),
             (66,143,0,3,4),(70,146,0,3.8,5)],8)
    blade(m,[(52,129,0,8,5),(60,120,0,9,5),(77,103,0,8.7,4.8),
             (101,79,1,8,4.3),(126,54,1,7.6,4),(148,31,2,6.6,3),
             (160,20,2,4,2),(170,10,2,.8,.7)])


def judgement(m):
    grip(m,(90,19,0),(90,51,0),6,2)
    m.ball((90,18,2),(7,8,8),8,4)
    m.sweep([(90,49,0,8,4),(90,60,0,8,5),(90,74,0,7.5,5),
             (90,125,0,7,4),(90,150,0,5.8,3),(90,170,0,.8,1)],
            section=[(1,0),(.30,.9),(-.30,.9),(-1,0),(-.25,-1),(.25,-1)])
    for d in (-1,1):
        m.sweep([(90,52,1,7,8),(90+12*d,53,2,8,6),(90+25*d,51,2,7,4),
                 (90+36*d,48,3,4,3),(90+39*d,41,5,1.5,1)],8)
        for i in (0,2):
            m.sweep([(90+8*d,52,4,3,3),(90+(18+i*4)*d,59-i*3,3,4,2),
                     (90+(24+i*6)*d,62-i*3,2,1,1)],4)
    m.bezel(90,52,8,7,8,5,8)


def wardens(m):
    link(m,21,164,0,7.5,7.5,2.4,n=10)
    grip(m,(27,158,0),(55,128,0),6,2)
    for d in (-1,1):
        m.sweep([(55,128,0,4,6),(55+6*d,128+9*d,1,7,5),
                 (55+17*d,128+14*d,2,6,4),(55+25*d,128+20*d,5,1.5,1)],8)
    blade(m,[(54,129,0,4,4),(72,108,0,6,4),(91,88,0,10,5),
             (117,69,2,12,6),(139,52,6,10,5),(156,32,8,5,4),(168,10,10,.8,.8)])


def hellfire(m):
    grip(m,(21,164,0),(66,116,1),6,2)
    m.ball((21,164,1),(9,9,8),9,5)
    for d in (-1,1):
        m.sweep([(66+x*d,116+y*d,z,1.22*w) for x,y,z,w in
                 [(0,0,0,6),(9,6,0,5),(14,15,0,4),(20,18,1,4),
                  (26,17,2,3),(30,12,3,2),(29,5,4,.9)]],6)
    m.sweep([(66+104*t+s,116-106*t+s,1+3*t,w*1.13,h)
             for t,s,w,h in [(0,0,9,6),(.12,1,10,6),(.18,-2,8,6),(.25,0,11,6),
                             (.36,2,9,5),(.46,-2,10,5),(.57,2,9,5),(.66,0,11,5),
                             (.76,-2,8,4),(.85,1,7,4),(.91,-1,6,3),(1,0,1,1)]],
            section=[(1,0),(.24,.96),(-.24,.96),(-1,0),(-.46,-.85),(.46,-.85)])


def blackshard(m):
    grip(m,(135,22,0),(93,83,0),11)
    m.bezel(135,22,1,16,13,13,10)
    m.sweep([(48,72,0,3),(54,65,0,6),(73,71,0,6),(93,83,0,11),
             (111,99,1,6),(125,105,1,6),(125,118,3,3)],9)
    blade(m,[(93,84,0,17,10),(84,97,0,17,11),(71,110,1,20,11),
             (63,120,2,17,10),(53,131,3,16,8),(45,140,3,12,6),
             (40,153,5,9,5),(28,171,6,1,1)])
    m.bezel(94,83,9,12,12,5,8,twist=.63)


def titans(m):
    grip(m,(150,21,0),(121,58,0),7)
    m.bezel(150,21,2,15,13,11,14)
    m.sweep([(93,47,0,5),(103,40,0,7),(106,49,0,4),(121,58,0,8),
             (137,69,0,5),(146,70,0,7),(141,82,0,5)],9)
    blade(m,[(121,58,0,14,9),(107,78,0,16,9),(91,97,0,18,8),
             (67,123,1,19,9),(41,151,1,17,7),(27,161,1,10,5),(16,171,1,1,1)])
    m.sweep([(111,54,8,5),(104,74,9,4),(93,92,9,2)],7)


def alliance(m):
    # A convex heater shield, a sword down its ridge and swept pinions behind it.
    m.sweep([(90,41,0,23,9),(90,61,0,47,16),(90,92,0,41,18),
             (90,126,0,32,16),(90,152,0,16,10),(90,170,0,2,2)],16)
    for d in (-1,1):
        m.sweep([(90+d*x,y,z,w,h) for x,y,z,w,h in
                 [(19,52,0,8,10),(35,32,-5,11,11),(51,36,-7,11,10),
                  (63,53,-9,13,12),(69,82,-10,11,9),(66,123,-12,6,4),(60,147,-11,1.6,1.5)]],9)
        for i in range(5):
            m.sweep([(90+(37+i*3)*d,32+i*12,-6,9,7),
                     (90+(64+i*2)*d,38+i*15,-4,9,5),
                     (90+(76-i)*d,55+i*20,-1,1,1)],7)
        m.sweep([(90,78,21,5),(90+17*d,72,17,8,6),
                 (90+36*d,65,12,5),(90+41*d,54,10,1)],8)
    blade(m,[(90,75,21,6,4),(90,90,22,6,4),(90,144,14,4,3),(90,170,3,1,1)])
    m.ball((90,39,12),(21,26,19),13,9)
    m.bezel(90,97,26,10,10,6,11)


BLADES = {
    "rusted-blade": rusted, "sword-of-judgement": judgement, "wardens-edge": wardens,
    "sword-of-hellfire": hellfire, "blackshard-of-the-dead-knight": blackshard,
    "titans-gladius": titans, "angelic-alliance": alliance,
}
