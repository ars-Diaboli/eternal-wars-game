"""Visitable places of learning, trials and astronomy, plus the two-cell prison."""
from math import cos, sin, tau

import site_groves as grove
from site_art import (
    arch, bark, beam, box, brass, coal, face, finish, iron, m, oak, pick, post,
    rand, rod, stone, strip, timber, wood,
)
from site_arenas import stadium
from site_prison import prison
from site_school_fronts import (annex, cloister, dream_seat, gatehouse, garden_steps,
                                instrument, quintain)
from site_village import bone, clay, crow, door, hall, lime, spire


def ring(x, y, z, r, h, pigment, n=12):
    rod((x, y, z), (x, y+h, z), r, pigment, n)


def bead(x, y, z, r, tint):
    strip((x, y-r, z), (x, y+r, z), tint,
          [(0, .304*r), (.254, .856*r), (.577, r), (.862, .67*r), (1, .279*r)], 8)


def hoop(at, r, tint=brass, n=16):
    for i in range(n):
        rod(at(i*tau/n), at((i+1)*tau/n), r, tint, 5)


def lectern(x):
    """A sloping oak reading board, with a folded leaf held under iron clips."""
    def page(u, v, lift=0):
        return x+u, .715-.44*v+.23*abs(u)+lift, .491+v+.44*lift
    with finish("Timber"):
        for i in range(-2, 3):
            u = .128*i
            beam(page(u,-.201,-.066),page(u,.192,-.066),.044,oak,2.86)
        beam(page(-.315,.17,-.011),page(.315,.17,-.011),.042,wood)
    for s in (-1, 1):
        box(x+s*.254,.594,.311,.071,.202,.081,bark)
        # Leather cover and a pale cut edge make the folio readable underground.
        for w, d, h, pigment in ((.239,.153,-.019,"58282a"),(.217,.138,.025,"fff1c8")):
            cover = [page(u*s,v,h) for u, v in ((0,-d),(0,d),(w,d),(w,-d))]
            face(cover[::s],pigment,1.14)
            for i in (0,2,3):
                a, b = cover[i-1],cover[i]
                face([a,(a[0],a[1]-.046,a[2]),(b[0],b[1]-.046,b[2]),b][::s],pigment)
        for i in range(4):
            v = .078-.051*i
            beam(page(.036*s,v,.031),page((.15 if i==0 else .18)*s,v,.031),.009,"936d54")
        beam(page(.176*s,.043,.039),page(.257*s,.043,.039),.021,iron)
        beam(page(.257*s,.043,.039),page(.257*s,.043,-.063),.022,iron)
    beam(page(0,-.139,.031),page(0,.201,.031),.024,clay[1])


def footing(x, z, radius, count=12):
    """Broken stone and damp soil around a foundation, irregular at ground level."""
    with finish("Earth"):
        strip((x, 0, z), (x, .068, z), "625143", [(0, radius), (1, radius*.91)],
              11, rough=.064)
    for i in range(count):
        a = i*2.4
        u, v = x+.87*radius*cos(a), z+.87*radius*sin(a)
        r = rand(.13, .25)*radius
        stone(u, .018, v, r, rand(.9, 1.8)*r, pick(m.granite), n=6)
        with finish("Earth"):
            stone(u-.048, .014, v+.032, r*.88, r, pick(m.moss), n=5)


def library():
    from site_architecture import lancet
    from site_gothic import creeper

    slate = ("384355", "53627a", "475565", "394859")
    hall(.143, -.489, 2.134, .639, 1.026, .433, slate, "a69b88", bays=3)
    # A corbelled gallery of lancet windows above the older, battered drum.
    x, z = -.927, -.402
    footing(x, z, .428)
    strip((x, 0, z), (x, 1.457, z), "908677",
          [(0, .397), (.186, .353), (.58, .353), (.667, .422), (.71, .416),
           (.732, .342), (1, .342)], 12, tau/24)
    for y, r in ((.119, .397), (.819, .377), (.963, .418), (1.425, .398)):
        ring(x, y, z, r, .061, pick(m.limestone))
    for i in range(12):
        a = i*tau/12
        u, v = sin(a+tau/24), cos(a+tau/24)
        beam((x+.341*u, .638, z+.341*v), (x+.392*u, .958, z+.392*v), .086, pick(m.granite))
        strip((x+.365*u, 1.002, z+.365*v), (x+.365*u, 1.465, z+.365*v),
              pick(m.limestone), [(0, .056), (.21, .03), (.8, .03), (1, .061)], 6)
        lancet(x+.334*sin(a), 1.035, z+.334*cos(a), .142, .376, "e3af67", a)
    spire(x, z, .447, 1.456, .672, slate)
    creeper(x-.102, .831, z+.351, .511)
    gatehouse(.007, slate, library=True)
    annex(slate)
    # A brass-bound cabinet with a gilt folio spread across its sloping desk.
    footing(x, .419, .392)
    box(x, .091, .418, .691, .454, .431, bark)
    for i in range(9):
        u = x+.069*(i-4)
        h = rand(.253, .356)
        with finish("Timber"):
            box(u, .154, .642, .064, h, .066, pick(("3b584e", "794d3a", "67313a", "654736")))
        for dy in (.071, h-.049):
            box(u, .148+dy, .672, .059, .019, .016, brass)
    for s in (-1, 1):
        box(x+.342*s, .061, .632, .076, .497, .112, post)
        box(x+.342*s, .104, .632, .087, .069, .124, iron)
    box(x, .053, .415, .784, .097, .568, wood)
    box(x, .52, .413, .802, .084, .548, wood)
    lectern(x)
    for s in (-1,1):
        box(x+s*.369,.548,.198,.041,.556,.056,oak)
        beam((x+s*.369,.826,.208), (x+s*.369,1.018,.335), .048, wood)
        beam((x+s*.369,1.184,.031), (x+s*.369,1.021,.34), .054, oak)
    for j in range(6):
        u = x+(j-2.5)*.136
        c = pick(("374c48","566d61","637d69"))
        with finish("Timber"):
            sheet = [(u-.068,1.208,.005),(u-.068,1.024,.346),
                     (u+.068,1.024,.346),(u+.068,1.208,.005)]
            face(sheet,c)
            face(sheet[::-1],c,.67)
        beam((u-.068,1.225,.005),(u-.068,1.041,.346),.023,"867152")
    box(x,.999,.342,.836,.047,.034,brass)
    for s in (-1, 1):
        ring(x+.34*s, .591, .184, .045, .12, brass, 6)
        with finish("Glow"):
            strip((x+.34*s, .707, .184), (x+.34*s-.023, .811, .184), "ffb954",
                  [(0, .018), (.36, .032), (1, .003)], 6)


