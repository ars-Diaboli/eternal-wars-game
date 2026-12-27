"""Sun-bleached remains, split carapaces and the silt lodged beneath them."""
from math import cos, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import UP, paint, radial


BONE = paint('eddcbc')
HORN = paint('b59368')
HIDE = paint('78553f')
SHELL = paint('a46447')
SILT = paint('806548')


def sweep(s, path, radii, colour=BONE, n=5, *, grain='gills', start=False, light=None):
    """Cross sections along a bone. Keep a continuous ridge and darken stained undersides."""
    path = np.asarray(path)
    wear = [s.u(.90, 1.08) for _ in range(n)]
    side = UP
    for j, (p, r) in enumerate(zip(path, radii, strict=True)):
        d = unit(path[min(j+1, len(path)-1)]-path[max(0, j-1)])
        if abs(d@side) > .98:
            side = np.eye(3)[np.argmin(abs(d))]
        across = unit(np.cross(side, d))
        side = np.cross(d, across)
        height, width = (r, r) if np.isscalar(r) else r
        shade = 1 if light is None else light[j]
        t = j/(len(path)-1)
        ring = []
        for i in range(n):
            a = i*tau/n
            edge = side*height*cos(a)+across*width*sin(a)
            pt = p+edge*wear[i]*s.u(.96, 1.04)
            wet = np.clip(pt[1]*9, 0, 1)
            tint = (.48+.52*wet)*colour+(.22-.22*wet)*SILT
            # Run the mineral grain lengthwise, with no sharp seam on the brow or tusk.
            if grain == 'bark':
                uv = (.5+.34*cos(a), .09+.79*t+.055*sin(a))
            else:
                uv = (.45+.38*t+.097*cos(a), .48+.126*sin(a)+.045*t)
            ring.append(s.point(pt, tint*shade*wear[i], uv))
        if j:
            s.strip(grain, prev+[prev[0]], ring+[ring[0]])
        if (not j and start) or j == len(path)-1:
            centre = (.5, .09+.79*t) if grain == 'bark' else (.45+.38*t, .48+.045*t)
            core = s.point(p, colour*shade*.65, centre)
            for i in range(n):
                if j:
                    s.tri(grain, ring[i-1], core, ring[i])
                else:
                    s.tri(grain, ring[i], core, ring[i-1])
        prev = ring


def socket(s, pos, axis, width, height, n=9):
    """Bony orbital rim, with a silt-darkened cavity inside the broken edge."""
    axis = unit(np.asarray(axis))
    side = unit(np.cross(UP, axis))
    top = np.cross(axis, side)
    loop = [sin(i*tau/n)*side*width*s.u(.88, 1.10)+cos(i*tau/n)*top*height*s.u(.86, 1.12)
            for i in range(n)]
    for j, (r, lift, value) in enumerate([(1.34, -.62, .77), (1., .30, 1.11), (.82, .18, .38)]):
        ring = [s.point(pos+v*r+axis*width*lift, BONE*value, (.8*i/n, .3*j))
                for i, v in enumerate(loop)]
        if j:
            s.strip('gills', prev+[prev[0]], ring+[ring[0]])
        prev = ring
    core = s.point(pos+axis*width*.05, SILT*.17, (.4, .75))
    for i in range(n):
        s.tri('gills', ring[i-1], core, ring[i])


def skull(s, kind):
    """Nape to nose, narrowing behind the eye and above the tooth row."""
    large = kind in ('ram', 'aurochs')
    w = .152 if large else .128
    sweep(s, [(0, .185, -.19), (0, .19, -.105), (0, .18, -.03), (0, .165, .042),
              (.006, .144, .115), (.014, .078, .244), (.015, .062, .34)],
          [(.085, .087), (.146, w), (.155, w*.95), (.128, w*1.04), (.106, .09),
           (.070, .061), (.039, .048)], BONE, 12 if large else 8, start=True,
          light=[.65, .92, 1.04, 1.06, .94, 1, .78])
    for k in (-1, 1):
        socket(s, (k*w, .196, .05), (.85*k, .37, .39), .055, .061, 10 if large else 7)
        sweep(s, [(k*w, .12, -.046), (k*w*1.06, .104, .047), (k*.072, .091, .164)],
              [.034, .023, .044], BONE*.91, 6 if large else 4)
        if large:
            sweep(s, [(k*.096, .075, -.092), (k*.091, .034, .091), (k*.056, .038, .195)],
                  [.04, .025, .02], BONE*.75, 5)
            sweep(s, [(k*.031, .245, .115), (k*.053, .170, .201), (k*.043, .089, .33)],
                  [.017, .019, .008], BONE, 4)
    socket(s, (.015, .123, .319), (0, .75, .66), .032, .046, 8 if large else 6)


