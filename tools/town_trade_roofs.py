"""Faction roof construction for the town trades. Dimensions and caps in town_trades."""
from math import cos, sin, tau

from site_architecture import (academy, bone, canopy, drum, dungeon, haven, hip_roof, horn,
                               inferno, lancet, necropolis, stronghold, swamp, sylvan, taper)
from site_art import m, pick, rand
from site_groves import limb, spray, yew
from town_dungeon import _needle
import town_trade_detail as detail


def _gable(style, x, z, w, d, y, rise, tile, front=False):
    """Weathered shingle or thatch courses, exposed rafters and timbered attic cheeks."""
    length, run = (d, w/2) if front else (w, d/2)
    straw = tile == "b48a51"
    rows = 7 if rise > 1.65 else 5
    trim = m.post if style == haven else style.foot
    for s in (-1, 1):
        def pitch(u, t, lift=0):
            a, b = (-s*t*run, u) if front else (u, s*t*run)
            return x+a, y+rise*(1-abs(t))+lift, z+b

        m.face([pitch(-length/2, 0), pitch(length/2, 0), pitch(length/2, 1), pitch(-length/2, 1)][::s], m.char)
        for j in range(rows):
            a, b = j/rows, (j+1)/rows
            u = -length/2
            while u < length/2-.001:
                v = min(length/2, u+rand(.18, .32) if straw else u+rand(.36, .55))
                if length/2-v < .1:
                    v = length/2
                lift = rand(.082, .156) if straw else rand(.046, .078)
                p, q = pitch(u, b, lift), pitch(v, b, lift)
                colour = "deeafa" if style == academy and j < 4 else tile
                m.face([pitch(u, a), p, q, pitch(v, a)][::s], colour, rand(.78, 1.18))
                m.face([p, pitch(u, b, -.044), pitch(v, b, -.044), q][::s], colour, .63)
                # The leading edge rolls down. On reed roofs gather the straw
                # into rounded bundles, on tile roofs roll the lapped joint.
                r = min(.078 if straw else .042, (v-u)*.3)
                m.rod(pitch(u+r, a, .006), pitch(u+r, b, lift), r, colour, 4)
                u = v
        m.beam(pitch(-length/2, 1), pitch(length/2, 1), .158, trim)
        u = s*length/2
        m.face([pitch(u, 0), pitch(u, 1), pitch(u, -1)], style.wall)
        for t in (-1, 1):
            m.beam(pitch(u, 0, .09), pitch(u, t, .09), .162, trim)
            m.beam(pitch(u, 0, -.54*rise), pitch(u, t*.58, .02), .108, trim)
        m.beam(pitch(u, 0), pitch(u, 0, -rise), .15, trim)
    m.beam(pitch(-length/2, 0, .08), pitch(length/2, 0, .08), .241, tile)


def _crook(x, z, w, d, y, h, service):
    """A low swept hall stretching between two growing tree trunks."""
    sweep = .29 if service == "forge" else .85
    for s in (-1, 1):
        u = x+w*.44*s
        tip = y+h+sweep*(1.64+s*.47)
        limb([(u, .04, z, .36), (u+s*.26, y*.51, z-.12, .29), (u-s*.36, y, z, .28),
              (u+s*.08, y+h, z-.13, .179), (u+s*.52, tip, z+.04, .023)], m.bark)
        for dz in (-.34, .34):
            limb([(u+s*.08, y*.31, z, .214), (u+s*.37, y*.75, z+dz*d*.79, .166),
                  (u-s*.28, y+.41, z+dz*d, .068)], m.post)

        def warp(i, j):
            t = i/6-1
            arc = sweep*(t*t*(1+.37*t)-.19)
            return x+w*t*.5, y+arc+h*(1-j)**1.43, z+s*j*d/2

        for i in range(12):
            m.beam(warp(i, 1), warp(i+1, 1), .152, m.post)
            if s > 0:
                m.beam(warp(i, 0), warp(i+1, 0), .179, sylvan.trim)
            for j in range(5):
                a, b = j/5, (j+1)/5
                p, q = warp(i, b), warp(i+1, b)
                corner = ((p[0]+q[0])/2, (p[1]+q[1])/2-.123, (p[2]+q[2])/2+s*.092)
                tile = pick(("405652", "536d63", "456158", "355755"))
                m.face([warp(i, a), p, corner, q, warp(i+1, a)][::s], tile)
                if i % 3 == 0:
                    m.beam(warp(i, a), warp(i, b), .064, m.timber)
            if i % 3:
                spray(warp(i, 1), s*tau/4, rand(.21, .41), -rand(.46, 1.12), yew)
            for j in range(5):
                p, q = warp(i+.5, j/5), warp(i+.5, (j+1)/5)
                taper(p, q, .07, .027, sylvan.roof, 6)
                for k in (i, i+1):
                    m.beam(warp(i+.5, (j+.35)/5), warp(k, (j+.86)/5), .044, sylvan.roof)
        end = 12 if s > 0 else 0
        for i in range(5):
            p, q = warp(end, i/5), warp(end, (i+1)/5)
            m.face([p, q, (q[0], y-.24, q[2]), (p[0], y-.24, p[2])], m.post)
            m.face([(a, b, 2*z-c) for a, b, c in (p, q, (q[0], y-.24, q[2]), (p[0], y-.24, p[2]))][::-1], m.post)