def watch_drum(x, z, h, palette, glass):
    """Battered plinth, broken-bond stone, slit windows and a corbelled wall walk."""
    from site_architecture import lancet
    from site_gothic import creeper

    def pt(a, radius, y):
        return x+radius*sin(a), y, z+radius*cos(a)
    ring(x, 0, z, .366, h, "494347")
    courses = round(h/.142)
    for j in range(courses):
        y = (j+.5)*h/courses
        for i in range(12):
            a = (i+.5*(j%2))*tau/12
            r = rand(.356, .364)
            beam(pt(a, r, y), pt(a+.513, r, y), .092, pick(palette), (h/courses-.006)/.092)
    for j in range(8):
        a = (j+.5)*tau/8
        beam(pt(a, .463, .037), pt(a, .376, h*.59), .112, pick(palette))
        beam(pt(a, .385, h-.237), pt(a, .461, h-.074), .097, pick(palette))
        a -= tau/16
        cx, y, cz = pt(a, .412, h-.509)
        lancet(cx, y, cz, .115, .311, glass, a)
        for s in (-1, 1):
            beam(pt(a+s*.142, .417, y+.218), pt(a, .417, y+.321), .034, pick(palette))
        beam(pt(a-.179, .421, y), pt(a+.179, .421, y), .052, pick(palette))
    for y, r, d in ((.013, .467, .153), (h-.578, .417, .063), (h-.12, .44, .072),
                    (h-.059, .475, .083)):
        ring(x, y, z, r, d, pick(palette), 16)
    creeper(x-.158, h-.547, z+.397, (h-.56)*.84)
    with finish("Earth"):
        for cz, r in ((z, .495), (.457, .394)):
            strip((x, 0, cz), (x, .062, cz), "685642", [(0, r), (1, r*.86)], 10, rough=.032)
            for i in range(12):
                a = i*tau/12
                stone(x+.892*r*cos(a), .016, cz+.89*r*sin(a), rand(.054, .095),
                      rand(.054, .122), pick(m.moss), n=5)


def marletto():
    tiles = ("6e4336", "735247", "8b5946", "603934")
    hall(.362, -.489, .958, .629, .683, .217, tiles, "918171", 1)
    x, z = -.405, -.361
    watch_drum(x, z, 1.382, m.granite, "ffbd64")
    # Stagger the overlapping courses on the guardhouse's conical roof.
    ring(x, 1.39, z, .47, .061, bark)
    for j in range(6):
        for i in range(16):
            def tile(t, v):
                a = (i+t+.5*(j%2))*tau/16
                r = .526*(1-(j+v)/6.43)**1.17
                return x+r*cos(a), 1.436+(j+v)*.093, z+r*sin(a)
            c = pick(tiles)
            if (j == 1 and i in (4,5,6,13)) or (j == 3 and i in (9,10,11)):
                c = ("a66644","975d46","784137")[i%3]
            face([tile(0, 0), tile(0, 1.21), tile(1, 1.21), tile(1, 0)], c)
            beam(tile(0, 0), tile(1, 0), .025, c)
    rod((x, 1.95, z), (x, 2.243, z), .019, iron)
    bead(x, 2.237, z, .035, brass)
    for i in range(6):
        def flag(j, d):
            return x+j*.066, 2.232-.185*d-.01*j+.077*(j/6)**3*d, z+.049*sin(1.37*j)
        panel = [flag(i, 0), flag(i, 1), flag(i+1, 1), flag(i+1, 0)]
        for side in (panel, panel[::-1]):
            face(side, "ad7c38" if i == 1 else "89352b")
    # The crest hangs from a weathered timber bracket above two worn steps.
    for i in range(2):
        for j in range(3):
            box(x+(j-1)*.233,.005,.754-.133*i,.23,.062+i*.055,.146,pick(m.granite),.038)
    box(x,.465,.604,.669,.094,.096,oak)
    for i in range(14):
        a = i*tau/14
        beam((x+.449*cos(a),1.324,z+.449*sin(a)),
             (x+.449*cos(a+.423),1.324,z+.449*sin(a+.423)),.076,
             pick(("87705d", "92887a", "71726b", "706354")),1.34)
    for s in (-1, 1):
        beam((x+.235*s, .014, .762), (x+.154*s, .562, .581), .065, post)
        beam((x+.234*s, .015, .271), (x+.154*s, .562, .581), .065, oak)
        def panel(u, v):
            return x+s*.246*u, .106+.491*v, .819-.17*v-.082*u*u
        for i in range(5):
            u, v = i/5, (i+1)/5
            a, b = .548*u**1.51, .548*v**1.51
            board = [panel(u, a), panel(v, b), panel(v, 1), panel(u, 1)][::s]
            face(board, "b68b50" if i == 0 else "712c23")
            face(board[::-1], bark)
            beam(panel(u, a), panel(v, b), .032, brass)
            beam(panel(u, 1), panel(v, 1), .035, brass)
        beam(panel(1, .548), panel(1, 1), .032, brass)
        beam(panel(0, .64), panel(.55, .64), .056, brass)
    bead(x, .422, .716, .061, brass)
    gatehouse(.464, ("674339","68473b","895344","754532"))
    # Lead flashing follows the valley where the lean-to meets the tower.
    with finish("Alloy"):
        for i in range(4):
            def joint(t):
                return .037, 1.464-.328*t, -.174+.957*t
            beam(joint(i/8), joint((i+1.02)/8), .073, "493d3a", .52)
    # Patch two broken courses with newer, unweathered clay.
    for row, start, count in ((2, .145, 3), (6, .506, 2)):
        for i in range(count):
            def patch(t):
                return start+.115*i, 1.454-.328*t, -.174+.957*t
            m.shingle(patch(row/9), patch((row+1.02)/9), .112, ("a46043","9a5d44")[i%2])


