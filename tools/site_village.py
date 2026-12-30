"""Original roadside halls, workshops, schools and camps. South is +Z."""
from math import cos, sin, tau

import site_village_fronts as fronts

from site_art import (
    arch, bark, barrel, beam, box, brass, coal, face, finish, iron, m, oak, pick,
    post, rand, rod, roof, stone, strip, table, timber, wall, wheel, wood,
)

lime, bone, amber = "d3bb94", "efe1be", "ffbc60"
clay = ("ad4b35", "88372a", "bd6040", "974532")
pine = ("47775b", "4f7754", "39685a", "578360")
indigo = ("40578b", "476f9c", "5488aa", "384a72")
crow = ("39354a", "545066", "384653", "494958")


def approach(x):
    """Broken paving to meet the road, clear even for a mounted visitor."""
    for i in range(5):
        w = .28 - .022*i
        for side in (-1, 1):
            box(x + side*w*.52 + rand(-.018, .018), 0, .155*i,
                w, .054 - .007*i, .147, pick(m.limestone), .021)


def lamp(x, y, z, w=.145, h=.25):
    box(x, y-.024, z, w+.05, h+.048, .052, bark)
    with finish("Glow"):
        box(x, y, z+.023, w, h, .023, amber)
    box(x, y, z+.036, .018, h, .02, post)
    box(x, y+h*.56, z+.036, w, .018, .02, post)
    box(x, y-.038, z+.04, w+.094, .039, .077, timber)


def door(x, z, r=.211, h=.36, *, pave=True):
    if pave:
        approach(x)
    box(x, 0, z, r*2, h, .067, coal)
    rod((x, h, z), (x, h, z+.034), r, coal, 18)
    for i in range(-3, 4):
        dx = r*i*.27
        box(x+dx, .04, z+.036, r*.248, h+(r*r-dx*dx)**.5-.07, .018, pick((bark, wood, post)))
    for side in (-1, 1):
        for j in range(3):
            box(x+side*r, j*h/3, z+.025, .078, h/3, .103, pick(m.limestone), .021)
        for y in (.16, h):
            box(x+side*r*.59, y, z+.047, r*.62, .032, .019, iron)
        rod((x+side*.046, .25, z+.044), (x+side*.046, .25, z+.075), .017, brass)
    arch(x, h, z+.024, r, 11, m.limestone, .073)
    box(x, h+r-.051, z+.037, .083, .124, .112, lime, .024)


def hall(x, z, w, d, h, rise, tiles, plaster=lime, bays=3):
    """Limewash panels, diagonal braces and joints over a dressed sill."""
    box(x, 0, z, w+.052, .18, d+.036, m.granite[0])
    box(x, .12, z, w, h-.12, d, plaster)
    front = z+d/2
    wall(x-w/2, front, w, 2)
    for y in (.19, h-.084):
        box(x, y, z, w+.073, .082, d+.075, bark)
    for side in (-1, 1):
        a = x+side*w/2
        cheek = [(a, h-.01, z-side*d*.5), (a, h+rise-.02, z), (a, h-.01, z+side*d*.5)]
        face(cheek, plaster)
        box(a, h-.03, z, .065, rise, .068, wood)
        for b in (-1, 1):
            beam((a, .24, z), (a, h-.05, z+b*d*.5), .055, post)
            box(a, .12, z+b*d*.5, .078, h-.12, .078, post)
    for i in range(bays):
        mid = x+w*((i+.5)/bays-.5)
        if i:
            box(mid-w/(2*bays), .13, front, .066, h-.13, .066, bark)
        if i != bays//2:
            lamp(mid, h*.52-.054, front+.014, min(.206, w/bays*.39), .22)
            for side in (-1, 1):
                beam((mid+side*w/(2*bays), h-.252, front),
                     (mid+side*(w/(2*bays)-.194), h-.054, front), .05, wood)
    roof(x, z, w+.15, d+.147, h, rise, tiles)


def spire(x, z, r, y, h, tiles, bend=0):
    """Layered flared shingles and turned cap. The witch's rafters curl across the ridge."""
    for i in range(6):
        def ring(t):
            return (x+bend*t**3, y+t*h, z), r*(.055+.945*(1-t)**1.37)
        a, ra = ring(i/6)
        b, rb = ring((i+1)/6)
        strip(a, b, tiles[i % len(tiles)], [(0, ra*1.04), (.18, ra*.89), (1, rb*.87)], 12)
    rod(b, (b[0], y+h+.113, z), .023, brass)
    rod((b[0], y+h+.029, z), (b[0], y+h+.076, z), .051, brass)


def turret(x, z, r, h, tiles, rise, tint=lime):
    strip((x, 0, z), (x, h, z), tint, [(0, r*1.1), (.23, r), (.74, r*.92), (1, r)], 10)
    for y in (.131, h-.43, h-.083):
        rod((x, y, z), (x, y+.074, z), r*1.054, pick(m.granite), 10)
    lamp(x, h-.338, z+r*.941, .11, .186)
    spire(x, z, r*1.25, h, rise, tiles)


def flue(x, z, height, c):
    strip((x, .1, z), (x, height, z), c, [(0, .206), (.69, .137), (1, .128)], 8)
    for y in (height*.74, height-.135, height-.048):
        rod((x, y, z), (x, y+.054, z), .161, iron, 8)
    rod((x, height, z), (x, height+.009, z), .105, coal)


def dwelling():
    # A deep awning shades the timber porch between the two workshops.
    tiles = ("42584d", "495d52", "344945", "51655a", "475454")
    hall(0, -.48, 2.26, .67, .844, .468, tiles, "b39974")
    for i in range(6):
        box(0, 0, -.047+i*.099, .778, .127, .095, pick((timber, wood, post)))
    for i in range(3):
        box(0, 0, .558+.129*i, .704+.04*i, .096-.031*i, .126, pick(m.limestone), .023)
    for side in (-1, 1):
        x = side*.37
        box(x, .01, .411, .093, .721, .106, bark)
        box(x, .01, .411, .159, .193, .172, pick(m.granite), .024)
        beam((x, .458, .411), (x, .756, .12), .081, wood)
        beam((x, .48, .411), (side*.159, .708, .411), .066, timber)
    box(0, .684, .411, .986, .082, .084, bark)
    roof(0, .176, 1.042, .674, .727, .319, tiles, lean=True)
    door(0, -.147, .253, pave=False)
    flue(.633, -.461, 1.582, "836c5b")
    box(-1.074, .02, .226, .095, 1.264, .112, bark)
    beam((-1.061, .947, .226), (-.823, 1.239, .226), .061, post)
    box(-.862, 1.218, .226, .614, .064, .074, timber)
    for x in (-.894, -.677):
        rod((x, 1.225, .226), (x, 1.111, .226), .019, iron, 5)
    box(-.785, .818, .226, .374, .31, .06, bark)
    box(-.785, .845, .257, .323, .264, .017, "38564f")
    for s in (-1, 1):
        rod((-.785+s*.111, .872, .272), (-.785-s*.086, 1.05, .272), .015, oak, 5)
        strip((-.785-s*.056, 1.028, .272), (-.785-s*.127, 1.088, .272),
              bone, [(0, .031), (.4, .037), (1, .003)], 6)
    # The yard shelters a stack of timber and a tied pair of barrels.
    log_colours = (bark, wood, timber)
    for i in range(3):
        x = .724+i*.182
        rod((x, .113, .067), (x, .113, .65), .098, pick(log_colours), 8)
        rod((x, .113, .648), (x, .113, .661), .074, oak, 8)
    for x in (-1.064, -.8):
        barrel(x, .512, .111, .002)
    for s in (-1, 1):
        for x in (.627, 1.174):
            box(s*x, .01, .37, .08, .611, .082, bark)
            beam((s*x, .35, .37), (s*x, .728, -.082), .066, timber)
        prev = None
        for i in range(11):
            t = i*tau/19-.195
            x, z = s*(.961+.36*cos(t)), .174+.563*sin(t)
            h = rand(.412, .546)
            strip((x, 0, z), (x, h, z), pick(log_colours),
                  [(0, .087), (.78, .074), (1, .009)], 6)
            if prev:
                beam(prev, (x, .277, z), .055, bark)
            prev = (x, .277, z)
        roof(s*.928, .144, .718, .609, .557, .186, m.roof_oak, lean=True)
        box(s*1.011, .001, .885, .284, .042, .154, m.granite[0], .021)


