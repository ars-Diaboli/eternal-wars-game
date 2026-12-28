"""Travelling supplies. Coordinates follow each 182-unit inventory painting."""
from math import cos, sin

from artifact_solids import angles


def vessel(m, x, profile, n, z=0):
    """Turn a profile, including the inner wall of an open mouth."""
    m.loft([[(x+r*cos(a), y, z+r*sin(a)) for a in angles(n)] for y,r in profile])


def coin(m, x, y, z, r, n=11):
    # The entire pile tips forward so the die remains visible on the upper face.
    m.loft([[(x+t*cos(a), y+.74*t*sin(a)-h, z+.67*t*sin(a)+h) for a in angles(n)]
            for h,t in [(-2,.94*r), (0,r), (1.7,.93*r)]])


def gathered(m, x, y, scale, n, folds):
    # The pouch lies on its side. Bunch the soft mouth inwards around the cord,
    # then turn the lip back inside the bag to give it a real hollow.
    rings = []
    for dx,dy,z,w,h,pleat in [(53,-60,-58,17,14,1), (47,-56,-48,42,38,3),
                              (40,-46,-22,58,50,5), (29,-30,-7,57,51,5),
                              (19,-21,8,51,46,5), (13,-15,17,44,40,2),
                              (7,-8,28,51,44,6), (0,0,39,49,42,5),
                              (-1,1,42,45,38,5), (7,-8,24,43,35,3),
                              (17,-19,4,36,32,1)]:
        row = []
        for a in angles(n):
            dr = pleat*(sin(folds*a+z*.014)+.45*sin(3*a))
            row.append((x+scale*(dx+(w+dr)*cos(a)),
                        y+scale*(dy+(h+dr)*sin(a)), z+dr*.65))
        rings.append(row)
    m.loft(rings)
    m.loft([[(x+scale*(13+(46+3*cos(t))*cos(a)), y+scale*(-15+(42+3*cos(t))*sin(a)),
              17+3*sin(t)) for t in angles(5)] for a in angles(15)], True)


def gold(m):
    gathered(m,60,114,1,32,7)
    for x,y,z in [(60,97,11),(72,108,19),(45,108,18),(43,121,35),(86,124,39),
                  (26,147,51),(37,139,56),(81,148,55),(82,144,61),(57,153,66),(57,128,63)]:
        coin(m,x,y,z,14,14)
    for delta in (-3,3):
        m.sweep([(105+delta,74,26,2.4),(119+delta,86,32,2.8),
                 (127+delta,109,40,2.5),(137+delta,136,47,2.4),
                 (133+delta,148,54,2.3),(126,155,56,2.5)],6)
    m.ball((124,155,56),(7,6,6),8,5)
    m.sweep([(122,156,56,4),(113,164,58,6)],7)


def ore(m):
    gathered(m,71,107,.77,24,5)
    for sign in (-1,1):
        m.sweep([(74+sign*31,86,16,2.7),(76+sign*51,91,28,2.7),
                 (76+sign*57,112,38,2.5),(74+sign*54,123+sign*13,45,5),
                 (72+sign*53,127+sign*13,46,3)],6)
    for x,y,z,r in [(79,100,26,19),(56,114,37,14),(74,120,49,16),
                    (38,134,51,17),(66,146,52,10)]:
        m.loft([[(x+u+r*s*cos(a+phase), y-u+.83*r*s*sin(a+phase), z+r*h)
                 for a in angles(6)]
                for u,s,h,phase in [(6,.71,-.68,0), (0,1.1,0,.24), (-5,.68,.77,.13)]])


def sack(m):
    gathered(m,61,103,.92,20,6)
    for x,y,z in [(54,95,14),(40,107,24),(31,119,38),(46,118,46),(57,128,56),
                  (69,143,54),(81,152,55),(101,158,56)]:
        coin(m,x,y,z,10,8)
    m.sweep([(42,123,49,2),(58,105,47,14,8),(80,91,38,16,11),(91,89,29,6)],8)
    for x,y,r in [(26,137,10),(49,137,6),(98,108,6),(124,147,5)]:
        m.ball((x,y,54),(r,r*.87,r),6,4)
    # Serrated crown rests on the spilled coins.
    m.loft([[(107+r*cos(a), y+6*cos(a)+6*sin(a)-teeth*(i%2), 58+r*sin(a))
             for i,a in enumerate(angles(16))]
            for y,r,teeth in [(146,23,0),(139,24,0),(124,23,10),
                              (124,20,10),(146,20,0)]],True)


