"""Coastal colonies, weathered crags, fossils and mineral exposures."""
from math import cos, sin, tau

import numpy as np

from habitats import unit
from mineral_parts import close, copper, fossils, frame, gypsum, pocket, quartz, ring, slab, surface
from obstacle_parts import BARK, FLINT, UP, paint, radial
from treeline_obstacles import TINTS, conifer
from woodland_obstacles import roots


def shell(p, foot, axis, width, mussel):
    side, cross = frame(axis)
    if mussel:
        # A long dark valve, tapering to the point of attachment.
        height = width*p.u(2.26, 2.97)
        stages = [(-.14, .44, '5a5460'), (.38, .78, '443b50'), (.78, 1, '637294'),
                  (.94, .64, 'a59aa0')]
        side *= .57
        top, colour = 1., paint('abaaa2')
    else:
        # Fluted chalk wall with a raised lip and a dark recessed aperture.
        height = width*p.u(.81, 1.52)
        stages = [(-.25, 1.13, 'a18d6a'), (.64, .77, 'c5b299'), (.95, .63, 'f2e7d4'),
                  (.89, .36, 'd5c9b3'), (.44, .29, '473931')]
        top, colour = .4, paint('493f36')
    phase = p.u(0, tau)
    n = 6 if mussel else 7
    vecs = [(side*cos(a)+cross*sin(a))*width*p.u(.78, 1.09) for a in
            (phase+i*tau/n for i in range(n))]
    prev = []
    for t, r, code in stages:
        points = [foot+v*r+axis*height*(t+p.u(-.081, .091)) for v in vecs]
        prev = ring(p, 'crystal', prev, points, [paint(code)*p.u(.81, 1.15) for _ in vecs])
    close(p, 'crystal', prev, foot+axis*top*height, colour)


def shore(p):
    mussel = p.name == 'mussel_outcrop'
    stone = paint('757987' if mussel else '807d6d')
    p.bed(.51, .38, .063)
    for x, z, w, h in [(-.173, -.066, .353, .423), (.234, .078, .313, .273), (-.056, .234, .198, .172)]:
        slab(p, [x, 0., z], (w, h, w*.85), stone, slope=-.29, key='rock', n=11)
    hit = surface(p)
    for j in range(46 if mussel else 28):
        x, z = [(-.29, .061), (.3, .163), (.024, .249), (-.16, -.128)][j%4]
        if mussel:
            z += .051
        sample = hit(np.array([x+p.u(-.117, .109), 0., z+p.u(-.076, .075)]))
        if sample:
            foot, normal = sample
            axis = unit(normal+UP*.44+radial(p.u(0, tau))*(.84 if mussel else .39))
            shell(p, foot, axis, p.u(.027, .048) if mussel else p.u(.038, .064), mussel)
    # Kelp washed against the base.
    for j in range(5):
        pos = np.array([-.31+j*.125, .051, .34+p.u(-.043, .048)])
        p.tuft(pos, p.u(.102, .217), .163, 5, key='willow', tint=(222, 169, 121))
    p.rubble(8, r=.097, y=0)


def vine(p):
    """Climb a fracture, turn over the lip and trail over the stone."""
    autumn = p.name == 'crimson_creeper'
    p.tint = np.array([1.09, .49, .43] if autumn else [.71, .86, .65])
    tint = paint('92877a' if autumn else 'ada188')
    for x, z, w, h in [(-.071, -.047, .383, .82), (.197, .109, .241, .48), (-.254, .119, .226, .36)]:
        slab(p, [x, 0, z], (w, h, w), tint, slope=.22, key='rock', moss=.53)
    hit = surface(p)
    for j in range(7):
        path = []
        a = j*.91+.441
        reach = .393 if j%2 else .127
        for t in np.linspace(.08, 1.89, 11):
            v = radial(a+.149*sin(6*t+j))
            direction = v*cos(t)+UP*sin(t)
            sample = hit(UP*reach, direction)
            if sample:
                pos, normal = sample
                path.append(pos+normal*.011)
                size = p.u(.156, .238)
                if p.u(0, 1) < .68:
                    p.tuft(pos, size, size*.97, 3, key='leaves', tint=(227, 222, 208))
        if len(path) > 1:
            p.tube(path, np.linspace(.021, .004, len(path)), BARK*p.u(.61, .91), 4, key='bedded')
    p.rubble(8, r=.132, y=0)