def horns(s):
    ram = s.name == 'ram'
    skull(s, s.name)
    if ram:
        # A narrower forehead, Roman nose and shorter muzzle than the aurochs.
        for i, (x, y, z, *colour) in enumerate(s.points):
            s.points[i] = (.88*x, y*(1.09-.76*z*z), .84*z, *colour)
    for k in (-1, 1):
        if ram:
            # Spiral back from either temple. The lower curl rests on the soil.
            path = [(.045, .232, -.055), (.145, .318, -.095), (.245, .363, -.14),
                    (.318, .33, -.139), (.36, .235, -.116), (.376, .128, -.08),
                    (.369, .063, 0), (.337, .044, .103), (.303, .092, .167), (.265, .17, .15)]
            radii = [.074, .089, .095, .084, .074, .066, .053, .037, .025, .004]
        else:
            path = [(.047, .201, -.081), (.18, .237, -.115), (.267, .245, -.167),
                    (.352, .235, -.199), (.427, .269, -.225), (.49, .332, -.219),
                    (.531, .416, -.154), (.548, .492, -.093)]
            radii = [.103, .080, .072, .056, .044, .034, .02, .003]
        # Worn growth rings along the broader keratin base.
        points, size, light = [], [], []
        for j, ((x, y, z), r) in enumerate(zip(path, radii, strict=True)):
            p = np.array([x*k, y, z+(k*.035 if not ram else 0)])
            if j and j < len(path)-2:
                points.append(.42*points[-1]+.58*p)
                size.append((size[-1]+r)*.466)
                light.append(.69)
            points.append(p)
            size.append(r)
            light.append(.42 if j >= len(path)-2 else 1.06)
        if k < 0:
            points.pop()
            size.pop()
            light.pop()
        sweep(s, points, size, HORN, 9 if ram else 11, light=light)


def mammoth(s):
    # High, domed cranium and the nasal aperture between the two heavy sockets.
    sweep(s, [(0, .22, -.315), (0, .272, -.248), (0, .282, -.13), (0, .26, -.037),
              (-.015, .224, .05), (-.027, .213, .128)],
          [(.124, .103), (.229, .184), (.266, .24), (.238, .237), (.175, .194), (.11, .13)],
          BONE, 20, start=True, light=[.65, .86, 1, 1.05, .95, .63])
    socket(s, (-.021, .338, .138), (0, .48, .88), .101, .123, 16)
    for j in range(3):
        x = -.021+j*.017
        sweep(s, [(x, .506, -.025), (x+.005, .465, .072), (x-.012, .443, .107)],
              [.013, .011, .004], BONE*(.81+.12*j), 5)
    for k in (-1, 1):
        socket(s, (.211*k, .218, .044), (.90*k, .31, .51), .059, .054, 12)
        sweep(s, [(.17*k, .145, -.19), (.247*k, .123, -.122), (.251*k, .112, .02),
                  (.168*k, .156, .102)], [.04, .038, .028, .047], BONE, 8)
        sweep(s, [(.122*k, .233, .039), (.137*k, .168, .113), (.161*k, .109, .167)],
              [.085, .079, .062], BONE, 11)
        sweep(s, [(.161*k, .109, .157), (.185*k, .071, .225), (.243*k, .044, .308),
                  (.325*k, .044, .395), (.407*k, .074, .449), (.432*k, .135, .479),
                  (.401*k, .198, .518), (.314*k, .245, .532+k*.04), (.236*k, .277, .51)],
              [.051, .059, .054, .05, .042, .035, .028, .016, .004],
              paint('ffe7b8'), 11, light=[.65, .73, .86, .97, .87, .87, 1., 1., .85])
        sweep(s, [(.11*k, .104, -.114), (.104*k, .053, -.039), (.086*k, .043, .128)],
              [.068, .06, .041], BONE*.72, 7)
        for j in range(5):
            x = k*(.048+j*.026)
            sweep(s, [(x, .104, .025), (x, .067, .092), (x, .067, .141)],
                  [.017, .014, .008], BONE*.95, 4)


