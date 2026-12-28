"""Haven flight feathers, secondaries and coverts on the existing three-span armature."""
import numpy as np

from skin import FUR, SIDES, Y, blend, unit, v


# Five stations on the leading edge and seven on the tips of the remiges, from
# chest to outermost pinion. Keep the two celestial orders' wings descending
# around their mantles. On the Royal Griffin the wrist lifts and opens the fan.
PROFILES = {
    'radiant-spirit': (
        [(-.081, .876, .094), (-.164, .89, .176), (-.20, .981, .225),
         (-.208, 1.074, .216), (-.207, 1.126, .173)],
        [(-.29, .645, .155), (-.45, .408, .287), (-.54, .147, .456),
         (-.53, .508, .551), (-.485, .757, .551), (-.392, .964, .466), (-.28, 1.115, .31)],
        ('a05824', 'd98636', 'f7a94b', 'ffdf81', 'fff3bc')),
    'seraph': (
        [(-.081, .876, .094), (-.154, .916, .18), (-.203, 1.056, .22),
         (-.252, 1.146, .282), (-.32, 1.21, .382)],
        [(-.293, .656, .174), (-.52, .418, .391), (-.66, .135, .651),
         (-.633, .529, .782), (-.576, .929, .786), (-.508, 1.198, .741), (-.404, 1.482, .625)],
        ('716455', '988d83', 'c5b8a7', 'eee2ca', 'fffaeb')),
    'griffin': (
        [(.115, .635, .136), (.023, .704, .219), (-.11, .733, .257),
         (-.235, .741, .284), (-.338, .714, .285)],
        [(-.033, .436, .193), (-.269, .388, .248), (-.515, .423, .326),
         (-.74, .412, .397), (-.781, .491, .412), (-.729, .557, .375), (-.546, .667, .345)],
        ('382d28', '503e35', '755847', '9c7959', 'c7a687')),
    'royal-griffin': (
        [(.115, .635, .136), (-.08, .74, .282), (-.154, .819, .383),
         (-.113, .961, .455), (-.211, 1.055, .524)],
        [(-.033, .436, .193), (-.274, .407, .326), (-.591, .403, .519),
         (-.783, .636, .651), (-.833, .861, .718), (-.842, 1.109, .751), (-.738, 1.249, .732)],
        ('645447', '8e7c68', 'bcb09d', 'e2c89d', 'fff2d6')),
}


def sample(points, t):
    """Catmull-Rom interpolation through the stations of one edge."""
    x = t * (len(points)-1)
    i = min(len(points)-2, int(x))
    u = x - i
    a, b = points[max(0, i-1)], points[i]
    c, d = points[i+1], points[min(len(points)-1, i+2)]
    return b + .5*u*(c-a + u*((2*a - 5*b + 4*c - d) + u*(3*(b-c) + d-a)))


def feather(m, bone, root, tip, breadth, normal, curve, colours, short=False):
    """A cambered vane with a central rachis, separate upper and lower normals."""
    edge = unit(np.cross(tip-root, normal))
    face = unit(np.cross(edge, tip-root))
    rows = ((.34, 1), (.75, .79)) if short else ((.24, .8), (.58, 1), (.86, .64))

    def point(p, t, u, paint):
        i = m.point(bone, p, paint, FUR)
        m.finish[i] = (11, u, t)
        return i

    for side in SIDES:
        root_id = point(root, 0, .5, colours[0])
        for j, (t, width) in enumerate(rows):
            p = root + (tip-root)*t + curve*(4*t*(1-t))
            w = breadth*width
            # Wide trailing edge and a narrower outer web. Reverse winding below.
            a = point(p - edge*(w*(1+.05*side)*side), t, .5-.5*side, colours[j])
            point(p + face*(w*.206*side), t, .5, colours[j+2])
            point(p + edge*(w*(1-.05*side)*side), t, .5+.5*side, colours[j+1])
            if j:
                for i in (a, a+1):
                    m.tris.extend([(i-3, i-2, i), (i, i-2, i+1)])
            else:
                m.tris.extend([(root_id, a+1, a), (root_id, a+2, a+1)])
        end = point(tip, 1, .5, colours[-2])
        m.tris.extend([(a, a+1, end), (a+1, a+2, end)])


def wings(m, parent, angel=False):
    folded = m.name == 'griffin'
    ridge, margin, colours = PROFILES[m.name]
    n = 18 if angel else 20
    width = .053 if folded else .063 if m.name == 'radiant-spirit' else .082
    for side in SIDES:
        sign = v(1, 1, side)
        leading = np.array(ridge)*sign
        tips = np.array(margin)*sign
        a, b, c = leading[[0, 2, 4]]
        normal = unit(v(.42 if folded else .79, .16, side*(.44 if angel else 1)))
        shoulder = m.bone('HaloWing' if angel else 'Wing', parent, a, side)
        if folded:
            shoulder = m.bone('Unfurl', shoulder, a, side)
        elbow = m.bone('Forewing', shoulder, b, side)
        wrist = m.bone('Fan', elbow, c, side)
        primaries = [m.bone('Primary', wrist, c, i, 'left' if side < 0 else 'right') for i in (-1, 0, 1)]

        def span(t):
            if t < .32:
                return blend(shoulder, elbow, t/.32)
            if t < .53:
                return blend(elbow, wrist, (t-.32)/.21)
            u = (t-.53)/.47
            return blend(wrist, primaries[min(2, int(3*u))], min(1, 4*u))

        # Carry the leading edge continuously over both moving joints.
        m.loft(shoulder, colours[2],
               [(p, .042 if i < 3 else .027, .031 if i < 3 else .024, colours[2], span(i*.16))
                for i, p in enumerate(leading)], 4 if angel else 6, FUR, axis=c-a, across=normal)

        def course(t):
            # Sweep secondaries down from the elbow. Pinions fan from the wrist.
            start = sample(leading, min(1., t*(1.15 if angel else 1.47)))
            end = sample(tips, t)
            if angel:
                bend = v(-.05, .09-.17*t**3, .115*side) * (.36 + .64*np.sin(np.pi*t))
            elif folded:
                bend = v(-.035, .064, .045*side)
            else:
                bend = v(-.02, .087-.174*t, .052*side)
            return start, end, bend

        for i in range(n):
            t = i/(n-1)
            start, end, bend = course(t)
            paint = colours
            if folded and t < .71:
                paint = ('292120', '40332f', '52453d', '675449', '89654d')
            elif m.name == 'royal-griffin' and t > .47:
                paint = ('716256', '8d7b6e', 'bd9a65', 'f3c06b', 'fff0c1')
            feather(m, span(t), start, end, width*(.74 + .26*np.sin(np.pi*t)), normal, bend, paint)

        # Stagger the short rows on both faces. Their tips tuck into the next
        # course so the joint stays covered during the upstroke.
        for face in (normal, -normal):
            for count, reach in ((9 if angel else 10, .61), (5 if angel else 6, .35)):
                for i in range(count):
                    t = (i+.21)/(count-.47)
                    start, end, bend = course(t)
                    k = reach + .028*(i % 2)
                    offset = face*(.06 if reach > .5 else .084)
                    p = start + offset*.57 + Y*.013
                    q = start + k*(end-start) + bend*(4*k*(1-k)) + offset*.53
                    feather(m, span(t), p, q, min(width*.86, .32*np.linalg.norm(q-p)), face,
                            bend*k*k + offset*.29, colours, True)
