"""Three-cell-wide training courts with low southern terraces and an axial gate."""
from math import cos, sin, tau

import numpy as np

from site_art import bark, beam, box, brass, face, faces, finish, iron, pick, rand, rod, stone, strip, wood
from site_groves import tuft

LIME = ("bba98d", "99897b", "a99c8a", "968477", "b6a48f")
BASALT = ("635e69", "585467", "676575", "484655", "575869")
PATINA = ("5d847d", "477773", "536964")
BENCH = ("79513a", "875f46", "694732")


def point(a, radius, y):
    return radius*cos(a), y, radius*sin(a)


def block(top, bottom, c):
    """Prismatic section, top vertices counterclockwise as seen from outside."""
    face(top, c, 1.09)
    face(bottom[::-1], c, .66)
    for i in range(len(top)):
        face([bottom[i-1], bottom[i], top[i], top[i-1]], c, .90)


def course(a, b, r, width, base, height, c):
    def rim(y):
        return [point(t, u, y) for t, u in ((a, r), (b, r), (b, r+width), (a, r+width))]
    block(rim(base+height), rim(base), c)


def arcade(a, b, level, palette, pointed):
    # The intrados is open all the way through. Rake the stone joints towards the spring.
    mid = (a+b)*.5
    def voussoir(t, outer):
        x = cos(t) * (.5*(b-a)-.048+outer*.062)
        y = level+(.144+.059*outer)*sin(t)
        if pointed:
            y += .128*(1-abs(cos(t)))
        return mid+x, y
    for i in range(8):
        u, v = tau*i/16, tau*(i+.98)/16
        corners = [voussoir(u, 0), voussoir(u, 1), voussoir(v, 1), voussoir(v, 0)]
        def edge(r):
            return [point(t, r, y) for t, y in corners]
        block(edge(.77), edge(.899), pick(palette))


def standard(a, h):
    # Folded oxblood pennant and a split tail hanging from an iron crossbar.
    def p(u, y, d=0):
        return point(a+u, .713+d, y)
    rod(p(0, h-.23), p(0, h+.41), .014, bark, 6)
    rod(p(-.127, h+.34), p(.127, h+.34), .012, iron, 5)
    for i in range(8):
        def hem(j, bottom):
            return p((j-4)*.027, h+.332-bottom*(.323-.067*(1-abs(j-4)/4)),
                     .016*sin(2.1*j)-.029*bottom)
        cloth = [hem(i, 0), hem(i+1, 0), hem(i+1, 1), hem(i, 1)]
        for side in (cloth, cloth[::-1]):
            face(side, "b68551" if i in (0, 7) else "943625")


def fighting_pit():
    # Wheel ruts and a partly erased chalk line around the trampled sand.
    with finish("Earth"):
        for i in range(48):
            a = tau*i/48
            r = rand(.126, .374)
            course(a, a+rand(.031, .234), r, rand(.023, .087), .042, rand(.002, .008),
                   pick(("b7a283", "99805d", "967353", "ab9067")))
            if i%7:
                course(a, a+.127, .349, .014, .048, .004, "d8ccaa")
        # A worn diagonal where the two fighters advance. Leave small hollows
        # of ochre in the chalk instead of drawing a solid stripe.
        for i in range(-9, 10):
            x = i*.054
            z = .31*x + rand(-.035,.035)
            a, b = rand(.023,.06), rand(.014,.053)
            y = .053 + .0002*i
            face([(x-a,y,z-b), (x-a*.6,y,z+b*.62), (x+a,y,z+b),
                  (x+a*.6,y,z-b*.45)], pick(("69503a","9a7951","765432","b09468")))
            if i % 4:
                beam((x,.056,z-.034), (x+.04,.056,z-.022), .014, "dbc899")
    # Two crossed practice swords and iron-rimmed shields on an oak rack.
    for s in (-1, 1):
        x = -.47 + s*.115
        beam((x, .044, .415), (x, .42, .355), .039, wood)
        beam((x, .055, .233), (x, .339, .372), .027, bark)
        with finish("Alloy"):
            strip((x, .197, .443), (x, .197, .512), iron,
                  [(0, .135), (.36, .144), (.53, .128), (1, .049)], 12)
            rod((x, .197, .508), (x, .197, .536), .044, brass, 8)
            def blade(t):
                return -.47 + s*(t*.35-.176), .111+t*.484, .404
            beam(blade(0), blade(.82), .033, "a7a5a0")
            rod(blade(.81), blade(1), .019, "704537", 6)
            x0, y, z = blade(.81)
            beam((x0-.072, y+s*.052, z), (x0+.072, y-s*.052, z), .019, brass)
    beam((-.672, .341, .38), (-.261, .341, .38), .053, wood)