def service_court(wide=True):
    """Eroded earth banks and scattered footing stones at the edges of the service yard."""
    radius = 1.443 if wide else .954
    with finish("Earth"):
        strip((0, 0, -.454), (0, .068, -.454), "554b37",
              [(0, radius), (.33, radius), (1, radius*.91)], 16, tau/32, aspect=.482/radius)
        for side in (-1, 1) if wide else (-1,):
            x = side*(radius-.45)
            strip((x, 0, .342), (x, .069, .342), "605440",
                  [(0, .445), (.34, .456), (1, .408)], 12, tau/24, aspect=1.35)
            for i in range(24):
                u, v = x+rand(-.336, .336), rand(-.16, .779)
                stone(u, .027, v, rand(.044,.094), rand(.046,.122),
                      pick(("544933", "4b4935", "60613f", "766749")), n=5)
                for j in range(3):
                    a = u+rand(-.04,.04)
                    face([(a-.018,.065,v), (a+.018,.065,v),
                          (a+rand(-.056,.056),rand(.12,.22),v+.043)], pick(m.moss))
    for side in (-1, 1) if wide else (-1,):
        for i in range(13):
            m.rubble(side*(radius-rand(.143,.766)),.046,rand(-.256,.804),
                     rand(.044,.111),rand(.063,.15),pick(m.granite))
    for i in range(3):
        box((0 if wide else .48)+.17*(i-1),0,.831,.161,rand(.021,.046),.183,pick(m.granite),.037)


def ashlar_stack(x, z, h, r):
    """Tapered, soot-darkened stack, overhanging cap and iron brace."""
    for j in range(10):
        w = r*(1.52-.061*j)
        box(x,.8+j*(h-.8)/10,z,w,(h-.8)*.101,w,pick(("735748","745546","674e42","7f6451")),.034)
    for y in (h-.233, h-.137):
        box(x,y,z,r*1.193,.043,r*1.193,iron)
    box(x,h-.046,z,r*1.357,.093,r*1.36,"635c53",.032)
    box(x,h+.048,z,r*.886,.009,r*.887,"25201f")


def artifact_merchant():
    from site_architecture import lancet
    service_court()
    hall(0,-.496,2.407,.658,.881,.338,("433948","574254","65515e","604250"),"998574",5)
    door(0,-.159,.208,.431)
    # A ribbed copper lantern above a clerestory, crowned with six open leaves.
    for y,h,r,col in ((.847,.487,.38,"928375"),(.985,.069,.419,iron),(1.274,.096,.419,brass)):
        rod((0,y,-.492),(0,y+h,-.492),r,col,12)
    for i in range(12):
        t = i*tau/12
        lancet(.378*sin(t),1.043,-.492+.378*cos(t),.127,.211,"d59454",t)
    layers = [(0,.421),(.148,.407),(.397,.333),(.668,.188),(.862,.081),(1,.052)]
    with finish("Alloy"):
        strip((0,1.346,-.492),(0,1.935,-.492),"507470",layers,24)
        for i in range(12):
            a = i*tau/12
            prev = None
            for t,r in layers:
                p = (r*cos(a),1.346+.589*t,-.492+r*sin(a))
                if prev:
                    rod(prev,p,.016,"b98f54",5)
                prev = p
        for i in range(6):
            a = i*tau/6
            strip((.043*cos(a),1.876,-.492+.043*sin(a)),(.119*cos(a),2.064,-.492+.119*sin(a)),
                  brass,[(0,.036),(.66,.043),(1,.006)],5)
        rod((0,1.892,-.492),(0,1.967,-.492),.076,brass)
    # The two jewels sit in gold claws on stepped plinths in open, vaulted bays.
    for s,gem in ((-1,"429d94"),(1,"a03753")):
        x,z = s*.978,.374
        for j in range(3):
            r = .411-.048*j
            box(x,j*.089,z,r*2,.09,r*2,pick(m.granite),.023)
        strip((x,.26,z),(x,.559,z),"6e6464",[(0,.269),(.194,.201),(.816,.182),(1,.274)],10)
        for y,r in ((.31,.226),(.524,.276)):
            rod((x,y,z),(x,y+.048,z),r,brass,10)
        for i in range(5):
            a = i*tau/5
            strip((x+.239*cos(a),.521,z+.239*sin(a)),(x+.173*cos(a),.763,z+.173*sin(a)),
                  brass,[(0,.037),(.83,.02),(1,.007)],5)
        with finish("Alloy"):
            strip((x,.548,z),(x,.967,z),gem,[(0,.046),(.61,.2),(.76,.19),(1,.089)],8)
        for v in (-.033,.721):
            for d in (-1,1):
                u = x+d*.341
                strip((u,.064,v),(u,.907,v),"8c7c70",
                      [(0,.088),(.18,.087),(.23,.059),(.886,.052),(1,.085)],8)
                for y in (.238,.823):
                    rod((u,y,v),(u,y+.045,v),.078,brass)
            # A pointed stone arcade carries the fabric ridge on the
            # front pair of posts. Keep the rear opening in shadow.
            for d in (-1,1):
                def arch_pt(t):
                    return x+d*.341*(1-t*t),.893+.355*t,v
                for j in range(5):
                    beam(arch_pt(j/5),arch_pt((j+1)/5),.078,pick(m.granite),1.25)
        for d in (-1,1):
            beam((x+d*.339,.88,-.082),(x+d*.339,.88,.79),.088,bark)
            def vault(t):
                return x+d*.38*t, 1.263-.349*t**.9, .356
            for i in range(6):
                beam(vault(i/6),vault((i+1)/6),.055,pick(("766653","645e53","938363")),15.8)
        rod((x,1.265,-.107),(x,1.265,.81),.029,wood)
        # A specimen hangs behind an iron-bound, locked display grille.
        if s<0:
            for d in (-1,1):
                beam((x+d*.192,.757,.783),(x+d*.12,1.187,.724),.023,iron)
                box(x+d*.192,.467,.778,.036,.318,.041,iron)
            for y in (.469,.769):
                box(x,y,.778,.423,.034,.056,oak)
            for j in range(5):
                box(x+.065*(j-2),.488,.777,.014,.286,.022,iron)
            box(x,.691,.812,.078,.099,.046,brass,.036)
            box(x,.724,.839,.019,.036,.013,coal)
    fronts.exchange()


def war_machine_factory():
    service_court()
    hall(.067,-.502,2.282,.628,.882,.393,("403f42","545253","594942","615a56"),"766863",5)
    door(0,-.184,.271,.378)
    for i in range(2):
        x = -1.118+.361*i
        ashlar_stack(x,-.503,2.069-.298*i,.235)
        box(x,0,-.493,.35,.897,.539,"504741")
    # Open timber hoist, iron spur gear, shaft, slung pulley and hook.
    for x in (.546,1.16):
        box(x,.204,-.154,.083,1.318,.086,bark)
        beam((x,1.006,-.165),(x,1.496,.254),.071,wood)
        beam((x,1.481,-.705),(x,1.481,.342),.103,post)
    # Bearings carry the axle. The toothed rim clears the forward crossbeam.
    for z in (-.196,.248):
        box(.852,1.317,z,.212,.157,.088,post)
        beam((.491,1.481,z),(1.237,1.481,z),.072,timber)
    # Only the track polished by the pinion and the working face of each
    # tooth shine through the scale. The axle and web stay blackened.
    def gear(a,r,z):
        return .852+r*cos(a),1.395+r*sin(a),z
    with finish("Alloy"):
        for i in range(14):
            a = tau*i/14
            beam(gear(a,.297,.438),gear(a,.398,.438),.088,"38383d",1.31)
            beam(gear(a,.357,.438),gear(a,.399,.438),.09,"a49781",1.326)
        for i in range(28):
            a,b = tau*i/28,tau*(i+1)/28
            beam(gear(a,.312,.438),gear(b,.312,.438),.069,"403c3d",1.56)
            beam(gear(a,.315,.492),gear(b,.315,.492),.025,"c5b396")
        for i in range(7):
            beam(gear(0,0,.438),gear(tau*i/7,.304,.438),.048,"504944",1.63)
        rod((.852,1.395,-.286),(.852,1.395,.546),.084,"57493f")
        rod((.852,1.395,.493),(.852,1.395,.523),.11,"91856f",10)
    for i in range(6):
        z = -.081+.033*i
        rod((.852,1.395,z),(.852,1.395,z+.028),.117,post,10)
    rod((.741,1.395,.017),(.741,.912,.017),.019,bark)
    for i in range(5):
        def hook(j):
            return .802-.061*cos(j*.705),.917-.074*sin(j*.705),.017
        rod(hook(i),hook(i+1),.015,iron,5)
    # Field ballista on spoked wheels, with paired bow arms drawn back to the lock.
    box(.964, .33, .351, .187, .148, .973, timber)
    beam((.964, .47, -.065), (.964, .72, .879), .147, post)
    for s in (-1, 1):
        x = .967+s*.256
        wheel(x, .304, .395, .297, 12, 1, 6)
        # Opposed oak wedges brace each tyre against the paving.
        for t in (-1,1):
            beam((x,.046,.395+.129*t),(x,.145,.395+.248*t),.146,oak,.31)
            box(x,.016,.395+.235*t,.146,.114,.069,post)
            box(x,.013,.395+.19*t,.148,.037,.157,wood)
        rod((.968, .304, .395), (.967+s*.327, .304, .395), .066, oak)
        a, b = (.964+s*.262, .631, .451), (.964+s*.414, .593, .206)
        beam((.964, .671, .597), a, .087, oak)
        beam(a, b, .067, wood)
        rod(b, (.964, .558, -.065), .013, bone, 5)
    rod((.964, .551, -.066), (.964, .818, .884), .021, oak)
    strip((.964, .778, .713), (.964, .835, .925), iron, [(0, .081), (1, .008)], 4)
    # Braced shot rack next to the forge, with a spare rim and stacked bolts.
    wheel(-1.122,.352,-.087,.327,14,spokes=7)
    for i in range(3):
        box(-.973,.038,.386+.19*i,.599,.055,.184,post)
    with finish("Alloy"):
        for x,z,h,c in ((-1.11,.456,.087,"494347"),(-.83,.461,.089,"383439"),
                        (-1.115,.737,.09,"574d49"),(-.831,.735,.09,"444145"),
                        (-.978,.604,.278,"4b4546")):
            strip((x,h,z-.02),(x,h+.278,z-.02),c,
                  [(.5-.5*cos(j*tau/16),max(.029,.139*sin(j*tau/16))) for j in range(9)],10,rough=.027)
    for s in (-1,1):
        for j in range(2):
            box(-.973+s*.324,.024+.106*j,.576,.083,.101,.654,bark,.066)
            box(-.973,.024+.106*j,.576+s*.319,.594,.101,.078,post if j==0 else timber,.061)
        for t in (-1,1):
            box(-.973+s*.324,.013,.576+t*.319,.088,.259,.084,iron)
            rod((-.973+s*.325,.184,.576+t*.343),(-.973+s*.325,.184,.576+t*.369),.027,"a08b71",6)
        beam((.961+s*.153,.284,.319),(.961+s*.166,.508,.731),.056,timber)
        rod((.965+s*.074,.524,.029),(.965+s*.074,.756,.759),.019,iron)
    with finish("Timber"):
        for u,w,h in ((-1.235,.133,.16),(-1.16,.093,.198),(-1.016,.138,.079),(-.846,.111,.177)):
            face([(u,h,.937),(u+w,h+.022,.938),(u+.031,h+.025,.939)],"49362e")
            face([(u,h+.025,.939),(u+w,h+.023,.938),(u+.04,h+.031,.939)],"c5986c")
    for i in range(6):
        x = -1.396+i*.022
        rod((x,.094,.177),(x+.008,.783+.038*i,.031),.018,timber,5)
    fronts.siege_bench()


