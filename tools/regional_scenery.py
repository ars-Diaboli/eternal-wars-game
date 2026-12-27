"""Build the five regional obstacle sets from the shipped scenery catalog."""
import argparse
import csv
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from cinder_detail import basalt, chimney, coal, crust, finish, join, lid, oxide, sulphur, talus
from farm_scenery import export as timber_export, radial, vec
from landscape_finish import Landscape, bank, grass, scree
from regional_glacier import expedition, glacier
from rock_weathering import weather
from scenery_parts import up
from stone_scenery import ashlar, block, export, slate
from terrain_formations import Formation
from winter_detail import rime

lichen = vec([.187, .204, .083])
shingle = vec([.299, .247, .182])


def moot(p, kind):
    """Split granite uprights, kerb stones and the remains of a fallen shaft."""
    u = p.rng.uniform
    p.colours = vec([slate*.63, slate*1.03, ashlar*.82])
    if kind == "avenue":
        # Alternating pairs widen towards the forecourt. The paving is impassable rubble.
        for s in (-1, 1):
            for i in range(6):
                x = (i-2.5)*.406
                z = s*(.33+.041*i)+u(-.046, .046)
                h = .46+i*.138+u(-.111, .126)
                p.rock(x, z, .167, .179, h, "pillar", -.061*s, u(-.5, .5), sides=7)
                if (i+s)%3:
                    p.rock(x-.089, z+.073*s, .075, .114, h*.49, "fin", -.059, .271)
                bank(p, x, z, .245, .219, .129, lichen)
                grass(p, vec([x-.132, .033, z+.097]), .19)
                scree(p, vec([x+.081, .027, z*.81]), .189, 6)
        for i in range(13):
            block(p, (i-6)*.181, 0, u(-.044, .044), .175, u(.047, .134), u(.286, .473),
                  slate, u(-.21, .24))
        talus(p, -.549, .071, .427, .124, .103, 16, slate)
    elif kind == "cairn":
        # Two courses have slumped towards the front right, revealing a burial cist.
        bank(p, -.09, -.12, .68, .557, .441, lichen)
        for j, count in enumerate([19, 16, 11, 6]):
            for i in range(count):
                a = i*tau/count+.18*j
                if .52 < a < 1.64 and j < 3:
                    continue
                q = radial(a)*(.64-.127*j)+vec([-.03*j, .139*j, -.051*j])
                block(p, *q, .222, u(.132, .206), .249, slate*u(.81, 1.49), tau/4-a, .023)
        for s in (-1, 1):
            p.rock(.197+s*.173, .362, .114, .244, .352, "block", .029, .21)
        block(p, .193, .292, .341, .653, .127, .436, ashlar*.79, .205)
        block(p, -.188, .539, -.121, .631, .148, .493, slate*1.35, -.125)
        talus(p, .027, .563, .63, .202, .13, 35, slate)
    elif kind == "monolith":
        p.rock(-.576, .026, .19, .228, .468, "block", -.05, .176)
        # One riven slab, half buried at the narrow end. Continuous alternating fracture bands.
        last = []
        for j in range(12):
            x = -.354+j*.101
            ring = [vec([x+u(-.027, .027), .218-.009*j+(.192-.005*j)*cos(a)*u(.86, 1.11),
                         .095*sin(x*4)+.176*sin(a)*u(.77, 1.21)]) for a in np.arange(9)*tau/9]
            if last:
                join(p, last, ring, slate*u(.8, 1.22))
            else:
                lid(p, ring[::-1], ashlar*.77)
            last = ring
        lid(p, last, slate)
        bank(p, .244, .082, .487, .251, .176, lichen)
        talus(p, -.389, .128, .312, .207, .1, 37, slate)
        for i in range(10):
            grass(p, vec([u(-.516, .627), .03, u(.175, .236)]), u(.082, .204))
    elif kind == "basin":
        p.rock(-.064, 0, .234, .227, .339, "strata", -.062, .36)
        block(p, .021, .296, .03, .527, .146, .397, slate*1.31, .224, -.034)
        for i in range(7):
            q = radial(i*tau/7)*.13+up*.442
            ring = []
            for h, r, colour in [(0, .046, slate), (.02, .039, ashlar), (.001, .026, coal)]:
                edge = [q+radial(a)*r+up*h for a in np.arange(7)*tau/7]
                if ring:
                    join(p, ring, edge, colour)
                ring = edge
            lid(p, ring, coal)
        talus(p, 0, 0, .311, .293, .103, 24, slate)
        grass(p, vec([.117, .041, .149]), .201)
    else:
        raise ValueError(kind)


