"""Neutral smithwork, storm tattoos and braided hair for the mountain clans."""
from math import cos, exp, sin, tau

import numpy as np

from roster.academy_sculpt import Forge, breastplate, gauntlet, helm, plate_fit, pauldron, sabaton, sweep
from skin import (BRONZE, EDGE, FUR, GOLD, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v)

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
    arc = [c+v(.113*cos(a),.008,.108*sin(a)) for a in np.linspace(-1.05,1.05,37)]
    sweep(m, head, '3d99fa', arc, [.007]*len(arc), 10, LIGHT, 'a2eeff', Y)
    # A high bevor with a single narrow opening and a flanged collar.
    forge.shell(head, c, [(-.094,.124,.121,BRONZE),(-.081,.126,.124,EDGE),
                (-.075,.125,.122,forge.plate),(-.006,.118,.115,forge.plate),
                (.0,.118,.115,GOLD),(.002,.109,.106,forge.dark)], n=56)
    forge.shell(spine, v(0,.935), [(-.039,.176,.175,BRONZE),(-.027,.179,.182,GOLD),
                (-.02,.18,.18,EDGE),(.018,.156,.159,forge.plate),(.021,.158,.162,GOLD),
                (.028,.157,.16,EDGE),(.032,.144,.147,BRONZE)], peak=-.018, n=56)
    forge.studs(head, c-.053*Y, .124,.121,18)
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
    plate_fit(m, head, limbs, False)
    # The gold sentinel has longer legs, a cylindrical helm and less of
    # a brim than the iron sentinel. Keep the brow clear of the collar.
    points = np.asarray(m.xyz)
    skull = np.asarray(m.bones)[:,0] == head
    y = points[:,1].copy()
    points[:,1] = np.interp(y,[0,.09,.33,.54,.85,1.,1.16],[0,.1,.369,.598,.901,1.041,1.209])
    points[:,2] *= np.interp(y,[0,.3,.56,.73,.9,1.04],[.92,.94,.9,.95,1.,.97])
    curve = np.interp(y[skull],[.966,1.044,1.07,1.103,1.18],[1.,1.,.9,.94,.99])
    points[skull,0] = .037 + (points[skull,0]-.048)*curve
    points[skull,2] *= curve
    points[skull,1] += .011
    m.xyz = list(points)


