"""Gothic water sites. Y up, south (+Z) is the hero's approach.

Fountains and the well have 6,000 triangles. The spring and vortex
have 10,000 triangles each. Keep the low
pool or well mouth open towards the viewer. Reuse the workshop's stone,
rope and metal profiles, with separate still, falling and enchanted water.
"""
from math import cos, sin, tau

import numpy as np

from site_art import bark, beam, box, face, faces, finish, iron, rand, rng, rod, stone, strip, unit

limestone = ("ab9f85", "aaa492", "8f8776", "bab29a", "968e7a")
slate = ("514b53", "514d50", "676165", "645c65", "4f4a49")
calcite = ("c9af8a", "b0a585", "b2a693", "998262", "9f896e")
bronze = "ab844a"
patina = ("326568", "486c60", "4a7974", "3e6968")
clear = ("1e5352", "295f5d", "36716d", "507f74")
deep = ("252437", "363858", "484e79", "625c88")


def point(x, z, a, r, y, depth=1):
    return x+r*sin(a), y, z+r*cos(a)*depth


def drum(x, z, c, profile, n=12, depth=1):
    strip((x, 0, z), (x, 1, z), c, profile, n, tau/(2*n), aspect=depth)


def course(x, z, y, height, radius, width, colors, n, offset=0, depth=1, chipped=False):
    """Individual wedge stones with inset joints, chipped lips and a real inner wall."""
    for i in range(n):
        a, b = (i+offset+.014)*tau/n, (i+offset+.986)*tau/n
        c = rng.choice(colors)
        top = y+height*rand(.94, 1.03)
        r = radius*rand(.981, 1.01)
        bevel = width*rand(.09, .24)
        if chipped:
            # Sink isolated stones and weather their exposed outer arrises.
            if i%5 == 2:
                top -= height*.31
                r -= width*.19
            bevel *= 1.68 if i%3 else .89
        profile = [(y, r-.004), (top-bevel, r), (top, r-bevel),
                   (top-.003, r-width+bevel), (top-bevel, r-width), (y, r-width)]
        left, right = [[point(x, z, t, rad, h, depth) for h, rad in profile] for t in (a, b)]
        for j in range(len(profile)-1):
            light = (.69, 1, 1.12, .59, .38) if chipped else (.86, 1, 1.09, .86, .65)
            face([left[j], right[j], right[j+1], left[j+1]], c, light[j])
        face(left, c, .62)
        face(right[::-1], c, .62)


def water(x, z, y, r, palette, depth=1, slot="Water", sink=0):
    """Sunken centre and a tinted shelf, with a quiet band along the coping."""
    with finish(slot):
        previous = [(x, y-sink, z)]*32
        for fraction, c in zip((.35, .63, .85, 1), palette):
            ring = [point(x, z, a, r*fraction, y+rand(-.002, .002)-sink*(1-fraction)**3, depth)
                    for a in (i*tau/32 for i in range(32))]
            for i in range(32):
                fan = [previous[i-1], ring[i-1], ring[i]]
                face(fan if fraction == .35 else fan+[previous[i]], c, rand(.94, 1.05))
            previous = ring


def splash(x, y, z, radius):
    """Broken concentric waves, with a dark trough just outside each crest."""
    with finish("Water"):
        for i in range(9):
            a = i*2.4
            r = radius*(.48+.21*(i%3))
            for h, shade, w in [(.008, "aac8b9", .009), (.005, "214545", .015)]:
                outer = r if h > .006 else r+.015
                face([point(x, z, a+t, outer-d, y+h, .68)
                      for t, d in ((0,w),(0,0),(.72,.003),(.72,w))], shade)


def flow(path, w, hue, slot="Cascade", count=10):
    """Tapered, continuous four-sided stream. The cross section preserves its outward normal."""
    with finish(slot):
        last = None
        for i in range(count+1):
            t = i/count
            p = np.array(path(t))
            axis = unit(np.array(path(min(t+.01, 1)))-np.array(path(max(0, t-.01))))
            side = unit(np.cross(axis, (1, 0, 0) if abs(axis[0]) < .92 else (0, 0, 1)))
            normal = np.cross(axis, side)
            radius = w*(1-.39*t)*rand(.91, 1.09)
            ring = [p+radius*v for v in (side, normal, -side, -normal)]
            if last:
                for j in range(4):
                    face([last[j-1], last[j], ring[j], ring[j-1]], hue, (.85, 1, 1.15, .95)[j])
            last = ring


