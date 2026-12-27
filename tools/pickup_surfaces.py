"""Shared pickup finish coordinates and baked contact. See ObjectMaterials.cs."""
from math import cos, pi, sin, tau

import numpy as np


# Rotate the assembled pickup for the map and undo the same yaw for texture projection.
LOOT_YAW = {
    "object_chest": .41,
    "object_loot_mages-chest": .41,
    "object_pandoras-box": 0,
    "object_loot_campfire": 0,
    "object_loot_supply-crates": .41,
    "object_loot_travelers-wagon": .68,
    "object_loot_corpse": .64,
}


def lumber(faces, rng, color, bark, dark):
    """Six felled lengths. Wrap the fibres along each log, then map both cuts
    around the pith in the lower left of the timber_relic sheet."""
    rand = rng.uniform

    def trunk(start, end, radius, tint, sides=14, sections=6):
        axis = end-start
        axis /= np.linalg.norm(axis)
        across = np.cross((0, 1, 0), axis)
        across /= np.linalg.norm(across)
        up = np.cross(axis, across)
        phase = rand(0, tau)
        angles = [phase + (i+rand(-.14, .14))*tau/sides for i in range(sides)]
        radial = np.array([(cos(a), sin(a)) for a in angles])
        cross = radial @ np.array([across, up])
        thick = np.array([radius*rand(.92, 1.09) for _ in angles])
        ridges = [color(tint)*rand(.72, 1.19) for _ in angles]
        # Keep the seam on one edge and vary the draw of the saw at each cut.
        rows = []
        for j in range(sections+1):
            t = j/sections
            centre = start*(1-t) + end*t + sin(t*pi)*radius*.05*across
            rim = np.array([centre + cross[i]*r*(1.025-.05*t)*rand(.968, 1.032)
                            + axis*radius*rand(-.057, .057) for i, r in enumerate(thick)])
            rows.append(rim)
            if j:
                for i in range(sides):
                    quad = [rows[-2][i-1], rows[-2][i], rim[i], rim[i-1]]
                    uv = [(.022+.456*u/sides, .022+.456*v/sections)
                          for u, v in ((i, j-1), (i+1, j-1), (i+1, j), (i, j))]
                    faces.append((quad, ridges[i]*rand(.89, 1.1), bark, uv))
        for side, rim, centre in ((1, rows[-1], end), (-1, rows[0], start)):
            spin = rand(0, tau)
            grain = radial @ np.array([[cos(spin), sin(spin)], [-sin(spin), cos(spin)]])
            cut = np.array([centre + cross[i]*r*rand(.78, .90) + side*axis*.035*radius
                            for i, r in enumerate(thick)])
            heart = centre + radius*(.04*up+.079*across+.035*side*axis)
            sap = color(rng.choice(("ffd999", "ffca81", "ffd397", "f7bb74")))
            uv = np.array([.25, .75])
            for i in range(sides):
                border = [rim[i-1], rim[i], cut[i], cut[i-1]]
                edge = [uv+.225*grain[i-1], uv+.225*grain[i], uv+.184*grain[i], uv+.184*grain[i-1]]
                faces.append((border[::side], ridges[i]*.57, dark, edge[::side]))
                # The narrow growth rings merge at travel distance. Retain
                # one dark annual boundary and an off-centre pith in relief.
                pair = cut[[i-1, i]]
                ring = uv+.21*grain[[i-1, i]]
                if sides > 7:
                    edge, tex = pair, ring
                    for scale, depth, dye in ((.73, .001, color("ffbc61")*1.42),
                                              (.58, .003, sap*.27), (.21, .002, sap*(1.34, 1.19, .78))):
                        inner = heart+scale*(edge-heart)-axis*side*depth
                        marks = uv+scale*(tex-uv)
                        faces.append((np.vstack([pair, inner[::-1]])[::side], dye,
                                      bark, np.vstack([ring, marks[::-1]])[::side]))
                        pair, ring = inner, marks
                faces.append((np.vstack([pair, heart])[::side], sap*rand(.93, 1.05)*.36,
                              bark, np.vstack([ring, uv])[::side]))

    for row in range(3):
        for i in range(3-row):
            x = (i-1+row*.5)*.215 + rand(-.007, .007)
            y = .107+.184*row
            skew = rand(-.012, .012)
            a = np.array([x-skew, y, -rand(.317, .397)])
            b = np.array([x+skew, y+rand(-.008, .008), rand(.305, .401)])
            trunk(a, b, rand(.104, .111), rng.choice(("b87549", "a6603c", "905335", "ab704e")))
            if row:
                # Broken branch collars on the exposed shoulders only.
                base = (a+b)*.5 + (b-a)*rand(-.30, .30)
                direction = np.array([.88 if i else -.88, .54, rand(-.42, .42)])
                trunk(base+.079*direction, base+rand(.128, .15)*direction, rand(.022, .037),
                      "8f5036", sides=7, sections=2)


def projection(p, n):
    # Project sides along the ground and up. Choose the top or bottom plane
    # only when that also gives the greatest usable area for the triangle.
    axis = np.argmax(abs(n), axis=1)
    pair = np.array([[2, 1], [0, 2], [0, 1]])[axis]
    return np.take_along_axis(p, pair[:, None, :], axis=2)


