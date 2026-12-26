"""Generate the 16 one-tile pickups. Python 3.11+, NumPy, glTF Y up, +Z front.

Run python tools/pickup-models.py .shots/pickups/objects. The models share the
quarry textures from mine-models.py. Each item is one mesh, grouped by finish.
"""
import argparse
import json
import runpy
import struct
from math import cos, sin, tau, pi
from pathlib import Path

import numpy as np

lib = runpy.run_path(str(Path(__file__).with_name("mine-models.py")))
strip, rod, beam, stone, wheel, faces, rng, rand, color = (
    lib[k] for k in "strip rod beam stone wheel faces rng rand color".split())
oak, bark, honey, dark = "ae7043", "593325", "edb970", "291b1c"
gold, bronze, silver, iron = "ffca51", "c18239", "dbe6f8", "596273"
navy, blue, ruby, bone = "193563", "165cdc", "b70e31", "e7d2a3"
flame = "ff7710"
sides = (-1, 1)


def rotate(start, angle, axis=1, pivot=(0, 0, 0)):
    a, b = (axis+1) % 3, (axis+2) % 3
    rot = np.eye(3)
    rot[a, a] = rot[b, b] = cos(angle)
    rot[a, b], rot[b, a] = -sin(angle), sin(angle)
    for i in range(start, len(faces)):
        pts, c, mat = faces[i]
        faces[i] = ((np.asarray(pts)-pivot) @ rot.T + pivot, c, mat)


def box(x, y, z, w, h, d, c):
    beam((x-w/2, y, z), (x+w/2, y, z), h, c, d/h)


def curve(pts, r, c, n=5):
    for a, b in zip(pts, pts[1:]):
        rod(a, b, r, c, n)


def loop(x, y, z, r, thick, c, vertical=False, count=20):
    def pt(t):
        return (x+r*cos(t), y+r*sin(t), z) if vertical else (x+r*cos(t), y, z+r*sin(t))
    curve([pt(i*tau/count) for i in range(count+1)], thick, c)


def ball(x, y, z, r, c, aspect=1, n=12, h=1):
    strip((x, y-r*h, z), (x, y+r*h, z), c,
          [((1-cos(t))/2, r*sin(t)) for t in np.linspace(.08, pi-.08, 9)], n, aspect=aspect)


def spike(a, b, r, c, n=6):
    strip(a, b, c, [(0, r*.8), (.62, r), (.8, r*.72), (1, .001)], n, rand(0, 1))


def star(x, y, z, r, c):
    for i in range(8):
        t = i*pi/4
        size = r if i % 2 == 0 else .6*r
        spike((x, y, z), (x+size*cos(t), y+size*sin(t), z), .14*r, c, 4)


def lumber():
    for row in range(3):
        for i in range(3-row):
            x, y = (i-1+row*.5)*.216, .108+.187*row
            z = rand(.35, .39)
            strip((x,y,-z), (x,y,z), bark, [(0,.106),(.5,.11),(1,.106)], 14, rough=.035)
            for s in sides:
                for j, c in enumerate([honey, oak, honey, oak, honey, bark]):
                    a = z + j*.001
                    rod((x,y,s*a), (x,y,s*(a+.001)), [.093,.071,.066,.042,.038,.009][j], c, 14)
            for k in range(23):
                t = k*tau/23
                px, py = x+.105*cos(t), y+.105*sin(t)
                rod((px,py,-z+.02), (px+.006,py,rand(.13,z)), rand(.003,.009), rng.choice(["64422a",dark,"47342b"]), 4)


def ore():
    for j in range(3):
        for i in range([7,4,1][j]):
            t = i*tau/[7,4,1][j]+j
            r = [.23,.13,0][j]
            x,y,z = r*cos(t), .119*j, r*sin(t)
            c = rng.choice(["50494a","493f41","566178","645757"])
            stone(x,y,z,rand(.12,.17),rand(.18,.28),c,n=5)
            for k in range(2):
                a = rand(0,tau)
                stone(x+.06*cos(a), y+.028, z+.06*sin(a), .097,.22,rng.choice(["959ead",iron,"834930"]),n=4)
    for i in range(12):
        t = rand(0,tau)
        stone(.347*cos(t),0,.347*sin(t),rand(.019,.046),.045,iron,n=5)