def training_grounds():
    # Mud worn bare beneath the targets, planked retaining fence and a rack of spears.
    for u, v, r in ((-.36, -.42, .441), (.46, -.422, .411), (-.446, .404, .414)):
        footing(u, v, r, 8)
    for i in range(13):
        x = -.777+i*.128
        h = rand(.391, .726)
        strip((x, .045, -.878), (x+rand(-.034, .034), h, -.878),
              pick((bark, post, wood)), [(0, .084), (.79, .079), (1, .014)], 5, rough=.049)
    for i in range(4):
        box(-.828, .044, -.591+.348*i, .139, .329, .329, pick(m.granite), .038)
    for s in (-1, 1):
        for i in range(5):
            a = -.838+.417*i
            x, z = (a, -.835) if s == -1 else (-.826, a)
            strip((x, 0, z), (x, .47, z), post, [(0, .071), (.824, .061), (1, .014)], 5)
        # Crossed practice swords on a timber rack.
        x = -.418+s*.174
        box(x, 0, .456, .075, .673, .079, wood)
        beam((x, .171, .26), (x, .611, .453), .043, oak)
        box(x, 0, .432, .095, .081, .626, post)
        def blade(t):
            return -.431+(.306-.573*t)*s, .159+.639*t, .524+.036*s-.079*t
        with finish("Alloy"):
            strip(blade(0), blade(.75), "99978f", [(0, .003), (.254, .039), (.99, .057)], 4)
        beam(blade(.74), blade(1), .047, bark)
        bead(*blade(1), .045, brass)
        a, b, c = blade(.744)
        beam((a-.124*s, b-.098, c), (a+.124*s, b+.098, c), .045, iron)
    box(-.422, .477, .421, .648, .094, .066, oak)
    for h in (.131, .321):
        box(0, h, -.819, 1.729, .064, .052, timber)
        box(-.813, h, 0, .058, .066, 1.737, timber)
    for i in range(6):
        x, z = -.661+.088*i, -.657
        h = rand(1.09, 1.324)
        ring(x, 0, z, .022, h, wood, 6)
        strip((x, h-.041, z), (x, h+.152, z), iron, [(0, .027), (.38, .051), (1, .003)], 6)
    box(-.429, .974, -.657, .617, .089, .102, post)
    for u in (-.714, -.144):
        box(u, .051, -.662, .076, 1.051, .094, bark)
    # Trampled earth from the targets back to the timber practice line.
    with finish("Earth"):
        for i in range(10):
            z = -.301+.118*i
            u = .043-.12*cos(i*.43)
            w = rand(.159,.224)
            face([(u-w,.025,z), (u-w*.66,.028,z+.151), (u+w,.027,z+.128),
                  (u+.88*w,.029,z-.018)], pick(("755138","845e42","705038")))
            for s in (-1,1):
                v = z+.045*s
                x = u+s*rand(.041,.107)
                face([(x-.04,.033,v), (x-.028,.034,v+.061), (x+.046,.032,v+.048),
                      (x+.023,.033,v-.009)], pick(("9f7753","604233")))
    box(.131,.019,.754,.464,.036,.086,post,.031)
    # The smaller butt hangs lower. Only the nearer target keeps its paint ring.
    for x, r, dy, dz in [(-.283,.291,0,-.071), (.488,.205,-.211,.156)]:
        with finish("Earth"):
            strip((x,.035,-.368+dz),(x,.085,-.366+dz), "76533b",
                  [(0,.366),(.89,.307),(1,.233)], 10, rough=.077)
            for i in range(7):
                stone(x+rand(-.215,.218), .029, -.184+dz+rand(-.16,.128),
                      rand(.045, .103), .044, pick(("654027","987451","a58c59")), n=5)
        for s in (-1, 1):
            beam((x+s*.225, .016, -.164+dz), (x-s*.077, .951+dy, -.548+dz), .073, timber)
            beam((x+s*.244, .016, -.746+dz), (x-s*.071, .819+dy, -.48+dz), .074, post)
        for i, c in enumerate((post, timber, "c4a46f", "772b1c" if x<0 else "9e7957", "ceae74", "77261b")):
            d = .027*i
            with finish("Timber"):
                rod((x, .737+dy+d*.527, -.417+dz+d), (x, .761+dy+d*.527, -.381+dz+d), r*(1-.171*i), c, 14)
        # Loose, folded straw ends escape the lashings at irregular angles.
        with finish("Earth"):
            for i in range(38 if x<0 else 21):
                a = i*2.4
                def straw(t, length, d):
                    u, v = length*cos(t), length*sin(t)
                    return x+u, .758+dy+v*.85+d*.52, -.405+dz-.52*v+d
                tip = straw(a+rand(-.127,.074),r+rand(.028,.077),rand(.048,.108))
                base = straw(a-.067,.79*r,.049)
                fold = straw(a,.96*r,.089)
                tint = pick(("b8824f","d4ab67","98764e"))
                face([base,fold,tip],tint)
                face([straw(a+.081,.88*r,.079),tip,fold],tint,1.22)
        for i in range(14):
            a = tau*i/14
            u, v = r*cos(a), r*sin(a)
            beam((x+u, .744+dy+v*.85, -.418+dz-.52*v), (x+.94*u, .787+dy+v*.81, -.343+dz-.52*v),
                 .032, pick((oak, post, timber)))
        # Torn tufts round the impact holes and two quarrels still in the straw.
        for i in range(11):
            a = x+r*rand(-.44,.43)
            v = r*rand(-.42,.43)
            y = .819+dy+v
            z = -.258+dz-.54*v
            rod((a,y,z-.045), (a,y+.018,z+.029), .023 if i<4 else .012, bark, 5)
            if i<2:
                tip = (a-.081+.136*i, y-.122, z+.247)
                rod((a,y,z), tip, .013, post, 5)
                rod((a-.061+.102*i, y-.091, z+.186), tip, .023, bone, 5)
    footing(.497, .462, .405)
    quintain(.497, .462)