def hill_fort():
    from site_architecture import lancet
    service_court()
    box(0,.01,-.489,1.128,1.665,.65,"776c61")
    for y in (.16,.858,1.351,1.624):
        box(0,y,-.489,1.25,.1,.753,"a69986")
    for x in (-.272,0,.272):
        lancet(x,1.004,-.163,.095,.297,"9e744f")
        box(x,.963,-.113,.169,.054,.116,pick(m.granite))
    for j in range(7):
        x = .169*(j-3)
        beam((x,1.424,-.193),(x,1.686,-.081),.083,pick(m.granite),1.237)
    for s in (-1,1):
        for i in range(10):
            box(s*.506,.164*i,-.192,.174,.165,.234,pick(m.granite),.037)
        for i in range(5):
            box((i-2)*.262,1.701,-.489+s*.299,.159,.218,.168,pick(m.granite),.031)
        box(s*.528,1.701,-.489,.156,.213,.163,pick(m.granite),.028)
        box(s*.813,.053,-.373,.551,1.061,.722,"6f665e")
        wall(s*.718,-.733,1.041,3,along_z=True,base=.814)
        wall(s*1.026,-.713,1.026,3,along_z=True,base=.807)
        for i in range(4):
            stone(s*(1.125+rand(-.073,.093)),0,-.61+.201*i,
                  .214,rand(.621,.958),pick(m.granite))
        # Tapered drum on an exposed granite spur with corbels and splayed embrasures.
        x,z = .963*s,.329
        for i in range(13):
            a = i*tau/13
            stone(x+.269*cos(a),0,z+.332*sin(a),.141,rand(.318,.621),pick(m.granite))
        strip((x,.051,z),(x,.589,z),"5a5a51" if s<0 else "676155",
              [(0,.421),(1,.328)],16)
        strip((x,.589,z),(x,1.231,z),"76726b" if s<0 else "85786a",
              [(0,.328),(.768,.329),(1,.41)],16)
        for y,r in ((.443,.363),(.985,.349),(1.189,.424)):
            rod((x,y,z),(x,y+.077,z),r,pick(m.granite),16)
        rod((x,1.263,z),(x,1.277,z),.327,m.char,16)
        # Inset plank walk with a trapdoor to the drum interior.
        for j in range(-3,4):
            length=2*(.288**2-(.079*abs(j))**2)**.5
            box(x+.079*j,1.274,z,.074,.028,length,post if j%3 else timber)
        box(x,1.302,z,.268,.017,.24,bark)
        for j in range(4):
            box(x+(j-1.5)*.058,1.318,z,.054,.024,.219,wood)
        for t in (-1,1):
            box(x,1.34,z+.073*t,.268,.022,.031,iron)
        def point(a,y,r):
            return x+r*sin(a),y,z+r*cos(a)
        for i in range(16):
            a = tau*i/16
            beam(point(a,1.015,.324),point(a,1.221,.393),.086,pick(m.granite))
            beam(point(a-.19,1.301,.341),point(a+.19,1.301,.341),.087,pick(m.granite),1.57)
            if i%2 == 0:
                if s < 0 and i in (0,2):
                    # The break crosses a mortar joint, leaving a stub and
                    # splintered fragments of the facing on the plank walk.
                    for j in range(4):
                        b = a-.17+.112*j
                        h = (.12,.089,.056,.027)[j] if i==0 else .024+.013*j
                        strip(point(b,1.317,.341),point(b+.034,1.317+h,.35),
                              pick(("605b55","837b6d","978a74")),[(0,.047),(.68,.042),(1,.018)],
                              5,rough=.16,aspect=1.46)
                        u,y,v = point(b,1.292,.252+.029*sin(j*4))
                        stone(u,y,v,.047,.063,pick(m.granite),n=5)
                else:
                    beam(point(a-.247,1.409,.34),point(a+.247,1.409,.34),.159,"746f65",1.085)
                    beam(point(a-.239,1.495,.34),point(a+.239,1.495,.34),.043,pick(m.granite),4.3)
                u,y,v = point(a,.594,.329)
                lancet(u,y,v,.078,.297,"302d26",a)
                beam(point(a-.227,.59,.341),point(a+.227,.59,.341),.037,pick(m.granite),1.4)
    # Faded, forked pennant, standing above the centre of the bailey.
    rod((-.367,1.687,-.487),(-.367,2.273,-.487),.023,iron)
    with finish("Timber"):
        def cloth(t,j):
            return -.367+.637*t-.093*(j==1)*t**4,2.233-.115*j-.082*t+.033*sin(t*7),-.487+.082*sin(t*9)
        for i in range(10):
            for j in range(2):
                t,v = i/10,(i+1)/10
                p = [cloth(t,j),cloth(t,j+1),cloth(v,j+1),cloth(v,j)]
                face(p,"793c35")
                face(p[::-1],"6a322d")
    fronts.barbican()
    # A shallow hoarding bridged across the projecting corbels. The open
    # sight slit and high sill leave the raised grille clear from the road.
    for i in range(4):
        x = (i-1.5)*.255
        beam((x,.846,.742),(x,1.076,.895),.073,post)
        box(x,1.045,.785,.076,.085,.276,timber)
        box(x,1.116,.866,.059,.307,.064,post)
        box(x,1.337,.871,.066,.042,.083,iron)
        rod((x,1.078,.917),(x,1.078,.936),.021,iron,6)
    for j in range(2):
        box(0,1.119+j*.071,.901,.924,.066,.036,timber if j else wood)
    box(0,1.357,.884,.935,.052,.054,bark)
    with finish("Timber"):
        for i in range(11):
            x = (i-5)*.087
            beam((x,1.513,.533),(x,1.407,.921+rand(-.02,.011)),.036,
                 pick(("614832","534237","7f6247","644b38")),2.36)
    for x in (-.386,.386):
        beam((x,1.524,.563),(x,1.432,.897),.022,iron,1.93)
        for y,z in ((1.514,.614),(1.444,.867)):
            rod((x,y,z),(x,y+.026,z),.02,"988369",5)


