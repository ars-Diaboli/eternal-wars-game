"""Neutral smithwork, storm tattoos and braided hair for the mountain clans."""
from math import cos, sin, tau

import numpy as np

from roster.academy_sculpt import Forge, breastplate, gauntlet, helm, pauldron, sabaton, sweep
from skin import (BRONZE, EDGE, FUR, GOLD, LIGHT, METAL, SIDES, X, Y, Z, unit, v)

FLESH, BRASS = 10, 13
ICE, SILVER, WOOL, IRON = '85ceff', 'd4deeb', '938e92', '59515d'


def golden_guardian(m, spine, head, limbs):
    forge = Forge(m, False)
    forge.mat = BRASS
    forge.plate, forge.trim, forge.dark, forge.bright = 'da9738','f5ba52','4a2817','ffde78'
    breastplate(forge, spine)
    helm(forge, head)
    c = v(.031, 1.063)
    # A strip of blue fire sits just inside the slit under the helmet rim.
    arc = [c+v(.111*cos(a),.008,.109*sin(a)) for a in np.linspace(-1.32,1.32,29)]
    sweep(m, head, '3d99fa', arc, [.009]*len(arc), 10, LIGHT, 'a2eeff', Y)
    forge.studs(head, c-.031*Y, .119,.117,18)
    forge.studs(spine, v(0,.714), .206,.223,24,.042)
    for s in SIDES:
        thigh, shin, foot, upper, fore, grip = limbs[s]
        sabaton(forge, s, thigh, shin, foot)
        pauldron(forge, s, upper, fore, grip)
        gauntlet(forge, s, fore, grip, False)
        forge.foliage(spine,v(.185,.84,.127*s),unit(X+s*.53*Z),.104)
        a,b = m.joints[upper][2],m.joints[fore][2]
        forge.foliage(upper,a+v(.149,.003,s*.046),X,.106)
        forge.foliage(fore,b+v(.144,-.118,s*.016),unit(X+.53*Y),.112)
    # Blue enamel in a raised, eight-pointed compass, curved to the cuirass.
    p = v(.225,.822)
    for j in range(8):
        a = tau*j/8
        u = cos(a)*Z+sin(a)*Y
        length = .111 if j%2 == 0 else .069
        tip = p+u*length-.026*(length/.111)**2*X
        m.vane(spine,p-.021*u,tip,.027,X,BRONZE,EDGE,BRASS,.26)
        m.vane(spine,p-.014*u+.012*X,tip+.006*X,.019,X,'20377b','437ad2',METAL,.29)
    forge.boss(spine,p+.017*X,X,.016)


