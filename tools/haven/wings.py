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
        [(-.29, .645, .155), (-.435, .432, .25), (-.54, .183, .411),
         (-.512, .477, .551), (-.479, .724, .527), (-.392, .924, .447), (-.28, 1.075, .28)],
        ('7a381e', 'b45a21', 'ee9031', 'ffcb5c', 'fff7cd')),
    'seraph': (
        [(-.081, .876, .094), (-.154, .916, .18), (-.203, 1.056, .22),
         (-.252, 1.146, .282), (-.32, 1.21, .382)],
        [(-.293, .656, .174), (-.505, .43, .408), (-.659, .126, .666),
         (-.615, .526, .793), (-.576, .952, .838), (-.496, 1.252, .777), (-.355, 1.506, .625)],
        ('524747', '7b7780', 'b5aaa0', 'ece5d7', 'fffdef')),
    'griffin': (
        [(.115, .635, .136), (.023, .704, .219), (-.11, .733, .257),
         (-.235, .741, .284), (-.338, .714, .285)],
        [(-.033, .436, .193), (-.267, .457, .246), (-.51, .459, .27),
         (-.695, .395, .293), (-.816, .307, .307), (-.754, .511, .318), (-.58, .662, .315)],
        ('2c2121', '4b3932', '795d48', 'a48060', 'e1c59a')),
    'royal-griffin': (
        [(.115, .635, .136), (-.08, .74, .282), (-.154, .819, .383),
         (-.113, .961, .455), (-.211, 1.055, .524)],
        [(-.033, .436, .193), (-.279, .415, .299), (-.536, .45, .453),
         (-.707, .687, .568), (-.788, .904, .695), (-.812, 1.12, .682), (-.729, 1.273, .593)],
        ('423835', '6e615a', '948e8b', 'd4c2a3', 'fff1cd')),
}


def sample(points, t):
    """Catmull-Rom interpolation through the stations of one edge."""
    x = t * (len(points)-1)
    i = min(len(points)-2, int(x))
    u = x - i
    a, b = points[max(0, i-1)], points[i]
    c, d = points[i+1], points[min(len(points)-1, i+2)]
    return b + .5*u*(c-a + u*((2*a - 5*b + 4*c - d) + u*(3*(b-c) + d-a)))


def _griffin_pinion(m, bone, root, tip, breadth, curve, colours, edge, face):
    """Twisted flight feather with a narrow leading vane and split trailing edge."""
    # Both sides follow the same cut edge. Preserve separate web normals along
    # the quill, where the shaft stands proud of the underside.
    strand = unit(tip-root)
    span = np.linalg.norm(tip-root)
    phase = (tip[0]*73+tip[1]*46+abs(tip[2])*55)
    ribs = (-1.,-.91,-.76,-.38,-.105,-.051,0.,.053,.114,.49,.79,.92,1.)
    width = np.interp(np.linspace(0,1,32),
                      (0,.13,.28,.46,.61,.77,.87,.94,.978,1),
                      (.145,.52,.86,1,.97,.86,.72,.44,.177,.008))
    for sign in SIDES:
        root_id = m.point(bone,root,colours[0],FUR)
        m.finish[root_id] = (11,.5,0.)
        for i,w in enumerate(width):
            t = .019+.971*i/31
            spine = root+t*(tip-root)+curve*4*t*(1-t)
            twist = .21*np.sin(phase+t*2.7)*t
            side = np.cos(twist)*edge+np.sin(twist)*face
            out = np.cos(twist)*face-np.sin(twist)*edge
            first = len(m.xyz)
            for u in ribs[::sign]:
                edge_dist = abs(u)
                notch = max(0,np.cos(phase+i*2.41+4*np.sign(u)))**12
                notch *= (.36 if u<0 else .19)*max(0,1-abs(t-.74)*2.1)*edge_dist**13
                across = u*(1-notch)*(.89 if u>0 else 1.12)
                shaft = (.195 if sign<0 else .106)*max(0,1-edge_dist*13)*(1-.66*t)
                arch = (.15*(1-u*u)+sign*((1-edge_dist)*.043+shaft))
                rake = (.29*edge_dist-.37*notch)*min(.171*span,breadth)*w
                p = spine+w*breadth*(across*side+arch*out)+rake*strand
                shade = min(4,int(t*3.46)+int(u>0 and sign>0)+int(u==0))
                k = m.point(bone,p,colours[shade],FUR)
                m.finish[k] = (11,.5+.5*u,t)
            for b in range(first,first+len(ribs)-1):
                if i:
                    a = b-len(ribs)
                    m.tris.extend([(a,a+1,b),(a+1,b+1,b)])
                else:
                    m.tris.append((root_id,b+1,b))
        end = m.point(bone,tip,colours[4],FUR)
        m.finish[end] = (11,.5,1.)
        for b in range(first,end-1):
            m.tris.append((b,b+1,end))