def ferns(p):
    grotto = p.name == 'fern_grotto'
    if grotto:
        # The right-hand spur recedes, leaving the missing front cell of BBB/BB. open.
        blocks = [(-.31, -.12, .42, .27, .61, .0), (-.54, .173, .221, .224, .65, .0),
                  (-.029, .171, .18, .228, .59, .0), (-.273, -.039, .51, .358, .129, .519),
                  (-.33, -.119, .468, .26, .146, .619), (.269, -.141, .312, .201, .502, .0),
                  (.55, -.176, .195, .128, .312, .0), (-.293, .134, .361, .235, .084, .0)]
        for j in range(33):
            w = p.u(.044, .122)
            x = p.u(-.692, .715)
            z = p.u(-.287, .031 if x > .123 else .352)
            slab(p, [x, 0., z], (w, p.u(.062, .216), .79*w), FLINT, n=8, slope=-.22, moss=.73)
    else:
        blocks = [(.0, -.018, .41, .331, .218, .0), (-.066, .016, .457, .372, .109, .167),
                  (.079, -.133, .318, .219, .163, .25), (-.28, .174, .214, .169, .131, 0.)]
    for x, z, w, d, h, y in blocks:
        slab(p, [x, y, z], (w, h, d), paint('8b887c'), n=18 if grotto else 14, slope=.183, moss=.82)
    hit = surface(p)
    for j in range(82 if grotto else 21):
        x = p.u(-.652, .552) if grotto else p.u(-.367, .382)
        z = p.u(-.21, .023 if grotto and x > .123 else .348)
        sample = hit(np.array([x, 0., z]))
        if sample:
            foot, normal = sample
            h = p.u(.104, .201) if grotto else p.u(.127, .248)
            p.tuft(foot-normal*.018, h, h*1.04, 7, tint=(178, 205, 143))
    if grotto:
        for j in range(12):
            anchor = np.array([p.u(-.517, .06), .622, .127])
            run = radial(1.11+j*.061)
            path = [anchor, anchor+run*.102, anchor+run*.16-UP*.103,
                    anchor+run*.173-UP*p.u(.158, .36)]
            p.tube(path, [.018, .013, .011, .003], BARK*p.u(.66, 1.28), 5, key='bedded')
        for j in range(21):
            # Sheltered ferns in the mouth of the grotto.
            loc = np.array([p.u(-.533, .021), .047, p.u(.173, .362)])
            p.tuft(loc, p.u(.135, .245), .19, 7)
    else:
        p.rubble(11, r=.096, y=0.)


def moss(p):
    basin = p.name == 'moss_basin'
    p.bed(.424, .396, .104, moss=True)
    if basin:
        # Offset the hollow from the centre of the collapsed ring.
        for j in range(10):
            t = j*tau/10
            foot = radial(t)*p.u(.283, .342)
            h = (.297+.115*sin(t*2))*p.u(.71, 1.06)
            slab(p, foot, (.158, h, .151), FLINT, n=8, slope=-.14, moss=.88)
        for j in range(5):
            p.rock(radial(2.4*j)*.132+UP*.065, (.084, p.u(.053, .121), .092), FLINT*.67, n=6)
    else:
        for x, z, w, h in [(-.173, -.087, .295, .583), (.231, .119, .247, .391),
                           (-.29, .165, .144, .27), (.189, -.167, .196, .229)]:
            slab(p, [x, 0, z], (w, h, w), FLINT, n=16, key='rock', moss=.96, slope=-.22, lean=-.31)
    hit = surface(p)
    for j in range(8 if basin else 24):
        pos = radial(j*2.39)*p.u(.212, .387)
        sample = hit(pos)
        if sample:
            foot, normal = sample
            shade = paint(p.rng.choice(['909c4a', '889238', 'a4ac5a', '7d8c49']))
            w = p.u(.052, .109)
            p.rock(foot-normal*.021, (w, .037, w*.811), shade, 'soil', n=6)
    p.rubble(7, r=.107, y=0)


def heather(p):
    p.bed(.43, .408, .116, moss=True)
    for j in range(11):
        angle = j*tau/11
        pos = radial(angle)*p.u(.391, .431)
        h = (.29-.125*sin(angle))*p.u(.66, 1.22)
        slab(p, pos, (.145, h, .119), paint('9f948e'), n=8, slope=-.23, moss=.37)
    for j in range(13):
        v = radial(j*2.4)
        base = UP*.061+v*p.u(.058, .26)
        h = p.u(.136, .287)
        p.tuft(base, h, .157, 5, key='willow', tint=(171, 183, 142))
        flower = paint(p.rng.choice(['ab738b', 'c095a6', '96556a', 'b2838e']))
        for offset in (-.033, .035):
            tip = base+UP*h+radial(j*.7)*offset+v*.061
            p.tube([base, tip-UP*.029, tip, tip+UP*.044, tip+UP*.077],
                   [.006, .009, .026, .019, .003], flower, 4, key='crystal')
    p.rubble(5, r=.073, y=0.)


def pine(p):
    p.tint = np.array(TINTS['pine'])
    for x, z, w, h in [(-.23, -.09, .241, .426), (.155, .11, .248, .281), (-.12, .176, .18, .197),
                       (.09, -.131, .19, .38), (.321, -.056, .15, .214)]:
        slab(p, [x, 0., z], (w, h, .91*w), paint('958e88'), n=13, lean=-.33, slope=.206, moss=.59)
    conifer(p, .028, -.055, .271, .84, .357, 1624, 'pine', (-.31, .038))
    roots(p, np.array([.019, .423, -.05]), .34, .389, 8, BARK*.77, collar=.031)
    p.rubble(15, r=.098, y=0.)


def build(p):
    recipes = dict(agate_core=pocket, amethyst_pocket=pocket, ammonite_slab=fossils, barnacle_reef=shore,
                   crimson_creeper=vine, desert_rose=gypsum, fern_grotto=ferns, fern_ledge=ferns,
                   fossil_scree=fossils, gypsum_rose=gypsum, heather_circle=heather, ivy_crag=vine,
                   malachite_vein=copper, milky_quartz=quartz, moss_basin=moss, moss_twins=moss,
                   mussel_outcrop=shore, pine_cleft=pine)
    recipes[p.name](p)
