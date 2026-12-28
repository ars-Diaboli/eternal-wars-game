"""Broken bronze fittings, carved Legion fragments and living relics."""
from math import cos, sin, pi, tau

import numpy as np

from artifact_solids import angles


def link(m, x, y, z, width, height, wire, yaw, tilt, n=14, sides=6, broken=False):
    # Twist successive links out of the picture plane. Stretch the middle
    # of each oval into parallel sides and leave one sawn link open.
    u = np.array([cos(yaw), sin(yaw), 0])
    v = np.array([-sin(yaw)*cos(tilt), cos(yaw)*cos(tilt), sin(tilt)])
    w = np.cross(u, v)
    rings = []
    for a in (np.linspace(.52, tau-.43, n) if broken else angles(n)+pi/n):
        radial = cos(a)*u + sin(a)*v
        p = [x,y,z] + height*radial + np.sign(cos(a))*(width-height)*u
        rings.append([p+wire*(cos(b)*radial+sin(b)*w) for b in angles(sides)])
    m.loft(rings, closed=not broken)


def chain(m):
    # The nearer course rests against the top of the rear links.
    for i, (x,y,z) in enumerate([(94,53,-21),(132,64,-12),(140,93,0),(132,123,17),
                                 (89,127,23),(48,120,15),(42,90,0),(54,64,-14)]):
        a = i*pi/4
        link(m,x,y,z,30,17,7.8,a,.18 if i%2 == 0 else 1.24,12,6)


def cuff(m, x, y, z, r, n):
    # Open rolled iron with a bevel on the outward edge of each lip.
    section = [(-.12,-.33),(.015,-.33),(.05,-.28),(.05,.29),(.01,.34),(-.12,.34)]
    if r < 40:
        section = [(-.15,-.33),(.05,-.33),(.05,.34),(-.15,.34)]
    rings = []
    for a in np.linspace(-.71, 4.93, n):
        rings.append([(x+r*(1+s)*cos(a), y+r*(.49*(1+s)*sin(a)+.872*t),
                       z+r*(.872*(1+s)*sin(a)-.49*t)) for s,t in section])
    m.loft(rings)
    m.sweep([(x-r*1.028,y+r*t,z-r*t*.52,r*.13) for t in (-.34,.34)],5)
    m.sweep([(x+.14*r,y+.26*r,z+.83*r,r*.18,r*.16),
             (x+.14*r,y+.64*r,z+.97*r,r*.18,r*.18)],5)


def shackle(m):
    cuff(m,94,67,-10,65,26)
    # Pins on the projecting lug and hinge knuckles.
    for i in range(3):
        m.lathe((27,46+i*19,1-i*10),(27,64+i*19,-8-i*10),
                [(0,9),(.08,11),(.92,11),(1,9)],8)
    m.bezel(108,96,60,9,10,7,9)
    link(m,122,109,66,21,15,7,1.34,1.15,12,6)
    link(m,136,135,68,31,17,8,1.14,.28,15,6,True)


def shackles(m):
    cuff(m,60,51,-11,35,12)
    cuff(m,145,78,-7,26,10)
    for a in (.56,1.16,2.1,2.78,3.54):
        m.sweep([(60+35*cos(a),51+17*sin(a),-11+30*sin(a),6),
                 (60+48*cos(a),51+24*sin(a),-11+42*sin(a),.7)],4)
    for i,(x,y,a) in enumerate([(64,96,1.6),(67,119,1.14),(81,136,.52),
                                (100,143,.17),(119,139,-.18),(136,130,-.85),
                                (148,116,-1.03),(154,100,-1.08)]):
        link(m,x,y,24-i,14,11,4.6,a,.26 if i%2 == 0 else 1.17,6 if i%2 else 8,4)


def bowstring(m):
    # Two turns of continuous silk, separated vertically at the crossing.
    path = [(21,106,13,4),(28,78,6,5),(54,53,-3,6)]
    for a in np.linspace(-2.01, tau*2-1.42, 68):
        z = -11+1.6*(a+2)-14*cos(a)
        path.append((93+53*cos(a)+.7*a,81+40*sin(a)-6*cos(a)-.35*a,z,8.6))
    path.extend([(133,46,-7,5),(156,58,-7,5),(167,73,-4,5),(169,90,1,5),
                 (159,111,6,5),(137,131,12,4)])
    m.sweep(path,5)
    for x,y,a in [(21,106,1.89),(137,131,2.48)]:
        dx,dy = cos(a),sin(a)
        m.lathe((x-14*dx,y-14*dy,11),(x+6*dx,y+6*dy,14),
                [(0,5),(.19,6),(.87,6),(1,8)],6)
        link(m,x+14*dx,y+14*dy,15,10,6,2.7,a,.21,8,4)


