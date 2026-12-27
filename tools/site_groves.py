"""Rooted trees and folded sprays for the visitable groves, in site coordinates."""
from math import cos, sin, tau

import numpy as np

from site_art import finish, m, pick, rand


oak = ("677339", "82933c", "9e9345", "496538", "798742")
fern = ("5d793c", "779442", "a0b45d", "547548")
yew = ("3e6050", "487056", "618054", "7c9057")


def limb(nodes, tint, sides=6):
    """Sweep a fluted, tapering section around the bends of a limb."""
    path = np.array([p[:3] for p in nodes])
    ref = np.array([0, 0, 1]) if abs(m.unit(path[1]-path[0])[2]) < .9 else np.array([1, 0, 0])
    phase = rand(0, tau)
    flutes = [rand(.81, 1.18) for _ in range(sides)]
    previous = None
    for i, (centre, node) in enumerate(zip(path, nodes)):
        axis = m.unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        radial = m.unit(np.cross(axis, ref))
        ref = np.cross(radial, axis)
        phase += .12
        ring = []
        for j, scale in enumerate(flutes):
            angle = phase+j*tau/sides
            point = centre+node[3]*scale*(cos(angle)*radial-sin(angle)*ref)
            point[1] = max(0, point[1])
            ring.append(point)
        if previous is not None:
            for j in range(sides):
                m.face([previous[j-1], previous[j], ring[j], ring[j-1]], tint,
                       flutes[j]*rand(.88, 1.07))
        previous = ring
    m.face(previous, tint, 1.3)


def spray(origin, angle, reach, rise, palette, count=6):
    """A drooping shoot with opposing folds. Broad leaves overlap the next pair."""
    along = np.array([cos(angle), 0, sin(angle)])
    across = np.array([-sin(angle), 0, cos(angle)])
    def centre(t):
        return origin+along*(reach*t)+[0, rise*t+.22*reach*sin(t*3.14), 0]
    with finish("Leaf"):
        tint = pick(palette)
        for i in range(count):
            t = (i//2)*1.48/count
            side = (-1 if i%2 else 1)
            width = reach*side*rand(.29, .49)*(1-.59*t)
            a, b = centre(t), centre(t+rand(.35, .59))
            c = centre(t+.31)+width*across-[0, abs(width)*rand(.13, .47), 0]
            d = (a+b)*.5+width*.52*across+[0, reach*.081, 0]
            for p, q in ((a, c), (c, b), (b, a)):
                m.face([p, q, d] if side > 0 else [q, p, d], tint, .78+.48*t+rand(0, .23))


def tuft(x, y, z, size, palette=fern, count=7):
    for i in range(count):
        spray(np.array([x, y, z]), i*2.4+rand(-.4, .4), size*rand(.58, .94),
              size*rand(.21, 1.12), palette, 4)


def roots(x, z, r):
    with finish("Earth"):
        m.stone(x, 0, z, r*.84, .126, "706046", 1, 10)
        for i in range(7):
            a = i*2.4
            m.stone(x+.65*r*cos(a), 0, z+.65*r*sin(a), r*.35,
                    rand(.068, .14), pick(m.moss), .92, 5)
    with finish("Bark"):
        for i in range(7):
            a = i*2.4
            u, v = cos(a)*r, sin(a)*r
            limb([(x, r*rand(.63, 1.28), z, .24*r),
                  (x+u*.44, .129, z+v*.45, .199*r),
                  (x+u, .046, z+v, .094*r),
                  (x+u*1.22-v*.25, .012, z+v*1.22+u*.25, .025*r)], "765b41", 5)


def elder(x, z, height, radius, enchanted=False):
    roots(x, z, radius*.77)
    with finish("Bark"):
        bole = [(x+u*radius, height*t, z+v*radius, r*radius)
                for u, t, v, r in [(0, 0, 0, .5), (.08, .086, -.021, .326),
                                   (.108, .18, -.07, .246), (.031, .255, -.01, .22),
                                   (-.164, .37, .1, .208), (-.196, .441, .087, .199),
                                   (-.12, .527, 0, .167), (.11, .68, -.15, .113),
                                   (.013, .879, 0, .039)]]
        limb(bole, "765338", 12)
        for i in range(4):
            ridge = []
            for j, (u, y, v, r) in enumerate(bole[:-1]):
                t = i*2.4+j*.32
                ridge.append((u+r*.92*cos(t), y, v+r*.92*sin(t), r*.24))
            limb(ridge, pick(("957151", "624c3a", "867051")), 4)
        for i in range(11):
            angle = i*2.4
            y = height*(.52+.036*i+rand(-.036, .037))
            reach = radius*rand(.59, .76)*(1 if i < 8 else .63)
            u, v = cos(angle)*reach, sin(angle)*reach
            joint = (x+.72*u-.17*v, y-height*.088, z+.69*v+.17*u)
            tip = (x+u, y, z+v)
            fork = bole[4+i//3][:3]
            elbow = (.44*joint[0]+.56*fork[0], fork[1]+.31*(joint[1]-fork[1]),
                     .52*joint[2]+.48*fork[2])
            limb([(*fork, .12*radius), (*elbow, .104*radius), (*joint, .079*radius),
                  (*tip, .041*radius)], "725337")
            for s in (-1, 1):
                twig = (tip[0]-s*v*.38, y+rand(-.14, .39)*radius, tip[2]+s*u*.38)
                limb([(*joint, .057*radius), (*twig, .015*radius)], "805e44", 4)
                tuft(*twig, radius*.51, fern if enchanted else oak, 11)
            with finish("Glow" if enchanted else "Alloy"):
                m.stone(tip[0], y-radius*.136, tip[2], radius*.111, radius*.216,
                        pick(("ffcd53", "faa736", "ffdc73")), 1, 6)


def conifer(x, z, h, r):
    roots(x, z, .76*r)
    with finish("Bark"):
        limb([(x, 0, z, .31*r), (x+.018, h*.35, z, .195*r),
              (x-.028, h*.66, z, .104*r), (x, h, z, .009)], "7c563e", 7)
    for i in range(41):
        t = i/41
        origin = np.array([x+.02*cos(4*t), h*(.29+.71*t), z])
        length = r*rand(.75, 1.11)*(1-.82*t*t)
        spray(origin, i*2.4+rand(-.38, .38), length, length*(t-.49)+.096*t**8, yew, 8)


def ivy(x, y, z, drop):
    tip = (x, y, z)
    for i in range(6):
        end = (tip[0]+rand(-.044, .044), tip[1]-drop/6, tip[2]+rand(-.019, .025))
        with finish("Bark"):
            m.rod(tip, end, .009, "665534", 4)
        spray(np.array(tip), .56+2*(i%2), rand(.073, .116), -.061, fern, 4)
        tip = end
