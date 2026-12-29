"""Neutral smithwork, storm tattoos and braided hair for the mountain clans."""
from math import cos, exp, sin, tau

import numpy as np

from roster.academy_plate import AcademyForge, arm, cuirass, leg
from roster.academy_sculpt import Forge, articulated_glove, plate_fit, sweep
from skin import (BRONZE, EDGE, FUR, GOLD, LIGHT, METAL, SIDES, X, Y, Z,
                  colour, curved_sections, unit, v)

FLESH, BRASS = 10, 13
ICE, SILVER, WOOL, IRON = '85ceff', 'd4deeb', '938e92', '59515d'


class Goldsmith(AcademyForge):
    """Octagonal seats and a polished head peened over the dark gasket."""
    def boss(self,joint,p,normal,radius=.011):
        d = unit(normal)
        guide = Y if abs(d[1])<.9 else X
        self.m.loft(joint,BRONZE,[(p+d*radius*t,w*radius,w*radius,col)
                    for t,w,col in ((-.48,.84,self.dark),(-.08,1.21,BRONZE),
                                    (.13,1.22,self.trim),(.19,1.08,self.bright),
                                    (.2,.89,self.dark),(.41,.89,self.trim),
                                    (.64,.78,self.plate),(.83,.56,self.trim),
                                    (.92,.25,self.bright))],16,BRASS,d,guide)


