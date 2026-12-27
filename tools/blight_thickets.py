"""Cursed moorland growth. Old wood, dying foliage, fruit and bark share one fitted patch."""
from math import cos, sin, tau, pi

import numpy as np

from obstacle_parts import BARK, FLINT, UP, paint, radial
from scrub_parts import STRAW, blade, pod, spray
from woodland_obstacles import fallen, roots


THORN = paint('814335')
OLD = paint('6e5247')
RUST = paint('ad442c')


def cane(p, path, thickness, colour, *, fruit=False):
    """Alternate hooked prickles on the outside of an arching cane."""
    u = p.u
    r = np.linspace(thickness, .004, len(path))
    p.tube(path, r, colour, 5)
    a = u(0, tau)
    for j in range(1, len(path)-1):
        direction = radial(a+2.42*j)
        side = direction*u(.058, .121)
        shoulder = path[j]+side*.67+UP*.059
        tip = path[j]+side+UP*u(.033, .144)
        p.tube([path[j], shoulder, tip], [.021, .014, .001], colour*1.35, 4)
        if fruit and j%2:
            for i in range(2):
                q = path[j]+direction*(r[j]-.008)+UP*(i*.036-.023)
                pod(p, q, .043, .022, paint('b5312b')*u(.68, 1.24), n=4)
        elif j%3 == 0:
            spray(p, path[j], side*1.59+UP*.048, .073, paint('bc7163'), arch=.6)


def brambles(p):
    """The bloodbriar vault has two rooted ends. A single shared stool supports the briar maw."""
    u = p.u
    if p.name == 'bloodbriar_vault':
        for side in (-1, 1):
            root = np.array([side*.53, .084, side*.117])
            p.rock(root-.084*UP, (.18, .133, .193), OLD, 'soil', n=8)
            roots(p, root, .29, .166, 4, THORN, collar=.067)
            for j in range(3):
                twist = j*tau/3
                path = []
                for t in np.linspace(0, 1., 12):
                    a = t*(1.72+.29*j)
                    offset = radial(twist+t*8)*(.09-.05*t)
                    pt = np.array([side*.59*cos(a), .609*sin(a), side*.141*cos(a)])
                    path.append(pt+offset+UP*(.067+.069*sin(4*t+twist)))
                cane(p, path, .081 if j == 0 else .046, THORN*u(.61, 1.31), fruit=j == 1)
                q = path[4+j]
                stem = [q+radial(twist+t)*t*.25+UP*.28*t for t in (0, .34, .58, .86, 1)]
                cane(p, stem, .028, THORN, fruit=True)
    elif p.name == 'briar_maw':
        p.rock([.0, .0, .0], (.27, .188, .23), OLD, 'soil', n=13)
        for j in range(11):
            a = 2.4*j
            width, height = u(.32, .61), u(.42, .92)
            path = []
            for t in np.linspace(0., 1., 9):
                angle = a+1.18*t+.27*cos(t*6+a)
                extent = width*(.28+.76*sin(t*2.73))
                path.append(radial(angle)*extent+UP*(height*t+.052))
            cane(p, path, u(.057, .108), THORN*u(.65, 1.15), fruit=j%3 == 0)
            heel = radial(a-.17)*width*.9
            p.tube([path[2], path[1], heel*.83+UP*.042, heel], [.049, .045, .031, .005], OLD)
            q = path[5]
            barb = [q, q+radial(a+1.2)*.08+UP*.109, q+radial(a+1.6)*.136+UP*.195]
            p.tube(barb, [.042, .027, .001], THORN*1.39)
            shoot = path[2]+radial(a+.96)*.088+UP*.193
            p.tube([path[2], shoot, shoot+UP*.139+radial(a)*.11], [.031, .014, .003], OLD, n=4)
            pod(p, shoot, .058, .027, RUST, n=4)
    else:
        for j in range(13):
            a = 2.4*j
            base = radial(a)*u(.11, .27)
            run = radial(a+pi+u(-1.3, 1.3))*u(.36, .58)
            h = u(.19, .49)
            path = [base+t*run+UP*h*sin(t*2.71)+radial(a+9*t)*(.029+t*.138)
                    for t in np.linspace(0., 1., 8)]
            cane(p, path, u(.021, .034), THORN*u(.66, 1.38), fruit=j%4 == 1)
            p.tube([path[3], path[3]+UP*.109, path[3]+UP*.148+radial(a)*.11],
                   [.023, .017, .001], BARK, 4)
            p.tube([path[1], path[1]+radial(a)*.16+UP*.084, path[2]+radial(a+1.1)*.178,
                    path[3]+radial(a+1.4)*.16], [.023, .017, .012, .001], THORN*1.12, n=4)
            p.tube([path[6], path[6]+UP*.139+radial(a)*.071], [.024, .002], BARK, 4)
        p.rock([.0, .0, .0], (.236, .061, .201), OLD, 'soil', n=13)
        for i in range(5):
            p.tuft(radial(i*2.4)*.142, .147, .262, 4, tint=(138, 108, 91))


