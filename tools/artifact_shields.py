"""Bowed shield boards, forged rims and heraldic fittings in the inventory art's frame."""
from math import cos, sin, pi

import numpy as np

from artifact_solids import angles


def board(m, x, y, edge, depth=1):
    # The concentric sections return from the hollow back over the rolled lip
    # to the crowned face. Use broad panels away from the narrow rim.
    m.loft([[(x+(u-x)*r, y+(v-y)*r, depth*z) for u, v in edge]
            for r, z in ((.33, 6), (.65, 2), (.95, -9), (.99, -8),
                         (1, -5), (1, 2), (.96, 6), (.915, 5), (.89, 2),
                         (.65, 10), (.37, 15))])
    # Hide-wrapped centre grip, anchored in the recess on the back.
    m.sweep([(x, y-27, 5, 6), (x, y-22, -9, 5), (x, y-15, -13, 4),
             (x, y+15, -13, 4), (x, y+22, -9, 5), (x, y+27, 5, 6)], 7)


def reflected(half):
    return half + [(182-x, y) for x, y in half[-2:0:-1]]


def boss(m, x, y, radius, height, count=16):
    m.loft([[(x+radius*r*cos(a), y+radius*r*sin(a), 13+height*z)
             for a in angles(count)] for r, z in
            ((.97, 0), (1, .17), (.94, .29), (.81, .29), (.75, .58), (.58, .81), (.32, .96))])


def squire(m):
    board(m, 91, 90, [(91+80*cos(a), 90+81*sin(a)) for a in angles(32)])
    boss(m, 91, 87, 25, 22, 20)
    for a in angles(12):
        m.ball((91+76*cos(a), 90+77*sin(a), 5), (2.7, 2.7, 2.3), 5, 3)


def ash(m):
    board(m, 91, 85, reflected([(91, 9), (111, 17), (128, 25), (140, 31),
                                (139, 56), (136, 81), (130, 105), (121, 127),
                                (110, 147), (100, 162), (91, 172)]))
    for i, a in enumerate(angles(16)):
        reach = 38 if i % 2 == 0 else 28
        m.sweep([(91+r*cos(a+offset), 62+r*sin(a+offset), 17-r*.14, width, width*.65)
                 for r, offset, width in ((7, 0, 3), (18, .07, 2.3), (reach, 0, .45))], 5)
    boss(m, 91, 62, 10, 12, 12)


def dwarven(m):
    board(m, 91, 90, reflected([(91, 14), (125, 14), (153, 12), (165, 12), (168, 17),
                                (168, 50), (169, 91), (170, 134), (171, 166),
                                (168, 170), (129, 168), (91, 168)]))
    for side in (-1, 1):
        for end in (-1, 1):
            x, y = 91+side*65, 90+end*64
            m.bezel(x, y, 4, 0, 0, 10, shape=[(side*u, end*v) for u, v in
                    [(-27, 14), (-27, 4), (-11, -6), (3, -26), (14, -26),
                     (14, 11), (11, 15)]])
            m.ball((x, y, 13), (8, 8, 7), 8, 5)
            for u, v in ((-19, 2), (3, -17)):
                m.ball((x+u*side, y+v*end, 9), (5, 5, 6), 6, 4)
        # Interlaced bands frame the forged ancestor's face.
        m.sweep([(91+side*x, y, z, 5, 4) for x, y, z in
                 [(0, 25, 8), (31, 54, 16), (68, 87, 10), (35, 122, 15), (0, 156, 8)]], 6)
        m.sweep([(91+side*x, y, z, r, r*.8) for x, y, z, r in
                 [(33, 44, 13, 3), (29, 68, 18, 5), (33, 84, 19, 4),
                  (26, 105, 18, 6), (31, 131, 12, 3)]], 6)
        m.sweep([(91+side*3, 70, 24, 5), (91+side*14, 63, 23, 6),
                 (91+side*25, 62, 17, 3)], 7)
    m.sweep([(91, y, z, r, d) for y, z, r, d in
             [(54, 14, 7, 5), (66, 17, 22, 8), (85, 17, 23, 10),
              (104, 18, 19, 9), (119, 17, 12, 8), (138, 12, 4, 3)]], 12)
    m.sweep([(91, 71, 23, 3), (91, 87, 30, 6), (91, 91, 27, 4)], 8)


def lizard(m):
    board(m, 91, 88, [(91+68*cos(a), 88+68*sin(a)) for a in angles(24)], 1.5)
    # Jointed bone ferrules around the scales.
    for a in angles(12):
        m.sweep([(91+70*cos(a)-u*sin(a), 88+70*sin(a)+u*cos(a), z, r)
                 for u, r, z in ((-18, 5, 4), (-15, 8, 4), (-10, 5, 5),
                                 (10, 5, 5), (15, 8, 4), (18, 5, 4))], 7)
    for i in (-1, 0, 1):
        m.sweep([(91+u*.77+i*14, 88-u*.64+i*16, z-4*abs(i), r, d)
                 for u, z, r, d in ((-48, 10, 4, 2), (-31, 17, 13, 7), (0, 21, 14, 8),
                                    (33, 16, 11, 6), (52, 9, 2, 1))], 8)


