"""Parchment, seals, crystal balls and their metal supports."""
from math import cos, sin

import numpy as np

from artifact_solids import angles, unit


def rolled(m, level):
    a,b = ((32,142,21),(149,38,-21)) if level == 1 else ((36,102,17),(143,46,-17))
    axis = unit(np.subtract(b,a))
    side = unit(np.cross(axis,[0.,0.,1.]))
    front = np.cross(side,axis)

    def wrap(t,r):
        return [a+t*np.subtract(b,a)+r*(side*cos(v)+front*sin(v)) for v in angles(20)]

    # Hollow cut ends. Follow the outer roll back along the inner wall.
    m.loft([wrap(t,r) for t,r in [(0,25),(.04,27),(.34,26),(.51,25),(.70,26),
                                  (.97,27),(1,25),(1,13),(.96,12),(.04,12),(0,14)]],True)
    if level == 1:
        m.loft([wrap(t,r) for t,r in [(.012,13),(.10,14),(.12,7),(.018,8)]],True)
        m.lathe(a,b,[(.095,10),(.94,10)],12)
        # Cord wound around the centre and the two loose tails.
        m.loft([wrap(t,r) for t,r in [(.447,25),(.455,28),(.51,28),(.52,25)]],True)
        m.sweep([(98,102,24,3),(100,131,18,2.4),(108,157,8,2)],6)
        m.sweep([(96,100,23,3),(96,124,19,2),(92,145,12,1.3)],6)
        m.bezel(101,99,26,18,19,7,16)
    else:
        for end,d in [(a,-1),(b,1)]:
            m.lathe(end-axis*d*3,end+axis*d*24,
                    [(0,15),(.20,18),(.30,17),(.50,10),(.72,10),(.85,12),(1,8)],12)
        m.loft([wrap(t,r) for t,r in [(.37,25),(.39,28),(.59,28),(.61,25)]],True)
        for x,y in [(73,155),(114,139)]:
            m.sweep([(100,83,19,7,2),((x+100)*.5,118,16,10,2),(x,y,6,6,1)],6)
        m.bezel(106,79,26,19,20,7,18)


def opened(m, level):
    # The sheet curves backwards at the centre, then returns over the lower rod.
    gold = level == 4
    x,y = (31,56) if gold else (28,64)
    dx,dy = (104,-26) if gold else (104,-32)
    rings = []
    for t,h in [(0,0),(.09,3),(.28,-4),(.53,-11),(.77,-7),(.94,1),(1,0)]:
        row = []
        for u in np.linspace(0,1,13):
            wave = sin(13*u+2*t)*1.5
            edge = t**8*(3*sin(38*u)+2*sin(91*u))
            row.append((x+dx*u+18*t,y+dy*u+86*t+edge,h+wave))
        rings.append([(a,b,c+1.8) for a,b,c in row]+[(a,b,c-1.8) for a,b,c in reversed(row)])
    m.loft(rings,sheet=True)
    for t in (0,1):
        a = np.array([x+t*18,y+t*86,3])
        b = a+[dx,dy,-2]
        m.lathe(a,b,[(0,13),(.04,14),(.075,12),(.50,11),(.93,12),(.97,14),(1,13)],14)
        for v,d in [(a,-1),(b,1)]:
            tip = v+unit(b-a)*d*(23 if gold else 18)
            m.lathe(v,tip,[(0,10),(.22,15),(.43,14),(.6,9),(.79,8),(1,2.5)],10)
    seals = [(75,97),(100,92),(128,86)] if gold else [(125,119)]
    for i,(u,v) in enumerate(seals):
        m.sweep([(u-4,v-19,9,6,2),(u,v,15,9,2),(u+6,v+24,14,9,2),
                 (u+9,v+(52 if gold else 33),8,7,1.6)],6)
        m.bezel(u,v,17,12,13,6,12)


def orb(m, mana=False):
    x,y,r = (92,72,61) if mana else (91,75,65)
    m.ball((x,y,0),(r,r,r),26,14)
    if mana:
        # A tripod with swept feet, with the third leg behind the globe.
        for s in (-1,1):
            m.sweep([(x+s*53,100,12,4),(x+s*43,127,18,9),(x+s*41,145,9,6),
                     (x+s*52,164,1,6),(x+s*60,166,1,6),(x+s*62,157,0,3)],9)
            m.sweep([(x,143,41,4),(x+s*15,133,35,7),(x+s*33,132,27,5),
                     (x+s*50,115,16,3)],8)
        m.sweep([(x,108,-34,11),(x,129,-44,7),(x,159,-57,5),(x,166,-57,7)],9)
        m.bezel(x,136,35,11,16,9,12)
    else:
        # Turned plinth with a rolled foot and four raised claws.
        m.lathe((x,119,0),(x,171,0),
                [(0,43),(.23,43),(.35,34),(.54,32),(.68,41),(.76,42),(.83,39),(.93,42),(1,38)],18)
        for a in angles(4):
            m.sweep([(x+w*cos(a),h,w*sin(a),t,b) for w,h,t,b in
                     [(33,151,9,7),(46,135,12,10),(59,119,10,10),
                      (67,97,6,7),(68,86,1.2,2)]],10)
            # Each claw carries the bronze from the centre of the base.
            m.paint_last(89,135,12,23)


TREASURES = {
    "spell-scroll-1": lambda m: rolled(m,1),
    "spell-scroll-2": lambda m: rolled(m,2),
    "spell-scroll-3": lambda m: opened(m,3),
    "spell-scroll-4": lambda m: opened(m,4),
    "mystic-orb-of-mana": lambda m: orb(m,True),
    **{f"orb-of-{element}": orb for element in
       ("driving-rain", "silt", "tempestuous-fire", "the-firmament")},
}