def sulfur():
    # Broad, stepped sulphur faces with chipped corners, on a dark ochre matrix.
    # A broken wedge at the crest and two lower shoulders survive map zoom.
    def chunk(x, z, width, height, lean, turn, tint):
        start = len(faces)
        outline = [(-.98,-.38),(-.48,-.85),(.54,-.74),(.94,-.32),
                   (.83,.53),(.31,.82),(-.63,.69)]
        rings = []
        for y, radius in [(0,.79),(.34,1),(.81,.87),(1,.57)]:
            ring = []
            for u, v in outline:
                k = radius * width * rand(.92,1.08)
                ring.append((x + u*k + lean*y, height*y*(1+.14*u-.12*v), z + v*k))
            rings.append(ring)
        for level, (low, high) in enumerate(zip(rings, rings[1:])):
            for i in range(len(low)):
                c = ["b67710", tint, "ffdc18"][level]
                faces.append(([low[i-1], high[i-1], high[i], low[i]], color(c)*rand(.79,1.12), c))
        faces.append((rings[-1][::-1], color("ffdf40"), "ffdf40"))
        faces.append((rings[0], color("925610"), "925610"))
        rotate(start, turn, pivot=(x,0,z))

    chunk(-.04,-.08,.184,.52,-.065,.51,"ffd712")
    chunk(.17,-.02,.148,.34,.086,-.27,"ffe21e")
    chunk(-.21,.04,.143,.29,-.056,-.35,"ebad08")
    chunk(.012,.153,.161,.236,.065,.69,"ffcc0c")
    for j in range(13):
        t = tau*j/13
        r = rand(.246,.323)
        chunk(r*cos(t),r*sin(t),rand(.047,.094),rand(.059,.151),
              .02,t,rng.choice(["ffdc18","f0b20b","ffcf15"]))
    for j in range(8):
        t = rand(0,tau)
        stone(.353*cos(t),0,.353*sin(t),rand(.022,.038),.04,"ffe936",n=5)


def coin(x,y,z,r,stamp=False):
    strip((x,y,z),(x,y+.24*r,z),gold,[(0,.92*r),(.2,r),(.8,r),(1,.92*r)],12)
    if stamp:
        loop(x,y+.24*r,z,.76*r,r*.041,bronze,count=12)
        rod((x,y+.24*r,z),(x,y+.268*r,z),r*.44,bronze,6)


def coins():
    for x,z,h in [(-.2,.03,7),(-.08,-.16,11),(.14,-.12,15),(.22,.08,5),(0,.1,9),(-.1,.245,3)]:
        for i in range(h):
            coin(x+rand(-.008,.008),i*.023,z,.098,i==h-1)
    for i in range(14):
        t=i*tau/14+rand(-.15,.15)
        coin(rand(.26,.32)*cos(t),.009*(i%3),rand(.26,.32)*sin(t),.078,True)


def crystal():
    # One leaning leader, a tall shoulder and uneven groups of smaller offshoots.
    spike((-.016, 0, .01), (.069, .75, -.065), .146, ruby)
    for x, y, z, radius in [
        (.362, .31, -.047, .092), (.224, .52, .132, .105),
        (.096, .20, .311, .061), (-.036, .28, .349, .087),
        (-.287, .23, .169, .074), (-.333, .48, .013, .106),
        (-.212, .35, -.25, .079), (.126, .265, -.306, .081),
    ]:
        spike((x*.39, 0, z*.39), (x, y, z), radius, rng.choice([ruby, "b4123b", "ff4560"]))
        stone(x*.68, 0, z*.68, radius*.86, .09, "6b243c")


def mercury():
    # A silvered bulb with a clear neck, two brass meridians and a cork.
    ball(0,.27,0,.29,"a4b9d1",n=28,h=.94)
    strip((0,.28,0),(0,.65,0),"cde9f4",[(0,.296),(.36,.266),(.62,.152),(.69,.09),(.94,.086),(1,.106)],24)
    for y,r in [(.043,.16),(.27,.295),(.55,.103),(.635,.11)]:
        loop(0,y,0,r,.014,bronze)
    rod((0,.64,0),(0,.722,0),.078,oak,12)
    for i in range(4):
        t=i*pi/2+.63
        curve([(r*cos(t),y,r*sin(t)) for y,r in [(.045,.15),(.15,.267),(.27,.3),(.4,.27),(.51,.16),(.55,.092)]],.018,bronze)
        ball(.3*cos(t),.27,.3*sin(t),.023,gold,n=6)


