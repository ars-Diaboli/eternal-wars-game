"""Shared roadside services. Keep the centre of the forecourt open for the old walk-on approach."""
from math import cos, sin, tau

from site_art import (
    bark, barrel, beam, box, brass, coal, face, finish, iron, m, oak, pick,
    post, rand, rod, stone, strip, table, timber, wood,
)
from site_village import ashlar_stack, door, hall, lamp


def apron():
    with finish("Earth"):
        for x, z, radius, length in [(0, -.485, 1.21, .456), (-.866, .366, .365, .536),
                                      (.87, .353, .347, .523)]:
            strip((x, 0, z), (x, .056, z), "544638", [(0, radius), (1, .918*radius)],
                  14, tau/28, .024, length/radius)
        for side in (-1, 1):
            for i in range(20):
                x = side*rand(.614, 1.168)
                z = rand(.788, .862) if i < 9 else rand(-.795, .73)
                if i >= 9:
                    x = side*rand(1.09, 1.173)
                m.rubble(x, .014, z, rand(.044, .079), rand(.073, .147), pick(m.moss+m.granite))
    for side in (-1, 1):
        for j in range(7):
            box(side*.845, .037, .016+j*.113, .633, .051, .109, pick((oak, post, timber)), .023)
    for i in range(5):
        box(rand(-.036, .036), .001, .021+.186*i, .632, .069-.006*i, .176, pick(m.granite), .023)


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


def tavern():
    from site_gothic import creeper

    apron()
    tiles = ("333d40", "394548", "4c5654", "465053", "575854")
    hall(0, -.505, 2.213, .663, 1.054, .607, tiles, "97836c", 5)
    door(.136, -.16, .205, .415)
    ashlar_stack(-.817, -.535, 1.919, .227)
    # Jettied upper room with a steep tiled gable facing the road.
    for side in (-1, 1):
        x = .17+side*.37
        beam((x, .38, -.158), (x, .731, -.044), .068, post)
        beam((x, .718, -.037), (x, .718, -.524), .077, wood)
        for i in range(5):
            box(x, .712+.092*i, -.283, .056, .087, .453, pick((wood, timber, post)))
        beam((x, 1.112, -.042), (.17, 1.629, -.042), .081, bark)
        for j in range(5):
            z = -.132-j*.119
            beam((x+.056*side, 1.062, z), (.17, 1.651, z), .062, pick(tiles), 2.01)
        box(x, .681, -.042, .066, .448, .086, bark)
    face([(-.2, 1.086, -.065), (.54, 1.086, -.065), (.17, 1.622, -.065)], "b09c7f")
    box(.17, .699, -.097, .728, .412, .067, "94745b")
    box(.17, 1.073, -.028, .763, .05, .065, post)
    for i in range(-1, 2):
        lamp(.17+.195*i, .787, -.062, .153, .243)
    beam((.17, 1.106, -.031), (.17, 1.607, -.031), .062, post)
    for x in (-1.107, 1.107):
        creeper(x, .998, -.148, .427)
    # Wrought bracket and a tankard cut from copper, visible over the yard.
    x = -.876
    tun(x)
    box(-1.143, .088, .487, .066, 1.379, .078, bark)
    beam((-1.143, 1.39, .487), (-.603, 1.39, .487), .058, timber)
    beam((-1.143, 1.093, .487), (-.918, 1.391, .487), .041, wood)
    for s in (-1, 1):
        rod((x+s*.093, 1.19, .487), (x+s*.093, 1.391, .487), .012, iron, 6)
    strip((x, .907, .487), (x, 1.216, .487), "af6632",
          [(0, .138), (.16, .142), (1, .117)], 12)
    for y, r in ((.923, .148), (1.157, .13)):
        rod((x, y, .487), (x, y+.029, .487), r, brass, 12)
    def handle(t):
        return x+.111+.11*sin(t), 1.051+.095*cos(t), .487
    for i in range(8):
        rod(handle(i*tau/16), handle((i+1)*tau/16), .021, brass, 6)
    table(.867, .518, .596, .302, .306)
    for a in (.744, 1.016):
        rod((a, .339, .514), (a, .449, .514), .044, oak)
        rod((a, .444, .514), (a, .457, .514), .045, "cfb27a")
        box(a, .087, .746, .076, .124, .082, bark)
    box(.874, .208, .746, .544, .052, .123, wood)
    barrel(.96, .164, .122, .089)


