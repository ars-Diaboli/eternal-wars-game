"""Bows, hafted weapons, fang and sceptre for the adventure map."""
from math import cos, sin

import numpy as np

from artifact_blades import blade, grip, link
from artifact_solids import angles


def bow(m, strung):
    if strung:
        limb = [(18,165,1,2),(27,154,2,7),(33,134,3,6),(44,114,4,5),
                (67,101,6,6),(87,68,6,6),(97,53,5,6),(111,38,3,5),
                (129,29,3,5),(151,26,2,6),(165,12,1,2)]
        # Separate string, nocked shaft, broadhead and two rows of flights.
        m.sweep([(19,163,0,2.1),(59,139,-2,2),(93,109,-3,2),
                 (128,68,-2,2),(163,14,0,2.1)],5)
        m.lathe((21,68,15),(163,84,15),[(0,2.6),(.85,2.3),(1,2.6)],6)
        blade(m,[(11,67,15,1,1),(32,69,15,6,4),(38,70,15,3,3)])
        for s in (-1,1):
            m.sweep([(131,80,15,2,1.6),(144,81+5*s,15,5,2),
                     (162,83+6*s,15,4,2),(171,84+10*s,15,1,1)],5)
        grip(m,(65,101,6),(87,69,6),9,2)
        link(m,69,117,6,9,13,3,.4,8)
        m.sweep([(62,100,6,4),(69,108,6,3),(76,111,6,4)],6)
    else:
        limb = [(11,164,-1,2),(22,160,1,6),(32,148,4,6),(37,132,5,5),
                (50,119,4,5),(78,112,3,6),(91,94,5,8),(110,81,4,7),
                (119,59,3,6),(139,43,3,5),(156,38,4,6),(168,26,2,6),(169,16,0,2)]
        grip(m,(82,107,4),(109,81,4),7,2)
    m.sweep([(x,y,z,1.24*w) for x,y,z,w in limb],8)
    for end,mid in [(limb[0],limb[2]),(limb[-1],limb[-3])]:
        m.lathe(end[:3],mid[:3],[(0,1.5),(.32,6),(.6,8),(.74,6),(1,5)],7)


def fang(m):
    m.sweep([(10,170,-6,1),(29,162,-4,6),(51,148,-1,12),(73,130,1,16),
             (99,103,7,21),(116,80,9,24),(127,61,8,24),(129,45,7,22)],14)
    grip(m,(111,75,8),(137,32,5),22,5)
    link(m,153,25,4,17,13,4,.28)
    for x,y in [(146,98),(154,113)]:
        m.sweep([(136,53,11,4),(148,68,7,5),(145,85,5,4),(x,y,4,1)],7)


def cleaver(m, rows):
    # From the thick socket to the sharpened lip. The two broad sides of
    # a forged axe head meet at the cutting edge.
    m.sweep(rows,section=[(-1,0),(-.83,.74),(-.52,1),(0,1),(.62,.67),(.95,.20),
                          (1,0),(.95,-.20),(.62,-.67),(0,-1),(-.52,-1),(-.83,-.74)])


def centaur(m):
    m.lathe((70,12,0),(66,169,0),[(0,7),(.07,10),(.23,8),(.35,6),(.72,5),(.92,7),(1,6)],12)
    grip(m,(67,136,0),(66,170,0),6,5)
    grip(m,(70,18,0),(69,48,0),9,3)
    bit(m,70,34,0)
    m.sweep([(81,40,2,3),(83,71,6,3),(82,95,5,4),(82,107,3,2)],7)
    m.sweep([(83,66,5,2),(90,88,5,3),(94,100,3,5),(97,105,4,2)],7)


def woodcutter(m):
    m.sweep([(62,30,0,11),(76,45,2,12),(101,79,6,9),(123,104,4,9),
             (149,130,3,10),(160,148,1,13),(163,151,1,11)],14)
    grip(m,(136,118,4),(159,146,1),10,3)
    # Back poll, eye and splayed blade.
    cleaver(m,[(73,28,0,13,9),(62,36,0,17,14),(51,49,0,15,12),
               (42,62,0,18,9),(35,73,0,23,5),(32,79,0,29,1)])
    m.lathe((58,20,0),(74,41,0),[(0,10),(.07,13),(.36,14),(.74,13),(1,12)],12)


