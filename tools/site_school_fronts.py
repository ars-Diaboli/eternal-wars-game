"""Structures and working equipment on the south side of the schools."""
from math import cos, sin, tau

import site_groves as grove
from site_art import (
    bark, beam, box, brass, coal, face, finish, iron, m, oak, pick, post,
    rand, rod, stone, strip, timber, wood,
)
from site_architecture import lancet
from site_gothic import creeper
from site_village import door, hall


def stair(x, z, width, n=3):
    for i in range(n):
        for s in (-1, 1):
            box(x+s*width*.247, 0, z+.109*i, width*.492, .061*(n-i), .122,
                pick(m.limestone), .025)


def gatehouse(x, tiles, library=False, arcane=False):
    """Project the entrance under a corbelled upper room."""
    z = .593
    y = 1.084 if library else .874
    blocks = m.granite if not library else m.limestone
    box(x, .008, .182, .644, y, .843, pick(blocks))
    for s in (-1, 1):
        for i in range(5):
            box(x+s*.311, .142*i, z, .149, .144, .184, pick(blocks), .028)
        box(x+s*.308, .03, z, .198, .168, .225, pick(m.granite), .023)
        beam((x+s*.284, y-.329, z), (x+s*.284, y-.136, z+.168), .082, post)
        for i in range(3):
            u = .09+.149*i
            lancet(x+s*.329, .241, u, .117, .339, "d99a51", s*tau/4)
    door(x, z+.009, .193, .402)
    stair(x, .701, .46, 2)
    if library:
        for i in range(3):
            lancet(x+(i-1)*.142, .682, z+.02, .113, .303, "deb06c")
        for s in (-1,1):
            for h in (.701,.837,.973):
                box(x+s*.311,h,z,.123,.131,.142,pick(blocks),.018)
        box(x,.646,z,.639,.044,.154,pick(blocks))
    if arcane:
        # Verdigris cupola on a brass colonnade, over the chart room.
        for i in range(8):
            t = i*tau/8
            u, v = x+.302*cos(t), .326+.302*sin(t)
            strip((u, y, v), (u, y+.242, v), brass,
                  [(0,.061),(.19,.035),(.84,.032),(1,.053)], 6)
        with finish("Alloy"):
            strip((x, y+.215, .326), (x, y+.694, .326), "52706b",
                  [(0,.409),(.112,.385),(.489,.296),(.794,.143),(1,.048)], 12)
        for h, r in ((.215,.409),(.446,.294),(.649,.105)):
            rod((x, y+h, .326), (x, y+h+.026, .326), r, brass, 12)
        strip((x,y+.682,.326),(x,y+.877,.326), brass, [(0,.051),(.36,.076),(1,.008)])
    elif library:
        # Steep tiled cross-gable with a quatrefoil set under the eaves.
        face([(x-.361,y-.078,z+.09), (x+.361,y-.078,z+.09), (x,y+.396,z+.09)], "bca78c")
        for s in (-1,1):
            def roof_point(t, u):
                return x+s*t*.421, y+.431-t*.534, u
            for i in range(5):
                for j in range(7):
                    a, b = -.203+.142*j, -.063+.142*j
                    def roof_row(k):
                        return [roof_point(k,a),roof_point(k,b)]
                    tile = roof_row(i/5)+roof_row((i+1.12)/5)[::-1]
                    face(tile[::s], pick(tiles))
                    beam(tile[3], tile[2], .018, pick(tiles))
            beam(roof_point(0,.801),roof_point(1.05,.801),.065,wood)
        beam((x,y+.434,-.248),(x,y+.434,.827),.052,timber)
        rod((x,y+.089,.68),(x,y+.089,.706),.139,coal,12)
        for i in range(4):
            a = i*tau/4
            u, h = x+.069*cos(a), y+.089+.069*sin(a)
            with finish("Glow"):
                rod((u,h,.701),(u,h,.715),.047,"cfa361",8)
        for i in range(12):
            def rim(j):
                t = j*tau/12
                return x+.144*cos(t), y+.089+.144*sin(t), .709
            beam(rim(i), rim(i+.974), .033, pick(m.limestone))
    else:
        # Timber hoarding on the watch, with a forward tile slope.
        box(x, y-.124, .314, .754, .302, .853, bark)
        for j in range(10):
            u = x+(j-4.5)*.074
            box(u,y-.124,.748,.071,.156 if j in (2,4,7) else .295,.039,pick((post,timber,wood)))
        for h in (y-.139,y+.152):
            box(x,h,.744,.843,.059,.079,oak)
        m.roof(x,.304,.881,.957,y+.221,.328,tiles,lean=True)
    box(x, y-.117, .304, .763, .081, .902, wood)
    creeper(x-.319, y-.189, z+.087, .437)
    for s in (-1,1):
        grove.tuft(x+.313*s,.04,.733,.129,count=5)


