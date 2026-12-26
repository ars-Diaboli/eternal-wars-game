"""Broken fault scarps and scree, with a continuous atlas strip for the fissure bed."""
from math import cos, sin, tau
import random

import numpy as np

from landscape_finish import sky_access


# Fitted heights at travel zoom. The fire meshes are also used under other terrain paints.
HEIGHT = {
    'down_dead': .398, 'down_deep': .415, 'down_fire': .338, 'down_moor': .408,
    'down_wet': .407, 'long_fire': .355, 'short_dead': .440, 'short_fire': .354,
    'short_green': .390, 'short_moor': .359,
}


class Rift:
    def __init__(self, path, pattern, biome):
        self.key = path.stem.removeprefix('scenery_fissure_')
        self.biome = biome
        self.u = random.Random(self.key).uniform
        self.diagonal = pattern == 'B./.B'
        self.length = len(pattern.split('/')[0])
        self.points, self.tint, self.floor, self.faces, self.zones = [], [], [], [], []

    def vertex(self, point, light, uv=(0, 0)):
        self.points.append(point)
        self.tint.append(light)
        self.floor.append(uv)
        return len(self.points)-1

    def triangle(self, i, j, k, zone):
        self.faces.append((i, j, k))
        self.zones.append(zone)

    def position(self, along, cross, y, cell):
        if self.diagonal:
            return (cell + along - cross, y, cell + along + cross)
        return (along, y, .5 + cross)

    def section(self, cell):
        """One strip per continuous piece of ground. Diagonal masks meet only at a corner."""
        u = self.u
        long = self.length == 3
        steps = 20 if self.diagonal else (67 if long else 38)
        length = 1 if self.diagonal else self.length
        phase = u(0, tau)
        previous = {}
        self.banks = []
        for i in range(steps+1):
            t = (i + (u(-.29, .29) if 0 < i < steps else 0)) / steps
            x = .043 + (length-.086)*t
            fade = min(1, .09 + min(t, 1-t)*8)
            # A narrowing end of the cleft follows the corner of each diagonal cell.
            if self.diagonal:
                span = min(min(x, 1-x)*.96, .234 + .039*sin(9*t+phase))
            else:
                span = .47*(.17+.83*fade)
            bend = .246*sin(t*8 + phase) + .084*sin(t*21 - phase) + u(-.055, .056)
            axis = span*bend
            half = span*(.254 + .086*cos(17*t+phase) + u(-.036, .064))
            # Leave rock below the channel on rolling ground. Both tips still
            # meet the terrain inside the blocked cell.
            bed = .113 + .011*sin(9*t+phase) + u(-.004, .004)
            # Bury both open ends, including the two ends facing each other
            # across a diagonal tile corner. Do not span the playable cells.
            if i in (0, steps):
                bed = -.054
            longitudinal = .52 + .46*((cell+t)/2 if self.diagonal else t)
            centre = self.vertex(self.position(x, axis, bed, cell), 1, (longitudinal, .75))
            banks = []
            for side in (-1, 1):
                rim = half * u(.81, 1.16)
                distance = (span - axis*side)*u(.69, 1)
                direction = t * (21 if long else 13) + phase
                broken = .52 + .21*sin(direction*1.61 - side) + .17*cos(direction+side)
                rise = (.061 + broken*.21 + u(-.047, .042)) * fade
                wall = .72 if side * sin(direction*.64) > .27 else 1
                edge = axis + side*rim
                banks.append((edge, axis + side*distance, rise*wall))
                # The lips displace in opposing directions above the floor.
                # A reverse step at the upper break makes the face overhang.
                row = [centre]
                for f, h, light in [(.63, .002, .97), (1, .009, .79)]:
                    point = self.position(x, axis + side*rim*f, bed + (h if 0 < i < steps else 0), cell)
                    row.append(self.vertex(point, light, (longitudinal, .75 + .23*side*f)))
                for f, h, light in [(.053, .41, .59), (.019, .84, .83), (.168, 1, 1.07),
                                    (.36, .86, 1), (.59, .54, .91), (.78, .35, .89), (1, 0, .79)]:
                    offset = rim + (distance-rim)*(f + u(-.029, .029))
                    offset = min(offset, span-axis*side)
                    y = -.054 if f == 1 else bed + h*rise*wall + u(-.021, .021)
                    if i in (0, steps):
                        y = bed
                    row.append(self.vertex(self.position(x, axis+side*offset, y, cell), light))
                if i:
                    last = previous[side]
                    for j, zone in enumerate((3, 3, 1, 1, 1, 2, 1, 0, 0)):
                        if side < 0:
                            self.triangle(last[j], row[j], last[j+1], zone)
                            self.triangle(row[j], row[j+1], last[j+1], zone)
                        else:
                            self.triangle(last[j], last[j+1], row[j], zone)
                            self.triangle(row[j], last[j+1], row[j+1], zone)
                previous[side] = row
            self.banks.append((x, *banks))
        self.fragments(cell, steps)

    def shard(self, x, z, width, depth, h, angle, cell, chip):
        """Lean split slabs away from the seam and bury their feet in the talus."""
        u = self.u
        n = 5 if chip else 8
        profile = [(0, 1), (1, .62)] if chip else [(0, 1), (.47, .93), (.87, .78), (1, .56)]
        phase, tilt, roll = u(0, tau), u(-.27, .29), u(-.18, .18)
        contour = [(a, u(.74, 1.17), u(-.079, .079)) for a in (phase + j*tau/n for j in range(n))]
        tone = u(.79, 1.12)
        last = []
        for t, r in profile:
            row = []
            for a, distance, crack in contour:
                w = width * (r*cos(a)*distance + tilt*t)
                d = depth * (r*sin(a)*distance + roll*t)
                dx = w*cos(angle) - d*sin(angle)
                dz = w*sin(angle) + d*cos(angle)
                y = -.031 + t*h*(1 + crack + tilt*sin(a) - roll*cos(a))
                # Stay inside this rectangle, even for the tips of displaced shards.
                px = min(cell + (1 if self.diagonal else self.length) - .036, max(cell+.036, x+dx))
                pz = min(cell+.964, max(cell+.036, z+dz))
                row.append(self.vertex((px, y, pz), tone*(.73+.32*t)))
            if last:
                for j in range(n):
                    self.triangle(last[j-1], row[j-1], last[j], 0 if chip else 1)
                    self.triangle(last[j], row[j-1], row[j], 0 if chip else 1)
            last = row
        for j in range(1, n-1):
            self.triangle(last[0], last[j+1], last[j], 0 if chip else 2)

    def fragments(self, cell, steps):
        u = self.u
        count = 5 if self.diagonal else (22 if self.length == 3 else 10)
        for index in range(count):
            margin = .19 if self.diagonal else .078
            j = round(steps*(margin+(1-2*margin)*(index+u(.13, .87))/count))
            x, left, right = self.banks[j]
            edge, border, rise = left if index % 2 else right
            size = abs(border-edge)
            if size < .076:
                continue
            angle = (.785 if self.diagonal else 0) + u(-.61, .61)
            across = u(.29, .57)
            for k in range(6):
                chip = k > 1
                t = across if k == 0 else u(.49, .85)
                position = x + (u(-.027, .027) if k else 0)
                px, _, pz = self.position(position, edge + (border-edge)*t, 0, cell)
                width = u(.032, .077) if chip else u(.087, .162)
                depth = min(size*.374, width*u(.53, .97))
                height = rise*(1-t) + (.181 if chip else u(.197, .294))
                self.shard(px, pz, width, depth, height, angle+u(-.35, .36), cell, chip)

    def save(self, path, export):
        p = np.asarray(self.points)
        p -= [self.length/2, 0, 1 if self.diagonal else .5]
        p[:, 1] *= HEIGHT[self.key] / np.ptp(p[:, 1])
        f = np.asarray(self.faces)
        a, b, c = p[f].transpose(1, 0, 2)
        flat = np.cross(b-a, c-a)
        axis = np.argmax(abs(flat), axis=1)[:, None]
        side = np.take_along_axis(flat, axis, axis=1) < 0
        group = f + (axis + 3*side)*len(p)
        smooth = np.zeros((len(p)*6, 3))
        for j in range(3):
            np.add.at(smooth, group[:, j], flat)
        n = smooth[group]
        n /= np.maximum(1e-12, np.linalg.norm(n, axis=2, keepdims=True))

        zone = np.asarray(self.zones)
        x, y, z = p[f].transpose(2, 0, 1)
        uv = np.stack((np.where(axis == 0, z, x), np.where(axis == 1, z, -y)), axis=2)
        uv *= [.46 / self.length, .23 if self.diagonal else .44]
        uv += .25 + .5*np.stack((zone % 2, zone // 2), axis=1)[:, None, :]
        floor = zone == 3
        uv[floor] = np.asarray(self.floor)[f[floor]]
        light = np.asarray(self.tint)[f]
        # Preserve the intensity of the shared emission mask on the bed.
        light[~floor] *= .46 + .54*sky_access(p, f)[f[~floor]]
        colors = np.repeat(light[..., None], 3, axis=2)
        corners = np.concatenate((p[f], colors*255, n, uv), axis=2).reshape(-1, 11)
        rows, indices = np.unique(corners, axis=0, return_inverse=True)
        maps = ('drift_'+self.biome, 'drift_normal', 'drift_orm')
        return export(path, rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], maps))


def build(path, pattern, biome, export):
    scene = Rift(path, pattern, biome)
    scene.section(0)
    if scene.diagonal:
        scene.section(1)
    return scene.save(path, export)