def elder(m, head, beard, c, storm):
    # Brow, hollow cheeks, angular jaw and the curve over the back of the skull.
    levels = [(-.099,.044,.094,.038),(-.079,.052,.098,.058),(-.057,.069,.096,.065),
              (-.039,.074,.088,.062),(-.022,.075,.088,.07),(-.014,.077,.089,.073),
              (0,.081,.078,.073),(.015,.09,.093,.076),(.033,.098,.091,.077),
              (.057,.097,.083,.073),(.074,.091,.073,.065),(.094,.071,.051,.041),
              (.103,.048,.02,.025),(.107,.025,.001,.012)]
    first = len(m.xyz)
    n = 112
    heights = np.linspace(levels[0][0],levels[-1][0],85)
    profile = np.array(levels).T
    rear, front, span = [np.interp(heights,profile[0],row) for row in profile[1:]]
    base = colour('92a5bd' if storm else '8297b2')
    for i,y in enumerate(heights):
        for j in range(n):
            angle = tau*j/n
            a,b = cos(angle), -sin(angle)
            z = abs(span[i]*b)
            depth = a*(front[i] if a>0 else rear[i])
            tint = 1.
            if a>0:
                # Eye sockets set into one surface, with a steep supraorbital
                # shelf, hollow beneath the cheek and a continuous hooked nose.
                socket = exp(-((z-.032)/.019)**2-((y-.001)/.009)**2)
                ridge = exp(-((z-.034)/.034)**2-((y-.009-.19*z)/.009)**2)
                cheek = exp(-((z-.046)/.021)**2-((y+.03-.25*z)/.012)**2)
                fold = exp(-((z-.024+.42*(y+.032))/.004)**2-((y+.044)/.016)**2)
                bridge = exp(-(z/.011)**2-((y+.008)/.029)**2)
                tip = exp(-(z/.013)**2-((y+.027)/.011)**2)
                ala = exp(-((z-.014)/.008)**2-((y+.028)/.007)**2)
                furrow = exp(-((z-.006)/.0025)**2-((y-.021)/.013)**2)
                depth += a*(.011*ridge-.006*socket+.011*cheek-.005*fold
                            +.018*bridge+.021*tip+.014*ala-.002*furrow)
                tint += .08*cheek+.1*ridge-.45*socket-.24*fold-.21*furrow
                if not storm:
                    # The ink follows the forehead, even in profile.
                    d = abs((y-.044-.8*z*z+.006) % .012-.006)
                    tint += .37*exp(-(d/.0016)**2) if .036<y<.075 else 0
            m.point(head,c+v(depth,y,span[i]*b),base*tint,FLESH)
        if i:
            m.join(first+(i-1)*n,n)
    for j in range(1,n-1):
        a = first+(len(heights)-1)*n
        m.tris.extend([(first,first+j+1,first+j),(a,a+j,a+j+1)])
    for side in SIDES:
        s = Z*side
        eye = c+v(.066,0)+.032*s
        m.oval(head,'313647',eye,(.009,.007,.015),16,FLESH)
        m.oval(head,ICE if storm else 'a2b3c9',eye+.006*X,(.004,.004,.011),16,LIGHT if storm else FLESH)
        if not storm:
            m.oval(head,'152339',eye+.009*X,(.002,.0038,.0038),12,FLESH)
        for k in SIDES:
            path = [eye+(.011-.007*t-.006*t*t)*X+.016*t*s+(.002*t+k*.005*(1-t*t))*Y
                    for t in np.linspace(-1,1,19)]
            sweep(m,head,'687c97' if k<0 else '526380',path,
                  [(.0021+.0018*abs(t),.004+.003*t) for t in np.linspace(-1,1,19)],10,FLESH,across=Y)
        m.oval(head,'43455a',c+v(.107,-.033)+.012*s,(.005,.002,.005),12,FLESH)
        ear = c+v(-.013,-.012)+.066*s
        m.loft(head,'798ea8',[(ear+v(x,y)+z*s,r,w) for x,y,z,r,w in [
            (.008,-.034,.001,.005,.006),(.006,-.025,.002,.011,.011),
            (.001,-.012,.003,.014,.012),(-.003,.009,.006,.018,.013),
            (-.007,.023,.009,.016,.009),(-.009,.029,.009,.006,.005)]],24,FLESH,smooth=4)
        helix = [ear+v(-.004+.014*cos(a)-.006*sin(a),.002+.025*sin(a))
                 +(.014+.005*sin(a))*s for a in np.linspace(-1.3,4.52,27)]
        sweep(m,head,'95a7bb',helix,[.0034]*27,10,FLESH)
        m.oval(head,'53607d',ear+v(.002,-.006)+.014*s,(.007,.013,.002),14,FLESH)
        sweep(m,head,'869ab5',[ear+v(x,y)+z*s for x,y,z in
              [(.008,-.017,.014),(-.003,-.012,.016),(-.007,.0,.019),(.002,.012,.018)]],
              [.002,.003,.003,.001],10,FLESH)
        for j in range(12):
            root = c+v(.098,.008+j*.00055)+.011*s
            sweep(m,head,'878791',[root,root+v(-.005,.006)+.022*s,
                  root+v(-.024,.012)+.039*s,root+v(-.045,.009+.003*sin(j))+.05*s],
                  [.0019,.0023,.0018,.0006],7,FUR,SILVER)
        for j in range(22):
            p = c+v(.083,-.045+.004*sin(j*1.5))+.002*s
            sweep(m,beard,'c4c3bf',[p,p+.011*s+.024*X,p+.023*s+.029*X-.005*Y,
                  p+.039*s+.031*X-.023*Y,p+.05*s+.028*X-.056*Y-.0013*j*Y],
                  [.002,.004,.005,.003,.0005],7,FUR,WOOL)
        for j in range(24):
            root = c+v(.009+.002*j,-.027-.003*sin(j))+.053*s
            sweep(m,beard,'a5a1a1',[root, root+v(.006,-.022)+.012*s,
                  root+v(.018,-.042)+.021*s,root+v(.035,-.069-.003*sin(4*j))+.02*s],
                  [.001,.005,.006,.001],7,FUR,SILVER)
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
    fit_clansman(m, spine, weapon, storm)


def fit_clansman(m, spine, weapon, storm):
    """Expose the neck between the fur tips and lengthen the visible legs."""
    m.angle_normals = True
    for sign in SIDES:
        # Sternomastoid rising behind the jaw, beside the descending braid.
        sweep(m,spine,'7186a8',[v(.107,.982,.05*sign),v(.086,1.027,.058*sign),
              v(.059,1.073,.063*sign),v(.037,1.139,.059*sign)],
              [.029,.024,.016,.009],16,FLESH)
    points = np.asarray(m.xyz)
    bones = np.asarray(m.bones)[:,0]
    h = points[:,1].copy()
    stations = [0,.08,.28,.4,.52,.62,.75,.9,1.02,1.15,1.32]
    points[:,1] = np.interp(h,stations,[0,.09,.319,.446,.559,.658,.783,.917,1.01,1.15,1.32])
    points[:,2] *= np.interp(h,stations,[.9,.9,.91,.94,.9,.88,.92,.94,.9,.84,.84])
    points[:,0] *= np.interp(h,stations,[.95,.94,.93,.95,.93,.91,.92,.95,.95,.94,.94])
    for i,(name,parent,pivot) in enumerate(m.joints):
        mask = bones == i
        if name.startswith(('Skull_', 'Plume_')):
            scale = .94 if storm else .92
            points[mask,0] += .008
            points[mask,1] = 1.174+(h[mask]-1.155)*scale
            if name.startswith('Plume_'):
                points[mask,2] *= .93
        elif i == weapon or parent == weapon:
            # Preserve the contact points and a rigid, straight haft.
            points[mask] = np.asarray(m.xyz)[mask]*v(.94,.94,.94)+.061*Y
        elif i == spine:
            fur = mask & (np.asarray(m.finish)[:,0] == FUR)
            points[fur,1] -= .026*np.clip((h[fur]-.88)/.14,0,1)
        elif name.startswith('Support_'):
            # Taper the biceps into the elbow while keeping the deltoid full.
            points[mask,2] *= np.interp(h[mask],[.65,.78,.91],[.96,1.,1.02])
    m.xyz = list(points)