def annex(tiles):
    hall(.937, .265, .72, .947, .79, .307, tiles, "a59984", bays=1)
    for i in range(3):
        lancet(.941+.181*(i-1),.288,.752,.142,.394,"ecba69")
    for s in (-1,1):
        u = .931+s*.328
        beam((u,.041,.846),(u,.679,.744),.113,pick(m.granite))
    creeper(1.109,.703,.77,.482)
    for i in range(6):
        grove.tuft(.57+.119*i,.047,.821,.114,count=4)


def quintain(x,z):
    # A rotating sparring dummy. Ragged sheaves, lashings and a riveted iron visor.
    for i in range(4):
        t = i*tau/4+.17
        beam((x+.355*cos(t),.042,z+.355*sin(t)), (x,.376,z),.083,wood)
    rod((x,.056,z),(x,.987,z),.062,post)
    beam((x-.378,.826,z),(x+.378,.826,z),.092,timber)
    for i in range(17):
        t = i*tau/17
        def point(r,h):
            return x+r*cos(t),h,z+r*.78*sin(t)
        with finish("Timber"):
            strip(point(.137,rand(.316,.421)),point(.174,rand(.847,.903)),
                  pick(("c29b59","997648","b58b51","d6b17c")),
                  [(0,.053),(.234,.032),(.753,.054),(1,.04)],5,rough=.052)
    for h,r in ((.455,.197),(.687,.224),(.764,.222)):
        strip((x,h,z),(x,h+.044,z),bark,[(0,r),(1,r)],16,aspect=.812)
    strip((x,.931,z),(x,1.158,z),iron,
          [(0,.131),(.258,.138),(.302,.163),(.415,.131),(.771,.098),(1,.022)],12)
    box(x,.934,z+.128,.136,.042,.032,coal)
    box(x,.882,z+.152,.038,.129,.034,iron)
    for s in (-1,1):
        rod((x+s*.294,.826,z),(x+s*.344,.826,z),.089,iron,8)
        beam((x+s*.319,.824,z),(x+s*.31,.592,z+.063),.053,post)
    strip((x-.308,.591,z+.016),(x-.308,.611,z+.154),oak,
          [(0,.143),(.268,.166),(.54,.158),(.67,.043),(1,.031)],13)
    rod((x-.308,.61,z+.101),(x-.308,.615,z+.165),.04,iron,7)
    # Counterweight hangs opposite the target shield.
    strip((x+.311,.3,z+.094),(x+.311,.614,z+.063),bark,
          [(0,.061),(.21,.084),(.77,.062),(.88,.031),(1,.042)],9)
    rod((x+.311,.351,z+.089),(x+.311,.394,z+.086),.088,iron,9)
    for s in (-1,1):
        rod((x+s*.093,.954,z+.106),(x+s*.093,.954,z+.137),.018,brass,6)
    for i in range(5):
        angle = .349*i+.591
        x1,z1 = x+.388*cos(angle), z+.422*sin(angle)
        grove.tuft(x1,.047,z1,rand(.089,.14),count=5)


def garden_steps():
    # A bridge weathers into the banks of a narrow reflecting channel.
    for i in range(6):
        z = -.079+.164*i
        for s in (-1,1):
            x = .436+s*rand(.244,.29)
            stone(x,.023,z,.116,rand(.159,.322),pick(m.granite))
            grove.tuft(x,.157,z,.159,count=6)
        with finish("Earth"):
            box(.443,.014,z,.543,.076,.175,"346162")
        v = (i-2.5)/2.5
        box(.444,.152+.117*(1-v*v),z,.44,.066,.148,pick(m.limestone),.04)
    for s in (-1,1):
        x=.457+s*.247
        for i in range(5):
            z = -.091+i*.212
            h = .421+.137*sin(i*tau/8)
            box(x,.057,z,.072,h,.072,pick(m.limestone))
            box(x,h+.013,z,.115,.092,.115,"c1ad81",.035)
            if i:
                beam(prev,(x,h,z),.065,pick(m.limestone))
            prev=(x,h,z)
    stair(.452,.822,.481,1)