def focus():
    # A bronze armature suspends the violet focus over an inlaid star.
    x, z = -.155, -.091
    def mark(a, r, y):
        return x+r*cos(a), y, z+r*sin(a)
    for i in range(12):
        a = i*tau/12
        with finish("Alloy"):
            beam(mark(a, .307, .06), mark(a+tau/12, .307, .06), .015, brass)
            beam(mark(a, .306, .06), mark(a+tau/3, .306, .06), .009, "96704a")
    strip((x, .045, z), (x, .283, z), "51465a",
          [(0, .174), (.21, .175), (.34, .128), (.71, .105), (.83, .152), (1, .146)], 10)
    for i in range(5):
        a = tau*i/5
        with finish("Alloy"):
            strip(mark(a, .085, .182), mark(a, .168, .413), brass,
                  [(0, .042), (.56, .025), (1, .003)], 6)
    with finish("Glow"):
        strip((x, .282, z), (x, .68, z), "815b9d",
              [(0, .008), (.32, .097), (.68, .071), (1, .004)], 6, rough=.09)


def terrace(magic, palette):
    """Seat the old stone benches behind a parapet. Leave the view into the ring open."""
    for i in range(13):
        a = -.19 + i*.199
        b = a+.196
        if i not in (7,8,9,10):
            for h, r in ((.127,.615),(.222,.711)):
                course(a, b, r, .093, .032, h, pick(palette))
            for j in range(3):
                course(a, b, .786, .124, .041+.105*j, .103, pick(palette))
            course(a, b, .764, .161, .351, .041, pick(PATINA if magic else LIME))
            if i%2 == 0:
                strip(point(a,.879,.014),point(a,.874,.466),pick(palette),
                      [(0,.074),(.74,.054),(.84,.079),(1,.076)],6)
            tuft(*point(a,.909,.063),rand(.047,.093),count=5)


def threshold(magic, palette):
    # A bronze grille rises behind a low triumphal arch at the head of the steps.
    for i in range(4):
        box(0,.026,.612+.085*i,.728,.181-i*.043,.097,pick(palette),.017)
    for s in (-1,1):
        for i in range(4):
            box(s*.329,.141*i,.728,.186,.139,.328,pick(palette),.022)
        box(s*.328,.519,.724,.218,.088,.374,pick(palette))
        rod((s*.301,.177,.889),(s*.301,.537,.889),.042,brass if magic else iron,7)
        for i in range(3):
            x = s*(.04+i*.076)
            box(x,.119,.665,.038,.473-.037*i,.052,iron)
        for j in range(5):
            def at(k):
                t = k*tau/20
                return s*.259*cos(t), .379+.231*sin(t), .793
            beam(at(j),at(j+.987),.089,pick(palette),1.69)
        box(s*.328,.599,.718,.173,.12,.207,pick(palette))
        if magic:
            strip((s*.328,.705,.718),(s*.328,1.049,.718),pick(PATINA),
                  [(0,.093),(.31,.114),(.55,.067),(1,.008)],6)
        else:
            strip((s*.328,.709,.717),(s*.328,.814,.717),iron,
                  [(0,.059),(.319,.068),(.814,.126),(1,.124)],8)
            for j in range(4):
                a = j*tau/4
                stone(s*.328+.055*cos(a),.807,.717+.055*sin(a),.064,.078,
                      pick(("824637","4e3025","ba6136")),n=5)
    for h in (.199,.41):
        box(0,h,.687,.571,.034,.033,brass)
    box(0,.554,.821,.096,.149,.143,brass if magic else pick(palette),.037)