def elder(m, head, beard, c, storm):
    # Brow, hollow cheeks, angular jaw and the curve over the back of the skull.
    levels = [(-.099,.044,.094,.038),(-.079,.052,.098,.058),(-.057,.069,.096,.065),
              (-.039,.074,.088,.062),(-.022,.075,.088,.07),(-.014,.077,.089,.073),
              (0,.081,.078,.073),(.015,.09,.093,.076),(.033,.098,.091,.077),
              (.057,.097,.083,.073),(.074,.091,.073,.065),(.094,.071,.051,.041),
              (.103,.048,.02,.025),(.107,.025,.001,.012)]
    first = len(m.xyz)
    n = 48
    for i,(y,rear,front,span) in enumerate(levels):
        for j in range(n):
            angle = tau*j/n
            a,b = cos(angle), -sin(angle)
            cheek = max(0,1-abs(abs(b)-.55)*4)
            depth = a*(front if a>0 else rear)
            if a>0:
                depth += cheek*(.01 if i in (4,5) else -.011 if i in (2,6) else 0)
            m.point(head,c+v(depth,y,span*b),'5f7194' if i in (2,6) else '8a9eb9',FLESH)
        if i:
            m.join(first+(i-1)*n,n)
    for j in range(1,n-1):
        a = first+(len(levels)-1)*n
        m.tris.extend([(first,first+j+1,first+j),(a,a+j,a+j+1)])
    m.loft(head,'899bb5',[(c+v(x,y),d,w,tint) for x,y,d,w,tint in [
        (.096,-.038,.011,.014,'4c5369'),(.104,-.029,.017,.021,'91a2bc'),
        (.104,-.022,.017,.017,'a6b0bd'),(.093,-.011,.013,.011,'8c9bbb'),
        (.082,.015,.013,.012,'7c8fa9'),(.074,.029,.008,.013,'859ab7')]],20,FLESH,smooth=3)
    for side in SIDES:
        s = Z*side
        eye = c+v(.076,.0005)+.036*s
        m.oval(head,'272736',eye,(.009,.010,.022),16,FLESH)
        m.oval(head,ICE if storm else 'a2c6e1',eye+.006*X,(.005,.005,.014),16,LIGHT if storm else FLESH)
        if not storm:
            m.oval(head,'152339',eye+.010*X,(.002,.005,.004),12,FLESH)
        for k in SIDES:
            path = [eye+.012*X+.019*t*s-.008*t*X+(.003*t+k*.006*(1-t*t))*Y
                    for t in np.linspace(-1,1,13)]
            sweep(m,head,'576483',path,[.0028]*13,8,FLESH)
        m.oval(head,'494453',c+v(.109,-.033)+.013*s,(.008,.004,.006),12,FLESH)
        m.oval(head,'6d7897',c+v(-.016,-.016)+.074*s,(.021,.038,.014),14,FLESH)
        helix = [c+v(-.015+.015*cos(a),-.014+.028*sin(a))+.084*s for a in np.linspace(-2,3,17)]
        sweep(m,head,'9caabe',helix,[.005]*17,10,FLESH)
        for j in range(13):
            root = c+v(.095,.008+j*.0006)+.012*s
            sweep(m,head,WOOL,[root,root+v(-.009,.007)+.028*s,
                  root+v(-.033,.014+.005*sin(j))+.054*s],[.004,.003,.0007],6,FUR,SILVER)
        for j in range(16):
            p = c+v(.112,-.043+.006*sin(j*1.5))+.005*s
            sweep(m,beard,'d8d6ce',[p,p+.024*s+.013*X,p+.047*s+.011*X-.026*Y,
                  p+.058*s+.006*X-.063*Y-.0012*j*Y],[.005,.006,.003,.0005],7,FUR,WOOL)
    m.loft(beard,WOOL,[(c+v(.124,-.233),.029,.049),(c+v(.092,-.137),.051,.077),
                       (c+v(.062,-.083),.055,.094),(c+v(.037,-.039),.05,.072)],24,FUR,smooth=3)
    for group in (-1,0,1):
        root = c+v(.109-.061*abs(group),-.061,.067*group)
        tip = c+v(.171,-.333+.096*abs(group),.065*group)
        r = .021-.006*abs(group)
        direction = unit(tip-root)
        # Three strands pass over and under. Several finer fibres lie on each one.
        for j in range(3):
            phase = tau*j/3
            points = []
            for t in np.linspace(0,1,42):
                a = t*tau*2.35+phase
                points.append(root+t*(tip-root)+.041*sin(t*3)*X+r*(cos(a)*Z+.55*sin(2*a)*X))
            sweep(m,beard,'ccc7c1',points,[r*.91]*42,12,FUR,SILVER)
            for k in range(3):
                offset = (.69+.07*k)*r*X+(k-1)*.38*r*Z
                sweep(m,beard,WOOL,[p+offset for p in points],[.0017]*42,5,FUR,'f0ede6')
        m.loft(beard,GOLD,[(tip+t*direction,r*w,r*w,col) for t,w,col in [
            (-.033,1.77,BRONZE),(-.029,1.92,EDGE),(-.024,1.84,GOLD),
            (-.013,1.75,BRONZE),(-.009,1.89,EDGE),(-.005,1.74,BRONZE)]],24,BRASS,direction,Z)
        for k in range(15):
            angle = tau*k/15
            p = tip+r*(cos(angle)*X+sin(angle)*Z)
            m.vane(beard,p-.016*direction,tip+.066*direction+.011*cos(angle)*Z,
                   .009,unit(X+.53*sin(angle)*Z),SILVER,WOOL,FUR,.69)
    if storm:
        m.loft(head,'8c7449',[(c-.005*X+y*Y,r,r*.9,tint) for y,r,tint in [
            (.025,.099,GOLD),(.029,.102,EDGE),(.035,.1,BRONZE),(.057,.098,'806338'),
            (.059,.1,GOLD),(.064,.094,EDGE)]],48,BRASS)
        for i in range(16):
            d = v(cos(tau*i/16),0,sin(tau*i/16))
            p = c+.05*Y+.094*d
            m.vane(head,p-.02*Y,p+.013*d+(.069 if i%2==0 else .032)*Y,.015,d,BRONZE,EDGE,BRASS,.47)
            m.oval(head, '67beff',p+.005*d,(.006,.008,.006),10,LIGHT)
    else:
        for i in range(3):
            path = [c+v(.09*cos(t),.037+.013*i,.076*sin(t)) for t in np.linspace(-1.34,1.34,31)]
            sweep(m,head,ICE,path,[.0015]*31,6,LIGHT)