def spill(x, z, y, width, reach, drop):
    """One thin waterfall broken into ridges, tapering to hanging threads."""
    with finish("Cascade"):
        ridges = []
        for i in range(11):
            a = (i/10-.5)
            length = rand(.93, 1.07)
            ridges.append([(x+a*width*(1-.21*t), y-drop*t*t*length, z+reach*t+rand(-.008, .008))
                           for t in (0, .28, .53, .78, 1.04)])
        for i in range(10):
            c = rng.choice(("a3c6b7", "c4d9cd", "75a8a2", "6c9992"))
            for j in range(4):
                face([ridges[i][j], ridges[i][j+1], ridges[i+1][j+1], ridges[i+1][j]], c, .9+j*.047)
    foam(x, z+reach, y-drop, width*.6)


def foam(x, z, y, r):
    with finish("Water"):
        for i in range(6):
            a = i*tau/6
            b = a+rand(.49, .99)
            face([point(x, z, t, d*r, y+.005, .55) for t, d in ((a, .72), (a, 1), (b, 1), (b, .8))],
                 "cfe4d2", rand(.67, 1))


def fringe(x, z, y, scale):
    """Irregular fans of folded hart's tongue ferns between wet stones."""
    with finish("Leaf"):
        for i in range(11):
            a, h = rand(0, tau), scale*rand(.52, 1.24)
            r = rand(.43, .95)*scale
            tip = point(x, z, a, r, y+h*.72)
            left, right = [point(x, z, a+s*.31, r*.52, y+h*.77) for s in (-1, 1)]
            ridge = point(x, z, a, .51*r, y+h*.86)
            c = rng.choice(("546332", "757d43", "46512e", "576930"))
            for start, end in ((left, ridge), (ridge, right)):
                # Split along the midrib rather than triangulating across the blade.
                face([start, tip, end], c, 1.1)
                face([start, end, (x, y, z)], c, .82)


def lancet(x, z):
    """A pair of copper archivolts, with a small openwork rose between them."""
    for s in (-1, 1):
        arch = [(x+s*w, y, z) for w,y in ((.179,.847),(.147,.928),(.094,1.016),(0,1.101))]
        for start,end in zip(arch, arch[1:]):
            beam(start, end, .022, bronze)
        beam((x+s*.099,.846,z), (x,.937,z), .016, bronze)
    with finish("Alloy"):
        for i in range(10):
            def rim(a):
                return x+.046*sin(a), .965+.046*cos(a), z
            rod(rim(i*tau/10),rim((i+1)*tau/10), .008, bronze, 4)
        drum(x, z, bronze, [(1.112,.024),(1.17,.032),(1.279,.002)], 6)


def footing(x, z, r, depth=1):
    with finish("Earth"):
        drum(x, z, "605641", [(0, .91*r), (.028, r), (.065, .86*r)], 15, depth)
        for i in range(17):
            a = rand(.28, tau-.28)
            stone(x+r*.86*sin(a), 0, z+r*.86*cos(a)*depth, rand(.026, .07),
                  rand(.044,.094), rng.choice(("595744","746a55","525036")), n=5)
    for a in (.96, 2.71, 4.1, 5.08):
        fringe(x+.81*r*sin(a), z+.81*r*cos(a)*depth, .03, rand(.10, .145))


def waterline(colors, y):
    """Lime deposits along the waterline and dark algae in the splash zone."""
    for i, (poly, tint, pigment) in enumerate(faces):
        if pigment not in colors:
            continue
        x,h,z = np.mean(poly,axis=0)
        above = h-y+.021*sin(x*26+z*13)+.008*cos(z*29)
        wet = max(0, min(1, .63-4*above))
        lime = max(0, 1-abs(above)*21)
        stained = tint * (1-wet*np.array([.37,.23,.26])) + lime*np.array([.067,.064,.046])
        faces[i] = poly,stained,pigment