def gazebo():
    from site_gothic import creeper

    # Eight fluted pillars and a verdigris roof. The lower garden gates lead inside.
    x, z = -.381, -.382
    footing(x, z, .487)
    for y, r, c in ((0, .519, "897d72"), (.071, .508, "918778"), (.151, .457, "bfb197")):
        ring(x, y, z, r, .083, c, 8)
    for i in range(8):
        a = i*tau/8
        u, v = x+.369*cos(a), z+.369*sin(a)
        strip((u, .221, v), (u, 1.095, v), pick(m.limestone),
              [(0, .071), (.13, .057), (.722, .041), (.916, .056), (1, .086)], 8)
        for y in (.314, .841):
            ring(u, y, v, .069, .052, brass, 8)
        for s in (-1, 1):
            def half(t):
                angle = a+s*t*t*tau/16
                return x+.369*cos(angle), .808+.268*t, z+.369*sin(angle)
            for j in range(3):
                beam(half(j/3), half((j+1)/3), .063, pick(m.limestone))
    ring(x, 1.056, z, .491, .091, "766556", 8)
    for i in range(8):
        a = i*tau/8
        u, v = cos(a), sin(a)
        # Separate battered plinths with a bronze shoe and a projecting rafter tail.
        strip((x+.381*u,.107,z+.381*v), (x+.369*u,.381,z+.369*v), pick(m.granite),
              [(0,.137),(.57,.118),(.88,.082),(1,.076)], 6)
        ring(x+.369*u,.349,z+.369*v,.089,.057,brass,8)
        beam((x+.359*u,.921,z+.359*v), (x+.532*u,1.085,z+.532*v), .057,"675448")
        beam((x+.297*u,1.083,z+.297*v), (x+.555*u,1.083,z+.555*v), .064,"988263")
        beam((x+.509*u,1.082,z+.509*v),
             (x+.509*cos(a+tau/8),1.082,z+.509*sin(a+tau/8)), .058,"4a4134")
    profile = ((1.123, .526), (1.192, .441), (1.419, .334), (1.613, .142), (1.73, .049))
    for i in range(8):
        a = i*tau/8
        def edge(j, t):
            y, r = profile[j]
            return x+r*cos(t), y, z+r*sin(t)
        with finish("Alloy"):
            for j in range(4):
                b = a+tau/8
                face([edge(j, a), edge(j+1, a), edge(j+1, b), edge(j, b)],
                     pick(("395751", "426865", "487774", "476660")))
                rod(edge(j, a), edge(j+1, a), .016, "927248", 5)
        beam(edge(0, a), edge(0, a+tau/8), .049, "4c5146")
    strip((x, 1.687, z), (x, 1.953, z), brass,
          [(0, .074), (.43, .047), (.53, .063), (1, .005)], 8)
    creeper(x-.033, 1.109, z+.411, .694)
    for s in (-1, 1):
        for i in range(5):
            a = .228+i*.134
            u, v = (a, -.546) if s == -1 else (-.546, a)
            box(u, 0, v, .156, .244, .156, pick(m.granite), .034)
            box(u, .223, v, .164, .071, .164, pick(m.limestone), .031)
            grove.tuft(u, .287, v, rand(.129, .171), count=5)
        u, v = (.739, -.233) if s == -1 else (-.233, .739)
        footing(u, v, .151, 6)
        strip((u, .014, v), (u, .482, v), pick(m.limestone),
              [(0, .139), (.233, .136), (.33, .093), (.88, .082), (1, .144)], 8)
        with finish("Glow"):
            ring(u, .477, v, .077, .175, "d99a51", 6)
        strip((u, .647, v), (u, .822, v), iron, [(0, .125), (.36, .088), (1, .008)], 6)
        for i in range(4):
            a = i*tau/4
            ring(u+.079*cos(a), .475, v+.079*sin(a), .014, .181, iron, 5)
    cloister()