def golden_guardian(m, spine, head, limbs):
    forge = Goldsmith(m, True)
    forge.mat = BRASS
    forge.plate, forge.trim, forge.dark, forge.bright = 'da9738','f5ba52','4a2817','ffde78'
    cuirass(forge, spine)
    c = v(.031, 1.063)
    # Bell-shaped dome drawn in at the temples. The rolled edge casts a
    # shadow on the enamel and the blue slit ends at two raised hinge pins.
    forge.shell(head,c,[(-.07,.108,.103,forge.dark),(.019,.11,.105,'21141a'),
                (.021,.124,.119,BRONZE),(.024,.127,.121,EDGE),(.029,.128,.122,GOLD),
                (.032,.126,.121,BRONZE),(.036,.126,.121,forge.plate),
                (.068,.121,.117,forge.plate),(.088,.115,.111,forge.plate),
                (.106,.103,.101,forge.plate),(.123,.086,.084,forge.plate),
                (.136,.064,.061,forge.plate),(.144,.039,.037,forge.trim),
                (.147,.016,.015,forge.plate)],n=72)
    arc = [c+v(.115*cos(a),.01,.11*sin(a)) for a in np.linspace(-.97,.97,45)]
    sweep(m,head,'288bf4',arc,[.008]*len(arc),12,LIGHT,'b2efff',Y)
    sweep(m,head,'89eaff',[p+.006*unit(p-c) for p in arc],[.003]*len(arc),10,LIGHT)
    # Return the two edges of the eye slit into a dark, recessed seat.
    for lower in SIDES:
        for i,col in enumerate((forge.dark,BRONZE,EDGE)):
            path = []
            for a in np.linspace(-1.06,1.06,89):
                h = .01+lower*(.009+.002*i-.002*a*a)
                path.append(c+v((.117+.002*i)*cos(a),h,(.114+.002*i)*sin(a)))
            sweep(m,head,col,path,[.0029-.0006*i]*len(path),8,BRASS,across=Y)
    for s in SIDES:
        normal = unit(.35*X+s*Z)
        forge.boss(head,c+normal*.114+.01*Y,normal,.021)
        forge.boss(head,c+normal*.131+.01*Y,normal,.01)
        for i in range(6):
            angle = s*(.12+i*.46)
            d = cos(angle)*X+sin(angle)*Z
            forge.boss(head,c+v(.124,.0,.12)*d+.044*Y,d,.005)
            # Narrow pointed flutes rising up the dome.
            path = [c+v(rx*cos(angle),y,rz*sin(angle)) for y,rx,rz in
                    [(.054,.124,.119),(.068,.121,.117),(.088,.115,.111),
                     (.106,.103,.101),(.123,.086,.084),(.136,.064,.061)]]
            sweep(m,head,forge.trim,path,[.0006,.002,.003,.003,.002,.0005],8,BRASS,EDGE)
    # A high bevor with a single narrow opening and a flanged collar.
    forge.shell(head, c, [(-.094,.124,.121,BRONZE),(-.081,.126,.124,EDGE),
                (-.075,.125,.122,forge.plate),(-.006,.118,.115,forge.plate),
                (.0,.118,.115,GOLD),(.002,.109,.106,forge.dark)], n=56)
    forge.studs(head, c-.053*Y, .124,.121,18)
    forge.studs(spine, v(0,.939), .184,.19,20,-.021)
    forge.studs(spine, v(0,.559), .184,.199,20,-.019)
    for s in SIDES:
        thigh, shin, foot, upper, fore, grip = limbs[s]
        leg(forge, s, thigh, shin, foot)
        arm(forge, s, upper, fore, grip)
        articulated_glove(forge, s, fore, grip, False)
    # Blue enamel in a raised, eight-pointed compass, curved to the cuirass.
    p = v(.249,.817)
    for j in range(8):
        a = tau*j/8
        u = cos(a)*Z+sin(a)*Y
        length = .111 if j%2 == 0 else .069
        tip = p+u*length-.046*(length/.111)**2*X
        m.vane(spine,p-.021*u,tip,.027,X,BRONZE,EDGE,BRASS,.26)
        m.vane(spine,p-.014*u+.012*X,tip+.006*X,.019,X,'20377b','437ad2',METAL,.29)
    forge.boss(spine,p+.015*X,X,.017)
    m.oval(spine,'294ca1',p+.03*X,(.008,.013,.013),14,METAL)
    plate_fit(m, head, limbs, False)
    # The gold sentinel has longer legs, a cylindrical helm and less of
    # a brim than the iron sentinel. Keep the brow clear of the collar.
    points = np.asarray(m.xyz)
    skull = np.asarray(m.bones)[:,0] == head
    y = points[:,1].copy()
    # Continue through the crest so the tips of the flutes keep their round sections.
    points[:,1] = np.interp(y,[0,.09,.33,.54,.85,1.,1.24],[0,.1,.369,.598,.901,1.041,1.293])
    points[:,2] *= np.interp(y,[0,.3,.56,.73,.9,1.04],[.92,.94,.9,.95,1.,.97])
    curve = np.interp(y[skull],[.966,1.044,1.07,1.103,1.18],[1.,1.,.98,.99,1.])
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
    n = 216
    heights = np.linspace(levels[0][0],levels[-1][0],158)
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
                trough = exp(-((y+.012-.22*(z-.033)+8*(z-.033)**2)/.0025)**2
                             -((z-.032)/.019)**2)
                bag = exp(-((y+.008-.14*(z-.033))/.004)**2-((z-.03)/.016)**2)
                temple = exp(-((z-.064)/.012)**2-((y-.015)/.026)**2)
                depth += a*(.012*ridge-.007*socket+.014*cheek-.005*fold
                            +.018*bridge+.024*tip+.017*ala-.003*furrow
                            -.002*trough+.003*bag-.007*temple)
                tint += .09*cheek+.13*ridge-.52*socket-.24*fold-.26*furrow-.22*trough-.09*temple
                # Broken smile folds radiate into the temple. Deepen the
                # cheeks below a high zygomatic arch and model the alar crease.
                hollow = exp(-((z-.049)/.019)**2-((y+.039)/.017)**2)
                crease = exp(-((z-.019+.21*(y+.032))/.0022)**2-((y+.03)/.008)**2)
                depth += a*(.0028*cheek-.0041*hollow-.0026*crease)
                tint -= .11*hollow+.24*crease
                for k in range(3):
                    crease = y-.026-.008*k+.1*z+.0015*sin(128*z+k)
                    line = exp(-(crease/.00135)**2-((z-.025)/.023)**2)
                    depth -= .0012*a*line
                    tint -= .19*line
                    fan = exp(-((y+.003-.33*(k-1.6)*(z-.045))/.00146)**2
                              -((z-.053)/.009)**2)
                    tint -= .21*fan
                    depth -= .0016*a*fan
                if not storm:
                    # Interlaced frost markings curve around the temples.
                    d = abs(abs((y-.044-.85*z+.014) % .028-.014)-.006)
                    ink = exp(-(d/.0018)**2-((z-.057)/.023)**2-((y-.053)/.036)**2)
                    tint += .62*ink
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
        m.oval(head,ICE if storm else 'ced4d9',eye+.006*X,(.004,.004,.011),16,LIGHT if storm else FLESH)
        if not storm:
            m.oval(head,'3979a1',eye+.009*X,(.002,.0042,.0042),16,FLESH)
            m.oval(head,'0b172b',eye+.0106*X,(.001,.0025,.0025),12,FLESH)
        m.oval(head,'d5faff',eye+v(.011,.0014,-.0012),(.001,.0011,.0011),10,LIGHT)
        for k in SIDES:
            path = [eye+(.011-.007*t-.006*t*t)*X+.016*t*s+(.002*t+k*.005*(1-t*t))*Y
                    for t in np.linspace(-1,1,19)]
            sweep(m,head,'687c97' if k<0 else '526380',path,
                  [(.0021+.0018*abs(t),.004+.003*t) for t in np.linspace(-1,1,19)],10,FLESH,across=Y)
        m.oval(head,'242636',c+v(.105,-.032)+.013*s,(.006,.0025,.005),14,FLESH)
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
        # A swept brow with coarse silver hairs breaking its upper edge.
        for j in range(26):
            root = c+v(.097,.006+j*.00047)+.009*s
            arch = .005+.005*sin(j*4)
            path = []
            for t in np.linspace(0,1,16):
                p = root+v(.011*sin(4*t)-.038*t*t,.008*t+arch*sin(3*t))
                path.append(p+(.043+.009*sin(j*2.7))*t*s)
            sweep(m,head,('b5ada4','9a98a2','777681')[j%3],path,
                  [.00035+.0023*sin(.7+2.42*t) for t in np.linspace(0,1,16)],7,FUR,SILVER,Y)
        # Part the moustache at the philtrum. The upper ends follow the
        # head and overlap the independently animated plaits below.
        for j in range(24):
            t = j/23
            p = c+v(.094,-.039-.012*t)+.002*s
            locks = [(p,.003,.003),(p+v(.017,.002)+.01*s,.005,.004),
                     (p+v(.028,-.004)+(.022+.008*t)*s,.007,.005),
                     (p+v(.029,-.017)+(.034+.012*t)*s,.005,.004),
                     (p+v(.019,-.054-.022*t)+(.044+.009*t)*s,.0004,.0005)]
            strand = curved_sections(locks,4,WOOL)
            sweep(m,head,('cdc9c4','e7dfd6','a7a5a9')[j%3],[r[0] for r in strand],
                  [r[1:3] for r in strand],8,FUR,SILVER)
        for j in range(36):
            root = c+v(.003+.00185*j,-.021-.004*sin(j))+.053*s
            path = []
            for t in np.linspace(0,1,17):
                curl = .007*sin(j*2.7+6*t)
                path.append(root+(.026*t+.022*t*t+curl*t)*X
                            +(.025*sin(2*t)+.002*cos(j)+curl)*s
                            -(.089+.019*sin(2*j))*t*Y)
            sweep(m,beard,'aaa5a2',path,[.0007+.0051*sin(3.1*t)
                  for t in np.linspace(0,1,17)],8,FUR,SILVER)
    m.loft(beard,WOOL,[(c+v(.124,-.233),.029,.049),(c+v(.092,-.137),.051,.077),
                       (c+v(.062,-.083),.055,.094),(c+v(.037,-.039),.05,.072)],24,FUR,smooth=3)
    for group in (-1,0,1):
        root = c+v(.105-.061*abs(group),-.082+.012*abs(group),.067*group)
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
            sweep(m,beard,'ccc7c1',points,[r*(.73+.26*sin(t*3)) for t in np.linspace(0,1,42)],16,FUR,SILVER)
            # Fine locks follow both halves of a plait. The curved ends
            # draw back together beneath the collar instead of fanning out.
            for k in range(10):
                lock = []
                widths = []
                for t,p in zip(np.linspace(0,1,len(points)),points):
                    a = (k-4.5)*.352+.24*sin(t*19+k*.77)
                    wave = .77+.26*sin(t*3)+.069*sin(t*31+1.33*k)
                    lock.append(p+r*wave*(cos(a)*X+sin(a)*Z))
                    widths.append(.0012+.00072*cos(15*t+k))
                sweep(m,beard,('8c8787',WOOL,SILVER)[k%3],lock,widths,6,FUR,'f0ede6')
        m.loft(beard,GOLD,[(tip+t*direction,r*w,r*w,col) for t,w,col in [
            (-.033,1.77,BRONZE),(-.029,1.92,EDGE),(-.024,1.84,GOLD),
            (-.013,1.75,BRONZE),(-.009,1.89,EDGE),(-.005,1.74,BRONZE)]],24,BRASS,direction,Z)
        for k in range(15):
            angle = tau*k/15
            p = tip+r*(cos(angle)*X+sin(angle)*Z)
            end = tip+(.054+.018*sin(k*2.15))*direction+.011*cos(angle)*Z
            tuft = [p-.02*direction,p+.016*direction,
                    (p+end)*.5+.007*sin(angle)*X,end]
            rings = curved_sections([(pt,r0,r0*.67) for pt,r0 in zip(tuft,(.005,.006,.004,.00045))],5,WOOL)
            sweep(m,beard,WOOL,[row[0] for row in rings],[row[1:3] for row in rings],8,FUR,SILVER)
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
    u = unit(np.cross(axis,Y))
    up = np.cross(u,axis)
    # Meet the wrist inside the cuff. Keep the four knuckles on the
    # outward side of the shaft, with the opposed thumb underneath.
    toward = unit(elbow-p)
    m.loft(wrist,skin,[(p+.089*toward,.047,.041),
            (p+.063*toward,.056,.046),(p-.047*u+.013*up,.069,.043),
            (p-.024*u+.039*up,.067,.03),(p+.006*u+.046*up,.064,.023),
            (p+.031*u+.038*up,.055,.014)],24,FLESH,u,axis,smooth=4)
    for i in range(4):
        r = (.018,.018,.017,.015)[i]
        h = p+sign*(-.05,-.015,.019,.05)[i]*axis
        path = [(h+x*u+(y-.002*i)*up,r*w,r*d) for x,y,w,d in [
            (-.029,.046,1.04,.95),(.008,.051,1.07,1.04),(.028,.044,1.08,1.08),
            (.039,.029,.93,.91),(.047,.01,.99,.96),(.046,-.002,1.0,1.02),
            (.044,-.01,.92,.89),(.036,-.024,.84,.86),(.029,-.035,.85,.85),
            (.02,-.04,.76,.72),(.005*i,-.041,.72,.69),(-.01+.005*i,-.037,.4,.42)]]
        smooth = curved_sections(path,5,skin)
        sweep(m,wrist,skin,[k[0] for k in smooth],[k[1:3] for k in smooth],24,FLESH,'8296b2',axis)
        # Tendons rise out of the knuckles and fade into the gauntlet.
        line = []
        for t in np.linspace(0,1,18):
            a = path[1][0]+r*.92*up
            b = p+.074*toward+(.043-.026*i)*sign*axis+.035*up
            line.append(a*(1-t)+b*t+sin(t*tau*.5)*.009*up)
        sweep(m,wrist,'7787a0',line,[.002+.0032*sin(t*3.1) for t in np.linspace(0,1,18)],
              9,FLESH,across=axis)
        nail = path[10][0]-.009*up
        m.loft(wrist,'a3a8b7',[(nail+x*u,w,d) for x,w,d in [
            (-.008,.005,.0015),(-.006,.008,.002),(.004,.008,.0025),
            (.008,.005,.0015)]],12,FLESH,u,axis,smooth=3)
        for j in (4,5,8):
            root = path[j][0]
            out = u if j!=8 else unit(u-up)
            arc = [root+r*(sin(t)*axis+cos(t)*out) for t in np.linspace(-.75,.75,12)]
            sweep(m,wrist,'536684',arc,[.0007]*12,6,FLESH)
    base = p-.049*axis*sign
    thumb = [(base+x*u+y*up+z*sign*axis,r,r*.9) for x,y,z,r in [
        (-.057,.012,.012,.031),(-.05,-.017,-.004,.03),(-.029,-.045,-.012,.025),
        (.003,-.06,-.009,.023),(.029,-.061,.007,.021),(.044,-.05,.024,.019),
        (.048,-.043,.031,.012),(.048,-.04,.034,.006)]]
    smooth = curved_sections(thumb,4,skin)
    sweep(m,wrist,skin,[k[0] for k in smooth],[k[1:3] for k in smooth],20,FLESH,'93a4ba')
    nail = thumb[5][0]+.015*unit(u-up)
    m.loft(wrist,'a8abb8',[(nail+t*sign*axis+t*up,r,d) for t,r,d in
           [(-.01,.004,.002),(-.007,.01,.003),(.005,.011,.003),(.008,.008,.002)]],
           14,FLESH,unit(sign*axis+up),unit(up+sign*axis*-1),smooth=3)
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
                # Loose guard hairs reach past the coarse undercoat. Wind
                # across both shoulders follows the trailing cloak.
                fur = curved_sections([(p,r,r) for p,r in zip(path,(.009,.014,.012,.007,.0008))],
                                      3,WOOL)
                for side in SIDES:
                    strand = []
                    for j,(pos,r,_,_) in enumerate(fur):
                        t = j/(len(fur)-1)
                        out = normal*.76+side*.64*np.cross(Y,normal)
                        strand.append(pos+r*out+t*t*v(-.023,-.017+.012*cos(3*i+side),
                                      .011*sin(5*t+i+row)))
                    sweep(m,spine,'6b6053' if side<0 else '90826e',strand,
                          [(.0038*(1-t)+.00054,.0028*(1-t)+.0004)
                           for t in np.linspace(0,1,len(fur))],6,FUR,'d6cfbf')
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
