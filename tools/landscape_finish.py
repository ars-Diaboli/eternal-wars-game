"""Weathering, ground contact and open vegetation for the landscape kit."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, radial, vec
from scenery_parts import unit, up
from terrain_formations import Formation

sedge = vec([.177, .165, .067])
peat = vec([.096, .071, .047])
flint = vec([.186, .179, .158])


def sky_access(points, triangles):
    """Sample the upper hemisphere offline. Store crevice shading, never a fixed sun shadow."""
    # Splat triangle interiors as well as corners so a broad roof shelters its posts.
    span = np.ptp(points, axis=0).max()
    samples = [points]
    faces = points[triangles]
    length = np.ptp(faces, axis=1).max(axis=1)
    for n in (2, 4, 8, 16, 32):
        group = faces[(length > span*n/100) & (length <= span*n/50 if n < 32 else True)]
        if not len(group):
            continue
        a, b = np.tril_indices(n+1)
        bary = np.stack((n-a, a-b, b), axis=1)/n
        samples.append((bary @ group).reshape(-1, 3))
    cloud = np.vstack(samples)
    visible = np.zeros(len(points))
    for i in range(16):
        d = radial(i*2.4)
        height = (i+.5)/16
        eye = d*(1-height**2)**.5+up*height
        tangent = np.cross(d, up)
        x, y, depth = (cloud @ np.stack((tangent, np.cross(eye, tangent), eye)).T).T
        ix = np.floor((x-x.min())*46/span).astype(int)
        iy = np.floor((y-y.min())*46/span).astype(int)
        pixel = ix+(ix.max()+1)*iy
        front = np.full(pixel.max()+1, -np.inf)
        np.maximum.at(front, pixel, depth)
        gap = (front[pixel[:len(points)]]-depth[:len(points)])/span
        visible += np.clip(1.7-32*gap, 0, 1)
    return .31+.69*visible/16


class Landscape(Formation):
    def __init__(self, bed, name):
        super().__init__(bed, False)
        self.rng.seed(name)
        self.timber = set()

    def stem(self, *args, **kwargs):
        start = len(self.vertices)
        super().stem(*args, **kwargs)
        self.timber.update(range(start, len(self.vertices)))

    def finish(self, scale):
        """Fit after wear. Keep all four atlas regions inset for the 256 px sheet."""
        points, normals, uv, tint = map(np.array, zip(*self.vertices))
        x, y, z = points.T.copy()
        # Continuous offsets keep shared edges closed, even across face and UV splits.
        phase = np.sin(11*x+7*z-5*y)+.52*np.sin(29*z+17*x+12*y)
        ripple = np.sin(21*y+13*z+9*x)*np.cos(8*x-17*z)
        points[:, 0] += .008*phase
        points[:, 2] += .009*ripple
        relief = y+np.clip(y, 0, .06)*(.17*phase+.16*ripple)
        points[:, 1] = relief if self.tidal else np.maximum(0, relief)
        points *= scale
        light = sky_access(points, self.faces)
        # Diffuse dirt at contact, lichen on the damp side and wear on exposed ridges.
        high = np.clip(y*9, 0, 1)
        value = tint @ [.24, .65, .11]
        red, green, blue = tint.T
        foliage = (green > red*1.12) & (blue < green*.7)
        water = (green > red*1.45) & ~foliage
        wood = (red > green*1.26) & (blue < green*.66)
        wood &= np.isin(np.arange(len(y)), list(self.timber)) | (uv[:, 1] < .5) & (
            np.isclose(uv[:, 1], .03) | np.isclose(uv[:, 1], .47))
        # Never split an individual face between regions, including a turned end cap.
        faces = np.array(self.faces)
        # Both left quadrants are timber. The upper right is fine linen, the
        # lower right is mottled and cracked, appropriate for earth and stone.
        region = np.select([water, foliage, wood], [1, 1, 0], default=3)
        while True:
            mixed = faces[np.ptp(region[faces], axis=1) > 0]
            if not len(mixed):
                break
            np.maximum.at(region, mixed.ravel(), np.repeat(region[mixed].max(axis=1), 3))
        # Map planar facets along their broadest two axes. Keep a continuous
        # oblique projection across curved faces with shared, varying normals.
        mapped = np.column_stack((x+.14*z-.48*y, z-.61*y+.09*x))
        flat = faces[np.ptp(normals[faces], axis=1).max(axis=1) < .001]
        for axis, pair in enumerate(((2, 1), (0, 2), (0, 1))):
            ids = flat[np.abs(normals[flat[:, 0]]).argmax(axis=1) == axis].ravel()
            mapped[ids] = points[ids][:, pair]
        atlas = .25+.225*np.tanh(mapped*1.53)
        timber = region == 0
        atlas[timber] = .027+.446*np.clip(uv[timber]*[1., 2.], 0, 1)
        atlas += .5*np.column_stack((region%2, region//2))
        shade = value[:, None]
        paint = .61*tint+.39*shade
        paint[foliage] = (.57*tint[foliage]+.43*shade[foliage])*[1.14, .87, .78]
        paint[water] *= [.72, 1.06, 1.05]
        paint[timber] *= [1., .89, .78]
        paint *= (.8+.13*phase+.14*ripple)[:, None]
        paint *= (light*(.56+.44*high))[:, None]
        paint += (np.maximum(0, phase-.83)*light*(1-high*.79))[:, None]*[.048, .058, .026]
        if self.tidal:
            # Dark wet band below the splash line, dry fibres and timber above.
            damp = np.clip((.14-y+.028*phase)/.12, 0, 1)
            paint *= 1-damp[:, None]*[.44, .31, .29]
        self.vertices = list(zip(points, normals, atlas, paint))


def spray(p, base, direction, size, colour, count=10):
    """Alternate tapered leaves along a twig with drooping tips and a light outer edge."""
    along = unit(direction)
    across = unit(np.cross(along, up if abs(along[1]) < .93 else [1, 0, 0]))
    tip = base+along*size
    p.stem(base, tip, size*.037, bark, 3, size*.008)
    for i in range(count):
        t = i/count
        origin = base+(tip-base)*t
        d = across*(-1)**i+along*(.36+t)+up*p.rng.uniform(-.72, .68)
        length = size*(.43-.26*t)*p.rng.uniform(.72, 1.24)
        mid = origin+length*d*.48
        width = unit(np.cross(d, up))*length*.32
        end = origin+length*d-up*.19*length
        p.face([origin, mid-width, end, mid+width], colour*p.rng.uniform(.57, 1.36))


def grass(p, foot, h, count=14):
    for i in range(count):
        d = radial(i*2.4)
        root = foot+d*h*p.rng.uniform(.02, .38)
        side = np.cross(d, up)*h*p.rng.uniform(.025, .078)
        tip = root+(up*p.rng.uniform(.31, 1.23)+d*.5)*h
        p.face([root-side, root+side, tip], sedge*p.rng.uniform(.41, 1.74))


def scree(p, foot, radius, count=9):
    for i in range(count):
        centre = foot+radial(i*2.4)*radius*p.rng.uniform(.08, .96)
        r = radius*p.rng.uniform(.071, .244)
        p.tuft(centre+up*.17*r, vec([1.37, .88, 1.])*r,
               flint*p.rng.uniform(.48, 1.47), 5, 2, .34)


def bank(p, x, z, width, depth, h, colour, base=0):
    """Eroded banks taper into the soil. Offset the crest from the centre."""
    rng = p.rng
    centre = vec([x, base, z])
    peak = centre+vec([width*.15, h, -depth*.16])
    outline = [vec([width*cos(i*tau/15), 0., depth*sin(i*tau/15)])*
               rng.uniform(.78, 1.14) for i in range(15)]
    last = []
    for t, r in [(0, 1), (.43, .72), (.82, .36)]:
        row = [centre+(peak-centre)*t+d*r*rng.uniform(.86, 1.11)+up*h*t*rng.uniform(-.22, .16)
               for d in outline]
        if last:
            for i, v in enumerate(row):
                p.face([last[i-1], row[i-1], v, last[i]], colour*rng.uniform(.64, 1.24))
        last = row
    for i, v in enumerate(last):
        p.face([last[i-1], peak, v], colour*rng.uniform(.68, 1.19))
