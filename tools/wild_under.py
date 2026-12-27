"""Bake five one-cell woodland obstacles, using the existing understory PBR atlas."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import bark, leaf, radial, soil, vec
from landscape_finish import Landscape, bank, grass
from organic_surface import export, island
from rural_vehicles import dark, oak
from scenery_parts import unit, up
from woodland_parts import branch, litter, moss, rust, sap
from woodlot_habitats import fern, leaflets

side = vec([1., 0., 0.])
front = vec([0., 0., 1.])
sword = vec([.079, .293, .055])
bronze = vec([.362, .204, .057])


def brash(p):
    """Forks catch on one another in a windrow of snapped twigs and last year's leaves."""
    u = p.rng.uniform
    bank(p, -.03, .014, .315, .189, .077, soil)
    for i in range(8):
        x = u(-.05, .051)
        z = u(-.155, .162)
        y = .056+i*.019
        a = vec([x-u(.221, .338), y*.46, z])
        b = vec([x+u(.238, .344), y*.74, u(-.129, .141)])
        if i%3 == 1:
            a, b = b, a
        q = vec([x+u(-.116, .11), y, z*.36])
        r = u(.021, .049)
        tint = (dark if i%3 else oak)*u(.79, 1.43)
        branch(p, [a, (a+q)*.5+up*.039, q, b], [r, r*.937, r*.691, r*.343], tint, 6, True)
        p.stem(a, a+unit(a-q)*.026, r, sap*.69, 6, .71*r, True)
        d = radial(i*2.39)
        hook = q+d*.118+up*.054
        branch(p, [q, hook, hook+d*.137+up*u(-.071, .044)], [.027, .014, .004], bark, 5)
        p.stem(hook, hook+front*.083+up*.047, .014, dark, 4, .005)
        if i%3:
            for j in range(3):
                root = q+(hook-q)*(.36+.24*j)
                leaflets(p, root, root+radial(i*2.39+j*1.35)*.093-up*.038, .034, bronze*u(.57, 1.06))
    for k in (-1, 1):
        q = vec([-.09*k, .017, .179*k])
        litter(p, q, .133, 16)
        grass(p, q, .126, 14)


def tongue(p, base, angle, reach, height, dip, tint):
    """An undivided blade with a pale dorsal rib, twisting shoulders and rippled edges."""
    d = radial(angle)
    across = np.cross(d, up)
    width = p.rng.uniform(.035, .063)
    crease = p.rng.uniform(.18, .38)
    bend = p.rng.uniform(-.067, .055)
    last = []
    for j in range(9):
        t = j/8
        rib = (base+d*reach*t+up*(height*sin(t*1.72)-dip*t**4)
               +across*(bend*t*t+.017*sin(4*t)))
        w = width*(.153+.82*sin(t*tau*.5)**.58)
        row = []
        for s in (-1, 0, 1):
            roll = up*(s*sin(angle+t*6)*.43-crease*abs(s))
            row.append(rib+(across*s+roll)*w*(1+.179*sin(j*2.7+angle+s)))
        if last:
            for k in (0, 1):
                start = len(p.vertices)
                p.face([last[k], last[k+1], row[k+1], row[k]], tint*(.63+.59*t))
                v = .066+.434*k
                island(p, start, 1, [(t-.125, v), (t-.125, v+.434), (t, v+.434), (t, v)])
        last = row


def rosette(p):
    bank(p, -.038, -.027, .307, .304, .108, soil)
    for j, (x, z, size, count) in enumerate([(-.082, -.067, .362, 14), (.169, .035, .249, 9),
                                            (-.116, .176, .221, 8)]):
        root = vec([x, .039, z])
        for i in range(count):
            angle = i*2.4+j
            spreading = i/count
            rise = size*(1.07-.46*spreading)
            tint = sword*p.rng.uniform(.69, 1.24) if i+2 < count else bronze*.821
            tongue(p, root, angle, size*(.36+.56*spreading), rise, rise*spreading*.85, tint)
        litter(p, root-up*.021, .139, 14)
        grass(p, root, .156, 17)
    # Two new leaves still curled in the centre of the largest crown.
    for i in (-1, 1):
        q = vec([-.082, .01, -.067])
        head = q+vec([.029*i, .349+.027*i, -.073])
        p.stem(q, head, .012, leaf, 5, .009)
        curl = [head+side*i*.033+(up*sin(a)-side*i*cos(a))*(.033-.003*a)
                for a in np.linspace(0, 5.61, 11)]
        first = len(p.vertices)
        branch(p, curl, np.linspace(.009, .014, 11), leaf*1.14, 4)
        # Map the rolled leaf to the veined quadrant, retaining the sweep's layout.
        for k in range(first, len(p.vertices)):
            if k in p.islands:
                p.islands[k][0] += .5


