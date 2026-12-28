"""Architectural joinery and working fixtures for the four town trades.

All dimensions in plot metres, +Z to the street. See town_trades for the
1440p envelopes and per-building triangle limit.
"""
from math import cos, sin, tau

from site_architecture import (academy, bone, drum, dungeon, haven, inferno,
                               necropolis, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick, rand


def _metal(style):
    return {academy: m.brass, sylvan: "b28b56", swamp: "7b8960",
            inferno: "a5633a", dungeon: "a798af"}.get(style, m.iron)


def _carving(style):
    return m.post if style in (haven, sylvan, stronghold, swamp) else style.foot


def _sconce(style, x, z, y, r):
    # A hand-blown globe held in a metal cage, with a folded vent cap.
    metal = _metal(style)
    with finish("Glow"):
        m.strip((x,y,z), (x,y+1.93*r,z), style.light,
                [(0,.45*r), (.25,.78*r), (.69,.86*r), (1,.49*r)], 8)
    with finish("Alloy"):
        for i in range(4):
            a = tau*(i+.5)/4
            def bar(t, scale):
                return x+scale*r*cos(a), y+t*r, z+scale*r*sin(a)
            m.rod(bar(.08,.51), bar(.57,.84), .092*r, metal, 5)
            m.rod(bar(.57,.84), bar(1.69,.99), .092*r, metal, 5)
        for t, radius in ((-.23,.68),(.44,.93),(1.54,1.08)):
            drum(x,z,y+t*r,.21*r,radius*r,metal,8)
        m.strip((x,y+1.71*r,z), (x,y+2.72*r,z),metal,
                [(0,1.28*r),(.13,1.3*r),(.81,.29*r),(1,.31*r)],8)


def _boss(x, y, z, r, metal):
    with finish("Alloy"):
        m.strip((x,y,z), (x,y,z+r*.72),metal,
                [(0,r),(.34,r),(.48,.71*r),(.94,.42*r),(1,.27*r)],7)


def cornice(style, x, z, w, d, h):
    # Mortised brackets on timber halls. Carved consoles below stone eaves.
    tint = _carving(style)
    wooden = tint == m.post
    for side in (-1,1):
        across = round(w/.54)
        for i in range(across):
            u,v = x+w*((i+.5)/across-.5), z+side*d*.5
            if style == stronghold:
                v = z+side*d*.5*(1-((u-x)/(w*.5))**2)**.5
            m.box(u,h-.18,v,w/across-.021,.209,.312,tint,.036)
            m.strip((u,h-.59,v), (u,h-.12,v+.086*side),tint,
                    [(0,.066),(.11,.091),(.32,.08),(.81,.147),(1,.132)],6,aspect=1.48)
            if side > 0:
                _boss(u,h-.217,v+.243,.076,_metal(style))
        for i in range(round(d/.53)):
            v = z+d*((i+.5)/round(d/.53)-.5)
            u = x+w*side*.5
            if style == stronghold:
                u = x+side*w*.5*(1-((v-z)/(d*.5))**2)**.5
            m.box(u,h-.14,v,.39,.163,.327,tint,.025)
            m.beam((u,h-.59,v),(u+side*.225,h-.076,v),.136,tint if wooden else style.wall)


def roof(style, service, x, z, w, d, y, rise):
    if style in (dungeon, stronghold, inferno) or style == swamp and service != "market":
        # Deep moulded trim over the door, inlaid with a zigzag braid.
        n = {dungeon: 21, stronghold: 12, inferno: 11, swamp: 10}[style]
        for i in range(n):
            u = x+w*((i+.5)/n-.5)
            v = z+d*.5
            if style == stronghold:
                v = z+d*.49*(1-((u-x)/(.521*w))**2)**.5
            if style == swamp:
                v = z+d*.505*(1-((abs(u-x)-.217*w)/(.322*w))**2)**.5
            m.box(u,y-.27,v,w/n*1.04,.26,.221,_carving(style),.036)
            if style in (stronghold,swamp):
                m.beam((u,y-.139,v),(u,y+.092,v-.145),.107,m.post)
            for s in (-1,1):
                m.beam((u,y-.254,v+.107),(u+s*w/n*.5,y-.027,v+.107),.052,style.trim)
            _boss(u,y-.081,v+.11,.059,_metal(style))
            m.strip((u,y-.591,v),(u,y-.255,v),style.trim,
                    [(0,.028),(.48,.091),(.65,.069),(.83,.075),(1,.102)],6)
    if style == academy and service != "forge":
        # Brass ribs and stocked snow on the blue-green drum of the cupola.
        r = min(w*.38,d*.54)
        u = x+w*(-.13 if service=="inn" else .16)
        for i in range(12):
            a = tau*i/12
            b = a+tau/12
            def point(t, f, angle):
                return u+r*f*cos(angle),y+.97+t*rise,z+r*f*sin(angle)
            profile = [(0,1),(.38,.95),(.71,.72),(.93,.38),(1,.14)]
            for (p,f),(q,g) in zip(profile,profile[1:]):
                m.rod(point(p,f,a),point(q,g,a),.042,m.brass,6)
                m.rod(point(p,f,a),point(p,f,b),.031,"b8d1d1",5)
            v = point(0,.881,a)
            m.strip((v[0],y+.41,v[2]), v, style.wall,
                    [(0,.156),(.18,.147),(.25,.084),(.77,.082),(.92,.163),(1,.172)],8)
            drum(v[0],v[2],y+.88,.07,.177,m.brass,8)
    elif style == dungeon:
        n = 5 if service=="inn" else 3
        for i in range(n):
            t = i/(n-1)
            u = x+w*(t-.5)*.8
            high = rise*(.83+t*.56+(.6 if i%2 else 0))
            r = min(d*.39,w*.79/n,w*.143 if i in (0,n-1) else w*.32)
            for k in range(6):
                a = tau*k/6
                def fin(t, f):
                    return u+r*f*cos(a),y+.11+t*high,z+r*f*sin(a)
                for p,q in (((.09,.89),(.27,.64)),((.31,.69),(.73,.24)),((.73,.24),(.97,.046))):
                    taper(fin(*p),fin(*q),.051,.019,style.trim,6)
                with finish("Glow"):
                    m.rod(fin(.33,.68),fin(.61,.384),.032,style.light,5)
    elif style == inferno:
        # Copper-edged stepped entablature with a run of blind hot vents.
        for sign in (-1,1):
            for j in range(3):
                n = 13-j*2
                for i in range(n):
                    span = (w-.42*j)/n
                    u,v = x+span*(i-(n-1)/2),z+sign*(d-.31*j)/2
                    m.box(u,y-.059+j*.23,v,span-.016,.217,.132,style.foot,.061)
                    if sign>0:
                        if j==1:
                            with finish("Glow"):
                                m.box(u,y+.19,v+.077,span*.42,.095,.025,style.light)
                        _boss(u,y+.047+j*.23,v+.062,.071,_metal(style))
            v = z+sign*(d/2-.09)
            m.beam((x-w/2,y-.19,v),(x+w/2,y-.19,v),.199,m.iron)
    elif style in (haven, necropolis, academy):
        # Capped ridge tiles and bracketed fascias.
        front = style == academy
        length = d if front else w
        n = round(length/.38)
        apex = y+rise*(.89 if style==necropolis else 1)+.09
        for i in range(n):
            u,v = length*(i/n-.5),length*((i+1)/n-.5)
            a,b = ((x,apex,z+u),(x,apex,z+v)) if front else ((x+u,apex,z),(x+v,apex,z))
            m.strip(a,b,m.oak if style == haven and service=="inn" else style.roof,
                    [(0,.184),(.18,.183),(.24,.148),(1,.139)],8)
        if service != "inn" and service != "market":
            cornice(style,x,z,w-.19,d-.17,y)


def _pot(style,x,y,z,r):
    # Clay crocks, with a rolled neck and separate dark hollow.
    tint = pick((style.wall,style.trim,"945a3c" if style==haven else style.foot))
    m.strip((x,y,z),(x,y+2.71*r,z),tint,[(0,.64*r),(.13,.73*r),(.52,r),
            (.76,.89*r),(.88,.52*r),(.92,.64*r),(1,.64*r)],9)
    drum(x,z,y+2.7*r,.023,.47*r,m.char,9)


def inn(style, x, front, w, d, h, raised):
    if style != stronghold:
        cornice(style,x,front-d/2,w,d,h)
    if style not in (haven, sylvan, necropolis):
        # Balusters flank the landing, leaving a broad clear path to the inn.
        for s in (-1,1):
            span = 1.18
            u = s*2.301
            for j in range(7):
                a = u+span*(j/6-.5)
                m.strip((a,.23,2.77),(a,1.049,2.77),_carving(style),
                        [(0,.082),(.18,.087),(.27,.044),(.62,.08),(.81,.048),(1,.081)],7)
                _boss(a,1.057,2.833,.054,_metal(style))
            m.box(u,1.018,2.77,span+.16,.118,.139,_carving(style))
    # The approach is flanked by hearth lanterns and outdoor tables.
    sides = {academy: (-3.19,3.141), necropolis: (-3.165,3.192), swamp: (-3.202,2.964),
             stronghold: (-3.09,2.872), haven: (-3.13,2.646)}.get(style,(-3.113,3.083))
    for sign, u in zip((-1,1),sides):
        z = 2.463
        tint = _carving(style)
        if style != haven:
            # Iron retaining straps and carved covers on the corner of the stoop.
            for i in range(7):
                a = sign*(1.493+.321*i)
                m.box(a,.069,2.832,.302,.179,.17,tint,.042)
                _boss(a,.157,2.914,.059,_metal(style))
        m.strip((u,.23,z),(u,1.57,z),tint,
                [(0,.245),(.09,.235),(.14,.126),(.64,.093),(.83,.116),(.91,.219),(1,.24)],9)
        _sconce(style,u,z,1.584,.209)
        if style != haven:
            # Drink service, cups, loaves and a jug on a low plank bench.
            a = u-.646*sign
            if style == swamp and sign>0:
                continue
            for du in (-.38,.38):
                m.box(a+du,.23,z,.133,.669,.411,tint)
            for i in range(3):
                m.box(a,.884,z+(i-1)*.177,1.102,.088,.166,m.timber)
            _pot(style,a-.245,.971,z,.164)
            for j in range(2):
                v = a+.066+j*.271
                drum(v,z,.97,.266,.103,m.post,8)
                drum(v,z,1.201,.042,.119,_metal(style),8)
                drum(v,z,1.238,.012,.09,bone,8)
        for i in range(2):
            a = sign*(3.41-i*.16)
            _pot(style,a,.246,1.71-i*.537,.245)
        if style==stronghold:
            for j in range(8):
                angle = sign*(j*.208+.375)
                q = x+2.776*sin(angle)
                v = front-d/2+1.896*cos(angle)
                t = (x+2.604*sin(angle), h, front-d/2+1.768*cos(angle))
                m.rod((q,.27,v), t, .088,m.bark,7)
                for k in range(4):
                    f = .74+k*.058
                    drum(q+f*(t[0]-q),v+f*(t[2]-v),.27+f*(h-.27),.096,.125,m.oak,7)
    if raised:
        for i in range(9):
            u = x+w*(i-4)/9
            if style != haven:
                _boss(u,h-.091,front+.16,.093,_metal(style))


def stall(style,x,z,h,side):
    tint = _carving(style)
    v = z+.91
    for s in (-1,1):
        u = x+1.19*s
        # Carved socket around the existing column and two hanging scales.
        for t in (.26,1.042,h-.351):
            m.strip((u,t,v),(u,t+.218,v),tint,
                    [(0,.191),(.12,.214),(.34,.221),(.51,.198),(.87,.175),(1,.204)],9)
        for i in range(2):
            _boss(u,h-.197+i*.118,v+.213,.059,_metal(style))
        m.box(x,.38+(s+1)*.283,v,2.331,.072,.126,tint)
        if s==side:
            _sconce(style,u,v+.303,h-.953,.183)
            m.rod((u,h-.456,v+.303),(u,h-.016,v+.303),.044,m.iron,5)
            m.beam((u,h-.016,v+.303),(u,h-.016,v-.057),.096,tint)
    for i in range(9):
        u = x+(i-4)*.231
        m.box(u,.53,v,.144,.298,.117,tint,.06)
        _boss(u,.684,v+.072,.063,_metal(style))
    m.box(x,1.59,z-.834,2.384,.104,.416,m.timber)
    for i in range(6):
        _pot(style,x+(i-2.5)*.363,1.691,z-.799,rand(.123,.176))
    if style in (dungeon,necropolis,academy):
        # Metal tracery below the vaulted stall roofs.
        for s in (-1,1):
            for j in range(5):
                m.beam((x+s*(j*.204+.023),h-.136,v+.148),
                       (x+s*(j*.204+.177),h-.347,v+.148),.063,style.trim)
                m.beam((x+s*(j*.204+.177),h-.347,v+.148),
                       (x+s*(j*.204+.227),h-.135,v+.148),.054,style.trim)


def wagon(style):
    # A forged hoop protects each wheel, strapped across its mortised spokes.
    metal = _metal(style)
    if style in (dungeon,inferno,stronghold,swamp,academy):
        # A pair of load-bearing winches below the cross beam.
        h = {academy:3.523,dungeon:3.601,inferno:3.436,stronghold:2.986,swamp:3.189}[style]
        for u in (-1.133,1.133):
            m.box(u,h-.488,-.12,.166,.437,.222,m.post)
            m.wheel(u,h-.469,.024,.353,n=14,spokes=6)
            m.rod((u,h-.469,-.246),(u,h-.469,.157),.092,metal,8)
    for x in (-1.71,.91):
        for side in (-1,1):
            z = 2.23 if side>0 else .307
            def point(i,r,shift=0):
                a = tau*i/16
                return x+r*cos(a), .915+r*sin(a), z+side*shift
            for i in range(16):
                m.beam(point(i,.64),point(i+1,.64),.061,metal,2)
                if side>0:
                    m.rod(point(i,.599,.024),point(i,.599,.106),.041,metal,5)
            for i in range(9):
                a = tau*i/9
                p = (x+.085*cos(a),.915+.085*sin(a),z)
                q = (x+.423*cos(a),.915+.423*sin(a),z)
                taper(p,q,.072,.035,m.post,6)
            m.strip((x,.915,z),(x,.915,z+.251*side),metal,
                    [(0,.185),(.43,.139),(.55,.165),(.81,.158),(1,.104)],10)
    # Leather suspension straps and a row of bronze fittings on the wagon box.
    for i in range(9):
        u = -.4+(i-4)*.436
        m.box(u,1.102,2.086,.092,.592,.076,m.post)
        for j in range(3):
            _boss(u,1.17+j*.201,2.123,.059,metal)
    for s in (-1,1):
        u = -.4+s*1.871
        drum(u,2.102,1.328,.591,.049,m.iron)
        _sconce(style,u,2.102,1.92,.166)
        for i in range(3):
            _pot(style,s*2.664,.259,-1.546+i*.48,.187)


def forge(style, stacks):
    if style==stronghold:
        # Two iron-banded hillside smoke shafts and a palisade collar.
        stacks = [(u,-1.226,5.25,.374) for u in (-1.12,1.12)]
        for s in (-1,1):
            for i in range(9):
                u = s*(1.343+i*.16)
                v = 1.141-.103*i
                top = 3.418+.072*i
                taper((u,.274,v),(u,top,v),.122,.094,m.post,7)
                taper((u,top,v),(u,top+.353,v),.104,.007,m.oak,7)
                for j in range(4):
                    drum(u,v,.613+.77*j,.108,.142,m.iron,7)
            # Braced armour shields hang against the cliff above the furnace.
            for i in range(3):
                u = s*(.456+i*.772)
                y = 3.633+.138*i
                v = .959-.101*i
                m.beam((u,y-.549,v-.09),(u,y+.154,v-.09),.11,m.bark)
                m.rod((u,y,v-.192),(u,y,v),.431,m.iron,12)
                m.rod((u,y,v),(u,y,v+.052),.364,"943f29",12)
                _boss(u,y,v+.049,.178,bone)
                for j in range(8):
                    _boss(u+.327*cos(j*tau/8),y+.327*sin(j*tau/8),v+.049,.051,bone)
    # A rail of tongs, hammers, and punches. The ash guard catches coals below.
    for j in range(2):
        m.box(1.803,1.058+j*.756,1.153,1.168,.097,.14,m.post)
        m.box(1.683+j*.58,.257,1.144,.128,2.096,.137,m.post)
    for i in range(4):
        u = 1.417+i*.235
        m.rod((u,.91,1.26),(u,2.069,1.26),.049,m.timber,7)
        if i%2:
            m.box(u,1.951,1.26,.162,.204,.509,m.iron,.087)
        else:
            for s in (-1,1):
                m.beam((u,1.776,1.26),(u,2.18,1.26+s*.143),.062,m.iron)
        _boss(u,1.807,1.313,.064,m.brass)
    for i in range(9):
        u = (i-4)*.207
        drum(u,1.377,.497,.457,.049,m.iron,7)
        taper((u,.946,1.377),(u,1.092,1.377),.078,.009,m.iron,7)
        _boss(u,.697,1.417,.058,_metal(style))
        # Slag and chipped firebrick at the edge of the grate.
        for j in range(3):
            m.stone(u+rand(-.064,.064),.244,1.589+.171*j,.106,rand(.095,.203),
                    pick((m.coal,m.shale,style.foot)),n=7)
    m.box(0,.647,1.377,1.931,.097,.101,m.iron)
    for s in (-1,1):
        u = s*1.019
        _sconce(style,u,1.382,2.113,.212)
        m.box(u,1.946,1.245,.424,.147,.482,style.foot,.074)
        m.beam((u,1.596,1.128),(u,2.001,1.443),.122,m.iron)
        for j in range(4):
            _boss(u,.524+j*.368,1.223,.092,_metal(style))
    for u,v,h,r in stacks:
        # Vent slots and a segmented stone or iron crown around each flue.
        for i in range(10):
            a = tau*i/10
            x,z = u+r*cos(a),v+r*sin(a)
            drum(x,z,h-.653,.433,.11*r,m.iron,6)
            m.strip((x,h-.107,z),(x,h+.107,z),style.wall,
                    [(0,.266*r),(.29,.348*r),(1,.323*r)],6,rough=.052)
    # Apprentice's stockpile. Banded billets and sawed timber lie in
    # alternate courses on the open side of the hearth.
    for i in range(4):
        for j in range(5-i):
            u = 2.317+.237*(j-2+.5*i)
            y = .397+i*.201
            v = 1.891+rand(-.061,.051)
            m.rod((u,y,v-.429),(u,y,v+.429),.121,m.bark,8)
            m.rod((u,y,v+.429),(u,y,v+.449),.103,m.timber,8)
            for s in (-1,1):
                m.rod((u,y,v+s*.237),(u,y,v+s*.289),.123,m.iron,8)
