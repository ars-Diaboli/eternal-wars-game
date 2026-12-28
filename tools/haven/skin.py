"""Indexed bind-space shapes for combat actors. +X forward, +Y up, +Z near."""
from math import cos, sin, tau

import numpy as np


def v(x, y, z=0):
    return np.array([x, y, z], dtype=float)


X, Y, Z = np.eye(3)
SIDES = (-1, 1)
CLOTH, METAL, LIGHT, TEAM, FUR, MAIL = range(6)
GOLD, BRONZE, EDGE = 'edb64b', '9b6329', 'ffe193'
IVORY, LINEN, BLUE = 'f7e9c6', 'c5ad84', '4589b0'
STEEL, DARK, PALE = '99a8b8', '3b414e', 'd8e5ee'
BELT, BOOT, WOOD = '733f22', '45281c', 'a26231'
SKIN, SHADOW = 'cb8961', '241b1b'


def unit(d):
    return d / np.linalg.norm(d)


def colour(hex_code):
    t = np.array(list(bytes.fromhex(hex_code))) / 255
    return np.where(t < .04045, t / 12.92, ((t + .055) / 1.055) ** 2.4)


def blend(a, b, t):
    # A vertex has one weight per bone. Repeating an index can drop one influence on import.
    return a if a == b else (a, b, t)


def curved_sections(rings, steps, paint):
    """Interpolate shape in 5D (centre and radii) and mix pigments in linear space."""
    data = np.array([(*r[0], *r[1:3]) for r in rings])
    pigment = np.array([colour(r[3] if len(r) > 3 else paint) for r in rings])
    delta = np.diff(data, axis=0)
    span = np.sqrt(np.linalg.norm(delta, axis=1))[:, None]
    if (span == 0).any() or any(len(r) > 4 for r in rings):
        raise ValueError('Curved loft needs distinct sections on one bone')
    slope = delta/span
    middle = (span[:-1]*slope[1:] + span[1:]*slope[:-1])/(span[1:]+span[:-1])
    tangent = np.vstack([slope[0], middle, slope[-1]])
    result = []
    for i, d in enumerate(delta):
        for j in range(steps):
            t = j/steps
            p = (data[i]+t*t*(3-2*t)*d
                 + t*(1-t)*span[i]*((1-t)*tangent[i]-t*tangent[i+1]))
            result.append((p[:3], max(p[3], .0001), max(p[4], .0001),
                           (1-t)*pigment[i]+t*pigment[i+1]))
    result.append((*rings[-1][:3], pigment[-1]))
    return result