def coordinates(name, finish, p, n):
    """Leave a gutter inside each quadrant for the 256 px sheet's mips."""
    if name in LOOT_YAW:
        # Return to the workshop axes before projecting. The wagon's canvas
        # spans the hoops and the fibres of the box slats run along the grain.
        c, s = cos(LOOT_YAW[name]), sin(LOOT_YAW[name])
        undo = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
        local = p @ undo
        if name == "object_chest":
            uv = projection(local, n @ undo)
            uv[..., 1] -= .30 * (np.argmax(abs(n @ undo), axis=1) != 1)[:, None]
            if finish == "timber":
                return (.25, .25) + .445 * uv[..., ::-1]
            return (.75, .75) + .445 * uv
        local[..., 1] -= .5 * local[..., 1].max()
        uv = projection(local, n @ undo)
        if finish == "timber":
            uv = uv[..., ::-1]
            centre = (.25, .25)
        elif finish == "matte" and name in ("object_loot_travelers-wagon", "object_loot_corpse",
                                            "object_loot_mages-chest"):
            centre = (.75, .25)
        else:
            centre = (.75, .75)
        return centre + uv*(.222 / max(.30, abs(uv).max()))
    if name in ("object_pile_ore", "object_pile_sulfur", "object_pile_crystal"):
        uv = projection(p, n)
        uv[..., 1] -= .345 * (np.argmax(abs(n), axis=1) != 1)[:, None]
        # Fracture planes, granular crust and the exposed iron vein.
        centre = (.75, .25) if name == "object_pile_sulfur" else (
            (.25, .75) if finish == "metal" else (.25, .25))
        return centre + .56 * uv
    if name == "object_pile_mercury" and finish == "timber":
        uv = projection(p, n)
        uv[..., 1] -= .633 * (np.argmax(abs(n), axis=1) != 1)[:, None]
        return (.25, .25) + 1.94 * uv
    if finish == "timber":
        return np.stack([p[:, :, 0]+p[:, :, 2], p[:, :, 1]+p[:, :, 0]*.05], axis=-1)*1.35
    return np.take_along_axis(p, (np.argmax(abs(n), axis=1)[:, None, None]+np.array([1, 2])) % 3, axis=2)*1.35


def ore_corners(groups):
    """Blend mineral colours and lighting across both sides of the iron seam.

    Use corner angles so changing a diagonal doesn't give its endpoints more
    influence. Sharp breaks between rocks still interrupt the reflection.
    """
    triangles = [face for group in groups.values() for face in group]
    points = np.array([face[0] for face in triangles])
    tint = np.repeat([face[1] for face in triangles], 3, axis=0)
    a = np.roll(points, -1, axis=1)-points
    b = np.roll(points, 1, axis=1)-points
    cross = np.cross(a, b)
    area = np.linalg.norm(cross, axis=2)
    angle = np.arctan2(area, (a*b).sum(axis=2)).ravel()
    normal = (cross/area[..., None]).reshape(-1, 3)
    _, vertex = np.unique(points.reshape(-1, 3), axis=0, return_inverse=True)
    shared = vertex.ravel().argsort()
    colours = np.empty_like(tint)
    normals = np.empty_like(normal)
    for corners in np.split(shared, np.flatnonzero(np.diff(vertex.ravel()[shared]))+1):
        n = normal[corners]
        weight = angle[corners]
        colours[corners] = np.average(tint[corners], axis=0, weights=weight)
        # Fade from shared lighting to a crease between 48 and 80 degrees.
        blend = np.clip((n @ n.T - .17)*2, 0, 1)*weight
        smooth = blend @ n
        normals[corners] = smooth/np.linalg.norm(smooth, axis=1, keepdims=True)
    start = 0
    result = {}
    for finish, group in groups.items():
        end = start+3*len(group)
        result[finish] = (colours[start:end].reshape(-1, 3, 3), normals[start:end].reshape(-1, 3, 3))
        start = end
    return result


def vessel_normals(p, normal, tint, finish):
    # Glass and liquid are surfaces of revolution. Average only shared
    # vertices on the same skin, preserving crisp metal bands and the cork.
    hit = np.ones(len(p), dtype=bool) if finish == "glass" else tint[:, 2] > tint[:, 0]
    points = p[hit].reshape(-1, 3)
    _, index = np.unique(points.round(6), axis=0, return_inverse=True)
    index = index.ravel()
    sums = np.zeros_like(points)
    np.add.at(sums, index, normal[hit].reshape(-1, 3))
    sums /= np.maximum(1e-8, np.linalg.norm(sums, axis=1, keepdims=True))
    normal[hit] = sums[index].reshape(-1, 3, 3)


def crevices(groups, mid, scale):
    """Approximate the solid angle covered by facing neighbours at each vertex."""
    tris = np.array([face[0] for group in groups.values() for face in group])
    a, b, c = np.moveaxis((tris-mid)*scale, 1, 0)
    area = np.cross(b-a, c-a)*.5
    centres = (a+b+c)/3

    def shade(p, n):
        # Capped and local to avoid baking a cast shadow or hiding the signal colour.
        values = []
        for start in range(0, len(p), 48):
            ray = centres - p[start:start+48, None, :]
            d2 = np.einsum('ijk,ijk->ij', ray, ray) + .00008
            front = np.maximum(0, np.einsum('ijk,ik->ij', ray, n[start:start+48]))
            cover = np.maximum(0, -np.einsum('ijk,jk->ij', ray, area))
            occluded = (front*cover*np.maximum(0, 1-d2/.031)/(d2*d2)).sum(axis=1)
            values.append(1-.21*np.minimum(1, occluded/2.5))
        return np.concatenate(values).reshape(-1, 3, 1)
    return shade
