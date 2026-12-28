"""Light, optics, books and instruments on the adventure map."""
from math import cos, sin, tau

import numpy as np

from artifact_solids import angles


def turned(m, x, profile, n, slope=.22):
    # The paintings show a little of the top of each vessel. Offset the
    # centreline as the profile rises so the circles stay perpendicular.
    middle = (profile[0][0]+profile[-1][0])/2
    m.loft([[(x+r*cos(a), y+slope*r*sin(a), r*sin(a)-(y-middle)*slope)
             for a in angles(n)] for y,r in profile])


def lamp(m):
    turned(m, 89, [(48,6),(52,15),(62,25),(65,29),(68,24),(78,22),
                   (80,21),(96,28),(113,30),(125,26),(133,20),(140,20),
                   (147,29),(159,29),(161,32),(165,31)], 20, .09)
    # Front and far wire guards, a bent hanger and eye.
    for side in (-1,1):
        for z in (-1,1):
            m.sweep([(89+side*x,y,z*d,r) for x,y,d,r in
                     [(21,72,8,3),(30,99,15,2),(34,127,11,2),(31,140,8,2),(24,144,6,3)]],6)
    m.loft([[(89+(8+2*cos(b))*cos(a),41+(9+2*cos(b))*sin(a),5+2*sin(b))
             for b in angles(6)] for a in angles(12)],closed=True)
    m.sweep([(88,37,5,2),(90,30,4,3),(85,21,3,2),(89,14,2,2),(98,11,2,2),
             (108,15,1,2),(116,34,0,1.8),(124,43,0,.7)],7)
    m.lathe((112,142,-3),(124,142,8),[(0,3),(.55,3),(.6,7),(.92,7),(1,5)],10)


def candle(m):
    turned(m, 91, [(160,21),(156,22),(150,14),(146,11),(140,11),
                   (137,19),(129,31),(122,42),(118,40),(122,35),
                   (125,17),(115,18),(112,20),(110,18)],14,.26)
    for a in angles(14):
        m.sweep([(91+cos(a)*r,120+sin(a)*r*.35,sin(a)*r,w,d)
                 for r,w,d in [(36,5,4),(43,5,3),(59,.6,.7)]],4)
    m.loft([[(91+r*cos(a),y+k*sin(5*a)+.15*r*sin(a),r*sin(a))
             for a in angles(16)] for y,r,k in [(114,19,1),(102,22,2),
             (69,21,1),(42,23,4),(38,21,4),(43,18,3),(45,14,1)]])
    for x,z,y in [(-20,10,109),(-11,18,93),(-4,20,78),(13,16,101),(19,-7,63)]:
        m.sweep([(91+x,42,z,4),(91+x,55,z,3),(91+x,y-7,z,1.8),
                 (90+x,y-3,z,3),(90+x,y,z,1)],5)
    m.sweep([(92,48,9,1.8),(92,37,8,2),(92,32,7,4.5),(92,24,1,3.8),(92,11,0,.6)],7)


def spyglass(m):
    # Nested barrels, stepped brass ferrules, flared eye cup and inset glass.
    profile = [(4,14),(0,21),(2,25),(11,24),(12,22),(65,18),(70,15),
               (102,12),(108,10),(126,9),(131,8),(148,7),(149,10),(156,8)]
    m.loft([[(31+t*.845+r*(.530*cos(a)+.328*sin(a)),
              138-t*.715+r*(.625*cos(a)-.278*sin(a)),
              34-t*.525+r*.903*sin(a)) for a in angles(16)] for t,r in profile])


def drum(m):
    turned(m,88,[(136,60),(139,66),(134,68),(125,67),(80,70),(47,70),
                 (41,73),(34,72),(32,66),(33,61)],30,.405)
    # Zigzag tension ropes, cinch around the belly and bundled beaters.
    def point(a,y,r,w):
        return (88+r*cos(a),y+.405*r*sin(a),r*sin(a)-(y-85)*.405,w)
    for a in angles(12):
        m.sweep([point(a-.262,52,71,2.4),point(a,104,75,3.5),point(a+.262,52,71,2.4)],8)
        m.ball(point(a,104,75,0)[:3],(5,6,5),6,4)
    m.loft([[point(a,104+2.7*sin(b),74+3*cos(b),0)[:3] for b in angles(7)]
            for a in angles(24)], closed=True)
    for x,y in [(115,155),(128,151)]:
        m.sweep([(x+dx,y+dy,z,r) for dx,dy,z,r in
                 [(0,0,61,3),(1,-3,62,5),(21,-73,67,4),(27,-86,69,7),
                  (31,-92,71,8),(32,-98,72,6),(33,-100,72,2)]],10)
    m.sweep([(126,105,44,4),(132,110,66,4),(149,108,71,4),(158,105,37,4)],7)