def stadium(magic):
    first = len(faces)
    palette = BASALT if magic else LIME
    with finish("Earth"):
        strip((0, 0, 0), (0, .044, 0), "504e55" if magic else "ad9271",
              [(0, .941), (.45, .952), (1, .906)], 32, rough=.01)
    # Recessed gangways divide the tiers of seats. A high rear gallery leaves
    # a clear view of the court across the open southern edge.
    angles = [2.4+i*.41 for i in range(10)]
    for i, a in enumerate(angles):
        spring = .765 if magic else .556
        h = spring+(.336 if magic else .202)
        for y, high, radius in ((.035, .343, .115), (.378, spring-.377, .069), (spring-.03, .061, .089)):
            strip(point(a, .836, y), point(a, .836, y+high), pick(palette),
                  [(0, radius), (.17, radius*.86), (.85, radius*.79), (1, radius)], 7)
        if magic:
            strip(point(a, .826, spring), point(a, .826, h+.208), pick(palette),
                  [(0, .069), (.65, .041), (.707, .065), (1, .007)], 6)
            if i%2 == 0:
                rod(point(a, .826, spring+.217), point(a, .826, spring+.251), .077, brass, 7)
        elif i in (1, 4, 6, 9):
            standard(a, h)
        if i == len(angles)-1:
            break
        b = angles[i+1]
        for j in range(4):
            radius = .43+j*.085
            level = .061+j*.083
            if i in (1, 5, 8):
                # Set each radial stair a half step below its adjacent benches.
                for k in range(2):
                    rise = .051+.041*(2*j+k)
                    course(a+.026,b-.026,radius+.042*k,.041,.026,rise-.026,
                           pick(("6e6667", "817873", "706663") if magic else palette))
                    course(a+.038,b-.046,radius+.042*k,.014,rise,.011,pick(palette))
            else:
                seam = a+(.138 if (i+j)%2 else .26)
                for start, end in ((a+.004, seam-.007), (seam+.007, b-.005)):
                    patina = magic and (j==0 or (3*i+j)%5==0)
                    pigment = pick(("393843", "43434d", "3e464b") if patina else palette)
                    rise = level + rand(-.007,.008)
                    course(start, end, radius, .081, .017, rise, pigment)
                    if not magic:
                        with finish("Timber"):
                            course(start, end, radius, .082, rise+.016, .025, pick(BENCH))
        arcade(a, b, spring, palette, magic)
        # Shift the coping joints clear of the stair openings.
        stair = i in (1, 5, 8)
        course(a, b-.005, .757, .155, h-.019, .064, pick(palette))
        if magic:
            if not stair:
                for k in range(3):
                    start = a+k*(b-a)/3
                    course(start, start+.128, .739, .188, h+.042, rand(.023,.042), pick(PATINA))
            else:
                course(a+.031, b-.031, .803, .084, h+.042, .013, "928679")
            with finish("Alloy"):
                beam(point(a, .757, spring+.028), point(b, .757, spring+.028), .021, brass)
        else:
            for k in range(2):
                start = a+k*.205
                course(start, start+.124, .78, .111, h+.044, rand(.077, .124), pick(palette))
    for i in range(20):
        a = rand(2.51, 5.94)
        with finish("Earth"):
            stone(.888*cos(a), .016, .888*sin(a), rand(.034, .071), rand(.074, .161),
                  pick(("596038", "564b3b", "636038")), n=5)
    terrace(magic, palette)
    # Spread the raked gallery, floor and southern terrace together. Keep the
    # proportions of the practice arms, focus and gate on the widened oval.
    for i in range(first, len(faces)):
        points, tint, pigment = faces[i]
        faces[i] = (np.asarray(points)*[1.416, 1, 1], tint, pigment)
    threshold(magic, palette)
    if magic:
        focus()
    else:
        fighting_pit()