def wheel(m):
    # Fractured section of a broad cog. Extrude along the curve with
    # separate teeth so the corners at the roots stay sharp.
    def point(a,r,z):
        return 143+r*cos(a), 155+r*sin(a), z
    m.loft([[point(a,r,z) for r,z in [(61,-12),(64,-17),(112,-17),(116,-11),
                                       (116,13),(111,18),(67,18),(61,12)]]
            for a in np.linspace(3.12,4.92,20)])
    for a in np.linspace(3.30,4.76,6):
        m.loft([[point(a+t*d,r,z) for t,z in [(-1,-10),(-.72,-16),(.72,-16),(1,-10),
                                              (1,9),(.72,16),(-.72,16),(-1,9)]]
                for r,d in [(109,.13),(119,.091),(134,.07),(137,.06)]])
    m.sweep([(*point(a,93,17),4) for a in np.linspace(3.14,4.87,18)],7)
    for a in (3.60,4.58):
        m.bezel(*point(a,78,18),6,6,6,12)


def leaf(m, x, y, z, dx, dy, size):
    m.sweep([(x+dx*t,y+dy*t,z+sin(pi*t)*4,w,w*.36) for t,w in
             [(0,.75),(.34,size),(.64,.81*size),(1,.42)]],7)


def root(m):
    # Gnarled core under intertwined buttresses and two rooted shoots.
    m.sweep([(23,155,-3,5),(34,126,-5,22),(68,95,-3,28),
             (90,84,-4,23),(117,57,-6,19),(148,44,-6,17),(161,23,-4,12)],13)
    for path in [
        [(14,118,0,2),(39,110,12,9),(59,91,18,8),(89,73,16,10),(119,52,10,8),(153,46,3,7)],
        [(28,169,0,2),(37,142,10,6),(54,126,22,9),(67,93,21,8),(96,66,14,8),(118,36,1,1)],
        [(99,88,2,6),(110,65,10,11),(119,48,13,7),(147,39,13,7),(146,15,5,1)],
        [(79,100,6,13),(112,119,4,8),(135,126,8,6),(143,147,4,4),(157,164,1,1)],
        [(90,101,0,10),(123,96,-4,7),(139,103,7,5),(152,101,4,4),(171,126,3,.6)],
        [(80,101,10,8),(88,120,9,4),(75,135,6,3),(79,144,6,2),(66,159,3,.6)],
        [(152,48,-1,6),(157,68,2,4),(142,76,6,3),(129,94,1,.6)],
        [(44,96,0,6),(49,72,8,8),(63,63,5,5),(81,77,5,3)],
        [(19,135,0,4),(29,138,4,5),(31,159,0,2),(27,172,3,.6)],
        [(66,91,19,4),(77,86,20,5),(86,102,24,4),(85,112,22,1)],
        [(99,78,7,3),(101,100,8,4),(119,112,3,2),(129,114,4,.6)],
        [(83,72,12,6),(68,59,3,3),(50,58,4,1)],
        [(111,117,6,5),(127,126,5,4),(130,140,4,2),(118,151,3,.5)]]:
        m.sweep(path,9)
    for x,y,z,s in [(87,65,9,1),(87,108,23,.68),(34,108,6,.51)]:
        m.sweep([(x,y,z,2),(x-4*s,y-16*s,z+1,1.5),(x-10*s,y-37*s,z+3,.65)],6)
        for h,dx,dy in [(19,-19,-6),(23,15,-11),(32,-20,-11),(37,13,-18)]:
            leaf(m,x-h*s*.26,y-h*s,z+2,dx*s,dy*s,5*s)