def ribs(s, n, h, width, length, *, lean=.024):
    """Broken ribs spring from a bowed spine, with a few half sunk into the loam."""
    for j in range(n):
        t = j/(n-1)
        x = -.126+length*t
        top = h*(1-.18*t+.08*sin(t*3))
        w = width*(.74+.28*sin(t*3.65))
        for k in (-1, 1):
            bend = .013*sin(j*4.913+k)
            path = [(x, top, .006*k-lean), (x+.011, top*.84, .71*w*k-lean),
                    (x+.024+bend, top*.43, k*w), (x+.025+bend, top*.075, k*w*.91+lean*.65),
                    (x+s.u(.013, .055), .005, k*w*.56+lean)]
            m = 5 if s.u(0, 1) > .25 else s.rng.choice((3, 4))
            thick = [.014, .011, .009, .008, .005]
            sweep(s, path[:m], thick[:m], BONE*s.u(.82, 1.08), 3 if n < 6 else 4)


def limb(s, a, b, r=.014, n=4):
    """Flared joints at either end of a narrow shaft."""
    a, b = np.array(a), np.array(b)
    sweep(s, [a, a*.72+b*.28, a*.25+b*.75, b], [r*1.35, r*.72, r*.65, r*1.23],
          BONE, n, start=True, light=[.83, 1., 1., .86])


def skeleton(s):
    drake = s.name == 'drake'
    begin = len(s.points)
    skull(s, s.name)
    # Turn the head slightly out from the body, chin against the bank.
    for i in range(begin, len(s.points)):
        x, y, z, *colour = s.points[i]
        if drake:
            x *= 1.24+.88*z
        s.points[i] = (-.357-.43*z+.09*x, .43*y, .43*x+.09*z+.034, *colour)
    sweep(s, [(-.301, .075, .011), (-.234, .116, -.005), (-.156, .193, -.020),
              (-.037, .215, -.023), (.091, .197, -.025), (.197, .155, -.014),
              (.245, .119, .014), (.309, .082, .049)],
          [.041, .023, .030, .024, .023, .026, .035, .017], BONE, 6)
    ribs(s, 7 if drake else 8, .202, .136, .295)
    for k in (-1, 1):
        sweep(s, [(.17, .15, -.014), (.217, .146, .052*k),
                  (.279, .116, .079*k), (.308, .067, .058*k)],
              [.025, (.051, .027), (.038, .017), .016], BONE, 5)
        knee = (.143+k*.047, .048, .181*k)
        foot = (.348+k*.08, .018, .24*k)
        limb(s, (.244, .119, .069*k), knee, .022)
        limb(s, knee, foot)
        limb(s, foot, np.array(foot)+[-.013, -.004, .102*k], .011)
        start = (-.172, .138, .08*k-.018)
        sweep(s, [(-.143, .187, -.022), (-.132, .186, .047*k-.019), start],
              [.019, (.016, .046), .018], BONE, 5)
        knee = (-.215+k*.053, .065, .188*k)
        hoof = (-.159+k*.076, .018, .306*k)
        limb(s, start, knee, .022)
        limb(s, knee, hoof)
        limb(s, hoof, np.array(hoof)+[-.112, .001, -.024*k], .011)
        if drake:
            sweep(s, [(-.352, .104, .04*k+.033), (-.31, .144, .08*k+.03),
                      (-.247, .19, .092*k+.022)], [.028, .021, .002], HORN*.71, 5)
            for j in range(3):
                p = np.array([-.46+.021*j, .046+j*.007, .057+.032*k])
                sweep(s, [p, p+[.004, -.033, .003*k]], [.009, .002], BONE, 3)
            wrist = (-.021, .054 if k > 0 else .19, .437*k)
            limb(s, (-.139, .154, k*.026), (-.18, .301, k*.242), .023)
            limb(s, (-.18, .301, k*.242), wrist, .019)
            for j in range(4):
                tip = (.203+.062*j, .021, k*(.55-.055*j))
                sweep(s, [wrist, (.154, .063, k*(.523-.042*j)), tip], [.012, .009, .002],
                      BONE*.92, 4)
        else:
            sweep(s, [(-.358, .119, .036*k+.033), (-.332, .181, .09*k+.02),
                      (-.312, .246, .165*k), (-.240, .27, .231*k), (-.169, .291, .282*k)],
                  [.019, .018, .013, .01, .003], HORN, 5)
            for j in range(3 if k > 0 else 2):
                x, y, z = [(-.336, .17, .081*k+.022), (-.311, .244, .164*k),
                           (-.247, .264, .225*k)][j]
                sweep(s, [(x, y, z), (x-.028, y+.059, z+k*.025),
                          (x-s.u(.035, .09), y+.111, z+k*.041)], [.013, .008, .002], HORN, 4)
    if drake:
        sweep(s, [(.298, .088, .042), (.407, .06, .063), (.497, .031, 0), (.542, .011, -.124)],
              [.023, .02, .014, .003], BONE, 5)
    for j in range(7):
        x = -.16+j*.05
        y = .199+.019*sin(j*.7)-.004*j
        sweep(s, [(x, y-.014, -.02), (x+.014, y+.045-.002*j, -.03)], [.015, .005], BONE*.94, 4)