def _hide(x, z, w, d, y, h, service):
    """Hide stretched from oval eaves to the off-centre smoke collar."""
    centre = -.19 if service == "depot" else .14
    def hem(a, t):
        rr = (1-t)**1.39*.85+.15
        return (x+w*(centre*t+.52*rr*cos(a)), y+h*t+.076*sin(3*a), z+d*.5*rr*sin(a))

    for i in range(16):
        a, b = i*tau/16, (i+1)*tau/16
        colour = pick(("926441", "aa774d", "b48456", "b08c65"))
        for lo, hi in ((0, .45), (.45, 1)):
            m.face([hem(a, lo), hem(a, hi), hem(b, hi), hem(b, lo)], colour)
            m.rod(hem(a, lo), hem(a, hi), .043, m.timber, 4)
            # Lash the two pieces of hide across the long seam.
            def stitch(t, da):
                p, q = hem(a+da, lo), hem(a+da, hi)
                return tuple(u+(v-u)*t for u,v in zip(p,q))
            for k in range(5):
                for sign in (-1,1):
                    m.rod(stitch(k/5, -.046*sign), stitch((k+.64)/5, .046*sign), .028, bone, 4)
        u, v, t = hem((a+b)/2, 0)
        m.face([hem(a, 0), (u, v-rand(.14, .28), t), hem(b, 0)], m.wood)
        if i%2 == 0 and i not in (4, 12):
            m.rod((u, .21, t), hem(a, 0), .12, m.bark, 6)
    u = x+centre*w
    drum(u, z, y+h-.12, .18, w*.09, m.char, 8)
    for s in (-1, 1):
        m.rod((u-s*.69, y+h-.5, z), (u+s*.64, y+h+.81, z), .083, m.bark, 6)
        if service == "inn":
            horn(u+s*.64, y+h+.73, z, s, 1.11, bone)


def _thatch(x, z, w, d, y, h, service):
    """Flared reeds below a knot of canes, with ragged, moss-covered hems."""
    for side in (-1, 1):
        u = x+w*.217*side
        r = w*.322
        top = h*(.84+.24*side)
        if service=="depot":
            top = h*(.82-.16*side)
        for j in range(5):
            a, b = j/5, (j+1)/5
            m.strip((u, y+a*top, z), (u, y+b*top, z), pick(("a78651", "8e7045", "97784b")),
                    [(0, r*(1-a)**1.26), (.12, r*(1-a)**1.26), (1, max(.08, r*.91*(1-b)**1.26))],
                    12, rough=.046, aspect=.52*d/r)
            for i in range(24):
                q = tau*i/24
                def cane(t):
                    k = (1-t)**1.26
                    return u+r*k*cos(q), y+top*t, z+.52*d*k*sin(q)
                taper(cane(a), cane(b), .068*(1-a), .022, "ae905e" if i%3 else m.post, 5)
        for i in range(12):
            q = tau*i/12
            at = (u+.99*r*cos(q), y+.05, z+.51*d*sin(q))
            if i%2 == 0:
                spray(at, q, .29, rand(-1, -.38), yew)
                m.rod(at, (u+.37*r*cos(q), y+top*.57, z+.19*d*sin(q)), .044, m.post, 4)
        for i in (-1, 0, 1):
            taper((u, y+top-.34, z), (u+.24*i, y+top+.57-.15*i, z+.079*i), .093, .052, m.oak)
        drum(u, z, y+top-.03, .15, .187, m.bark, 7)


