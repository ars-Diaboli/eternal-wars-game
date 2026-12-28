"""Neckwear and talismans. Raised mounts, hollow collars and suspended charms."""
from math import cos, sin, tau

import numpy as np

from artifact_solids import angles


def hoop(m, x, y, z, w, h, wire, n=14, k=5, lean=0):
    m.loft([[(x+(w+wire*cos(a))*cos(t), y+(h+wire*cos(a))*sin(t),
              z+wire*sin(a)+lean*cos(t)) for a in angles(k)] for t in angles(n)], True)


def bail(m, x, y, z, r):
    hoop(m, x, y, z, r*.75, r, r*.32, 11, lean=r*.48)


def badge(m):
    # Cracked coal seated below the lip of a thick, rolled brass cup.
    m.bezel(78,107,0,62,64,18,32)
    hoop(m,78,107,11,56,59,5,32,8)
    m.loft([[(78+50*r*cos(t),107+53*r*sin(t),z+2*sin(5*t+i*.4))
             for t in angles(24)] for i,(r,z) in enumerate([(1,10),(.97,18),(.8,23),(.5,28),(.17,30)])])
    bail(m,89,29,0,16)
    m.sweep([(85,27,3,7),(99,32,5,7),(110,23,1,7),(116,37,2,7)],9)
    m.ball((111,28,5),(9,10,9),9,6)
    for dx,dy in [(0,0),(-8,38)]:
        m.sweep([(111,28,4,6,3),(127,46,3,11,3),(150+dx,58+dy*.57,-2,9,3),
                 (162+dx,82+dy,1,1,1)],6)


def cage(m):
    # Free-standing ribs curve around the blue stone, leaving air between.
    m.ball((89,114,0),(31,29,32),10,7)
    for t in angles(8)+.22:
        m.sweep([(89+r*cos(t),y,r*sin(t),w)
                 for r,y,w in [(8,67,4),(29,78,2.7),(43,91,2.5),(48,113,3.8),
                               (41,136,2.7),(23,152,2.3),(4,160,4)]],6)
    m.lathe((89,49,0),(89,73,0),[(0,4),(.38,8),(.61,16),(.74,9),(1,18)],10)
    m.lathe((89,153,0),(89,172,0),[(0,9),(.45,11),(1,1)],8)
    bail(m,90,44,0,9)
    bail(m,97,26,0,14)
    suspension(m)


def suspension(m):
    m.sweep([(102,20,2,3),(111,24,-2,3),(119,41,-6,3),(124,57,-12,3),
             (138,76,-14,3),(135,91,-18,3),(125,96,-16,3)],6)


def collar(m):
    # Standing embroidered collar with turned velvet edges and two clasps.
    for d in (-1,1):
        rings = []
        for t in np.linspace(.11, tau*.5, 15):
            lower = 92+62*cos(t*.76)
            top = 56+23*cos(t)+15*np.exp(-t*t*10)
            rings.append([(93+d*(r+s)*sin(t),y,(r+s)*cos(t))
                          for r,s,y in [(60,-3,top),(60,2,top),(60,3,top+6),
                                        (61,1,top*.6+lower*.4),(77,3,lower-7),
                                        (77,4,lower),(77,-3,lower),(61,-4,(lower+top)*.5)]])
        m.loft(rings)
        for y in (102,128):
            m.bezel(90+d*19,y,68+(y-102)*.34,11,11,9,4)
        m.sweep([(93+d*7,90,60,4),(93+d*8,120,67,4),(93+d*9,151,77,4)],6)
    for y,z in [(102,71),(128,80)]:
        m.lathe((72,y,z),(109,y,z),[(0,5),(.27,5),(.39,3),(.69,3),(.77,5),(1,5)],7)


def hunter(m):
    # Bone token with the arrow point sunk inside the carved rim.
    m.bezel(54,101,0,45,51,13,22,.24)
    m.sweep([(59,77,13,1),(55,101,13,12,4),(51,122,12,16,5)],6)
    m.lathe((53,113,13),(48,147,10),[(0,4),(1,2)],6)
    m.sweep([(57,55,7,5),(68,32,3,5),(83,21,0,5),(95,20,-7,4),
             (78,19,-8,4),(60,30,-9,4),(53,61,-12,4)],7)
    for x,y in [(125,145),(166,164)]:
        path=[(106,34,4,3),(112,58,0,10),(x-9,y-45,-7,15),(x-4,y-15,-4,9),(x,y,1,1)]
        m.sweep([(*p,r,min(3,r)) for *p,r in path],7)
        m.sweep([(a,b,c+3,2) for a,b,c,_ in path],5)
    for i in range(3):
        hoop(m,100+4*i,24+6*i,0,9,5,3,8,4,4)


