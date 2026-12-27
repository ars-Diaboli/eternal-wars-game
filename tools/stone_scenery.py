"""Assemble forest carvings and fractured castle masonry at tile scale. Y up and +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import Plot, bark, leaf, radial, vec
from rural_vehicles import beam, dark, oak, rope, turned
from scenery_parts import up, write_part

ashlar = vec([.56, .495, .39])
lichen = vec([.32, .39, .115])
bone = vec([.91, .78, .54])
shadow = vec([.042, .027, .018])
slate = vec([.259, .29, .319])
front = vec([0., 0., 1.])


def export(plot, folder, name, cap, texture="tilted_slate"):
    # These assemblies tile a whole stone image. The outcrop meshes now use atlas quadrants.
    maps = [f"obstacle_{texture}_rock_{channel}" for channel in ("albedo", "normal", "orm")]
    finish = dict(name="Weathered stone", normalTexture=dict(index=1, scale=.77), doubleSided=True,
                  pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicFactor=0,
                                            roughnessFactor=1, metallicRoughnessTexture=dict(index=2)))
    doc = dict(asset={}, scene=0, scenes=[], nodes=[], meshes=[], materials=[finish],
               images=[dict(uri=f"textures/{key}.png", name=key) for key in maps],
               textures=[dict(source=i) for i in range(len(maps))])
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
    from landscape_finish import spray
    origin = vec([x, y, z])
    for i in range(length):
        end = origin+vec([p.rng.uniform(-.041, .041), -.083, .004])
        p.stem(origin, end, .014, bark, 4)
        spray(p, end, vec([.81*(-1)**i, -.61, .361]), p.rng.uniform(.101, .211),
              leaf*p.rng.uniform(.69, 1.43), 7)
        origin = end


def carving(p, kind):
    """Hewn heartwood with a split crown, a heavy brow and recessed eyes."""
    stag, owl = kind == "stag", kind == "owl"
    wood = slate*.81 if owl else oak*.94
    turned(p, vec([0., 0., 0.]), up,
           [(0, .282), (.13, .221), (.41, .168), (.674, .142), (.816, .201),
            (1.147, .239), (1.312, .194), (1.374, .166)], wood, 12, True)
    for i in range(13):
        d = radial(i*tau/13)
        p.stem(d*.196+up*.083, d*.143+up*p.rng.uniform(.412, .799),
               .032, wood*p.rng.uniform(.38, .82), 4, .005)
        # Exposed fibres trail away from the split top of the log.
        point = d*.156+up*1.241
        p.stem(point, point+d*.034+up*p.rng.uniform(.132, .371),
               .049, wood*p.rng.uniform(.52, 1.24), 4, .006)
    for i in range(4):
        p.hoop(vec([0, .649+i*.024, 0]), .16+i*.009, .014, rope*.59, 12)
    for side in (-1, 1):
        brow = vec([side*.031, 1.152, .256])
        temple = vec([side*.213, 1.247, .122])
        beam(p, brow, temple, .097, .08, wood*1.19)
        p.stem(temple, (side*.226, .885, .116), .077, wood*.57, 6, .052)
        # Narrow slits beneath the brow, without bright rings or painted pupils.
        beam(p, (side*.034, 1.072, .239), (side*.189, 1.123, .166), .06, .048, shadow)
        beam(p, (side*.044, 1.017, .242), (side*.209, 1.064, .147), .058, .047, wood*1.36)
        for i in range(4):
            start = vec([side*.172, 1.013-.056*i, .171])
            p.stem(start, (.034*side, .793-.028*i, .229), .034, wood*.9, 5, .012)
        if stag:
            points = [vec([side*x, y, z]) for x, y, z in
                      ((.118, 1.298, .016), (.308, 1.472, -.038), (.512, 1.591, -.164),
                       (.643, 1.742, -.195), (.651, 1.917, -.113), (.554, 2.024, .031))]
            for i, (a, b) in enumerate(zip(points, points[1:])):
                radius = .072-.012*i
                p.stem(a, b, radius, bone*.68, 7, radius-.012)
                if i < 4:
                    origin = a*.39+b*.61
                    bend = origin+vec([-.01*side, .143, .096])
                    tip = bend+vec([-.052*side, p.rng.uniform(.071, .219), .044])
                    p.stem(origin, bend, .037, bone*.56, 6, .022)
                    p.stem(bend, tip, .022, bone*.78, 5, .003)
            p.stem((side*.127, 1.137, .085), (side*.412, 1.32, .114),
                   .069, wood, 5, .014)
        elif owl:
            p.stem(temple, (side*.288, 1.544, .074), .097, wood, 5, .009)
            for i in range(9):
                x = side*(.167+.029*i)
                p.stem((x, .913-.007*i*i, .034), (x*.74, .181+.032*i, .139),
                       .076, wood*(.78+.14*(i%3)), 6, .012, True)
        else:
            for i in range(3):
                p.stem((side*(.033+i*.04), .954, .162), (side*.06*i, .537+.063*i, .199),
                       .049, wood*.68, 5, .008)
    if stag:
        p.stem((0, 1.169, .203), (0, .884, .398), .092, wood*1.27, 7, .116, True)
        p.stem((0, .915, .371), (0, .863, .463), .079, wood*.43, 6, .055, True)
    else:
        p.stem((0, 1.147, .239), (0, .929, .32), .062, wood*1.47, 4, .027, True)


def idol(p, kind):
    from landscape_finish import grass, spray

    if kind == "ancestors":
        for x, z, size, angle in ((0, -.26, 1, 0), (-.443, .107, .69, .37), (.43, .127, .61, -.32)):
            pole = Plot(str(x))
            carving(pole, "ancestor")
            p.add(pole, vec([x, 0, z]), size, angle)
    else:
        carving(p, kind)
    for i in range(9):
        d = radial(i*2.4)
        foot = d*p.rng.uniform(.389, .607)
        if i%3:
            block(p, foot[0], 0, foot[2], .211, p.rng.uniform(.096, .175), .198,
                  slate if i%2 else lichen*.51, i, .044)
        p.stem(d*.171+up*.177, foot, .052, bark, 5, .013)
        grass(p, foot, .179, 16)
        if kind != "ancestors" or i%3 == 0:
            for j in range(3):
                spray(p, foot, radial(j*2.4)+up*.96, p.rng.uniform(.143, .284), leaf)
    debris(p, 0, 0, .618, 31, slate)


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


def buttress(p, x, z, height, depth):
    rows = round(height/.168)
    for j in range(rows):
        remaining = 1-j/rows
        block(p, x, j*.168, z+remaining*depth*.46, .148+.106*remaining, .167,
              depth*remaining+.135, slate if j%4 else ashlar, .023, -.008)


def lancet(p, x, y, z, radius):
    """A continuous sill carries both jambs across missing stones below."""
    block(p, x, y-.092, z, 2*radius+.228, .101, .292, slate)
    for side in (-1, 1):
        for i in range(3):
            block(p, x+side*radius, y-.092-(i+1)*.142, z, .191, .146, .234, ashlar)
        for i in range(4):
            block(p, x+side*radius, y+i*.122, z, .106, .119, .181, ashlar)
        for i in range(5):
            a, b = i*.2, (i+1)*.2
            start = (x+side*radius*(1-a*a), y+.484+a*.357, z)
            end = (x+side*radius*(1-b*b), y+.484+b*.357, z)
            beam(p, start, end, .176, .103, slate if i == 4 else ashlar)


def rampart(p, kind):
    if kind == "corner":
        curtain(p, [7, 6, 5, 3, 2], -.552, -.517, .275, .174, .36, ashlar)
        curtain(p, [6, 5, 4, 2], -.552, -.199, .281, .174, .36, ashlar, -tau/4)
        vine(p, -.355, .853, -.311, 8)
        buttress(p, -.471, -.476, 1.072, .469)
        lancet(p, -.113, .749, -.516, .174)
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
            beam(p, (x-.337, .21, .271), (x-.051, .269, .211), .059, .062, oak)
            buttress(p, x+.108, .171, .604, .115)
    else:
        vine(p, -.941, .906, .221, 8)
        for x in (-.934, .987):
            buttress(p, x, .155, .926, .127)
            for i in range(3):
                block(p, x+.097*i, .093*i, -.191, .246, .109, .233, slate, i*.46)


def donjon(p):
    for course in range(9):
        for i in range(12):
            if course >= [5, 3, 1, 2, 4, 6, 7, 9, 8, 7, 6, 5][i] or (course in (4, 5) and i == 9):
                continue
            angle = tau*(i+.33*(course%2))/12
            at = radial(angle)*(.853 if course == 0 else .798)
            block(p, at[0], course*.208, at[2], .353 if course == 0 else .294,
                  .208, .433, ashlar, -angle)
    for i in range(8):
        beam(p, (-.76, 1.018-.079*i, -.391+.083*i), (.512*cos(i), .082, .384+.37*sin(i)),
             .104, .084, bark)
    for i in range(6):
        a = tau*(7+i)/12
        at = radial(a)*.872
        block(p, at[0], .827, at[2], .397, .103, .468, slate, -a)
    buttress(p, -.701, .33, .988, .439)
    vine(p, -.699, 1.207, .642, 11)
    debris(p, .144, .365, .703, 44)


def arch_section(t, outer):
    a = t*tau/6
    r, width, back, front_z = (1.046, .135, .119, .196) if outer else (.941, .193, -.306, .126)
    return [vec([u*cos(a)-.473, .737+u*sin(a), z]) for u, z in
            ((r, back), (r+width, back), (r+width, front_z), (r, front_z))]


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
    for side in (-1, 1):
        buttress(p, side*.976, .238, 1.327 if side < 0 else .884, .374)
        # A fractured outer moulding leaves the main arch locked together.
        for course in range(2):
            for i in range(8):
                if course and side > 0 and i in (3, 4, 7):
                    continue
                u, v = (np.array(arch_section(t/8, course))*[side, 1, 1] for t in (i, i+.981))
                for j in range(4):
                    corners = [u[j-1], v[j-1], v[j], u[j]]
                    p.face(corners[::side], ashlar*p.rng.uniform(.68, 1.13))
                p.face(u[::side], slate)
                p.face(v[::-side], slate)
    block(p, 0, 1.539, -.052, .231, .274, .511, slate)
    for i in range(-2, 3):
        beam(p, (.17*i, .05, -.13), (.17*i, 1.566-.221*abs(i), -.13), .082, .084, dark)
    for y in (.305, .715):
        beam(p, (-.512, y, -.07), (.517, y, -.07), .062, .081, bark)
    for x in (-.811, .824):
        for i in range(5):
            p.box(x, .247+i*.094, .294, .081, .093, .045, shadow)
    debris(p, 0, .357, .628, 48)


def hall(p):
    curtain(p, [7, 6, 3, 4, 6, 7, 6], -.932, -.823, .314, .204, .348, slate)
    for side in (-1, 1):
        curtain(p, [6, 5, 2, 4, 3, 2], side*.934, -.504, .279, .204, .338, ashlar, -tau/4)
        vine(p, .927*side, 1.01, -.065, 9)
    for x in (-.497, .483):
        lancet(p, x, 1.116 if x < 0 else 1.218, -.813, .189)
        buttress(p, x, -.685, 1.084, .231)
    for i in range(12):
        beam(p, (-.891, .108, -.518+i*.135), (.884-.521*(i%4 == 2), .107, -.516+i*.135),
             .128, .058, oak*.81)
    for i in range(3):
        beam(p, (-.943, 1.192-.215*i, -.487+.262*i), (.496-.27*i, .176, .542+.161*i), .083, .117, bark)
    debris(p, .22, .71, .359, 26)


def fallen_stone(p, kind):
    from landscape_finish import grass, spray
    narrow = kind in ("leaning", "breach")
    large = kind in ("donjon", "hall", "gatehouse")
    # A scatter of loose quoins, then smaller fragments towards the outer edge.
    for i in range(34 if large else 19):
        x = p.rng.uniform(-.917, .928) if kind != "corner" else p.rng.uniform(-.542, .543)
        z = .211*(-1)**i if narrow else p.rng.uniform(.134, .891 if large else .623)
        y = .126 if kind == "hall" else 0
        h = p.rng.uniform(.07, .184)
        block(p, x, y, z, h*1.52, h, h*1.19, slate if i%3 else ashlar, i, .085)
        if i%3 == 0:
            grass(p, vec([x, y, z]), .163, 13)
            spray(p, vec([x, y, z]), radial(i*1.71)+up, .164, leaf)
    if kind == "breach":
        for i in range(7):
            block(p, .123*cos(i), .047*i, .066*sin(i), .239, .129, .286, slate, i, .054)
    if kind == "gatehouse":
        for i in range(16):
            block(p, .378*cos(i), .071*(i%4), .326+.138*sin(i), .261, .137, .203, slate, i, .064)


def patina(p, width, depth):
    """Keep joints closed across UV seams and fit the weathered silhouette."""
    from landscape_finish import sky_access
    points, normals, _, tint = map(np.array, zip(*p.vertices))
    x, y, z = points.T.copy()
    seam = np.sin(17*x+12*z+9*y)+.45*np.cos(31*z-23*y)
    wear = np.sin(12*y+5*x+8*z)+.41*np.sin(29*y+31*x)
    points[:, 0] += .017*seam
    points[:, 1] = np.maximum(0, y+.024*wear*np.clip(9*y, 0, 1))
    points[:, 2] += .021*wear
    sky = sky_access(points, p.faces)
    high = np.clip(y*2, 0, 1)
    green = np.clip(.41*normals[:, 1]-.34*high+.18*seam+.22*wear+.16, 0, .69)
    tint = .69*tint+.31*(tint @ [.21, .71, .08])[:, None]
    tint *= (.69+.114*wear+.096*seam)[:, None]
    tint = tint*(1-green[:, None])+green[:, None]*[.124, .148, .044]
    tint *= ((.39+.61*sky)*(.57+.43*high))[:, None]
    # Planar mapping at the same grain scale across courses, including the arch.
    axis = np.argmax(abs(normals), axis=1)
    uv = np.take_along_axis(points, (axis[:, None]+[1, 2])%3, axis=1)*1.21
    a, _, b = np.abs(points.T)
    scale = min(1., .448*width/(a+.126*b).max(), .448*depth/(b+.126*a).max())
    p.vertices = list(zip(points*scale, normals, uv, tint))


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
        if kind in ("stag", "owl", "ancestors"):
            patina(p, 2, 2)
        else:
            fallen_stone(p, kind)
            w, d = (2, 2) if kind == "corner" else (3, 1 if kind in ("leaning", "breach") else 3)
            patina(p, w, d)
        export(p, folder, "remnant_"+kind, 10000 if kind in ("donjon", "hall", "gatehouse") else 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