def lava(p, kind):
    u = p.rng.uniform
    if kind == "pipes":
        # A fan of cooling joints split into unequal drums by transverse fractures.
        for j in range(4):
            for i in range(8):
                x = (i-3.5)*.293+(j%2)*.111
                z = (j-1.5)*.26
                h = (.28+.31*(3-j))*(.92+.288*cos(3*x))+u(-.192, .173)
                h = max(.13, h)
                lean = vec([x*.364, 0, z*.197])
                centre = vec([x, 0., z])
                section = [radial(i*tau/6+.532)*u(.139, .193) for i in range(6)]
                n = max(1, round(h/.393))
                for k in range(n):
                    lo = centre+(up+lean)*h*k/n
                    hi = centre+(up+lean)*h*(k+1)/n
                    bottom = [lo+r*.959 for r in section]
                    top = [hi+r+up*r[0]*.194 for r in section]
                    join(p, bottom, top, basalt*u(.37, .88), [.69, .81, 1.1, 1., .86, 1.19])
                    bevel = [hi+r*.87+up*(.018+r[0]*.194) for r in section]
                    join(p, top, bevel, basalt*1.69)
                    lid(p, bevel, basalt*1.86)
        talus(p, .09, .529, 1.06, .199, .162, 34, basalt)
        for x, z in ((-.81, .388), (.446, .509), (.911, .264)):
            talus(p, x, z, .24, .231, .19, 17, coal)
    elif kind == "flow":
        # Lobes buckle in successive waves across the flow. Only the torn seams stay hot.
        for i, count in enumerate((7, 12, 8)):
            root = (i-1)*.452
            bank(p, root, -.203, .286, .496, .194, coal)
            for k in range(count):
                z = k*.111-.696+.098*sin(i*2.7)
                x = root+.118*sin(4*z+1.23)+.053*sin(13*z)
                h = .337-.015*k+.068*sin(k+3*i)
                reach = .26+.034*cos(k*2.1)-.047*(k == count-1)
                last = []
                for j in range(10):
                    a = (j/9-.5)*2.89
                    q = vec([x+reach*sin(a), h*cos(a*.92), z+.208*cos(a)+.087*sin(a+i)])
                    ring = [q+vec([0., .089*cos(b), .077*sin(b)])*u(.77, 1.14) for b in np.arange(6)*tau/6]
                    if last:
                        # The upstream edge is a thin iron-red fissure under the older crust.
                        hot = vec([5.4, .94, .33]) if k%4 == 2 and 3 <= j <= 6 else .69
                        join(p, last, ring, basalt*u(.41, .99), [1., hot, .66, .72, .79, .84])
                    last = ring
            talus(p, x, z+.212, .287, .153, .132, 11)
    elif kind == "sulfur":
        for i in range(8):
            x = (i-3.5)*.183
            z = .111*sin(i*1.9)
            h = u(.194, .737)*(.91+.246*cos(x*5))
            chimney(p, x, z, u(.061, .104), h, i*.68, sulphur*u(.48, 1.11))
            crust(p, x, z, .168, .18, .143, oxide, i)
        talus(p, 0, 0, .708, .244, .092, 34, sulphur*.61)
    elif kind == "bomb":
        p.colours = vec([coal, oxide, basalt])
        p.rock(-.062, -.045, .247, .156, .29, "round", -.071, .374)
        for i in range(18):
            q = radial(i*tau/18)*.263
            crust(p, q[0], q[2], .119, .097, u(.046, .143), basalt, i*tau/18, .53)
        talus(p, .036, .01, .349, .263, .07, 22, oxide*.71)
    else:
        raise ValueError(kind)