def war(m):
    # Open iron gorget, hinged on the left. The loose ring hangs in front.
    rings = []
    for t in np.linspace(-2.95,2.95,26):
        rings.append([(93+r*sin(t),64+r*.45*cos(t)+dy,r*.87*cos(t)-dy*.46)
                      for r,dy in [(52,-20),(61,-20),(64,-17),(64,17),(61,20),
                                   (52,20),(50,17),(50,-17)]])
    m.loft(rings)
    for d in (-1,1):
        for t in (.53,.97,1.46,2.0):
            m.sweep([(93+d*r*sin(t),64+r*.45*cos(t),r*.87*cos(t),w)
                     for r,w in [(61,10),(66,11),(82,1)]],7)
    m.lathe((31,39,-7),(31,80,-25),[(0,6),(.1,6),(.15,4),(.88,4),(.92,6),(1,6)],7)
    m.bezel(106,96,55,16,14,9,7)
    hoop(m,107,133,61,24,28,7,16,6)
    m.lathe((106,92,57),(106,119,68),[(0,8),(.75,9),(1,6)],7)

def marsh(m):
    m.ball((91,134,0),(35,38,27),14,8)
    for d in (-1,1):
        m.sweep([(91,17,1,6),(91+d*28,31,2,6),(91+d*48,54,1,6),
                 (91+d*41,79,0,6),(91+d*18,89,6,6),(91,90,8,6)],8)
        m.sweep([(91,88,7,5),(91+d*22,109,23,5),(91+d*34,134,8,5),
                 (91+d*30,152,1,5),(91+d*14,166,-4,4)],8)
        m.sweep([(91+d*21,107,21,4),(91,118,28,4),(91-d*30,141,12,4)],7)
        for x,y,dy in [(44,81,48),(60,66,34)]:
            m.sweep([(91+d*(x-10),y-13,-6,5),(91+d*x,y,0,10),
                     (91+d*(x+10),y+dy*.48,5,8),(91+d*(x+13),y+dy,11,1)],9)
            hoop(m,91+d*x,y,3,8,7,3,8,4,4)
    for x,y in [(91,18),(91,93),(60,136),(122,124)]:
        m.ball((x,y,7),(9,8,8),6,4)


def courage(m):
    # Twin lions frame a recessed arched reliquary.
    m.bezel(90,109,0,57,58,14,30)
    hoop(m,90,109,9,54,55,3,28,5)
    m.bezel(90,112,11,0,0,8,shape=[(24*cos(t),-30+20*sin(t)) for t in np.linspace(-3.14,0,14)]
            +[(24,32),(-24,32)])
    m.lathe((95,80,20),(87,134,22),[(0,5),(.24,8),(.46,5),(.60,7),(.85,6),(1,9)],9)
    for d in (-1,1):
        m.ball((90+d*34,91,16),(10,11,9),9,7)
        m.sweep([(90+d*x,y,16,r) for x,y,r in [(36,90,5),(39,108,8),(42,122,10),
                                                       (31,135,4),(36,140,4)]],8)
        m.sweep([(90+d*40,108,14,6),(90+d*32,106,20,4),(90+d*25,103,23,4)],7)
        m.sweep([(90+d*x,y,z,3) for x,y,z in [(0,26,0),(24,16,-7),(40,21,-4),
                  (46,34,2),(39,44,1),(24,35,5),(8,40,0)]],7)
    m.lathe((91,23,1),(91,56,1),[(0,10),(.1,12),(.6,8),(1,11)],10)
    m.bezel(90,153,15,10,9,5,10)


def swift(m):
    for x,y,w,h in [(90,45,52,34),(89,51,43,30)]:
        hoop(m,x,y,-4,w,h,2.1,14,4,9)
    m.bezel(76,127,0,34,31,11,16)
    bail(m,80,93,0,5)
    m.lathe((84,74,0),(81,91,0),[(0,7),(.5,5),(1,3)],8)
    for d in (-1,1):
        m.sweep([(60,169,6,2),(65+d*13,145,9,3),(79+d*23,124,11,3),
                 (82+d*18,105,6,2)],6)
        for i in range(3):
            x,y = 63+d*(9+i*5)+6*i,152-13*i
            m.sweep([(x,y,9,2),(x+6,y-11,13,6,3),(x+13,y-22,10,1)],4)
    m.sweep([(61,147,10,1),(68,132,14,5),(85,128,14,7),(91,116,14,4),(97,118,15,2)],8)


def freedom(m):
    # Asymmetric pebble with a three-toothed gilded inlay.
    m.loft([[(91+52*r*cos(t+.28),110+59*r*sin(t),z+sin(4*t)*1.5)
             for t in angles(24)] for z,r in [(-24,.25),(-20,.62),(-9,.94),(0,1),
                                                 (12,.92),(21,.74),(26,.43),(27,.17)]])
    m.sweep([(44,10,0,4),(42,24,1,4),(55,40,2,4),(82,48,1,4),(90,45,5,4),
             (118,27,0,4),(138,11,0,4)],9)
    for i in range(2):
        m.sweep([(80+i*6,47,-10,5),(82+i*6,42,3,5),(89+i*6,52,13,5),
                 (89+i*6,68,16,5),(90+i*6,70,-12,5)],8)
    m.sweep([(86,150,20,4),(94,127,26,6),(109,108,25,6),(132,96,19,4)],8)
    for x,y in [(92,134),(106,111),(122,102)]:
        m.sweep([(x,y,25,5),(x-7,y-11,26,5)],6)


