"""Academy town screen. Marker space, +Z approach. At 1440p the keep fits
9.3 × 18.8 × 9.3 (~220 × 450 px), the observatory 7.9 × 15.45 × 7.9
(~190 × 370 px). Target 10,000 triangles, ceiling 20,000 each. See key_academy-1.jpg.
"""
from math import cos, sin, tau

from site_architecture import academy, drum, lancet, taper
from site_art import finish, m
from town_haven import pennant, portal


granite = ("717b8b", "848994", "757d8a", "9399a8")
marble, snow, bronze, blue = "b9c3cf", "f1f6fc", "c19555", "293e69"


def flag(x, y, z, width, drop):
    m.beam((x-.59*width, y, z), (x+.59*width, y, z), .08, bronze)
    for side in (-1, 1):
        u = x+side*.5*width
        m.face([(x, y, z+.03), (x, y-drop+width*.43, z+.16), (u, y-drop, z), (u, y, z)][::side], blue)
        m.beam((u, y, z), (u, y-drop, z), .048, bronze)
        m.beam((u, y-drop, z), (x, y-drop+width*.43, z+.16), .048, bronze)
    with finish("Alloy"):
        for i in range(8):
            a = tau*i/8
            r = width*(.45 if i%2 == 0 else .30)
            center = x, y-drop*.41, z+.156
            taper(center, (x+r*cos(a), center[1]+r*sin(a), center[2]), .087*width, .008, "efc469", 5)


def dome(x, z, y, r):
    # Copper sheets with raised seams and snow holding in the lip.
    with finish("Alloy"):
        profile = [(0, 1), (.31, .972), (.57, .84), (.81, .59), (.96, .29), (1, .10)]
        m.strip((x, y, z), (x, y+r, z), academy.roof, [(u, r*v) for u, v in profile], 16)
        drum(x, z, y, .137, r*1.04, bronze, 16)
        for i in range(8):
            a = tau*i/8
            pts = [(x+r*v*sin(a), y+r*u, z+r*v*cos(a)) for u, v in profile]
            for p, q in zip(pts, pts[1:]):
                m.rod(p, q, r*.026, bronze, 5)
        taper((x, y+r-.075, z), (x, y+r+.77, z), r*.12, .028, bronze, 8)
    for i in range(12):
        a = tau*i/12
        m.stone(x+.96*r*sin(a), y+.11, z+.96*r*cos(a), r*m.rand(.08, .177), .13, snow, n=5)


def lantern(x, z, base, h, r):
    """Vertical shafts with a band of lit lancets and dark corbels under the gallery."""
    m.strip((x, base, z), (x, base+h, z), m.pick(granite),
            [(0, r*1.10), (.18, r), (.86, r), (.94, r*1.14), (1, r*1.14)], 12)
    drum(x, z, base+h*.934, .19, r*1.18, marble, 12)
    drum(x, z, base+h, .15, r*1.25, snow, 12)
    for i in range(12):
        a = tau*i/12
        u, v = sin(a), cos(a)
        m.beam((x+r*u, base, z+r*v), (x+r*u, base+.87*h, z+r*v), .11*r, marble)
        m.beam((x+r*u, base+h*.82, z+r*v), (x+r*1.14*u, base+h, z+r*1.14*v),
               .17*r, m.pick(granite))
        angle = a+tau/24
        lancet(x+.968*r*sin(angle), base+h*.29, z+.968*r*cos(angle),
               .295*r, h*.49, "669dc6" if i%3 else "edac64", angle)
    dome(x, z, base+h+.13, r*1.09)