def flight_feather(m, bone, root, tip, breadth, curve, colours, edge, face, short):
    """Camber both webs around the quill with a tapered tip on the long vanes."""
    stations = ((.12, .43), (.25, .71), (.41, .96), (.53, 1.), (.67, .92),
                (.77, .81), (.88, .53), (.95, .25)) if short else (
        (.07, .27), (.14, .49), (.23, .68), (.31, .81), (.4, .94), (.49, 1.),
        (.59, .99), (.68, .94), (.75, .86), (.81, .78), (.86, .68),
        (.92, .48), (.95, .38), (.98, .21), (.99, .13))
    # Keep the leading lip and trailing lip coincident on the two faces.
    # Each face has its own normals for the change in angle along the perimeter.
    def put(p, t, u, shade):
        j = m.point(bone, p, colours[shade], FUR)
        m.finish[j] = (11, u, t)
        return j

    ribs = (-1., -.17, 0., .16, 1.) if short else (-1., -.61, -.08, 0., .07, .63, 1.)
    for sign in SIDES:
        root_id = put(root, 0., .5, 0)
        for i, (t, width) in enumerate(stations):
            spine = root + (tip-root)*t + curve*(4*t*(1-t))
            band = min(3, int(4.2*t))
            first = len(m.xyz)
            for u in ribs[::sign]:
                w = u*width*(.87 if u > 0 else 1.08)
                h = ((1.-u*u)*.135 + sign*((1.-abs(u))*.065+.045*(u == 0)))*width
                p = spine + breadth*(edge*w+face*h)
                shade = min(4, band + int(u == 0) + int(sign > 0 and u > 0))
                put(p, t, .5+.5*u, shade)
            for b in range(first, len(m.xyz)-1):
                if i:
                    a = b-len(ribs)
                    m.tris.extend([(a, a+1, b), (a+1, b+1, b)])
                else:
                    m.tris.append((root_id, b+1, b))
        end = put(tip, 1., .5, 4)
        for b in range(first, end-1):
            m.tris.append((b, b+1, end))


def feather(m, bone, root, tip, breadth, normal, curve, colours, short=False):
    """A cambered vane with a central rachis, separate upper and lower normals."""
    edge = unit(np.cross(tip-root, normal))
    face = unit(np.cross(edge, tip-root))
    if m.detail and m.name in ('griffin', 'royal-griffin', 'radiant-spirit', 'seraph'):
        if not short and m.name in ('griffin','royal-griffin'):
            return _griffin_pinion(m,bone,root,tip,breadth,curve,colours,edge,face)
        flight_feather(m, bone, root, tip, breadth, curve, colours, edge, face, short)
        return
    mounted = m.name in ('pegasus', 'silver-pegasus')
    if mounted:
        rows = ((.34, 1), (.75, .79)) if short else ((.24, .8), (.58, 1), (.86, .64))
    else:
        rows = ((.18, .64), (.55, 1), (.82, .67))
    offset, ridge = (.05, .206) if mounted else (.21, .142)

    def point(p, t, u, paint):
        i = m.point(bone, p, paint, FUR)
        m.finish[i] = (11, u, t)
        return i

    if short and not mounted:
        # A pentagonal, keeled covert. The leading lip is shorter than the
        # trailing web. Staggering these catches light across the shoulder.
        center = (root+tip)*.5+curve
        for side in SIDES:
            a = point(root, 0, .5, colours[1])
            point(root*.53+tip*.47+curve-edge*breadth, .47, 0, colours[1])
            point(root*.21+tip*.79+curve*.58-edge*breadth*.62, .79, .19, colours[2])
            point(tip, 1, .5, colours[3])
            point(root*.45+tip*.55+curve+edge*breadth*.86, .55, .97, colours[2])
            mid = point(center+face*breadth*.16*side, .5, .5, colours[3 if side > 0 else 2])
            for i in range(5):
                p, q = a+i, a+(i+1)%5
                m.tris.append((p, mid, q) if side > 0 else (p, q, mid))
        return
    for side in SIDES:
        root_id = point(root, 0, .5, colours[0])
        for j, (t, width) in enumerate(rows):
            p = root + (tip-root)*t + curve*(4*t*(1-t))
            w = breadth*width
            # Wide trailing edge and a narrower outer web. Reverse winding below.
            a = point(p - edge*(w*(1+offset*side)*side), t, .5-.5*side, colours[j])
            point(p + face*(w*ridge*side), t, .5, colours[j+2])
            point(p + edge*(w*(1-offset*side)*side), t, .5+.5*side, colours[j+1])
            if j:
                for i in (a, a+1):
                    m.tris.extend([(i-3, i-2, i), (i, i-2, i+1)])
            else:
                m.tris.extend([(root_id, a+1, a), (root_id, a+2, a+1)])
        end = point(tip, 1, .5, colours[-2 if mounted else -1])
        m.tris.extend([(a, a+1, end), (a+1, a+2, end)])