def ogre(m):
    # Unequal saw cuts and split ends in the stolen door.
    for i, (x, y, stop, width) in enumerate([(31, 21, 154, 9), (47, 15, 159, 9),
                                              (66, 11, 164, 10), (89, 10, 172, 12),
                                              (110, 13, 161, 10), (128, 15, 153, 9),
                                              (146, 19, 155, 9), (160, 25, 133, 6)]):
        z = 10-((x-90)/21)**2
        drift = (90-x)*.12
        m.loft([[(x+t*drift+u*width*scale, y+t*(stop-y)+u*slope, z+v*9*scale)
                 for u, v in ((-.8,-1),(.8,-1),(1,-.7),(1,.7),(.8,1),(-.8,1),(-1,.7),(-1,-.7))]
                for t, scale, slope in ((0,.84,(x-88)*.05), (.025,1,1), (.37,1,0),
                                        (.72,.98,0), (.93,.93,2), (1,.56,(-1)**i*4))])
        m.ball((x, y+10, z+9), (3, 3, 3), 6, 4)
    for y, x in ((46, 30), (125, 32)):
        m.lathe((x,y-18,11), (x,y+18,11),
                [(0,5),(.1,7),(.23,6),(.27,5),(.32,7),(.69,7),(.75,5),(.9,6),(1,5)], 9)
        m.sweep([(x-14, y+2, 6, 7, 5), (x, y, 11, 9, 5), (50, y-1, 18, 8, 5),
                 (72, y-3, 20, 7, 4), (83, y-5, 20, 1, 2)], 8)
        for u in (43, 58, 72):
            m.ball((u, y-2, 23), (2.6, 2.6, 3), 6, 4)


def lion(m):
    board(m, 91, 88, reflected([(91, 20), (117, 24), (141, 30), (157, 36), (156, 56),
                                (154, 76), (150, 94), (143, 111), (134, 127),
                                (122, 143), (107, 157), (91, 172)]))
    for s in (-1, 1):
        # The tips of the overlapping pinions clear the edge of the shield.
        for i in range(5):
            m.sweep([(91+s*x, y, z, r, d) for x, y, z, r, d in
                     [(7+i*4, 26-i*2, 9, 3, 4), (24+i*6, 18+i*2, 14, 7, 6),
                      (44+i*4, 23+i*4, 9, 6, 4), (76-i*6, 20+i*6, 7, 1, 1)]], 7)
        for x,y in [(61,58), (57,83), (49,106), (39,127), (21,148)]:
            m.ball((91+s*x, y, 5), (2.6, 2.6, 3), 5, 3)
    # Raised lion rampant, with a curling tail and separate paws.
    m.sweep([(94,40,12,6), (92,55,18,14), (87,72,18,11),
             (99,87,16,7), (94,104,17,11), (87,109,16,6)], 10)
    for path in [[(85,65),(72,62),(61,48)], [(87,70),(75,76),(55,80)],
                 [(92,99),(79,96),(68,112)], [(95,101),(105,112),(99,126)],
                 [(98,95),(117,88),(107,68),(113,51),(125,57)]]:
        m.sweep([(x, y, 18, 4 if i == 0 else 3) for i,(x,y) in enumerate(path)], 7)


def sentinel(m):
    board(m, 91, 90, reflected([(91, 12), (117, 14), (131, 15), (136, 18), (136, 43),
                                (136, 90), (136, 145), (136, 163), (131, 166), (116, 169),
                                (91, 171)]))
    # Stone wheel in a cast bronze setting.
    m.loft([[(92+r*cos(a), 79+r*sin(a), z) for a in angles(24)]
            for r,z in ((22, 9), (25, 10), (25, 14), (23, 17), (21, 15))], closed=True)
    for a in angles(8):
        m.sweep([(92+r*cos(a), 79+r*sin(a), 16, 1.8, 3) for r in (3, 13, 23)], 6)
    boss(m, 92, 79, 6, 9, 10)
    for x in (54, 128):
        for y in (61, 114):
            m.bezel(x, y, 5, 0, 0, 10, shape=[(-9,-4),(9,-4),(9,4),(-9,4)])
    for y in (18, 162):
        m.bezel(91, y, 5, 0, 0, 10, shape=[(-5,-9),(5,-9),(5,9),(-5,9)])


SHIELDS = {
    "squires-shield": squire, "aegis-of-ash": ash, "shield-of-the-dwarven-lords": dwarven,
    "buckler-of-the-lizard-king": lizard, "targ-of-the-rampaging-ogre": ogre,
    "lions-shield-of-courage": lion, "sentinels-shield": sentinel,
}