def wet_masonry(colors, radius):
    """Broken tufa laid beneath the circular rim. Wet moss follows the lower joints."""
    for i in range(13):
        a = i*tau/13
        x,z = sin(a)*radius,cos(a)*radius
        stone(x,.003,z,.087,rand(.075,.131),rng.choice(colors),1.04,6)
        with finish("Earth"):
            stone(x+.024,.037,z+.021,.067,rand(.047,.093),
                  rng.choice(("505233","51542a","646843")),1.16,6)
    for a in (.67, 2.67, 4.81, 5.57):
        fringe(radius*sin(a),radius*cos(a),.048,rand(.123,.193))


def draw_shelf():
    """Iron staples support the oak bucket rest on the south face of the well."""
    for s in (-1, 1):
        x = .216*s
        beam((x,.115,.288),(x,.311,.488),.032,iron)
        beam((x,.311,.243),(x,.311,.487),.033,iron)
    for j in range(3):
        box(0,.327,.323+j*.059,rand(.602,.64),.034,.058,bark,.031)
    # Wet stave bucket with an open, bound rim and a folded iron bail.
    x,z = -.152,.379
    course(x,z,.359,.176,.112,.021,(bark,"745134","8b6746","95764a"),12)
    for y in (.378,.49):
        drum(x,z,iron,[(y,.113),(y+.019,.113)],12)
    water(x,z,.516,.095,clear)
    for i in range(7):
        def link(t):
            return x+.114*cos(t), .487+.103*sin(t), z+.034*sin(t)
        rod(link(i*tau/14),link((i+1)*tau/14),.008,iron,4)


def magic_well():
    """An old monastery draw-well, winding drum and suspended iron-bound pail."""
    footing(0, 0, .451)
    for i in range(3):
        course(0, .034, .032+i*.081, .085, .363, .068, limestone, 14, .5*(i%2))
    course(0, .034, .273, .092, .395, .11, limestone, 14, .5, chipped=True)
    water(0, .034, .239, .301, ("163639","216468","276467","18393d"))
    splash(.07, .239, .02, .133)
    for s in (-1, 1):
        x = .357*s
        drum(x, -.118, "827668", [(0, .092), (.274, .085), (.295, .073), (.386, .073)], 7)
        box(x, .337, -.118, .097, .506, .112, bark, .03)
        for y in (.39, .659, .774):
            box(x, y, -.118, .108, .032, .127, iron)
        beam((x,.57,-.118), (.185*s,.827,-.118), .049, bark)
        for end in (-.35, -.049):
            beam((x,.638,-.118), (x,.82,end), .045, bark)
    # A projecting windlass on oak cheeks sits forward of the short eave.
    for s in (-1, 1):
        x = .357*s
        beam((x,.604,-.136), (x,.641,.079), .094, bark)
        beam((x,.426,-.108), (x,.633,.058), .043, bark)
        for u, r, c in ((.358,.08,iron),(.284,.067,bronze),(.158,.072,iron)):
            rod((u*s,.672,.041), ((u+.032)*s,.672,.041),r,c,9)
    with finish("Timber"):
        strip((-.482,.672,.041), (.461,.672,.041), "95704c",
              [(0,.031),(.064,.046),(.281,.053),(.672,.047),(.94,.047),(1,.034)], 9)
        for i in range(9):
            x = -.148+i*.031
            rod((x,.672,.041), (x+.029,.672,.041), .069, ("9b805b","75604b","886842")[i%3], 7)
        strip((.07,.672,.104),(.07,.507,.104),"967957",[(0,.017),(1,.015)],6)
        rod((.07,.507,.104), (.07,.394,.104), .016, "534531", 6)
    rod((-.461,.672,.041), (-.461,.598,.223), .022, iron, 6)
    rod((-.466,.598,.223), (-.38,.598,.223), .026, bark, 7)
    for s in (-1,1):
        rod((.07,.398,.104), (.07+s*.072,.309,.104), .01, iron, 4)
    drum(.07,.104,bark,[(.19,.061),(.314,.074)],10)
    drum(.07,.104,"2a251f",[(.314,.062),(.317,.063)],10)
    drum(.07,.104,iron,[(.294,.074),(.31,.075)],10)
    # Short slate courses leave the windlass exposed below a copper ridge.
    ridge = -.263
    for s in (-1,1):
        edge = ridge+s*.221
        for i in range(10):
            x = -.423+i*.094
            a = (x,.84,edge)
            b = (x,1.139,ridge)
            mid = (x,.992,ridge+.114*s)
            upper = (x,1.006,ridge+.123*s)
            beam(a,mid,.096,rng.choice(("584f4d","565456","534749")),.19)
            beam(upper,b,.094,rng.choice(("666160","52575d","514946")),.23)
        for x in (-.456,.456):
            beam((x,.825,edge), (x,1.13,ridge), .04, bark)
        beam((-.48,.821,edge), (.48,.821,edge), .046, bark)
        beam((s*.458,.822,-.48),(s*.458,.822,-.046),.045,bark)
        # A small pointed dormer breaks the long roof plane.
        for end in (-1,1):
            face([(0,1.107,edge), (end*.192,.843,edge), (0,1.107,ridge+s*.038)]
                 [::s*end], "514249")
        lancet(0,edge+.009*s)
    with finish("Alloy"):
        rod((-.475,1.14,ridge), (.475,1.14,ridge), .033, patina[1], 7)
    wet_masonry(limestone,.411)
    draw_shelf()
    waterline(limestone,.239)