def purse(m):
    # Two padded halves, stitched over sprung brass jaws.
    for z,dx,dy in [(-25,22,-19),(23,0,4)]:
        m.loft([[(75+dx+w*cos(a), 103+dy+h*sin(a)+11*cos(a), z+depth)
                 for a in angles(24)]
                for depth,w,h in [(-23,46,36),(-16,55,43),(1,60,45 if z>0 else 52),
                                  (14,58,43),(28,50,36),(32,34,26)]])
        m.sweep([(18+dx,96+dy,z,3),(29+dx,56+dy,z,4),(45+dx,48+dy,z,4),
                 (77+dx,51+dy,z,4),(114+dx,62+dy,z,4),(132+dx,77+dy,z,4),
                 (134+dx,109+dy,z,3)],9)
        m.ball((91+dx*.6,18,0),(7,7,7),10,6)
        m.sweep([(91+dx*.6,18,0,3),(77+dx,51+dy,z,3)],7)
    for x,y,z in [(85,53,-5),(112,65,1),(125,133,33),(145,143,29),(112,158,41)]:
        coin(m,x,y,z,16,14)
    m.bezel(59,99,53,11,11,6,16)
    for a in angles(10):
        m.sweep([(59+11*cos(a),99+11*sin(a),54,2.4),
                 (59+21*cos(a+.13),99+21*sin(a+.13),54,2),
                 (59+30*cos(a),99+30*sin(a),52,.6)],6)


def leather(m, pos, w, h, d, slant):
    x,y,z = pos
    # Squared leather sections with rolled edges.
    contour = [(-.89,-1),(.89,-1),(1,-.8),(1,.8),(.89,1),(-.89,1),(-1,.8),(-1,-.8)]
    m.loft([[(x+u*w*s,y+v*h*s+slant*u,z+d*t) for u,v in contour]
            for t,s in [(-1,.93),(-.86,1),(.77,1),(1,.91)]])


def buckle(m, x, y, z, dx, dy):
    m.sweep([(x+dx*t,y+dy*t,z+bow,8,3) for t,bow in
             [(-.5,-4),(-.2,0),(.1,2),(.42,0),(.5,-3)]],8)
    m.loft([[(x+11*cos(a)+2*cos(t)*cos(a), y+10*sin(a)+2*cos(t)*sin(a),z+3+2*sin(t))
             for t in angles(6)] for a in angles(14)],True)
    m.sweep([(x,y-8,z+4,2),(x,y+3,z+6,1.7)],6)


def satchel(m):
    leather(m,(89,92,-21),67,46,14,-9)
    leather(m,(91,42,-40),65,25,11,-11)
    for x,y in [(62,63),(97,58),(130,53)]:
        vessel(m,x,[(y,9),(y+5,9),(y+6,12),(y+10,12),(y+11,9),
                    (y+15,9),(y+20,15),(y+23,16),(y+62,16),(y+64,13)],16,7)
    for x in (21,153):
        leather(m,(x,112,7),10,35,23,2)
        m.bezel(x,99,31,7,9,5,10)
    leather(m,(89,126,37),65,29,10,-10)
    buckle(m,112,132,49,6,63)
    m.sweep([(78,12,-47,10,4),(92,20,-30,10,4),(101,38,-27,9,4)],8)
    m.ball((102,32,-21),(4,4,3),9,5)


def lumber(m):
    leather(m,(79,109,-16),65,42,29,7)
    for x,y,z,r in [(120,84,21,16),(95,103,23,11),(135,62,7,9)]:
        m.sweep([(x-55,y-24,z-28,r),(x-28,y-15,z-16,r*.95),
                 (x-4,y-2,z-2,r),(x,y,z,r*.95)],16)
        m.loft([[(x+u*cos(a), y+v*sin(a), z+k) for a in angles(14)]
                for u,v,k in [(r*.55,r*.8,-5),(r*.74,r,1),(r*.7,r*.94,4)]])
    for end in [(165,56,14),(162,83,13),(158,39,16)]:
        m.sweep([(122,86,18,5),(143,66,15,4),(*end,1.6)],7)
    leather(m,(86,125,32),58,32,13,-4)
    # The lid bends away from the back then over the top of the bundle.
    m.loft([[(x+w*cos(a), y+12*cos(a)+h*sin(a), z+d*sin(a)) for a in angles(20)]
            for x,y,z,w,h,d in [(106,31,-31,39,1,6),(102,24,-23,45,5,4),
                                (87,28,-3,47,6,0),(66,41,23,41,4,-4),
                                (54,57,39,37,3,-5),(47,75,47,32,1,-5)]])
    buckle(m,42,111,47,-21,95)
    m.sweep([(71,41,26,1),(87,34,28,8,2),(104,27,24,9,3),(121,23,18,1)],10)
    m.ball((61,71,48),(5,5,4),10,6)


def blood(m):
    vessel(m,75,[(44,20),(46,27),(51,28),(55,23),(59,19),(71,19),(77,24),
                 (85,31),(94,34),(136,37),(149,35),(158,29),(165,17)],28)
    vessel(m,76,[(12,18),(15,24),(22,26),(35,25),(41,21),(43,18)],24)
    # Wax drips, knotted tag, climbing root inside the vial.
    for x,y,z in [(60,57,20),(85,64,23),(99,46,9)]:
        m.sweep([(x,29,z,6),(x+3,41,z+1,5),(x,y,z,2)],9)
    vessel(m,75,[(65,19),(67,23),(71,23),(74,19)],16)
    m.sweep([(89,68,9,4),(109,71,16,5),(119,88,24,3)],7)
    m.sweep([(107,79,16,2),(126,89,21,14,4),(135,105,24,17,5),
             (140,122,22,10,3),(145,137,19,1)],10)
    m.sweep([(60,155,28,2),(70,133,36,3),(82,123,37,2),
             (91,102,32,2),(89,73,16,1)],7)