def cloister():
    # Entry arcade leading diagonally toward the open pavilion.
    def pt(x,y,z):
        return .421+.707*(x+z),y,.422+.707*(z-x)
    for i in range(4):
        y = .198-i*.048
        z = -.306+i*.188
        beam(pt(-.298,y,z),pt(.298,y,z),.174,pick(m.limestone),.38)
    for s in (-1,1):
        for i in range(3):
            x,z = s*.311, -.381+i*.312
            strip(pt(x,0,z),pt(x,.348,z),pick(m.granite),
                  [(0,.089),(.298,.065),(.852,.041),(1,.074)],7)
        beam(pt(s*.311,.331,-.388),pt(s*.311,.331,.257),.086,pick(m.limestone))
        x,z = .41+.28*s,.42-.28*s
        stone(x,.035,z,.191,.221,pick(m.granite))
        grove.tuft(x,.113,z,.224,count=10)
        strip((x,.064,z),(x,.71,z),pick(m.limestone),
              [(0,.108),(.24,.087),(.802,.062),(.907,.085),(1,.091)],8)
    for i in range(12):
        def span(j):
            t = j*tau/24
            return pt(.395*cos(t),.681+.317*sin(t),0)
        beam(span(i),span(i+.978),.092,pick(m.limestone),1.31)
        if i not in (4,6,9):
            grove.tuft(*span(i),rand(.105,.185),count=5)
    creeper(.706,.751,.204,.48)


def dream_seat(x,z):
    # A carved resting couch beneath the canopy, violet cloth spilling over one corner.
    for s in (-1,1):
        for t in (-1,1):
            u,v = x+s*.334,z+t*.209
            strip((u,.018,v),(u,.58,v),post,[(0,.063),(.339,.043),(.872,.039),(1,.069)],7)
            rod((u,.543,v),(u,.619,v),.06,brass,7)
        box(x+s*.345,.118,z,.091,.331,.457,wood)
        beam((x+s*.334,.459,z-.198),(x+s*.334,.459,z+.208),.081,brass)
    box(x,.136,z,.688,.102,.492,wood)
    for i in range(9):
        u=x+(i-4)*.078
        box(u,.166,z+.245,.071,.076,.041,brass if i%2 else post)
    with finish("Timber"):
        strip((x-.324,.307,z),(x+.313,.307,z),"623245",
              [(0,.087),(.105,.114),(.5,.089),(.78,.117),(1,.092)],12,aspect=1.88)
        rod((x+.211,.451,z-.201),(x+.252,.467,z+.193),.085,"ae8d68",9)
        for i in range(10):
            def fold(j,k):
                zz,h = ((-.224,.415),(.023,.428),(.188,.391),(.272,.29),(.29,.118))[k]
                return (x-.211+j*.033,h+.018*cos(j*2.7)+.032*sin(.67*j),z+zz+.026*sin(j*2.7))
            for k in range(4):
                face([fold(i,k),fold(i,k+1),fold(i+1,k+1),fold(i+1,k)],
                     "a68a55" if i in (0,9) else "614362")
    stair(x,.777,.713,2)


def instrument(x,z):
    # Tilted bronze quadrant on a granite pedestal with a sliding sight.
    strip((x,0,z),(x,.283,z),pick(m.limestone),
          [(0,.356),(.243,.363),(.431,.276),(.796,.24),(1,.213)],12)
    rod((x,.256,z),(x,.31,z),.248,iron,12)
    for s in (-1,1):
        beam((x+s*.188,.293,z),(x+s*.019,.89,z),.071,wood)
        beam((x,.298,z+s*.181),(x,.885,z),.051,oak)
        beam((x,.931,z+.067),(x+s*.406,.581,z+.063),.051,brass)
    for i in range(16):
        def point(j,r):
            t = .743*(j-8)/8
            return x+r*sin(t),.931-r*cos(t),z+.066
        beam(point(i,.52),point(i+1,.52),.068,brass)
        beam(point(i,.39),point(i+1,.39),.035,brass)
        beam(point(i,.38 if i%4==0 else .449),point(i,.529),.019,iron)
    beam((x,.931,z+.095),point(5,.591),.028,brass)
    rod((x,.931,z),(x,.931,z+.137),.063,iron,8)
    for i in range(5):
        a = i*tau/6
        grove.tuft(x+.328*cos(a),.053,z+.318*sin(a),.142,count=6)