def bliss(m):
    # Chain links in alternating planes.
    for i,t in enumerate(angles(14)):
        x,y = 90+70*cos(t),74+35*sin(t)
        u,v = np.array([-sin(t),.5*cos(t),0]),np.array([cos(t),sin(t),(-1)**i])
        u /= np.linalg.norm(u)
        m.loft([[np.array([x,y,0])+u*(17+3*cos(a))*cos(b)+v*(6+2*cos(a))*sin(b)
                 +np.cross(u,v)*2*sin(a) for a in angles(4)] for b in angles(6)],True)
    m.ball((87,134,12),(14,14,10),7,4)
    for i in range(8):
        t=tau*i/8
        m.sweep([(87+r*cos(t),134+r*sin(t),6,w) for r,w in [(10,6),(26,1)]],3)
    for d in (-1,1):
        for i in range(3):
            m.sweep([(87+d*13,131,3,4),(87+d*36,119+i*10,3,9,4),
                     (87+d*(65-i*7),95+i*17,-2,1)],4)


def swamp(m):
    m.ball((92,106,0),(46,40,34),18,10)
    for i in range(3):
        m.loft([[(92+(51+r)*cos(t),106+(48+r)*sin(t),6+8*sin(5*t+i*2.1)+5*sin(a))
                 for a in angles(6) for r in [7*cos(5*t+i*2.1)+6*cos(a)]]
                for t in angles(32)], True)
    for x,y in [(64,139),(98,151),(129,136)]:
        m.sweep([(x,y,12,8),(x-2,y+11,16,5),(x-7,y+20,19,1)],8)
    m.sweep([(53,10,-3,6),(72,28,0,6),(92,37,4,6),(117,30,1,6),(133,10,-2,6)],8)
    for i in range(3):
        bail(m,88+5*i,44,i*2,10)


def hearth(m):
    # Pierced coin beside a fluted cockle shell.
    m.loft([[(64+r*cos(t),129+r*sin(t),z) for r,z in
             [(11,-4),(37,-4),(40,0),(38,5),(34,6),(31,3),(15,3),(11,5)]]
            for t in angles(26)],True)
    m.sweep([(78,104,4,4),(80,70,6,4),(96,35,3,4),(122,15,0,4),
             (143,18,-6,4),(150,41,-7,4),(135,62,-5,4),(109,79,1,4),(81,86,5,4)],9)
    for x,y in [(79,80),(109,92)]:
        bail(m,x,y,0,13)
        bail(m,x-3,y+13,3,10)
    m.bezel(129,131,0,28,24,10,22)
    for t in np.linspace(-.58,1.45,10):
        m.sweep([(114+r*sin(t),104+r*cos(t),z,s) for r,z,s in
                 [(0,2,2),(23,11,4),(45,8,6),(52,0,3)]],7)


def drop(m,x,y,z,scale,n=12):
    m.sweep([(x,y+t*scale,z,r*scale) for t,r in
             [(0,3),(28,15),(60,31),(82,36),(101,30),(114,17),(117,5)]],n)


def mana(m):
    drop(m,79,54,0,1)
    m.lathe((80,45,0),(80,67,0),[(0,4),(.4,10),(.65,8),(1,15)],10)
    for t in angles(6):
        m.sweep([(79+r*cos(t),y,r*sin(t),w) for y,r,w in
                 [(61,6,5),(69,13,4),(86,17,1)]],7)
    bail(m,80,45,0,8)
    bail(m,85,25,0,13)
    suspension(m)
    m.sweep([(87,23,0,3),(103,20,2,3)],6)


def deep(m):
    # Scalloped open web around a faceted tear.
    drop(m,92,79,7,.45,14)
    m.sweep([(55,11,-4,3),(69,24,-2,3),(92,31,3,3),(111,25,-1,3),(130,10,-4,3)],6)
    bail(m,92,39,0,10)
    for t in angles(10):
        x,y = 93+66*sin(t),105+61*cos(t)
        m.sweep([(93,105,1,3),(x,y,-6,1)],4)
    # Continuous scallops keep the joins intact at distance.
    for r in (.57, .81, 1):
        rings = []
        for i,t in enumerate(angles(20)):
            scale = r if i%2 == 0 else .83*r
            rings.append([(93+(66*scale+2.95*cos(a))*sin(t),
                           105+(61*scale+2.95*cos(a))*cos(t),
                           1-7*r+2.95*sin(a)) for a in angles(4)])
        m.loft(rings, True)


JEWELS = {
    "badge-of-courage": badge, "charm-of-mana": cage, "collar-of-conjuring": collar,
    "hunters-mark": hunter, "pendant-of-courage": courage, "necklace-of-swiftness": swift,
    "pendant-of-free-will": freedom, "collar-of-war": war, "celestial-necklace-of-bliss": bliss,
    "eye-of-the-swamp": swamp, "hearth-charm": hearth, "marsh-talisman": marsh,
    "talisman-of-mana": mana, "amulet-of-the-deep": deep,
}