def campfire():
    rod((0,0,0),(0,.05,0),.32,"391d17",18)
    for i in range(16):
        t=i*tau/16
        stone(.334*cos(t),0,.334*sin(t),.075,rand(.072,.124),rng.choice(["665751","9a8070","847977"]),n=6)
    for i in range(8):
        t=i*tau/8
        strip((.27*cos(t),.063,.27*sin(t)),(-.045*cos(t),.31,-.045*sin(t)),
              "402519",[(0,.046),(.53,.052),(1,.038)],9,rough=.09)
    # Hot embers break up the gaps under the charred logs.
    for i in range(52):
        t = i * 2.4
        r = .245 * (i / 52)**.5
        stone(r*cos(t), .042, r*sin(t), rand(.014,.047), rand(.04,.081),
              "e64108" if i%3 else "6b2614", n=5)
    # Separate sheets between the logs let the wood occlude the fire at different depths.
    # The shader reads their local X/Y and depth. Keep them within the stone ring's bounds.
    for z in (-.15, -.05, .05, .15):
        faces.append(([(-.35,.028,z),(.35,.028,z),(.35,.90,z),(-.35,.90,z)], color(flame), flame))


def crates():
    for j,(x,z) in enumerate([(0,-.196),(-.193,.17),(.193,.17)]):
        box(x,.02,z,.34,.04,.34,bark)
        for s in sides:
            for d in sides:
                box(x+s*.155,.16,z+d*.155,.037,.32,.037,honey)
            for i in range(4):
                y=.043+i*.078
                box(x,y,z+s*.154,.291,.074,.025,oak)
                box(x+s*.154,y,z,.025,.074,.291,oak)
            beam((x-.14,.03,z+s*.174),(x+.14,.29,z+s*.174),.036,honey,.44)
            beam((x+s*.174,.03,z-.14),(x+s*.174,.29,z+.14),.036,honey,.44)
            for y in (.033,.285):
                rod((x+s*.155,y,z+.17),(x+s*.155,y,z+.181),.01,iron,6)
        for k in range(3):
            a=k*tau/3
            px,pz=x+.055*cos(a),z+.066*sin(a)
            if j==0:
                spike((px,.035,pz),(px+.031,.3+.03*k,pz),.058,ruby)
            else:
                stone(px,.035,pz,.085,.18+k*.025,"ffda21" if j==1 else "99a4ae",n=6)

    # One loose lid bridges the inner rims, leaving the outer corners exposed.
    start = len(faces)
    for i, tint in enumerate((oak, "9e6138", "b67b46", oak)):
        box(0, .332, (i - 1.5) * .082, .33, .024, .079, tint)
    for x in (-.116, .116):
        box(x, .354, 0, .034, .021, .327, honey)
        for z in (-.124, .124):
            rod((x, .364, z), (x, .368, z), .009, iron, 8)
    rotate(start, -.23)
    for i in range(start, len(faces)):
        pts, c, mat = faces[i]
        faces[i] = (np.asarray(pts) + (0, 0, .056), c, mat)