def wheel(p):
    """Broken spokes and a bramble running along a shattered iron-bound rim."""
    axis = np.array([.0, .38, .925])
    axle = np.array([.0, .509, .0])

    def rim(a, radius=.515, depth=0):
        spoke = np.array([cos(a), .925*sin(a), -.38*sin(a)])
        return axle+spoke*radius+axis*depth

    oak = paint('967254')
    iron = paint('695a51')
    p.tube([axle-axis*.16, axle, axle+axis*.163], [.097, .12, .096], oak, n=11, split=.022)
    p.tube([axle+axis*.153, axle+axis*.189], [.046, .044], iron, n=9)
    for j in range(9):
        a = .63+j*tau/10
        length = .503 if j not in (2, 8) else .303
        p.tube([axle, rim(a, .131), rim(a, length)], [.035, .031, .019], oak*p.u(.82, 1.15), 6, split=.045)
    # Short separate sections leave a dark line where the boards part.
    for sector in range(5):
        start = .516+sector*1.054
        end = start+1.052
        arc = np.linspace(start, end, 6)
        p.tube([rim(a) for a in arc], [.057]*6, oak*p.u(.82, 1.173), 8, split=.043)
        p.tube([rim(a, .569) for a in arc], [.022]*6, iron, 5)
        p.tube([rim(arc[1], depth=.041), rim(arc[1], depth=.066)], [.021, .013], iron, 5)
    for side in (-1, 1):
        trail = []
        for t in np.linspace(0., 1., 20):
            a = 4.12-3.52*t
            trail.append(rim(a, .519+side*.063*sin(23*t), side*.065*cos(23*t)))
        cane(p, trail, .031, THORN*.79, fruit=side == 1)
    for j in range(3):
        base = np.array([.33*j-.34, .0, .29])
        run = np.array([p.u(-.36, .34), p.u(.21, .49), -.12])
        path = [base+run*t+radial(t*9+j)*.064 for t in np.linspace(0, 1, 7)]
        cane(p, path, .023, THORN, fruit=j == 2)


def brackets(p):
    """Broken elm with a lifted root plate and banded, ruffled fans down the damp side."""
    u = p.u
    log = fallen(p, .066, -.009, .286, -.098, 1.59, .24, forks=8)
    p.rock(log[0]-UP*.23, (.26, .63, .49), OLD, 'soil', n=16, lean=.21)
    for i in range(22):
        a = i*2.399
        hook = np.array([u(-.52, -.071), u(.28, .76), .59*sin(a)])
        root = log[0]+UP*u(-.21, .13)+radial(a)*.157
        path = [root+hook*t+radial(4*t+a)*t*.138 for t in (0, .33, .57, .81, 1.)]
        p.tube(path, [.11, .069, .044, .017, .004], OLD*u(.86, 1.36), n=7)
        p.tube([path[2], path[2]+radial(a)*.21+UP*.11, path[2]+radial(a-.33)*.35+UP*.19],
               [.033, .018, .003], BARK, 4)
    for i in range(7):
        a = 2.4*i
        end = log[-1]+radial(a)*.168+UP*(.131*cos(a))
        p.tube([log[-1], end, end+np.array([u(.11, .35), u(-.1, .16), .0])],
               [.077, .042, .004], paint('ae8151'), n=5)
    # Concentric growth bands terminate in a pale rolled lip.
    bands = ((.12, .62, '6c3421'), (.41, .59, 'a66a45'), (.54, .62, '713a21'),
             (.73, .52, 'cc8b4e'), (.84, .5, '895336'), (1., .42, 'ffe1a3'),
             (.97, .24, 'd5b686'), (.44, .16, 'ab8d6c'))
    for j in range(20):
        base = log[1+j%3]+np.array([u(-.19, .17), u(-.11, .093), .157])
        size = u(.138, .262)
        phase = u(0, tau)
        for band, (radius, level, colour) in enumerate(bands):
            row = []
            for a in np.linspace(.08, pi-.08, 16):
                wave = .089*sin(6*a+phase)+.043*sin(11*a-phase)
                edge = radial(a)*radius*(1+wave)
                pt = base+size*(edge+UP*(level+radius*wave))
                row.append(p.point(pt, paint(colour), .5+.402*edge[[0, 2]]))
            if band:
                p.strip('birch', prev[::-1], row[::-1])
            prev = row
    for i in range(12):
        x = u(-.78, .77)
        p.rock([x, .0, u(-.19, .26)], (.234, u(.104, .31), .178), FLINT*u(.56, 1.12), n=11)
    for j in range(5):
        p.tuft([u(-.83, .67), .064, u(.17, .27)], .24, .27, 8, tint=(161, 133, 95))


