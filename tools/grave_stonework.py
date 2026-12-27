"""Spalled limestone, oxidised fittings and thorn growth for the burial grounds."""
from math import cos, sin, tau

import numpy as np

from cliff_parts import close, stitch
from obstacle_parts import UP, paint, radial


LIME = paint('bcb59f')
DARK = paint('706b65')
MOSS = paint('848342')
BRONZE = paint('be8a53')
IRON = paint('897368')
BLACK = paint('433e38')
RUST = paint('a66340')
BRIAR = paint('744739')
X = np.array([1., 0, 0])
Z = np.array([0., 0, 1])


def settle(p, start, x=0, y=0, z=0, *, lean=0, yaw=0):
    """Move a complete carving including its recessed panel and trim."""
    for i in range(start, len(p.points)):
        dx, dy, dz, *c = p.points[i]
        xx = dx*cos(lean)-dy*sin(lean)
        yy = dy*cos(lean)+dx*sin(lean)
        p.points[i] = (x+xx*cos(yaw)-dz*sin(yaw), y+yy, z+dz*cos(yaw)+xx*sin(yaw), *c)


def ashlar(p, x, y, z, w, h, d, colour=LIME, *, angle=0, rough=.095, key='rock'):
    """A bedding plane and two bevels. Dimensions are full, measured from the centre."""
    u = p.u
    r = min(w, d, h)
    w, d, h = w/2, d/2, h/2
    shoulder = min(w, d)*u(.066, .23)
    corners = [(-w+shoulder, -d), (w-shoulder, -d), (w, -d+shoulder), (w, d-shoulder),
               (w-shoulder, d), (-w+shoulder, d), (-w, d-shoulder), (-w, -d+shoulder)]
    base = len(p.points)
    tint = colour*u(.94, 1.06)
    for k, (t, inset) in enumerate([(-h, 1), (-h+r*.125, 0), (h-r*.141, 0), (h, 1)]):
        row = []
        for a, b in corners:
            chip = r*(inset*u(.054, .131)+u(-.33, .39)*rough)
            tone = tint*u(.86, 1.09)*(.8 if k == 0 else 1)
            if k > 1 and p.rng.random() < rough:
                chip += r*.103
                tone = tone*.71+MOSS*.29
            pt = (a*(1-chip/w), t+u(-.29, .29)*rough*r, b*(1-chip/d))
            row.append(p.point(pt, tone))
        if k:
            stitch(p, key, prev, row)
        else:
            close(p, key, row, (0, t, 0), tint*.67, bottom=True)
        prev = row
    close(p, key, row, (0, t, 0), tint*1.04)
    settle(p, base, x, y, z, lean=angle)


def turned(p, pos, profile, colour=LIME, *, n=18, key='rock', flutes=0):
    """Profile heights are relative to the foot. The final course may return inside."""
    for j, (h, r) in enumerate(profile):
        ring = []
        for i in range(n):
            a = tau*i/n
            wear = p.u(.98, 1.02)*(1+.067*sin(flutes*a))
            c = colour*p.u(.92, 1.07)*(.74 if j == 0 else 1)
            ring.append(p.point(pos+UP*h+radial(a)*r*wear, c))
        if j:
            stitch(p, key, prev, ring)
        else:
            close(p, key, ring, pos+UP*h, colour*.72, bottom=True)
        prev = ring
    close(p, key, ring, pos+UP*h, colour*.7 if r < .1 else colour)


def hoop(p, pos, radius, thickness, colour=IRON, *, n=14, m=5, u=X, v=UP, key='crystal'):
    normal = np.cross(u, v)
    for i in range(n):
        outward = cos(tau*i/n)*u + sin(tau*i/n)*v
        ring = []
        for j in range(m):
            a = j*tau/m
            pt = pos+outward*(radius+thickness*cos(a))+normal*(thickness*sin(a))
            ring.append(p.point(pt, colour*p.u(.83, 1.14)))
        if i:
            stitch(p, key, prev, ring)
        else:
            first = ring
        prev = ring
    stitch(p, key, prev, first)


def briar(p, x, z, y, radius, h, *, turns=1.3, steps=20):
    def along(t):
        a = turns*t*tau+.86
        return np.array([x, y+h*t, z])+radial(a)*(radius*p.u(.92, 1.12))
    path = [along(i/steps) for i in range(steps+1)]
    p.tube(path, np.linspace(.018, .003, len(path)), BRIAR, 5)
    for i in range(2, steps, 2):
        a = path[i]
        b = a + UP*p.u(.043, .115)+radial(i/steps*turns*tau)*p.u(.052, .138)
        p.tube([a, b], [.016, .002], BRIAR*1.28, 4)
        if i%4 == 0:
            end = b+(b-a)*.52+radial(i+2)*.049
            p.tube([b, end], [.006, .001], BRIAR, 3)


def footing(p, w, d, h=.091):
    p.rock(np.array([0., 0., 0.]), (w, h, d), paint('80745d'), 'soil', n=21, broken=.35)
    for j in range(4):
        a = j*1.53+p.u(.4, 1.2)
        pts = [np.array([w*t*cos(a), h*(1-.88*t), d*t*sin(a)]) for t in (.22, .58, .81, 1.1)]
        pts[1] += radial(a+1.57)*.053
        p.tube(pts, [.032, .027, .013, .003], BRIAR*.88, 5)
        p.tube([pts[1], pts[2]+radial(a+1.2)*.09], [.017, .002], BRIAR, 4)
    for j in range(24):
        if p.count()+49 > p.limit*.93:
            break
        a = p.u(0, tau)
        s = p.u(.031, .118)
        pos = np.array([w*cos(a), 0, d*sin(a)])*p.u(.74, 1.06)
        p.rock(pos, (s, s*p.u(.49, 1.29), s*.83), DARK*p.u(.89, 1.51), n=7)