def chest():
    # Oak carcass, raised corner straps and punched brass scrolls.
    box(0,.14,0,.78,.28,.48,bark)
    for s in sides:
        for i in range(4):
            box(0,.04+.07*i,s*.245,.79,.066,.025,oak if i%2 else "854122")
        for y in (.018,.273):
            box(0,y,s*.258,.826,.027,.02,bronze)
            box(s*.4,y,0,.028,.027,.53,bronze)
        for x in (-.37,-.246,.246,.37):
            box(x,.15,s*.264,.038,.284,.026,bronze)
            for y in (.04,.23):
                rod((x,y,s*.27),(x,y,s*.286),.012,gold,6)
        for d in sides:
            curve([(s*(.14+.078*cos(t)),.15+.071*sin(t),d*.268) for t in np.linspace(-2,3,13)],.007,gold,4)
    box(0,.22,.28,.13,.177,.04,gold)
    rod((0,.229,.3),(0,.229,.305),.029,dark)
    box(0,.193,.306,.02,.055,.006,dark)
    lid=len(faces)
    for k in range(12):
        t=(k+.5)*pi/12
        start=len(faces)
        box(0,.29+.155*sin(t),.25*cos(t),.8,.038,.067,"70331c" if k%2 else bark)
        rotate(start,-t,0,(0,.29+.155*sin(t),.25*cos(t)))
    for x in (-.39,-.25,0,.25,.39):
        curve([(x,.29+.18*sin(t),.26*cos(t)) for t in np.linspace(0,pi,15)],.019,bronze)
    for s in sides:
        for dx in (.125,.315):
            curve([(s*(dx+.059*cos(a)),.298+.181*sin(1.37+.7*sin(a)),.26*cos(1.37+.7*sin(a)))
                   for a in np.linspace(0,tau,22)],.008,gold)
    box(0,.292,0,.79,.027,.505,dark)
    box(0,.295,.258,.825,.039,.037,gold)
    rotate(lid,-.69,0,(0,.29,-.25))
    treasure = len(faces)
    for j in range(5):
        for i in range(9):
            coin((i-4)*.078+rand(-.01,.01),rand(.277,.34),.18-j*.081,.059)
    for i in range(8):
        ball(rand(-.33,.33),.358,rand(.037,.193),.042,rng.choice([ruby,blue,"23cb78"]),n=6)
    # Keep the moving reflections inside the chest, off the fittings and spilled coins.
    for i in range(treasure, len(faces)):
        points, tint, c = faces[i]
        faces[i] = (points, tint, "coins" if c == gold else "jewels")
    for i in range(13):
        ball(-.17+.015*sin(i),.34-i*.025,.234+.064*sin(min(i,4)*.4),.017,gold,n=5)
    for i in range(5):
        coin(rand(-.25,.04),.003*i,rand(.34,.404),.052)

    # Raised escutcheon on the open lid, separate from the animated treasure.
    for s in sides:
        spike((0,.676,-.171),(s*.232,.656,-.171),.044,gold)
    strip((0,.606,-.171),(0,.696,-.171),bronze,[(0,.089),(.72,.127),(1,.108)],8)
    rod((0,.695,-.171),(0,.711,-.171),.094,gold,8)
    strip((0,.710,-.171),(0,.77,-.171),"098981",[(0,.073),(.38,.078),(1,.041)],6)


def mage():
    for lid in (False,True):
        start=len(faces)
        y=.27 if lid else 0
        top=y+(.065 if lid else .26)
        strip((0,y,0),(0,top,0),navy,[(0,.41),(1,.41)],6)
        for i in range(6):
            t=i*tau/6
            x,z=.41*cos(t),.41*sin(t)
            rod((x,y,z),(x,top,z),.021,silver)
            for h in (y+.009,top):
                rod((x,h,z),(.41*cos(t+pi/3),h,.41*sin(t+pi/3)),.016,silver)
                ball(x,h,z,.024,gold,n=5)
        if lid:
            mark=len(faces)
            star(0,top+.004,0,.238,gold)
            rotate(mark,-pi/2,0,(0,top+.004,0))
            loop(0,top+.006,0,.272,.008,silver)
            rotate(start,-.61,0,(0,.27,-.354))
        else:
            star(0,.13,.36,.104,silver)
    for i in range(3):
        x=-.245+i*.073
        rod((x,.28,-.05),(x,.366,.232),.041,bone,10)
        rod((x,.31,-.02),(x,.32,.009),.045,bronze)
    for i in range(3):
        spike((.07*i-.085,.26,.18),(.1*i-.115,.4+.063*(i%2),.2),.054,blue)
    box(.208,.324,.094,.179,.096,.28,bone)
    for y in (.27,.377):
        box(.208,y,.094,.2,.018,.296,bark)
    loop(.208,.39,.094,.06,.008,gold,count=8)

    # A sapphire set in the centre of the lid's star, following the open lid.
    setting = len(faces)
    strip((0,.338,0),(0,.38,0),silver,[(0,.088),(.7,.117),(1,.103)],8)
    strip((0,.38,0),(0,.487,0),blue,[(0,.085),(.4,.094),(1,.042)],6)
    for s in sides:
        spike((s*.088,.365,0),(s*.075,.468,0),.026,gold)
    rotate(setting,-.61,0,(0,.27,-.354))


