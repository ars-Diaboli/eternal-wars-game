"""Two fitted landforms for each walkable ground. Build in a staging folder."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import Plot, bark, leaf, radial, vec
from scenery_parts import unit, up
from stone_scenery import export

# Bedrock, weathered band and exposed cap, in linear vertex colour.
granite = (.38, .39, .404)
chalk = (.88, .805, .65)
ochre = (.704, .319, .123)
sand = (.93, .638, .327)
slate = (.224, .248, .29)
basalt = (.129, .107, .119)
coal = (.048, .042, .055)
ice = (.372, .667, .862)
snow = (.957, .971, 1)
moss = (.22, .346, .071)

# Heights and radii at successive breaks of slope. Overhangs and bedding planes
# survive simplification as edges instead of being painted onto a smooth dome.
PROFILES = {
    "round": [(0, .91), (.32, 1), (.68, .852), (.9, .623), (1, .317)],
    "block": [(0, 1), (.56, .93), (.84, .893), (1, .686)],
    "fang": [(0, 1), (.32, .708), (.68, .521), (.89, .216), (1, .066)],
    "fin": [(0, 1), (.24, .877), (.74, .646), (.91, .542), (1, .31)],
    "strata": [(0, 1), (.25, .923), (.28, .79), (.48, .82), (.52, .69), (.74, .647),
               (.78, .711), (.944, .698), (1, .633)],
    "mushroom": [(0, 1), (.266, .678), (.642, .494), (.744, .97), (.859, 1), (1, .69)],
    "pillar": [(0, 1), (.438, .971), (.819, .923), (.961, .882), (1, .762)],
    "shale": [(0, 1), (.152, .949), (.18, .776), (.31, .796), (.387, .929),
              (.606, .834), (.643, .718), (.817, .72), (.848, .796), (1, .722)],
    "ridge": [(0, 1), (.23, .772), (.553, .591), (.803, .271), (.94, .176), (1, .071)],
}

BEDS = {
    "pasture": (granite, chalk, moss),
    "gully": (ochre, sand, (.76, .454, .19)),
    "tilted": ((.449, .246, .155), ochre, sand),
    "granite": (slate, granite, (.665, .615, .526)),
    "roots": ((.215, .217, .157), (.374, .329, .211), moss),
    "caprock": (ochre, sand, (.453, .186, .126)),
    "arete": (slate, (.517, .548, .596), snow),
    "caldera": (basalt, (.745, .119, .018), (.256, .159, .122)),
    "cavern": ((.271, .199, .347), (.453, .402, .495), (.766, .656, .715)),
    "dunes": (sand, ochre, (.99, .758, .399)),
    "fen": ((.171, .221, .183), (.398, .417, .299), (.37, .426, .105)),
    "chalk": ((.505, .502, .473), (.712, .657, .55), chalk),
    "serac": ((.13, .394, .503), ice, snow),
    "reef": ((.121, .185, .2), (.274, .339, .321), (.54, .58, .522)),
    "fang": ((.126, .088, .157), (.342, .221, .276), (.769, .649, .486)),
    "talus": (slate, granite, (.609, .558, .491)),
    "moraine": ((.335, .239, .206), (.69, .328, .139), (.501, .446, .348)),
    "frost": (granite, (.644, .663, .66), (.777, .821, .861)),
    "seam": ((.23, .214, .216), coal, (.437, .358, .281)),
}


class Formation(Plot):
    def __init__(self, kind, peak):
        super().__init__(("peak_" if peak else "tor_")+kind)
        self.kind = kind
        self.peak = peak
        self.tidal = kind in ("fen", "chalk", "reef")
        self.colours = np.array(BEDS[kind])

    def footprint_scale(self, width, depth):
        """Allow 10% growth and a 7.2 degree turn either way. Single cells can turn freely."""
        x, _, z = np.abs([v[0] for v in self.vertices]).T
        if width == depth == 1:
            return .444/np.hypot(x, z).max()
        return min(.444*width/(x+.126*z).max(), .444*depth/(z+.126*x).max())

    def rock(self, x, z, width, depth, height, shape, lean=0, angle=0, *, sides=9, base=0):
        """One body with continuous joints, weathering across layers and UVs at stone scale."""
        rng = self.rng
        profile = PROFILES[shape]
        slope = rng.uniform(-.164, .164)
        phase = rng.random()*tau
        joints = [(i*tau/sides+phase, rng.uniform(.808, 1.126), rng.uniform(-.074, .059))
                  for i in range(sides)]
        tones = self.colours*rng.uniform(.78, 1.145)
        c, s = cos(angle), sin(angle)
        centre = vec([x, base, z])
        if self.tidal and base == 0:
            centre[1] = -.263
            height += .263
        last = []
        for j, (h, scale) in enumerate(profile):
            ring = []
            for a, distance, split in joints:
                r = scale*distance*rng.uniform(.956, 1.046)
                u, v = width*r*cos(a)+lean*h, depth*r*sin(a)
                rise = height*h*(1+split+cos(a)*slope)
                ring.append(centre+vec([c*u+s*v, rise, c*v-s*u]))
            if last:
                bed = 2 if h >= .91 else (1 if j%3 == 2 else 0)
                for k, point in enumerate(ring):
                    a, b, d = last[k-1], last[k], ring[k-1]
                    tint = tones[bed]*rng.uniform(.822, 1.18)*(.69+.31*h)
                    self.facet(a, d, point, tint)
                    self.facet(a, point, b, tint)
            last = ring
        tip = np.mean(ring, axis=0)+up*height*.028
        for k, point in enumerate(ring):
            self.facet(point, ring[k-1], tip, tones[2]*rng.uniform(.876, 1.19))

    def facet(self, a, b, c, tint):
        n = unit(np.cross(b-a, c-a))
        first = len(self.vertices)
        uv = [i for i in range(3) if i != np.argmax(abs(n))]
        for pos in (a, b, c):
            self.vertices.append((pos, n, tuple(pos[uv]*.77), tint*(.85+.17*n[1])))
        self.faces.append((first, first+1, first+2))

    def ridge(self, count, shape, width, depth, lean, height, angle=0):
        for i in range(count):
            u = i/(count-1)-.5
            z = self.rng.uniform(-.23, .18)
            h = height*(1-abs(u)*.86)*self.rng.uniform(.74, 1.18)
            self.rock(u*1.384, z-u*.38, width, depth, h, shape, lean, angle)

    def ring(self, count, shape, radius, width, height, opening=0):
        for i in range(count):
            a = tau*(i+.22)/count
            if abs(a-tau/4) < opening:
                continue
            h = height*(.76-.297*sin(a))*self.rng.uniform(.66, 1.21)
            self.rock(cos(a)*radius, sin(a)*radius, width, width*.76, h,
                      shape, width*.51, tau/2-a, sides=7)

    def build(self):
        big, kind = self.peak, self.kind
        if kind == "pasture":
            if big:
                self.rock(0, -.09, .815, .726, .993, "round")
            self.ring(7 if big else 5, "round", .64 if big else .48, .412, .746)
        elif kind == "gully":
            self.rock(-.18, -.15, .729, .736, 1.387 if big else .547, "strata", -.17)
            self.ridge(5 if big else 3, "fin" if big else "strata", .274, .569, .08, .805 if big else .398)
        elif kind == "tilted":
            self.ridge(5 if big else 3, "fin", .265, .683, .394, 1.585 if big else .98, -.318)
        elif kind == "granite":
            for i, (x, z) in enumerate(((-.299, -.274), (.397, .068), (-.425, .418), (.331, -.525))):
                self.rock(x, z, .547, .48, (1.84 if big else .864)*(1-.173*i),
                          "ridge" if big else "block", .123*(-1)**i)
        elif kind == "roots":
            for side in (-1, 1):
                self.rock(.393*side, -.089, .467, .706, (1.237 if big else .736)*(.951+.185*side),
                          "block" if big else "round", side*.137)
                for i in range(4):
                    origin = vec([.42*side, .884 if big else .488, -.33+.167*i])
                    knee = vec([side*(.694+.042*i), .396, .211+i*.106])
                    self.stem(origin, knee, .079, bark, 6, .051)
                    self.stem(knee, (.42*side, 0, .782), .051, bark, 5, .012)
        elif kind == "caprock":
            self.ridge(4 if big else 2, "mushroom", .332 if big else .482, .425, -.084, 1.91 if big else 1.11)
            self.rock(.037, -.248, .297, .316, 1.646 if big else .56, "mushroom", -.082)
        elif kind == "arete":
            if big:
                self.ridge(5, "ridge", .62, .661, .17, 1.936, .125)
                self.rock(-.26, -.085, .601, .628, 1.799, "fang", -.121)
            else:
                self.ridge(4, "round", .392, .534, 0, 1.143)
        elif kind == "caldera":
            self.ring(13 if big else 8, "fin" if big else "round", .588, .419, 1.28 if big else .75, .48 if big else 0)
            if not big:
                self.rock(0, -.1, .417, .462, .56, "round")
        elif kind == "cavern":
            self.ridge(7 if big else 5, "fang" if big else "pillar", .286, .391, -.088, 2.096 if big else .961)
            self.ring(10, "fang", .656, .238, 1.105 if big else .677)
        elif kind == "dunes":
            if big:
                self.rock(-.093, -.23, 1.046, .786, 1.234, "strata", .133, sides=13)
                self.rock(.422, .265, .449, .549, .753, "strata")
            else:
                self.ridge(4, "fin", .415, .36, -.319, .749, .86)
        elif kind == "fen":
            self.ridge(4 if big else 3, "pillar" if big else "round", .313 if big else .524, .452, -.043,
                       1.564 if big else .565)
            self.rock(-.219, .493, .467, .351, .546 if big else .216, "round")
        elif kind == "chalk":
            if big:
                for side in (-1, 1):
                    self.rock(.686*side, -.18, .339, .49, 1.154, "pillar", -.09*side)
                self.rock(.008, -.18, .778, .409, .377, "block", base=.812)
                self.rock(-.583, .551, .265, .347, .667, "pillar")
            else:
                self.ridge(3, "strata", .421, .598, .022, .734, .378)
        elif kind == "serac":
            self.ridge(5 if big else 4, "pillar" if big else "block", .28, .639, .267,
                       1.592 if big else .616, -.524)
            self.rock(-.436, .47, .364, .346, .862 if big else .392, "block", -.261)
        elif kind == "reef":
            self.ring(11 if big else 14, "pillar" if big else "round", .651, .306, 1.265 if big else .41, .531)
        elif kind == "fang":
            self.ring(9 if big else 6, "fang", .447, .314, 1.623 if big else .918)
            if big:
                self.rock(-.135, -.14, .493, .541, 1.967, "fang", -.22)
        elif kind == "talus":
            if big:
                self.ridge(5, "ridge", .491, .629, -.194, 1.688, -.396)
            for i in range(17):
                x = self.rng.uniform(-.779, .784)
                self.rock(x, self.rng.uniform(.135 if big else -.519, .665), .246, .284,
                          self.rng.uniform(.143, .516), "fin", -.185, .449, sides=6)
        elif kind == "moraine":
            self.ridge(6, "round", .271, .32, 0, .56, .34)
            if big:
                self.rock(-.214, -.14, .688, .761, 1.798, "ridge", -.317)
                self.rock(.417, .101, .556, .538, .991, "shale", -.249)
        elif kind == "frost":
            self.ring(13, "round", .727, .263, .414)
            if big:
                self.ridge(3, "block", .34, .486, -.221, 1.59)
            else:
                self.ring(6, "block", .318, .163, .307)
        elif kind == "seam":
            self.ridge(3 if big else 5, "shale", .516 if big else .318, .58, -.237, 1.291 if big else .714, .215)
        else:
            raise ValueError(kind)


class Landform(Formation):
    """Eroded faces on the two sizes of standalone scenery. Other kits use Formation."""
    def rock(self, x, z, width, depth, height, shape, lean=0, angle=0, *, sides=9, base=0):
        self.split_faces = max(width, depth, height) >= .389
        self.exposure = self.rng.uniform(.71, 1.09)
        super().rock(x, z, width, depth, height, shape, lean, angle, sides=sides, base=base)

    def facet(self, a, b, c, tint):
        # Midpoints on coincident edges receive identical displacement in the finish pass.
        # Keep joints intact across adjacent faces and split the broad walls only.
        tone = tint*.51+self.colours[0]*.49
        if self.kind in ("caldera", "cavern", "fang"):
            tone = tint*.29+self.colours[0]*.71
        tone *= self.exposure
        if self.split_faces:
            ab, bc, ca = (a+b)*.5, (b+c)*.5, (c+a)*.5
            for tri in ((a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)):
                super().facet(*tri, tone)
        else:
            super().facet(a, b, c, tone)

    def ring(self, count, shape, radius, width, height, opening=0):
        # Group around one scarp with a lower, breached margin on the downhill side.
        for i in range(count):
            angle = tau*(i+self.rng.uniform(-.17, .37))/count
            if abs(angle-tau/4) < opening:
                continue
            r = radius*self.rng.uniform(.78, 1.18)
            w = width*self.rng.uniform(.77, 1.21)
            h = height*(.83-.36*sin(angle+.47))*self.rng.uniform(.57, 1.19)
            self.rock(cos(angle)*r, sin(angle)*r*.83, w, width*.83, h, shape,
                      width*self.rng.uniform(-.42, .53), tau/2-angle, sides=6)

    def ridge(self, count, shape, width, depth, lean, height, angle=0):
        for i in range(count):
            u = i/(count-1)-.5
            h = height*(1-abs(u+.118)*.94)*self.rng.uniform(.69, 1.29)
            self.rock(u*1.453, self.rng.uniform(-.26, .21)-u*.38,
                      width*self.rng.uniform(.71, 1.27), depth, h, shape,
                      lean*self.rng.uniform(.54, 1.19), angle+.153*sin(i))

    def apron(self):
        # Gravity sorts a run of fractured stone below the main bedding plane.
        from landscape_finish import grass
        cap = 9600 if self.peak else 5700
        heading = self.rng.uniform(.33, 2.71)
        for i in range(34 if self.peak else 21):
            if len(self.faces)+162 > cap:
                break
            a = heading+self.rng.uniform(-1.27, 1.27)
            distance = self.rng.uniform(.463, 1.022)
            v = radial(a)*distance
            r = (.43-.312*distance)*self.rng.uniform(.55, 1.24)
            h = r*self.rng.uniform(.62, 1.26)
            shape = "fin" if self.kind in ("serac", "tilted", "granite", "seam") else "block"
            self.rock(v[0], v[2], r, r*.78, h, shape, -.37*r, heading+.37*sin(i), sides=5)
        for i in range(51 if self.peak else 33):
            if len(self.faces)+44 > cap:
                break
            a = self.rng.uniform(0, tau)
            pos = radial(a)*self.rng.uniform(.714, 1.097)
            r = self.rng.uniform(.018, .112)
            self.tuft(pos+up*.017, vec([1.37, .649, .89])*r, self.colours[0]*
                      self.rng.uniform(.637, 1.238), 5, 2, .34)
            if self.kind in ("pasture", "roots", "fen", "gully") and i%2 == 0:
                grass(self, pos, self.rng.uniform(.108, .293))


def fit(p):
    # Keep one corner walkable on a peak. Align the long axis with the diagonal
    # and taper its front-right slope within the two adjacent blocked cells.
    xyz = np.asarray([v[0] for v in p.vertices])
    extent = np.max(abs(xyz[:, [0, 2]]))
    factor = (1.066 if p.peak else .761)/extent
    for i, (point, normal, uv, tint) in enumerate(p.vertices):
        point = point*factor
        if p.peak:
            point -= vec([.104, 0, .104])
            total = point[0]+point[2]
            if total > .49:
                # Smooth compression along the bisector. Apply the inverse transpose
                # of the local stretch to the corresponding normal component.
                stretch = 1+(total-.49)/.293
                point -= vec([1, 0, 1])*(total-.49)*(1-1/stretch)*.5
                normal = unit(normal+vec([1, 0, 1])*(normal[0]+normal[2])*(stretch**2-1)*.5)
        if not p.tidal:
            point[1] = max(0, point[1])
        p.vertices[i] = point, normal, uv, tint


def assemble(folder):
    from rock_weathering import weather
    folder.mkdir(exist_ok=True, parents=True)
    for kind in BEDS:
        for big in (False, True):
            p = Landform(kind, big)
            p.build()
            p.apron()
            weather(p)
            fit(p)
            name = ("peak_" if big else "tor_")+kind
            texture = "chalk_scree" if kind in ("chalk", "arete", "serac", "frost") else (
                "ochre_hoodoos" if kind in ("gully", "tilted", "caprock", "dunes") else "basalt_pipes")
            export(p, folder, name, 10000 if big else 6000, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
