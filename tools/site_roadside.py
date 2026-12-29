"""Two roadside trades. The customer's counter or tavern stoop faces the south-east cell."""
from math import cos, sin, tau

import numpy as np

from site_art import (
    bark, barrel, beam, box, brass, coal, face, finish, iron, m, oak, pick,
    post, rand, rod, stone, strip, table, timber, wood,
)
from site_village import ashlar_stack, door, hall, lamp


def apron():
    """Split deck on a battered foundation, with a damp broken edge against the road."""
    with finish("Earth"):
        for s in (-1, 1):
            strip((s*.415, 0, 0), (s*.415, .056, 0), "544638",
                  [(0, .557), (1, .515)], 16, tau/32, .018, 1.755)
            for i in range(14):
                x = s*rand(.786, .882)
                z = rand(-.814, .803)
                if i < 6:
                    x = rand(-.82, -.1) if s < 0 else rand(.746, .855)
                    z = rand(.779, .866)
                m.rubble(x, 0, z, rand(.044, .079), rand(.073, .147), pick(m.moss+m.granite))
    for j in range(8):
        for s in (-1, 1):
            box(s*.423, .034, .02+j*.112, .838, .045, .106, pick((oak, post, timber)), .023)
    for j in range(2):
        for i in range(3):
            box(.171+i*.205, 0, .745+j*.144, .201, .137-j*.058, .143,
                pick(m.granite), .028)



def tun(x):
    """Stave-built brewers' tun in a timber cradle."""
    for side in (-1, 1):
        box(x+side*.189, .087, .358, .095, .147, .683, bark)
    def stave(j, z, r):
        return x+sin(tau*j/16)*r, .417+r*cos(tau*j/16), z

    profile = [(.023, .229), (.169, .259), (.335, .271), (.537, .256), (.686, .229)]
    with finish("Timber"):
        for j in range(16):
            tint = pick((timber, "714634", "835338", post))
            for a, b in zip(profile, profile[1:]):
                face([stave(j, *a), stave(j, *b), stave(j+1, *b), stave(j+1, *a)], tint)
    rod((x, .417, .024), (x, .417, .691), .227, post, 16)
    for z, r in ((.05, .248), (.183, .268), (.452, .273), (.609, .252)):
        rod((x, .417, z), (x, .417, z+.034), r, iron, 16)
    for j in range(-3, 4):
        h = (.216**2-(.058*j)**2)**.5
        box(x+.058*j, .417-h, .695, .055, h*2, .02, pick((oak, wood, timber)))
    rod((x, .356, .691), (x, .356, .798), .038, brass)
    rod((x, .307, .788), (x, .415, .788), .019, brass)


def taproom(tiles):
    """Jettied cross wing. Its lower stone porch fills the projecting half of the inn."""
    from site_gothic import creeper

    x = .362
    box(x, .063, .282, .757, .701, .647, "988168")
    m.wall(-.016, .593, .75, 2)
    door(x, .614, .197, .445)
    # Thick projecting sill with knee braces under the upstairs window.
    box(x, .711, .335, .879, .101, .755, bark)
    box(x, .803, .342, .819, .377, .72, "b69b76")
    for s in (-1, 1):
        a = x+s*.377
        box(a, .153, .59, .079, .567, .105, post)
        beam((a, .496, .598), (a, .728, .725), .071, timber)
        box(x+s*.405, .731, .687, .073, .475, .087, bark)
        box(a, .199, .309, .044, .074, .601, post)
        beam((a, .216, .09), (a, .702, .57), .058, wood)
        for i in range(5):
            box(x+s*.413, .795+.078*i, .329, .053, .074, .701, pick((post, timber, wood)))
        beam((x+s*.419, 1.157, .704), (x, 1.705, .704), .078, bark)
        beam((x+s*.322, 1.166, .712), (x, 1.398, .712), .047, post)
    face([(x-.416, 1.155, .681), (x+.416, 1.155, .681), (x, 1.699, .681)], "b09c7f")
    for i in range(-1, 2):
        lamp(x+.206*i, .855, .698, .162, .236)
    box(x, 1.129, .694, .905, .063, .09, post)
    box(x, 1.145, .71, .052, .552, .059, bark)
    # Lay the courses perpendicular to those of the long hall.
    start = len(m.faces)
    m.roof(0, 0, 1.013, .987, 1.142, .61, tiles)
    turn = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]])
    for vertices, _, _ in m.faces[start:]:
        vertices[:] = vertices @ turn + (x, 0, .266)
    # Lead valleys where the two roof slopes meet.
    for s in (-1, 1):
        beam((x+.25*s, 1.443, -.204), (x+.478*s, 1.163, .042), .048, iron)
        for i in range(3):
            a = x+s*(.097+.081*i)
            box(a, 1.174, .688, .027, .422-.106*i, .044, post)
        for z in (.115, .499):
            rod((x+s*.399, .745, z), (x+s*.456, .745, z), .025, iron, 6)
    creeper(.78, 1.109, .713, .616)
    creeper(-.837, 1.013, .033, .52)