def boar(s):
    sweep(s, [(-.505, .072, .029), (-.418, .089, .007), (-.34, .135, -.016),
              (-.239, .141, -.037), (-.139, .122, -.024), (-.108, .10, -.027)],
          [(.041, .051), (.054, .066), (.106, .11), (.128, .148), (.104, .118), (.071, .09)],
          HIDE, 11, start=True, grain='bark')
    sweep(s, [(-.51, .074, .032), (-.485, .073, .021)], [(.041, .047), (.045, .052)],
          HIDE*.56, 8, start=True)
    sweep(s, [(-.145, .218, -.028), (.013, .207, -.026), (.168, .18, -.014), (.308, .128, .058)],
          [.035, .022, .024, .039], BONE, 6)
    ribs(s, 6, .211, .143, .249)
    sweep(s, [(.146, .134, .011), (.237, .113, .034), (.31, .091, .054), (.372, .059, .082)],
          [(.083, .11), (.116, .139), (.091, .134), (.056, .076)], HIDE*.91, 11, start=True,
          grain='bark')
    for k in (-1, 1):
        sweep(s, [(-.34, .184, .051*k), (-.314, .197, .111*k), (-.264, .164, .139*k),
                  (-.239, .124, .143*k)], [.039, (.027, .048), (.021, .04), .011], HIDE*.86, 6)
        sweep(s, [(-.44, .057, .044*k+.01), (-.46, .06, .09*k+.01),
                  (-.475, .104, .111*k), (-.477, .157, .092*k)],
              [.016, .018, .013, .003], BONE, 6)
        for x, side in ((-.202, -1), (.245, 1)):
            knee = (x+k*.059, .037, k*.192)
            hoof = (knee[0]+side*.12, .016, k*.274)
            sweep(s, [(x, .123, k*.048), (x+.035, .09, k*.145), knee],
                  [.083, .055, .029], HIDE, 7, grain='bark')
            limb(s, knee, hoof, .018)
            sweep(s, [hoof, np.array(hoof)+[.039*side, .002, .027*k]],
                  [.023, .016], HIDE*.54, 6)
        # Clumps of dry guard hairs at the torn edge of the hide.
        for j in range(19):
            t = j/18
            x = s.u(-.255, -.163) if j%2 else s.u(.177, .224)
            p = np.array([x, .115+.093*cos(t*1.54), .112*k*sin(t*1.54)+x*.126])
            sweep(s, [p, p+np.array([s.u(.045, .083) if x < 0 else -.047, .021, k*.033])],
                  [.017, .005], HIDE*s.u(.89, 1.47), 3)