def fist(m, wrist, p, axis, sign, upper, shoulder, elbow, skin, storm):
    # Flexion follows the haft, with the little finger drawn farther into the palm.
    u = unit(np.cross(axis,Y))*-1
    up = unit(np.cross(axis,u))
    if np.dot(up,Y) < 0:
        up = -up
    m.loft(wrist,skin,[(p+x*u+y*up,r,d) for x,y,r,d in [
        (-.078,.009,.038,.033),(-.052,.012,.067,.041),(-.014,.046,.069,.028),
        (.015,.049,.061,.023),(.039,.032,.054,.014)]],18,FLESH,u,axis,smooth=3)
    for i in range(4):
        r = .019-.001*i
        h = p+sign*(i-1.5)*.032*axis
        path = [h+x*u+y*up for x,y in [
            (-.033,.042),(.009,.051),(.033,.043),(.048,.019),
            (.047,-.011),(.032,-.038),(.011,-.043),(-.012,-.038)]]
        sweep(m,wrist,skin,path,[r*q for q in (1,1.08,1.13,.91,1,.84,.74,.57)],14,FLESH,'8798ae',axis)
        m.oval(wrist,'a8abb4',path[-2]-.012*up,(.009,.004,.009),10,FLESH)
        for j in (2,4,5):
            point = path[j]
            m.oval(wrist,'8999ad',point,(r,1.04*r,r),10,FLESH)
    base = p-.049*axis*sign
    sweep(m,wrist,skin,[base-.061*u,base-.034*u-.031*up,base-.053*up,
          base+.022*u-.054*up+.019*sign*axis,base+.037*u-.045*up+.036*sign*axis],
          [.033,.031,.027,.022,.018],16,FLESH,'8e9db5')
    # Tattoo lines follow the actual outer biceps, with a second branch at the elbow.
    for i in range(4):
        path = []
        for j in range(26):
            t = .25+.59*j/25
            a = -.58+i*.44+.21*sin(14*t+i)+(.041*cos(j*3) if storm else 0)
            center = shoulder*(1-t)+elbow*t+.019*X
            radius = .11-.027*t
            path.append(center+radius*(X*sin(a)+sign*Z*cos(a)))
        sweep(m,upper,'5c9ee7' if storm else 'a2b7c8',path,
              [.0018+.001*cos(tau*j/25) for j in range(26)],7,LIGHT if storm else FLESH,ICE)
    if storm:
        f = Forge(m,True)
        f.plate,f.trim = '756253','c09956'
        f.shell(upper,shoulder,[(-.102,.113,.124,BRONZE),(-.096,.124,.144,GOLD),
                (-.09,.125,.148,EDGE),(-.083,.122,.147,BRONZE),(-.047,.123,.14,'826750'),
                (-.033,.122,.136,GOLD),(.003,.113,.125,'816c52'),(.045,.1,.104,IRON)],.025)
        f.studs(upper,shoulder-.071*Y,.123,.146,19,.025)


