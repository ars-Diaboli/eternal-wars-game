"""Lay out the glass, hearths and jewels in the town light shader's UV tiles."""
import numpy as np


def islands(triangles):
    """Group adjacent faces even across the hard normal seams of a cut stone."""
    _, ids = np.unique(triangles.reshape(-1, 3).round(5), axis=0, return_inverse=True)
    links = list(range(len(triangles)))
    seen = {}

    def root(i):
        while links[i] != i:
            links[i] = links[links[i]]
            i = links[i]
        return i

    for i, face in enumerate(ids.reshape(-1, 3).tolist()):
        for vertex in face:
            links[root(i)] = root(seen.setdefault(vertex, i))
    groups = {}
    for i in range(len(links)):
        groups.setdefault(root(i), []).append(i)
    return groups.values()


def map_sources(p, slots, uv):
    """Keep emissive islands in the two existing materials, with no extra surfaces.

    UV.x selects a window, fire, crystal or lamp. UV.y varies the colour and
    phase between sources. A gutter keeps half-precision UVs in the same tile.
    """
    for slot in ("Glow", "Flame", "Crystal"):
        lit = np.flatnonzero(slots == slot)
        if not len(lit):
            continue
        for group in islands(p[lit]):
            faces = lit[group]
            points = p[faces].reshape(-1, 3)
            x, y, z = points.T
            w, h, d = np.ptp(points, axis=0)
            # Project on the wider horizontal axis so angled lancets retain
            # their whole width. Check depth along the actual pane normal.
            u, across = (x, z) if w >= d else (z, x)
            diameter = max(w, d, 1.e-6)
            slope = (across[u.argmax()] - across[u.argmin()]) / diameter
            depth = np.ptp(across - slope*u)
            if slot == "Flame":
                kind = 1
            elif slot == "Crystal":
                kind = 2
            elif h > .12 and depth < max(.02, diameter*.26) and h > diameter*.52:
                kind = 0
            elif max(w, h, d) >= .82:
                kind = 2
            else:
                kind = 3
            # Stable through changes of camera and through upgrades that
            # leave this light in place. Never consume the model's RNG.
            centre = (points.min(axis=0) + points.max(axis=0))*.5
            seed = int(np.rint(centre*13) @ [3, 5, 7]) % 16
            u = (u - u.min()) / diameter if max(w, d) > 1.e-6 else np.full_like(u, .5)
            v = (y - y.min()) / h if h > 1.e-6 else np.full_like(y, .5)
            uv[faces] = (np.column_stack((u, v))*.875 + [.0625+kind, .0625+seed]).reshape(-1, 3, 2)
