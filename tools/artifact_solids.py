"""Closed parts for named artifacts. Work in a 182-unit square over the inventory
painting, X right, Y down, Z towards the viewer. Depth is independent of paint.
"""
from math import cos, sin, tau

import numpy as np


def workshops():
    # Keep one registry for the generator, the LOD tool and the catalog tests.
    from artifact_armour import ARMOUR
    from artifact_blades import BLADES
    from artifact_cloth import CLOTH
    from artifact_curios import CURIOS
    from artifact_helms import HELMS
    from artifact_jewels import JEWELS
    from artifact_legion import LEGION
    from artifact_rings import RINGS
    from artifact_shields import SHIELDS
    from artifact_supply import SUPPLY
    from artifact_treasures import TREASURES
    from artifact_weapons import WEAPONS
    return {**ARMOUR, **BLADES, **CLOTH, **CURIOS, **HELMS, **JEWELS, **LEGION,
            **RINGS, **SHIELDS, **SUPPLY, **TREASURES, **WEAPONS}


def unit(v):
    return v / np.linalg.norm(v, axis=-1, keepdims=True)


def angles(n):
    return np.arange(n)*tau/n


def paint_uv(points, rgba):
    # The paint is a cutout, but the object is opaque. For the sides of a
    # turned part, follow the nearest painted edge a little way inside the
    # silhouette. Keep a continuous coordinate on the front and back faces.
    size = len(rgba)-1
    # A shallow oblique projection gives thickness to the painted edge on
    # vertical walls and the ends of rods that project to a line head-on.
    uv = (points[:, :2] + points[:, 2:] * [.037, -.061])/182
    alpha = rgba[:, :, 3] > .7
    mask = alpha.copy()
    for _ in range(3):
        p = np.pad(mask, 1)
        mask = p[1:-1,1:-1] & p[:-2,1:-1] & p[2:,1:-1] & p[1:-1,:-2] & p[1:-1,2:]
    y, x = np.rint(np.clip(uv, 0, 1)*size).astype(int).T[::-1]
    outside = np.flatnonzero(~mask[y,x])
    boundary = mask & ~(np.roll(mask, 1, 0) & np.roll(mask, -1, 0)
                        & np.roll(mask, 1, 1) & np.roll(mask, -1, 1))
    edge = np.argwhere(boundary)[:, ::-1]/size
    for i in range(0, len(outside), 64):
        batch = outside[i:i+64]
        delta = uv[batch, None, :]-edge
        anchor = edge[np.argmin(np.einsum("ijk,ijk->ij", delta, delta), axis=1)]
        # Compress the overhang into the last two texels of the painted
        # margin. Snapping to one pixel would collapse the side UVs.
        overhang = uv[batch]-anchor
        uv[batch] = anchor+overhang/(1+size*.5*np.linalg.norm(overhang,axis=1,keepdims=True))
    return uv