def pandora():
    strip((0,0,0),(0,.82,0),"191727",[(0,.144),(.44,.408),(.5,.408),(1,.013)],8)
    for y,r in [(.016,.16),(.366,.418),(.401,.42),(.79,.045)]:
        loop(0,y,0,r,.014,gold,count=8)
    for i in range(8):
        t=i*tau/8
        def v(rad,h,offset=0):
            return rad*cos(t+offset),h,rad*sin(t+offset)
        curve([v(.16,.01),v(.416,.36),v(.42,.404),v(.012,.825)],.012,bronze)
        for s in sides:
            curve([v(.422,.38),v(.369,.443,s*.19),v(.261,.559,s*.205),v(.156,.669)],.013,gold)
        spike(v(.421,.363),v(.287,.616),.046,bronze)
    mask=len(faces)
    ball(0,.35,.4,.109,gold,.5,14,1.3)
    for s in sides:
        curve([(s*.067,.391,.44),(s*.039,.37,.45),(s*.016,.377,.45)],.007,dark)
        spike((s*.083,.419,.379),(s*.146,.642,.25),.037,gold)
    spike((0,.391,.453),(0,.331,.477),.017,bronze)
    rod((-.032,.302,.45),(.032,.302,.45),.005,bark)
    rotate(mask,-.46,0,(0,.35,.4))

    # Seal the apex with a slit pupil inside an almond-shaped gold bezel.
    strip((0,.66,0),(0,.824,0),"98122e",[(0,.071),(.6,.162),(1,.113)],10,aspect=.62)
    for s in sides:
        curve([(.211*cos(t),.78,s*.109*sin(t)) for t in np.linspace(0,pi,9)],.021,gold)
    strip((0,.817,0),(0,.847,0),dark,[(0,.028),(1,.019)],6,aspect=2.7)


def wagon():
    for s in sides:
        for z in (-.21,.183):
            wheel(.267*s,.131,z,.13,14,1,7)
        for i in range(4):
            box(s*.221,.16+i*.055,0,.024,.052,.604,oak if i%2 else bark)
        box(.15*s,.143,.4,.03,.038,.335,oak)
        for z in (-.274,.25,0):
            box(s*.237,.259,z,.025,.227,.029,bronze)
    box(0,.153,0,.439,.052,.58,bark)
    for i in range(3):
        rod((-.135+i*.13,.243,.007),(-.135+i*.13,.243,.31),.063,["8f3526",navy,honey][i],10)
    for j in range(9):
        z=-.305+j*.061
        curve([(.221*cos(t),.338+.204*sin(t),z) for t in np.linspace(0,pi,13)],.015,bark)
    for i in range(16):
        t=(i+.5)*pi/16
        x,y=.22*cos(t),.34+.204*sin(t)
        start=len(faces)
        box(x,y,-.04,.049,.019,.555+rand(-.035,.035),bone if i%3 else "bf996d")
        rotate(start,t-pi/2,2,(x,y,0))
        if i%3:
            spike((x,y,.218),(x,y-rand(.031,.124),.27),.027,bone,4)


