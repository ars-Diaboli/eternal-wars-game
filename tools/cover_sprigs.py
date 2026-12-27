"""Re-cut narrow leaf ribbons and small blooms while retaining the source stems and clumps."""
from math import cos, sin, tau

import numpy as np


def norm(v):
    return v / np.maximum(1e-10, np.linalg.norm(v, axis=-1, keepdims=True))


def blades(mesh, labels, sizes, width, spacing, name):
    p, n, c, u, b, f = mesh
    p = p.copy()
    faces = []
    rank = 0
    for i, size in enumerate(sizes):
        src = f[labels == i]
        ids = np.unique(src)
        if name == "horsetail" and size == 8:
            continue  # Needle whorls mark each node of the stem.
        if size in (7, 11, 13) and len(ids) == size+2:
            # Follow the strip in UV order. Thicken across the vein only, leaving
            # roots and the tapered end in place. Stagger the longer outer blades.
            steps = (size+1)//2
            order = ids[np.argsort(u[ids, 1], kind="stable")]
            rows = order[:-1].reshape(steps, 2)
            if np.ptp(u[rows, 1], axis=1).max() < .0001:
                rank += 1
                if rank*spacing % 1 >= spacing:
                    continue
                rows = np.sort(rows, axis=1)
                # Compare row winding against the first triangle.
                if rows[0, 0] not in src[0] or rows[0, 1] in src[0]:
                    rows = rows[:, ::-1]
                for a, d in rows:
                    if np.dot(p[d]-p[a], p[rows[0, 1]]-p[rows[0, 0]]) < 0:
                        pair = np.where(rows[:, 0] == a)[0][0]
                        rows[pair] = d, a
                mid = p[rows].mean(axis=1, keepdims=True)
                p[rows] = mid + (p[rows]-mid)*width*(.68 + .52*(rank*.618 % 1))
                if rank % 3 == 0:
                    take = [0, steps//2, steps-1]
                else:
                    take = [0, steps//2]
                last = rows[0]
                for a, d in rows[take[1:]]:
                    faces.extend([(last[0], a, d), (last[0], d, last[1])])
                    last = a, d
                faces.append((last[0], order[-1], last[1]))
                continue
        if size == 3 and len(ids) == 5:
            # A single coloured petal still reaches the tip of the flower.
            if name in ("flowering_rush", "water_crowfoot"):
                faces.append(ids[[0, 2, 3]])
            else:
                faces.append(ids[[0, 4, 1]])
        elif size == 6 and len(ids) == 10:
            for j in (0, 5):
                faces.append(ids[[j, j+2, j+3]])
        elif size in (10, 12, 14) and len(ids) == size//2+2:
            # The tops of seed heads face the travel camera.
            top = src[p[src, 1].mean(axis=1) > p[ids, 1].mean()]
            if name in ("quaking_grass", "cottongrass", "yarrow"):
                faces.extend(top)
                continue
            if size in (10, 12) and len(top) >= 5:
                # Triangular crown with a shared apex.
                apex, counts = np.unique(top, return_counts=True)
                peak = apex[counts.argmax()]
                if counts.max() == len(top):
                    rim = apex[apex != peak]
                    diff = p[rim]-p[peak]
                    rim = rim[np.argsort(np.arctan2(diff[:, 2], diff[:, 0]))][::2]
                    for j, v in enumerate(rim):
                        faces.append((peak, v, rim[j-1]))
                    continue
            faces.extend(top)
        elif size == 6 and len(ids) == 6:
            # Keep two sides of the stalk to support the flowers from either angle.
            faces.extend(src[:4])
        else:
            faces.extend(src)
    return p, n, c, u, b, np.asarray(faces)


def basal(mesh, bounds, count, colour, atlas, width):
    """Interleave a few folded blades or fallen leaves at the feet of the clumps."""
    p, n, c, uv, b, f = mesh
    lo, hi = bounds
    span = hi-lo
    points, tints, coords, faces = [], [], [], []
    roots = p[p[:, 1] < lo[1]+.22*span[1]]
    for i in range(count):
        theta = i*tau*.381966 + len(p)*.37
        length = .28+.145*(i*.732 % 1)
        radius = np.array([cos(theta), 0, sin(theta)]) * span * length
        side = np.array([-sin(theta), 0, cos(theta)]) * span * width * (.58+.54*(i*.414 % 1))
        lift = np.array([0, min(span[1]*.37, np.linalg.norm(radius)*.24), 0])
        anchor = roots[int((i*.7135 % 1)*len(roots))]
        base = np.clip(anchor, lo+.06*span-np.minimum(0,radius), hi-.06*span-np.maximum(0,radius))
        base[1] = lo[1] + lift[1]*.04
        mid = base + (.36+.26*(i*.376%1))*radius + lift*(.24+.72*(i*.241%1))
        tip = base + radius + lift*(.09+.68*(i*.671%1)) + side*sin(3.43*i)*.8
        first = len(p)+len(points)
        points.extend((base, mid+side, mid-side+lift*.35+.09*radius, tip))
        tints.extend(np.asarray(list(colour))/255*(.48+.38*(i*.617%1))*np.array([[.42], [.94], [.72], [1.06]]))
        coords.extend(np.asarray(atlas)*.5+np.array([[.25,.04],[.04,.23],[.46,.23],[.25,.46]]))
        faces.extend(((first, first+1, first+2), (first+1, first+3, first+2)))
    points = np.vstack((p, points))
    normal = np.zeros_like(points)
    a, d, e = points[faces].transpose(1, 0, 2)
    for ids in np.array(faces).T:
        np.add.at(normal, ids, norm(np.cross(d-a, e-a)))
    normal[:len(p)] = n
    return (points, norm(normal), np.vstack((c, tints)), np.vstack((uv, coords)), b, np.vstack((f, faces)))


def flowers(mesh, labels, sizes, name):
    """Reconnect flower heads to their own stems. Use a folded rim with lighter tips."""
    p, n, c, u, b, f = mesh
    pts, colours, uv, faces = [], [], [], []
    pink = name == 'sea_thrift'

    def point(q, tint, tex):
        pts.append(q)
        colours.append(np.array(tint)/255.)
        uv.append(tex)
        return len(pts)-1

    for j in np.flatnonzero(sizes == 20):
        stalk = p[np.unique(f[labels == j])]
        top = stalk[stalk[:, 1] > stalk[:, 1].max()-.009].mean(0)
        base = stalk[stalk[:, 1] < stalk[:, 1].min()+.009].mean(0)
        side = np.array([.0021, 0, .0011])
        for offset in (side, np.array([side[2], 0, -side[0]])):
            a = point(base-offset, [19,28,5], [.56,.02])
            d = point(base+offset, [24,36,6], [.72,.02])
            e = point(top-offset, [45,63,12], [.56,.46])
            g = point(top+offset, [51,69,13], [.72,.46])
            faces.extend(((a,e,g),(a,g,d)))
        radius = .019 if pink else .027
        outer, crown = [], []
        tip = point(top+[0,.015,0], [238,163,137] if pink else [233,140,68], [.75,.25])
        for i in range(6 if pink else 12):
            angle = i*tau/(6 if pink else 12) + .47*j
            axis = np.array([cos(angle), 0, sin(angle)])
            coord = np.array([.75,.25]) + .22*axis[[0,2]]
            outer.append(point(top+axis*radius*(.86+.13*(i%2)),
                               [86,12,23] if pink else [92,14,54], coord))
            crown.append(point(top+axis*radius*(.56+.31*(i%2))+[0,.01+.004*cos(7*i+j),0],
                               [199,84,86] if pink else [173,39,113], coord-[0,.02]))
        for i in range(len(outer)):
            faces.extend(((outer[i-1], crown[i-1], outer[i]), (outer[i], crown[i-1], crown[i]),
                          (crown[i], crown[i-1], tip)))
    points, faces = np.array(pts), np.array(faces)
    normal = np.zeros_like(points)
    a, d, e = points[faces].transpose(1, 0, 2)
    for ids in faces.T:
        np.add.at(normal, ids, norm(np.cross(d-a, e-a)))
    return points, norm(normal), np.array(colours), np.array(uv), b, faces


def pads(mesh, labels, sizes):
    """Keep distinct duckweed mats, grouping pairs of small fronds into broader pads."""
    p, n, c, u, b, f = mesh
    p = p.copy()
    faces = []
    for i in range(len(sizes)):
        if i % 3 == 2:
            continue
        ids = np.unique(f[labels == i])
        centre = p[ids].mean(0)
        p[ids] = centre + (p[ids]-centre)*(1.55+.21*sin(i))
        offset = p[ids]-centre
        order = np.argsort(np.arctan2(offset[:, 2], offset[:, 0]))
        rim = ids[order]
        rim = rim[rim != ids[np.argmin(np.linalg.norm(offset, axis=1))]]
        for j in range(2,len(rim)):
            faces.append((rim[0],rim[j],rim[j-1]))
    return p, n, c, u, b, np.array(faces)