def stables():
    service_court(False)
    hall(0,-.492,1.691,.655,.866,.518,("84503b","814833","965741","744431"),"9f8566",2)
    door(.477,-.165,.228,.312)
    # An old farrier's sign straddles the tiled pitch. A darker backing
    # separates the nail heads and the rubbed brass from the burned clay.
    def roof_sign(u,v,h=0):
        return -.411+u,1.194+.49*v+h,-.272-.374*v
    for s in (-1,1):
        beam(roof_sign(-.238,.243*s,-.053),roof_sign(.238,.243*s,-.053),.101,timber)
    for j in range(5):
        u=(j-2)*.103
        beam(roof_sign(u,-.346),roof_sign(u,.346),.099,post if j%2 else bark,.56)
    for s in (-1,1):
        beam(roof_sign(-.262,s*.296,.033),roof_sign(.262,s*.296,.033),.044,iron)
        for d in (-1,1):
            rod(roof_sign(.214*d,s*.296,.042),roof_sign(.214*d,s*.296,.083),.021,iron,6)
    def shoe(t):
        return roof_sign(.166*cos(t),.039+.207*sin(t),.082)
    for i in range(9,22):
        beam(shoe(i*tau/20),shoe((i+1)*tau/20),.056,brass)
    for i in (9,22):
        rod(shoe(i*tau/20),tuple(v+w for v,w in zip(shoe(i*tau/20),(0,.049,.037))),.037,brass)
    box(-.455,.156,-.099,.619,.686,.081,"29241e")
    for i in range(7):
        box(-.455+(i-3)*.081,.132,-.04,.079,.26,.047,pick((post,bark,wood)))
    box(-.455,.358,-.037,.677,.059,.093,timber)
    for s in (-1,1):
        x = -.456+.328*s
        box(x,.042,-.056,.067,.789,.112,bark)
        beam((x,.624,-.056),(x-s*.187,.834,-.056),.062,wood)
    # Bay horse leaning out of the half-door. The poll, jaw, muzzle and bridle read in profile.
    with finish("Timber"):
        strip((-.521,.396,-.053),(-.462,.708,.128),"76432e",
              [(0,.146),(.441,.131),(.847,.102),(1,.077)],11,aspect=1.231)
        strip((-.464,.708,.127),(-.351,.503,.375),"834b34",
              [(0,.048),(.229,.106),(.459,.089),(.739,.056),(1,.068)],12,aspect=1.09)
        strip((-.364,.522,.356),(-.343,.478,.402),"43352d",[(0,.066),(.63,.071),(1,.049)],11)
        for s in (-1,1):
            x = -.46+s*.056
            strip((x,.724,.139),(x+s*.031,.844,.129),"503728",[(0,.025),(.41,.028),(1,.003)],7)
            rod((x,.677,.226),(x+.063,.52,.362),.011,bark,5)
            stone(-.408+s*.078,.662,.216,.018,.033,coal,n=6)
        for i in range(9):
            x = -.562+.011*i
            strip((x,.731-i*.023,.069-i*.018),(x-.027,.613-i*.021,.108-i*.018),
                  "302620",[(0,.034),(.49,.033),(1,.014)],5)
    # A pale blaze separates the bay's forehead from the shaded stall.
    with finish("Timber"):
        for s in (-1,1):
            a=(-.452,.776,.206)
            b=(-.39,.653,.318)
            c=(-.351,.542,.394)
            face([a,(-.454+.042*s,.762,.203),(-.39+.024*s,.641,.317),b][::s],"d3b288")
            face([b,(-.39+.024*s,.641,.317),(-.351+.014*s,.534,.386),c][::s],"b79e7d")
    strip((-.384,.559,.314),(-.376,.543,.338),brass,[(0,.07),(1,.07)],9)
    # Hand-split rails, through bracing, stone trough and a bound sheaf.
    for s in (-1,1):
        x = -.471+.362*s
        for z in (.082,.437,.802):
            strip((x,0,z),(x,rand(.391,.457),z),post,[(0,.059),(.89,.059),(1,.035)],6)
        for y in (.129,.298):
            box(x,y,.437,.056,.055,.793,wood)
            if s == -1:
                box(-.471,y,.802,.776,.054,.05,timber)
        beam((x,.142,.082),(x,.341,.796),.042,timber)
    for i in range(3):
        box(-.478,.036+.061*i,.588,.524,.062,.223,pick(m.granite),.027)
    box(-.478,.226,.588,.457,.011,.164,"455252")
    with finish("Earth"):
        for i in range(22):
            x,z = -.69+rand(-.079,.079),.273+rand(-.073,.067)
            strip((x,.046,z),(x+rand(-.062,.062),rand(.29,.393),z),pick(("c9a154","b98543","d1b468")),
                  [(0,.035),(.61,.022),(1,.032)],5)
    rod((-.69,.193,.273),(-.69,.219,.273),.113,bark,11)
    fronts.farrier()


def den():
    service_court(False)
    hall(.237, -.49, 1.215, .637, .698, .319, ("423d41","514c4c","51464b","454242"), bark, bays=2)
    door(.505, -.112, .184, .279)
    # Shuttered watch post over a subsiding boarded cellar.
    x = -.49
    box(x, 0, -.362, .611, 1.08, .703, "635a56")
    for z in (-.671, -.052):
        for s in (-1, 1):
            box(x+s*.287, 0, z, .094, 1.349, .087, bark)
            beam((x+s*.284, .067, z), (x-s*.284, .772, z), .063, wood)
    for y in (.731, .82, .91, 1.212):
        box(x, y, -.356, .725, .084, .765, pick((bark, wood, post)))
    box(x, .981, -.363, .539, .243, .648, coal)
    with finish("Glow"):
        box(x, 1.052, -.038, .184, .045, .023, amber)
    roof(x,-.358,.853,.874,1.276,.439,("403d41","504f52","454347","5a5650"))
    for s in (-1,1):
        a = x+s*.296
        face([(a,1.239,-.356+s*.354),(a,1.697,-.356),(a,1.239,-.356-s*.354)],post)
        for j in range(3):
            box(x+s*.202,.997+.071*j,-.028,.208,.058,.052,pick((post,bark,wood)))
            box(a,.997+.071*j,-.337,.054,.053,.648,pick((post,bark,wood)))
        beam((a,.541,-.141),(a,.927,.189),.055,timber)
        beam((a,.341,-.075),(a,1.197,-.074),.06,wood)
    for i in range(9):
        box(x+.086*(i-4),.922,.055,.081,.039,.334,pick((timber,bark,post)))
    ashlar_stack(.142,-.669,1.399,.142)
    wall(-.834,-.066,.684,6)
    for j in range(5):
        box(.788,.136*j,-.172,.11,.14,.133,pick(m.granite),.027)
    # A hatch recessed in stone, topped by an iron-bound sliding cover.
    for side in (-1, 1):
        wall(x+side*.321, .152, .687, 2, along_z=True)
    box(x, .054, .479, .529, .054, .64, coal)
    for i in range(5):
        box(x-.071, .108, .234+.127*i, .449, .077, .123, pick((post, timber, wood)))
    for s in (-1, 1):
        box(x-.071+s*.143, .179, .482, .047, .029, .628, iron)
    barrel(-.251, .195, .118, .173)
    for i in range(5):
        for s in (-1,1):
            rod((x-.071+s*.143,.194,.234+.127*i),(x-.071+s*.143,.224,.234+.127*i),.018,brass,5)
    for i in range(7):
        def ring(j):
            return x-.013+.058*cos(j*tau/7),.214,.623+.058*sin(j*tau/7)
        rod(ring(i),ring(i+1),.012,iron,5)
    for i in range(4):
        beam((-.842,.249,.528+.084*i),(-.681,.478,-.011+.084*i),.062,post)
    wheel(-.754,.342,.111,.223,12,1,6)
    fronts.smuggler()


def cave_chart(x,y,z):
    """Branching drifts inlaid in a dark survey globe. Rivets mark shafts."""
    def point(a,b,r):
        return x+r*cos(a)*cos(b),y+r*sin(b),z+r*sin(a)*cos(b)

    for path in (
        ((-.31,.21),(.31,.43),(.72,.37),(.98,.68),(1.72,.59),(2.07,.89),(2.54,.56),(3.48,.61)),
        ((.72,.37),(.64,.02),(1.09,-.22),(1.43,-.14),(1.91,-.41),(2.45,-.29)),
        ((1.72,.59),(1.52,.23),(1.72,.09),(1.43,-.14)),
        ((2.54,.56),(2.23,.12),(2.45,-.29),(3.22,-.16)),
        ((.98,.68),(.62,1.08),(1.69,1.33),(2.68,1.18),(2.07,.89)),
    ):
        for (a,b),(u,v) in zip(path,path[1:]):
            count = 1+int(max(abs(a-u),abs(b-v))/.18)
            for i in range(count):
                def step(t):
                    return point(a+(u-a)*t,b+(v-b)*t,.282)
                beam(step(i/count),step((i+1)/count),.017,"918568")
    for a,b in ((.72,.37),(1.43,-.14),(1.72,.59),(2.54,.56),(.62,1.08)):
        rod(point(a,b,.274),point(a,b,.301),.024,"d4be86",6)


def sounding_lead():
    """A graduated line and tapered lead on the shaft winch."""
    with finish("Alloy"):
        for x in (.322,.599):
            rod((x-.017,.955,.424),(x+.017,.955,.424),.156,"507466",16)
            for i in range(12):
                a = tau*i/12
                def mark(r):
                    return x,.955+r*cos(a),.424+r*sin(a)
                beam(mark(.131 if i%3 else .101),mark(.159),.017,"d7bf86",2.3)
        rod((.466,.406,.533),(.466,.499,.533),.024,"766445",6)
        strip((.466,.271,.533),(.466,.459,.533),"878480",
              [(0,.019),(.27,.073),(.46,.065),(.91,.03),(1,.032)],8)
        rod((.466,.331,.533),(.466,.36,.533),.073,"c2b297",8)
        for j in range(3):
            y=.574+.124*j
            rod((.466,y,.533),(.466,y+.031,.533),.024,"502e24" if j%2 else "ecd6aa",6)
        beam((.861,.955,.424),(.861,1.071,.309),.034,"7c6a4e")
    rod((.848,1.071,.309),(.903,1.071,.309),.032,wood,6)