def garden():
    grove.conifer(-.524, -.483, 1.96, .41)
    grove.conifer(-.09, -.638, 1.129, .235)
    grove.conifer(.578, -.651, 1.527, .29)
    for s in (-1, 1):
        x = .46+.307*s
        ring(x, 0, -.284, .093, .725, lime, 8)
        for y in (.106, .666):
            ring(x, y, -.284, .117, .067, brass, 8)
        for i in range(6):
            a = i*tau/6
            ring(x+.084*cos(a), .161, -.284+.084*sin(a), .022, .491, bone, 5)
    arch(.46, .721, -.284, .31, 14, (bone, lime), .096)
    for i in range(11):
        t = i*tau/20
        x, y = .462+.329*cos(t), .714+.33*sin(t)
        grove.tuft(x, y, -.257, .126, count=4)
        stone(x, y+.061, -.202, .047, .09, pick(("f7bf56", "efd571")), n=5)
        if i in (0, 1, 4, 8, 10):
            grove.ivy(x, y, -.195, rand(.209, .579))
    # A small offering floats inside a weathered ring of coping stones.
    x, z = -.488, .436
    for y, r, c in ((.013, .432, "7b715a"), (.096, .386, "978969"), (.168, .341, "346767")):
        ring(x, y, z, r, .086, c, 16)
    for i in range(1,16):
        a,b = (i-.488)*tau/16,(i+.488)*tau/16
        outer = rand(.387,.418)
        def coping(t, r, y):
            return x+r*cos(t), y, z+r*sin(t)
        tint = pick(("998d73", "736954", "91896d", "b3a584", "757657"))
        bottom, top = [], []
        for t,r in ((a,.31),(b,.31),(b,outer),(a,outer)):
            bottom.append(coping(t,r,.107))
            top.append(coping(t,r-.009,rand(.258,.301)))
        face(top,tint)
        for j in range(4):
            face([bottom[j-1],bottom[j],top[j],top[j-1]],tint,.74)
        if i in (3,7,10,14):
            grove.tuft(*top[2],.114,count=3)
    # A chipped spill groove empties over the stained lower steps to the bridge.
    for s in (-1,1):
        box(x+.362,.144,z+.069*s,.143,.122,.056,"6c694e",.043)
    for r,h,d in ((.374,.173,.121),(.422,.096,.091),(.513,.027,.175)):
        box(x+r,h-.075 if h>.075 else .006,z,d,min(.082,h+.003),.138,"4b5943",.047)
    spill = [(.305,.256),(.397,.249),(.401,.183),(.448,.181),(.459,.111),(.616,.048)]
    for (r,y),(v,h) in zip(spill,spill[1:]):
        for side in (-1,1):
            face([(x+r,y,z),(x+r,y-.004,z+side*.046),(x+v,h-.003,z+side*.038),
                  (x+v,h,z)][::side],"51847a" if side==1 else "779e8f")
    for i in range(12):
        t = i*tau/12
        strip((x,.252,z), (x+.176*cos(t),.332+(.093 if i%2 else 0),z+.176*sin(t)),
              pick(("bc8944","e5b961","ffe5aa")), [(0,.037),(.53,.063),(1,.007)], 5, aspect=.52)
    bead(x, .369, z, .064, "fff4b1")
    garden_steps()
    # The yews have lifted the first paving stones on both banks.
    with finish("Bark"):
        for s in (-1, 1):
            u = .44+s*.258
            grove.limb([(.244+.334*s,.386,-.64,.077), (u,.087,-.393,.082),
                        (u-.042*s,.32,-.185,.052), (u-.071*s,.282,.051,.041),
                        (u-.148*s,.355,.175,.032), (u-.166*s,.311,.319,.006)], "765036")
            grove.limb([(u-.045*s,.288,.053,.041), (u-.128*s,.29,.082,.026),
                        (u-.163*s,.267,.011,.009)], "927655", 5)
    for x, y, z in ((.198,.348,.171), (.664,.285,.515), (.102,.221,-.173), (-.069,.191,-.154)):
        grove.tuft(x,y,z,.174,grove.fern,count=5)