def fountain(magic):
    """The abbey's limestone lily font and the necromancer's black lancet font."""
    colors = slate if magic else limestone
    palette, flow_slot = (("221b38","504479","443b71","201f39"), "Mana") if magic else (
        ("153838","307374","295559","112f32"), "Cascade")
    footing(0,0,.473)
    course(0, 0, .036,.095,.46,.104,colors,16)
    course(0, 0, .128,.082,.458,.087,colors,16,.5,chipped=True)
    water(0,0,.161,.392,palette)
    drum(0,0,colors[2],[(.123,.163),(.221,.152),(.26,.099),(.476,.073),(.506,.135)],12)
    z = 0
    # Deep fluted bowl with a scalloped lip. Flutes follow the hollow bowl profile.
    for i in range(12):
        a = i*tau/12
        lower = point(0, z, a, .089, .213)
        upper = point(0, z, a, .072, .482)
        strip(lower,upper,colors[i%5],[(0,.033),(.37,.021),(1,.028)],5)
    drum(0,z,colors[0],[(.465,.09),(.51,.179),(.607,.262),(.623,.257)],24)
    course(0,z,.593,.084,.276,.058,colors,16,chipped=True)
    water(0,z,.634,.23,palette)
    with finish("Alloy"):
        drum(0,z,bronze,[(.487,.143),(.505,.145)],16)
        drum(0,z,bronze,[(.179,.162),(.2,.166)],16)
    for i in range(8):
        a = tau*i/8
        hue = rng.choice(("575285","968bbd","626c9f") if magic else ("7fa59e","9fbaad","72938f"))
        # Gravity draws these streams down across the rim onto the lower pool.
        def jet(t):
            return point(0,z,a,.193+.153*t,.64+.327*t-.815*t*t)
        flow(jet, .019 if i%3 else .026, hue, flow_slot)
        foam(.345*sin(a),.345*cos(a),.161,.043)
        if i%2 == 0:
            splash(.335*sin(a), .161, .335*cos(a), .048)
    if magic:
        # A pierced stone finial surrounds the light. Dark mineral stains
        # follow the runnels cut under the widest jets.
        drum(0,z,colors[1],[(.56,.116),(.708,.096),(.74,.136),(.777,.136)],8)
        with finish("Mana"):
            drum(0,z,"9380be",[(.768,.068),(.865,.053),(.993,.001)],7)
        for i in range(4):
            a=tau*i/4
            foot=point(0,z,a,.113,.723)
            spring=point(0,z,a,.137,.936)
            strip(foot,spring,"716770",[(0,.035),(.85,.024),(1,.039)],6)
            for s in (-1,1):
                beam(spring,point(0,z,a+s*tau/8,.059,1.069),.043,"827878")
        drum(0,z,"61575e",[(1.038,.067),(1.094,.088),(1.207,.014)],7)
        for i in (0,3,6):
            a=tau*i/8
            beam(point(0,z,a,.262,.652),point(0,z,a,.276,.577),.034,"49394a")
            beam(point(0,z,a,.276,.577),point(0,z,a,.131,.503),.026,"453943")
    else:
        drum(0,z,"b9ad92",[(.611,.09),(.725,.077),(.763,.046),(.929,.051),(.978,.098)],10)
        for i in range(6):
            a = tau*i/6
            with finish("Alloy"):
                strip(point(0,z,a,.042,.82),point(0,z,a,.097,1.079),
                      rng.choice(patina),[(0,.034),(.57,.049),(1,.003)],6)
            def upper(t):
                return point(0,z,a,.04+.141*t,.945+.428*t-.733*t*t)
            flow(upper,.015,"aed3c4",count=5)
        with finish("Alloy"):
            drum(0,z,bronze,[(.939,.043),(1.023,.053),(1.138,.004)],8)
        # Droplets break over a worn joint on the front lip.
        flow(lambda t:(.078+.024*t,.188-.139*t*t,.365+.113*t),.021,"8db6a9","Cascade",6)
        for x in (-.033,.132):
            fringe(x,.393,.021,.141)
        for i in range(3):
            stone(-.097+.085*i,.036,.425,.065,rand(.062,.131),"4c5648",n=5)
    wet_masonry(colors,.439)
    # Buttresses support short stone chutes on the four diagonals.
    for i in range(4):
        a = (i+.5)*tau/4
        x,z = sin(a),cos(a)
        strip((x*.511,0,z*.511),(x*.446,.253,z*.446),rng.choice(colors),
              [(0,.106),(.35,.099),(.81,.057),(1,.076)],6,.128,.057)
        with finish("Alloy"):
            strip((x*.487,.229,z*.487),(x*.341,.201,z*.341),bronze,
                  [(0,.047),(.43,.055),(.68,.036),(1,.043)],7)
        flow(lambda t: point(0,0,a,.344-.062*t,.205-.049*t*t),.018,
             "7778ac" if magic else "88afa8",flow_slot,5)
    waterline(colors,.161)