def speculum(m):
    # Frame, nested optical circles and pivot pins for the hinged handle.
    m.loft([[(66+r*cos(a),111+.84*r*sin(a)-z*.49,z+.49*r*sin(a))
             for a in angles(27)] for r,z in
            [(34,-16),(50,-15),(55,-10),(55,0),(53,7),(43,7),(41,3),
             (31,3),(30,6),(27,6),(26,4),(16,4),(15,8),(9,10)]])
    m.sweep([(98,83,-8,12,12),(113,68,0,13,9),(121,60,8,7,5),
             (146,32,7,11,6),(155,25,6,14,7),(162,19,6,11,6),(167,14,6,4,4)],12)
    for x,y,z in [(106,77,2),(31,145,22)]:
        m.lathe((x-8,y-7,z),(x+8,y+7,z),[(0,5),(.1,7),(.8,7),(1,5)],10)
        m.bezel(x,y,z+6,5,5,5,n=9)


def hourglass(m):
    for d in (-1,1):
        turned(m,90,[(90+d*y,r) for y,r in [(52,37),(56,43),(60,44),(64,40),(65,31)]],14,.18)
        turned(m,90,[(90+d*y,r) for y,r in [(0,3),(6,5),(12,13),(23,21),
                     (32,23),(42,21),(50,16),(55,15)]],12,.11)
        m.bezel(90,90+d*56,41,7,13,6,n=6)
        for side in (-1,1):
            x=90+side*31
            m.lathe((x,90+d*54,0),(x,90+d*38,0),
                    [(0,8),(.35,9),(1,4)],6)
    for x in (59,121):
        m.sweep([(x+1.3*cos(t),49+t*5.2,1.3*sin(t),5)
                 for t in np.linspace(0,5*tau/2,9)],6)
    m.ball((90,21,6),(6,7,6),7,4)


def mirror(m):
    m.loft([[(105+r*cos(a),65+.95*r*sin(a),z) for a in angles(16)]
            for r,z in [(42,-6),(50,-3),(50,5),(39,7),(25,9)]])
    # Heavy briar rim and forged handle with an open lanyard eye.
    m.sweep([(68,99,1,7),(58,109,3,10),(46,121,1,5),(32,139,0,9),(28,145,0,7)],6)
    for a in angles(7):
        m.sweep([(105+r*cos(a+k),65+r*sin(a+k),z,w)
                 for r,k,z,w in [(47,0,1,6),(55,.11,4,4),(58,.28,5,.5)]],4)
    m.loft([[(30+(9+3*cos(b))*cos(a),155+(8+3*cos(b))*sin(a),3*sin(b))
             for b in angles(4)] for a in angles(9)],closed=True)


def binding(m, origin, across, down, spread):
    # Work in page coordinates. Each folio has a curved fore-edge,
    # rounded gutter and enclosed cross section at the head and tail.
    a,b,c = (np.array(p,float) for p in (origin,across,down))
    normal = np.cross(b,c)
    normal /= np.linalg.norm(normal)

    def at(u,v,z):
        return a+b*u+c*v+normal*z

    def slab(u,v,w,h,z,t,bend,n=9):
        def edge(i,j,top):
            crown = bend*sin(i*np.pi)
            return at(u+w*i,v+h*j,z+top*t+crown)
        path=np.linspace(0,1,6 if spread else n)
        m.loft([[edge(i,j,1) for i in path]+[edge(i,j,0) for i in path[::-1]]
                for j in ([0,.5,1] if spread else [0,.03,.35,.72,.95,1])],sheet=True)

    for side in range(2 if spread else 1):
        u=side*.5
        w=.5 if spread else 1
        slab(u,0,w,1,-21,4,0)
        if spread:
            for i in range(3):
                slab(u+.012,.018,w-.024,.965,-17+i*4,4,6+3*i)
        else:
            slab(.018,.021,.948,.96,-17,14,0)
            slab(0,0,1,1,-3,4,0)
        if not spread or side:
            for j in (0,1):
                corner=[(1,0),(.72,0),(.79,.07),(.93,.11),(1,.22)]
                m.loft([[at(u+w*i,abs(j-k),z) for i,k in corner]
                        for z in (-5,3,6)])
                m.ball(at(u+w*.935,abs(j-.042),6),(2.6,2.6,2),8,5)

    x=.5 if spread else .055
    m.sweep([(*at(x,v,-10),w,11) for v,w in [(0,6),(.025,9),(.98,9),(1,6)]],13)
    for v in ((.04,.96) if spread else (.04,.28,.53,.78,.96)):
        m.lathe(at(x,v-.024,-10),at(x,v+.024,-10),[(0,10),(.25,12),(.75,12),(1,10)],10)
    return at


