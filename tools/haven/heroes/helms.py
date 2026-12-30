"""Forged helmets. Measurements are millimetres from the local eye plane."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, DARK, EDGE, GOLD, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import band, cord, lens
from wings import sample


STEEL = '646877'
RIM = 'bbc0ca'
SHADE = '303039'


def _hinges(m, h, x, y, z, tone, trim):
    for s in SIDES:
        p = .001*v(x, y, z*s)
        d = s*Z
        m.loft(h, tone, [(p+.001*t*d, .001*r, .001*r, paint) for t, r, paint in (
            (-6, 14, SHADE), (0, 14, SHADE), (1, 13, trim), (3, 12, trim),
            (4, 10, tone), (4.5, 6, DARK), (5, 5, trim), (7, 3, trim))],
            20, METAL, d, X)


def cap(m, h, tone, trim):
    """Open parade helmet with a swept brow, a flared nape and hinged cheek plates."""
    n = 64
    start = len(m.xyz)
    for j, (y, rx, rz, bend, paint) in enumerate((
            (9, 79, 63, 1, SHADE), (9, 85, 69, 1, trim), (11, 86, 70, 1, trim),
            (14, 86, 70, 1, tone), (16, 85, 69, 1, SHADE), (17, 83, 68, 1, tone),
            (21, 83, 68, .94, tone), (24, 84, 69, .88, trim), (25, 82, 68, .86, tone),
            (37, 79, 66, .72, tone), (52, 73, 62, .5, tone), (65, 64, 54, .3, tone),
            (76, 51, 44, .1, tone), (83, 37, 33, 0, tone), (88, 21, 18, 0, tone),
            (90, 8, 7, 0, tone))):
        for i in range(n):
            a = tau*i/n
            u = cos(a)
            arc = 14*u - 34*max(0, -u)**.72 - 9*max(0, u)**12
            m.point(h, .001*v(-10+rx*u, y+bend*arc, -rz*sin(a)), paint, METAL)
        if j:
            m.join(start+n*(j-1), n)
    top = m.point(h, v(-.01, .091), tone, METAL)
    for i in range(n):
        m.tris.append((top, top-n+i, top-n+(i+1) % n))
    # A raised medial seam follows the crown round to the flared nape.
    spine=[m.xyz[start+n*k] for k in range(7,16)]
    spine+=[m.xyz[top]]+[m.xyz[start+n*k+n//2] for k in range(15,3,-1)]
    cord(m,h,tone,spine,.0025,METAL,9,2,trim)
    brow=m.xyz[start+7*n:start+8*n]
    cord(m,h,trim,brow+[brow[0]],.00125,METAL,7,2)
    for s in SIDES:
        # Flange follows the lower jaw. A narrow rolled edge picks up the light.
        rings = [(-55, 24, 50, 5, 3, trim), (-51, 17, 53, 14, 4, trim),
                 (-42, 0, 55, 32, 7, tone), (-35, -7, 57, 39, 8, tone),
                 (-27, -10, 58, 42, 9, tone), (-21, -10, 59, 39, 9, tone),
                 (-12, -9, 59, 33, 10, tone), (1, -8, 60, 34, 11, tone),
                 (12, -8, 60, 32, 9, tone), (25, -9, 55, 25, 7, SHADE)]
        m.loft(h, tone, [(.001*v(x, y, s*z), rx*.001, rz*.001, paint)
                         for y, x, z, rx, rz, paint in rings], 24, METAL, smooth=2)
        path = [.001*v(x+.9*rx, y, s*(z+.45*rz)) for y, x, z, rx, rz, _ in rings[:-1]]
        cord(m, h, trim, path, .00155, METAL, 7)
        for x, y, z in ((20,-38,61), (17,-22,65), (-29,-29,66)):
            lens(m, h, trim, .001*v(x,y,z*s), s*Z, .0022,.0022,.0016, METAL, sides=8)
    _hinges(m, h, -8, 4, 72, tone, trim)


def _blade(m, h, start, axis, across, profile, tone, trim):
    """Stamped metal vanes, with a folded central rib and chamfered margins."""
    normal = np.cross(axis, across)
    section = ((1,0,trim), (.89,.42,trim), (.78,.46,tone), (.12,.8,tone),
               (0,1.1,trim), (-.12,.8,tone), (-.78,.46,tone), (-.89,.42,trim),
               (-1,0,trim), (-.84,-.45,tone), (0,-.8,tone), (.84,-.45,tone))
    n = len(section)
    for i, (t, bend, width, height) in enumerate(profile):
        p = start + .001*(axis*t + across*bend)
        a = len(m.xyz)
        for x, z, paint in section:
            m.point(h, p+.001*(across*width*x + normal*height*z), paint, METAL)
        if i:
            m.join(a-n, n)
    for j in range(1, n-1):
        m.tris.append((a, a+j, a+j+1))


def winged(m, h):
    cap(m, h, STEEL, RIM)
    for s in SIDES:
        for i in range(4):
            a = -.11 + .195*i
            d = unit(v(-cos(a), sin(a), (.43-.067*i)*s))
            w = v(sin(a), cos(a))
            root = .001*v(-7, 1+i*3, s*(72+i*2))
            length = 62+25*i
            profile = [(length*t, bend*(1+i*.24), width, depth)
                       for t,bend,width,depth in (
                           (0,0,5,3),(.15,4,11,5),(.32,5,14,6),(.54,4,13,5),
                           (.73,3,10,4),(.85,5,7,3),(.94,9,4,2),(1,14,.6,.5))]
            _blade(m, h, root, d, w, profile, '8e94a1', 'e0e1e6')
            cord(m,h,'585765',[root+.001*(d*t+w*bend+Z*s*z)
                 for t,bend,width,z in profile],.0013,METAL,7,2,RIM)
    _hinges(m, h, -10, 5, 81, STEEL, RIM)
    n = unit(X+.38*Y)
    m.sun(h, v(.071,.037), n, .028, rays=9)
    lens(m, h, GOLD, v(.077,.04), n, .012,.012,.007, METAL)


def _crest(m, h):
    hub = v(-.063,.068)
    # A shallow repoussé sun rises from the helmet. Its radiating flutes
    # catch light between the rays rather than presenting a flat gold coin.
    m.tube(h, GOLD, hub-.006*Z, hub+.006*Z, .052,.052, 40, METAL)
    for s in SIDES:
        p = hub+.007*s*Z
        band(m, h, EDGE, p, Z, .05,.0028, count=40)
        lens(m, h, 'cf852a', p, s*Z, .046,.046,.023, METAL)
        for i in range(12):
            a = -.65+3.36*i/11
            d = Y*sin(a)-X*cos(a)
            path = [p+r*d+z*s*Z for r,z in ((.015,.022),(.031,.017),(.049,0))]
            cord(m,h,GOLD,path,[.001,.0035,.004],METAL,7,3,EDGE)
    for i in range(12):
        a = -.65+3.36*i/11
        d = Y*sin(a)-X*cos(a)
        w = Y*cos(a)+X*sin(a)
        _blade(m, h, hub, d, w, [
            (46,0,6,5),(62,0,9,6),(78,4,10,6),(86,6,10,5),(94,4,9,5),
            (103,-2,8,4),(109,-4,7,4),(116,-4,5,3),(123,-1,3,2),(131,6,.6,.7)],
            'd48a24', EDGE)


def _champion_surface(a,y):
    # The sides turn inward below the cheek. The peak overhangs the oculars.
    c = cos(a)
    f = max(0.,c)
    radius = np.interp(y,(-56,-39,-18,-6,9,13,26,38,47),(65,72,78,81,84,86,81,75,68))
    width = np.interp(y,(-56,-40,-20,0,20,47),(52,59,65,68,67,62))
    taper = 1.-min(1.,abs(a)/1.62)
    x = -12 + radius*c + 14*f**12 + 6*taper
    z = -width*sin(a)*(1-.09*f**3)
    dy = -9*f**2 + (1.-f)*(max(0.,-y)*.38-max(0.,y)*.67)
    dy -= max(0.,-y)*.21*f**2
    return .001*v(x,y+dy,z)


def _pierced_panel(m,h,a,b,y0,y1):
    """Punch a recessed breath port through the curved cheek of the visor."""
    angles = np.arange(16)*tau/16
    xmid,ymid = (a+b)*.5,(y0+y1)*.5
    p = _champion_surface(xmid,ymid)
    normal = unit(np.cross(_champion_surface(b,ymid)-p,_champion_surface(xmid,y1)-p))
    for j,(scale,depth,tone) in enumerate((
            (0.,0.,STEEL),(1.2,.12,STEEL),(1.04,.34,RIM),
            (.91,.05,DARK),(.83,-2.8,'15151b'),(.72,-4.,'070709'))):
        first = len(m.xyz)
        for t in angles:
            u,w = cos(t),sin(t)
            q = max(abs(u),abs(w))
            dx = .049*scale if j else (b-a)*.5/q
            dy = 3.64*scale if j else (y1-y0)*.5/q
            m.point(h,_champion_surface(xmid+u*dx,ymid+w*dy)+.001*depth*normal,tone,METAL)
        if j:
            m.join(first-16,16)
    for i in range(1,15):
        m.tris.append((first,first+i,first+i+1))


def solar_visor(m,h):
    """Close-fitting armet with a pivoting upper visor and pierced bevor."""
    # A narrow waist above the gorget, rounded occiput and overlapping nape.
    m.loft(h,STEEL,[(.001*v(x,y),rx*.001,rz*.001,tone)
           for x,y,rx,rz,tone in (
        (-7,-107,57,51,DARK),(-8,-98,61,55,STEEL),(-9,-94,64,59,RIM),
        (-9,-91,63,58,STEEL),(-9,-84,57,52,SHADE),(-10,-77,56,51,STEEL),
        (-11,-73,65,54,RIM),(-14,-69,64,55,STEEL),(-14,-58,61,53,SHADE),
        (-17,-49,66,54,STEEL),(-21,-47,71,57,RIM),(-20,-44,70,57,STEEL),
        (-17,-31,68,55,SHADE),(-14,-14,69,59,SHADE),(-12,10,71,61,SHADE),
        (-14,28,73,64,STEEL),(-14,45,68,60,STEEL),(-17,58,62,54,STEEL),
        (-19,70,52,47,STEEL),(-19,80,40,36,STEEL),(-19,87,26,22,STEEL),
        (-19,90,10,8,STEEL),(-19,91,3,3,STEEL))],48,METAL,smooth=3)
    a = np.linspace(-1.6,1.6,81)
    rows = [(-56,0,SHADE),(-54,2,RIM),(-52,2,STEEL),(-49,0,STEEL),
            (-43,0,STEEL),(-37,0,STEEL),(-31,0,STEEL),(-25,0,STEEL),
            (-19,0,STEEL),(-13,0,STEEL),(-8,0,STEEL),(-5,1.2,RIM),
            (-3,.3,DARK),(-2,-5,'100f13'),(6,-5,'0b0c11'),(7,0,DARK),
            (9,2,RIM),(12,2,STEEL),(14,0,STEEL),(18,0,STEEL),
            (24,0,STEEL),(30,0,STEEL),(36,0,STEEL),(41,0,STEEL),
            (43,0,SHADE),(45,1.2,RIM),(47,0,STEEL)]
    # At the outer ends of the eye slits the visor blends into the pivots.
    # A narrow nasal bridge protects the middle of the opening.
    grid = []
    for y,offset,tone in rows:
        section = []
        for i,alpha in enumerate(a):
            if -49<y<-13 and 4<abs(i-40)<20:
                # The punched inserts below supply these vertices.
                section.append(None)
                continue
            p = _champion_surface(alpha,y)
            recess = np.clip((1.28-abs(alpha))/.27,0,1)*min(1.,abs(alpha)/.089)
            if offset < 0:
                offset_mm = offset*recess
                paint = tone if recess>.1 else STEEL
            else:
                offset_mm,paint = offset,tone
            section.append(m.point(h,p+offset_mm*.001*v(cos(alpha),0,-sin(alpha)),paint,METAL))
        grid.append(section)
    for j in range(len(rows)-1):
        for i in range(80):
            if 3<=j<9 and 4<=abs(i-39.5)<20:
                continue
            u,w = grid[j][i:i+2]
            b,c = grid[j+1][i:i+2]
            m.tris.extend([(u,w,b),(w,c,b)])
    for s in SIDES:
        for i in range(4):
            a0 = .16+.16*i
            for y in (-49,-37,-25):
                _pierced_panel(m,h,*sorted((s*a0,s*(a0+.16))),y,y+12)
        # Riveted hinge arms overlap the lower plate, just behind the slit.
        _flute(m,h,s,[(-31,-39,50),(-19,-26,61),(-14,2,69),(-14,27,64),
                      (-27,55,53),(-54,63,38)],[7,10,13,11,7,1],STEEL,RIM)
        for y in (-23,23):
            lens(m,h,RIM,v(-.015,.001*y,.065*s),s*Z,.0032,.0032,.0032,METAL)
        for t in (.15,.45,.75,1.05):
            p = _champion_surface(t*s,37)
            lens(m,h,RIM,p,unit(v(cos(t),.4,-s*sin(t))),.0023,.0023,.002,METAL)
    _hinges(m,h,-13,1,73,STEEL,RIM)
    for k in (1,11,16,25):
        cord(m,h,STEEL,[m.xyz[i] for i in grid[k]],.00155,METAL,8,1,RIM)
    cord(m,h,STEEL,[m.xyz[grid[j][40]] for j in range(len(grid))],.0023,METAL,10,2,RIM)
    _crest(m,h)


def _flute(m,h,s,points,widths,body,trim,depth=.61):
    """Convex steel ridge. The edges sink into the shell on either side."""
    path = [.001*v(x,y,z*s) for x,y,z in points]
    profile = ((1,.09,trim),(.94,.28,trim),(.81,.31,body),(.68,.255,SHADE),
               (.57,.36,body),(.18,.87,body),(0,1.08,trim),(-.22,.82,body),
               (-.62,.39,body),(-.755,.28,SHADE),(-.85,.29,body),(-.96,.28,trim),
               (-1,.08,trim),(-.97,-.18,SHADE),(-.85,-.58,body),
               (0,-.93,body),(.85,-.58,body),(.97,-.18,SHADE))
    for t in np.linspace(0,1,25):
        p = sample(path,t)
        tangent = unit(sample(path,min(1,t+.005))-sample(path,max(0,t-.005)))
        across = unit(np.cross(Z*s+.18*X,tangent))
        normal = np.cross(tangent,across)
        w = max(.0012,sample(widths,t)*.001)
        a = len(m.xyz)
        for u,relief,tint in profile:
            m.point(h,p+w*(u*across+depth*relief*normal),tint,METAL)
        if t:
            m.join(a-len(profile),len(profile))
        if t==0 or t==1:
            for i in range(1,len(profile)-1):
                m.tris.append((a,a+i,a+i+1) if t else (a,a+i+1,a+i))


def _stone(m,h,p,metal,gem,r):
    """A faceted lozenge in a raised four-sided bezel."""
    m.loft(h,metal,[(p+x*r*X,ry*r,rz*r,c) for x,ry,rz,c in [
        (-.39,1.1,.69,SHADE),(.01,1.29,.87,metal),(.24,1.1,.76,metal),
        (.23,.92,.62,SHADE),(.38,.86,.54,gem),(.65,.37,.26,gem)]],4,METAL,X,Y)


def raider(m,h,woman):
    dark, silver = '3b3347','bbafab'
    cap(m,h,dark,silver)
    for s in SIDES:
        # Sweep a chased rim upwards from the brow into the plume socket.
        cord(m,h,silver,[v(.068,.038,.009*s),v(.048,.059,.03*s),
             v(.019,.074,.035*s),v(-.007,.085,.026*s),v(-.034,.083,.012*s)],
             [.0007,.002,.003,.002,.0004],METAL,9,5)
        _flute(m,h,s,[(78,9,0),(66,28,34),(39,37,56),(1,26,68),(-57,36,64),(-83,51,55)],
               [3,9,12,10,7,1],dark,silver)
        _flute(m,h,s,[(74,34,2),(57,50,27),(14,65,41),(-27,77,32),(-48,95,24)],
               [4,8,9,6,.4],dark,silver)
        if not woman:
            # Thickened jaw hinge covers the gap between the downward flange
            # and lames behind the ear when the rider turns toward the camera.
            m.loft(h,dark,[(.001*v(x,y,z*s),w*.001,d*.001,c) for x,y,z,w,d,c in (
                (17,-69,50,5,4,silver),(6,-58,54,18,8,dark),(-19,-46,57,38,10,dark),
                (-24,-33,56,47,13,dark),(-18,-16,57,39,12,dark),(-9,2,59,32,12,dark),
                (-12,14,59,31,9,dark))],24,METAL,smooth=3)
            _flute(m,h,s,[(22,-69,50),(20,-34,67),(28,0,69),(5,14,77),
                          (-43,12,76),(-93,25,61)], [3,10,9,14,12,2],dark,silver)
            for j in range(2):
                _flute(m,h,s,[(23,-54+17*j,59),(-11,-43+18*j,69),
                        (-55,-39+17*j,63),(-87,-41+24*j,43)],
                       [3,10,11,2],dark,silver)
        else:
            for i in range(3):
                p = v(.015-.011*i,.034+.003*i,.068*s)
                lens(m,h,silver,p,s*Z,.0024,.0024,.003,METAL)
    _stone(m,h,v(.077,.035),silver,'8d35b1',.012 if woman else .017)


def infernal(m,h,woman):
    dark, steel = '24202d','88838e'
    cap(m,h,dark,steel)
    for s in SIDES:
        # Back-swept hooks. The curves turn upwards at the ends instead of
        # carrying the whole width up to the point.
        for j in range(3):
            path=[(72-14*j,13+17*j,24),(34-9*j,26+19*j,56-5*j),
                  (-2-7*j,25+23*j,72-7*j),(-63-13*j,23+30*j,78-6*j),
                  (-91-19*j,39+30*j,79-7*j),(-104-20*j,65+36*j,79-8*j),
                  (-101-21*j,78+39*j,78-9*j)]
            if not woman:
                # Break the parallel comb into horns of alternating reach.
                path[3:]=[
                    [(-47,24,81),(-71,28,88),(-93,44,92),(-104,67,86)],
                    [(-38,64,78),(-69,73,81),(-94,107,79),(-83,144,74)],
                    [(-47,97,51),(-59,126,49),(-84,144,46),(-92,172,44)],
                ][j]
            _flute(m,h,s,path,[4,13,22,17,13,7,1],dark,steel,.76)
        _flute(m,h,s,[(81,12,0),(67,32,33),(21,54,57),(-6,78,50),(-32,122,46)],
               [3,10,11,9,.5],dark,steel)
        _flute(m,h,s,[(22,-58,55),(17,-19,69),(5,3,79),(-43,8,83),(-74,24,80)],
               [3,12,14,12,2],dark,steel)
        _flute(m,h,s,[(69,29,12),(50,47,28),(22,74,36),(-31,92,28),(-73,116,29)],
               [2,8,13,12,1],dark,steel)
        cord(m,h,'bf2014',[v(.078,.021),v(.065,.037,.036*s),v(.029,.05,.06*s),
             v(.008,.066,.059*s)],[.0005,.0029,.002,.0003],LIGHT,9,4)
    if woman:
        return
    # Interlocking neck guard continues the back of the helmet to the gorget.
    m.loft(h,dark,[(v(-.009,y),rx,rz,c) for y,rx,rz,c in (
        (-.112,.067,.059,dark),(-.105,.073,.065,steel),(-.102,.074,.064,dark),
        (-.084,.065,.057,dark),(-.081,.068,.061,steel),(-.075,.069,.061,dark),
        (-.06,.067,.057,dark),(-.058,.071,.061,steel),(-.055,.071,.06,dark),
        (-.025,.068,.058,dark))],36,METAL,smooth=2)
    m.loft(h,dark,[(v(x,y),rx,rz) for x,y,rx,rz in (
        (.065,-.092,.014,.009),(.033,-.059,.057,.046),(.009,-.028,.081,.066),
        (0,.01,.088,.074),(-.008,.032,.084,.063))],44,METAL,smooth=4)
    for s in SIDES:
        for i in range(3):
            _flute(m,h,s,[(80,-82+17*i,6),(69,-54+15*i,35),
                   (42,-43+17*i,57),(14,-34+17*i,73),(-31,-22+19*i,80)],
                   [3,10,16,14,2],dark,steel,.81)
        _flute(m,h,s,[(77,-83,9),(83,-46,27),(77,-19,44),(53,1,65),
                       (15,2,72)], [2,7,9,8,2],dark,steel)
        _flute(m,h,s,[(92,-12,1),(82,5,36),(51,21,63),(-6,27,83),(-58,48,81)],
               [2,8,13,14,.5],dark,'a7a3aa')
        cord(m,h,'fb2912',[v(.091,-.013,.005*s),v(.084,-.002,.031*s),
             v(.073,.007,.048*s),v(.058,.014,.058*s)],[.001,.005,.003,.0004],LIGHT,12,4,'ff9c36')
    cord(m,h,dark,[v(.077,-.093),v(.093,-.055),v(.093,-.008),v(.073,.043),
         v(.025,.088)],[.001,.005,.007,.007,.0008],METAL,10,5,'bcb4b8')


def gothic(m,h,tone,r,y,mage=False):
    """Joined, arch-cut coronet. The lower rail follows the temple and brow."""
    count = 9
    divisions = count*18
    trim = 'b8aba0'
    base = v(-.008,y-.014)
    # Size the coronet to the oval brow. The metal sits slightly lower at
    # the temples and reaches a point over the eyes.
    rz = r*(.858 if mage else .927)
    def foot(a):
        u = cos(a)
        return base+v(r*u,.009*u-.011*max(0.,u)**16,-rz*sin(a))
    def height(a):
        return .046+.010*cos(count*a*.5)+.011*cos(a)**7
    for k,(t,offset,paint) in enumerate((
            (0,-.007,SHADE),(0,.001,trim),(.055,.002,trim),(.12,0,tone),
            (.27,.001,tone),(.69,.002,tone),(.89,.003,SHADE),(1,.004,trim),
            (1,-.002,trim),(.80,-.004,tone),(.04,-.006,SHADE),(0,-.007,SHADE))):
        start = len(m.xyz)
        for i in range(divisions):
            a = tau*i/divisions
            u = cos(a)
            spike = 1.-abs(sin(.5*count*a))**.61
            rise = .019+height(a)*spike
            d = X*u-Z*sin(a)
            radial = offset+.115*rise*t*t
            m.point(h,foot(a)+radial*d+(rise*t-.008)*Y,paint,METAL)
        if k:
            m.join(start-divisions,divisions)
    for i in range(count):
        a = tau*i/count
        d = X*cos(a)-Z*sin(a)
        p = foot(a)+.002*d
        size = height(a)
        _finial(m,h,p,d,size,tone,trim)
        q = a+.5*tau/count
        lens(m,h,'a89785',foot(q)+.002*Y+.003*v(cos(q),0,-sin(q)),v(cos(q),0,-sin(q)),
             .0025,.0025,.0023,METAL)
    if not mage:
        _stone(m,h,foot(0)+.006*X+.006*Y,trim,'871617',.011)


def _finial(m,h,p,d,size,tone,trim):
    """Concave spear point and swept shoulders with a raised central facet."""
    m.loft(h,tone,[(p+t*size*Y+dr*d,width,depth,c)
           for t,width,depth,dr,c in [
               (.06,.006,.003,0,tone),(.24,.007,.004,.002,tone),
               (.43,.005,.005,.004,trim),(.54,.012,.006,.004,tone),
               (.56,.012,.006,.004,trim),(.73,.006,.005,.005,tone),
               (1.22,.0007,.0007,.009,trim)]],6,METAL,Y,np.cross(Y,d))


def death_guard(m,h,skull=False):
    """A low blackened coif under the crown, with articulated temple guards."""
    iron,edge = '49454c','aba096'
    if skull:
        m.loft(h,iron,[(v(-.013,y),rx,rz,c) for y,rx,rz,c in (
            (.031,.091,.083,SHADE),(.044,.094,.084,iron),(.065,.092,.081,iron),
            (.087,.083,.073,iron),(.106,.066,.059,iron),(.121,.042,.035,iron),
            (.126,.009,.009,SHADE))],44,METAL,smooth=3)
    else:
        cap(m,h,iron,edge)
    for s in SIDES:
        if skull:
            path = [(13,-92,71),(15,-55,74),(14,-19,84),(30,14,86),(51,33,69)]
            m.loft(h,iron,[(.001*v(x,y,z*s),w,.012) for x,y,z,w in (
                (-2,-92,62,.02),(-22,-67,66,.043),(-31,-24,67,.052),
                (-23,11,73,.059),(-8,38,72,.067),(-8,57,65,.066))],24,METAL,smooth=3)
        else:
            path = [(31,-66,48),(19,-36,63),(20,-8,69),(34,12,65),(58,23,46)]
        _flute(m,h,s,path,[2,7,10,9,1],iron,edge,.76)
        for i in range(2):
            z = 84 if skull else 69
            _flute(m,h,s,[(25,-38+23*i,z-4),(-4,-21+23*i,z+3),
                   (-37,-17+23*i,z),(-75,-44+23*i,z-20)],
                   [.7,7,9,1],iron,edge,.77)


def reliquary(m,h):
    """Seat the eight arch feet on a turned bronze rail over a dark steel liner."""
    from roster.necro_faces import crown_helm
    c = -.014*X
    crown_helm(m,h,v(0,0))
    m.loft(h,'54454a',[(c+y*Y,rx,rz,tone) for y,rx,rz,tone in (
        (.053,.103,.098,SHADE),(.057,.118,.118,'915830'),
        (.06,.12,.12,'deae69'),(.063,.119,.119,'a87847'),
        (.066,.113,.113,'996231'),(.069,.111,.103,'463942'),
        (.091,.105,.097,'54454a'),(.116,.091,.083,'493b42'),
        (.138,.067,.062,'483a40'),(.149,.038,.036,'584a53'),
        (.153,.009,.009,'453640'))],52,METAL,smooth=2)
    for i in range(8):
        a = tau*(i+.5)/8
        d = X*cos(a)+Z*sin(a)
        path = [c+y*Y+r*d for y,r in ((.064,.108),(.098,.099),(.13,.075),
                                       (.149,.037),(.153,.007))]
        cord(m,h,'9a6f41',path,[.002,.003,.003,.002,.001],METAL,9,5,'cfad78')


def _ram(m,h,s):
    """Turned horn with growth rings, from the temple to the trailing tip."""
    line = [.001*v(x,y,z*s) for x,y,z in [
        (-24,72,52),(-55,83,85),(-103,76,108),(-131,43,114),
        (-134,4,117),(-110,-14,116),(-92,2,111),(-106,18,108)]]
    widths = [19,26,23,18,13,9,5,.25]
    for j in range(97):
        t = j/96
        p = sample(line,t)
        axis = unit(sample(line,min(1,t+.005))-sample(line,max(0,t-.005)))
        up = unit(np.cross(axis,s*Z))
        normal = np.cross(axis,up)
        r = .001*sample(widths,t)*(1+.036*cos(tau*t*16))
        start = len(m.xyz)
        for i in range(20):
            a = tau*i/20
            shade=.81+.32*cos(tau*t*16+.66*sin(a))+.15*cos(9*a+11*t)
            m.point(h,p+r*(cos(a)*up+sin(a)*normal),colour('75543d')*shade,14)
        if j:
            m.join(start-20,20)


def shaman(m,h,woman):
    """Split bone brow over rawhide. The boar tusks and ram horns sit low."""
    ivory, leather = 'd5b68f','5f3827'
    m.loft(h,leather,[(.001*v(-9,y),.001*rx,.001*rz,c) for y,rx,rz,c in (
        (16,83,70,'392621'),(21,88,75,leather),(29,87,75,'a37350'),
        (36,86,74,leather),(59,73,65,'855336'),(79,57,51,leather),
        (89,32,28,'714936'),(94,10,9,leather))],36,7,smooth=3)
    shell=len(m.xyz)
    m.loft(h,ivory,[(.001*v(x,y),.001*rx,.001*rz,c) for x,y,rx,rz,c in (
        (72,9,9,7,'97714e'),(70,20,16,19,ivory),(56,36,28,44,ivory),
        (31,56,48,62,'bc9570'),(12,76,52,61,ivory),
        (2,89,44,43,'deb98b'),(-5,101,17,14,ivory))],56,14,smooth=6)
    for i in range(shell,len(m.xyz)):
        x,y,z=m.xyz[i]
        line=abs(z)-.021-.012*sin(y*60+.36*sin(190*x))
        trench=np.exp(-(line/.0036)**2)
        ridge=np.exp(-((line+.007)/.006)**2)
        mottling=.075*sin(827*x+152*y)*cos(396*z+28*x)+.07*sin(217*x+106*z)
        channel=np.exp(-((z+.001*sin(x*210))/.003)**2)
        relief=.004*ridge-.003*trench+.007*mottling-.0017*channel
        m.xyz[i]+=relief*v(.7,.74,12*z)
        m.colours[i]*=.88-.51*trench+.21*ridge+mottling-.29*channel
    for s in SIDES:
        line = [v(.079,.018),v(.067,.029,.031*s),v(.038,.029,.061*s),
                v(.005,.017,.076*s),v(-.049,.016,.067*s)]
        cord(m,h,'be9669',line,[.005,.009,.012,.014,.006],14,14,5,'f4d8b1')
        cord(m,h,leather,[p-.008*Y for p in line],[.002,.005,.006,.007,.003],7,10,5)
        # Set the ochre chevrons directly into the sculpted brow rings.
        for j in range(3):
            path=[m.xyz[shell+56*(11+5*j+k//2)+(-s*k)%56]+.0007*(X+Y)
                  for k in range(7)]
            cord(m,h,'874632',path,[.0015,.002,.0026,.0023,.0018,.0012,.0004],14,8,2)
        if woman:
            _ram(m,h,s)
            d = unit(.44*X+s*Z)
            point = v(.039,.057,.061*s)
            lens(m,h,'563524',point,d,.015,.009,.006,14)
            band(m,h,ivory,point+.004*d,d,.011,.003,14,32,.017)
            cord(m,h,ivory,[point-.016*Y,v(.015,.02,.08*s),v(-.015,.014,.081*s),
                 v(-.052,-.015,.065*s)],[.006,.009,.008,.001],14,12,4)
        else:
            horn = [v(-.011,.037,.054*s),v(-.012,.035,.092*s),
                    v(-.017,.049,.119*s),v(-.019,.074,.134*s),
                    v(-.011,.104,.129*s),v(.003,.125,.11*s)]
            cord(m,h,ivory,horn,[.019,.023,.02,.014,.008,.0004],14,18,6,'f8dfbf')
            for i in range(5):
                band(m,h,leather if i%2 else '9b7050',horn[0]+(.014+.005*i)*s*Z,
                     s*Z,.023,.0036,7,28)
    if woman:
        # Close-wrapped diagonal folds taper beneath the chin.
        n = 76
        for j in range(49):
            t = j/48
            start = len(m.xyz)
            for i in range(n):
                a = tau*i/n
                fold = 1.65*t+.63*sin(a-1.6*t)+.11*cos(3*a+3*t)+.63*t*t
                wave = cos(tau*fold)-.42*cos(2*tau*fold+.69)
                r = .066+.0036*wave+.032*(1-t)**2+.008*t**4
                r += .002*sin(6*a+11*t)+.009*max(0,cos(a))**4
                tint=colour('843e2d')*(.85+.29*wave+.066*sin(32*a+45*t))
                y = -.138+.099*t+(.018*cos(a)+.01*sin(2*a))*t-.014*cos(a)*(1-t)
                m.point(h,v(.003+r*cos(a),y,-.877*r*sin(a)),tint,CLOTH)
            if j:
                m.join(start-n,n)