def cartographer(deep):
    """Two chart rooms. A copper globe turns in the surveying gallery above the scriptorium."""
    from site_architecture import lancet

    study_yard(-.492)
    slate = ("3e424b", "505565", "59545f") if deep else ("844331", "784235", "99523a", "955740")
    ashlar = ("696473", "7c7476", "797277") if deep else ("a99d88", "968472", "b3a28b")
    hall(.269, -.485, 1.105, .618, .855, .432, slate, ashlar[2], bays=2)
    door(.477, -.17, .216, .374)
    for i in range(6):
        box(.816, .138*i, -.166, .114 if i%2 else .155, .134, .137, pick(ashlar), .025)
    # A descending stair mine gets a stone air shaft. The open-country office
    # has a brick stack and weathervane instead.
    for i in range(7):
        box(.623, .91+.087*i, -.624, .203, .085, .231, pick(ashlar if deep else m.brick), .028)
    for y in (1.356, 1.506):
        box(.623, y, -.624, .248, .05, .274, ashlar[0])
    box(.623, 1.554, -.624, .161, .009, .18, coal)
    if deep:
        for i in range(4):
            box(.542+.053*i, 1.553, -.624, .022, .025, .226, iron)
    else:
        rod((.579,1.52,-.539), (.579,1.908,-.539), .013, iron)
        rod((.392,1.782,-.539), (.783,1.782,-.539), .014, brass)
        strip((.706,1.782,-.539), (.821,1.782,-.539), brass, [(0,.056),(1,.008)], 4)
        beam((.412,1.72,-.539), (.471,1.782,-.539), .033, brass)
        beam((.412,1.844,-.539), (.471,1.782,-.539), .033, brass)
    x, z = -.451, -.406
    for i in range(8):
        r = .382 if i < 2 else .338
        strip((x,.128*i,z), (x,.128*(i+1),z), pick(ashlar), [(0,r),(.906,r),(1,r-.016)], 12)
    for i in range(10):
        a = i*tau/10
        u, v = cos(a), sin(a)
        beam((x+.294*u,.781,z+.294*v), (x+.423*u,1.018,z+.423*v), .063, post)
        box(x+.394*u,1.065,z+.394*v,.043,.206,.043,iron)
        b = a+tau/10
        rod((x+.394*u,1.253,z+.394*v), (x+.394*cos(b),1.253,z+.394*sin(b)), .021, iron if deep else brass, 6)
    for y,r,h,c in ((.124,.392,.091,ashlar[0]), (.922,.378,.053,wood), (1.011,.454,.069,oak)):
        rod((x,y,z), (x,y+h,z),r,c,12)
    for a in (-.91, 0, .91):
        lancet(x+.338*sin(a),.363,z+.338*cos(a),.171,.412,"c5ac87" if deep else amber,a)
    # An inclined ecliptic, meridian, gilded pivots and hammered relief coastlines.
    cy = 1.526
    with finish("Alloy"):
        strip((x,1.067,z), (x,1.273,z), "887148", [(0,.194),(.24,.191),(.49,.089),(1,.117)], 14)
        strip((x,cy-.281,z), (x,cy+.281,z), "354a50" if deep else "445f57",
              [(.5-.5*cos(i*tau/28), .281*max(.051,sin(i*tau/28))) for i in range(15)], 24)
        if deep:
            cave_chart(x,cy,z)
        continents = ((.72,.456,.672,.533), (1.93,.309,.489,.384),
                      (2.182,-.287,.269,.559), (3.01,.209,.409,.533), (5.117,-.38,.918,.411))
        for t, b, w, h in (() if deep else continents):
            def chart(a, f):
                u, v = t+w*f*cos(a), b+h*f*sin(a)
                return x+.291*cos(u)*cos(v), cy+.291*sin(v), z+.291*sin(u)*cos(v)
            coast = [rand(.76,1.19) for _ in range(15)]
            for i in range(15):
                a, c = i*tau/15, (i+1)*tau/15
                face([chart(a,0),chart(c,.33),chart(a,.33)],"bc9760")
                face([chart(a,.33),chart(c,.33),chart(c,.67),chart(a,.67)],"b58f5a")
                face([chart(a,.67),chart(c,.67),chart(c,coast[(i+1)%15]),chart(a,coast[i])],"aa8456")
        for i in range(28):
            def ring(a, vertical):
                if vertical:
                    return x+.377*cos(a),cy+.367*sin(a),z+.087*sin(a)
                return x+.389*cos(a),cy+.105*cos(a),z+.379*sin(a)
            for vertical in (True, False):
                patina = "b78c52" if i%7 < 4 else "62786b"
                if deep:
                    patina = "856e50" if i%7 < 2 else "48685d"
                    if not vertical and 6 <= i <= 11:
                        patina = "a1bba8"
                rod(ring(i*tau/28,vertical), ring((i+1)*tau/28,vertical), .018, patina, 5)
        rod((x,cy-.39,z-.094), (x,cy+.444,z+.105),.024,"947344",8)
        rod((x,cy+.403,z+.096), (x,cy+.439,z+.105),.051,"c79550",8)

    # The meridian rests in a verdigris-coated yoke instead of hovering
    # over the little balcony. Pins secure the two ends of the axle.
    with finish("Alloy"):
        for s in (-1,1):
            foot = (x+s*.219,1.103,z)
            pin = (x+s*.373,cy,z)
            strip(foot,pin,"4a7368",[(0,.079),(.18,.059),(.77,.029),(1,.054)],7)
            rod((x+s*.299,cy,z),(x+s*.416,cy,z),.044,"8d7954",10)
            rod((x+s*.406,cy,z),(x+s*.434,cy,z),.058,"b79b5e",7)
            beam((x+s*.203,1.109,z+.169),(x+s*.334,1.436,z),.042,"5b786a")
        for i in range(10):
            a,b = i*tau/10,(i+1)*tau/10
            beam((x+.38*cos(a),1.241,z+.38*sin(a)),
                 (x+.38*cos(b),1.241,z+.38*sin(b)),.052,"567467")
    # Working chart desk. A brass rose, dividers and rolled parchment identify the trade.
    table(-.492,.434,.741,.532,.332)
    for s in (-1,1):
        beam((-.492+s*.292,.087,.199),(-.492-s*.292,.318,.199),.046,post)
        box(-.492+s*.311,.113,.431,.039,.045,.477,post)
        rod((-.492+s*.279,.421,.181), (-.492+s*.279,.421,.687),.051,"ccaf84")
        rod((-.492+s*.279,.421,.133), (-.492+s*.279,.421,.741),.022,wood)
    # Break the chart over the front edge with a rolled corner and
    # a shallow crease between the ivory rollers.
    def paper(u,v,lift=0):
        edge=max(v-.68,0)
        return (-.492+u, .381+.017*cos(11*u)**2+.013*sin(23*v+u*5)
                +.015*(u/.266)**4-.76*edge+lift, min(v,.683)+edge*.278)
    for i in range(8):
        x0=-.266+.0665*i
        breaks=[.193,.271,.357,.431,.508,.591,.68,.728,.824+.017*sin(4*i)]
        for t,h in zip(breaks,breaks[1:]):
            face([paper(x0,t),paper(x0,h),paper(x0+.0665,h),paper(x0+.0665,t)],
                 "c4a472" if h<=.68 else "a47f54", .81+(.16 if i in (1,2,5,6) else 0))
    for j in range(8):
        a = tau*j/8
        u,v,r = cos(a),sin(a), .095 if j%2 else .158
        face([paper(0,.43,.021),paper(.036*v,.43-.036*u,.021),
              paper(r*u,.43+r*v,.021)][::-1],bark)
    for s in (-1,1):
        rod((-.331,.422,.254),(-.338+.057*s,.418,.427),.011,brass,5)
        for k in range(7):
            u=.183*s+.021*sin(2*k)
            v=.386+k*.039
            beam(paper(u,v,.009),paper(.183*s+.021*sin(2*k+2),v+.039,.009),
                 .012,"564739" if deep else "45656a")
    if deep:
        for j in range(6):
            a = -.769+.11*j
            with finish("Alloy"):
                strip((a,.041,.778),(a+rand(-.061,.054),rand(.18,.346),.831),
                      pick(("796786","70556a","5c5566")),[(0,.073),(.754,.056),(1,.004)],6)
    else:
        barrel(-.767,.117,.127,.04)
    fronts.survey(deep)
    if deep:
        sounding_lead()


def study_yard(*centres):
    """Fractured foundation flags, drifts of dirt and moss between the setts."""
    for x in centres:
        for j in range(5):
            for i in (-1,1):
                box(x+i*.196,.002,.088+.171*j,.383,rand(.043,.074),.168,pick(m.granite),.037)
        for i in range(11):
            a = tau*i/11
            u, v = x+.347*cos(a), .416+.382*sin(a)
            with finish("Earth"):
                stone(u,.01,v,rand(.059,.117),rand(.073,.151),pick(("64603d","60543d","52512f")), n=6)
        for i in range(6):
            stone(x+rand(-.31,.31),.027,rand(.016,.786),rand(.046,.09),rand(.041,.107),pick(m.granite),n=5)