def ledger(m):
    at=binding(m,(66,8,2),(96,18,-7),(-42,122,22),False)
    m.sweep([(*at(u,.47,z),w,t) for u,z,w,t in
             [(.54,4,11,3),(.95,4,12,3),(1.01,2,12,4),
              (1.05,-10,12,3),(1,-22,12,4),(.85,-23,10,3)]],10)
    m.bezel(107,77,13,19,19,8,shape=[(18*cos(a)*(1+.18*cos(4*a)),
                                      18*sin(a)*(1+.18*cos(4*a))) for a in angles(24)])
    m.bezel(111,68,20,7,7,6,n=8)
    m.bezel(106,81,20,3.8,5.5,2,n=10)
    for side in (-1,1):
        m.sweep([(*at(.93,v,3),r) for v,r in
                 [(.47+.1*side,2),(.47+.075*side,2.4),(.47+.04*side,1)]],7)


def codex(m):
    at=binding(m,(15,49,0),(131,-25,0),(23,80,20),True)
    # Bronze corner guards on the left cover.
    for j in (0,1):
        m.loft([[at(i,abs(j-k),z) for i,k in [(0,0),(.13,0),(.05,.085),(0,.2)]]
                for z in (-6,2,5)])
        m.ball(at(.034,abs(j-.06),5),(2.7,2.7,2),8,5)


def well(m):
    turned(m,83,[(153,58),(145,60),(135,60),(132,56),(114,56),(111,62),
                 (101,63),(99,60),(99,47),(105,46),(106,40)],28,.31)
    for a in angles(8):
        x,z=83+54*cos(a),54*sin(a)
        m.sweep([(x,y+z*.31,z,r) for y,r in [(102,6),(108,5),(132,3),(139,6)]],7)
    for side in (-1,1):
        x=83+side*54
        m.sweep([(x+side*dx,y,0,r,r) for dx,y,r in
                 [(0,102,9),(0,92,9),(0,88,6),(0,71,5),(-4,49,4),(-4,31,7)]],9)
        m.lathe((83+side*32,29,0),(83+side*55,29,0),
                [(0,4),(.1,6),(.2,4),(.6,4),(.7,9),(.94,9),(1,6)],10)
        m.sweep([(83+side*33,y,5,r) for y,r in
                 [(30,2),(54,1.3),(62,6),(70,10),(77,8),(80,3)]],10)
    m.sweep([(x,29,0,r) for x,r in [(24,2),(32,3),(76,3),(78,11),(88,11),
                                      (90,3),(137,3),(140,6)]],11)
    m.sweep([(139,29,1,4),(136,15,2,4),(142,14,2,3),(160,14,2,5)],8)
    m.ball((83,65,6),(21,21,21),16,10)
    m.sweep([(83,29,0,3),(83,45,5,3)],8)
    for sign in (-1,1):
        m.sweep([(83+sign*x,y,8,r) for x,y,r in
                 [(21,99,3),(15,88,3),(17,78,2),(22,74,1)]],7)


CURIOS = {
    "miners-lamp": lamp, "candle-of-the-pious": candle, "spyglass": spyglass,
    "war-drum": drum, "ledger-of-debts": ledger, "speculum": speculum,
    "gilded-hourglass": hourglass, "mirror-of-the-lightless": mirror,
    "unwritten-codex": codex, "wizards-well": well,
}
