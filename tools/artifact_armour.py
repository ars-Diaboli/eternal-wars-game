"""Fitted cuirasses, articulated bone harnesses and scale coats in inventory paint."""
from math import cos, sin, pi
import numpy as np
from artifact_solids import angles


def shell(m, rows, shift=0, gap=0, n=20):
    """Hollow armour. Shift the breast ridge in three-quarter views.
    Each row sets height, half-width, depth and the drop towards the point.
    """
    def ring(row, inset=0):
        y, w, d, drop = row
        return [(92+(w-inset)*sin(t)-shift*cos(t), y+drop*max(0,1-abs(sin(t)))**1.25,
                 (d-inset)*cos(t)) for t in np.linspace(gap, 2*pi-gap, n, endpoint=bool(gap))]
    if gap:
        m.loft([ring(r)+ring(r,5)[::-1] for r in rows], sheet=True)
    else:
        inner = [rows[-1], rows[len(rows)//2], rows[1], rows[0]]
        m.loft([ring(r) for r in rows]+[ring(r,4) for r in inner], closed=True)


def sleeve(m, side, x, y, height, radius, turn=0):
    # Oblique reinforced arm hole, including the lining and turned lip.
    def ring(k, scale):
        return [(x+side*(k-8*cos(a))-turn*sin(a), y+height*scale*cos(a)+.32*k,
                 radius*scale*sin(a)+turn*k*.05) for a in angles(16)]
    m.loft([ring(k,s) for k,s in [(-14,.88),(-7,1),(3,1),(5,.96),(5,.83),(-14,.76)]],closed=True)


def faithful(m):
    shell(m,[(18,25,18,14),(20,31,21,15),(29,45,26,12),(59,55,34,8),
             (75,53,35,7),(119,41,26,14),(140,54,31,23),(146,58,32,25)],13)
    for s in (-1,1):
        sleeve(m,s,92+s*48,50,32,28,8)
        m.sweep([(80,163,32,2),(80+s*22,151,29,2.4),(87+s*40,143,18,2),
                 (92+s*55,141,3,2)],7)
    m.bezel(78,72,37,10,10,6)
    for a in angles(12):
        m.sweep([(78+r*cos(a),72+r*sin(a),z,thick)
                 for r,z,thick in [(8,39,2),(17,37,1.9),(32,31 if abs(cos(a))>.6 else 34,.5)]],6)


def vow(m):
    shell(m,[(14,26,19,12),(24,30,22,17),(25,33,23,17),(28,47,26,18),
             (60,58,34,10),(77,54,33,6),(117,43,26,12),(136,51,29,23),(145,56,31,25)],11)
    for s in (-1,1):
        sleeve(m,s,91+s*52,53,32,24,7)
        for i in range(5):
            m.sweep([(81+s*8,67+i*2,36,3),(81+s*(25-i),60+i*6,33,5,4),
                     (81+s*(49-i*3),36+i*11,21,1)],8)
        m.sweep([(81+s*16,149,30,1),(81+s*19,118,26,2),
                 (81+s*26,102,25,2),(81+s*42,97,14,1)],7)
    m.bezel(80,68,37,12,14,8)
    m.ball((80,68,43),(6,9,5),10,6)


def wood(m):
    shell(m,[(13,28,19,20),(25,31,22,19),(31,48,25,17),(71,55,34,8),
             (117,41,25,11),(151,47,30,16)],18)
    for s in (-1,1):
        sleeve(m,s,91+s*46,64,32,27,10)
        m.sweep([(92+s*40,30,9,6,3),(81+s*37,54,26,6,3),(73+s*31,87,31,5,3),
                 (74+s*30,99,23,5,2)],8)
        m.bezel(74+s*32,57,32,8,7,5,8,twist=.26)
        for i in range(3):
            m.sweep([(68+i*4,84+i*19,35-i*3,3),(69+s*15,69+i*21,31-i*2,6,4),
                     (77+s*32,54+i*25,22,3),(88+s*42,49+i*26,12,1)],7)
    m.sweep([(42,144,6,6,3),(63,143,27,6,3),(89,139,32,6,3),
             (118,133,25,6,3),(132,129,9,6,3)],9)
    m.bezel(86,139,34,10,9,5,8,twist=-.24)


def brimstone(m):
    shell(m,[(14,27,19,21),(32,33,22,15),(38,49,26,11),(72,56,34,6),
             (110,41,27,13),(119,46,30,12),(125,44,28,13),(147,52,34,22)],16)
    for s in (-1,1):
        sleeve(m,s,92+s*47,65,28,27,9)
        m.sweep([(85+s*22,29,6,10,7),(85+s*37,38,12,16,13),
                 (85+s*49,52,19,15,12),(85+s*52,64,26,11,7)],12)
        # Cheek plates rising into the barbed brow of the demon.
        m.sweep([(71,74,37,6),(71+s*14,67,36,8),(72+s*25,59,32,5),
                 (74+s*29,44,27,1)],8)
        m.sweep([(72+s*25,78,31,5),(72+s*17,91,36,7),
                 (72+s*13,110,34,5),(72,122,32,3)],9)
        m.sweep([(72+s*12,105,38,3),(72+s*13,95,43,3),(72+s*10,89,44,.7)],7)
    m.ball((71,83,36),(9,9,9),10,6)
    m.sweep([(71,118,35,5),(71,139,33,6),(71,167,34,1)],8)


def titan(m):
    shell(m,[(12,20,19,8),(27,22,21,10),(32,43,26,14),(75,56,34,13),
             (96,51,33,17),(104,43,25,20),(128,40,24,19),(150,47,28,18)],-13)
    for s in (-1,1):
        sleeve(m,s,91+s*44,67,30,22,-9)
        for i in range(2):
            m.sweep([(89+s*31,28+14*i,5,10,15),(89+s*46,36+14*i,4,16,24),
                     (89+s*55,49+14*i,2,16,28),(89+s*59,57+14*i,1,16,29)],12)
        for i in range(3):
            m.sweep([(105,107+i*18,32-i*2,3),(99+s*24,95+i*19,25,4),
                     (96+s*39,103+i*15,12,3)],7)
    m.bezel(105,75,35,20,20,5,20)
    for a in angles(8):
        m.sweep([(105,75,40,1.7),(105+18*cos(a),75+18*sin(a),40,1.4)],6)


def cyclops(m):
    shell(m,[(12,28,21,10),(25,49,26,8),(57,53,32,8),
             (99,47,30,7),(131,48,30,6),(154,55,33,12)],17,gap=.21,n=26)
    sleeve(m,1,135,52,30,26,10)
    m.sweep([(32,75,13,6,3),(58,57,33,7,3),(91,44,35,6,3),
             (118,32,23,6,3),(129,21,7,6,3)],9)
    m.bezel(60,56,36,11,8,5,8,twist=-.48)
    m.bezel(104,67,30,17,13,6,shape=[(-19,0),(-8,-9),(6,-11),(20,0),(6,11),(-8,8)])
    m.ball((104,67,34),(6,9,5),10,6)
    for i in range(2):
        m.sweep([(36,97+25*i,14,4),(48,98+28*i,26,5),(56,98+29*i,30,4)],8)
        m.sweep([(85,111+29*i,33,5),(104,105+29*i,30,5),
                 (120,101+26*i,22,5),(136,97+24*i,12,4)],8)
        m.bezel(120,103+25*i,25,7,7,5,8,twist=-.3)


def scales(m, dragon):
    # Overlapping, arched kite scales. Taper the width and turn the outer ranks
    # back around the side seam. Smooth lining behind the separate scales.
    shift = 15 if dragon else 19
    shell(m,[(14,28,19,18),(33,38,21,14),(65,50,29,8),
             (116,38,21,12),(151,47,26,12)],shift,n=16)
    sleeve(m,1,134,69,26,25,9)
    count = 5 if dragon else 7
    rows = 5 if dragon else 7
    for j in range(rows):
        t = j/(rows-1)
        w = 46+6*cos(2*pi*(t-.21))
        for i in range(count):
            angle = (i-(count-1)*.5+(.21 if j%2 else -.14))*pi/count
            x = 90+.9*w*sin(angle)-shift*cos(angle)
            y = 40+t*105+7*cos(angle)
            z = 2+.63*w*cos(angle)
            def point(u,v,h):
                breadth = u*w*2.15/count
                return (x+breadth*cos(angle)+h*sin(angle),y+v*130/rows,
                        z+h*cos(angle)-breadth*sin(angle))
            m.loft([[point(u,v,h) for u,h in [(-r,k),(0,k+4),(r,k),(0,k-2)]]
                    for v,r,k in [(-.72,.38,-3),(-.10,1,3),(.28,.92,6),(.88,.07,9)]])
            if abs(angle) > 1.0:
                m.paint_last(44 if angle < 0 else 109,y,20,20)
    if not dragon:
        for i in range(5):
            m.sweep([(62,62+20*i,34,2),(72,62+20*i,40,3),(81,62+20*i,34,2)],6)
    else:
        for s in (-1,1):
            for i in range(4):
                m.sweep([(80+s*20,24+i*12,18,6),(82+s*36,33+i*13,25,10,5),
                         (88+s*52,46+i*14,15,1)],8)


def bones(m, royal=False):
    # Tie the two curves of each rib to the spine, leaving open gaps.
    def place(x,y,z):
        return (106+x*.64,65+y*.61,z*.7) if royal else (91+x,y,z)
    def bone(path,n=8):
        m.sweep([(*place(x,y,z),r*(.72 if royal else 1)) for x,y,z,r in path],n)
    ribs = 5 if royal else 6
    bone([(3,27,-25,7),(0,59,-33,6),(1,115,-26,5),(1,149,-29,6)])
    for i in range(ribs):
        y = 37+i*108/(ribs-1)
        w = 52-abs(i-2)*3
        for s in (-1,1):
            bone([(0,y,-28,4),(s*w*.84,y-8,-20,4),(s*w,y-11,4,4),
                  (s*w*.68,y+3,25,4),(-11+s*12,y+6,32,4),(-11,y+4,32,5)],6)
    bone([(-10,36,31,6),(-11,84,34,5),(-12,140,31,7),(-12,168,28,1)])
    for y in (46,83,145):
        m.bezel(*place(-11,y,36),9,10,5,8)
    if not royal:
        for s in (-1,1):
            bone([(s*33,56,27,6),(s*41,21,20,7),(s*38,14,-4,7),(s*34,32,-23,6)])
            m.bezel(*place(s*37,35,24),7,8,5,8)
        for y in (74,143):
            bone([(-54,y-9,-4,6),(-44,y,24,5),(-11,y+7,34,5),
                  (25,y+5,31,5),(52,y-5,11,5),(53,y-10,-9,5)])
        return
    # The collar and exposed neck vertebrae reach from the jaw to the manubrium.
    m.sweep([(94,53,0,9),(97,64,-2,11),(103,77,-1,14),(106,86,-4,11)],9)
    m.sweep([(75,73,4,5),(93,78,10,7),(106,80,7,5),(124,76,0,4)],7)
    m.ball((96,40,0),(22,23,21),13,7)
    m.sweep([(95,39,7,20,16),(91,49,10,17,14),(88,59,12,11,11)],10)
    m.sweep([(104,33,7,2),(112,24,6,4),(128,13,9,1)],6)
    for i in range(4):
        m.sweep([(75,73,4,9,5),(48+i*6,85+i*4,11,11,8),
                 (32+i*8,120,14,10,7),(15+i*13,156+i%2*9,8,2)],7)
    m.bezel(74,73,26,8,8,5,10)
    m.sweep([(63,122,22,1),(82,116,25,5),(138,98,25,6),(162,90,25,4)],7)
    m.sweep([(134,83,25,2),(138,98,25,4),(143,115,23,2)],7)


ARMOUR = {
    "plate-of-the-faithful": faithful,
    "breastplate-of-the-vow": vow,
    "breastplate-of-petrified-wood": wood,
    "breastplate-of-brimstone": brimstone,
    "titans-cuirass": titan,
    "tunic-of-the-cyclops-king": cyclops,
    "dragon-scale-armor": lambda m: scales(m,True),
    "scales-of-the-greater-basilisk": lambda m: scales(m,False),
    "rib-cage": bones,
    "undead-king-regalia": lambda m: bones(m,True),
}