def _loggia(level):
    """Blue-glass senate chamber over a bowed portico, framed in copper."""
    for i in range(7):
        a = (i-3)*tau/15
        x, z = 2.45*sin(a), 2.78+1.48*cos(a)
        if i != 3:
            m.strip((x, 0, z), (x, 5.29, z), marble,
                    [(0, .306), (.17, .251), (.24, .179), (.86, .144), (1, .271)], 8)
            for y in (1.10, 4.65):
                drum(x, z, y, .115, .218, bronze, 8)
        if i:
            for y, w, tint in ((5.21, .492, granite[0]), (5.66, .286, snow),
                               (6.62, .132, bronze), (8.48, .337, marble), (8.78, .246, snow)):
                m.beam((prev[0], y, prev[1]), (x, y, z), w, tint)
            for k in range(3):
                u = (k+.5)/3
                p = x+(prev[0]-x)*u
                q = z+(prev[1]-z)*u
                m.box(p, 5.71, q, .103, .921, .103, granite[2])
            m.face([(prev[0], 6.59, prev[1]-.06), (x, 6.59, z-.06), (x, 8.48, z-.06),
                    (prev[0], 8.48, prev[1]-.06)], granite[0])
            lancet((prev[0]+x)*.5, 6.73, (prev[1]+z)*.5, .46, 1.53, "a6caec", a-tau/30)
        m.box(x, 5.76, z, .161, 2.69, .161, marble)
        if level == 4 and i%2 == 0:
            taper((x, 8.86, z), (x, 10.77, z), .223, .024, bronze, 8)
        prev = x, z
    for y, h, pigment in ((5.131, .536, granite[2]), (8.349, .479, academy.roof)):
        m.strip((0, y, 2.71), (0, y+h, 2.71), pigment, [(0, 2.42), (1, 2.47)], 16, aspect=.61)
    if level == 4:
        flag(0, 8.49, 4.438, 1.126, 2.66)
        lantern(0, 3.14, 8.83, 2.984, 1.114)


def hall(level=1):
    # Broad stepped palace, a high central drum and a growing constellation of cupolas.
    m.box(0, 0, -.2, 6.56, 9.54, 6.52, "79828f")
    for y, h, w, tint in ((0, .48, 7.36, granite[0]), (.48, .24, 7.1, marble),
                          (4.72, .29, 6.93, marble), (8.97, .44, 7.17, granite[1]),
                          (9.41, .26, 7.28, snow)):
        m.box(0, y, -.2, w, h, w, tint)
    for s in (-1, 1):
        for j in range(11):
            u = (j-5)*.615
            m.box(3.35*s, 8.53, u-.2, .37, .52, .26, m.pick(granite))
            m.box(u, 8.53, -.2+3.33*s, .26, .52, .37, m.pick(granite))
            if j%2 == 0:
                m.box(3.33*s, 9.6, u-.2, .43, .48, .63, m.pick(granite))
                m.box(3.33*s, 10.08, u-.2, .49, .11, .68, snow)
                m.box(u, 9.6, -.2+3.31*s, .63, .48, .43, m.pick(granite))
                m.box(u, 10.08, -.2+3.31*s, .68, .11, .49, snow)
            if j%2:
                for y in (1.09, 5.4):
                    lancet(3.29*s, y, u-.2, .57, 2.64, "ba7841", s*tau/4)
                    if y > 5 or abs(u) > 1.4:
                        lancet(u, y, -.2+3.27*s, .57, 2.64, "6db8ee", (1-s)*tau/4)
    portal(0, 3.08, 2.05, granite, .72)
    for s in (-1, 1):
        m.box(1.46*s, 0, 3.12, .48, 8.99, .61, marble)
        flag(1.46*s, 8.94, 3.56, 1.06, 3.91)
    lantern(0, -.32, 9.65, (2.12, 3.46, 4.31, 5.32)[level-1], 2.47)
    southeast = (7.319, 11.265, 12.69, 12.69)[level-1]
    lantern(3.05, 2.85, 0, southeast, 1.37)
    lantern(-2.87, -2.95, 0, 10.19 if level < 3 else 12.03, 1.01)
    pennant(3.05, southeast+2.03, 2.85, 1.87, blue)
    # Deep buttresses cast shadows on the pale side walls. Snow fills the broad stepped caps.
    for s in (-1, 1):
        for j in range(4):
            z = (j-1.5)*1.23-.2
            m.box(3.47*s, 0, z, .664, 1.15, .41, granite[0])
            m.beam((3.676*s, .85, z), (3.354*s, 8.81, z), .295, marble)
            for y, x, r in ((1.15, 3.64, .48), (4.72, 3.55, .44), (8.17, 3.422, .548)):
                m.box(x*s, y, z, r, .226, r, granite[1])
                m.box(x*s, y+.21, z, r+.04, .112, r+.029, snow)
    if level >= 2:
        lantern(-2.87, 2.89, 0, 11.56, 1.06)
        for s in (-1, 1):
            x = 2.87*s
            m.beam((x, 8.79, 3.63), (x, 8.79, 4.34), .119, bronze)
            flag(x, 8.79, 4.34, .89, 3.07)
    if level >= 3:
        _loggia(level)
    if level == 4:
        lantern(2.89, -2.36, 0, 15.55, 1.14)
        pennant(-2.88, 13.29, 2.89, 2.13, blue)