def canvas(x, z, w, d, y, rise, palette):
    """Catenary along the ridge rope, with sewn panels, shallow folds and a torn hem."""
    for s in (-1, 1):
        for t in (-1, 1):
            a, b = x+s*(w*.5-.045), z+t*(d*.5-.055)
            box(a, .056, b, .053, y+.012, .056, post)
            beam((a, y-.223, b), (a-s*.173, y, b), .039, timber)
        box(x, y-.037, z+s*(d*.5-.055), w, .054, .049, wood)
        for i in range(12):
            tint = palette[i//2 % len(palette)]
            def point(u, v, hem=0):
                return (x+w*(u/12-.5), y+rise*(1-v)**1.43-.063*sin(tau*u/24)
                        +.011*cos(tau*u/2)-hem, z+s*d*v*.5)
            for j in range(4):
                a, b = j*.25, (j+1)*.25
                patch = [point(i, a), point(i, b), point(i+1, b), point(i+1, a)]
                face(patch[::s], tint)
                face(patch[::-s], tint, .65)
            drop = rand(.068, .102)
            face([point(i, 1), point(i, 1, drop), point(i+1, 1, drop+.018), point(i+1, 1)][::s], tint)
        beam((x+s*(w*.5-.045), y, z-d*.46), (x+s*(w*.5-.045), y+rise, z), .041, wood)
        beam((x+s*(w*.5-.045), y, z+d*.46), (x+s*(w*.5-.045), y+rise, z), .041, wood)


def marketplace():
    from site_architecture import lantern

    apron()
    # Broad cloth hall, smaller lean stalls and a balance on the ridge.
    canvas(0, -.481, 2.368, .856, 1.041, .34, ("a66032", "bf965a", "99422b"))
    for s in (-1, 1):
        x = s*.858
        canvas(x, .261, .681, .632, .859, .227,
               ("74372b", "8e4031", "c6ab7c") if s < 0 else ("305357", "416662", "b39a69"))
        table(x, .562, .626, .419, .319)
        lantern(.683*s, .746, .612, .068, "ffb253")
        beam((s*1.152, .831, .523), (s*.683, .831, .612), .032, wood)
        for i in range(3):
            barrel(s*(.446+i*.264), -.39, .124, .071)
        box(x, .352, .562, .592, .048, .331, bark)
        for t in (-1, 1):
            box(x, .383, .562+.15*t, .601, .103, .023, wood)
            box(x+.287*t, .383, .562, .028, .109, .325, wood)
        if s < 0:
            for j in range(3):
                for i in range(6):
                    a, b = x+(i-2.5)*.084, .562+(j-1)*.087
                    stone(a, .394, b, .053, rand(.104, .138), pick(("a84929", "cd7029", "8d3926", "ac8b38")), n=6)
        else:
            for i in range(5):
                a = x+(i-2)*.103
                rod((a, .476, .432), (a, .476, .698), .058, pick(("426569", "9e6937", "784045")), 9)
                rod((a, .476, .552), (a, .476, .584), .061, "c4a982", 9)
        barrel(s*.953, -.735, .147, .062)
    for j in range(4):
        box(0, .302+.176*j, -.841, 2.226, .162, .068, pick((bark, post, wood)))
    for i in range(5):
        a = (i-2)*.417
        box(a, .047, -.763, .065, 1.116, .072, bark)
        beam((a, .928, -.76), (a, 1.324, -.456), .042, timber)
    rod((0, .02, -.38), (0, 1.956, -.38), .055, post, 10)
    rod((0, 1.31, -.38), (0, 1.925, -.38), .069, brass, 10)
    beam((-.573, 1.812, -.38), (.573, 1.744, -.38), .051, brass)
    for s in (-1, 1):
        x = .473*s
        y = 1.529-.028*s
        strip((x, y-.063, -.38), (x, y, -.38), "b48035", [(0, .058), (1, .159)], 12)
        for i in range(3):
            a = tau*i/3
            rod((x+.15*cos(a), y, -.38+.15*sin(a)), (x, y+.251, -.38), .009, brass, 5)
        rod((x, y, -.38), (x, y+.018, -.38), .16, brass, 12)


MODELS = {"tavern": tavern, "marketplace": marketplace}