def elixir(m):
    vessel(m,85,[(43,15),(49,16),(52,11),(56,12),(58,18),(66,19),(72,16),
                 (78,19),(94,28),(101,27),(146,18),(164,10),(172,2)],16)
    m.sweep([(86,48,1,7),(82,34,4,16,8),(84,24,6,14,7),(87,10,5,1)],10)
    m.bezel(85,65,16,8,7,6,14)
    # Two coils wrap around the facets, thin at both tips.
    m.sweep([(85+(r+1)*cos(t),y,(r+1)*sin(t),wire) for y,t,r,wire in [
        (46,-.1,14,1),(57,.3,18,2),(72,1.7,17,3),(83,2.88,22,3),
        (91,4,26,2),(96,5.5,28,2),(99,6.3,28,3),(106,7.15,27,3),
        (120,8.2,24,4),(133,9.24,21,3),(147,9.58,18,1)]],10)
    for x,y,s in [(101,58,1),(68,78,-1),(69,142,-1)]:
        m.sweep([(x,y,5,1),(x+6*s,y-7,7,5,2),(x+14*s,y-8,8,.6)],6)


def mercury(m):
    m.sweep([(20,22,-23,10),(26,26,-20,22),(35,34,-15,28),(42,41,-11,28),
             (46,44,-7,31),(56,51,-4,31),(91,76,10,31),(105,84,14,24),
             (110,88,16,29),(118,93,22,29),(122,96,26,24),(126,99,29,25),
             (130,102,32,23),(131,103,33,19),(122,97,26,19),(116,92,21,16)],20)
    m.sweep([(119,106,32,10),(132,110,41,11,8),(141,119,51,7),
             (144,137,56,4),(144,153,59,5),(144,159,61,12)],12)
    m.ball((145,163,61),(23,5,17),16,6)
    m.ball((130,162,69),(9,3,7),8,5)


def grail(m):
    # A deep chalice with chased lip, flared foot and three gem settings.
    vessel(m,91,[(58,4),(56,21),(47,35),(31,46),(16,49),(14,54),(18,55),
                 (25,53),(48,50),(68,43),(83,34),(93,23),(98,14),(101,14),
                 (103,17),(106,17),(109,11),(119,10),(130,14),(137,23),
                 (144,33),(156,41),(161,41),(165,36)],28)
    for x,y,z,r in [(91,68,43,17),(54,66,26,9),(128,66,26,9),
                    (69,149,25,5),(111,149,25,5)]:
        m.bezel(x,y,z,r,r*1.14,8,8)
        m.bezel(x,y,z+6,.78*r,r,6,6)
    for side in (-1,1):
        m.sweep([(91,94,21,1),(91+17*side,72,41,3),
                 (91+18*side,53,48,3),(91+34*side,43,40,1.4)],8)


def horn(m):
    m.sweep([(56,17,-32,2),(42,20,-30,10),(30,33,-28,15),(27,50,-23,18),
             (34,68,-19,22),(51,84,-10,28),(73,96,-1,35),(89,101,9,39),
             (105,104,21,42),(112,106,28,41),(115,107,31,37),(103,103,19,36),
             (88,98,8,31)],18)
    for x,y,z,r in [(39,22,-29,13),(37,70,-18,25),(66,92,-4,36)]:
        m.sweep([(x-4,y-2,z-2,r-2),(x,y,z,r+1),(x+4,y+2,z+2,r-1)],12)
    m.sweep([(98,103,27,10),(114,115,41,8),(127,142,53,5),(149,154,56,11)],7)
    m.ball((146,155,58),(22,6,14),9,4)
    m.sweep([(87,150,52,4),(107,144,50,10),(126,152,52,7)],7)
    for x,y,z,r in [(117,105,34,13),(133,110,46,10),(108,138,54,12),
                    (95,147,55,8),(85,149,56,6),(126,149,55,7),(147,147,50,5)]:
        m.sweep([(x-7,y+6,z-3,1),(x,y,z,r),(x+6,y-8,z+5,1.2)],5)


SUPPLY = {
    "endless-pouch-of-ore": ore, "endless-purse-of-gold": purse,
    "endless-bag-of-gold": gold, "endless-pouch-of-lumber": lumber,
    "endless-sack-of-gold": sack, "alchemists-satchel": satchel,
    "vial-of-lifeblood": blood, "everpouring-vial-of-mercury": mercury,
    "elixir-of-life": elixir, "cornucopia": horn, "grail": grail,
}