def forked_oak():
    """Two leaders divide round an open scar. Keep a window to the book below."""
    grove.roots(0, -.393, .34)
    dark = ("425331", "476039", "57733a", "566e37")
    light = ("84953d", "8a8b44", "989b53", "757937")
    bole = [(0,0,-.39,.214), (.027,.173,-.36,.173), (-.036,.542,-.308,.115),
            (.041,.809,-.336,.125), (-.118,1.187,-.444,.103),
            (-.163,1.616,-.356,.07), (-.119,2.025,-.46,.037)]
    with finish("Bark"):
        grove.limb(bole, "765036", 12)
        for i in range(6):
            ridges = [(x+r*.88*cos(i+.4*j), y, z+r*.88*sin(i+.4*j), .274*r)
                      for j,(x,y,z,r) in enumerate(bole)]
            grove.limb(ridges, pick(("62422e","907052","7f5a3f")), 5)
        grove.limb([(*bole[3][:3], .104), (.18,1.07,-.36,.099), (.259,1.327,-.231,.082),
                    (.21,1.596,-.183,.041), (.248,1.763,-.138,.029)], "856242", 8)
    # The far crown leans into the wind. Leave the lower fork exposed.
    boughs = [
        (-.145,1.556,-.364, -.29,1.76,-.604,.227),
        (-.052,1.037,-.387, -.277,1.423,-.133,.219),
        (-.14,1.624,-.371, -.252,1.879,-.229,.208),
        (-.11,1.975,-.45, -.065,2.005,-.423,.219),
        (.22,1.254,-.263, .242,1.621,-.472,.211),
        (.18,1.067,-.358, .316,1.322,-.301,.178),
        (.207,1.519,-.198, .224,1.746,-.084,.225),
        (.023,.767,-.337, -.296,1.052,-.39,.185),
        (-.173,1.457,-.367, .038,1.534,-.659,.244),
        (.217,1.274,-.22, .17,1.364,.075,.195),
        (-.12,1.613,-.359, -.052,1.786,-.126,.165),
    ]
    for i,(x,y,z,u,h,v,r) in enumerate(boughs):
        joint = (.4*x+.6*u, .7*y+.3*h-.088, .27*z+.73*v)
        with finish("Bark"):
            grove.limb([(x,y,z,.064), (*joint,.049), (u,h,v,.02)], "684330")
            grove.limb([(*joint,.028), (u*.79,h-.088,v+.091,.013)], "8c6a47", 5)
        grove.tuft(u*.79, h-.088, v+.091, r*.82, dark, 12)
        grove.tuft(u,h,v,r,light if i in (0,2,3,6,9) else grove.oak,15)
        if i in (1,5,7,9):
            with finish("Alloy"):
                rod((u,h-.043,v), (u,h-.195,v), .009, brass, 4)
                bead(u,h-.189,v,.043,"d79a45")


def knowledge_tree():
    # Roots have grown up through the old arc of stone steps around the lectern.
    forked_oak()
    for i in range(7):
        a = i*tau/7
        grove.tuft(.261*cos(a), .066, -.466+.291*sin(a), .136)
    x, z = .012, .453
    for y, r, h in ((0, .33, .123), (.119, .205, .279), (.391, .245, .075)):
        ring(x, y, z, r, h, pick(m.limestone), 8)
    ring(x, .345, z, .221, .028, iron, 8)
    box(x,.438,z,.496,.073,.341,"857869",.034)
    # Loose parchment curling away from the heavy iron clasp.
    for i,angle in enumerate((-.24,.11,-.04)):
        def corner(u,v):
            return (x+u*cos(angle)-v*sin(angle), .513+.008*i+.036*(v/.114)**2,
                    z+u*sin(angle)+v*cos(angle))
        for j in range(4):
            a,b=-.114+.057*j,-.057+.057*j
            face([corner(-.169,a),corner(-.169,b),corner(.169,b),corner(.169,a)],
                 ("9e845c","bfab8a","d6c6a1")[i])
    for j in range(3):
        beam(corner(-.068,-.052+.051*j),corner(.129-.014*j,-.052+.051*j),.009,"64503b")
    beam((x-.11,.582,z-.168),(x-.106,.569,z+.153),.033,iron)
    for s in (-1,1):
        ring(x-.107,.471,z+s*.146,.019,.118,"605042",6)
    for i in range(13):
        a = i*tau/18-.515
        x1, z1 = .393*cos(a), z+.393*sin(a)
        stone(x1, .011, z1, .107, rand(.122,.196), pick(m.granite))
        if i not in (4,5,6):
            grove.tuft(x1, .118, z1, rand(.084,.137), count=5)
    for side in (-1, 1):
        with finish("Bark"):
            for i in range(3):
                grove.limb([(-.021,.514,-.307,.09),(.159*side,.249,-.089,.091),
                            ((.217+.066*i)*side,.214,.136,.075),
                            ((.246+.076*i)*side,.436-.169*i,.367,.062),
                            ((.161+.078*i)*side,.321-.121*i,.642+.072*i,.041),
                            ((.117+.12*i)*side,.071,.698+.064*i,.018)],
                           pick(("664532", "98714e", "785338")), 7)


def learning_stone():
    x, z = -.109, -.225
    footing(x, z, .481)
    # Flaking slabs shelter the dressed face of the inscribed stele.
    strip((x, 0, z), (x-.077, 1.579, z-.084), "575450",
          [(0, .389), (.451, .356), (.859, .398), (1, .221)], 7, .254, .119, .642)
    for s in (-1, 1):
        for i in range(4):
            u, v = x+.315*s, z+.222-.146*i
            strip((u, .046, v), (u-.097, rand(.757, 1.721), v-.112), pick(m.granite),
                  [(0, .143), (.69, .106), (1, .052)], 5, rand(0, 1), .125)
    strip((x, .182, -.009), (x-.092, 1.486, -.103), "484644",
          [(0, .313), (.821, .32), (1, .25)], 4, tau/8, aspect=.44)
    # Lips of stone on both sides of a dark cut with a remnant of gilt.
    for i in range(3):
        y, u, v = .476+.304*i, x-.021-.022*i, .071-.022*i
        for s in (-1, 1):
            for h in (-.152, .152):
                beam((u-.073*h,y+h,v+.021-.073*h),(u+.141*s,y,v+.021),.067,"292626")
                with finish("Alloy"):
                    beam((u-.073*h,y+h,v+.061-.073*h),(u+.141*s,y,v+.061),.031,"ca9959")
                beam((u-.073*h, y+1.23*h, v+.026-.073*h),
                     (u+.181*s,y,v+.026),.043,"605854")
    # Leaning tablets and broken paving in an irregular ring around the stele.
    for u, v, h in [(.438, -.285, .982), (.517, .134, .607), (-.541, .163, .702),
                    (-.338, .441, .48), (.306, .465, .392)]:
        strip((u, 0, v), (u-.042, h, v), pick(m.granite),
              [(0, .183), (.755, .136), (1, .094)], 6, rough=.048)
        strip((u+.097,0,v+.061),(u+.148,h*.57,v+.131),"655e54",
              [(0,.089),(.73,.057),(1,.008)],5,rough=.143)
        with finish("Earth"):
            stone(u, .012, v, .224, .129, "57523e", n=7)
            for i in range(3):
                a = tau*i/3
                stone(u+.141*cos(a), .047, v+.137*sin(a), .097, rand(.121, .183), pick(m.moss), n=5)
        grove.tuft(u+.032,.078,v+.133,.139,count=6)
    for i in range(3):
        box(-.028,.018,.193+.155*i,.36-.034*i,.164-.048*i,.17,pick(m.granite),.036)