def study_window(x,y,z,c):
    """Stone mullion separating paired lancets below an iron-bound oculus."""
    from site_architecture import lancet
    for s in (-1,1):
        lancet(x+s*.071,y,z,.126,.343,c)
        box(x+s*.147,y-.027,z,.037,.353,.068,"918775")
        beam((x+s*.147,y+.304,z), (x,y+.477,z),.039,"b6a387")
    box(x,y-.018,z,.025,.345,.051,"aa9474")
    box(x,y-.055,z,.362,.049,.105,"968674")
    rod((x,y+.368,z),(x,y+.368,z+.035),.05,iron,10)
    with finish("Glow"):
        rod((x,y+.368,z+.031),(x,y+.368,z+.042),.034,c,10)


def university():
    study_yard(-.963,.963)
    tiles = ("324356","475261","536479","445467")
    ashlar = ("80796c","9a8b76","aba18a","9d9281")
    hall(0,-.498,2.489,.618,1.137,.416,tiles,"a59781",bays=5)
    door(0,.542,.26,.467,pave=False)
    for s in (-1,1):
        # Buttressed quadrangle with a pair of vaulted arcades and reading desks.
        x = .97*s
        for i in range(7):
            box(s*1.231,.154*i,-.192,.191 if i%2 else .142,.149,.155,pick(ashlar),.024)
        for t in (-1,1):
            u = x+t*.28
            for z in (.057,.579):
                strip((u,.053,z),(u,.789,z),pick(ashlar),
                      [(0,.117),(.21,.096),(.259,.07),(.81,.057),(.936,.108),(1,.117)],8)
            for j in range(8):
                def pt(a):
                    return u,.534+.248*sin(a),.318+.26*cos(a)
                beam(pt(j*tau/16),pt((j+1)*tau/16),.078,pick(ashlar))
        arch(x,.521,.586,.278,11,ashlar,.091)
        box(x,.769,.245,.751,.094,.864,ashlar[2])
        # Slates on the sheltered north walk have a wetter, darker tone.
        # Stagger the ridge and project the return fascia beyond the arcade.
        ridge=.252+.039*s
        wing = ("36485b","515f6b","5b6d79","3e5466") if s==1 else ("2e3d3f","445350","465658")
        roof(x,ridge,.807,.916,.866,.281,wing)
        # Copper seam caps retain a few bare edges at the ridge. Rain
        # carries their verdigris down the sheltered return of each roof.
        with finish("Alloy"):
            for dx in (-.242,.046,.276):
                u = x+dx
                beam((u,1.173,ridge),(u,.897,ridge+.459),.023,
                     "426454" if s<0 else "60796d",1.56)
            if s<0:
                # The lead valley along the inner gable has been patched
                # with overlapping sheets wrapped around a raised roll.
                for j in range(3):
                    u = -.615+.006*j
                    def edge(t):
                        return u,1.174-.275*t,ridge+.459*t
                    beam(edge(j/3),edge((j+1)/3+.022),.098,
                         ("677774","939892","566865")[j],.38)
                beam((-.553,1.179,ridge),(-.553,.89,ridge+.468),.025,"858884")
        box(x,.782,ridge+.429,.821,.081,.069,"393633")
        for i in range(3):
            box(x+.266*(i-1),.839,ridge+.464,.261,.044,.036,ashlar[i])
        for j in range(6):
            box(x-.307+j*.123,.814,.696,.067,.067,.079,pick(ashlar))
        box(x,.074,.562,.286,.22,.266,ashlar[1],.033)
        box(x,.294,.562,.381,.052,.324,oak)
        for t in (-1,1):
            beam((x,.367,.562),(x+.172*t,.416,.562),.069,bark,3.8)
            beam((x,.388,.562),(x+.163*t,.436,.562),.047,"cbb991",5.2)
        box(.386*s,.058,-.133,.128,1.318,.196,pick(ashlar))
        box(.386*s,1.274,-.133,.168,.103,.219,ashlar[2])
        strip((.386*s,1.37,-.133),(.386*s,1.682,-.133),ashlar[1],[(0,.089),(1,.012)],6)
    # Oxidised lead sheets run between brass ribs above a glazed lantern drum.
    box(0,.761,-.211,.704,.602,.192,ashlar[0])
    study_window(0,.829,-.108,"ffd596")
    z = -.495
    with finish("Alloy"):
        profile = [(1.31,.418),(1.546,.433),(1.697,.384),(1.852,.274),(1.955,.118)]
        strip((0,0,z),(0,1,z),"355657",profile,20)
        # Lead flashing beneath the brass fillet and a weathered green
        # lower band over the joint between roof and lantern.
        rod((0,1.437,z),(0,1.488,z),.439,"343d40",10)
        strip((0,1.486,z),(0,1.534,z),"55786d",[(0,.44),(1,.451)],20)
        for j in range(10):
            a = tau*j/10
            for i,((y,r),(h,w)) in enumerate(zip(profile,profile[1:])):
                tint = "b99c6b" if i>=2 else "688376" if (j+i)%3 else "918360"
                rod((r*cos(a),y,z+r*sin(a)),(w*cos(a),h,z+w*sin(a)),.017,tint,4)
        for y,r in ((1.342,.446),(1.528,.446),(1.914,.196),(2.122,.158)):
            rod((0,y,z),(0,y+.045,z),r,"938261",12)
        strip((0,2.15,z),(0,2.471,z),"586765",[(0,.179),(.374,.086),(.573,.044),(1,.009)],10)
    for i in range(8):
        a = i*tau/8
        rod((.122*cos(a),1.941,z+.122*sin(a)),(.122*cos(a),2.139,z+.122*sin(a)),.022,ashlar[2],5)
    with finish("Glow"):
        rod((0,1.943,z),(0,2.125,z),.108,"e4b575",10)
    fronts.reading_porch()


def war_academy():
    study_yard(-.966,.966)
    tiles = ("724c42","744438","604238","805540")
    stonework = ("7e7770","958974","ae9d86","92877b")
    hall(0,-.485,1.876,.614,1.031,.446,tiles,"948576")
    # Stepped entry porch, distinct from the archery butt on the left.
    box(.038,0,-.063,.74,.746,.26,"5f5242")
    door(.038,.076,.259,.44,pave=False)
    for i in range(4):
        box(.133,.123-.03*i,.22+.169*i,.438+.046*i,.033,.162,pick(m.granite),.026)
    for s in (-1,1):
        for j in range(5):
            box(.038+s*.36,j*.154,.067,.135,.153,.186,pick(stonework),.018)
        # A level lintel carries the mono-pitch porch below the crossed blades.
        beam((.038,.706,.176),(.038+s*.405,.706,.176),.076,post)
        beam((.038+s*.33,.514,.176),(.038+s*.145,.696,.176),.047,timber)
    roof(.038,.069,.955,.314,.762,.068,("6b4c42","804535","693628"),lean=True)
    box(0,.762,-.226,.876,.648,.231,"655751")
    box(0,1.39,-.244,.986,.097,.297,stonework[2])
    for i in range(5):
        box((i-2)*.201,1.484,-.228,.113,.132,.179,pick(stonework),.028)
    for s in (-1,1):
        x,z = 1.021*s,-.413+.051*s
        for i in range(10):
            r = .349 if i < 2 else .315
            strip((x,i*.133,z),(x,(i+1)*.133,z),pick(stonework),[(0,r),(.906,r),(1,r-.013)],12)
        for y,r in ((.202,.368),(.751,.336),(1.267,.359),(1.407,.376)):
            rod((x,y,z),(x,y+.071,z),r,stonework[0],12)
        for i in range(12):
            a = tau*i/12
            box(x+.302*cos(a),1.191,z+.302*sin(a),.089,.234,.089,pick(stonework))
        study_window(x,.757,z+.312,"eeb473")
        spire(x,z,.405,1.466,.813,tiles)
        for i in range(8):
            box(s*.496,.147*i,-.153,.161,.141,.184,pick(stonework),.023)
        # A shaded drill arcade beside each stair rail.
        for i in range(3):
            x=s*(.516+i*.256)
            box(x,.126,.112,.084,.646,.108,post)
            if i:
                beam((x,.543,.116),(x-.117*s,.758,.116),.041,timber)
                beam((x-.256*s,.543,.116),(x-.117*s,.758,.116),.041,timber)
        for i in range(8):
            x=s*(.456+.081*i)
            beam((x,.812,-.115),(x,.736,.249),.085,pick(crow),.42)
        for j in range(6):
            def fold(k, drop):
                return s*(.526+.038*k),1.227-drop*(.648-.044*abs(k-3)),-.062+.022*cos(2.61*k)
            panel = [fold(j,0),fold(j,1),fold(j+1,1),fold(j+1,0)]
            face(panel[::s],"873830" if j not in (0,5) else "b48654")
        rod((s*.468,1.239,-.061),(s*.818,1.239,-.061),.021,iron)
    with finish("Alloy"):
        for r,z,c in ((.242,-.086,"8e754e"),(.214,-.067,"673029")):
            face([(u*r,1.122+v*r,z) for u,v in ((-1,.88),(-.817,-.419),(0,-1.082),(.817,-.419),(1,.88))],c)
        rod((0,1.135,-.073),(0,1.135,-.011),.062,iron,8)
        for j in range(3):
            beam((-.113+.104*j,1.267,-.055),(-.174+.089*j,1.171-.061*j,-.05),.012,oak)
    # Straw archery butt on a braced oak stand and a separate drill rack.
    for s in (-1,1):
        beam((-.976+s*.25,.042,.696),(-.976-s*.084,.773,.311),.069,timber)
        beam((-.976+s*.184,.042,.141),(-.976+s*.157,.493,.438),.064,oak)
        box(.967+s*.262,.04,.371,.086,.766,.089,post)
        box(.967+s*.262,.069,.364,.099,.098,.512,oak)
        beam((.967+s*.262,.083,.569),(.967+s*.262,.417,.381),.049,wood)
    for y in (.16,.681):
        box(.967,y,.405,.627,.073,.064,oak)
    for i in range(4):
        x = .764+.136*i
        y = rand(.952,1.209)
        rod((x,.047,.587+.041*(i%2)),(x,y,.294),.019,wood,6)
        strip((x,y-.051,.307),(x,y+.183,.241),iron,[(0,.024),(.398,.052),(1,.004)],5)
    for i,c in enumerate(("75533a","bb9559","78382e","c7a670","822e24")):
        y, z = .588+.011*i,.449+.026*i
        rod((-.976,y-.032,z-.081),(-.976,y,z),(.331,.311,.214,.143,.073)[i],c,20)
    # Straw peeks through a worn crescent on the sunward face.
    for j in range(8):
        t=.19+j*.24
        u,v=.249*cos(t),.249*sin(t)
        beam((-.976+u,.604+v,.48-.39*v),(-.976+u*.88,.606+v*.88,.477-.346*v),
             .017,timber)
    for i in range(3):
        x = -1.057+.089*i
        rod((x,.59+.041*i,.527),(x+.034,.397,.846),.009,oak,5)
        rod((x+.028,.433,.783),(x+.034,.397,.846),.024,bone,4)
    fronts.training_post()