def spore_mound(p):
    """Maturing puffballs, some split open with torn rims and recessed cavities."""
    p.rock([.0, .0, .0], (.29, .094, .225), OLD, 'soil', n=12)
    for j, (x, z, h, r) in enumerate([(-.122, -.09, .426, .178), (.177, -.143, .371, .146),
                                      (.123, .12, .258, .128), (-.18, .139, .236, .11),
                                      (.291, .032, .144, .086), (-.36, -.022, .203, .113),
                                      (.014, .266, .138, .081)]):
        pos = np.array([x, .0, z])
        folds = [p.u(.78, 1.09) for _ in range(12 if j < 4 else 9)]
        mature = j in (0, 1, 3)
        skin = paint('9d9068' if mature else 'ccbf9a')*p.u(.81, 1.08)
        neck = .39 if mature else .126
        for t, w in ((0, .46), (.22, .86), (.56, 1.), (.79, .84), (.93, .61),
                     (1., neck), (.91, neck*.8), (.62, .08)):
            ring = []
            for i, fold in enumerate(folds):
                a = tau*i/len(folds)
                split = (fold-1)*.82*t**3
                edge = radial(a)*w*fold
                pt = pos+edge*r+UP*h*(t+split)+radial(j*2.4)*r*t*.347
                value = .19 if t < .92 and w < .38 else .62+.52*t
                ring.append(p.point(pt, skin*value*fold, (.49+.39*cos(a), .84-.71*t+.12*sin(a))))
            if t:
                p.strip('birch', prev+[prev[0]], ring+[ring[0]])
            prev = ring
        pit = p.point(pos+UP*h*.52+radial(j*2.4)*r*.23, skin*.12, (.5, .5))
        for i in range(len(prev)):
            p.tri('birch', prev[i-1], pit, prev[i])
        p.tuft(pos+UP*.047, h*.62, r*2.21, 6, tint=(216, 177, 127))


def cardoon(p):
    """Parchment leaf margins and a crown of dried bracts surrounding the thistledown."""
    u = p.u
    for j in range(7):
        a = 2.4*j
        foot = radial(a)*u(.041, .16)
        run = radial(a)*u(.089, .29)
        h = u(.34, .88)
        stalk = [foot+t*run+UP*t*h+radial(3*t+a)*.031 for t in (0, .46, .71, 1.)]
        p.tube(stalk, [.024, .018, .015, .021], paint('978861'))
        head = stalk[-1]
        pod(p, head, .157, .067, paint('744232'), n=10, husk=True)
        for i in range(17):
            blade(p, head+UP*(.009*i), a+i*2.4, .13-i*.006, u(.086, .143), -.011, .031,
                  paint('8f7253') if i < 11 else paint('bda991'), fold=.53)
        for i in range(8):
            origin = foot if i < 5 else stalk[1]
            spray(p, origin, radial(a+i*.59)*u(.21, .46)+UP*u(-.076, .24), .175,
                  paint('8e9098')*u(.68, 1.24), 'fern' if i%2 else 'leaves', arch=.86)


def bracken(p):
    """Roll the sterile fronds inward, shading mature croziers from green to burnt ochre."""
    u = p.u
    for x, z, h in [(-.173, .132, .48), (.112, -.119, .72), (.221, .211, .351)]:
        crown = np.array([x, .03, z])
        p.rock(crown-UP*.03, (.18, .07, .16), OLD, 'soil', n=9)
        for j in range(27):
            a = 2.4*j
            reach = u(.21, .48)
            run = radial(a)*reach+UP*u(.03, .31)
            spray(p, crown, run, .39*reach, paint('d6a467')*u(.65, 1.29), 'fern', arch=.94)
        for j in range(3):
            a = 2.4*j+x*13
            side = radial(a)
            rise = h*u(.62, .97)
            size = rise*u(.18, .32)
            centre = crown+UP*rise+side*.063
            path = [crown, crown+UP*rise*.38+side*size*.4, crown+UP*rise*.71+side*size]
            for t in np.linspace(0, 1., 15):
                turn = 6.7*t
                path.append(centre+size*(1-t*.84)*(side*cos(turn)+UP*sin(turn)))
            p.tube(path, np.linspace(.03, .007, len(path)), paint('b79b62')*u(.71, 1.26), n=6, key='birch')
            for i in range(2, 14):
                blade(p, path[i], a+(-1 if i%2 else 1)*1.4, size*.43, .031, .015, .016, STRAW)


