"""Hollow shanks, raised settings, twisted vines and the Magi armillary."""
from math import cos, sin

import numpy as np

from artifact_solids import angles


def band(m, x, y, radius, width, thickness, pitch, twist, *, z=0, flare=0, n=36):
    # The minor axis is foreshortened. Rotate the physical circle in depth
    # so the nearer shoulder occludes the farther one on a camera turn.
    c,s = cos(twist),sin(twist)
    u = np.array([c,s,0])
    v = np.array([-s*cos(pitch),c*cos(pitch),sin(pitch)])
    normal = np.cross(u,v)
    section = [(-1,-.82),(-.74,-1),(.58,-1),(.92,-.80),(1,-.48),
               (1,.48),(.92,.8),(.58,1),(-.74,1),(-1,.82)]
    circles = []
    for a in angles(n):
        face = max(0, -sin(a))**4
        w = width+flare*face
        radial = u*cos(a)+v*sin(a)
        circles.append([[x,y,z]+radial*(radius+t*thickness)+normal*(b*w)
                        for t,b in section])
    m.loft(circles,True)


def life(m):
    band(m,90,93,74,10,6,1.22,0,flare=6)
    heart = [(27*sin(a)**3, -23*cos(a)+9*cos(2*a)+4*cos(3*a)+2*cos(4*a)) for a in angles(24)]
    m.bezel(92,109,66,0,0,13,shape=heart)
    m.bezel(92,109,78,0,0,11,shape=[(x*.79,y*.79) for x,y in heart])


def reckoning(m):
    band(m,91,99,75,15,7,-.99,-.48,flare=13)
    # A squared seal with bevelled corners. Reserve the face for the scales.
    edge = [(-34,-37),(33,-37),(44,-28),(44,27),(35,37),(-34,37),(-44,28),(-44,-27)]
    m.bezel(105,60,55,0,0,19,twist=-.24,shape=edge)
    m.bezel(137,73,71,7,9,6,10)


def pale_fire(m):
    band(m,93,107,68,11,7,-.99,-.77,flare=12)
    m.bezel(74,54,49,46,43,17,18)
    m.ball((74,53,64),(37,38,34),16,10)
    for s in (-1,1):
        m.sweep([(74+s*38,50,59,2),(74+s*34,77,76,6),
                 (74+s*24,91,73,8),(74+s*4,102,57,3)],8)


def wayfarer(m):
    band(m,95,101,70,12,7,-.84,-.57,n=34,flare=9)
    m.bezel(80,54,55,37,33,13,20)
    # Raised compass points meet at the central stud.
    for a in (0,np.pi/2):
        m.sweep([(78+t*cos(a-.11),56+t*sin(a-.11),z,w,h)
                 for t,z,w,h in [(-40,68,1,1),(-8,72,5,4),(0,76,6,6),
                                  (8,72,5,4),(40,68,1,1)]],6)
    m.ball((78,56,78),(7,7,6),8,5)


def wellspring(m):
    band(m,90,106,65,13,8,-.94,-.73,flare=12)
    for d in (-1,1):
        m.sweep([(31,117+9*d,37,5),(47,81+9*d,56,10),
                 (82,69+9*d,74,9),(118,51+9*d,70,9),(133,37+9*d,41,3)],9)
    m.loft([[(109+cos(a)*r,y,70+sin(a)*r) for a in angles(9)]
            for y,r in [(8,2),(34,15),(41,15),(56,7),(61,4)]])
    m.bezel(109,49,50,29,25,11,15)


def sulfur(m):
    band(m,90,116,55,14,7,-.83,-.94,flare=7)
    m.bezel(83,76,36,43,31,16,14)
    # Cleaved, uneven aggregate in the mount.
    for x,y,r in [(72,68,18),(91,65,14),(101,75,12),(62,73,10),(80,76,15)]:
        m.loft([[(x+r*k*cos(a+phase),y+r*k*sin(a),z+sin(3*a+x)*3) for a in angles(7)]
                for z,k,phase in [(45,.85,0),(59,1,.1),(69,.62,.18),(73,.48,.21)]])


def vitality(m):
    # Two intertwining stems follow a tilted hoop. Each is a closed tube.
    for phase in angles(2):
        path = []
        for a in angles(26):
            d = phase+4*a
            u = np.array([cos(a), .92*sin(a), .392*sin(a)])
            v = np.array([0,-.392,.92])
            centre = np.array([91,101,0])+(70+6*cos(d))*u+6*sin(d)*v
            path.append([centre+6.6*(u*cos(b)+v*sin(b)) for b in angles(6)])
        m.loft(path,True)
    for x,y,s in [(39,55,-1),(114,42,1),(129,48,1)]:
        m.sweep([(x,y,-25,2),(x+8*s,y-10,-24,8,3),(x+14*s,y-18,-19,8,3),
                 (x+24*s,y-28,-12,1)],6)


def magi(m):
    band(m,91,100,60,9,8,.28,.05)
    # The smaller tilted meridian passes behind and in front of the sphere.
    band(m,91,100,57,2.2,2.4,-1.23,-.33,n=19)
    m.lathe((91,45,0),(91,157,0),[(0,3.8),(.2,2.5),(.8,2.5),(1,3.8)],8)
    m.ball((91,100,0),(31,31,31),15,10)
    band(m,91,22,10,3,3,.12,.02,n=12)
    for y in (47,157):
        m.bezel(91,y,3,12,16,10,9)


RINGS = {
    "iron-band": lambda m: band(m,91,91,73,21,8,-.86,-.83,n=48),
    "ring-of-conjuring": lambda m: band(m,91,91,73,18,6,-.80,-.79,n=46),
    "ring-of-life": life, "ring-of-reckoning": reckoning,
    "ring-of-pale-fire": pale_fire, "ring-of-the-wayfarer": wayfarer,
    "ring-of-the-wellspring": wellspring, "eversmoking-ring-of-sulfur": sulfur,
    "ring-of-vitality": vitality, "ring-of-the-magi": magi,
}