def crocodile(s):
    hide = paint('87714c')
    sweep(s, [(-.51, .058, .009), (-.43, .06, .003), (-.303, .069, -.035),
              (-.251, .09, -.041), (-.15, .076, -.016), (-.119, .061, -.018)],
          [(.023, .034), (.024, .042), (.045, .066), (.069, .084), (.067, .081), .049],
          hide, 7, start=True)
    sweep(s, [(-.504, .023, .006), (-.428, .022, .004), (-.287, .031, -.033)],
          [(.013, .027), (.016, .039), (.023, .06)], BONE*.88, 5, start=True)
    sweep(s, [(-.168, .118, -.02), (-.06, .14, -.02), (.106, .115, -.019), (.189, .076, .013)],
          [.026, .021, .02, .041], BONE, 5)
    ribs(s, 5, .133, .092, .238, lean=.017)
    sweep(s, [(.122, .078, -.005), (.188, .061, .003), (.263, .049, .046),
              (.37, .034, .077), (.464, .023, .062), (.535, .014, -.018)],
          [(.054, .076), (.061, .095), (.044, .058), .034, .023, .004], hide, 6, start=True)
    for j in range(6):
        p = np.array([.178+j*.048, .111-j*.011, .011+.061*sin(.4*j)])
        sweep(s, [p, p+[.022, .042-j*.003, 0]], [.018, .003], hide*.7, 3)
    for k in (-1, 1):
        socket(s, (-.267, .11, -.044+k*.071), (-.39, .8, k), .021, .018, 5)
        for x, side in ((-.181, -1), (.193, 1)):
            knee = (x+side*.048, .041, .145*k)
            ankle = (x-side*.043, .021, .193*k)
            sweep(s, [(x, .077, .048*k), knee, ankle], [.037, .029, .016], hide, 5)
            for j in (-1, 1):
                sweep(s, [ankle, np.array(ankle)+[-.033+j*.018, -.01, k*(.042+j*.016)]],
                      [.014, .003], hide*.85, 3)


def pincers(s, k, colour):
    """Dry carpus, palm and two curved fingers, often missing a tip."""
    crab = s.name == 'crab'
    size = 1 if crab else .75
    z = (.25 if crab else .316)+s.u(-.03, .03)
    sweep(s, [((.17 if crab else .072)*k, .092, z-.194), (.367*k, .056, z-.136),
              (.337*k, .052, z-.041)],
          [.059*size, .051*size, .036*size], colour*.71, 6)
    sweep(s, [(.336*k, .048, z-.07), (.324*k, .076, z), (.257*k, .088, z+.076),
              (.213*k, .058, z+.11), (.156*k, .044, z+.118), (.066*k, .039, z+.092)],
          np.array([.039, .077, .081, .049, .029, .008])*size, colour, 8,
          light=[.67, .93, 1, .84, .64, .47])
    tip = (.074*k, .079, z+.046) if k == 1 else (.135*k, .091, z+.035)
    sweep(s, [(.252*k, .105, z+.048), (.192*k, .121, z+.033), (.133*k, .133, z+.017), tip],
          np.array([.04, .041, .023, .008])*size, colour, 6, light=[.91, .94, .64, .43])
    if crab:
        for i in range(3):
            x = (.139+.027*i)*k
            sweep(s, [(x, .044, z+.104), (x, .084, z+.075)], [.018, .003], HORN, 4)