def cover(style, service, x, z, w, d, y, rise):
    """Each workshop uses the construction of its own district."""
    detail.roof(style, service, x, z, w, d, y, rise)
    if style == haven:
        _gable(haven, x, z, w, d, y, rise, "b48a51" if service=="inn" else
               "9b5744" if service=="market" else haven.roof)
        if service == "inn":
            _gable(haven, x-.98, z+d*.24, 3.54, d*.61, y, 1.12*rise, "b48a51", True)
    elif style == sylvan:
        _crook(x, z, w, d, y, rise, service)
    elif style == academy:
        if service=="forge":
            _gable(academy, x, z, w, d, y, rise, academy.roof, True)
            return
        high = y+.33
        for dy, extra, tint in ((-.17, .13, academy.foot), (.09, .21, academy.trim), (.25, .15, "e3edf8")):
            m.box(x, y+dy, z, w+extra, .184, d+extra, tint)
        for s in (-1, 1):
            m.box(x+s*w*.495, y-.36, z, .14, .24, d*.98, academy.wall)
        r = min(w*.38, d*.54)
        x+=w*(-.13 if service=="inn" else .16)
        drum(x, z, high, .683, r*.88, academy.wall, 12)
        for i in range(12):
            t = (i+.5)*tau/12
            lancet(x+sin(t)*r*.855, high+.042, z+cos(t)*r*.855, .29*r, .561, academy.light, t)
        canopy(academy, x, z, high+.64, r, rise)
        taper((x, high+.66+rise, z), (x, high+1.23+rise, z), .128, .012, m.brass)
    elif style == stronghold:
        _hide(x, z, w, d, y, rise, service)
    elif style == swamp:
        _thatch(x, z, w, d, y, rise, service)
    elif style == dungeon:
        hip_roof(dungeon, x, z, w-.3, d-.26, y, .66, dungeon.foot)
        n = 5 if service=="inn" else 3
        for i in range(n):
            t = i/(n-1)
            u = x+w*(t-.5)*.8
            r = min(d*.39, w*.79/n, w*.143 if i in (0, n-1) else w*.32)
            high = rise*(.83+t*.56+(.6 if i%2 else 0))
            _needle(u, z, y+.11, high, r)
            for side in (-1, 1):
                v = z+d*.354*side
                taper((u, y-.18, v), (u, y+.47*high, v), .215, .024, dungeon.trim)
        for s in (-1, 1):
            m.box(x, y-.05, z+s*d*.46, w, .181, .22, dungeon.trim)
    elif style == necropolis:
        # The Gothic cross-gable intersects a long narrow ridge, with unequal side chapels.
        _gable(style, x, z, w, d, y, rise*.89, style.roof)
        u = x+(.16 if service=="depot" else -.12)*w
        _gable(style, u, z+.04, w*.43, d+.15, y, rise*1.52, style.roof, True)
        lancet(u, y+.08, z+d*.5+.116, w*.126, rise*1.022, "56aaba")
        for t in (-1, 1):
            x1=x+w*.47*t
            y1=y+rise*(.52+.22*t)
            m.box(x1, .22, z+.348*d, .38, y1-.19, .38, style.foot)
            m.box(x1, y1-.15, z+.348*d, .56, .154, .56, style.trim)
            taper((x1, y1, z+.348*d), (x1, y1+1.13, z+.348*d), .395, .018, style.roof, 4)
    elif style == inferno:
        for i in range(4):
            m.box(x, y-.07+i*.23, z, w-.42*i, .234, d-.31*i, style.trim if i == 0 else style.foot)
        for s in (-1, 1):
            u = x+w*.413*s
            m.box(u, y-.31, z, .44, .991, d+.13, style.foot)
            for t in (-1, 1):
                v = z+d*.419*t
                horn(u, y+.613, v, s, rise*.94, style.trim)
        if service!="forge":
            for dx in ((-.185, .185) if service=="market" else (0, )):
                canopy(style, x+dx*w, z, y+.74, d*.319, rise*.79)
