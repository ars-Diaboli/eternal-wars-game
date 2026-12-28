"""Mouldings, tracery and verge details for town schools and growth sites."""
from math import cos, sin, tau
import numpy as np

from site_architecture import (STYLES, academy, bone, drum, dungeon, haven, horn, inferno,
                               necropolis, stronghold, swamp, sylvan, taper)
from site_art import faces, m, pick, rand, slots


def cornice(style, x, z, y, radius, count, h=.33):
    """A segmented projecting lip on carved corbels with a contrasting fillet."""
    for j in range(count):
        a = tau*j/count
        span = tau/count

        def at(t, lift, depth):
            return (x+sin(a+t*span)*(radius+depth), y+lift*h, z+cos(a+t*span)*(radius+depth))

        for lift, width, tint in ((0, .115, style.foot), (.62, .154, style.wall), (1, .092, style.trim)):
            m.beam(at(-.5, lift, 0), at(.5, lift, 0), width, tint)
        m.strip(at(0, -.62, -.11), at(0, .74, .027), style.wall,
                [(0, .081), (.4, .115), (.78, .104), (1, .165)], 6)
        for s in (-1, 1):
            m.beam(at(0, .03, .038), at(.45*s, .68, .047), .071, style.trim)
        m.rod(at(0, .427, .058), at(0, .427, .16), .079, m.brass if j%2 else style.trim, 7)


def pierced(style, x, y, z, a, w, h):
    """Deep pointed reveal with a pair of cusps opening above a mullion."""
    def pt(t, v, d=.047):
        return (x+cos(a)*w*t+d*sin(a), y+h*v, z-sin(a)*w*t+d*cos(a))

    for s in (-1, 1):
        p = pt(.52*s, .68)
        m.strip(pt(.52*s, 0), p, style.wall,
                [(0, .099), (.12, .068), (.84, .061), (.91, .095), (1, .074)], 7)
        for j in range(5):
            t = (j+1)/5
            q = pt(.52*s*(1-t*t), .68+.32*t)
            m.beam(p, q, .107, style.trim if j in (0, 4) else style.wall)
            p = q
        for inside in (-1, 1):
            m.beam(pt(.25*s+.213*inside, .61, .016), pt(.25*s, .785, .016), .041, style.foot)
    m.rod(pt(0, 0), pt(0, .853), .032, style.foot, 5)
    m.beam(pt(-.71, 0), pt(.71, 0), .137, style.trim)
    m.beam(pt(-.47, .383), pt(.47, .383), .04, style.foot)
    taper(pt(0, .972), pt(0, 1.074), .089, .012, style.trim)


def bank(style, x, y, z, r, count):
    """A fringe of ground cover spreading out between the stones."""
    dry = style in (inferno, stronghold, necropolis, dungeon)
    for i in range(count):
        a = tau*i/count
        u, v = x+r*sin(a), z+r*cos(a)
        m.stone(u, y, v, rand(.149, .249), rand(.155, .383), pick((style.wall, style.foot)))
        for j in range(5):
            b = j*2.4+i
            end = (u+.218*sin(b), y+rand(.235, .624), v+.218*cos(b))
            c = pick((style.foot, style.wall, style.trim)) if dry else pick(("53734d", "58704c", "879459"))
            taper((u, y, v), end, .095 if dry else .058, .009, c, 5)


def rails(style, x, z, y, r, count, height, gap=0):
    """A trellised gallery. Paired braces support the hand rail."""
    def end(t, f):
        a = tau*t/count
        return (x+r*sin(a), y+height*f, z+r*cos(a))

    timber = style in (stronghold, sylvan, swamp)
    post, c = (m.post, m.timber) if timber else (style.wall, style.trim)
    for j in range(gap, count-gap+int(gap>0)):
        m.strip(end(j, 0), end(j, 1.1), post,
                [(0, .129), (.11, .131), (.21, .078), (.76, .073), (.93, .123), (1, .088)], 6)
        taper(end(j, 1.05), end(j, 1.39), .114, .014, c)
        if gap and j == count-gap:
            break
        for f in (.18, .95):
            m.beam(end(j, f), end(j+1, f), .102, c)
        for k in range(2):
            t = j+k*.5
            for f in (.19, .94):
                m.beam(end(t, f), end(t+.5, 1.13-f), .059, post)
            m.rod(end(t+.25, .143), end(t+.25, .982), .042, c, 6)