def tavern():
    from site_architecture import lancet

    apron()
    tiles = ("333d40", "394548", "4c5654", "465053", "575854")
    hall(0, -.426, 1.666, .85, 1.096, .602, tiles, "97836c", 5)
    ashlar_stack(-.595, -.462, 1.947, .22)
    taproom(tiles)
    # Small leaded side windows above a weathered stone footing.
    for side in (-1, 1):
        x = side*.834
        m.wall(x, -.825, .784, 2, along_z=True)
        for z in (-.712, -.14):
            lancet(x, .368, z, .164, .295, "efb66a", side*tau/4)
            box(x, .345, z, .107, .042, .202, wood)
            box(x+side*.022, .399, z, .024, .224, .019, iron)
    # A narrow brewers' bench between the great cask and the porch.
    table(-.172, .448, .239, .534, .299)
    for z in (.325, .548):
        rod((-.181, .332, z), (-.181, .452, z), .055, oak)
        rod((-.181, .445, z), (-.181, .459, z), .055, "d4be91")
    # Wrought bracket and a tankard cut from copper, visible over the yard.
    x = -.596
    tun(x)
    box(-.885, .066, .487, .066, 1.379, .078, bark)
    beam((-.885, 1.39, .487), (-.32, 1.39, .487), .058, timber)
    beam((-.885, 1.093, .487), (-.662, 1.391, .487), .041, wood)
    for s in (-1, 1):
        rod((x+s*.093, 1.19, .487), (x+s*.093, 1.391, .487), .012, iron, 6)
    strip((x, .907, .487), (x, 1.216, .487), "af6632",
          [(0, .138), (.16, .142), (1, .117)], 12)
    for y, r in ((.923, .148), (1.157, .13)):
        rod((x, y, .487), (x, y+.029, .487), r, brass, 12)
    rod((x, 1.214, .487), (x, 1.222, .487), .101, coal, 12)
    def handle(t):
        return x+.111+.11*sin(t), 1.051+.095*cos(t), .487
    for i in range(8):
        rod(handle(i*tau/16), handle((i+1)*tau/16), .021, brass, 6)