def crab(s):
    # Inverted shield. Keep the seams between the pale ventral plates visible from above.
    sweep(s, [(0, .069, -.316), (0, .081, -.188), (0, .085, -.037), (0, .08, .061),
              (0, .083, .187)], [(.034, .13), (.077, .26), (.089, .347), (.073, .31), (.063, .183)],
          SHELL*.87, 13, start=True)
    for j in range(5):
        z = -.258+.078*j
        w = .152+.102*sin(.63*j)
        y = .126+.045*sin(.68*j)
        sweep(s, [(-w, y-.036, z), (-w*.45, y, z-.023), (0, y+.01, z),
                  (w*.45, y, z-.019), (w, y-.036, z)], [(.031, .032)]*5, BONE*.82, 6)
        sweep(s, [(0, y+.036, z-.048), (0, y+.046, z), (0, y+.042, z+.029)],
              [(.019, .069-j*.01), (.02, .059-j*.01), (.012, .054-j*.01)], HORN, 5)
    for k in (-1, 1):
        pincers(s, k, SHELL)
        for j in range(4):
            x = k*(.25+.064*sin(j*.91))
            z = .08-.105*j
            knee = (x+k*.128, .226+s.u(-.07, .063), z-.096)
            tip = (x+k*s.u(-.036, .088), .344+s.u(-.08, .045), z-.207)
            if j == 1 and k > 0:
                # One of the leg tips has broken off at the pale inner joint.
                tip = (x+k*.072, .14, z-.175)
            sweep(s, [(x*.65, .104, z), (x, .143, z), knee],
                  [.048, .052, .029], SHELL, 6, light=[.8, 1.16, .6])
            sweep(s, [knee, np.array(knee)+[-k*.017, .042, -.04], tip],
                  [.026, .038, .022], SHELL, 5, light=[1.54, 1., .69])
            if (j, k) not in ((1, 1), (2, -1)):
                sweep(s, [tip, np.array(tip)+[-k*.046, -.027, -.028],
                          np.array(tip)+[-k*.081, -.098, -.056]], [.017, .018, .003], SHELL*.65, 4)
            sweep(s, [(x*.94, .072, z), (x+k*.054, .091, z+.013)], [.044, .004], SHELL, 5)
        for j in range(4):
            point = np.array([.234*k, .126, .027-.027*j])
            sweep(s, [point, point+UP*.055, point+UP*.057],
                  [.031, .019, .01], BONE*.79, 5, light=[.66, 1.19, .41])


def scorpion(s):
    colour = paint('896048')
    sweep(s, [(0, .064, -.239), (0, .067, .027), (0, .053, .172)],
          [(.041, .06), (.057, .123), (.042, .09)], colour*.68, 8, start=True)
    for j in range(6):
        z = -.246+.064*j
        w = .089+.062*sin(j*.63)
        h = .074+.023*sin(j*.69)
        sweep(s, [(0, .071, z-.016), (0, .074, z), (0, .066, z+.063)],
              [(h*.78, w*.88), (h, w), (h*.76, w*.88)], colour, 9,
              light=[.61, 1.21, .78])
        for k in (-1, 1):
            sweep(s, [(k*w*.61, .095, z-.01), (k*w*.71, .069+h*.87, z+.01),
                      (k*w*.74, .124, z+.048)], [.031, .022, .004], HORN*.83, 4)
    # Five hollow metasomal sections trailing around one side of the carcass.
    tail = np.array([(0, .073, -.222), (-.042, .057, -.338), (.061, .044, -.424),
                     (.225, .068, -.438), (.364, .119, -.341), (.416, .174, -.183)])
    for j, (a, b) in enumerate(zip(tail, tail[1:])):
        w = .066-.006*j
        sweep(s, [a, .653*a+.347*b, b], [w*.67, w, w*.65], colour, 7,
              light=[.57, 1.11, .77])
    sweep(s, [tail[-1], (.416, .197, -.127), (.385, .186, -.083),
              (.364, .151, -.09), (.366, .099, -.124)], [.032, .046, .033, .018, .004],
          colour*.71, 7)
    for k in (-1, 1):
        pincers(s, k, colour)
        for j in range(4):
            z = .118-.083*j
            x = k*(.251+.038*sin(j*.89))
            knee = (x, s.u(.081, .173), z+.062-j*.026)
            foot = (x+k*s.u(.026, .111), .026, z+.064-j*.044)
            if k < 0 and j == 3:
                foot = (-.164, .037, -.248)
            sweep(s, [(.065*k, .081, z), (.163*k, .072, z), knee, foot],
                  [.039, .04, .027, .018], colour, 5, light=[.76, .93, 1, .72])
            sweep(s, [foot, np.array(foot)+[-k*.023, .015, -.043],
                      np.array(foot)+[-k*.073, .004, -.084]], [.017, .014, .003], HORN, 4)
        sweep(s, [(.044*k, .079, .123), (.058*k, .046, .196), (.017*k, .027, .211)],
              [.043, .033, .011], colour*.74, 5)


