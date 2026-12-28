"""Hollow circlets and open visors for the eight painted headpieces."""

from math import cos, sin, pi

import numpy as np

from artifact_solids import angles


def band(m, x, y, radius, depth, rise, height, thickness, n=32, wave=0, count=8):
    # The front of the circlet hangs lower in the painting. Cut scallops in
    # the upper edge between settings but keep the lower hoop continuous.
    sections = []
    for t in angles(n):
        low = y + rise*cos(t)
        high = low-height-wave*(.5+.5*cos(count*t))**2
        sections.append([(x+(radius-b)*sin(t), h, (depth-b)*cos(t))
                         for b,h in [(0,low),(0,high),(thickness,high),
                                     (thickness,low)]])
    m.loft(sections, True)


def feather(m, path, n=6):
    # A folded vane along a raised central quill.
    shape = [(1,0),(.28,.62),(0,1.35),(-.28,.62),(-1,0),(0,-.7)]
    m.sweep(path,section=shape)
    if n > 0:
        m.sweep([(x,y,z+d*1.14,max(.36,w*.09)) for x,y,z,w,d in path],n)


def scholar(m):
    m.loft([[(92+w*sin(t),y+cos(t)*10,d*cos(t)) for t in angles(24)]
            for y,w,d in [(81,41,38),(91,49,42),(99,53,45),(104,51,43),
                          (119,53,44),(123,51,42),(122,46,37),(91,43,35),(84,37,33)]],
           closed=True)
    corners = [(10,82,10),(87,37,-61),(170,61,-12),(78,104,61)]
    m.loft([[(92+(x-92)*scale,y+dy,z*scale) for x,y,z in corners]
            for dy,scale in [(3,.98),(2,1),(-1,1),(-3,.97)]])
    m.ball((94,59,3),(8,5,8),10,5)
    m.sweep([(94,59,5,1.8),(71,68,26,2),(55,76,45,2),(46,87,51,2),
             (44,100,52,1.6)],7)
    m.ball((44,102,52),(5,5,5),7,4)
    for i in range(-2,3):
        m.sweep([(44+i,104,52,1.7),(44+i*2,117,52-abs(i),2.6),
                 (42+4*i,138-abs(i)*3,54-abs(i),1.2)],5)
    feather(m,[(118,126,37,.9,.7),(123,111,39,2,1),(130,90,36,9,3),
               (144,68,31,11,4),(160,51,27,6,2),(166,49,26,.8,.4)])


def eye(m):
    band(m,90,84,78,59,20,9,3,36)
    # Interlaced silver tendrils gird the stone.
    for side in (-1,1):
        for s in (-1,1):
            m.sweep([(90+side*x,y+s*h,z,1.7) for x,y,z,h in [
                (18,103,59,6),(26,99,57,3),(34,95,55,-5),(45,92,51,-6),
                (54,91,45,1),(64,89,35,6),(72,88,24,4),(77,83,11,-2)]],6)
    m.bezel(85,101,58,27,24,17,22)
    m.ball((80,102,69),(17,20,12),16,9)


def ember(m):
    band(m,90,100,77,57,29,6,4,30)
    for side in (-1,1):
        m.sweep([(90+side*x,y,z,w) for x,y,z,w in [
            (0,141,61,1),(18,129,57,6),(42,122,47,5),(65,114,30,4),
            (77,100,5,6),(78,83,2,3),(72,67,0,.7)]],6)
        for x,y,z,w,h in [(14,128,56,28,92),(25,124,54,24,53),
                           (44,120,47,22,77),(66,109,33,8,47)]:
            m.sweep([(90+side*(x+w*u),y-h*v,z-9*v,r) for u,v,r in [
                (0,0,4),(.7,.23,3.8),(1,.6,3),(.89,.84,2),(.56,1,.6)]],6)
            m.sweep([(90+side*(x+w),y-h*.56,z-5,2.4),
                     (90+side*(x+w+7),y-h*.74,z-8,.4)],4)
    m.bezel(83,112,59,0,0,10,shape=[(0,-29),(21,-6),(18,11),(0,33),(-19,12),(-20,-6)])
    m.bezel(83,112,67,0,0,12,shape=[(0,-22),(16,0),(0,24),(-16,0)])


def magi(m):
    band(m,92,126,75,60,28,31,6,48,20,12)
    band(m,92,124,76,61,28,6,5,32)
    for i,t in enumerate(angles(12)):
        x,z = 92+70*sin(t),59*cos(t)
        y = 93+28*cos(t)
        h = 98 if i==0 else 76 if i%2==0 else 41
        m.sweep([(x,y-h*f,z,r) for f,r in [
            (0,8),(.3,5),(.53,3),(.58,6),(.62,3),(.925,2),(.96,3),(1,.7)]],7)
    m.bezel(92,134,60,30,30,9,16)
    m.bezel(92,134,66,21,21,7,18)
    for t in angles(4):
        m.sweep([(92+20*s*cos(t*.5),134+20*s*sin(t*.5),72,1.3) for s in (-1,1)],6)
    m.bezel(92,88,65,0,0,11,shape=[(0,-24),(13,-7),(12,5),(0,25),(-12,5),(-13,-7)])
    m.bezel(92,88,73,0,0,10,shape=[(0,-18),(7,-4),(6,6),(0,15),(-6,6),(-7,-4)])