def wings(m, parent, angel=False):
    folded = m.name == 'griffin'
    ridge, margin, colours = PROFILES[m.name]
    n = 18 if angel else 19
    width = .043 if folded else .054 if m.name == 'radiant-spirit' else .072
    portrait = m.detail and not angel
    if portrait:
        n = 23
        width = .055 if folded else .075
        if folded:
            margin = [(-.138,.427,.204),(-.363,.464,.243),(-.536,.409,.261),
                      (-.692,.354,.266),(-.794,.293,.255),(-.747,.475,.264),(-.594,.587,.273)]
        else:
            margin = [(-.097,.352,.179),(-.364,.406,.321),(-.583,.514,.469),
                      (-.811,.709,.568),(-.938,.931,.695),(-.966,1.173,.698),(-.763,1.328,.662)]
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
        m.loft(shoulder, colours[0],
               [(p, .026 if i < 3 else .019, .025 if i < 3 else .018, colours[1], span(i*.16))
                for i, p in enumerate(leading)], 4 if angel else 6, FUR, axis=c-a, across=normal)

        def course(t):
            # Sweep secondaries down from the elbow. Pinions fan from the wrist.
            start = sample(leading, min(1., t*(1.15 if angel else 1.47)))
            end = sample(tips, t)
            if angel:
                bend = v(-.028, .072-.165*t**3, .113*side) * (.36 + .64*np.sin(np.pi*t))
            elif folded:
                bend = v(-.035,.056 if portrait else .087,.035*side)
            else:
                bend = v(-.02, .097-.214*t, .062*side)
            return start, end, bend

        for i in range(n):
            t = i/(n-1)
            start, end, bend = course(t)
            paint = colours
            # Stagger the free ends. Long flight feathers curl back into the wind
            # near the tips, while shorter pinions sit in the gaps.
            if portrait and folded:
                paint = ('291d18', '3a2a27', '544033', '7b5741', 'bc8950')
            elif portrait:
                paint = ('453a35', '635657', '978c87', 'd4b992', 'f7d58d')
            elif folded and t < .71:
                paint = ('291e1b', '392a29', '513f36', '6a5441', '976c47')
            elif m.name == 'royal-griffin' and t > .47:
                paint = ('554846', '7e706b', 'b5ada4', 'e2b574', 'fff5d0')
            end += (.046*np.sin(4.4*i)-.024)*(end-start)
            end -= normal*.045*np.cos(5.2*t)
            if portrait:
                end += .032*np.cos(1.59*i)*unit(end-start)
                bend += (.028*t-.013+.015*np.sin(4*i))*normal
            feather(m, span(t), start, end, width*(.71 + .31*np.sin(np.pi*t)), normal, bend, paint)

        # Stagger the short rows on both faces. Their tips tuck into the next
        # course so the joint stays covered during the upstroke.
        for face in (normal, -normal):
            rows = ((23,.77),(21,.604),(19,.461),(17,.303),(14,.185)) if portrait else (
                (11 if angel else 12, .66), (7 if angel else 8, .36))
            if angel and m.detail:
                rows = ((16, .68), (13, .47), (10, .28))
            for count, reach in rows:
                for i in range(count):
                    t = (i+.21)/(count-.47)
                    start, end, bend = course(t)
                    k = reach + .042*np.sin(i*3.67)
                    offset = face*(.058 if reach > .5 else .089)
                    if portrait:
                        offset = face*(.107-.066*reach)
                        k += .063*np.cos(i*4.851+reach*12)
                    p = start + offset*.39 + Y*.013
                    sweep = sample(tips, max(0, t-.052)) - end
                    q = start + k*(end-start) + bend*(4*k*(1-k)) + offset*.52 + .72*sweep
                    if portrait:
                        q += (.011+.027*reach)*face+v(-.038,-.012+.019*np.sin(2.12*i))
                        if folded:
                            q += v(-.041,-.028*reach)
                    feather(m, span(t), p, q, min(width*(.71 if portrait else .83), .31*np.linalg.norm(q-p)), face,
                            bend*k*k + offset*.21, colours, True)
            for i in range(4 if angel else 5):
                t = i/(4 if angel else 5)
                root = sample(leading, t) + face*.005
                end = sample(leading, min(1.,t+.32))
                end += (.055 if angel else .046)*unit(sample(tips, t)-root)+face*.034
                feather(m, span(t*.68), root, end, .047, face, face*.035, colours, True)