class Model:
    def __init__(self):
        self.parts = []
        self.paint = {}

    def loft(self, rings, closed=False, sheet=False):
        """Join corresponding vertices, with end caps or a return to ring 0."""
        rings = np.asarray(rings)
        length, count, _ = rings.shape
        pos = rings.reshape(-1, 3)
        idx = np.arange(len(pos)).reshape(length, count)
        a = idx if closed else idx[:-1]
        b = np.roll(idx, -1, 0) if closed else idx[1:]
        c, d = np.roll(b, -1, 1), np.roll(a, -1, 1)
        faces = np.vstack([np.stack(t, axis=-1).reshape(-1,3) for t in ((a,b,c),(a,c,d))])
        if sheet:
            # Join the folded top and bottom faces along the torn edge.
            # A fan would cross the notches of the parchment.
            for end in (idx[0], idx[-1,::-1]):
                u, v = np.split(end,2)
                v = v[::-1]
                faces = np.vstack((faces,np.column_stack((u[:-1],u[1:],v[1:])),
                                   np.column_stack((u[:-1],v[1:],v[:-1]))))
        elif not closed:
            ends = np.stack((idx[0], idx[-1,::-1]))
            cap = np.column_stack((ends.ravel(), np.roll(ends,-1,1).ravel(),
                                   len(pos)+np.repeat([0,1],count)))
            pos = np.vstack((pos, pos[ends].mean(axis=1)))
            faces = np.vstack((faces, cap))
        # The Y flip on export reverses handedness. Resolve winding once
        # per shell, including the inner wall of an open ring.
        p,q,r = pos[faces].transpose(1,0,2)
        if np.sum(np.cross(q-p,r-p)*p) > 0:
            faces = faces[:,::-1]
        self.parts.append((pos,faces))

    def paint_last(self, x, y, width, height):
        """Sample a particular part of the icon for a repeated fitting."""
        p = self.parts[-1][0].copy()
        p -= (p.min(axis=0)+p.max(axis=0))*.5
        p *= np.array([width,height,min(width,height)])/np.ptp(p,axis=0)
        p += [x,y,0]
        self.paint[len(self.parts)-1] = p

    def sweep(self, path, n=10, section=None):
        """Tapered round, oval or forged section along a curved centre line.
        Each station is x, y, depth, half width and optional half thickness.
        """
        axis = np.array([v[:3] for v in path], dtype=float)
        tangent = unit(np.gradient(axis,axis=0))
        side = unit(np.cross(tangent,[0.,0.,1.]))
        front = np.cross(side,tangent)
        if section is None:
            section = np.column_stack((np.cos(angles(n)),np.sin(angles(n))))
        rings = []
        for v,p,u,w in zip(path,axis,side,front):
            rings.append([p+u*(v[3]*x)+w*(v[-1]*z) for x,z in section])
        self.loft(rings)

    def lathe(self, a, b, profile, n=12):
        """Turn a grip, collar or finial between two points."""
        a,b = np.array(a),np.array(b)
        self.sweep([(*(a+t*(b-a)),r) for t,r in profile],n)

    def ball(self, centre, radii, n=16, arcs=9):
        x,y,z = centre
        w,h,d = radii
        self.sweep([(x,y-h*cos(t),z,w*sin(t),d*sin(t))
                    for t in np.linspace(.10,np.pi-.10,arcs)],n)

    def bezel(self, x, y, z, w, h, depth, n=18, twist=0, shape=None):
        # A stepped metal rim around a raised, slightly crowned face.
        if shape is None:
            shape = [(w*cos(a),h*sin(a)) for a in angles(n)]
        rim = [(u*cos(twist)-v*sin(twist),v*cos(twist)+u*sin(twist)) for u,v in shape]
        self.loft([[(x+u*r,y+v*r,z+depth*k) for u,v in rim]
                   for k,r in [(-.45,.91),(-.32,1),(.48,1),(.69,.88),(.90,.73)]])

    def finish(self, rgba):
        parts, triangles = [], []
        offset = 0
        for vertices, faces in self.parts:
            parts.append(vertices)
            triangles.append(faces+offset)
            offset += len(vertices)
        pos = np.vstack(parts)
        uv = paint_uv(np.vstack([self.paint.get(i,p) for i,p in enumerate(parts)]),rgba)
        faces = np.vstack(triangles)
        scale = .82/max(np.ptp(pos[:,0]),np.ptp(pos[:,1])*.87)
        pos[:,1] *= -1
        a = -.90
        pos = pos @ np.array([[1,0,0],[0,cos(a),sin(a)],[0,-sin(a),cos(a)]])
        pos -= (pos.min(0)+pos.max(0))*.5
        pos[:,1] -= pos[:,1].min()
        pos *= scale
        normal = np.zeros_like(pos)
        p,q,r = pos[faces].transpose(1,0,2)
        face_normal = unit(np.cross(q-p,r-p))
        for k in range(3):
            u,v = unit(q-p), unit(r-p)
            weight = np.arccos(np.clip(np.sum(u*v,axis=1),-1,1))
            np.add.at(normal,faces[:,k],face_normal*weight[:,None])
            p,q,r = q,r,p
        return pos,unit(normal),uv,faces