def wash(s, x, z, width, depth, h, n=11):
    """Low, ragged fan of deposited sediment with a feathered edge."""
    ridge = np.array([x, h, z])
    peak = ridge + radial(s.u(0, tau))*depth*.28
    phase = s.u(0, tau)
    soil = SILT*s.u(.95, 1.19)
    outline = [radial(phase+i*tau/n)*[width, 0, depth]*s.u(.65, 1.32) for i in range(n)]
    for j, t in enumerate((0, .45, .76)):
        ring = []
        for offset in outline:
            p = (ridge+offset)*(1-t)+t*peak
            p[1] = -.005+h*t*s.u(.68, 1.17)
            ring.append(s.point(p, soil*s.u(.71, 1.16)))
        if j:
            s.strip('soil', prev+[prev[0]], ring+[ring[0]])
        prev = ring
    centre = s.point(peak, soil*.73)
    for i in range(n):
        s.tri('soil', ring[i-1], centre, ring[i])


def burial(s):
    """Broken earth below the skull or open cage. Leave gaps between scattered fragments."""
    head = s.name in ('aurochs', 'ram', 'mammoth')
    if head:
        wash(s, .026, -.033, .199, .234, .076, 15)
        limb(s, (-.259, .021, .231), (-.089, .02, .285), .019, 6)
        limb(s, (.26, .022, .102), (.163, .023, .238), .023, 6)
        if s.name == 'mammoth':
            for j in range(3):
                x = -.367+j*.094
                sweep(s, [(x, .019, -.14), (x-.054, .045, -.074), (x-.042, .049, .021),
                          (x+.023, .032, .088), (x+.079, .02, .113)],
                      [.014, .02, .015, .014, .027], BONE*.88, 6, start=True)
    elif s.name in ('crab', 'scorpion'):
        wash(s, -.052, -.085, .262, .235, .067)
        wash(s, .142, .14, .139, .094, .038)
    else:
        # A discontinuous wash catches the rib tips but leaves open gaps under the cage.
        wash(s, .09, .097, .127, .097, .053)
        wash(s, -.073, -.093, .128, .093, .041)
        wash(s, -.312, .013, .137, .102, .049)
        wash(s, .231, -.012, .115, .072, .029, 7)
    for j in range(5):
        if s.count()+42 > s.limit:
            break
        edge = radial(j*2.37)
        pos = np.array([.275, 0., .227])*edge*s.u(.73, 1.16)
        w = s.u(.024, .061)
        s.rock(pos, (w, .75*w, .69*w), SILT*s.u(.79, 1.23), n=6)


def build(s):
    if s.name in ('ram', 'aurochs'):
        horns(s)
    elif s.name == 'mammoth':
        mammoth(s)
    elif s.name in ('stag', 'drake'):
        skeleton(s)
    elif s.name == 'boar':
        boar(s)
    elif s.name == 'crocodile':
        crocodile(s)
    elif s.name == 'crab':
        crab(s)
    elif s.name == 'scorpion':
        scorpion(s)
    else:
        raise ValueError(s.name)
    # Keep the underside in contact when the extremities are at different angles.
    # Compress the lowest band towards the soil without creating coplanar faces.
    for i, (x, y, z, *colour) in enumerate(s.points):
        y = max(y-.016, .15*y)
        s.points[i] = (x, y, z, *colour)
    burial(s)
