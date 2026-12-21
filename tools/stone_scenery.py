"""Assemble forest carvings and fractured castle masonry at tile scale. Y up and +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from farm_scenery import Plot, bark, leaf, radial, vec
from rural_vehicles import beam, dark, oak, rope, turned
from scenery_parts import glb, models, up, write_part

ashlar = vec([.56, .495, .39])
lichen = vec([.32, .39, .115])
bone = vec([.91, .78, .54])
shadow = vec([.042, .027, .018])
slate = vec([.259, .29, .319])
front = vec([0., 0., 1.])


def export(plot, folder, name, cap, texture="tilted_slate"):
    doc, _ = glb["read_glb"]((models / f"obstacle_{texture}.glb").read_bytes())
    doc["materials"][0]["name"] = "Weathered stone"
    write_part(plot, folder, name, cap, "Eternal Wars weathered scenery", doc)


def block(p, x, y, z, width, height, depth, colour, turn=0, lean=0):
    """Quarried stone with clipped corners, a chipped top edge and a darker bed joint."""
    r = p.rng
    c, s = cos(turn), sin(turn)
    shade = colour*r.uniform(.74, 1.12)
    dx, dz = width*.496, depth*.496
    cut = min(dx, dz)*r.uniform(.12, .39)
    corners = [(-dx, -dz+cut), (-dx+cut, -dz), (dx-cut, -dz), (dx, -dz+cut),
               (dx, dz-cut), (dx-cut, dz), (-dx+cut, dz), (-dx, dz-cut)]
    rings = []
    for h, fit, value in ((0, 1, .61), (.87, 1, 1), (.995, .94, 1.14)):
        ring = [vec([x+fit*(a*c+b*s)+lean*h, y+h*height, z+fit*(b*c-a*s)]) for a, b in corners]
        if rings:
            for i in range(8):
                p.face([rings[-1][i-1], ring[i-1], ring[i], rings[-1][i]], shade*value)
        rings.append(ring)
    for i in range(2, 8):
        p.face([ring[0], ring[i], ring[i-1]], shade*1.1)


def debris(p, x, z, radius, count, colour=ashlar):
    for i in range(count):
        size = p.rng.uniform(.035, .135)
        centre = vec([x, size*.41, z])+radial(i*2.4)*radius*p.rng.random()
        p.tuft(centre, vec([size, size*.73, size*.81]), colour*p.rng.uniform(.61, 1.16), 5, 2, .26)


def vine(p, x, y, z, length):
    origin = vec([x, y, z])
    for i in range(length):
        end = origin+vec([p.rng.uniform(-.041, .041), -.083, .004])
        p.stem(origin, end, .014, bark, 4)
        p.tuft(end+vec([.047*(-1)**i, .026, 0]), [.083, .071, .053], leaf*p.rng.uniform(.7, 1.35), 5, 2)
        origin = end


def carving(p, kind):
    """A sacred pole with paint, a carved face and contrasting eye sockets."""
    owl, stag = kind == "owl", kind == "stag"
    wood = oak*1.72 if not owl else slate*1.16
    turned(p, vec([0., 0., 0.]), up,
           [(0, .31), (.174, .265), (.219, .198), (.701, .16), (.83, .231), (1.29, .242), (1.36, .165)],
           wood, 10, True)
    for y, r in ((.215, .212), (.328, .203), (.716, .187), (.794, .241)):
        p.hoop(vec([0., y, 0.]), r, .026, rope if y < .75 else dark, 12)
    for side in (-1, 1):
        for i in range(3):
            beam(p, (0, .38+.103*i, .202), (side*.132, .48+.103*i, .17), .029, .042, bone)
        eye = vec([side*.123, 1.136, .214])
        turned(p, eye, front, [(-.041, .138), (.032, .122), (.065, .085)], bone, 9, True)
        turned(p, eye, front, [(.063, .073), (.078, .064)], shadow, 8, True)
        beam(p, (0, 1.2, .263), (side*.321, 1.393, .103), .093, .086, wood*1.38)
        if stag:
            # Swept beam and forward tines.
            points = [vec([side*x, y, z]) for x, y, z in
                      ((.162, 1.26, -.022), (.356, 1.52, -.08), (.623, 1.685, -.203), (.72, 1.92, -.287))]
            for i, (a, b) in enumerate(zip(points, points[1:])):
                p.stem(a, b, .067-.016*i, bone, 7, .049-.016*i)
                tip = (a+b)*.5+vec([-.051*side, .31, .144])
                p.stem((a+b)*.5, tip, .043, bone, 6, .006, True)
        elif owl:
            for i in range(5):
                p.stem((side*(.21+.047*i), .926, .036), (side*(.171+.032*i), .31+.077*i, .139),
                       .1, wood*(.78+.12*i), 6, .022, True)
        else:
            p.stem((side*.21, 1.06, .029), (side*.28, 1.06, .097), .099, rope, 6, .08, True)
    if stag:
        p.tuft((0, .942, .31), [.135, .166, .212], wood*1.2, 8, 4, .024)
        p.tuft((0, .892, .498), [.111, .067, .055], shadow)
    else:
        p.stem((0, 1.147, .283), (0, .919, .356), .107, rope if owl else bone, 4, .016, True)
    if kind == "ancestor":
        for i in range(-2, 3):
            p.stem((.068*i, 1.3, 0), (.119*i, 1.711-.087*abs(i), -.033), .066,
                   vec([.58, .116, .025]), 5, .012, True)


def idol(p, kind):
    if kind == "ancestors":
        for x, z, size, angle in ((0, -.26, 1, 0), (-.443, .107, .69, .37), (.43, .127, .61, -.32)):
            pole = Plot(kind)
            carving(pole, "ancestor")
            p.add(pole, vec([x, 0, z]), size, angle)
    else:
        carving(p, kind)
    for i in range(10):
        pos = radial(tau*i/10)*.562
        block(p, pos[0], 0, pos[2], .277, p.rng.uniform(.095, .226), .213,
              ashlar if i%3 else lichen, -tau*i/10)
        if i%2:
            p.tuft(pos*.77+up*.117, [.161, .123, .144], leaf, 6, 3, .225)
    debris(p, 0, 0, .616, 14)


def curtain(p, heights, x, z, width, course, depth, colour, angle=0, lean=0):
    """Stagger half courses without filling in the missing upper blocks."""
    for j in range(max(heights)):
        for i, h in enumerate(heights):
            if j >= h:
                continue
            w = width
            offset = i*width
            if j%2:
                left = -.5 if i and heights[i-1] > j else 0
                right = -.5 if i+1 < len(heights) and heights[i+1] > j else 0
                w *= 1+right-left
                offset += width*(left+right)*.5
            block(p, x+offset*cos(angle)+lean*j, j*course, z-offset*sin(angle),
                  w, course, depth, colour if j else colour*.66, angle, lean)


def rampart(p, kind):
    if kind == "corner":
        curtain(p, [7, 6, 5, 3, 2], -.552, -.517, .275, .174, .36, ashlar)
        curtain(p, [6, 5, 4, 2], -.552, -.199, .281, .174, .36, ashlar, -tau/4)
        vine(p, -.355, .853, -.311, 8)
        debris(p, .191, .201, .436, 28)
        return
    leaning = kind == "leaning"
    heights = [6, 5, 5, 3, 4, 5, 6, 4] if leaning else [7, 5, 3, 1, 1, 2, 4, 6]
    curtain(p, heights, -1.037, 0, .292, .182, .426, slate if leaning else ashlar, lean=.032 if leaning else 0)
    for j in range(-3, 4):
        debris(p, j*.327, .116*(-1)**j, .094, 4)
    if leaning:
        for x in (-.64, .619):
            beam(p, (x-.433, .034, .271), (x, .826, .215), .095, .092, bark)
    else:
        vine(p, -.941, .906, .221, 8)


def donjon(p):
    for course in range(9):
        for i in range(12):
            if course >= [5, 3, 1, 2, 4, 6, 7, 9, 8, 7, 6, 5][i] or (course in (4, 5) and i == 9):
                continue
            angle = tau*(i+.33*(course%2))/12
            at = radial(angle)*(.853 if course == 0 else .798)
            block(p, at[0], course*.208, at[2], .353 if course == 0 else .294,
                  .208, .433, ashlar, -angle)
    for i in range(-1, 2):
        beam(p, (-.79, 1.02, .13*i), (.488, .08, .23*i+.351), .107, .119, bark)
    vine(p, -.699, 1.207, .642, 11)
    debris(p, .144, .365, .703, 44)


def gatehouse(p):
    for side in (-1, 1):
        tower = Plot(side)
        for j in range(8 if side < 0 else 5):
            for i in range(2):
                block(tower, .168*(2*i-1), j*.207, 0, .335, .207, .821, ashlar, 0)
        for i in range(3 if side < 0 else 1):
            block(tower, -.229+.222*i, 1.654 if side < 0 else 1.032, .276, .194, .205, .276, slate)
        p.add(tower, vec([side*.826, 0, -.12]))
        curtain(p, [5, 4, 2], side*.811, .383, .265, .172, .29, ashlar, -tau/4)
    # Radial voussoirs span the buried threshold.
    for i in range(11):
        a, b = i*tau/22, (i+.985)*tau/22
        def ends(t):
            return [vec([r*cos(t), .785+r*sin(t), z]) for r, z in
                    ((.474, -.301), (.722, -.301), (.722, .104), (.474, .104))]
        u, v = ends(a), ends(b)
        for j in range(4):
            p.face([u[j-1], v[j-1], v[j], u[j]], bone*(.72+.24*(i%2)))
    for i in range(-2, 3):
        beam(p, (.17*i, .05, -.13), (.17*i, 1.263-.04*abs(i), -.13), .082, .084, dark)
    for y in (.305, .715):
        beam(p, (-.512, y, -.07), (.517, y, -.07), .062, .081, bark)
    debris(p, 0, .357, .628, 48)


def hall(p):
    curtain(p, [7, 6, 3, 4, 6, 7, 6], -.932, -.823, .314, .204, .348, slate)
    for side in (-1, 1):
        curtain(p, [6, 5, 2, 4, 3, 2], side*.934, -.504, .279, .204, .338, ashlar, -tau/4)
        vine(p, .927*side, 1.01, -.065, 9)
    for i in range(6):
        beam(p, (-.891, .108, -.518+i*.269), (.884, .107, -.516+i*.27), .244, .058, oak*.81)
    for i in range(3):
        beam(p, (-.943, 1.192-.115*i, -.487+.122*i), (.428, .176, .542+.161*i), .083, .117, bark)
    debris(p, .22, .71, .359, 26)


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for kind in ("stag", "owl", "ancestors", "breach", "leaning", "corner", "donjon", "hall", "gatehouse"):
        p = Plot("remnant_"+kind)
        if kind in ("stag", "owl", "ancestors"):
            idol(p, kind)
        elif kind in ("breach", "leaning", "corner"):
            rampart(p, kind)
        else:
            {"donjon": donjon, "hall": hall, "gatehouse": gatehouse}[kind](p)
        export(p, folder, "remnant_"+kind, 10000 if kind in ("donjon", "hall", "gatehouse") else 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