def remains():
    # Bunched fabric at the neck spreads into a torn, uneven train.
    ivory, joint, brass = "dcc097", "b79a71", "b68950"
    steel, oxide, cloth = "665755", "7c4328", "662736"
    for i in range(24):
        t = i / 23
        end = rand(.09, .26) + .1 * (1-t)
        fold = rand(.013, .028)
        strip(((t-.5)*.28, .028, -.274), (t*.54-.36, .013, end),
              (cloth, "4c232c", "793241", "56202b")[i % 4],
              [(0, .012), (.28, .02), (.8, fold), (1, .003)], 6, rough=.13, aspect=1.5)
    # Head tipped sideways below a riveted iron helm.
    start = len(faces)
    ball(0, .098, -.344, .074, ivory, 1.05, 14, .94)
    strip((0,.112,-.35), (0,.107,-.265), ivory,
          [(0,.061), (.57,.059), (.8,.041), (1,.034)], 10, aspect=.94)
    for s in sides:
        ball(s*.031, .159, -.328, .023, "180f0d", 1.18, 9, .51)
        rod((s*.009,.171,-.349),(s*.058,.151,-.353),.008,joint)
        ball(s*.046,.142,-.301,.014,ivory,n=7)
        rod((s*.048,.099,-.316),(s*.032,.11,-.246),.009,joint)
    spike((0,.16,-.295),(0,.17,-.318),.012,dark)
    box(0,.135,-.262,.065,.037,.023,"261612")
    for j in range(-3,4):
        box(j*.009,.156-.001*j*j,-.272,.008,.013,.013,ivory)
    box(0,.118,-.245,.065,.028,.017,joint)
    strip((0,.097,-.438),(0,.111,-.362),steel,
          [(0,.015),(.18,.053),(.68,.083),(1,.089)],16,rough=.037)
    for z, r in ((-.37,.091),(-.358,.094)):
        rod((0,.11,z),(0,.11,z+.006),r,brass,16)
    for j in range(-3,4):
        a = j*.45
        ball(.088*sin(a),.11+.088*cos(a),-.381,.006,brass,n=5)
    rotate(start, -.33, 2, (0,.1,-.34))

    # Overlapping plates, tarnished edging and a broken sun emblem.
    def plate(x, y, z, length, radius, tint):
        strip((x,y,z),(x,y,z+length),tint,
              [(0,.72*radius),(.32,radius),(.92,.93*radius),(1,.98*radius)],
              14,rough=.045,aspect=1.2)
        strip((x,y,z+length-.009),(x,y,z+length),brass,
              [(0,.98*radius),(1,radius)],14,aspect=1.2)

    plate(0,.09,-.21,.17,.098,steel)
    for j in range(3):
        plate(0,.074,-.068+j*.037,.059,.073+j*.003,oxide if j==2 else steel)
    curve([(-.147,.119,-.192),(-.064,.174,-.208),(.015,.183,-.205),
           (.114,.159,-.24),(.161,.071,-.214)],.021,cloth,8)
    for s in sides:
        curve([(0,.188,-.142),(s*.035,.18,-.155),(s*.058,.172,-.143)],.006,brass)
        curve([(0,.188,-.142),(s*.022,.188,-.116),(0,.179,-.083)],.005,brass)
    box(0,.153,.031,.053,.012,.037,brass)
    box(0,.16,.031,.035,.005,.021,bark)
    for i in range(-3,4):
        strip((i*.03,.139-abs(i)*.012,.045),(i*.042,.088,rand(.114,.162)),
              steel if i%2 else "64372b",[(0,.018),(.92,.023),(1,.019)],6,aspect=2.2)

    def limb(a, b, r):
        strip(a,b,ivory,[(0,1.35*r),(.12,1.14*r),(.52,.72*r),(.9,r),(1,1.43*r)],7,rough=.07)

    for s in sides:
        elbow = (s*.218,.064 if s<0 else .048,-.008+s*.024)
        wrist = (s*.204,.059 if s<0 else .045,.147+s*.026)
        limb((s*.135,.099,-.174),elbow,.015)
        plate(s*.136,.096,-.202,.08,.056,steel)
        plate(s*.157,.087,-.151,.043,.049,oxide)
        for offset in (-.011,.011):
            limb(np.add(elbow,(offset,0,0)),np.add(wrist,(offset,0,0)),.008)
        x,y,z = wrist
        for j in range(-2,3):
            curve([(x,y,z),(x+j*.012,.039,z+.054),
                   (x+j*.017,.022,z+.085-.006*abs(j))],.005,ivory)
        knee = (s*.082,.075+s*.018,.263+s*.018)
        heel = (s*.049+.032,.029,.464+s*.018)
        limb((s*.059,.062,.093),knee,.021)
        ball(*knee,.024,joint,n=8)
        limb(knee,heel,.016)
        limb(np.add(knee,(s*.022,-.012,0)),np.add(heel,(s*.018,0,0)),.007)
        for j in range(5):
            x = heel[0]+s*(j-2)*.011
            curve([heel,(x+s*.018,.071,heel[2]+.024),
                   (x+s*.033,.095-j*.006,heel[2]+.049)],.006,ivory)
    rotate(0,.64)


def wings(y, z, c):
    for s in sides:
        for i in range(6):
            a=(s*(.12+i*.012),y+.025*i,z)
            b=(s*(.32+.023*i),y+.088+.063*i,z-.061)
            strip(a,b,c,[(0,.014),(.34,.038),(.82,.018),(1,.001)],6,aspect=.48)
        curve([(s*.114,y,z),(s*.245,y+.146,z),(s*.42,y+.42,z-.06)],.012,bronze)