def coast(p, kind):
    u = p.rng.uniform
    if kind == "stacks":
        for x, z, height, radius in [(-.377, .013, 1.181, .291), (.106, -.067, .817, .213),
                                     (.462, .053, .418, .173)]:
            last = []
            joints = [radial(a)*radius*u(.79, 1.17) for a in np.arange(11)*tau/11]
            # Abrasion cuts a narrow waist just above the wet dark band.
            for h, r in [(0, 1.08), (.101, .99), (.21, .602), (.292, .666), (.369, 1.03),
                         (.568, .94), (.63, .787), (.656, .872), (.881, .737), (1, .492)]:
                ring = [vec([x-.071*h, h*height+.112*h*q[0], z])+q*r*u(.928, 1.04) for q in joints]
                if last:
                    join(p, last, ring, (slate*.57 if h < .36 else shingle*u(.83, 1.49)))
                last = ring
            lid(p, ring, ashlar)
        talus(p, -.022, .08, .703, .201, .102, 39, shingle)
    elif kind == "pools":
        for x, z, r in [(-.239, -.179, .462), (.382, .211, .326), (-.183, .452, .199)]:
            edge = [radial(a)*r*u(.799, 1.12) for a in np.arange(18)*tau/18]
            prev = []
            for width, h, tint in [(1.26, 0, slate), (1, .162, shingle), (.823, .133, slate), (.716, .082, coal)]:
                ring = [vec([x, h, z])+q*width for q in edge]
                if prev:
                    join(p, prev, ring, tint)
                prev = ring
            # A single contour, with the rim sharing the exact same edge as the meniscus.
            lid(p, ring, vec([.039, .218, .194]))
            for i, q in enumerate(edge):
                if i%4:
                    crust(p, x+q[0], z+q[2], .128, .109, u(.079, .239), shingle, i*2.4, .13)
        talus(p, .063, -.264, .518, .416, .1, 31, slate)
    else:
        raise ValueError(kind)


def spoil(p):
    p.colours = vec([coal, slate*.53, basalt])
    for i, (x, z, h) in enumerate([(-.34, -.34, .584), (.238, -.32, .472), (-.318, .092, .421),
                                   (.319, .123, .19), (-.11, .38, .163)]):
        bank(p, x, z, .512, .384, h, coal)
        for j in range(9):
            q = radial(j*2.4)*p.rng.uniform(.084, .338)
            y = h*(1-np.linalg.norm(q)*1.76)
            crust(p, x+q[0], z+q[2], .177, .116, y, basalt if j%4 else slate*.74, .329*i, .19)
        talus(p, x+.024, z+.113, .39, .361, .111, 13, basalt)
        for j in range(8):
            a = j*2.4
            q = vec([x, h*.71, z])+radial(a)*.126
            p.tuft(q, [.126, .065, .088], coal*p.rng.uniform(.65, 1.68), 6, 3, .417)


BEDS = {"ice": "serac", "moot": "granite", "coal": "seam", "lava": "caldera", "shore": "talus"}
TIMBER = {"freight", "shelter", "gallery", "tower", "tub", "stern", "capstan"}


def assemble(folder, family=None):
    """Use exactly one surface per model, with shared full and light material sets."""
    folder.mkdir(exist_ok=True, parents=True)
    data = Path(__file__).resolve().parents[1]/"src/Core/data"
    with (data/"scenery.csv").open(encoding="utf-8-sig") as file:
        shapes = {r["id"]: r["footprint"].split("/") for r in csv.DictReader(file)}
    with (data/"scenery-models.csv").open(encoding="utf-8-sig") as file:
        for row in csv.DictReader(file):
            name = row["model"]
            if not name.startswith("regional_"):
                continue
            _, region, kind = name.split("_")
            if family and family != region:
                continue
            rows = shapes[row["row"]]
            w, d = len(rows[0]), len(rows)
            cap = 1500*w*d
            bed = BEDS[region]
            if kind in TIMBER:
                p = Landscape(bed, name)
                if region == "ice":
                    expedition(p, kind)
                else:
                    from regional_works import build
                    build(p, kind)
                p.finish(p.footprint_scale(w, d)*.963)
                timber_export(p, folder, name, cap)
                continue
            p = Formation(bed, False)
            p.rng.seed(name)
            if region == "coal":
                spoil(p)
            else:
                {"ice": glacier, "moot": moot, "lava": lava, "shore": coast}[region](p, kind)
            if region == "ice":
                rime(p)
            elif kind == "pools":
                # The rock weathering pass moves shared edges. Restore the waterline on both sides.
                level = [i for i, (q, _, _, _) in enumerate(p.vertices) if q[1] == .082]
                weather(p)
                for i in level:
                    p.vertices[i][0][1] = .082
            else:
                weather(p)
            # One projection per facet, including the sides of the hewn stones.
            finish(p, kind)
            factor = p.footprint_scale(w, d)*.982
            for point, _, _, _ in p.vertices:
                point *= factor
                point[1] = max(0., point[1])
            texture = {"ice": "chalk_scree", "lava": "basalt_pipes", "coal": "basalt_pipes",
                       "shore": "chalk_scree", "moot": "tilted_slate"}[region]
            export(p, folder, name, cap, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=BEDS)
    args = parser.parse_args()
    assemble(args.folder, args.family)