def sallet(m, x, top, brow, w, offset, low, flare):
    # A single bowl with a rolled brim turning into the dark inner surface.
    # The rear and cheeks dip below the brow and splay into the neck guard.
    def ring(r, f, skirt=0):
        points = []
        for t in angles(32):
            a = cos(t+offset)
            drop = max(0,min(1,(.78-a)*8))
            # The near edge ends in a cheek point and the back clears the nape.
            length = .84 + .45*a
            edge = brow+(low-brow)*skirt*drop*length + 5*cos(t)
            width = w*r + skirt*drop*flare
            points.append((x+width*sin(t),top+(edge-top)*f,width*.93*cos(t)))
        return points
    m.loft([ring(*p) for p in [
        (.05,0),(.33,.07),(.6,.21),(.8,.38),(.93,.63),(.98,.77),
        (1.025,.8),(1.035,.96),(1,1),(.98,1,.12),(.96,1,.68),
        (.99,1,.95),(1,1,1),(.91,1,1),(.86,1,.63),(.87,.94,.02),
        (.86,.65),(.64,.36),(.38,.2),(.05,.13)]])


def seraph(m):
    sallet(m,77,48,97,39,.43,148,5)
    for s,x,z in [(1,106,28),(-1,29,10)]:
        # Primary feathers sweep back from the pivot, with shorter coverts below.
        for i in range(7):
            u = i/6
            dx = (37+19*sin(pi*u)-10*u) if s==1 else (47-38*u)
            height = 99-69*u
            feather(m,[(x,112+u*5,z,4,2),(x+dx*.38,112-height*.21,z-2,9,4),
                       (x+dx*.78,112-height*.58,z-7,8,4),
                       (x+dx*.97,112-height*.87,z-12,4,2),
                       (x+dx,112-height,z-15,.52,.45)],0)
        m.bezel(x,115,z+5,9,11,8,11)
    m.bezel(56,85,36,0,0,8,shape=[(0,-16),(13,-2),(0,16),(-12,0)])
    m.ball((56,86,42),(5,7,5),8,5)


def chaos(m):
    sallet(m,85,33,84,44,.53,143,12)
    m.loft([[(x+w*sin(a),y,d*cos(a)) for a in angles(14)]
            for x,y,w,d in [(82,32,1,1),(81,48,20,18),(82,64,35,34)]])
    for s,x,z in [(-1,46,-7),(1,122,13)]:
        path = ([(44,76,18),(26,59,15),(24,43,12),(30,28,8),(47,20,4),(54,13,2),(46,9,.6)]
                if s<0 else [(116,76,17),(131,57,14),(146,47,10),
                             (159,48,6),(168,54,3),(170,64,.55)])
        m.sweep([(a,b,z-i*2,r) for i,(a,b,r) in enumerate(path)],10)
        m.lathe((x-s*7,72,z),(x+s*7,65,z),[(0,17),(.3,19),(.8,17),(1,14)],10)
        m.sweep([(66+s*4,100,44,3,4),(66+s*11,99,42,4,5),
                 (66+s*24,96,34,4,6),(66+s*32,92,26,4,4)],6)
        # Cheek plates taper to leave the vertical sight slit open.
        m.loft([[(66+s*(3+w*f),y,z0-d*f*f+back) for f,back in [
            (0,0),(.3,0),(.78,0),(1,0),(1,-6),(.5,-7),(0,-5)]]
                for y,w,z0,d in [(98,32 if s<0 else 51,46,25),
                                 (116,26 if s<0 else 44,44,21),
                                 (148,17,42,16),(169,1,40,1)]])
    m.ball((68,105,24),(26,39,10),10,6)


def skull(m):
    sallet(m,82,18,81,61,.38,134,5)
    # A narrow ridge continues from the nasal down the back of the helmet.
    m.sweep([(56,86,59,2),(59,62,54,7),(68,36,46,8),(78,19,21,7),
             (91,14,-4,6),(100,19,-18,4)],8)
    m.ball((59,100,35),(38,32,18),14,9)
    for x,z,w in [(39,49,13),(83,58,19)]:
        m.loft([[(x+w*r*sin(t),104+17*r*cos(t),z+dz) for t in angles(12)]
                for r,dz in [(1.37,-11),(1.38,1),(1.25,7),(.94,9),(.84,6),(.76,-8)]],True)
    m.sweep([(56,104,55,3,4),(56,109,59,5,6),(55,126,57,10,4),
             (55,135,53,13,6),(55,144,49,18,9)],8)
    for j in range(8):
        m.lathe((41+j*4,137,53),(41+j*4,151-abs(j-4)*.5,55),
                [(0,2.1),(.7,2),(1,1.6)],6)
    feather(m,[(105,99,54,1,.5),(115,68,51,3,1),(128,45,43,11,4),
               (143,24,36,9,4),(165,10,29,.7,.5)])


def unicorn(m):
    sallet(m,100,35,95,48,.59,148,6)
    m.sweep([(90,46,34,20,13),(76,61,46,28,20),(64,74,55,26,17),
             (49,92,62,17,15),(41,106,67,12,13),(42,114,67,7,9)],14)
    # Tapered ridges on the horn, rising away from the brow.
    m.lathe((68,58,62),(14,10,79),
            [(i/20,(11-i*.53)*(.85 if i%2 else 1)) for i in range(21)],8)
    for x,z in [(76,31),(98,43)]:
        m.sweep([(x,54,z,8,6),(x-3,44,z,7,5),(x-6,29,z,.6,.6)],8)
    m.ball((84,68,63),(6,4,4),9,5)
    for i in range(6):
        x,y,z = 91+i*7,40+i*11,18+i*2
        m.sweep([(x,y,z,4),(x+15,y-4,z,10),(x+32,y+4,z-4,9),
                 (x+45,y+6,z-8,5),(x+53,y,z-12,.8)],7)


HELMS = {
    "scholars-cap": scholar, "crown-of-the-waning-eye": eye,
    "ember-crown": ember, "crown-of-the-supreme-magi": magi,
    "seraphs-helm": seraph, "helm-of-chaos": chaos,
    "skull-helmet": skull, "helm-of-the-alabaster-unicorn": unicorn,
}