def schools(town, plot):
    style = STYLES[town]
    if plot == "school-academy":
        if town == "haven":
            cornice(style, 0, -.24, 4.65, 1.875, 24)
            rails(style, 0, -.24, 3.19, 1.92, 24, .621)
        for j in range(12 if town == "haven" else 8):
            a = tau*j/(12 if town == "haven" else 8)
            if town == "haven":
                pierced(style, 1.51*sin(a), 3.39, 1.51*cos(a)-.24, a, .49, 1.19)
            else:
                pierced(style, 1.207*sin(a), 3.097, 1.207*cos(a), a, .438, 1.246)
        if town == "dungeon":
            cornice(style, 0, 0, 2.71, 1.732, 16)
            cornice(style, 0, 0, 4.26, 1.556, 16)
    elif plot == "school-sylvan":
        if town == "haven":
            rails(style, 0, 0, .664, 1.925, 20, .732, 2)
            bank(style, 0, 0, -.53, 1.09, 9)
        else:
            cornice(style, 0, .843, .094, 1.118, 17)
            bank(style, 0, 0, -.424, 1.76, 19)
    elif town == "academy":
        if plot == "school-haven":
            cornice(style, .916, -.634, 4.61, .886, 13)
            cornice(style, -1.221, -.88, 7.021, 1.023, 16)
            rails(style, -1.221, -.88, 5.516, 1.034, 16, .532)
            for s in (-1, 1):
                for j in range(3):
                    pierced(style, .26+1.73*s, .89, .79-j*1.04, s*tau/4, .765, 2.021)
        else:
            for s in (-1, 1):
                for j in range(3):
                    pierced(style, s*2.081, .923, -.52+.832*(j-1), s*tau/4, .63, 2.714)
            cornice(style, 0, 1.133, 2.932, .694, 16)
            for s in (-1, 1):
                cornice(style, s*2.038, -.52, 5.977, .233, 7)
    elif town == "sylvan":
        if plot == "school-haven":
            cornice(style, 0, -.203, 3.332, 1.915, 24)
            bank(style, 0, 0, -.203, 1.942, 21)
        else:
            cornice(style, 0, -.116, 1.783, 1.053, 16)
            cornice(style, 0, -.05, .137, 1.556, 20)
            bank(style, 0, 0, -.044, 1.687, 23)
            rails(style, 0, -.064, .321, 1.463, 18, .718, 2)
    elif town == "inferno":
        for s in (-1, 1):
            for j in range(3):
                h = 2.61+.84*j+.47*s
                cornice(style, 1.67*s, 1.18-j*1.269, h-.481, .342, 8)
            for i in range(3):
                pierced(style, s*1.869, .855, -1.005+.564*(i-1), s*tau/4, .362, 1.05)
        cornice(style, 0, -1.01, 3.78, .901, 13)
    elif plot == "school-inferno":
        for s in (-1, 1):
            for z, h in ((.443, 3.682), (-1.428, 5.711)):
                cornice(style, 1.621*s, z, h-.422, .469, 9)
                pierced(style, 1.621*s, h*.542, z+.419, 0, .305, .324*h)
        cornice(style, 0, .127, 1.236, .963, 16)
        rails(style, 0, .127, 1.507, .918, 14, .512, 2)
    else:
        # Matching ribs and window hoods on both sides of the nave.
        width, depth, eave, rear = ((3.54, 3.38, 4.46, -2.01) if town == "necropolis"
                                    else (2.91, 3.47, 3.98, -2.11))
        for s in (-1, 1):
            for j in range(4):
                pierced(style, s*width*.5, eave*.38, rear+depth*(.125+j*.25), s*tau/4, .525, eave*.48)
            if town == "necropolis":
                for z, h in ((1.32, 5.27), (-1.77, 6.31+.62*s)):
                    cornice(style, s*1.71, z, h-.412, .426, 8)
        for j in range(-2, 3):
            if town == "necropolis":
                pierced(style, .322*j, 4.61, 1.38, 0, .287, 1.92-.46*abs(j))
            elif abs(j) <= 1:
                pierced(style, .343*j, 4.06, 1.37, 0, .248, .735-.203*abs(j))