def iron_pot(x, y, z, r):
    strip((x, y, z), (x, y+1.39*r, z), iron,
          [(0, .62*r), (.46, r), (.73, .98*r), (.927, .83*r), (1, .928*r)], 12)
    rod((x, y+1.39*r, z), (x, y+1.425*r, z), .829*r, coal, 12)
    for s in (-1, 1):
        strip((x+s*.91*r, y+.74*r, z), (x+s*1.173*r, y+1.173*r, z), iron,
              [(0, .084*r), (1, .107*r)], 6)
        rod((x+s*.74*r, y+1.16*r, z), (x+s*1.184*r, y+1.16*r, z), r*.122, brass, 6)


def clearing(camp=False):
    """Disturbed soil and vegetation around the hut and working yard."""
    with finish("Earth"):
        for x, z in ((-.465, .433), (-.465, -.442), (.456, -.442)):
            strip((x, 0, z), (x, .056, z), pick(("625341", "685742", "584d3f")),
                  [(0, .467), (1, .434)], 12, rough=.046)
            for i in range(13):
                a = i*tau/13
                u, v = x+.39*cos(a), z+.39*sin(a)
                m.rubble(u, .007, v, rand(.044, .108), rand(.053, .091),
                         pick(m.moss if i%3 else m.granite))
                if u > -.104 and v > -.127:
                    continue
                for j in range(6):
                    d = a+rand(-1.41, 1.41)
                    h = rand(.079, .163 if camp else .228)
                    tip = (u+.104*cos(d), h, v+.092*sin(d))
                    mid = (u+.062*cos(d), .72*h, v+.059*sin(d))
                    face([(u-.024, .026, v), mid, tip, (u+.024, .026, v)][::-1], pick(m.moss))


def turret_shakes(x, z, seer):
    """Offset courses conform to the crooked rafters. The witch's roof runs to a hooked peak."""
    palette = ("45434e", "595664", "474552", "625d68") if seer else (
        "4b5847", "606442", "4f5037", "6c6d54", "59503c")
    bend, height = (.012, .69) if seer else (-.313, .984)
    def roof_point(t, a, lift=0):
        r = .047+.451*(1-t)**1.39
        return (x+bend*t**3+r*cos(a), .932+height*t+lift+.021*sin(3*a)*(1-t), z+r*sin(a))

    for row in range(8):
        start, end = row/8, (row+1)/8
        count = 26-3*row
        for i in range(count):
            angle = tau*(i+.48*(row%2))/count
            bottom = start-rand(.012, .039)
            eave = [roof_point(bottom, angle+tau*k/count, .014) for k in (0, .55, 1)]
            top = [roof_point(end, angle+tau*k/count) for k in (0, .55, 1)]
            tint = pick(palette)
            for j in range(2):
                a, b = eave[j:j+2]
                face([a, top[j], top[j+1], b], tint, .96 if j else 1.06)
                face([a, b, (b[0], b[1]-.031, b[2]), (a[0], a[1]-.031, a[2])], tint, .51)
        strip((x+bend*start**3, .894+height*start, z), (x+bend*end**3, .894+height*end, z),
              bark, [(0, .043+.444*(1-start)**1.39), (1, .043+.444*(1-end)**1.39)], 11)
    strip((x+bend, .868+height, z), (x+bend, 1.04+height, z), iron,
          [(0, .068), (.48, .059), (.55, .082), (1, .012)], 9)


def vessel_lip(x, z, y, radius, seer):
    """Raised rim with a dark return, reflected sky and a sheltered liquid edge."""
    def point(r, h, angle):
        return x+r*radius*cos(angle), y+h*radius, z+r*radius*sin(angle)

    sides = 18 if seer else 16
    for i in range(sides):
        t, u = tau*i/sides, tau*(i+1)/sides
        rim = "657d86" if seer else "6f6561"
        with finish("Alloy"):
            for (r,h),(rr,hh),metal in (
                ((.96,0),(1,.19),"5c584c" if seer else "403d39"),
                ((1,.19),(.95,.28),rim),
                ((.95,.28),(.82,.265),rim),
                ((.82,.265),(.79,.115),"493f36" if seer else "34352d"),
            ):
                if seer and i == 1:
                    # Notch the return for the overflow at the low point.
                    for a,sign in ((t,1),(u,-1)):
                        face([point(.874,.03,a),point(r,h,a),point(rr,hh,a)][::sign],rim)
                    h,hh = min(h,.026),min(hh,.026)
                face([point(r,h,t),point(rr,hh,t),point(rr,hh,u),point(r,h,u)],metal)
        shade = 1-.41*max(0,-sin(t))
        with finish("Weathered"):
            if not (seer and i==1):
                face([point(.8,.115,t),point(.8,.115,u),point(.8,.032,u),point(.8,.032,t)],
                     "303642" if seer else "242617",shade)
            face([point(.8,.04,t),point(.63,.04,t),point(.63,.04,u),point(.8,.04,u)],
                 "214755" if seer else "344726",shade)
        with finish("Glow"):
            for r,rr,c in ((.63,.43,"285869" if seer else "485c2c"),
                           (.43,.21,"366781" if seer else "658438")):
                face([point(r,.04,t),point(rr,.04,t),point(rr,.04,u),point(r,.04,u)],c,shade)
            face([point(.21,.04,t),point(0,.04,t),point(.21,.04,u)],
                 "53889a" if seer else "92a94c",shade)
    if seer:
        # A blue line of reflected light on the rim leads to the narrow
        # spillway. Let the falling water break up in the gravel below.
        with finish("Glow"):
            for i in range(2,sides+1):
                a,b = tau*i/sides,tau*(i+1)/sides
                face([point(.8,.046,a),point(.741,.046,a),point(.741,.046,b),point(.8,.046,b)],
                     "5898ae",.74+.23*sin(a))
        angle = tau*1.5/sides
        def drain(r,h,w=0):
            return x+r*cos(angle)-w*sin(angle),y+h,z+r*sin(angle)+w*cos(angle)
        for side in (-1,1):
            beam(drain(.292,.016,.047*side),drain(.425,-.011,.047*side),.038,"716954")
        beam(drain(.296,-.006),drain(.425,-.033),.107,"4f514b",.26)
        with finish("Glow"):
            stream = ((.279,.015,.029),(.413,-.01,.026),(.444,-.049,.021),
                      (.462,-.17,.016),(.475,-.392,.014),(.473,-.495,.022))
            for (r,h,w),(u,v,b) in zip(stream,stream[1:]):
                strip(drain(r,h),drain(u,v),"48788a",[(0,w),(1,b)],6)
                rod(drain(r,h+.006,-.73*w),drain(u,v+.006,-.73*b),.007,"9cbfca",4)
            for k in range(3):
                stone(*drain(.462+.017*k,-.509,.033*(k-1)),.023,.037,"79a7b3",n=5)
        for i in range(5):
            stone(*drain(.42+.022*i,-.535,(-1)**i*.066),.064,.083,"505956",n=6)
    else:
        # Pale flecks cluster around the spoon, a few bubbles breaking free
        # of the darkened surface rather than an even glow across the cauldron.
        with finish("Glow"):
            for u,v,h,r in ((-.09,-.03,.024,.034),(.08,.02,.014,.021),
                            (-.06,.08,.019,.016),(-.067,-.051,.122,.027),
                            (-.095,-.057,.195,.015),(-.139,-.043,.251,.009)):
                stone(x+u,y+h,z+v,r,r*1.7,"a6b765",n=6)
        for s in (-1,1):
            rod((x+.216*s,y+.047,z),(x+.276*s,y+.041,z),.027,iron)
            for i in range(6):
                def loop(a):
                    return x+s*(.263+.067*sin(a)),y+.04-.024*sin(a),z+.066*cos(a)
                rod(loop(tau*i/12),loop(tau*(i+1)/12),.018,iron,5)