def medal():
    rod((0,.263,-.05),(0,.263,.033),.207,iron,32)
    for r in (.153,.205):
        loop(0,.263,.036,r,.013,silver,True,28)
    loop(0,.525,0,.054,.016,silver,True)
    star(0,.263,.05,.146,silver)
    ball(0,.263,.067,.053,"b5e7ee",.56)
    wings(.164,0,silver)
    spike((0,.112,0),(0,.007,0),.043,silver)
    rotate(0,-.59,0,(0,.263,0))


def orb():
    ball(0,.366,0,.255,blue,n=28)
    for i,angle in enumerate([0,.71,-.81]):
        start=len(faces)
        loop(0,.366,0,.31+.025*i,.016,gold,count=36)
        rotate(start,angle,2,(0,.366,0))
    loop(0,.366,0,.326,.012,bronze,True,32)
    for s in sides:
        spike((0,.366+s*.28,0),(0,.366+s*.362,0),.043,gold)
        ball(s*.332,.366,0,.037,gold)


def crown():
    for i in range(24):
        a,b=i*tau/24,(i+1)*tau/24
        beam((.26*cos(a),.084,.26*sin(a)),(.26*cos(b),.084,.26*sin(b)),.132,bronze,.14)
    for y in (.017,.145):
        loop(0,y,0,.262+y*.14,.018,gold,count=24)
    for i in range(12):
        t=i*tau/12
        x,z=cos(t),sin(t)
        spike((.26*x,.11,.26*z),(.314*x,.28+.138*(i%3==0),.314*z),.057,gold)
        ball(.278*x,.093,.278*z,.026,ruby,n=6)
    for s in sides:
        for i in range(6):
            spike((s*.21,.086+.028*i,0),(s*(.344+.027*i),.188+.062*i,-.023),.036,gold)
    ball(0,.167,.298,.092,gold,.52,h=1.38)
    ball(0,.169,.341,.074,ruby,.52,h=1.37)
    rotate(0,-.63,0,(0,.15,0))