def canvas(x, z, w, d, y, rise, palette):
    """Catenary along the ridge rope, with sewn panels, shallow folds and a torn hem."""
    for s in (-1, 1):
        for t in (-1, 1):
            a, b = x+s*(w*.5-.045), z+t*(d*.5-.055)
            box(a, .056, b, .053, y-.112+.034*s, .056, post)
            beam((a, y-.261+.034*s, b), (a-s*.173, y-.066, b), .039, timber)
        box(x, y-.124, z+s*(d*.5-.055), w, .054, .049, wood)
        for i in range(12):
            tint = palette[i//2 % len(palette)]
            def point(u, v, hem=0):
                sag = (.13 if x > 0 else .069)*sin(tau*u/24)
                return (x+w*(u/12-.5), y+rise*(1-v)**1.43-sag
                        +.011*cos(tau*u/2)-hem+.034*(u/6-1), z+s*d*v*.5)
            for j in range(4):
                a, b = j*.25, (j+1)*.25
                patch = [point(i, a), point(i, b), point(i+1, b), point(i+1, a)]
                face(patch[::s], tint)
                face(patch[::-s], tint, .65)
                if i in (2, 4, 6, 8, 10):
                    seam = [point(i, a, -.004), point(i, b, -.004),
                            point(i+.105, b, -.004), point(i+.105, a, -.004)]
                    face(seam[::s], "594335")
            drop = rand(.068, .102)
            face([point(i, 1), point(i, 1, drop), point(i+1, 1, drop+.018), point(i+1, 1)][::s], tint)
        beam((x+s*(w*.5-.045), y-.062, z-d*.46), (x+s*(w*.5-.045), y+rise-.073, z), .041, wood)
        beam((x+s*(w*.5-.045), y-.062, z+d*.46), (x+s*(w*.5-.045), y+rise-.073, z), .041, wood)


def counting_house():
    """Timber counting desk with shuttered stalls and a rack of dyed cloth."""
    for s in (-1, 1):
        for j in range(6):
            box(s*.437, .081+j*.148, -.805, .86, .145, .058, pick((bark, post, wood, timber)))
        for x in (.035, .851):
            box(x*s, .047, -.758, .065, .991, .072, bark)
        beam((s*.062, .233, -.763), (s*.821, .979, -.763), .043, timber)
        beam((s*.858, .928, -.76), (s*.858, 1.325, -.395), .049, post)
        for j in range(5):
            box(s*.843, .09+j*.12, -.424, .058, .111, .676, pick((post, timber, wood)))
        beam((s*.851, .079, -.074), (s*.851, .61, -.729), .047, bark)
    # A sagging array of merchant's wares along the rear beam.
    beam((-.811, .988, -.633), (.813, .988, -.633), .036, brass)
    for i, tint in enumerate(("9b4635", "c79c63", "475553", "905034", "42615f", "b3936a", "776477")):
        x = -.637+.212*i
        drop = rand(.29, .484)
        for j in range(5):
            a = x+(j-2.5)*.039
            b = -.635+.034*(j%2)
            c = -.635+.034*((j+1)%2)
            face([(a, .987-drop, b+.061), (a+.039, .987-drop, c+.061),
                  (a+.039, .987, c), (a, .987, b)], tint, rand(.78, 1.19))
    table(0, -.289, 1.422, .411, .389)
    for s in (-1, 1):
        for j in range(3):
            x = s*(.166+j*.201)
            z = rand(-.312, -.243)
            y = rand(.585, .73)
            strip((x, .41, z), (x, y, z), pick(("af7952", "6e4937", "82786a")),
                  [(0, .057), (.16, .076), (.66, .087), (.83, .052), (1, .049)], 9)
            rod((x, y-.014, z), (x, y+.014, z), .055, brass, 9)
            rod((x, y+.011, z), (x, y+.015, z), .041, coal, 9)


def marketplace():
    from site_architecture import lantern

    apron()
    counting_house()
    canvas(0, -.395, 1.844, .985, 1.063, .39, ("8a5133", "a4885b", "7c3526"))
    # Project the covered counters into both forward cells. Raise the buyer's side.
    for s in (-1, 1):
        x = s*.481
        canvas(x, .455, .862, .668, .894+.069*s, .227,
               ("74372b", "8e4031", "c6ab7c") if s < 0 else ("305357", "416662", "b39a69"))
        table(x, .573, .691, .419, .337)
        lantern(.236*s, .702, .789, .068, "ffb253")
        beam((s*.889, .701+.069*s, .717), (s*.21, .749+.069*s, .793), .032, wood)
        for j in range(3):
            box(x, .087+.084*j, .774, .642, .082, .041, pick((timber, wood, post)))
        for t in (-1, 1):
            a = x+.251*t
            box(a, .081, .795, .036, .273, .033, bark)
            for h in (.128, .284):
                rod((a, h, .804), (a, h, .824), .013, iron, 5)
        box(x, .361, .569, .681, .048, .331, bark)
        for t in (-1, 1):
            box(x, .393, .569+.15*t, .68, .103, .023, wood)
            box(x+.324*t, .393, .569, .028, .109, .325, wood)
        if s < 0:
            for j in range(3):
                for i in range(6):
                    a, b = x+(i-2.5)*.097, .57+(j-1)*.087
                    stone(a, .399, b, .053, rand(.104, .138), pick(("a84929", "cd7029", "8d3926", "ac8b38")), n=6)
        else:
            for i in range(5):
                a = x+(i-2)*.119
                rod((a, .484, .432), (a, .484, .698), .058, pick(("426569", "9e6937", "784045")), 9)
                rod((a, .484, .552), (a, .484, .584), .061, "c4a982", 9)
            for i in range(3):
                rod((x-.133+.133*i, .583, .432), (x-.133+.133*i, .583, .698),
                    .057, pick(("a29170", "775355", "80744b")), 9)
        barrel(x, .172, .142, .073)
        barrel(x+s*.233, .213, .097, .073)
        # Ropes securing the projecting stall roofs to iron rings on the posts.
        for t in (-1, 1):
            a = x+.388*t
            rod((a, .45, .714), (a, .485, .714), .048, iron)
            for i in range(2):
                rod((a+.013*i, .485, .728), (a, .883+.069*s, .765), .008, "b59362", 5)
    # Counterpoised bronze scales over the market ridge.
    rod((0, .02, -.38), (0, 1.956, -.38), .055, post, 10)
    rod((0, 1.31, -.38), (0, 1.925, -.38), .069, brass, 10)
    rod((0, 1.375, -.38), (0, 1.429, -.38), .099, brass, 10)
    beam((-.573, 1.812, -.38), (.573, 1.744, -.38), .051, brass)
    for s in (-1, 1):
        x = .473*s
        y = 1.579-.028*s
        strip((x, y-.063, -.38), (x, y, -.38), "b48035", [(0, .058), (1, .159)], 12)
        for i in range(3):
            a = tau*i/3
            rod((x+.15*cos(a), y, -.38+.15*sin(a)), (x, y+.201, -.38), .009, brass, 5)
        rod((x, y, -.38), (x, y+.018, -.38), .16, brass, 12)
        rod((x, y+.017, -.38), (x, y+.021, -.38), .135, "996431", 12)


MODELS = {"tavern": tavern, "marketplace": marketplace}