def hut(seer):
    from site_gothic import creeper
    clearing()
    x, z = -.404, -.358
    hall(.365, -.492, .925, .618, .68, .253, crow if seer else ("665c47", "756247", "777154"),
         "b89d8c" if seer else timber, 1)
    door(.495, -.175, .196, .294)
    # Repaired wattle infill, a cross brace, and an offset, soot-blackened chimney.
    beam((.058, .197, -.162), (.276, .66, -.151), .049, post)
    beam((.839, .222, -.165), (.673, .631, -.155), .052, post)
    for i in range(7):
        box(.165, .72+i*.086, -.591, .184, .084, .182, pick(m.granite), .046)
    box(.165, 1.291, -.591, .213, .073, .219, m.granite[2])
    box(.165, 1.363, -.591, .129, .012, .133, coal)
    creeper(.78, .655, -.103, .417)
    # Splayed stilts, wattle waist and a roof that widens towards the eaves.
    for i in range(9):
        a = tau*i/9
        u, v = cos(a), sin(a)
        beam((x+.452*u, 0, z+.467*v), (x+.287*u, .809, z+.287*v), .073, post)
    strip((x, .204, z), (x, .996, z), "b69686" if seer else "918365",
          [(0, .317), (.29, .408), (.871, .366), (1, .391)], 9)
    for y, r in ((.172, .38), (.381, .409), (.874, .421)):
        rod((x, y, z), (x, y+.085, z), r, wood, 9)
        # A horizontal iron strap holds the stave ends.
        rod((x, y+.01, z), (x, y+.048, z), r+.011, iron, 9)
    for i in range(12):
        a = tau*(i+.5)/12
        u, v = cos(a), sin(a)
        beam((x+.411*u, .219, z+.411*v), (x+.388*u, .941, z+.388*v), .048, pick((bark, post)))
    lamp(x, .51, .042, .132, .227)
    turret_shakes(x, z, seer)
    if seer:
        # A small wrought-iron crescent on a weathered iron spindle.
        for i in range(12):
            def moon(j):
                a = (j+2)*tau/16
                return (x+.117*cos(a), 1.831-.131*sin(a), z)
            strip(moon(i), moon(i+1), iron, [(0, .006+.024*sin(i*tau/24)),
                                              (1, .006+.024*sin((i+1)*tau/24))], 6)
        rod((x, 1.615, z), (x, 1.71, z), .024, iron)
        strip((x, .012, .526), (x, .497, .526), "948f82",
              [(0, .311), (.235, .282), (.38, .161), (.681, .198), (.93, .337), (1, .361)], 10)
        rod((x, .477, .526), (x, .541, .526), .359, iron, 10)
        vessel_lip(x,.526,.537,.36,True)
        for i in range(9):
            u, v = cos(i*tau/9), sin(i*tau/9)
            beam((x+.236*u, .076, .526+.236*v), (x+.194*u, .348, .526+.194*v),
                 .055, m.granite[0])
            if i%3==0:
                rod((x+.209*u,.579,.526+.209*v),(x+.102*u,.664,.526+.102*v),.019,iron,5)
        with finish("Glow"):
            strip((x,.542,.526),(x,.757,.526),"36596d",
                  [(0,.054),(.336,.098),(.613,.109),(.884,.069),(1,.032)],9)
            # Uneven upper glint leaves the underside of the orb in shadow.
            strip((x+.021,.725,.508),(x+.031,.76,.515),"8ec1cf",
                  [(0,.042),(.57,.029),(1,.011)],7)
    else:
        iron_pot(x, .091, .508, .269)
        vessel_lip(x,.508,.47,.252,False)
        rod((x-.027, .473, .483), (x-.389, .863, .573), .021, oak)
        for i in range(13):
            a = tau*i/13
            stone(x+.293*cos(a), 0, .508+.294*sin(a), .071, rand(.073, .154), pick(m.granite))
    fronts.herb_shed(seer)


def refugee_camp():
    clearing(camp=True)
    # Rain-soaked canvas sags at the ridge and pulls out towards each pegged guy.
    # A gap between the flaps reveals a bedroll on the dry groundsheet.
    for x, z, w, h, d, tint in ((.454, -.492, .856, 1.064, .724, "aa8867"),
                                 (-.493, -.337, .772, .817, .943, "89765e")):
        box(x, .024, z, w*.923, .043, d, m.char)
        box(x, h-.084, z, .056, .054, d+.076, post)
        rod((x-.149, .151, z+.123), (x+.165, .151, z+.123), .085, "6c4943", 9)
        for side in (-1, 1):
            a = x+side*w*.5
            def fold(t, f):
                pleat = .021*sin(f*tau*4+.34)*sin(t*tau*.5)
                pull = .026*sin(f*tau*2)**2
                return (x+side*(w*.5*t**1.25+pleat-pull*t),
                        h*(1-.937*t)-.066*sin(f*tau*.5)*(1-t)+.014*t*sin(f*tau*6),
                        z+d*(f-.5))

            for i in range(16):
                p, q = i/16, (i+1)/16
                for j in range(7):
                    u, v = j/7, (j+1)/7
                    pts = [fold(u, p), fold(u, q), fold(v, q), fold(v, p)]
                    shade = "85604c" if (i in (9, 10, 11) and j in (3, 4)) else tint
                    face(pts[::side], shade, rand(.94, 1.07)*(.71 if j == 6 else 1))
                    face(pts[::-side], tint, .52)
                if i%4 == 0:
                    for j in range(5):
                        rod(fold(j/5, p), fold((j+1)/5, p), .011, m.post, 4)
                if i in (0, 8, 15):
                    peg = (a+side*.043, .036, z+d*(p-.5))
                    rod(peg, (a+side*.062, .176, peg[2]), .024, post, 5)
                    m.cords(peg, fold(.45, p), .015)
            for t in (-1, 1):
                c = z+t*d*.5
                beam((x, h+.062, c), (a, .018, c), .042, wood)
                stone(a, 0, c, .046, .078, "a69e8c")
                for i in range(6):
                    def hem(f):
                        return x+side*w*(.136*f**.68 if t > 0 else 0), h*(1-.94*f), c+t*.027*sin(f*tau)
                    u, v = i/6, (i+1)/6
                    flap = [hem(u), hem(v), fold(v, (t+1)/2), fold(u, (t+1)/2)]
                    face(flap, tint, .89)
                    face(flap[::-1], tint, .89)
                    rod(hem(u), hem(v), .012, m.post, 4)
            rod((x, h-.097, z+side*d*.5), (x, h+.105, z+side*d*.5), .027, oak, 6)
        rod((x, .044, z-d*.49), (x, h+.037, z-d*.49), .034, m.post, 6)
    # Salvaged household goods and a broken cart wheel at the side of the fire.
    m.wheel_rim(-.738, .268, .199, .221, False, .109, 7)
    barrel(-.799, .484, .122, .036)
    m.log_pile(-.793, .739, 2, .213, .058)
    for i in range(5):
        m.rubble(rand(.288, .708), .008, .053+i*.146, .124, .041, pick(m.granite))
    for i in range(9):
        a = tau*i/9
        stone(-.408+.256*cos(a), 0, .612+.239*sin(a), .078, rand(.122, .202), pick(m.granite))
        with finish("Glow"):
            stone(-.413+rand(-.135, .135), 0, .615+rand(-.114, .115),
                  .053, .109, "ef743b", n=5)
    iron_pot(-.412, .174, .613, .151)
    for i in range(3):
        a = i*tau/3
        rod((-.413+.318*cos(a), 0, .61+.321*sin(a)), (-.417, .649, .612), .026, oak)
    rod((-.416, .329, .614), (-.416, .662, .611), .016, iron)
    fronts.makeshift_shelter()


MODELS = {
    "dwelling": dwelling,
    "artifact-merchant": artifact_merchant,
    "war-machine-factory": war_machine_factory,
    "hill-fort": hill_fort,
    "buff.stables": stables,
    "den-of-thieves": den,
    "cartographer.surface": lambda: cartographer(False),
    "cartographer.underground": lambda: cartographer(True),
    "university": university,
    "war-academy": war_academy,
    "witch-hut": lambda: hut(False),
    "seer-hut": lambda: hut(True),
    "refugee-camp": refugee_camp,
}