def export(folder, name, width):
    """Split by material and planar projection. Batch all parts under one mesh."""
    groups = {}
    for pts,tint,c in faces:
        if name == "object_pile_crystal" and c in ("b4123b", "ff4560"):
            c = ruby
        finish = ("timber" if c in {bark,oak,honey,"70331c","854122","64422a","47342b"} else
                  "metal" if c in {bronze,silver,gold,iron,"a4b9d1","665755","b68950"} else
                  "glass" if c=="cde9f4" else "fire" if c==flame else "coal" if c=="e64108" else
                  c if c in {blue,ruby,"coins","jewels"} else "matte")
        for i in range(1,len(pts)-1):
            groups.setdefault(finish,[]).append(([pts[0],pts[i],pts[i+1]],tint))
    points=np.vstack([p for p,_,_ in faces])
    span=np.ptp(points,axis=0)
    scale=width/max(span[0],span[2])
    mid=points.min(axis=0)+span*[.5,0,.5]
    faces.clear()
    doc=dict(asset=dict(version="2.0",generator="Eternal Wars pickups"),scene=0,
             scenes=[dict(nodes=[0])],nodes=[dict(mesh=0,name=name)],meshes=[dict(primitives=[])],
             images=[dict(uri=f"textures/object_quarry_{part}.png") for part in ("stone","normal","orm","grain")],
             textures=[dict(source=i) for i in range(4)],accessors=[],bufferViews=[],materials=[])
    buf=bytearray()

    def attr(values,typ,component=5126):
        buf.extend(bytes(-len(buf)%4))
        a=np.asarray(values,dtype={5126:"<f4",5123:"<u2",5121:"u1"}[component])
        idx=len(doc["accessors"])
        info=dict(bufferView=idx,componentType=component,type=typ,count=len(a))
        if typ=="VEC3":
            info.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        if component==5121:
            info["normalized"]=True
        doc["accessors"].append(info)
        doc["bufferViews"].append(dict(buffer=0,byteLength=a.nbytes,byteOffset=len(buf)))
        buf.extend(a.tobytes())
        return idx

    total=0
    for finish,tri in groups.items():
        p,tint=map(np.asarray,zip(*tri))
        p=(p-mid)*scale
        normal=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
        lengths=np.linalg.norm(normal,axis=1)
        valid=lengths>1e-9
        p,tint,normal=p[valid],tint[valid],normal[valid]/lengths[valid,None]
        if finish in (ruby,blue):
            tint *= np.clip(.55 + normal[:,:1]*.32 + normal[:,1:2]*.42, .16, 1.0)
        total+=len(p)
        uv=np.take_along_axis(p,(np.argmax(abs(normal),axis=1)[:,None,None]+np.array([1,2]))%3,axis=2)
        if finish=="timber":
            uv=np.stack([p[:,:,2] if name=="object_pile_lumber" else p[:,:,0]+p[:,:,2],p[:,:,1]+p[:,:,0]*.05],axis=-1)
        uv*=1.35
        rgb=tint[:,None,:]*np.clip(.48+p[:,:,1,None]*2.7,.48,1.05)
        rgba=np.column_stack([np.clip(rgb.reshape(-1,3)*255,0,255),np.full(len(p)*3,255)])
        values=np.column_stack([p.reshape(-1,3),normal.repeat(3,0),uv.reshape(-1,2),rgba])
        v,ind=np.unique(values.round(6),axis=0,return_inverse=True)
        if len(v)>65535 or not np.isfinite(v).all():
            raise ValueError(name)
        attrs=dict(POSITION=attr(v[:,:3],"VEC3"),NORMAL=attr(v[:,3:6],"VEC3"),
                   TEXCOORD_0=attr(v[:,6:8],"VEC2"),COLOR_0=attr(v[:,8:],"VEC4",5121))
        doc["meshes"][0]["primitives"].append(dict(attributes=attrs,indices=attr(ind.ravel(),"SCALAR",5123),material=len(doc["materials"])))
        doc["materials"].append(lib["pickup_material"](name, finish))
    if not 200 <= total <= 16000 or max(span*scale)>1:
        raise ValueError((name,total,span*scale))
    if "timber" not in groups:
        doc["images"].pop()
        doc["textures"].pop()
    buf.extend(bytes(-len(buf)%4))
    doc["buffers"]=[dict(byteLength=len(buf))]
    js=json.dumps(doc,separators=(",",":")).encode()
    js+=b" "*(-len(js)%4)
    content=struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(buf),b"BIN\0")+buf
    (folder/(name+".glb")).write_bytes(struct.pack("<4sII",b"glTF",2,12+len(content))+content)
    print(name,total,(span*scale).round(2))


models=[
    ("pile_lumber",lumber,.81),("pile_ore",ore,.78),("pile_gold",coins,.72),
    ("pile_crystal",crystal,.69),("pile_sulfur",sulfur,.76),("pile_mercury",mercury,.57),
    ("loot_campfire",campfire,.8),("loot_supply-crates",crates,.79),
    ("chest",chest,.8),("loot_mages-chest",mage,.8),("pandoras-box",pandora,.72),
    ("loot_travelers-wagon",wagon,.89),("loot_corpse",remains,.85),
    ("artifact_minor",medal,.73),("artifact_major",orb,.66),("artifact_relic",crown,.8)]


def grain(folder):
    """Weathered fibres and narrow fissures, shared by every timber part."""
    noise = np.random.default_rng(42)
    y, x = np.indices((256,256))
    wave = y+3*np.sin(x*tau/128+y*.22)+2*np.sin(tau*x/256)
    value = 191+noise.normal(0,16,x.shape)+noise.normal(0,23,256)[wave.astype(int)%256]
    value += 21*np.sin(wave*1.03)+10*np.sin(wave*2.7)
    value -= 67*((wave%19<1.6) & (np.sin(x*.057+y*.024)>0))
    (folder/"textures").mkdir(exist_ok=True)
    lib["png"](folder/"textures/object_quarry_grain.png",np.stack([value+6,value,value-8],-1))


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder",type=Path)
    folder=parser.parse_args().folder
    folder.mkdir(parents=True,exist_ok=True)
    grain(folder)
    for name,make,width in models:
        rng.seed(name)
        make()
        if name in ("chest","loot_mages-chest","loot_travelers-wagon","loot_supply-crates"):
            rotate(0,.68 if name=='loot_travelers-wagon' else .41)
        export(folder,"object_"+name,width)