def bole(p):
    """A fallen trunk with an open, hollow end and a long split through the upper bark."""
    u = p.rng.uniform
    n = 15
    last = []
    for j in range(8):
        t = j/7
        centre = vec([.649*t-.314, .129+.024*sin(4*t), .081*t-.06])
        row = []
        for i in range(n):
            angle = tau*i/n+.19*sin(4*t)
            d = up*cos(angle)+front*sin(angle)
            r = (.147-.018*t)*(1+.095*sin(3*angle)+.091*cos(6*angle+t*4))
            cut = u(-.049, .046) if j in (0, 7) else 0
            point = centre+d*r+side*cut
            row.append((point, point-d*u(.03, .067)))
        if last:
            for i in range(n):
                b = (i+1)%n
                if i == 0:
                    continue
                start = len(p.vertices)
                p.face([last[i][0], last[b][0], row[b][0], row[i][0]], bark*(.861+.32*sin(4*i)))
                island(p, start, 0, [((j-1)/7, i/n), ((j-1)/7, (i+1)/n), (t, (i+1)/n), (t, i/n)])
                p.face([last[b][1], last[i][1], row[i][1], row[b][1]], dark*u(.38, .77))
            for i in (0, 1):
                p.face([last[i][0], row[i][0], row[i][1], last[i][1]][::1-2*i], sap*.81)
        if j in (0, 7):
            for i in range(1, n):
                a, b = row[i], row[(i+1)%n]
                p.face([a[0], b[0], b[1], a[1]][::1 if j else -1], sap*u(.537, 1.12))
        last = row
    for i in range(6):
        x = i*.076-.236
        q = vec([x, .239+.022*cos(i*.624), -.098])
        p.tuft(q, [.087, .054, .069], moss, 7, 3, .31)
        grass(p, q+up*.023, .039, 10)
        if i in (0, 3):
            branch(p, [vec([x, .151, -.049]), vec([x+.043, .213, -.125]), vec([x+.097, .277, -.173])],
                   [.071, .043, .023], dark*1.447, 7, True)
    # Overlapping shelf fungi growing out of the damp side of the trunk.
    for i in range(5):
        q = vec([-.233+.045*i, .147+.037*sin(i*2.4), .098+.012*i])
        p.tuft(q, [.064, .019, .073], sap*(.897+.239*sin(i)), 8, 3, .14)
    bank(p, -.113, .106, .217, .164, .071, soil)
    grass(p, vec([.061, .016, .194]), .121, 21)
    fern(p, vec([-.164, 0., .163]), .168, 4, 5)
    litter(p, vec([-.102, .017, .093]), .236, 23)


def pressed_bank(p):
    """Two low shoulders of leaf mould flank a shallow pressed hollow."""
    count = 24
    points = [vec([0., .028, 0.])]
    faces = []
    for j in range(1, 8):
        r = j/7
        start = len(points)
        for i in range(count):
            a = tau*i/count
            x = .322*cos(a)*r*(1+.096*cos(3*a))
            z = .277*sin(a)*r*(1+.131*sin(5*a))
            depth = .028+.047*sin(3.9*r)**2*(.68+.32*cos(2*a+.63))
            y = depth*(1-r**6)
            points.append(vec([x, y, z]))
            v, w = start+i, start+(i+1)%count
            if j == 1:
                faces.append((0, w, v))
            else:
                faces.extend(((v-count, w-count, w), (v-count, w, v)))
    # Share vertices through the hollow so the normal and the duff pattern remain continuous.
    points = np.array(points)
    faces = np.array(faces)
    a, b, c = points[faces].transpose(1, 0, 2)
    normals = np.zeros_like(points)
    np.add.at(normals, faces, np.cross(b-a, c-a)[:, None, :])
    start = len(p.vertices)
    for q, n in zip(points, normals, strict=True):
        tint = soil*(.77+q[1]*9)+moss*max(0., sin(13*q[0]+7*q[2]))*.49
        p.vertices.append((q, unit(n), (0, 0), tint))
    p.faces.extend(faces+start)
    island(p, start, 3, .5+points[:, [0, 2]]*1.24)