class Skin:
    def __init__(self, name, metres, detail=False):
        self.detail = detail
        self._sections = []
        self.name = name
        self.metres = metres
        self.joints = []
        self.angle_normals = False
        self.xyz, self.tris, self.bones, self.weights, self.colours, self.finish = [], [], [], [], [], []
        self.bone('Body', None, v(0, .39))

    def bone(self, kind, parent, pivot, side=0, label=''):
        # The motion channel and side remain readable in a DCC's skeleton tree.
        name = '_'.join(s for s in (kind, {-1: 'L', 0: 'C', 1: 'R'}[side], label) if s)
        assert not any(b[0] == name for b in self.joints), name
        self.joints.append((name, parent, pivot))
        return len(self.joints) - 1

    def point(self, bone, p, paint, finish):
        index = len(self.xyz)
        self.xyz.append(p)
        if isinstance(bone, tuple):
            a, b, t = bone
            self.bones.append((a, b, 0, 0))
            self.weights.append((1-t, t, 0, 0))
        else:
            self.bones.append((bone, 0, 0, 0))
            self.weights.append((1, 0, 0, 0))
        self.colours.append(colour(paint) if isinstance(paint, str) else paint.copy())
        self.finish.append((finish, 0))
        return index

    def join(self, start, n):
        for i in range(n):
            a, b = start+i, start+(i+1) % n
            self.tris.extend([(a, b, a+n), (b, b+n, a+n)])

    def loft(self, bone, paint, rings, sides=8, finish=CLOTH, axis=Y, across=X, folds=0, smooth=1):
        """Tailored cross sections (centre, half-width, depth, optional paint and skin)."""
        if smooth > 1:
            rings = curved_sections(rings, smooth, paint)
        axis = unit(axis)
        across = unit(across - axis * np.dot(across, axis))
        back = np.cross(axis, across)
        start = len(self.xyz)
        if self.detail and 4 <= sides < 12:
            self._sections.append((start, len(self.tris), sides, len(rings)))
        for k, (p, rx, rz, *style) in enumerate(rings):
            for i in range(sides):
                a = tau * i / sides
                r = 1 - folds * (i % 2)
                offset = across * (rx*cos(a)) + back * (rz*sin(a))
                self.point(style[1] if len(style) > 1 else bone, p + r * offset,
                           style[0] if style else paint, finish)
            if k:
                self.join(start+(k-1)*sides, sides)
        for first in (True, False):
            a = start if first else start+(len(rings)-1)*sides
            for i in range(1, sides-1):
                self.tris.append((a, a+i+1, a+i) if first else (a, a+i, a+i+1))

    def round_lofts(self):
        """Round coarse cross-sections after fitting armour, fingers and muscle.

        Keep the original points, including any pins used by neighbouring panels.
        Each ring carries one skin influence pair. The new points inherit it.
        """
        remove = set()
        for start, face, n, rows in self._sections:
            steps = round(20/n)
            end = start+n*rows
            if end > len(self.xyz) or self.tris[face:face+1] != [(start,start+1,start+n)]:
                continue  # Some workshops rebuild a whole primitive during fitting.
            indices = np.arange(start,end).reshape(rows,n)
            if any(any(self.bones[i] != self.bones[r[0]] or self.weights[i] != self.weights[r[0]]
                       for i in r) for r in indices):
                continue
            if len({(len(f), f[0]) for f in self.finish[start:end]}) != 1:
                continue
            points = np.asarray(self.xyz[start:end]).reshape(rows,n,3)
            # Periodic cubic Hermite interpolation around the tailored outline.
            tangents = (np.roll(points,-1,1)-np.roll(points,1,1))*.5
            t = np.arange(1,steps)[None,None,:,None]/steps
            between = (points[:,:,None]*(1-t)**2*(1+2*t)
                       + np.roll(points,-1,1)[:,:,None]*t*t*(3-2*t)
                       + t*(1-t)*((1-t)*tangents[:,:,None]-t*np.roll(tangents,-1,1)[:,:,None]))
            between[:,:,:,1] = np.maximum(between[:,:,:,1], points[:,:,1].min())
            expanded = np.empty((rows,n,steps),dtype=int)
            expanded[:,:,0] = indices
            added = np.arange(len(self.xyz),len(self.xyz)+rows*n*(steps-1))
            expanded[:,:,1:] = added.reshape(rows,n,steps-1)
            grid = expanded.reshape(rows,n*steps)
            faces = []
            for lower, upper in zip(grid,grid[1:]):
                for a,b,c,d in zip(lower,np.roll(lower,-1),upper,np.roll(upper,-1)):
                    faces.extend([(a,b,c),(b,d,c)])
            for i in range(1,n*steps-1):
                faces.extend([(grid[0,0],grid[0,i+1],grid[0,i]),(grid[-1,0],grid[-1,i],grid[-1,i+1])])
            # Avoid flat fans at very small or intentionally pinched tips.
            local = np.concatenate((points[:,:,None],between),axis=2).reshape(rows,n*steps,3)
            caps = local[[0,-1]]
            spoke = caps[:,1:]-caps[:,:1]
            if np.linalg.norm(np.cross(spoke[:,:-1],spoke[:,1:]),axis=2).min() <= 1e-10:
                continue
            remove.update(range(face,face+2*n*rows-4))
            self.tris.extend(faces)
            self.xyz.extend(between.reshape(-1,3))
            for attr in (self.bones,self.weights):
                attr.extend([value for value in attr[start:end] for _ in range(steps-1)])
            for attr in (self.colours,self.finish):
                values = np.asarray(attr[start:end]).reshape(rows,n,1,-1)
                interp = ((1-t)*values + t*np.roll(values,-1,1)).reshape(len(added),-1)
                if attr is self.finish:
                    interp[:,0] = values[0,0,0,0]
                    attr.extend(map(tuple,interp))
                else:
                    attr.extend(interp)
        self.tris = [tri for i,tri in enumerate(self.tris) if i not in remove]
        self._sections.clear()

    def tube(self, bone, paint, a, b, radius, end=None, n=6, finish=CLOTH, tip=None):
        d = unit(b-a)
        u = Z if abs(d[2]) < .9 else X
        end = radius if end is None else end
        self.loft(bone, paint, [(a, radius, radius), (b, end, end, paint, bone if tip is None else tip)],
                  n, finish, d, u)

    def oval(self, bone, paint, c, size, n=7, finish=CLOTH):
        x, y, z = size
        self.loft(bone, paint, [(c-.79*y*Y, x*.59, z*.59), (c, x, z),
                               (c+.79*y*Y, x*.59, z*.59)], n, finish)

    def spike(self, bone, paint, a, tip, radius, finish=METAL, n=5):
        d = unit(tip-a)
        u = unit(np.cross(d, Z if abs(d[2]) < .9 else X))
        w = np.cross(d, u)
        start = self.point(bone, tip, paint, finish)
        for i in range(n):
            theta = tau*i/n
            self.point(bone, a+radius*(u*cos(theta)+w*sin(theta)), paint, finish)
            self.tris.append((start, start+1+i, start+1+(i+1) % n))
        for i in range(1, n-1):
            self.tris.append((start+1, start+2+i, start+1+i))

    def vane(self, bone, a, b, width, normal, base, tip, finish=CLOTH, bend=0):
        """Double-sided, ridged blade with a tapered, individually curved tip."""
        axis = unit(b-a)
        edge = unit(np.cross(normal, axis))
        face = np.cross(axis, edge)
        first = self.point(bone, a, base, finish)
        for t, w, col in ((.32, 1, base), (.76, .68, tip)):
            p = a+(b-a)*t + face*(width*bend)
            for x, y in ((-w, 0), (0, -w*.28), (w, 0), (0, w*.4)):
                self.point(bone, p+width*(x*edge+y*face), col, finish)
        self.join(first+1, 4)
        end = self.point(bone, b, tip, finish)
        for i in range(4):
            j = (i+1) % 4
            self.tris.extend([(first, first+1+j, first+1+i), (end, first+5+i, first+5+j)])

    def sun(self, bone, p, normal, r, shine=False, rays=8):
        normal = unit(normal)
        u = unit(np.cross(Y, normal))
        w = np.cross(normal, u)
        finish = LIGHT if shine else METAL
        peak = self.point(bone, p+normal*r*.22, EDGE, finish)
        for i in range(2*rays):
            a = tau*i/(2*rays)
            self.point(bone, p + (u*cos(a)+w*sin(a))*r*(.39 if i % 2 else 1), GOLD, finish)
            self.tris.append((peak, peak+1+i, peak+1+(i+1) % (2*rays)))
        self.tube(bone, EDGE, p, p+normal*r*.25, r*.34, r*.25, 8, finish)

    def normals(self):
        points, triangles = np.array(self.xyz), np.array(self.tris)
        a, b, c = points[triangles].transpose((1, 0, 2))
        normals = np.zeros_like(points)
        face = np.cross(b-a, c-a)
        length = np.linalg.norm(face, axis=1)
        assert min(length) > 1e-10, (self.name, np.argmin(length))
        direction = face/length[:, None]
        for i, col in enumerate(triangles.T):
            if self.angle_normals:
                # Triangulated caps contribute their actual corner angles. A fan
                # of ten triangles must not pull the whole rim toward one vertex.
                u = points[triangles[:, (i+1) % 3]] - points[col]
                w = points[triangles[:, (i+2) % 3]] - points[col]
                angle = np.arctan2(length, (u*w).sum(1))
                np.add.at(normals, col, direction*angle[:, None])
            else:
                np.add.at(normals, col, direction)
        return normals/np.linalg.norm(normals, axis=1)[:, None]