def vortex():
    """Fractured tracery around a dark sink, rising sheets curling towards its heart."""
    footing(0,.015,.442,2.025)
    for s,y in ((-1,1.02),(1,.722)):
        x,z = .302*s,-.451
        drum(x,z,"555054",[(.046,.151),(.241,.129),(.293,.102),(y-.206,.067),(y-.148,.094),(y-.116,.09)],7)
        with finish("Alloy"):
            for h in (.28,y-.175):
                drum(x,z,bronze,[(h,.101),(h+.026,.104)],7)
        for j in range(5):
            a = tau*j/5
            strip(point(x,z,a,.054,y-.151),point(x,z,a,.071,y+.14),
                  rng.choice(slate),[(0,.029),(.4,.033),(1,.003)],5)
        with finish("Mana"):
            drum(x,z,"9582a1",[(y-.16,.015),(y-.036,.052),(y+.244,.003)],6)
    for x,z,h in ((-.341,.45,.297),(.325,.406,.408),(-.21,-.717,.659)):
        strip((x,0,z),(x*.95,h,z+.065),rng.choice(slate),[(0,.109),(.67,.084),(1,.043)],6,.12,.19)
    course(0,.08,.01,.046,.414,.061,slate,20,.5,1.86)
    course(0,.08,.054,.047,.435,.081,slate,22,depth=1.86)
    water(0,.08,.083,.374,("141329","252449","423d70","251f3d"),1.96,"Mana",.027)
    # A jagged raised shaft around the rising stream. Cracked ribs brace the
    # near rim against the two rear piers, leaving the central funnel free.
    course(0,-.183,.074,.184,.284,.064,slate,11,.5,1.036,chipped=True)
    drum(0,-.183,"1b1a28",[(.086,.199),(.105,.216)],12)
    with finish("Mana"):
        drum(0,-.183,"76649f",[(.093,.09),(.114,.129)],10)
    for s in (-1,1):
        arch=[(.323,.126,.177),(.348,.392,.11),(.361,.554,-.047),
              (.335,.69,-.224),(.305,.78 if s<0 else .646,-.44)]
        for a,b in zip(arch,arch[1:]):
            strip((s*a[0],*a[1:]),(s*b[0],*b[1:]),rng.choice(slate),
                  [(0,.072),(.869,.051),(1,.061)],6,rough=.13)
        beam((s*.301,.275,.109),(s*.261,.174,-.087),.065,iron)
    # Broken dressed stones at the submerged edge. Narrow splashes against
    # their inner faces take the same animated highlights as the current.
    for i in range(18):
        a = (i+.37)*tau/18
        r = rand(.344,.383)
        x,z = sin(a)*r,.08+cos(a)*r*1.86
        h = rand(.102,.244)
        stone(x,.023,z,.071,h,rng.choice(slate),1.31,6)
        if i%3:
            flow(lambda t: point(0,.08,a+.17*t,r-.056,.079+(h-.053)*sin(t*tau/2),1.86),
                 .012,"635b92","Mana",5)
    # A rising funnel with tapered, scalloped edges. Both surfaces remain visible through the gaps.
    with finish("Mana"):
        for arm,c in enumerate(("554e85","9586b3","424d74")):
            old = None
            for i in range(49):
                t = i/48
                a = arm*tau/3+tau*(1.73*t+.046*sin(t*7))
                h = .052+t*(1.065-.117*arm)
                width = .002+.046*sin(t*tau/2)**.77*(.86+.25*sin(27*t+arm))
                r = .029+.254*t+.034*sin(11*t)
                ring = [point(0,-.176-.233*t,a+u*.13,r+u*width,h+v*width,1.21)
                        for u,v in ((-1,-.28),(.42,.21),(1,.34),(.38,.083))]
                if old:
                    for j in range(4):
                        face([old[j-1],old[j],ring[j],ring[j-1]],c,(.73,1.08,1.36,.88)[j])
                old = ring
            # A fine, bright secondary thread peels away from each sheet.
            def spray(t):
                u = .17+.76*t
                a = arm*tau/3+tau*(1.73*u+.046*sin(u*7))+.13
                r = .053+.268*u+.034*sin(11*u)+.038*sin(t*tau/2)
                return point(0,-.176-.233*u,a,r,.069+u*(1.065-.117*arm),1.21)
            flow(spray,.013,"a59fc7","Mana",23)
        for i in range(17):
            t = rand(.2,1.05)
            a = rand(0,tau)
            x,z = sin(a)*.32,-.37+cos(a)*.384
            drum(x,z,"a998ba",[(t,.002),(t+.026,.014),(t+.072,.001)],5)

    # A broken lancet has fallen across the lip. Tilted ribs and the inset
    # bronze rails carry the eye to the submerged end of the spiral.
    for s in (-1,1):
        x,z = s*.322,.433
        top = .479 if s == 1 else .365
        drum(x,z,slate[1],[(.039,.098),(.192,.128),(.225,.093),(top,.079)],7)
        for y in (.175,top-.036):
            with finish("Alloy"):
                drum(x,z,bronze,[(y,.114),(y+.033,.103)],7)
        for d in (-1,1):
            a = (x+d*.033,top,z)
            b = (s*.218+d*.021,top+.139,z+.051)
            c = (s*.079+d*.028,top+.204,z+.093)
            beam(a,b,.055,rng.choice(slate))
            beam(b,c,.045,iron if d == s else rng.choice(slate))
        for j in range(6):
            t = s*(.091+j*.132)
            u,v = .411*sin(t),.082+.79*cos(t)
            stone(u,.031,v,rand(.051,.092),rand(.124,.22),rng.choice(slate),1.12)
            with finish("Earth"):
                stone(u,.022,v+.054,.065,rand(.078,.132),"464336",1.3,5)
        fringe(s*.276,.723,.062,.141)
        def runnel(t):
            return s*(.299-.243*t),.088+.301*(1-t)**2,.422-.486*t
        flow(runnel,.032,"7e83c3","Mana")
    waterline(slate,.083)


