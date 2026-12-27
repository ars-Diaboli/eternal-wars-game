"""Sample the original scatter profiles at travel resolution, before their UV projection."""
from importlib import import_module

import numpy as np


scatter = import_module("ground-scatter")


class TravelScatter(scatter.Scatter):
    """Keep the original seeded outlines, lean, palette and placement."""

    def __init__(self, name, sides, breadth, count):
        super().__init__(name)
        self.sides, self.breadth, self.count = sides, breadth, count
        self.stones = []

    def stitch(self, rings, closed=True):
        for a, b in zip(rings, rings[1:]):
            for i in range(0 if closed else 1, len(a)):
                self.faces.extend([(a[i-1], b[i-1], a[i]), (a[i], b[i-1], b[i])])

    def shell(self, *args):
        start, first = len(self.points), len(self.faces)
        super().shell(*args)
        del self.faces[first:]
        # Keep alternating flutes, the lip and hinge, coarsening the two small fans.
        n = max(4, self.sides - start // 161 * 3)
        rays = np.rint(np.linspace(0, 22, n+1)).astype(int)
        for i in range(1, n):
            if rays[i] % 2 != i % 2:
                rays[i] += 1
        arc = np.arange(start, len(self.points)).reshape(7, 23)
        crown, rim = arc[[2, 6]][:, rays]
        for i in range(1, len(crown)):
            self.faces.append((arc[0, 11], crown[i], crown[i-1]))
        self.stitch([crown, rim], False)

    def branch(self, *args, **kwargs):
        start, first = len(self.points), len(self.faces)
        super().branch(*args, **kwargs)
        del self.faces[first:]
        # Keep the flared ends, narrowing to a single waist on the shaft.
        tube = np.arange(start, len(self.points)).reshape(9, 10)
        rings = tube[[0, 1, 4, 7, 8]][:, np.rint(np.arange(self.sides)*10/self.sides).astype(int)]
        self.lid(rings[0][::-1])
        self.stitch(rings)
        self.lid(rings[-1])

    def rock(self, x, z, w, d, h, style, small=False):
        start, first = len(self.points), len(self.faces)
        super().rock(x, z, w, d, h, style, small)
        del self.faces[first:]
        steps = 3 if small or style in ("frost", "spire") else 5 if style == "round" else 4
        rings = np.arange(start, len(self.points)).reshape(steps, -1)
        self.stones.append((w*d*h, small, rings))

    def compose(self):
        super().compose()
        stones = sorted(self.stones, key=lambda x: -x[0])
        if self.style == "frost":
            # Retain fragments towards the outer edge, not just the largest central crystals.
            stones = self.stones[:23:2] + self.stones[1:23:2]
            for _, _, rows in self.stones[23:31]:
                self.cap(rows[0, [0, 2, 4]], self.centre(rows[-1]))
        for rank, (_, small, rings) in enumerate(stones):
            if rank >= self.count:
                break
            # Ground contact replaces the underside. Keep bevels on the largest pebbles.
            n = rings.shape[1]
            sides = min(4 if small else self.sides, n)
            ids = np.rint(np.arange(sides)*n/sides).astype(int)
            if small:
                peak = self.centre(rings[-1])
                self.cap(rings[0, ids], peak)
                continue
            if self.style == "round":
                rows = rings[[0, 1, 3]][:, ids]
            else:
                rows = rings[[0, 1]][:, ids]
            self.stitch(rows)
            self.cap(rows[-1], self.centre(rings[-1]))
            mid = np.mean([self.points[i] for i in rings[0]], axis=0)
            for i in rings.ravel():
                self.points[i] = mid + (np.array(self.points[i])-mid)*[self.breadth, 1, self.breadth]

    def centre(self, ids):
        self.points.append(np.mean([self.points[i] for i in ids], axis=0))
        self.colours.append(np.mean([self.colours[i] for i in ids], axis=0))
        return len(self.points)-1

    def cap(self, ring, peak):
        for i in range(len(ring)):
            self.faces.append((ring[i], ring[i-1], peak))

    def mesh(self, bounds):
        self.compose()
        faces = np.array(self.faces)
        pos = np.array(self.points)
        lo, hi = bounds
        used = pos[faces.ravel()]
        pos = lo + (pos-used.min(0))*(hi-lo)/np.ptp(used, axis=0)
        a, b, c = pos[faces].transpose(1, 0, 2)
        normals = scatter.unit(np.cross(b-a, c-a))
        smooth = np.zeros_like(pos)
        for ids in faces.T:
            np.add.at(smooth, ids, normals)
        mix = .29 if self.style in ("frost", "spire", "shell") else .73
        normals = scatter.unit(scatter.unit(smooth[faces])*mix + normals[:, None, :]*(1-mix))
        corners = faces.ravel()
        return (pos[corners], normals.reshape(-1, 3), np.array(self.colours)[corners], None, None,
                np.arange(len(corners)).reshape(-1, 3))


def whelk(material, sides):
    """Model the aperture as an inset bowl. Keep a pale flared lip and tapered spire."""
    points, colours, uv, faces = [], [], [], []

    def ring(x, y, z, a, b, colour):
        ids = []
        for i in range(sides):
            angle = i * 2*np.pi / sides
            u, v = np.cos(angle), np.sin(angle)
            ids.append(len(points))
            points.append((x + a*u, y + b*v, z - b*.42*v))
            colours.append(np.array(colour)*(.93 + .07*(i % 2)))
            uv.append((.75 + .22*u, .25 + .22*v))
        return ids

    def join(first, last):
        for i in range(sides):
            faces.extend(((first[i-1], first[i], last[i]), (first[i-1], last[i], last[i-1])))

    lip = ring(14, 23, 1, 33, 22, [227, 197, 149])
    inside = ring(14, 22, 0, 29, 19, [77, 23, 8])
    back = ring(12, 16, -15, 25, 16, [146, 85, 38])
    join(lip, inside)
    join(back, lip)
    for edge, colour, centre in ((inside, (6, 1, 0), (7, 17, -11)), (back[::-1], (82, 43, 13), (6, 12, -24))):
        for i in range(sides):
            faces.append((len(points), edge[i-1], edge[i]))
        points.append(centre)
        colours.append(colour)
        uv.append((.75, .25))

    last = None
    for x, y, r, light in ((-46, 7, 1, .6), (-23, 14, 13, 1.), (-21, 14, 11, .45),
                           (-12, 16, 17, 1.), (-6, 16, 12, .64)):
        edge = []
        for i in range(5):
            angle = i*np.pi*.4 + .013*x
            edge.append(len(points))
            points.append((x, y + r*np.cos(angle), 6 + r*np.sin(angle)))
            colours.append(np.array([202, 132, 61])*light)
            uv.append((.52 + .011*(x+46), .25 + .21*np.cos(angle)))
        if last:
            for i in range(5):
                faces.extend(((last[i-1], last[i], edge[i]), (last[i-1], edge[i], edge[i-1])))
        last = edge
    p, f = np.array(points, float), np.array(faces)
    normals = np.zeros_like(p)
    a, b, c = p[f].transpose(1, 0, 2)
    for row in f.T:
        np.add.at(normals, row, scatter.unit(np.cross(b-a, c-a)))
    return p, scatter.unit(normals), np.array(colours)/255, np.array(uv), material, f