def thicket(p):
    k, u = p.name, p.u
    # Stools, shoots per stool, wind, height, foliage tint, leaf crop.
    seats, count, lean, h, colour, key = {
        'ash_swept': ([(-.56, .06), (-.14, -.11), (.31, .038)], 5, .57, .77, 'b8a6da', 'leaves'),
        'dust_sallow': ([(-.47, -.11), (-.09, .11), (.28, -.06)], 4, .46, .41, 'bca7ca', 'leaves'),
        'pallid_bush': ([(-.14, .06), (.11, -.07)], 7, .07, .47, 'ccbdf7', 'leaves'),
        'silver_hedge': ([(-.34, .05), (-.09, -.12), (.24, .07)], 4, -.08, .51, 'a3a6e8', 'leaves'),
        'rust_sumac': ([(-.21, .09), (.06, -.19), (.26, .14)], 4, .051, .64, 'ef8152', 'fern'),
    }[k]
    wind = k in ('dust_sallow', 'ash_swept')
    for seat, (x, z) in enumerate(seats):
        foot = np.array([x, .0, z])
        if k in ('silver_hedge', 'ash_swept'):
            p.rock(foot, (.26, u(.12, .253), .223), paint('897f80'), n=11, lean=.239)
            for i in range(5 if k == 'ash_swept' else 1):
                q = foot+radial(i*2.4)*.188
                p.rock(q, (.167, u(.086, .218), .149), FLINT*u(.78, 1.17), n=8, lean=.29)
        else:
            p.rock(foot, (.176, .043, .137), OLD, 'soil', n=7)
            if k == 'dust_sallow':
                roots(p, foot+UP*.141, .27, .163, 2, OLD, collar=.045)
        roots(p, foot+UP*.114, .212, .109, 4, OLD, collar=.034)
        for j in range(count):
            a = j*2.4+x*6
            run = radial(a)*u(.14, .31)+np.array([lean*u(.66, 1.13), h*u(.62, 1.26), .0])
            if k == 'ash_swept':
                run[1] *= (1.23, .79, .53)[seat]
                if j == 1:
                    run[1] *= 1.16
            stem = [foot+run*t+radial(a+5*t)*.076*t+UP*h*.189*sin(t*pi)
                    for t in (0., .18, .416, .64, .82, 1.)]
            p.tube(stem, [.049, .035, .023, .018, .014, .005], OLD*u(.71, 1.24), n=5)
            for i in range(2, 6):
                heading = a+2.4*i
                offset = radial(heading)*.23+UP*u(.024, .163)
                if wind:
                    offset[0] += .213
                tip = stem[i]+offset
                p.tube([stem[i], tip], [.014, .003], BARK, 4)
                if k == 'ash_swept' and j == 1:
                    p.tube([tip, tip+UP*.119+radial(heading)*.138], [.016, .001], OLD*1.41, 4)
                    continue
                for m in range(4):
                    q = stem[i]+offset*m*.25
                    reach = radial(heading+(-1 if m%2 else 1)*.88)*u(.161, .28)
                    if wind:
                        reach[0] += .134
                    reach[1] = u(-.186, .055) if wind else u(-.113, .192)
                    if k == 'rust_sumac':
                        reach[1] -= .13
                    if k == 'pallid_bush':
                        reach[1] -= .118
                    if k == 'dust_sallow':
                        reach[0] += .046
                    width = .069 if k == 'dust_sallow' else .116
                    dry = i == 2 and (j+seat)%3 == 1
                    tint = paint('ac856f' if dry else colour)
                    spray(p, q, reach, width*u(.53, 1.14), tint*u(.66, 1.14), key, arch=.72)
            if k == 'rust_sumac':
                for i in range(4):
                    base = stem[-1]+UP*i*.033+radial(i*2.4)*.024
                    pod(p, base, u(.081, .14), .044-.006*i, RUST*u(.65, 1.12), n=5)
        if k != 'rust_sumac':
            p.tuft(foot+UP*.048, .17, .246, 3, tint=(189, 147, 132))


def build(p):
    k = p.name
    if k in ('bloodbriar_vault', 'hookthorn', 'briar_maw'):
        brambles(p)
    elif k == 'wheel_tangle':
        wheel(p)
    elif k == 'bracket_fall':
        brackets(p)
    elif k == 'spore_bank':
        spore_mound(p)
    elif k == 'plague_cardoon':
        cardoon(p)
    elif k == 'coiled_bracken':
        bracken(p)
    else:
        thicket(p)
    # Settle the shattered rim, broken roots and windblown shoots into the soil together.
    for i, (x, y, z, *colour) in enumerate(p.points):
        if y < 0:
            p.points[i] = (x, y*.046, z, *colour)
    p.rubble(6, span=.391, r=.064, y=.0)