def seed(m):
    # Two curved halves open around the sprout. The deep cleft narrows at the tip.
    for sign in (-1,1):
        rings = []
        for y,x,r,d,gap in [(32,94,6,10,13),(35,94,24,24,10),(39,94,34,32,8),
                            (56,93,57,51,5),(70,91,64,59,3),(84,90,68,62,2),
                            (98,88,68,62,.6),(110,84,66,59,-.3),(135,76,53,46,-.4),
                            (149,68,42,36,-.4),(157,62,33,26,-.4),(169,49,6,7,-.4)]:
            rings.append([(x+sign*(gap+r*cos(a)),y,d*sin(a))
                          for a in np.linspace(-pi/2,pi/2,27)])
        m.loft(rings)
    m.sweep([(89,68,2,4),(91,38,7,3),(94,20,12,1)],10)
    leaf(m,92,32,10,27,-22,7)
    leaf(m,92,31,9,-18,-17,6)
    m.sweep([(49,166,6,1),(57,148,37,3),(77,116,60,3.7),
             (96,100,61,3),(116,89,57,2),(134,58,28,1)],8)
    for path in [
        [(64,137,45,2),(59,103,57,2),(43,81,39,1),(39,65,21,.5)],
        [(59,112,54,1.8),(63,83,56,1.4),(84,60,45,.5)],
        [(81,111,62,2),(87,83,62,2),(79,64,50,.5)],
        [(115,89,57,2),(132,97,48,2),(151,86,24,.5)],
        [(53,155,28,2),(78,140,43,2),(113,120,50,1),(138,119,34,.5)],
        [(65,133,44,2),(47,123,43,2),(31,106,27,.5)]]:
        m.sweep(path,7)

def crest(m, x, y, z, s, detail):
    # The crest follows the crown from the nape over the forehead.
    rings = []
    for a in np.linspace(-.19,1.96,detail):
        rings.append([(x-s*r*cos(a), y-s*r*sin(a), z+s*(d-25*cos(a)))
                      for r,d in [(45,-10),(73,-6),(76,1),(70,7),(45,11)]])
    m.loft(rings)


def head(m):
    # Neck, turned jaw, projecting cheekbones, brow ridge and nose.
    m.sweep([(95,102,-9,30),(99,135,-7,26),(91,157,-10,32)],16)
    m.sweep([(93,48,-2,19,21),(96,66,2,37,29),(101,85,5,39,35),
             (104,101,8,35,34),(109,117,11,30,31),(117,132,15,20,20),
             (118,136,18,11,13)],17)
    m.sweep([(122,76,31,5),(125,88,36,6),(131,97,43,7),(127,99,42,5)],10)
    m.sweep([(96,82,36,1),(106,77,39,4),(120,80,40,4),
             (126,77,36,5),(135,75,27,3),(139,81,18,1)],8)
    m.ball((125,108,39),(10,4,4),10,5)
    m.ball((123,119,38),(11,6,6),10,5)
    # Helmet with brim, turned ear bosses, neck guard and angular cheek guards.
    m.sweep([(100,33,-11,11,12),(97,44,-10,29,25),(95,63,-8,41,38),
             (96,82,-4,45,43),(95,96,-11,38,33)],19)
    m.sweep([(64,91,-12,15),(64,121,-15,14),(65,141,-22,14)],10)
    for x,z,d in [(70,19,1),(134,2,-1)]:
        m.bezel(x,98,z,9,10,8,14)
        m.sweep([(x+7*d,95,z,8,4),(x+18*d,104,z+5,10,5),
                 (x+20*d,123,z+7,10,4),(x+30*d,130,z+8,1,1)],8)
    m.sweep([(69,94,23,3),(84,79,34,4),(112,65,35,5),(128,67,30,5),
             (139,77,15,3)],9)
    crest(m,112,86,-4,1,20)
    for a in np.linspace(.08,1.86,8):
        m.sweep([(112-r*cos(a),86-r*sin(a),4-25*cos(a),w)
                 for r,w in [(48,1.6),(62,2.1),(74,.8)]],6)


def torso(m):
    # Curved Roman cuirass ending in a pointed rolled belt.
    m.sweep([(94,29,-5,30,26),(91,45,-1,48,35),(90,72,2,59,40),
             (94,97,0,49,34),(98,121,0,42,29),(99,144,0,44,32),
             (110,161,-3,31,23),(113,171,-6,9,14)],18)
    m.sweep([(96,16,-7,18,21),(95,28,-6,22,25),(96,44,-5,28,29)],13)
    for side in (-1,1):
        m.ball((113+side*22,72,28),(24,17,14),12,6)
        m.sweep([(94+side*37,44,-6,18,17),(91+side*48,56,-10,25,26),
                 (91+side*58,70,-12,22,23),(91+side*61,84,-10,17,17)],12)
        for i in range(2):
            m.sweep([(97+side*(29+9*i),30+6*i,-8,6),(96+side*(41+9*i),36+7*i,1,12),
                     (94+side*(53+10*i),46+8*i,9,12),(93+side*(62+7*i),60+8*i,6,8)],9)
        x = 108+side*31
        m.sweep([(x-11,28,-6,7),(x-8,30,10,9),(x,45,29,8)],8)
        m.bezel(x,45,31,8,8,5,12)
        m.sweep([(119,155,25,3),(116+side*19,145,30,3),
                 (108+side*32,137,19,3),(99+side*42,139,4,2)],8)
        m.sweep([(119,116,29,1.5),(117+side*6,97,35,2.5),
                 (113+side*25,81,42,2),(110+side*29,56,35,1)],8)
        for i in range(4):
            leaf(m,118+side*(6+i*5),98-i*7,36+min(i*3,6),side*8,-7,2.8)