def observatory():
    # The armillary stands on the dedicated spur beside the council hall.
    for y, h, r, tint in ((0, .31, 3.82, granite[0]), (.31, .24, 3.61, marble),
                          (.55, .27, 3.44, granite[2]), (.82, 5.36, 2.67, granite[1]),
                          (5.99, .31, 3.11, marble), (6.30, .41, 3.29, granite[0]),
                          (6.71, .15, 3.34, snow), (6.86, .27, 2.53, bronze),
                          (7.13, .52, 1.73, granite[0]), (7.65, .21, 1.29, bronze)):
        drum(0, 0, y, h, r, tint, 16)
    for i in range(16):
        a = tau*i/16
        x, z = 2.67*sin(a), 2.67*cos(a)
        if i not in (15, 0):
            b = a+tau/32
            lancet(2.627*sin(b), 1.71, 2.627*cos(b), .69, 3.57, "76bde9", b)
        if i:
            m.strip((x, .82, z), (x, 6.11, z), marble,
                    [(0, .33), (.17, .187), (.81, .187), (.96, .37), (1, .37)], 8)
        m.beam((x, 5.24, z), (1.21*x, 6.41, 1.21*z), .31, m.pick(granite))
        m.box(1.13*x, 6.78, 1.13*z, .31, .57, .31, marble)
        m.beam((1.13*x, 7.29, 1.13*z), (3.017*sin(a+tau/16), 7.29, 3.017*cos(a+tau/16)),
               .12, bronze)
    portal(0, 2.61, 1.75, granite, .82)

    center = (0, 11.52, 0)
    with finish("Alloy"):
        drum(0, 0, 7.84, 7.45, .083, bronze)
        for k, (radius, tilt, yaw) in enumerate(((3.63, 0, -.36), (3.20, .14, .72),
                                                 (2.9, 1.14, 0), (2.17, -.66, -.83))):
            def point(a):
                u, v = radius*cos(a), radius*sin(a)
                return (u*cos(yaw)+v*sin(tilt)*sin(yaw), center[1]+v*cos(tilt),
                        -u*sin(yaw)+v*sin(tilt)*cos(yaw))

            for j in range(24):
                p = point(j*tau/24)
                m.rod(p, point((j+1)*tau/24), .135-.019*k, bronze if k%2 == 0 else "e5b467", 6)
                if k == 1:
                    # The sidereal band carries a half-hour scale visible on the turn.
                    q = tuple(u+(v-u)*(.87 if j%2 else .92) for u, v in zip(center, p))
                    m.beam(p, q, .075 if j%2 else .132, "efc469")
                if j%3 == 0 and k == 0:
                    m.rod(center, p, .069, bronze, 5)
                    m.rod((p[0], p[1]-.12, p[2]), (p[0], p[1]+.12, p[2]), .221, m.brass)
            if k:
                x, y, z = point((.17+k*.4)*tau)
                m.strip((x, y-.34, z), (x, y+.34, z), ("", "669b99", "ebb971", "c1d9e8")[k],
                        [(0, .103), (.29, .314), (.56, .34), (.78, .283), (1, .103)], 10)
        m.strip((0, 10.72, 0), (0, 12.32, 0), "eab65f",
                [(0, .145), (.16, .588), (.44, .792), (.62, .777), (.87, .527), (1, .145)], 16)


BUILDINGS = {"town-hall": hall, "observatory": observatory}
