"""Street-facing fittings for the 48 trades, on the town_trades envelopes.

At 1440p the projected equivalent sides are 162–337 px, targeting 33k
triangles including the building. Work in plot metres, looking down -Z.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, drum, dungeon, haven,
                               inferno, necropolis, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick


# District cloth, woven border and pitch of the shelter above the outdoor tables.
_LIVERY = {
    haven: ("923626", "f7cc76", .38),
    sylvan: ("286453", "ddc789", .67),
    academy: ("304c84", "e4d58c", .43),
    necropolis: ("333748", "94c3cc", .91),
    inferno: ("76251a", "dd884c", .32),
    dungeon: ("533268", "baa1d5", .83),
    stronghold: ("9a4827", "edc381", .52),
    swamp: ("34615a", "dabb63", .46),
}


def _wheel(x, y, z, r, metal, spokes):
    """Band and centre boss on a working wheel, set against a vertical panel."""
    with finish("Alloy"):
        m.rod((x, y, z-.088), (x, y, z+.092), r*.28, metal, 9)
        for i in range(spokes):
            a, b = tau*i/spokes, tau*(i+1)/spokes
            p = (x+r*cos(a), y+r*sin(a), z)
            m.beam(p, (x+r*cos(b), y+r*sin(b), z), .071, metal)
            m.beam((x, y, z), p, .057, metal)


def _inn(style, raised, room):
    cloth, trim, rise = _LIVERY[style]
    if style == haven:
        if raised:
            # Four round shields on the Brotherhood gallery. Sunburst arms.
            for f in (-.385, -.128, .128, .385):
                x = -.15 + f*6.04
                for a in range(5):
                    t = a*tau/5 + tau/4
                    m.beam((x, 3.38, 2.637), (x+.41*cos(t), 3.38+.41*sin(t), 2.637), .072, trim)
            return
        # The lower porch is open. Shield-shaped, alternating canvas tails.
        for i in range(16):
            x = -.15 + (i-7.5)*6.04/16
            tint = cloth if i%2 else bone
            a, b = (x-.181, 2.98, 2.66), (x+.181, 2.98, 2.66)
            c, d = (x-.159, 2.73, 2.71), (x+.159, 2.73, 2.71)
            tip = (x, 2.55, 2.76)
            m.face([a, c, tip, d, b], tint)
            m.face([b, d, tip, c, a], tint, .6)
            m.beam(c, tip, .043, trim)
            m.beam(tip, d, .043, trim)
            m.rod((x, 2.84, 2.63), (x, 2.84, 2.72), .069, m.brass, 6)
        return

    # Sheltered service to the left of the stair, above the inn's existing
    # table and hearth lamp. The Brotherhood adds a second bay where space permits.
    sides = [-1, 1] if raised and style not in (swamp, dungeon) else [-1]
    rich = room > 1420*len(sides)
    for s in sides:
        x = s*2.67
        y = 2.51 + (.19 if raised else 0)
        for sign in (-1, 1):
            u = x+sign*.777
            # The front posts stand outside the bench. Knees reach back
            # to support the hood on a cantilever without cutting the table.
            drum(u, 2.763, .22, y-.21, .091, m.post, 7)
            for h in (.28, y-.19):
                drum(u, 2.763, h, .136, .136, style.trim, 7)
            m.beam((u, y-.78, 2.763), (u, y, 1.65), .112, m.timber)
            m.beam((u, y, 2.781), (u, y, 1.387), .137, m.post)
            m.beam((u, y-.53, 2.763), (x+sign*.21, y, 2.763), .113, style.trim)
            for j in range(5):
                v = 1.38+j*.297
                m.beam((x, y+rise, v), (x+sign*.928, y-.035, v),
                       .269, pick((cloth, cloth, style.roof)), .28)
            a, b = (x, y+rise+.03, 2.82), (x+sign*.939, y-.037, 2.82)
            m.beam(a, b, .115, trim)
            if rich:
                for i in range(4):
                    f = (i+.5)/4
                    u = x+sign*.92*f
                    m.box(u, y-.21, 2.813, .18, .18+rise*(1-f), .068, cloth)
                    m.rod((u, y-.114, 2.83), (u, y-.114, 2.89), .056, trim, 6)
        m.box(x, y-.096, 2.757, 1.78, .144, .145, m.post)
        m.beam((x, y+rise, 1.33), (x, y+rise, 2.832), .125, style.foot)
        if rich:
            _wheel(x, y+.22, 2.822, .194, m.brass, 8)
            taper((x, y+rise-.09, 2.748), (x, y+rise+.43, 2.748), .116, .012, trim, 7)


def _market(style, upgraded, room):
    cloth, trim, _ = _LIVERY[style]
    centre, z = (1, -.12) if style == haven else (.72, 2.09)
    # Folding trade rugs draped over each stall rail. Pleats project from
    # the counter, with a bright braid following the edge and a tasselled hem.
    n = 8 if room < 1200 else 14
    for side in (-1, 1):
        x = centre+side*1.521
        def point(i, f):
            fold = sin(i*tau/4)
            return x+1.686*(i/n-.5), 1.124-f*(.735+.063*fold), z+.093+.077*f+.043*fold
        for i in range(n):
            dye = trim if i in (0, n-1) else cloth
            for top, bottom, colour in ((0, .66, dye), (.66, .79, trim), (.79, 1, dye)):
                panel = [point(i, top), point(i, bottom), point(i+1, bottom), point(i+1, top)]
                m.face(panel, colour)
                m.face(panel[::-1], colour, .63)
            a, b = point(i, 0), point(i+1, 0)
            m.face([a, b, (b[0], b[1], z-.034), (a[0], a[1], z-.034)], dye)
            if room > 760:
                u, y, v = point(i, 1)
                taper((u,y,v), (u,y-.139,v+.027), .026, .048, trim, 5)
        if room > 1420 and style != haven:
            # Carved guild crest. The upgrade gets a double border and longer rays.
            _wheel(x, .884, z+.211, .223 if upgraded else .17, m.brass, 8 if upgraded else 6)
            if upgraded:
                m.rod((x, .884, z+.11), (x, .884, z+.19), .28, style.foot, 12)
    if style == haven:
        # Crane block at the end of the line, four slings and a bound crate.
        x, z = -11.13, 3.28
        _wheel(x, 4.77, z+.023, .26, m.iron, 8)
        m.box(x, .606, z, 1.233, .864, 1.096, m.bark)
        for s in (-1, 1):
            for i in range(6):
                m.box(x+(i-2.5)*.198, .633, z+s*.551, .183, .8, .068, m.timber)
                m.box(x+s*.612, .633, z+(i-2.5)*.177, .079, .8, .157, m.oak)
            for t in (-1, 1):
                m.rod((x+s*.512, 1.414, z+t*.487), (x, 1.943, z), .037, m.post, 5)
            m.box(x+s*.423, .58, z, .106, .928, 1.224, m.iron)


def _smith(style, room):
    # A flared, coopered spark hood extends forward of the hearth's arch.
    cloth, trim, _ = _LIVERY[style]
    z = 1.56 if style != swamp else 1.86
    for s in (-1, 1):
        a = (s*1.16, 2.531, z)
        m.beam(a, (s*1.094, 2.067, 1.073), .124, m.iron)
        m.beam(a, (s*.612, 3.137, .55), .124, trim)
        for i in range(7):
            u, v = s*i/6, s*(i+1)/6
            def rim(f):
                return f*1.158, 2.528-.071*f*f, z-.121*f*f
            def top(f):
                return f*.66, 3.113, .613
            panel = [rim(u), rim(v), top(v), top(u)][::s]
            m.face(panel, cloth if i%2 else style.foot)
            m.face(panel[::-1], m.char)
            m.beam(rim(u), rim(v), .082, trim)
            if i or s>0:
                m.beam(rim(u), top(u), .071, m.iron)
            m.rod(rim(v), (v*1.158, 2.494-.071*v*v, z+.058-.121*v*v), .061, m.brass, 6)
    # Leather bellows at the quench tub, suspended under a pivoting pump arm.
    m.box(-2.342, .289, 1.471, .128, 2.159, .143, m.post)
    m.beam((-2.66, 2.142, 1.526), (-1.382, 2.361, 1.526), .119, m.oak)
    m.rod((-2.346, 2.199, 1.43), (-2.346, 2.199, 1.682), .117, m.iron, 7)
    m.strip((-2.312, 1.758, 1.567), (-1.116, 1.698, 1.312), "804535",
            [(0,.207),(.09,.327),(.54,.257),(.91,.101),(1,.089)], 8, aspect=.73)
    for i in range(4):
        t = i*.12+.13
        taper((-2.312+t,1.743,1.567-t*.213), (-2.247+t,1.74,1.553-t*.213),
              .349-.137*t, .289-.137*t, m.iron, 8)
    m.beam((-1.822, 2.286, 1.526), (-1.822, 1.879, 1.485), .075, m.iron)
    if room > 2200:
        # The toothed capstan pulls the arm from a crank on its outer face.
        _wheel(-2.342, 2.197, 1.689, .389, trim, 12)
        m.rod((-2.627, 2.438, 1.676), (-2.627, 2.438, 2.076), .068, m.oak)
        m.box(-2.342, .246, 1.467, .469, .184, .388, style.foot, .05)


def _caravan(style, room):
    # A pair of forked gateposts carries the loading jib at the draft end of the cart.
    cloth, trim, rise = _LIVERY[style]
    x = 2.68
    for z in (.361, 2.136):
        m.strip((x,.249,z), (x,3.994,z), m.post, [(0,.18),(.22,.133),(.89,.106),(1,.189)], 8)
        for y in (.378, 1.187, 3.617):
            drum(x,z,y,.153,.211,m.iron,8)
        m.beam((x, 2.796, z), (x, 3.825, 1.294), .157, m.timber)
        m.beam((x, 2.127, z), (x-.961, 3.908, z), .15, m.timber)
        m.box(x-.614, 3.788, z, 1.563, .203, .219, m.post)
    m.box(x, 3.936, 1.22, .187, .123, 2.312, trim)
    _wheel(x, 2.167, 2.314, .268, m.brass, 8)
    m.rod((x, 2.151, 2.311), (x, 3.921, 2.251), .034, m.bark, 6)
    m.box(1.34, 3.769, 1.249, .204, .174, 2.184, m.timber)
    for z in (.632, 1.386):
        m.rod((1.313, 3.947, z), (1.313, 3.169, z), .04, m.oak, 6)
    m.box(1.314, 3.132, 1.009, .236, .128, .93, m.iron)
    if room > 2000:
        taper((x,3.982,2.136), (x,4.145+rise,2.136), .169, .017, trim, 7)
        # Pointed company banner over the road. Align its staff with the winch.
        m.box(2.016, 3.879, 2.291, 1.478, .104, .118, trim)
        for i in range(8):
            def corner(u, v):
                return 1.395+u*.14, 3.891-v*(.87+.28*sin(u*tau/16)), 2.332+.058*sin(u*tau/6)+.069*v
            for a,b,tint in ((0,.17,trim),(.17,.8,cloth),(.8,1,trim)):
                panel = [corner(i,a),corner(i,b),corner(i+1,b),corner(i+1,a)]
                m.face(panel,tint)
                m.face(panel[::-1],tint,.74)
            m.beam(corner(i,1),corner(i+1,1),.061,trim)
        m.rod((1.961,3.391,2.298),(1.961,3.391,2.437), .25, style.foot, 12)
        _wheel(1.961,3.391,2.455,.216,bone,8)



# Bent rafters and raised seams take different profiles in each district.
# Pitch as a fraction of the available height at the eave and half-run.
_PITCH = {
    haven: (0, .50), academy: (.07, .67), sylvan: (.17, .32),
    stronghold: (.12, .47), dungeon: (.11, .33), necropolis: (.04, .39),
    inferno: (.32, .44), swamp: (.03, .38)
}


def _roof(style, x, z0, z1, y, w, h, rows=6, cols=8):
    """Projecting roof with individually lapped, rolled and pointed tiles."""
    lip, middle = _PITCH[style]
    cloth, tint, _ = _LIVERY[style]
    ridge = tint if style in (academy, dungeon, inferno) else style.trim
    for s in (-1, 1):
        def p(t, z, dy=0):
            # Quadratic through crown, middle and swept tip.
            a = (2+2*lip-4*middle)*t + 4*middle-3-lip
            return x+s*t*w, y+h*(1+a*t)+dy, z
        m.beam(p(1,z0),p(1,z1),.124,style.foot)
        for i in range(rows):
            t, u = i/rows, (i+1)/rows
            for j in range(cols):
                za, zb = z0+(z1-z0)*j/cols, z0+(z1-z0)*(j+1)/cols
                zc = (za+zb)/2
                tile = pick((style.roof,style.roof,cloth)) if style in (sylvan,swamp,stronghold) else style.roof
                a,b,c,d,e = p(t,za),p(t,zb),p(u,zb,.058),p(u+.047,zc,.045),p(u,za,.058)
                m.face([a,b,c,d,e][::s],tile)
                m.face([p(t,za,-.042),p(u,za,-.017),p(u,zb,-.017),p(t,zb,-.042)][::s],m.post)
                for q,r in ((c,d),(d,e)):
                    m.face([q,r,(r[0],r[1]-.091,r[2]),(q[0],q[1]-.091,q[2])][::-s],tile,.65)
                m.rod(a,e,.045 if style in (swamp,stronghold) else .032,tile,5)
            # Purlins, verge caps and rear flashing.
            m.beam(p(t,z1),p(u,z1),.138,ridge)
            m.beam(p(t,z0),p(u,z0),.121,style.foot)
            m.beam(p(u,z0,-.069),p(u,z1,-.069),.083,m.post)
            m.rod(p(u,z1),p(u,z1+.104),.064,m.brass,7)
        for j in range(5):
            z = z0+(z1-z0)*j/5
            m.beam(p(.67,z,-.08),p(1,z,-.32),.091,m.timber)
            m.beam(p(1,z),p(1,z,-.387),.135,style.foot)
    m.rod((x,y+h+.044,z0),(x,y+h+.044,z1+.099),.112,ridge,9)


def _truss(style, x, z, y, half, rise):
    """Shouldered tie beam and ogee braces under the projecting front gable."""
    cloth, trim, _ = _LIVERY[style]
    m.box(x,y-.182,z,half*2,.183,.194,style.foot)
    for s in (-1,1):
        for i in range(5):
            t = i/5
            def brace(u):
                return x+half*s*(.9-u*.9), y-.043+rise*u**2*.91, z+.013
            m.beam(brace(t),brace(t+.2),.107,trim)
            m.beam(brace(t),(x+s*half*(1-t),y-.141,z),.072,m.timber)
            m.rod((brace(t)[0],y-.103,z+.081),(brace(t)[0],y-.103,z+.169),.06,trim,6)
    m.box(x,y-.277,z,.141,rise+.27,.151,m.post)
    m.rod((x,y+.184,z-.128),(x,y+.184,z+.102),.306,style.foot,12)
    m.rod((x,y+.184,z+.089),(x,y+.184,z+.139),.247,cloth,12)
    _wheel(x,y+.184,z+.159,.214,trim,{haven:8, stronghold:5, swamp:6, academy:9,
                                          sylvan:7, necropolis:4, inferno:3, dungeon:6}[style])


def _standard(style,x,z,y,h,r=.16):
    """A turned post, stepped plinth, socket and fluted capital."""
    cloth, trim, _ = _LIVERY[style]
    stone = style in (academy,necropolis,dungeon,inferno)
    material = style.wall if stone else m.post
    profile = ((0,1.22),(.08,1.32),(.11,1.07),(.19,.97),(.22,.74),(.63,.69),
               (.78,.79),(.81,.98),(.85,.89),(.94,1.27),(1,1.46))
    m.strip((x,y,z),(x,h,z),material,[(f,r*a) for f,a in profile],10)
    for t,radius in ((.09,1.38),(.21,1.06),(.79,1.04),(.94,1.39)):
        drum(x,z,y+(h-y)*t,.099,radius*r,trim if stone else m.iron,9)
    for i in range(8):
        u,v = x+r*.73*cos(i*tau/8), z+r*.73*sin(i*tau/8)
        m.rod((u,y+(h-y)*.205,v),(u,y+(h-y)*.815,v),r*.166,style.trim if stone else m.oak,5)
    drum(x,z,h-.078,.129,1.637*r,style.foot,8)


def _lantern(style,x,y,z,r):
    """A faceted glass lantern slung below a beam, with a cast metal basket."""
    with finish("Glow"):
        m.strip((x,y-2.63*r,z),(x,y-.69*r,z),style.light,
                [(0,r*.58),(.25,r),(.78,r),(1,r*.69)],8)
    for f in (-.7,-2.61):
        m.strip((x,y+f*r-.44*r,z),(x,y+f*r+.4*r,z),style.foot,
                [(0,r*.69),(.2,r*1.14),(.52,r*1.22),(1,.57*r)],8)
    for i in range(8):
        u,v = x+r*cos(i*tau/8), z+r*sin(i*tau/8)
        m.rod((u,y-.81*r,v),(u,y-2.45*r,v),.036,m.brass,5)
    drum(x,z,y-.59*r,.693*r,.237*r,m.iron,6)
    taper((x,y-2.83*r,z),(x,y-3.66*r,z),r*.631,.026,m.brass,7)


def _oriel(style,raised):
    # A lit dormer over the tavern. Sill projects beyond the main eaves,
    # leaving existing openings clear below. Steeper gables in the north.
    x,y,z,rise = {
        haven:(-.15,3.54,2.25,1.12), academy:(-.74,3.46,2.11,.98),
        necropolis:(.43,3.88,2.19,1.68), sylvan:(.46,3.21,2.06,1.31),
        inferno:(.29,3.59,2.11,1.19), stronghold:(-.19,3.11,2.21,.93),
        swamp:(-.28,3.61,2.21,1.27), dungeon:(-.47,3.59,2.22,1.77),
    }[style]
    y += 1.79 if raised else 0
    eave = y+1.348
    w = 1.293 if raised else 1.082
    m.box(x,y-.185,(z-.213)/2,w*2,1.484,z+.213,style.wall)
    m.box(x,y-.237,z-.578,2*w+.323,.211,1.659,style.foot)
    # Amber panes, lead cames and inset shutters.
    for i in range(3):
        u = x+w*.647*(i-1)
        m.box(u,y+.027,z,.6*w,1.157,.179,m.char)
        for j in range(2):
            for k in range(3):
                with finish("Glow"):
                    m.box(u+w*.243*(j-.5),y+.136+k*.318,z+.102,.21*w,.281,.051,style.light)
                m.beam((u+w*.243*(j-1),y+.126+k*.318,z+.146),
                       (u+w*.243*j,y+.413+k*.318,z+.146),.044,m.post)
        for sign in (-1,1):
            m.box(u+w*.271*sign,y+.09,z+.12,.068,1.06,.124,style.trim)
        for j in range(5):
            m.box(u+(j-2)*w*.116,y-.221,z+.209,w*.105,.195,.165,m.timber)
    for s in (-1,1):
        u = x+s*w
        _standard(style,u,z,y-.143,eave,.121)
        for i in range(5):
            v = z-.315-i*.403
            m.box(u,y-.079,v,.142,1.327,.095,m.post)
            for k in range(5):
                m.box(u,y+.031+k*.231,v-.193,.091,.202,.372,style.foot)
        m.beam((u,y-.17,z),(u,y-.782,z-1.071),.15,style.foot)
    _roof(style,x,.04,z+.339,eave,w+.283,rise,8,9 if raised or style == haven else 11)
    _glazing(style,x,y,z,w)
    _truss(style,x,z+.307,eave,w+.194,rise)


def _exchange(style, upgraded):
    # The merchants' clock-turret bridges the two stall roofs. Gilded dial
    # sits clear of the main hall, leaving the raised granary visible beyond.
    x,z = (1,-1.23) if style==haven else (.72,.979)
    y,top,n,bow = {
        haven:(2.84,5.08,8,.043), academy:(3.61,7.31,12,.311),
        sylvan:(3.27,7.146,8,-.157), necropolis:(3.42,6.736,8,-.109),
        inferno:(3.06,6.399,8,.182), dungeon:(3.79,7.62,8,-.151),
        swamp:(2.817,6.581,10,-.04), stronghold:(3.07,5.745,8,-.066)
    }[style]
    cloth, trim, _ = _LIVERY[style]
    eave = y+1.464
    drum(x,z,y-1.11,2.573,.889,style.wall,n)
    for f, r, dye in ((-.11,1.04,style.foot),(.01,.98,style.trim),(1.21,.984,style.foot),
                      (1.33,1.088,trim),(1.43,1.126,style.roof)):
        drum(x,z,y+f,.129,r,dye,n*2)
    for i in range(n):
        a,b = i*tau/n,(i+1)*tau/n
        def pos(angle,r,h):
            return x+r*cos(angle),h,z+r*sin(angle)
        u,_,v = pos(a,.871,y)
        _standard(style,u,v,y+.018,eave-.07,.112)
        for k in range(3):
            m.beam(pos(a,.884,y+.19+k*.36),pos(b,.884,y+.19+k*.36),.107,style.foot)
        # Overlapping slates turn up over the ribs. Dome on Academy, a needle
        # on Dungeon and a low-pitched cap where Haven's crane takes priority.
        def roof(angle,t,lip=0):
            r = 1.144*(1-t+bow*sin(t*tau/2))+.084+lip
            return pos(angle,r,eave+(top-eave-.231)*t)
        for j in range(5):
            lo,hi = j/5,(j+1)/5
            m.face([roof(a,lo,.039),roof(a,hi),roof(b,hi),roof(b,lo,.039)],style.roof)
            m.beam(roof(a,lo,.039),roof(b,lo,.039),.068,trim if j==0 else style.roof)
            m.rod(roof(a,lo),roof(a,hi),.051,trim if upgraded else style.foot,6)
    taper((x,top-.383,z),(x,top,z),.14,.029,trim,9)
    # Dial projecting over the street, with separate markers, hands and ring.
    yc = y+.714
    for v,r,dye in ((.727,.714,style.foot),(.954,.659,trim),(1.054,.594,cloth),(1.137,.499,m.char)):
        m.rod((x,yc,z+v),(x,yc,z+v+.233),r,dye,20)
    for i in range(12):
        def hand(a,r,v):
            return (x+cos(a)*r,yc+sin(a)*r,z+v)
        a = i*tau/12
        m.beam(hand(a,.32,1.391),hand(a,.456,1.391),.075,bone)
        m.rod(hand(a,.559,1.277),hand(a,.559,1.329),.054,trim,6)
    for a,r in ((.66,.431),(2.719,.34)):
        m.beam(hand(a,-.117,1.437),hand(a,r,1.437),.065,trim)
    m.rod((x,yc,z+1.338),(x,yc,z+1.522),.103,m.brass,8)
    for s in (-1,1):
        m.beam((x+s*.342,y-.251,z+.72),(x+s*.342,1.031,z+1.127),.127,style.foot)
        m.beam((x+s*.342,y-.923,z+.907),(x+s*.936,y-.116,z+.481),.14,m.post)
        _lantern(style,x+s*.84,y-.041,z+.551,.173)


def _loading_shed(style):
    # Lashed bales ride under a cantilevered weather roof on the left. The
    # offset ridge leaves the crane, road banner and cargo open to the right.
    x = -1.219
    y = 3.325
    h = {haven:1.123, sylvan:1.582, academy:1.294, necropolis:1.841,
         inferno:1.442, dungeon:1.963, stronghold:1.011, swamp:1.276}[style]
    _roof(style,x,-.32,2.282,y,1.638,h,8,11)
    _truss(style,x,2.307,y,1.461,h)
    for s in (-1,1):
        u = x+s*1.479
        _standard(style,u,2.384,.22,y,.139)
        m.beam((u,y-.81,2.376),(u,y,1.052),.153,m.timber)
        m.beam((u,y-.881,2.369),(u-s*.751,y-.083,2.37),.147,m.timber)
        for i in range(4):
            z = 2.141-i*.519
            m.beam((u,y-.239,z),(u-s*.61,y+h*.362,z),.131,m.post)
            m.beam((u,y-.148,z),(u,y-.148,z-.538),.173,m.post)
            m.rod((u,y-.149,z),(u+s*.123,y-.149,z),.081,m.brass,7)
        _lantern(style,u-s*.675,y-.103,2.314,.207)
    # Forged tyres, hub caps and wheel studs on the exposed wagon side.
    for u in (-1.71,.91):
        m.rod((u,.915,2.346),(u,.915,2.508),.219,style.foot,12)
        m.strip((u,.915,2.477),(u,.915,2.628),m.brass,
                [(0,.179),(.49,.192),(.63,.121),(1,.107)],10)
        for i in range(14):
            def rim(f,r,z):
                return u+r*cos(f*tau/14),.915+r*sin(f*tau/14),z
            m.beam(rim(i,.567,2.374),rim(i+1,.567,2.374),.084,m.iron)
            m.rod(rim(i,.567,2.378),rim(i,.567,2.464),.049,style.trim,6)


def _foundry(style):
    # Armour plates and wrought steel tracery on the hottest part of the flue.
    stacks = {
        haven: ((.81,-.72,7.23,.639),),
        academy: ((1.912,-1.23,7.638,.54),(1.059,-1.34,6.859,.366)),
        sylvan: ((-.691,-.934,5.97,.41),),
        necropolis: ((-2.116,-1.288,7.641,.616),),
        dungeon: ((1.931,-.791,6.632,.486),(-1.945,-.782,6.592,.463)),
        swamp: ((-1.851,-.963,6.336,.45),),
        inferno: ((-1.68,-.78,9.07,.549),(0,-.78,10.51,.549),(1.68,-.78,9.07,.549)),
        stronghold: ((-1.12,-1.226,5.25,.374),(1.12,-1.226,5.25,.374))
    }[style]
    cloth, trim, _ = _LIVERY[style]
    for x,z,h,r in stacks:
        n = {1:14,2:9,3:6}[len(stacks)]
        span = min(3.43,h*.31)
        def band(i,v,rho):
            a = tau*i/n
            return x+rho*r*cos(a), h-.717-span*v, z+rho*r*sin(a)
        for i in range(n):
            m.rod(band(i,0,1.077),band(i,1,1.173),.064,m.iron,7)
            for k in range(3):
                t=k/3
                p = band(i,t,1.086+.09*t)
                q = band(i+1,t,1.086+.09*t)
                v = band(i+.5,t+.279,1.229+.13*t)
                m.beam(p,q,.096,style.foot)
                for u in (p,q):
                    m.beam(u,v,.079,trim if k==0 else m.iron)
                m.rod(v,band(i+.5,t+.279,1.412+.13*t),.067,m.brass,6)
        for t in (0,1):
            m.strip(band(0,t,0),band(0,t-.11,0),style.foot,
                    [(0,r*1.217),(.23,r*1.316),(.71,r*1.268),(1,r*1.143)],12)
    # Half-roofs to shelter the two side workshops, flanking the open fire.
    y = {haven:3.26,academy:3.471,sylvan:3.087,swamp:3.373,
         dungeon:3.746,necropolis:3.358,inferno:3.614,stronghold:3.023}[style]
    for s in (-1,1):
        u = s*1.987
        h = .549+_LIVERY[style][2]*.578
        _roof(style,u,.412,1.931,y,.737,h,4,6)
        _truss(style,u,1.973,y,.677,h)
        _standard(style,s*2.628,1.877,.224,y,.132)
        m.beam((s*2.624,y-1.072,1.877),(s*2.394,y,.791),.168,m.post)
        m.beam((s*1.353,y-.154,1.97),(s*1.246,2.346,.923),.163,m.iron)
        _lantern(style,s*1.523,y-.187,1.877,.183)
        for i in range(7):
            # Shutters under the rake admit a draught through both side bays.
            q = (i-3)/3
            a = .276+h*(1-abs(q))*.57
            m.box(u+.164*(i-3),y-.047,1.842,.143,a,.076,style.foot)
            m.box(u+.164*(i-3),y-.016,1.889,.077,a-.081,.057,style.trim)



def _wing(style, x, y, z, s, h):
    """Folded pennon with faction-shaped tails, braid and a faceted clasp."""
    cloth, trim, rise = _LIVERY[style]
    edge = .441
    def point(t,u):
        fold = sin(t*tau*1.5)
        tail = 1 - abs(t-.5)*.51 if style in (academy,necropolis,dungeon) else .72+abs(t-.5)*.51
        return (x+s*edge*t, y-u*h*tail+.044*fold*u, z+.062*fold+.058*u)
    m.rod((x,y,z),(x+s*(edge+.084),y,z),.065,style.trim,8)
    m.rod((x+s*.466,y-.078,z),(x+s*.466,y+.078,z),.093,trim,7)
    for i in range(8):
        t,b = i/8,(i+1)/8
        for u,v,dye in ((0,.16,trim),(.16,.76,cloth),(.76,.87,trim),(.87,1,cloth)):
            panel = [point(t,u),point(t,v),point(b,v),point(b,u)]
            m.face(panel,dye)
            m.face(panel[::-1],dye,.58)
        m.beam(point(t,1),point(b,1),.047,trim)
        a,f,c = point(t,1)
        taper((a,f,c),(a,f-.094,c+.023),.036,.016,trim,5)


def _glazing(style,x,y,z,w):
    """Inlaid apron under the upper windows, carried on carved brackets."""
    cloth, trim, _ = _LIVERY[style]
    for s in (-1,1):
        a = x+w*s
        _wing(style,a,y+.822,z+.11,s,1.321)
        _lantern(style,a+s*.155,y-.118,z+.091,.181)
        for t in (0,.387,.794):
            u = x+w*(1-t)*s
            m.beam((u,y-.022,z+.174),(u,y-.81,z-.94),.146,m.post)
            m.beam((u,y-.204,z-.586),(u,y-.609,z-.72),.161,style.trim)
            for i in range(4):
                v = z+.177-i*.21
                m.box(u,y-.317-i*.128,v,.184,.198,.238,style.foot)
                m.rod((u,y-.234-i*.128,v+.094),(u,y-.234-i*.128,v+.16),.067,trim,6)
    for i in range(11):
        u = x+w*(i/5-1)
        m.strip((u,y-.211,z+.359),(u,y+.417,z+.359),style.foot,
                [(0,.082),(.18,.059),(.31,.094),(.44,.082),(.55,.043),(.81,.057),(1,.089)],7)
        drum(u,z+.359,y+.062,.091,.102,trim,7)
        m.rod((u,y+.147,z+.419),(u,y+.147,z+.47),.061,m.brass,6)
    for h in (-.166,.379):
        m.box(x,y+h,z+.314,w*2+.201,.104,.207,style.trim)
    # Leaded fanlight beneath the gable, with projecting eave consoles.
    for i in range(15):
        u = x+(i-7)*w/7
        a = abs(i-7)/7
        m.box(u,y+1.231,z,.145*w,1.01-.791*a,.201,style.foot)
        m.box(u,y+1.374,z+.087,.118*w,.79-.641*a,.077,style.wall)
    for i in range(7):
        u = x+w*(i/3-1)
        m.beam((u,y+1.046,z+.009),(u,y+1.243,z+.32),.127,m.timber)
        m.rod((u,y+1.196,z+.287),(u,y+1.196,z+.453),.079,trim,7)


def _brackets(style, x, h, z, s):
    """Forged weather bracket with a curled knee and a rising crest."""
    cloth, trim, rise = _LIVERY[style]
    m.beam((x,h-1.117,z),(x,h-.055,z),.134,m.iron)
    m.beam((x,h-.072,z),(x+s*.813,h-.072,z),.122,style.foot)
    for i in range(7):
        def p(j):
            a = tau*j/28
            return x+s*.77*(1-cos(a)),h-.919+.853*sin(a),z
        m.beam(p(i),p(i+1),.124,style.foot)
        u,y,v = p(i)
        m.rod((u,y,v),(u,y,v+.101),.053,trim,7)
    _wheel(x+s*.241,h-.271,z,.144,trim,6)
    taper((x,h-.132,z),(x,h+.363*rise,z),.147,.021,trim,7)


def _stalls(style):
    centre, z = (1,-.12) if style==haven else (.72,2.09)
    for s in (-1,1):
        x = centre+s*1.521
        y = {haven:2.58, academy:3.35, necropolis:2.873, inferno:2.751, dungeon:3.47,
             sylvan:2.734+.31*s, stronghold:2.41, swamp:2.49-.163*s}[style]
        _wing(style,x+s*1.191,y-.104,z+.083,-s,1.107)
        for t in (-1,1):
            u = x+t*1.195
            _brackets(style,u,y,z+.205,-t)
            m.beam((u,y-.763,z+.196),(u,y-.359,z-.402),.151,m.post)
            # Faceted bronze cuffs secure both ends of the stringer.
            m.strip((u,y-.215,z-.217),(u,y-.215,z+.252),style.trim,
                    [(0,.125),(.42,.148),(.63,.128),(.88,.16),(1,.108)],8)
        m.box(x,y-.07,z+.21,2.528,.116,.139,style.trim)
        for j in range(7):
            u = x+(j-3)*.295
            m.box(u,y-.139,z+.227,.23,.139,.174,style.foot)
            m.rod((u,y-.073,z+.31),(u,y-.073,z+.407),.066,m.brass,7)


def _wagon_details(style):
    # Side rails are mortised into the main house beneath the loading hood.
    for s in (-1,1):
        u = -1.219+s*1.479
        _brackets(style,u,3.141,2.444,-s)
        _wing(style,u,3.062,2.487,-s,.783)
        _standard(style,u,.14,.275,3.315,.153)
        m.beam((u,2.204,.14),(u,3.197,1.187),.144,m.post)
        for j in range(3):
            m.beam((u,3.081,.41+.644*j),(u,3.265,.79+.644*j),.141,m.timber)
    for i in range(8):
        x = -2.656+i*.415
        m.box(x,3.108,2.326,.203,.134,.192,style.trim)
        m.rod((x,3.161,2.41),(x,3.161,2.493),.064,m.brass,6)


def _ironwork(style):
    # Patterned side plates, supported at the foot of the two forge bays.
    for s in (-1,1):
        y = {haven:3.26,academy:3.471,sylvan:3.087,swamp:3.373,
             dungeon:3.746,necropolis:3.358,inferno:3.614,stronghold:3.023}[style]
        x = 2.628*s
        _brackets(style,x,y-.109,2.046,-s)
        _wing(style,x,y-.309,2.081,-s,1.169)
        for i in range(4):
            h = .46+i*.381
            m.box(x,h,2.043,.238,.327,.088,style.foot)
            m.rod((x,h+.191,2.084),(x,h+.191,2.179),.097,m.brass,7)


def draw(town, plot, level, room):
    style = STYLES[town]
    if plot == "marketplace":
        _market(style, level > 1, room)
        _exchange(style, level > 1)
        _stalls(style)
    elif plot == "tavern":
        _inn(style, level > 1, room)
        _oriel(style, level > 1)
    elif plot == "blacksmith":
        _smith(style, room)
        _foundry(style)
        if style != inferno:
            _ironwork(style)
    elif plot == "caravan":
        _caravan(style, room)
        _loading_shed(style)
        _wagon_details(style)