def plinth(m, x, y, z, s):
    corners = [(-49,-6,-22),(18,-13,-22),(49,-4,22),(-19,7,22)]
    m.loft([[(x+s*u*k,y+s*(v+b),z+s*d*k) for u,v,d in corners]
            for k,b in [(.94,0),(1,2),(1,7),(.96,9),(.96,23),(1,25)]])


def legs(m):
    plinth(m,91,140,0,1)
    for x,dx,z in [(79,-10,12),(104,-2,-12)]:
        m.sweep([(x,32,z,15,17),(x,51,z,11,12),(x+dx,75,z+4,10,12),
                 (x+dx,86,z+3,11,12),(x+dx,111,z,6,8),
                 (x+dx,123,z,7,8)],14)
        m.sweep([(x+dx+7,71,z+9,1,2),(x+dx,81,z+10,10,6),
                 (x+dx-1,102,z+9,7,5),(x+dx,116,z+6,7,5)],11)
        m.lathe((x+dx,110,z),(x+dx,121,z),[(0,7),(.3,8),(.65,7),(1,9)],12)
        m.sweep([(x+dx,118,z,8,8),(x+dx+1,125,z+4,10,10),
                 (x+dx+(11 if z<0 else 2),131+z*.37,z+13,10,13),
                 (x+dx+(21 if z<0 else 3),133+z*.4,z+20,7,10)],12)
        for i in range(3):
            m.sweep([(x+dx-8,81+i*8,z+12,1),(x+dx,88+i*8,z+15,2),
                     (x+dx+5,79+i*8,z+13,1)],7)
    m.sweep([(91,17,0,19,13),(91,26,0,25,16),(91,42,0,27,21)],15)
    for a in angles(12):
        m.sweep([(91+cos(a)*r,y,sin(a)*r*.72,w,7) for r,y,w in
                 [(21,22+5*sin(a),6),(23,33,7),(26,45+5*sin(a)+2*cos(3*a),7)]],9)


def statue(m):
    # Keep the spear and crest legible even at the 1500-triangle tier.
    plinth(m,91,155,0,.65)
    m.sweep([(66,32,8,1.4),(67,62,7,1.7),(70,151,5,1.5)],7)
    m.sweep([(64,11,8,.35),(65,26,8,4.7),(66,34,8,1.7)],7)
    m.lathe((66,30,8),(66.2,38,8),[(0,1.8),(.2,2.4),(.7,1.7),(1,2.1)],8)
    for s in (-1,1):
        x = 90+s*9
        m.sweep([(x,92,0,7),(x+s,113,2,5),(x+s*2,121,2,6),
                 (x+s*2,141,1,3),(x+s*3,150-s*2,5,6),(x+s*4+3,153-s*2,9,5)],7)
    m.sweep([(93,42,0,7),(91,53,0,16),(92,67,0,13),(91,75,0,10),
             (91,81,0,13),(91,99,0,16)],10)
    for i in range(5):
        m.sweep([(80+i*5,78,6,3),(78+i*6,99,8,3.8)],6)
    m.sweep([(76,60,1,6),(72,69,4,5),(65,62,10,4)],7)
    m.ball((65,64,10),(5,5,6),7,4)
    m.sweep([(105,51,-1,6),(109,72,0,4),(113,81,1,4),(113,96,3,3)],7)
    for x in (76,105):
        m.sweep([(x,46,0,3),(x,52,2,7),(x,58,1,6)],7)
    m.sweep([(91,20,0,3),(90,26,0,9),(91,32,1,8),
             (94,38,3,6),(92,44,0,5)],9)
    crest(m,94,32,0,.26,10)
    m.sweep([(87,32,6,1),(94,26,9,2),(97,29,5,1)],6)


LEGION = {
    "head-of-legion": head, "torso-of-legion": torso, "legs-of-legion": legs,
    "statue-of-legion": statue, "shackle-of-war": shackle, "chain-of-war": chain,
    "shackles-of-war": shackles, "bowstring-of-the-unicorns-mane": bowstring,
    "root-of-the-oldest-tree": root, "seed-of-the-world-tree": seed, "heart-of-the-wheel": wheel,
}