def bit(m, x, y, angle):
    # The beard draws back under the eye. Both horns sit behind the belly of
    # the cutting edge. Follow its arc with a recessed bevel on both faces.
    rows = []
    for t in np.linspace(-1,1,13):
        edge = 50-12*t*t-7*t**3
        inner = 8*abs(t)+14*t*t
        row = []
        for u,w in [(0,.25),(.08,1),(.48,.8),(.80,.48),(.96,.15),(1,0),
                    (.96,-.15),(.80,-.48),(.48,-.8),(.08,-1),(0,-.25)]:
            radial = (1-u)*inner+u*edge
            lateral = t*(29+2*u)+3+5*t*t
            row.append((x+radial*cos(angle)-lateral*sin(angle),
                        y+radial*sin(angle)+lateral*cos(angle),w*(9-6*abs(t))))
        rows.append(row)
    m.loft(rows)


def orc(m):
    m.lathe((25,157,0),(129,34,0),[(0,14),(.05,16),(.14,11),(.73,12),(.85,16),(1,10)],12)
    grip(m,(35,141,0),(94,77,0),10,6)
    for angle in (.67,.67+np.pi):
        bit(m,111,58,angle)
    grip(m,(99,67,0),(124,36,0),16,3)
    m.sweep([(109,60,8,3),(103,87,14,4),(98,114,10,6),(97,155,4,1)],7)
    m.sweep([(115,63,8,3),(117,98,11,3),(121,116,7,6),(115,138,4,1)],7)


def club(m):
    m.sweep([(24,164,1,8),(30,155,2,11),(54,129,3,10),(86,94,0,12),
             (107,74,-2,18),(121,53,-3,17)],12)
    grip(m,(28,161,1),(69,113,2),9,6)
    m.sweep([(107,83,0,8,12),(120,72,0,28,22),(130,57,0,36,34),
             (132,34,0,34,31),(131,18,0,26,23),(126,10,0,13,14)],11)
    for a,b in [((101,28,12),(153,70,14)),((102,65,21),(162,42,12)),
                ((127,10,10),(129,84,10))]:
        m.sweep([(*a,5,3),(*((np.add(a,b)*.5)[:2]),36,6,4),(*b,5,3)],8)


def flail(m):
    m.lathe((24,164,0),(82,52,2),[(0,10),(.05,12),(.2,8),(.76,7),(.85,10),(.95,9),(1,6)],11)
    grip(m,(26,159,0),(69,77,1),9,2)
    chain = np.array([(84,47),(94,31),(109,20),(125,22),
                      (139,37),(146,56),(147,77),(139,96)])
    for i,((x,y),direction) in enumerate(zip(chain,np.gradient(chain,axis=0))):
        link(m,x,y,4*sin(i*.8),8,14,4,(-1)**i*.74,8,direction)
    m.ball((132,118,3),(24,24,23),12,8)
    for a in angles(7):
        m.sweep([(132+r*cos(a),118+r*sin(a)+down,z,w)
                 for r,down,z,w in [(17,0,12,7),(27,1,16,5),(35,9,11,1)]],6)


def sceptre(m):
    a,b = (40,158,0),(106,53,3)
    m.lathe(a,b,[(0,9),(.08,10),(.11,7),(.32,7),(.35,10),(.38,6),
                 (.79,6),(.82,10),(.86,7),(.95,8),(1,12)],12)
    m.ball((40,158,0),(10,10,10),10,7)
    m.sweep([(105,52,2,9),(117,37,2,17),(131,24,2,11),(139,10,3,1)],10)
    for i in range(3):
        m.sweep([(103,57,7,7),(97+i*16,46+i*3,11,7),
                 (100+i*21,28+i*6,10,5),(117+i*14,12+i*7,8,1)],8)


WEAPONS = {
    "bow-of-elven-cherrywood": lambda m: bow(m,False),
    "bow-of-the-sharpshooter": lambda m: bow(m,True),
    "bone-dragons-fang": fang, "centaurs-ax": centaur, "woodcutters-axe": woodcutter,
    "orcs-first-axe": orc, "ogres-club-of-havoc": club,
    "lizard-warriors-flail": flail, "sceptre-of-cinders": sceptre,
}