def knot(m, bone, p, axis, across, normal, width, length):
    for side in SIDES:
        path = [p+t*length*axis+width*side*cos(t*tau*4)*across
                + .003*side*sin(t*tau*4)*normal for t in np.linspace(0,1,55)]
        sweep(m,bone,'cb9b55',path,[.0035]*len(path),5,BRASS,EDGE)


def regalia(m, spine, sash, mantle, weapon, pivot, axis, storm):
    f = Forge(m,True)
    f.plate, f.trim = '6b6053', 'bf965f'
    # Five rows of split, wind-combed fur at each shoulder.
    for s in SIDES:
        for row in range(5):
            for i in range(28):
                a = (i+row*.43)*tau/42-.31
                normal = v(cos(a),0,s*sin(a))
                root = v(-.042,1.095-.02*row,.154*s)+(.072+.012*row)*normal
                length = .092+.024*sin(i*7+row*3)
                tip = root+(.085+.01*cos(i*3))*normal-length*Y-.017*X
                path = [root, root+.038*normal+.013*Y, (root+tip)*.5+.03*Y+.024*normal,
                        tip+.015*Y+.006*normal,tip]
                sweep(m,spine,('948777','635956','a29286')[(i+row)%3],path,
                      [.012,.017,.013,.006,.0008],7,FUR,'cebcaa')
        # Two stamped clasps pin the fur into the harness.
        boss = v(.145,.988,.142*s)
        f.boss(spine,boss,X,.044)
        f.studs(spine,boss+.016*X,.033,.033,12,axis=X,across=Y)
        knot(m,sash,v(.212,.536,.037*s),unit(v(.026,-.34)),Z,X,.012,.277)
    f.boss(0,v(.184,.601),X,.055)
    f.studs(0,v(.195,.602),.046,.046,16,axis=X,across=Y)
    for i in range(12):
        a = i*tau/12
        m.vane(0,v(.218,.602),v(.205,.602+.043*cos(a),.043*sin(a)),.009,X,
               BRONZE,EDGE,BRASS,.21)
    # Leather binding spirals around the shaft, leaving the raised rings exposed.
    normal = unit(np.cross(axis,Y))
    edge = unit(np.cross(normal,axis))
    for i in range(3):
        bottom,top = [(-.388,-.26),(-.115,.118),(.273,.388)][i]
        path = [pivot+t*axis+.026*(normal*cos(t*252)+edge*sin(t*252))
                for t in np.linspace(bottom,top,160)]
        sweep(m,weapon,'875936',path,[.0034]*160,6,7,'be955c')
    center = pivot+.485*axis
    for s in SIDES:
        if storm:
            p = center+s*.133*edge
            f.studs(weapon,p,.106,.106,12,axis=edge,across=normal)
            for t in SIDES:
                root = p+.1*t*normal
                tip = center+s*.185*edge+.061*t*normal+.104*axis
                spark = [root+j*(tip-root)+.008*sin(j*39)*edge+.01*cos(j*17)*axis
                         for j in np.linspace(0,1,17)]
                sweep(m,weapon,ICE,spark,[.0029]*17,6,LIGHT,'e9ffff')
        else:
            for t in SIDES:
                scale = 1 if t<0 else .69
                p = center+.032*s*normal+.147*scale*t*edge-.091*scale*axis
                knot(m,weapon,p,axis,edge,normal*s,.025*scale,.18*scale)
        if storm:
            # Engraved edging falls with the animated cloak.
            path = [v(-.115-.28*t,.935-.72*t,(.195+.108*t)*s) for t in np.linspace(0,1,22)]
            sweep(m,mantle,'c4964c',path,[.007]*22,8,BRASS,EDGE)