def mineral_spring():
    """A mineral-rich seep in a moss-lined limestone cleft with three travertine shelves."""
    footing(0,0,.446,2.035)
    for i in range(11):
        x,z = rand(-.33,.33),rand(-.823,-.623)
        h = rand(.71,1.067)-.45*x
        strip((x,0,z),(x-.08,h,z+.05),rng.choice(calcite),
              [(0,.154),(.57,.128),(.621,.105),(.89,.117),(1,.066)],7,rand(0,4),.15)
    for s in (-1,1):
        for i in range(9):
            z = -.647+i*.159
            x = s*rand(.306,.379)
            h = (.41-.29*z)*rand(.74,1.21)
            stone(x,0,z,rand(.079,.131),h,rng.choice(calcite),1.46)
            if i%2:
                fringe(x,z,h*.74,rand(.109,.192))
    for x,z in ((.271,-.54),(-.382,-.306),(-.244,.727),(.394,.183)):
        fringe(x,z,.087,.169)
    for j,(x,z,y,r) in enumerate(((0,.305,.078,.406),(.013,-.269,.354,.222),(-.046,-.633,.599,.279))):
        drum(x,z,rng.choice(calcite),[(.012,r*.978),(y*.66,r*.907),(y-.012,r)],19,.944)
        water(x,z,y,r*.944,("183c3c","276467","376360","1a3731"),.927)
        splash(x,y,z-r*.38,.37*r)
        for a in (.86, 2.71, 3.97, 5.26):
            # Pale mineral crust above a wet overhang at the shaded edge.
            u,v = x+r*.794*sin(a),z+r*.733*cos(a)
            stone(u, y-.047, v, r*.21, .078, "53634e", 1.23, 6)
            stone(u, y+.006, v, r*.18, .058, rng.choice(calcite), 1.17, 5)
            fringe(u, v, y+.039, r*.265)
        for i in range(23):
            if j and (i < 2 or i >= 22):
                continue
            a = tau*i/23
            stone(x+sin(a)*r*.939,max(0,y-.082),z+cos(a)*r*.866,.049,
                  rand(.098,.136) if j else .088,rng.choice(calcite),.91,5)
        if j:
            spill(x,z+r*.732,y+.014,.153,.106 if j == 1 else .166,.29 if j == 1 else .259)
    spill(-.063,-.76,.824,.119,.162,.225)
    # Lime terraces at the foot of the seep. The low edge is breached at
    # centre, where a rivulet drains through a shallow gravel fan.
    for i in range(21):
        a = (i-10)*.143
        if abs(a)<.252:
            continue
        x,z = .391*sin(a), .322+.38*cos(a)
        h = rand(.135,.243)*(.87+.4*abs(a))
        drum(x,z,rng.choice(calcite),
             [(0,.072),(.38*h,.083),(.56*h,.06),(.93*h,.071),(h,.047)],6)
        with finish("Earth"):
            stone(x,.018,z+.079,.094,rand(.051,.119),"545037",1.47,6)
        if i%4 == 1:
            fringe(x,z+.075,.069,.156)
    with finish("Earth"):
        drum(0,.753,"534839",[(0,.178),(.027,.162)],9,1.35)
    water(0,.785,.033,.095,clear,1.65)
    spill(0,.623,.086,.093,.132,.052)
    # Two exposed roots crossing the cleft split into finer, dipping ends.
    for s in (-1,1):
        nodes = [(s*.317,.419,-.179),(s*.232,.311,-.017),
                 (s*.273,.253,.227),(s*.21,.156,.329)]
        for i,(a,b) in enumerate(zip(nodes,nodes[1:])):
            with finish("Bark"):
                strip(a,b,bark,[(0,.046-i*.01),(.65,.041-i*.01),(1,.039-i*.01)],6,rough=.11)
                strip(b,(b[0]-.094*s,.072,b[2]+.117),bark,[(0,.021),(1,.004)],5)
    waterline(calcite,.132)
