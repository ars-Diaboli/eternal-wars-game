"""Broken courtyard walls, domestic ruins and round towers for landscapes.py."""
from math import acos, cos, sin, tau, pi, hypot
import random

import numpy as np

from habitats import unit
from landscape_finish import sky_access


def _plane(x, z, angle=0):
    c, s = cos(angle), sin(angle)
    return lambda a, y, b: (x+c*a-s*b, y, z+s*a+c*b)


class _Yard:
    def __init__(self, path, pattern):
        self.rng = random.Random(path.stem)
        self.u = self.rng.uniform
        self.w, self.d = len(pattern.split('/')[0]), len(pattern.split('/'))
        self.points, self.tints, self.faces, self.regions, self.parts = [], [], [], [], []
        self.grain = []

    def shell(self, rings, shade, surface=1, cap=False, grain=None):
        """Join clipped stone outlines with darker edges along the bed joint."""
        self.grain.append(grain if grain is not None else (0., 0., 0.))
        n = len(rings[0])
        first = len(self.points)
        for i, ring in enumerate(rings):
            for v in ring:
                self.points.append(v)
                self.tints.append(shade * self.u(.93, 1.055) * (1 if i else .76))
            if i:
                for j in range(n):
                    a = first+(i-1)*n+j
                    b = first+(i-1)*n+(j+1)%n
                    self.faces.extend([(a, a+n, b), (a+n, b+n, b)])
        last = first+(len(rings)-1)*n
        for j in range(1, n-1):
            self.faces.append((first, first+j, first+j+1))
        for j in range(1, n-1):
            self.faces.append((last, last+j+1, last+j))
        self.regions.extend([surface]*(len(self.faces)-len(self.regions)-n+2))
        self.regions.extend([2 if cap else surface]*(n-2))
        self.parts.extend([len(self.grain)-1]*(len(self.faces)-len(self.parts)))

    def block(self, frame, start, end, y, h, depth, shade=215, *, cap=False, mortar=False):
        """Dressed sides, irregular spalls on the top arris and a slight tilt."""
        u = self.u
        if mortar:
            self.shell([[frame(a, level, b*depth*.5) for a,b in
                         ((start,-1), (end,-1), (end,1), (start,1))] for level in (y, y+h)], 97)
            return
        mid, length = (start+end)/2, (end-start)
        edge = min(length, h, depth)
        cuts = self.rng.sample(range(4), self.rng.choice((1, 2, 2, 3)))
        corners = []
        for j, (a, b) in enumerate(((-1,-1), (1,-1), (1,1), (-1,1))):
            x, z = a*length*.5, b*depth*.5
            if j in cuts:
                cut = u(.06, .33)*edge
                pair = [(x, z-b*cut), (x-a*cut*u(.6, 1.21), z)]
                corners.extend(pair if j%2 == 0 else pair[::-1])
            else:
                corners.append((x, z))
        tilt = u(-.09, .09)*h/length*(2.5 if cap else 1)
        rise = u(.04, .21)
        rings = [[], [], []]
        for k, (x,z) in enumerate(corners):
            loss = u(.025, .134)*(1.55 if cap else 1)*edge
            level = y+h+tilt*x
            if cap and k == cuts[0]:
                # The broken edge has lost a wedge of its upper bed.
                loss += .16*edge
                level -= .23*h
            rings[0].append(frame(mid+x, y+u(-.025,.053)*h, z))
            rings[1].append(frame(mid+x, level-h*rise-loss*.59, z))
            rings[2].append(frame(mid+x*(1-loss/length), level+u(-.073,.018)*h,
                                  z*(1-1.6*loss/depth)))
        self.shell(rings, shade*u(.81, 1.15), cap=cap)

    def wall(self, frame, start, span, heights, depth=.222, course=.125, width=.252, *, loop=None):
        """The stepped profile describes support at each position after collapse.
        Set fresh joints in each course, leaving recessed bedding behind them.
        """
        u = self.u
        n = len(heights)
        for row in range(max(heights)):
            left = None
            y = -.032+row*course
            for i, top in enumerate([*heights, 0]):
                if top > row and left is None:
                    left = i
                if top > row or left is None:
                    continue
                a, b = start+span*left/n, start+span*i/n
                left = None
                # Set the mortar down from the exposed top, under the deepest
                # chipped corner. The next row closes the joint from above.
                bed = y-.014 if row == 0 else y-.048
                fill = y+course-.048-bed
                if loop is None:
                    self.block(frame, a, b, bed, fill, depth*.83, mortar=True)
                while a < b-.0001:
                    # The arrow loop narrows toward its lintel. Carry the
                    # opening through the recessed joint in the circular wall.
                    stop = b
                    if loop is not None and 3 <= row <= 6:
                        middle = start+span*(loop+.5)/n
                        half = (.083, .064, .061, .041)[row-3]
                        if a < middle < b:
                            if a >= middle-half-.0001:
                                a = middle+half
                                continue
                            stop = middle-half
                    step = width*u(.58, 1.38)
                    end = a+step if a+step < stop-width*.57 else stop
                    if loop is not None:
                        self.block(frame, a, end, bed, fill, depth*.82, mortar=True)
                    col = min(n-1, int(((a+end)*.5-start)*n/span))
                    cap = heights[col] == row+1
                    d = depth*u(.953, 1.062)*(1.11 if row == 0 else 1)
                    self.block(frame, a+.003, end-.003, y+.003, course-.007, d,
                               181 if row == 0 else 218, cap=cap)
                    a = end

    def pier(self, frame, x, height, width, foot, head):
        """Stepped batter with a projecting ledge under the worn cap."""
        n = max(3, round(height/.139))
        for i in range(n):
            t = i/(n-1)
            d = foot*(1-t)+head*t
            half = width*(.55-.108*t)
            if i == n-1:
                half *= 1.23
                d += .047
            self.block(frame, x-half, x+half, -.034+i*height/n, height/n+.002, d,
                       238 if i == n-1 else 209, cap=i == n-1)

    def lancet(self, frame, at, sill, spring, radius, depth, *, broken=False):
        """A pair of circular arcs, each centred on the opposite spring point."""
        band = min(.121, .63*radius)
        self.block(frame, at-radius-band-.032, at+radius+band+.032, sill-.081,
                   .087, depth+.058, 240)
        for sign in (-1, 1):
            pos = at+sign*(radius+band*.5)
            courses = max(2, round((spring-sill)/.14))
            h = (spring-sill)/courses
            for j in range(courses):
                self.block(frame, pos-band*.5, pos+band*.5, sill+h*j, h+.003, depth)
            self.block(frame, pos-band*.68, pos+band*.68, spring-.064, .068, depth+.067, 238)

            def arch(t, layer, side):
                r = 2*radius+layer
                a = t*acos(radius/r)
                return frame(at+sign*(r*cos(a)-radius), spring+r*sin(a), -sign*side)

            spans = 5 if radius > .17 else 4
            count = (2 if sign > 0 else spans-1) if broken else spans
            for i in range(count):
                self.block(arch, i/spans, (i+1)/spans, 0, band, depth, 234,
                           cap=broken and i == count-1)

    def timber(self, a, b, size):
        """A split roof member with splintered ends, grain parallel to the beam."""
        a, b = np.array(a), np.array(b)
        direction = unit(b-a)
        side = unit(np.cross(direction, [0,1,0] if abs(direction[1]) < .99 else [1,0,0]))
        up = np.cross(side, direction)
        rings = []
        for j, end in enumerate((a, b)):
            ring = []
            for v,w in ((-1,-1), (1,-1), (1,1), (-1,1)):
                splinter = self.u(-.59, .24) if j else 0
                ring.append(end+size*(side*v*.5+up*w*.596+direction*splinter))
            rings.append(ring)
        self.shell(rings, self.u(161, 219), 3, grain=direction)

    def ground(self, tower):
        # A low fractured footing settles into the terrain around the corners.
        rings = [[], [], []]
        power = 2.22 if tower else 4
        for i in range(45):
            a = tau*i/45
            r = self.u(.858,.996)/(abs(cos(a))**power+abs(sin(a))**power)**(1/power)
            x, z = .5*self.w*r*cos(a), .5*self.d*r*sin(a)
            for ring, scale, h in zip(rings, (1, .91, .66), (-.04, .009, .021)):
                ring.append((x*scale, h, z*scale))
        self.shell(rings, 143, 0)

    def rubble(self, x, z, radius, count):
        """Spilled angular fragments on the ground, concentrated near the fall."""
        u = self.u
        for i in range(count):
            a = i*2.4
            f = (i+.5)/count
            px, pz = x+cos(a)*radius*f, z+sin(a)*radius*f
            size = u(.046, .168)*(1-.59*f)
            rx, rz = size, size*u(.48, .9)
            high = size*u(.62, 1.62)
            n = self.rng.choice((4, 5, 6))
            rings = [[], []]
            phase = u(0, tau)
            for j in range(n):
                t = phase+tau*j/n+u(-.18, .18)
                dx, dz = rx*cos(t), rz*sin(t)
                rings[0].append((px+dx, -.018, pz+dz))
                rings[1].append((px+dx*u(.38,.93), high*u(.65,1.19)+.011, pz+dz*u(.42,.91)))
            self.shell(rings, u(166,238), 1 if i%4 else 0, cap=i%7 == 0)

    def save(self, path, biome, export):
        p, faces = np.array(self.points), np.array(self.faces)
        # Keep the seam of a repeatable wall at exactly one tile. Fit the
        # remaining ruins inside their existing blocker and travel-height band.
        segment = self.w == 1
        for dim, extent in ((0,self.w), (2,self.d)):
            p[:,dim] *= min(1., (extent*.5-.001)/abs(p[:,dim]).max()) if not segment else 1.
        low, top = p[:,1].min(), p[:,1].max()
        height = 1.034 if segment else 1.04 if path.stem == 'scenery_ruins_small_cold' else 1.21
        p[:,1] = -.04+height*(p[:,1]-low)/(top-low)
        shade = np.asarray(self.tints)
        sky = sky_access(p, faces)
        x,y,z = p.T
        age = .043*np.sin(x*11+y*3+z*9)+.038*np.sin(21*y-37*z+16*x)
        shade *= (.73+.27*sky+age)*(.78+.22*np.clip(y*3.2,0,1))
        colors = np.clip(shade[:,None]*[1., .987, .954], 0, 255)
        regions, parts = np.array(self.regions), np.array(self.parts)
        a,b,c = p[faces].transpose(1,0,2)
        normals = unit(np.cross(b-a,c-a))
        axis = np.argmax(abs(normals),axis=1)
        # Keep broad stone faces planar. Adjacent chip facets catch the light
        # while corners between projection planes remain sharp.
        slots = faces*3+axis[:,None]
        smooth = np.zeros((len(p)*3,3))
        for j in range(3):
            np.add.at(smooth, slots[:,j], normals)
        corners, indices = np.unique(np.column_stack((slots.ravel(), regions.repeat(3))),
                                     axis=0, return_inverse=True)
        ids = corners[:,0]//3
        nn = unit(smooth[corners[:,0]])
        slot = corners[:,1]
        dim = corners[:,0]%3
        member = np.empty(len(p),dtype=int)
        member[faces] = parts[:,None]
        groups = member[ids]
        # Map each stone at a consistent grain scale, with a different
        # origin per piece and a protected border for lower mip levels.
        pts = p[ids]
        uv = np.column_stack((np.where(dim==0,pts[:,2],pts[:,0]), np.where(dim==1,pts[:,2],pts[:,1])))
        wood = slot == 3
        along = np.asarray(self.grain)[groups[wood]]
        lengthwise = np.cross(along, np.eye(3)[dim[wood]])
        # Leave end grain on the dominant plane. A lengthwise projection
        # would flatten the cut end to a line perpendicular to the beam.
        use = np.linalg.norm(lengthwise,axis=1) > .71
        grain = np.flatnonzero(wood)[use]
        uv[grain,0] = np.sum(pts[grain]*along[use],axis=1)
        uv[grain,1] = np.sum(pts[grain]*lengthwise[use],axis=1)
        idx = groups*3+dim
        lo = np.full((len(self.grain)*3,2),np.inf)
        hi = -lo.copy()
        np.minimum.at(lo,idx,uv)
        np.maximum.at(hi,idx,uv)
        span = hi[idx]-lo[idx]
        scale = np.minimum(.51, .462/np.maximum(np.max(span,axis=1,keepdims=True),.001))
        phase = np.random.default_rng(1287).random(lo.shape)
        uv = .019+(uv-lo[idx])*scale+phase[idx]*(.462-span*scale)
        uv += .5*np.column_stack((slot%2,slot//2))
        maps = ('crag_'+biome, 'crag_normal', 'crag_orm')
        return export(path, np.column_stack((pts,colors[ids])), {'stone': indices.reshape(-1,3)},
                      detail=(nn,uv,maps))


def _segment(p):
    wall = _plane(0,0)
    p.wall(wall, -.4999, .9998, [7]*5, .266, .119, .216)
    p.pier(_plane(-.243,.042), 0, .74, .232, .512, .298)
    p.block(wall, -.4999, .4999, .794, .066, .302, 209, cap=True)
    for x in (-.248, .224):
        p.block(wall, x-.148, x+.148, .849, .107, .237)
        p.block(wall, x-.16, x+.16, .946, .052, .266, 228, cap=True)
    p.rubble(.123, .212, .087, 9)
    p.rubble(.182, -.17, .044, 5)


def _tower(p):
    """Broken drum with a stepped gap and the remains of a first floor."""
    small, large = p.w == 2, p.d == 3
    cx = -.32 if not small and not large else -.064
    cz = -.127 if large else -.043
    radius = .982 if large else .634 if small else .683
    start = 2.26 if small else 2.05 if large else 2.59
    turn = 5.17 if large else 5.47 if small else 4.93

    def drum(t, y, d):
        a = start+t/radius
        return cx+(radius-d)*cos(a), y, cz+(radius-d)*sin(a)

    profile = ([2,4,5,7,9,10,9,8,7,8,6,5,3,2,1] if large else
               [1,3,6,8,7,9,10,8,7,4,3] if small else
               [2,3,4,5,7,6,8,10,9,8,6,3,1])
    p.wall(drum, 0, radius*turn, profile, .244 if large else .204, .119, .264,
           loop=9 if large else 6 if small else 7)
    for i, t in enumerate((.165,.41,.69,.84) if large else (.26,.68)):
        a = start+t*turn
        p.pier(_plane(cx+(radius+.084)*cos(a), cz+(radius+.084)*sin(a), a+pi/2),
               0, (.68,.97,.78,.59)[i], .217, .372, .228)
    # A stone-faced stair leading into the exposed lower chamber.
    for i in range(5 if large else 3):
        a = start+i*.26
        frame = _plane(cx+(radius-.213)*cos(a),cz+(radius-.213)*sin(a),a)
        p.block(frame, -.154, .143, .008, .076*(i+1), .247, cap=i%2==0)
    if not large and not small:
        p.wall(_plane(.21,-.57), 0, 1, [5,4,3,2], .195)
        p.wall(_plane(1.11,-.48,pi/2), 0, 1.15, [3,4,3,2,1], .214)
        p.rubble(.84, .45, .346, 21)
    if large:
        p.wall(_plane(-.71, .944), 0, 1.54, [3,2,1,1,2,3,4], .206)
        for i in range(4):
            x = -.627+.214*i
            p.timber((cx+x,.621,cz-(radius**2-x*x)**.5), (cx-.557+.157*i,.602,cz+p.u(-.14,.47)), .087)
        p.timber((cx-.926,.541,cz-.351), (cx+.921,.541,cz-.351), .111)
        p.rubble(.946, .663, .318, 24)
        p.rubble(-.93, .419, .284, 19)
    else:
        p.timber((cx-.211,.672,cz-radius+.07), (cx+.136,.059,cz+.38), .109)
        if small:
            p.timber((cx-.56,.301,cz-.26), (cx+.33,.052,cz+.346), .082)
        else:
            for dx in (.083,.188,.293):
                p.timber((cx+dx,.43,cz-.606), (cx+dx,.048,cz+p.u(.13,.41)), .081)
    for i in range(5):
        a = i*2.39
        r = radius*p.u(.11,.69)
        p.rubble(cx+r*cos(a),cz+r*sin(a),.183,10)
    p.rubble(cx+.09, cz+radius, .281, 21)


def _keep(p):
    """Two high lancets above a continuous sill, a corner pier and a breach."""
    back = _plane(0,-1.035)
    p.wall(back,-1.199,2.38,[3]*8, .276)
    for x in (-.51,.118):
        p.lancet(back,x,.389,.742,.182,.284,broken=x>0)
    # The window piers butt against the ends of the intact court.
    for x, w, rows in ((-1.026,.344,10),(.761,.663,7)):
        p.wall(back,x-w/2,w,[rows,rows-1],.27,.119)
    p.wall(_plane(-1.064,-.961,pi/2),0,2.091,[9,8,8,5,4,5,6,4,3],.261)
    p.wall(_plane(1.005,-.986,pi/2),0,2.071,[7,6,4,3,5,6,5,3],.239)
    p.wall(_plane(0,1.056),-1.204,2.37,[4,3,2,1,0,0,1,2,3,5],.265)
    for x,z,h in ((-1.065,-1.023,1.27),(.981,-1.03,.947),(-1.039,1.041,.697),(.982,1.055,.865)):
        p.pier(_plane(x,z),0,h,.411,.569,.369)
    for i in range(7):
        x,z = (i%3)*.361-.534, (i//3)*.269-.464
        p.block(_plane(x,z,p.u(-.041,.041)),-.169,.169,.018,.036,.234,187)
    p.timber((-1.03,.663,-.811),(-.231,.071,.681),.123)
    p.timber((-1.064,.386,-.251),(.41,.054,.783),.086)
    p.timber((.993,.534,-.944),(.621,.052,.31),.088)
    for x,z in ((.105,1.027),(-.657,.704),(.677,.578),(-.846,-.416),(.54,-.728),(.01,.139)):
        p.rubble(x,z,.346,17)


def _dwelling(p, name):
    """A surviving gable, decayed roof truss and a low, broken return."""
    hut = p.w == 2
    fen = name.endswith('_wet')
    width = .69 if hut else 1.161
    thickness = .192 if hut else .23
    rear = _plane(0,-.653)
    door = -.038 if hut else -.321
    radius = .152 if hut else .212
    jamb = radius+min(.121,.63*radius)
    p.lancet(rear,door,.046,.562 if hut else .631,radius,thickness+.031,broken=fen)
    p.wall(rear, -width-.08, width+.08+door-jamb, [5,6,7], thickness)
    p.wall(rear, door+jamb, width+.08-door-jamb, [7,6,4,5,4], thickness)
    p.wall(_plane(-width,-.578,pi/2), 0,1.292,[6,5,5,3,2,3], thickness)
    p.wall(_plane(width,-.579,pi/2), 0,1.292,[5,4,2,1,2] if not fen else [4,3,2,3,4], thickness)
    p.wall(_plane(0,.657),-width,width*2,[3,2,1,0,0,1,2],thickness)
    if not hut:
        # A double-flued chimney, now open at the crown.
        p.pier(_plane(.689,-.568),0,1.208,.366,.46,.327)
        for x in (.602,.775):
            p.block(rear,x-.072,x+.072,1.171,.136,.225,175,cap=True)
        p.timber((-.819,.712,-.62),(-.812,.115,.569),.091)
        p.timber((-1.122,.703,-.478),(.043,.136,.583),.098)
    if fen:
        for x,z,h in ((-.714,-.587,1.11),(.631,.643,.689)):
            p.timber((x,.003,z),(x+.071,h,z-.04),.115)
        p.timber((-.702,.861,-.603),(.671,.495,.645),.114)
    p.timber((-width,.486,-.083),(.361,.058,.449),.105)
    p.timber((width,.359,-.216),(-.411,.057,.382),.092)
    p.timber((-.56,.056,-.243),(-.051,.056,-.252),.074)
    p.timber((-.49,.056,.016),(.081,.056,.03),.074)
    for j in range(4):
        p.timber((-.479+.104*j,.125,-.311),(-.354+.083*j,.122,p.u(.088,.421)),.064)
    for x,z in ((-.368,.451),(.127,.599),(.398,-.393),(-.303,-.196),(.389,.273)):
        p.rubble(x,z,.242,15)
    if not hut:
        p.rubble(-.936,.539,.283,21)
        p.rubble(.908,.459,.267,16)


def build(path, pattern, biome, export):
    yard = _Yard(path, pattern)
    if path.stem == 'scenery_wall_segment':
        _segment(yard)
        limit = 3000
    else:
        yard.ground(path.stem.endswith('_tower'))
        if path.stem.endswith('_tower'):
            _tower(yard)
        elif yard.d == 3:
            _keep(yard)
        else:
            _dwelling(yard, path.stem)
        limit = 10000 if yard.w == 2 else 14000
    assert len(yard.faces) <= limit, (path.stem, len(yard.faces), limit)
    return yard.save(path, biome, export)