def dream_teacher():
    x, z = -.374, -.372
    footing(x, z, .517)
    # The ivory and plum dais is open towards the path. Brass weights scallop the valance.
    for y, r, c in ((0, .541, crow[0]), (.101, .489, "8c7046"), (.164, .449, "583944")):
        ring(x, y, z, r, .107, c)
    strip((x, .262, z), (x, .356, z), "a3917c",
          [(0, .32), (.538, .337), (1, .303)], 12, rough=.032)
    for i in range(12):
        a = tau*i/12
        u, v = cos(a), sin(a)
        if i not in (1, 2):
            strip((x+.408*u, .197, z+.408*v), (x+.43*u, .928, z+.43*v), post,
                  [(0, .058), (.334, .034), (.814, .027), (1, .055)], 6)
            ring(x+.411*u, .383, z+.411*v, .05, .06, brass, 6)
        # Weathered shingle courses cut in scallops between the ribs.
        def fold(k, j):
            t = a+k*tau/48
            sag = sin(k*tau/8)
            r, y = ((.044, 1.55), (.172, 1.247), (.411, .968), (.51, .884), (.497, .802))[j]
            r -= .026*sag
            return (x+r*cos(t), y-sag*(.052 if j==4 else .012), z+r*sin(t))
        with finish("Timber"):
            for k in range(4):
                for j in range(4):
                    p = [fold(k, j), fold(k+1, j), fold(k+1, j+1), fold(k, j+1)]
                    c = "705c4e" if j==3 else ("55475b", "504357", "493d49", "625866")[(k+i+j)%4]
                    if j == 0:
                        c = ("765e69", "614e5b", "5a5363", "766169")[k]
                    face(p, c)
                    face(p[::-1], c, .66)
                    if j in (0,1):
                        edge = [(a,b+.024,d) for a,b,d in p[2:]]
                        face([p[3],p[2],*edge],"342c39")
                        face([p[0],p[1],*edge],c,.91)
        for j in range(4):
            rod(fold(0, j), fold(0, j+1), .014, "796348", 5)
        px, py, pz = fold(0, 4)
        strip((px, py-.119, pz), (px, py, pz), brass,
              [(0, .021), (.38, .043), (1, .009)], 6)
    ring(x, 1.484, z, .046, .194, brass)
    strip((x,1.425,z),(x,1.59,z),brass,[(0,.114),(.57,.066),(1,.128)],10)
    with finish("Glow"):
        bead(x, 1.686, z, .126, "e3add1")
    for i in range(5):
        a = i*tau/5
        p=(x+.169*cos(a),1.757,z+.169*sin(a))
        rod((x+.117*cos(a),1.565,z+.117*sin(a)),p,.018,iron,5)
        rod(p,(x,1.966,z),.018,iron,5)
    hoop(lambda a:(x+.167*cos(a),1.711,z+.167*sin(a)),.015,iron,10)
    ring(x,1.922,z,.04,.074,"81623f",6)
    for u, v in [(.479, -.385), (-.451, .484)]:
        footing(u, v, .303, 9)
        strip((u, .036, v), (u, .365, v), pick(m.granite),
              [(0, .247), (.26, .242), (.398, .136), (.74, .11), (1, .198)], 8)
        ring(u, .33, v, .207, .052, brass)
        for i in range(8):
            a = tau*i/8
            strip((u+.107*cos(a), .334, v+.107*sin(a)), (u+.208*cos(a), .547, v+.208*sin(a)),
                  pick(("664467", "795663", "443245")), [(0, .061), (.524, .087), (1, .007)], 6)
        ring(u,.403,v,.13,.057,iron)
        ring(u,.439,v,.112,.031,brass)
        with finish("Glow"):
            bead(u, .473, v, .065, "574662")
        for i in range(4):
            t = i*tau/4
            beam((u+.108*cos(t), .44, v+.108*sin(t)),
                 (u+.071*cos(t), .55, v+.071*sin(t)), .026, brass)
    dream_seat(.397, .405)



