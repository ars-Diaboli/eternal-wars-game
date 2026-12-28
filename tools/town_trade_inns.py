"""Street elevations for the inns. The trade plot controls the room dimensions and roof."""
from math import cos, sin, tau

from site_architecture import (academy, bone, drum, dungeon, horn, inferno, lancet, lantern,
                               necropolis, shadow, shell, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew
from site_town_stronghold import stronghold_hide
from town_dungeon import _needle
from town_haven import portal


def _tankard(x, y, z, tint):
    """The same road sign, carved in relief on a plaque, banner or lintel."""
    m.rod((x, y, z), (x, y, z+.114), .473, tint, 9)
    m.box(x-.04, y-.265, z+.12, .349, .486, .059, bone)
    m.box(x+.196, y-.161, z+.128, .166, .211, .058, m.brass)
    m.box(x, y+.117, z+.169, .478, .104, .061, "faf2d1")


def _lamp_post(style, x, z, y):
    drum(x, z, .29, y-.29, .094, m.iron, 7)
    drum(x, z, y-.18, .198, .224, style.trim, 8)
    lantern(x, y, z, .224, style.light)


def _screen(style, x, z, h, raised):
    """A low doorway cut through the hide, protected by a sloping fly and tusks."""
    m.box(x, .271, z-.041, 1.53, 2.035, .123, shadow)
    for s in (-1, 1):
        m.beam((x+s*.91, .21, z), (x+s*1.41, h, z-1.42), .231, m.post)
        for t in (0, 1):
            u = x+s*(1.269+.927*t)
            m.rod((u+s*.26, .26, z+.891-t*.972), (u, h-.11, z-.398-t*.389), .118, m.post, 6)
        horn(x+s*1.307, 2.134, z+1.084, s, 1.236, bone)
        m.rod((x+s*1.543, .24, z+1.114), (x+s*1.287, 2.349, z+1.081), .139, m.bark, 6)
        m.barrel(x+s*2.091, z+.478, .441, .28)
        stronghold_hide(x+s*.657, 2.34, z+.197, .574, 1.962, "a14d37")
    for j in range(10):
        u = x+(j-5)*.303
        points = [(u, 2.782, z-.337), (u, 2.214, z+1.257), (u+.303, 2.214, z+1.257),
                  (u+.303, 2.782, z-.337)]
        m.face(points, pick(("ab7145", "c08b54", "d0a478")))
        m.face(points[::-1], m.bark)
    m.beam((x-1.47, 2.213, z+1.148), (x+1.47, 2.213, z+1.148), .143, m.post)
    _tankard(x, 2.246, z+1.31, m.bark)
    if raised:
        for i in range(-4, 5):
            a = i*tau/15
            u, v = x+2.644*sin(a), z-1.709+1.756*cos(a)
            m.rod((u, 2.89, v), (u, h, v), .119, m.bark, 6)
            lancet(u, 3.13, v, .54, 1.12, style.light, a)
        for s in (-1, 1):
            stronghold_hide(x+s*1.259, 4.434, z+.076, .966, 1.657, "a85236")
            m.beam((x+s*1.259, 4.431, z+.076), (x+s*1.259, 4.431, z-.589), .14, m.bark)


def _portico(style, x, z, h, raised):
    centre = x-.486
    for i in range(4):
        m.box(centre, .28+i*.127, z+.77-i*.116, 4.792-i*.271, .13, 1.678-i*.188, style.trim)
    portal(centre, z+.062, 1.29, (style.wall, style.trim), .424)
    for u in (-1.953, -1.238, 1.238, 1.953):
        a = centre+u
        m.strip((a, .63, z+1.016), (a, 3.126, z+1.016), style.wall,
                [(0, .269), (.126, .229), (.179, .181), (.857, .149), (.95, .239), (1, .253)], 10)
        m.box(a, 2.988, z+1.016, .529, .175, .481, style.trim)
        if abs(u)<1.5:
            lantern(a, 2.282, z+1.241, .198, style.light)
    m.box(centre, 3.09, z+.613, 4.77, .237, 1.671, style.wall)
    m.box(centre, 3.293, z+.643, 4.946, .12, 1.805, style.trim)
    if raised:
        for i in range(-4, 5):
            u = centre+i*.487
            m.strip((u, 3.398, z+1.395), (u, 4.057, z+1.395), style.wall,
                    [(0, .156), (.34, .144), (.72, .076), (1, .146)], 6)
        m.box(centre, 4.033, z+1.377, 4.307, .125, .247, style.trim)
        for i in (-1, 0, 1):
            lancet(centre+i*1.221, 3.523, z, .976, 1.418, style.light)
            m.arch(centre+i*1.221, 4.478, z+.058, .534, 9, (style.wall, style.trim), .142)
        _tankard(centre, 3.821, z+1.52, "324677")
    else:
        high = centre, 4.567, z+1.369
        m.face([(centre-2.389, 3.409, z+1.369), (centre+2.389, 3.409, z+1.369), high], style.foot)
        for s in (-1, 1):
            m.beam(high, (centre+s*2.542, 3.36, z+1.369), .221, style.trim)
        _tankard(centre, 3.848, z+1.415, "324677")


def _boughs(style, x, z, h, raised):
    portal(x+.529, z+.051, 1.241, (m.timber, m.post))
    for u in (-2.224, -1.361, 1.964, 2.526):
        lancet(x+u, .692, z, .566, 1.825, style.light)
    for s in (-1, 1):
        a = x+2.399*s
        limb([(a+.475*s, .215, z+.933, .325), (a, 1.712, z+.869, .197),
              (a-.973*s, 2.791, z+1.079, .176), (a-1.761*s, 3.042, z+.748, .077)], m.bark)
        lantern(a-.849*s, 2.026, z+1.014, .236, style.light)
        drum(a-.849*s, z+1.014, 2.477, .306, .05, m.brass, 5)
    def edge(t, y):
        return x+3.033*t, y+.411*t*t, z+1.669*(1-t*t)
    for i in range(16):
        t = i/8-1
        u = t+.125
        a, b = edge(t, 2.783), edge(u, 2.783)
        m.beam(a, b, .173, m.post)
        m.face([(a[0], 3.174, z-.066), a, b, (b[0], 3.174, z-.066)], style.roof, rand(.88, 1.113))
        if raised:
            m.beam(a, edge(t, 3.689), .077, m.timber)
            m.beam(edge(t, 3.689), edge(u, 3.689), .134, style.trim)
        if i%2 == 0:
            spray(a, tau/4, .327, -.696, yew)
    if raised:
        for i in (-2, -1, 0, 1, 2):
            lancet(x+1.097*i, 3.268, z, .737, 1.387, style.light)
        for t in (-.43, 0, .43):
            u, y, v = edge(t, 3.222)
            m.rod((u, y, v), (u, y, v+.147), .488, style.trim, 12)
            m.rod((u, y, v+.147), (u, y, v+.173), .423, "406254", 12)
            m.rod((u, y, v+.173), (u, y, v+.244), .169, m.brass, 8)
    _tankard(x+.515, 2.697, z+1.761, m.post)


def _jetty(style, x, z, h, raised):
    # The guest rooms are raised above the reed beds. A stair climbs to the right-hand door.
    for i in range(5):
        m.box(x+1.182, .271+i*.15, z+1.644-i*.157, 1.666, .15, .396, m.post)
    m.box(x, .96, z+.467, 5.94, .104, 1.082, m.timber)
    for i in range(8):
        drum(x+(i-3.5)*.765, z+.833, .147, .872, .097, m.post, 5)
    portal(x+1.19, z+.073, 1.186, (m.bark, m.post), .692)
    drum(x+2.352, z+1.03, .175, 2.119, .098, m.post, 6)
    lantern(x+2.352, 2.261, z+1.03, .25, style.light)
    for i in range(3):
        lancet(x-2.427+i*.829, 1.33, z, .583, 1.396, style.light)
    for a in (x-2.46, x-.419):
        drum(a, z+1.348, .178, 3.494, .154, m.post, 7)
        m.beam((a, 2.416, z+1.343), (a, 3.284, z+.174), .118, m.timber)
    m.box(x-1.421, 3.044, z+.726, 3.18, .19, 1.75, m.bark)
    _tankard(x-1.421, 3.071, z+1.649, m.bark)
    for i in range(8):
        a = x-2.867+i*.42
        if raised:
            drum(a, z+1.469, 3.087, rand(.858, 1.341), .078, m.timber, 6)
        if i not in (3, 4):
            spray((a, 3.158, z+1.591), tau/4, .336, -.929, yew)
    if raised:
        m.box(x-1.42, 3.908, z+1.464, 3.22, .144, .165, m.post)
        for i in range(4):
            lancet(x-2.32+i*1.26, 3.591, z, .776, 1.33, style.light)
    shell(x+1.15, 3.343, z+.221, .498)


def _brass_gate(style, x, z, h, raised):
    u = x-.622
    m.box(u, .257, z+.14, 2.067, 2.416, .27, shadow)
    for i in range(10):
        m.box(u+(i-4.5)*.177, .301, z+.301, .153, 2.152, .061, "81533a")
    for y in (.644, 1.191, 2.292):
        m.box(u, y, z+.382, 1.916, .103, .119, m.iron)
    for s in (-1, 1):
        a = u+1.197*s
        m.box(a, .249, z+.315, .372, 2.526, .621, style.foot)
        m.box(a, 2.618, z+.425, .459, .171, .651, style.trim)
        horn(a, 2.712, z+.436, s, 1.086, style.trim)
        _lamp_post(style, a, z+1.119, 1.36)
    m.box(u, 2.652, z+.265, 2.716, .301, .914, m.iron)
    _tankard(u, 2.859, z+.746, style.foot)
    for a in (-2.553, 1.334, 2.318):
        lancet(x+a, .726, z, .764, h-1.229, style.light)
        for j in range(4):
            m.box(x+a, .87+j*.463, z+.033, .708, .111, .169, style.foot)
    if raised:
        m.box(x, 3.805, z+.294, 6.574, 1.069, .768, style.foot)
        for i in range(10):
            a = x+(i-4.5)*.607
            with finish("Glow"):
                m.box(a, 3.993, z+.679, .314, .638, .081, "ba5630")
            m.box(a-.297, 3.757, z+.684, .19, 1.176, .267, m.iron)
        m.box(x, 4.872, z+.304, 6.716, .172, .965, style.trim)


def _steps(style, x, z, h, raised):
    portal(x+.878, z+.07, 1.379, (style.wall, style.foot))
    for a in (-1.663, -.626, 2.128):
        lancet(x+a, .652, z, .679, h-1.158, style.light)
    if raised:
        portal(x-1.687, z+.04, 1.138, (style.wall, style.trim), 2.635)
        # Thirteen short stone treads climb beside the lower door.
        for i in range(13):
            a = x+.371-i*.21
            y = .283+i*.206
            m.box(a, .22, z+.797, .215, y-.038, 1.107, style.foot)
            m.box(a, y+.155, z+.797, .251, .079, 1.169, style.wall)
            if i%2 == 0:
                drum(a, z+1.331, y+.22, .724, .045, m.iron, 5)
                taper((a, y+.933, z+1.331), (a, y+1.219, z+1.331), .094, .008, style.trim, 5)
        m.beam((x+.38, 1.19, z+1.331), (x-2.166, 3.706, z+1.331), .118, m.iron)
    else:
        m.box(x-1.602, .199, z+.583, 1.755, .332, 1.136, style.foot)
        for i in range(7):
            drum(x-2.417+i*.263, z+1.116, .41, .892, .049, m.iron, 6)
        m.box(x-1.632, 1.204, z+1.114, 1.711, .112, .156, m.iron)
    for s in (-1, 1):
        a = x+.878+s*1.05
        m.beam((a, 2.422, z+.247), (x+.878, 3.573, z+.247), .194, style.trim)
        m.box(a, .21, z+.28, .226, 2.287, .391, style.foot)
    _tankard(x+.878, 3.043, z+.334, style.foot)
    _lamp_post(style, x+1.993, z+1.126, 1.813)


def _vault(style, x, z, h, raised):
    u = x-.519
    portal(u, z+.068, 1.423, (style.foot, style.trim))
    for s in (-1, 1):
        for j in range(3):
            a = u+s*(1.246+j*.171)
            m.box(a, .247, z+.427-j*.138, .149, 2.46+.263*j, .354, style.foot)
            m.beam((a, 2.689+j*.261, z+.427-j*.138), (u, 3.437+j*.286, z+.427-j*.138), .163, style.trim)
        _lamp_post(style, u+s*1.361, z+.974, 1.312)
    for i in range(3):
        lancet(x+1.362+.428*i, .912, z, .381, 1.784, style.light)
    if raised:
        # Projecting stone oriel with a ribbed, violet-lit face.
        for i in range(4):
            a = x+.794+i*.566
            m.beam((a, 2.202, z+.075), (a, 3.168, z+1.088), .204, style.trim)
            _needle(a, z+1.076, 4.556, 1.316, .206)
        m.box(x+1.635, 3.126, z+.533, 2.286, 1.546, 1.21, style.foot)
        for i in range(5):
            lancet(x+.731+i*.438, 3.214, z+1.14, .36, 1.31, style.light)
        m.box(x+1.652, 4.586, z+.529, 2.39, .151, 1.248, style.trim)
    _tankard(u, 2.983, z+.572, style.foot)


FACADES = {academy: _portico, dungeon: _vault, inferno: _brass_gate, stronghold: _screen,
           swamp: _jetty, sylvan: _boughs, necropolis: _steps}