def bracken(p):
    """Stems pressed down across the centre. Green outer crowns survive at the margins."""
    pressed_bank(p)
    for i in range(6):
        d = radial(.963*i+sin(i)*.367)
        q = d*.29
        reach = p.rng.uniform(.254, .423)
        knee = q+up*p.rng.uniform(.066, .169)-d*.066
        tip = q-d*reach+up*.054
        p.stem(q, knee, .014, bark, 4, .008)
        cross = np.cross(d, up)
        midrib = (knee+tip)*.5+cross*.041-up*.017
        p.stem(knee, midrib, .009, oak, 4, .006)
        p.stem(midrib, tip, .006, oak, 4, .003)
        for k in range(6):
            t = k/6
            r = knee*(1-t)+tip*t+(cross*.041-up*.017)*(1-abs(2*t-1))
            tint = (bronze if i%3 else rust)*p.rng.uniform(.64, 1.29)
            for s in (-1, 1):
                length = (.098-.056*t)*p.rng.uniform(.83, 1.21)
                end = r+length*(s*cross-d*.76-up*(.384+.169*sin(k)))
                mid = .53*r+.47*end+up*.008
                w = unit(np.cross(end-r, up))*length*.213
                for sign in (-1, 1):
                    start = len(p.vertices)
                    p.face([r, mid+w*sign, end, mid+up*.01][::sign], tint*(1+sign*.16))
                    island(p, start, 1, [(0, .5), (.47, .5+sign*.44), (1, .5), (.47, .5)][::sign])
        grass(p, q, .093, 6)
    for x, z in ((-.225, .065), (.188, -.154), (.095, .217)):
        q = vec([x, .024, z])
        fern(p, q, .193, 5, 6)
        litter(p, q+up*.021, .138, 12)


def stool(p):
    """Coppiced alder with epicormic shoots around the cut and dark hanging cones."""
    bank(p, -.05, .018, .286, .257, .113, soil)
    centre = vec([-.041, 0., .031])
    crown = centre+vec([-.031, .229, -.03])
    rows = branch(p, [centre, centre+up*.106, crown-up*.031, crown, crown-up*.008],
                  [.183, .133, .116, .131, .094], dark*1.53, 12)
    for i in range(12):
        a, b = rows[-1][i][0], rows[-1][i+1][0]
        p.face([a, b, crown+up*.005], sap*p.rng.uniform(.83, 1.33))
    for j in range(6):
        d = radial(j*2.4)
        foot = centre+d*.128
        branch(p, [crown+d*.061, foot+up*.061, foot+d*.17], [.068, .059, .019], bark, 6)
        grass(p, foot+d*.077, .147, 11)
        if j == 4:
            continue
        tip = foot+d*.113+up*p.rng.uniform(.279, .429)
        joint = foot+up*.251+d*.034
        branch(p, [foot, joint, tip], [.021, .014, .005], bark, 5)
        for k in range(7):
            t = k/7
            q = joint*(1-t)+tip*t
            a = radial(j*2.4+k*2.73)
            start = q+a*.032
            p.stem(q, start, .006, moss, 3, .004)
            end = start+a*p.rng.uniform(.086, .147)+up*(.061*sin(k*2.4)+.034)
            leaflets(p, start, end, .052, leaf*p.rng.uniform(.71, 1.24))
        if j%2:
            for i in range(2):
                q = tip+radial(i*2.4+j)*.051-up*.059
                p.stem(tip, q, .006, bark, 3)
                p.tuft(q, [.024, .039, .026], dark*1.33, 6, 3, .139)


# Height limits preserve the view over a patch to nearby rewards.
HABITATS = {"brash": (brash, .33), "fern": (rosette, .46), "bole": (bole, .34),
            "bracken": (bracken, .30), "stool": (stool, .54)}


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for kind, (build, height) in HABITATS.items():
        name = "wild_under_"+kind
        p = Landscape("roots", name)
        build(p)
        p.finish(1.)
        # Fit the weathered silhouette on a circle so every heading clears the next cell.
        xyz = np.array([v[0] for v in p.vertices])
        centre = (xyz.min(0)+xyz.max(0))*.5
        centre[1] = xyz[:, 1].min()
        xyz -= centre
        scale = min(height/xyz[:, 1].max(), .434/np.hypot(xyz[:, 0], xyz[:, 2]).max())
        for (point, _, _, _), v in zip(p.vertices, xyz, strict=True):
            point[:] = v*scale
        export(p, folder, name, 1500)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