def growth(town, plot):
    style = STYLES[town]
    first = plot == "growth-1"
    if town == "haven":
        if first:
            for x, z in ((-1.54, -.73), (0, -1.35), (1.54, -.73)):
                for j in range(20):
                    a = tau*j/20
                    u, v = x+.663*sin(a), 1.53+.663*cos(a)
                    m.rod((u, v, z-.094), (u, v, z+.189), .074, pick((m.bark, m.post, m.oak)), 6)
                for j in range(4):
                    u, v = x+rand(-.361, .361), 1.53+rand(-.265, .265)
                    m.rod((u, v, z+.231), (u+.12, v+.177, z+1.173), .027, m.wood, 5)
                    taper((u+.092, v+.148, z+.999), (u+.12, v+.177, z+1.173), .032, .075, "deceb1")
                bank(style, x, .094, z, .548, 8)
            for s in (-1, 1):
                for j in range(4):
                    z = -2.13+j*1.08
                    for y in (.378, .816):
                        m.beam((2.392*s, y, z), (2.392*s, 1.194-y, z+1.08), .095, m.bark)
                    for k in range(4):
                        bank(style, 2.393*s, .038, z+.268*k, .075, 2)
        else:
            for s in (-1, 1):
                for j in range(4):
                    pierced(style, s*1.73, 1.242, -1.9525+j*.735, s*tau/4, .52, 1.576)
                for j in range(6):
                    bank(style, s*2.35, 0, -2+j*.719, .188, 3)
            for j in range(4):
                pierced(style, (j-1.5)*1.13, .13, 1.951, 0, 1.015, 2.051)
    elif town == "academy":
        if first:
            for x in (-1.91, -.24, 1.93):
                for z in (-1.89, .69):
                    cornice(style, x, z, 2.326, .299, 7)
            # Snow lodged between the ribs of the sloping roof.
            for i in range(13):
                x = (i-6)*.375
                m.beam((x, 3.543, -2.22), (x, 2.87, 1.139), .067, academy.trim)
                for j in range(3):
                    taper((x+.121*(j-1), 2.859, 1.133),
                          (x+.128*(j-1), rand(2.401, 2.705), 1.15), .068, .011, "b3cfde")
                m.stone(x, 3.451, -2.104, .238, .197, "e6edf2")
        else:
            cornice(style, 0, -.58, 2.967, 2.174, 24)
            rails(style, 0, -.58, .427, 1.869, 18, .658, 2)
    elif town == "sylvan":
        if first:
            cornice(style, 0, 0, .224, 1.021, 16)
            bank(style, 0, .139, 0, 1.469, 36)
        else:
            for s in (-1, 1):
                for j in range(4):
                    pierced(style, s*2.11, 1.205, -1.6625+j*.975, s*tau/4, .56, 1.52)
                for i in range(9):
                    bank(style, s*2.251, 0, -2+i*.5, .156, 3)
    elif town == "necropolis":
        if first:
            for i in range(3):
                for j in range(3):
                    x, z = (i-1)*1.51, (j-1)*1.49
                    for s in (-1, 1):
                        for k in range(4):
                            m.box(x+s*.398, .081, z+.317*k-.441, .104, .131, .295, style.wall, .03)
                    m.arch(x, .745, z-.479, .288, 9, (style.foot, style.trim), .072)
                    m.rod((x, .647, z-.552), (x, .647, z-.442), .144, bone)
                    for s in (-1, 1):
                        m.rod((x+s*.061, .673, z-.451), (x+s*.061, .673, z-.411), .044, m.coal)
                    bank(style, x+.384, 0, z+.497, .167, 2)
        else:
            cornice(style, 0, 0, .509, 2.548, 27)
            rails(style, 0, 0, .86, 2.388, 24, .616, 2)
    elif town == "inferno":
        if first:
            for x, z in ((-1.6, 0), (1.6, .6), (0, -1.8)):
                cornice(style, x, z, .354, 1.262, 14)
        else:
            for x in (-1.46, 0, 1.46):
                cornice(style, x, 1.51, .611, .627, 9, .192)
    elif town == "stronghold":
        if first:
            for x, z, h in ((-.98, -1.06, 3.1), (1.22, -.59, 2.61), (-.36, 1.02, 2.07)):
                for i in range(10):
                    a = tau*i/10
                    p = (x+1.267*sin(a), h*.638, z+1.267*cos(a))
                    m.rod((x, h, z), p, .052, m.bark, 6)
                    for k in range(4):
                        drum(p[0], p[2], p[1]-.091*k, .072, .102, m.oak if k%2 else m.bark, 6)
                    taper((p[0], p[1]-.279, p[2]), (p[0], p[1]-.604, p[2]), .087, .016, bone)
                bank(style, x, 0, z, 1.249, 7)
        else:
            cornice(style, -.867, -.517, 5.115, .49, 11)
            for s in (-1, 1):
                for x in (.836, 2.299):
                    cornice(style, x*s*.932, 2.304, 1.893, .176, 6, .22)
            for x in (-2.299, -.836, .836, 2.299):
                for j in range(10):
                    y = .112+j*.217
                    drum(x*(1-.03*y), 2.226+.031*y, y, .093, .147, m.oak if j%2 else m.bark, 8)
            for j in range(13):
                x = (j-6)*.395
                taper((x, 2.146, 2.391), (x, 1.751, 2.391), .127, .011, bone)
                m.rod((x, 2.159, 2.398), (x, 2.698, .911), .064, m.oak, 6)
            for s in (-1, 1):
                for i in range(13):
                    a = (.112+.034*i)*tau
                    x, z = 2.28*sin(a)*s-.11, 1.501*cos(a)-.517
                    m.rod((x, 1.951, z), (x*1.18, 0, z), .047, m.bark, 6)
                    taper((x*1.18, 0, z), (x*1.18, .582, z), .11, .069, m.post)
                    horn(x, 1.931, z, s, .466, bone)
    elif town == "dungeon" and first:
        cornice(style, 0, 0, .115, .829, 16, .225)
        bank(style, 0, 0, 0, 2.316, 38)
    elif town == "swamp-bestiary" and first:
        for x, z, r in ((-.88, -1.15, 1.25), (1.11, -.16, .997), (-1.09, 1.27, .885)):
            bank(style, x, .139, z, .927*r, 21)
    elif town == "swamp-bestiary":
        for s in (-1, 1):
            x = 1.281*s
            cornice(style, x, -.361, 2.534, .484, 10)
            bank(style, x, .079, -.451, .967, 18)
            for j in range(7):
                pierced(style, x, .426*j, .146, 0, .499, .389)