def dial(x, z, star):
    """Sunken bronze lines and a kerb of uneven radial paving stones."""
    ring(x,.015,z,.354,.086,"544f48",16)
    inner = .27 if star else .198
    ring(x,.093,z,inner+.014,.037,"59545c" if star else "4d574b",16)
    if not star:
        ring(x,.111,z,inner-.016,.028,"80735f",16)
    for i in range(16):
        a,b = (i+.027)*tau/16,(i+.972)*tau/16
        y = rand(.137,.16) if star else rand(.164,.209)
        outer = .364 if star else rand(.328,.411)
        def rim(hi):
            return [(x+cos(t)*r,hi,z+sin(t)*r)
                    for t,r in [(a,inner),(b,inner),(b,outer),(a,outer)]]
        cap, foot = rim(y),rim(.037)
        tint = pick(m.granite if star else m.limestone)
        face(cap,tint)
        for j in range(4):
            face([foot[j-1],foot[j],cap[j],cap[j-1]],tint,.81)
        if star:
            # Cut the compass rays into the paving. Each sector slopes
            # towards the incision, whose pale eastern bevel picks up light.
            def notch(j):
                length = .048 if j%2 else .194 if j%4==0 else .115
                t = j*tau/16
                return x+length*cos(t), .143, z+length*sin(t)
            p,q = notch(i),notch(i+1)
            face([p,q,cap[1],cap[0]],"796f64")
            face([(x,.131,z),q,p],"ae9873" if i%2 else "3e3735")
        if not star:
            radius = .086 if i%4==0 else .127
            beam((x+radius*cos(a),.139,z+radius*sin(a)),
                 (x+.18*cos(a),.139,z+.18*sin(a)), .016,iron)
            if i in (0,1,6,9,10,11,14):
                with finish("Earth"):
                    m.rubble(x+.34*cos(a),.027,z+.34*sin(a),.074,rand(.082,.154),pick(m.moss))
    if not star:
        beam((x,.143,z+.076),(x,.321,z-.105),.025,"977648")
        beam((x,.148,z-.109),(x,.319,z-.105),.024,iron)


def astronomy(astrologer):
    from site_sacred import armillary

    x, z = -.405, -.398
    # Annex faces the road, clear of the main instrument's line of sight.
    hall(.411, -.496, .869, .632, .661, .236, crow if astrologer else m.slate,
         "867e8c" if astrologer else "ada08a", 1)
    if astrologer:
        gatehouse(.461, crow, arcane=True)
    else:
        door(.498, -.146, .168, .301)
        instrument(.464, .439)
    h = 1.24 if astrologer else 1.057
    watch_drum(x, z, h, crow if astrologer else m.limestone, "c1d9ff" if astrologer else "ffc468")
    if astrologer:
        # A pivoting iron fork grips the meridian at its horizontal axis.
        ring(x, h+.018, z, .411, .075, crow[0])
        ring(x, h+.081, z, .193, .129, iron)
        armillary(x, h+.617, z, .36, False)
        with finish("Alloy"):
            for s in (-1,1):
                axle = (x+s*.408,h+.617,z)
                beam((x+s*.119,h+.103,z),(x+s*.304,h+.336,z),.075,"526961")
                beam((x+s*.304,h+.323,z),axle,.064,iron)
                beam((x+s*.163,h+.164,z+.112),axle,.039,"4a4645")
                rod((x+s*.328,h+.617,z),axle,.069,"776952",8)
                rod(axle,(x+s*.462,h+.617,z),.041,"9c8b73",6)
            ring(x,h+.153,z,.229,.059,"426661",12)
        dial(x,.476,True)
    else:
        # Standing seams between hammer-formed copper plates.
        profile = [(0, .453), (.156, .443), (.297, .373), (.398, .252), (.459, .124)]
        for i in range(16):
            def plate(j, p):
                y, r = p
                a = j*tau/16
                return x+r*cos(a), h+y, z+r*sin(a)
            with finish("Alloy"):
                patina = pick(("3e7777", "416768", "3c5b62", "41716b"))
                for a, b in zip(profile, profile[1:]):
                    face([plate(i, a), plate(i, b), plate(i+1, b), plate(i+1, a)], patina)
                    beam(plate(i, a), plate(i, b), .021, "827055")
        ring(x, h+.439, z, .136, .068, brass)
        # A banded refractor with a recessed blue lens and a dark rim.
        def tube(t):
            return (x+t*1.078, h+.291+t*.596, z+.097*t)
        with finish("Alloy"):
            strip(tube(0), tube(1), "38575a",
                  [(0, .096), (.371, .107), (.384, .136), (.642, .152), (.682, .183), (1, .188)], 12)
            for t, r in ((.304, .134), (.367, .146), (.679, .199), (.91, .21), (.996, .211)):
                rod(tube(t), tube(t+.048), r, brass, 12)
            rod(tube(1.043), tube(1.062), .171, "28282f", 12)
            rod(tube(1.06), tube(1.066), .152, "48758d", 12)
        # The tube pivots between two bronze cheeks above a slewing ring.
        with finish("Alloy"):
            ring(x,h+.149,z,.441,.047,"282d29",24)
            ring(x,h+.171,z,.449,.028,"987542",24)
            for s in (-1,1):
                pivot = (x+.37, h+.492, z+.179*s+.032)
                beam((x+.391,h+.165,z+.158*s),pivot,.092,"507368")
                beam((x+.167,h+.26,z+.273*s),pivot,.063,"63553c")
                rod((x+.37,h+.492,z+.105*s+.032),pivot,.093,iron,10)
                rod(pivot,(x+.37,h+.492,z+.228*s+.032),.063,brass,8)
            for j in range(12):
                a = j*tau/12
                ring(x+.411*cos(a),h+.189,z+.411*sin(a),.029,.035,"5e513f",6)
        dial(x,.473,False)


MODELS = {
    "training.learning-stone": learning_stone,
    "training.gazebo": gazebo,
    "training.library": library,
    "training.tree-of-knowledge": knowledge_tree,
    "training.arena": lambda: stadium(False),
    "training.colosseum": lambda: stadium(True),
    "training.dream-teacher": dream_teacher,
    "training.training-grounds": training_grounds,
    "training.marletto-tower": marletto,
    "training.garden-of-revelation": garden,
    "observatory": lambda: astronomy(False),
    "astrologers-tower": lambda: astronomy(True),
    "prison": prison,
}