# Fitted sides of 160 px or more at the three opening camera angles.
_LARGE = {
    "academy": ("growth-1", "school-haven"),
    "haven": ("growth-1", "growth-2", "school-academy"),
    "dungeon": ("growth-1", "growth-2"),
    "sylvan": ("growth-2", "school-inferno"),
    "inferno": ("school-necropolis",),
    "necropolis": ("school-dungeon", "school-inferno"),
    "swamp-bestiary": ("growth-2",),
    "stronghold": ("growth-2",),
}


def dress_edges(town, plot):
    """Chamfer the broadest cut ends first to catch the grazing light on stone and timber."""
    room = (18800 if plot in _LARGE[town] else 13100) - sum(len(p)-2 for p, _, _ in faces)
    cuts = []
    for i, (cap, _, _) in enumerate(faces):
        # A workshop sweep ends with an opposing pair of caps, preceded by
        # one quad per side of the final ring. Leave sculpted faces alone.
        n = len(cap)
        if n < 4 or i < n+1 or i in slots or not isinstance(cap, list):
            continue
        last = faces[i-2][0]
        if len(last) != 4 or not np.array_equal(last[2], cap[-1]):
            continue
        if not all(len(faces[i-1-n+k][0]) == 4 and np.array_equal(faces[i-1-n+k][0][2], cap[k]) for k in range(n)):
            continue
        points = np.array(cap)
        centre = points.mean(axis=0)
        radius = np.min(np.linalg.norm(points-centre, axis=1))
        lengths = [np.linalg.norm(q-p) for p, q in zip(points, np.roll(points, 1, axis=0))]
        cut = min(.063, min(lengths)*.193, np.linalg.norm(last[2]-last[1])*.26)
        if cut > .013:
            cuts.append((cut*sum(lengths), i, centre, cut/max(radius, .001)))
    for _, i, centre, fraction in sorted(cuts, reverse=True):
        cap, tint, pigment = faces[i]
        n = len(cap)
        if room < 2*n:
            continue
        room -= 2*n
        inset = np.array(cap)+(centre-cap)*min(fraction, .24)
        faces[i] = (inset, tint, pigment)
        for k in range(n):
            side = faces[i-1-n+k][0]
            for j in (2, 3):
                v = side[3-j]-side[j]
                side[j] = side[j]+v*min(.26, np.linalg.norm(inset[k]-cap[k])/max(.001, np.linalg.norm(v)))
            faces.append(([side[3], side[2], inset[k], inset[k-1]], tint*.91, pigment))
