"""Marsh hunters and ritualists, their carved masks, shellwork and equipment."""
from math import cos, pi, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, IVORY, LIGHT, LINEN, METAL,
                  SHADOW, SIDES, X, Y, Z, blend, unit, v)
from .swamp_anatomy import strip, BLOOD, INK, MOSS, SCALE, eye, fang, horn, moss, plume, scute, stud
from .swamp_hide import courses

TIMBER, LEATHER = 6, 7


def shell(m, bone, p, d, r, shield=False):
    """The whorl and growth ridges follow the domed surface of the ammonite."""
    d=unit(d)
    w=unit(np.cross(d,Y))
    def surface(t,a):
        depth=.62-.48*t*t+(.034*sin(17*a+6*t)+.014*cos(29*a+7*t))*t
        return p+r*(depth*d+t*(1.12*cos(a)*Y+sin(a)*w))
    steps=144 if shield else 76
    for i in range(33):
        t=.012+.031*i
        for j in range(steps):
            a=tau*j/steps
            q=surface(t,a)
            shade=('b5a27c' if sin(17*a+6*t)<-.45 else 'd7c6a6') if t<.79 else ('6f6b3b' if cos(7*a)>0 else '908559')
            m.point(bone,q,shade,CLOTH)
        if i:
            m.join(len(m.xyz)-2*steps,steps)
    m.loft(bone,'97865d',[(p-.29*r*d,.68*r,.62*r),(p,1.08*r,.96*r,'83724e'),
                            (p+.119*r*d,1.117*r,.997*r,'decfaf'),(p+.21*r*d,.99*r,.89*r)],
           48,CLOTH,d,Y)
    spiral=[]
    for i in range(66):
        t=i/66
        a=t*2.39*tau
        radius=.038+.89*t*t
        q=surface(radius,a)
        spiral.append((q,r*(.027+.046*t*t)))
    horn(m,bone,spiral,'967e56','eadabc',CLOTH,12)
    if shield:
        for i in range(17):
            a=tau*i/17
            path=[(surface(t,a-.35*t),.001+.006*t) for t in np.linspace(.31,1,7)]
            horn(m,bone,path,'8b8454','c8af7b')
            q=surface(.94,a)
            fang(m,bone,q,q+.143*(q-p)+.011*d,.014,'bdb08e',.006*d)
            if q[1]<p[1]+.045:
                moss(m,bone,q,.086+.051*sin(3*a),1,4)
            for k in range(5):
                t=.58+.079*k
                q=surface(t,a-.35*t+.091)
                scute(m,bone,q,d,Y,.014,.011,'b5a483','e1d1a2',CLOTH)


def spear(m,bone,base,end,barbed):
    axis=unit(end-base)
    z=unit(np.cross(axis,X))
    w=np.cross(z,axis)
    m.loft(bone,'65492d',[(base,.011,.011),(base+.044*axis,.014,.014),
                           (end-.177*axis,.011,.011),(end,.013,.013)],18,TIMBER,axis,z)
    m.loft(bone,BOOT,[(end-.102*axis,.013,.013),(end-.092*axis,.019,.019),
                       (end-.014*axis,.018,.018),(end,.017,.017)],14,LEATHER,axis,z)
    for i in range(11):
        q=end-(.094-.008*i)*axis
        m.tube(bone,'97794b' if i%3 else '675334',q,q+.006*axis,.021,.02,11,LEATHER)
    rings=((- .012,.012),(.021,.027),(.046,.032),(.091,.023),(.13,.012),(.169,.001))
    for j,(t,r) in enumerate(rings):
        for side in SIDES:
            for u,thickness,c in ((-1,0,'e7dfbc'),(-.78,.09,'a59a7d'),(-.14,.28,'78684d'),
                                  (0,.51,'d9c897'),(.14,.28,'78684d'),(.78,.09,'a59a7d')):
                m.point(bone,end+t*axis+r*side*(w*u+z*thickness),c,METAL)
        if j:
            m.join(len(m.xyz)-24,12)
    if barbed:
        for i in range(3):
            q=end+(.026+i*.038)*axis
            for side in SIDES:
                fang(m,bone,q,q-.049*axis+side*(.053-.009*i)*w,.014,'ddc696',
                     .009*side*w,METAL)
    # Turned ferrule, twisted sinew and a bevel forged down the central rib.
    for sign in SIDES:
        path=[]
        for t,r in rings[1:-1]:
            path.append((end+t*axis+sign*.5*r*z,.102*r))
        horn(m,bone,path,'866e40','ecdda9',METAL,8)
    for t in (-.105,-.014):
        q=end+t*axis
        m.loft(bone,BRONZE,[(q+b*axis,r,r,c) for b,r,c in
               [(-.009,.014,BOOT),(-.007,.021,'c39b59'),(.002,.021,'81613b'),
                (.004,.022,'dbbc74'),(.007,.017,BOOT)]],18,METAL,axis,z)
    path=[(end+(-.101+.088*t)*axis+.021*(cos(27*t)*w+sin(27*t)*z),.0025)
          for t in np.linspace(0,1,43)]
    horn(m,bone,path,'8b6734','caa76a',LEATHER,6)
    moss(m,bone,end-.089*axis,.138,1,4)
    return end+.169*axis


def skull(m,bone,p,r,forward):
    d=unit(forward)
    side=unit(np.cross(Y,d))
    m.loft(bone,'baa279',[(p-.88*r*Y,.44*r,.36*r),(p-.59*r*Y,.64*r,.52*r),
                           (p-.36*r*Y,.77*r,.8*r),(p+.09*r*Y,.92*r,.88*r),
                           (p+.54*r*Y,.79*r,.71*r),(p+.76*r*Y,.43*r,.47*r)],
           12,CLOTH,Y,d,smooth=2)
    for s in SIDES:
        q=p+.76*r*d+.32*r*s*side
        m.oval(bone,INK,q,(.23*r,.296*r,.24*r),7)
        fang(m,bone,p-.58*r*Y+.42*r*d+.24*r*s*side,
             p-1.09*r*Y+.61*r*d+.16*r*s*side,.17*r,IVORY,.11*r*d)
    m.oval(bone,SHADOW,p-.39*r*Y+.73*r*d,(.136*r,.196*r,.129*r),7)


def relic(m,joint,hand,fork,head,doctor):
    base=v(.166,.044,hand[2])
    axis=unit(fork-base)
    path=[(base,.019),(.7*base+.3*hand+.018*X,.026),
          (.32*base+.68*hand-.016*X,.022),(hand,.018),(.54*hand+.46*fork,.022),(fork,.031)]
    horn(m,joint,path,'725338','ad804d',TIMBER,16)
    for s in SIDES:
        strand=[]
        for i in range(42):
            t=i/41
            a=t*4.73*tau
            q=(1-t)*base+t*fork+.019*(cos(a)*X+sin(a)*Z)*s
            strand.append((q,.009+.003*cos(2*a)))
        horn(m,joint,strand,'6b4a2d','986f46',TIMBER,7)
        bend=head+v(.106*s,-.021)
        horn(m,joint,[(fork-.068*Y,.035),(bend-.061*Y,.031),(bend,.023),
                      (head+v(.086*s,.089),.016),(head+v(.016*s,.136),.009),
                      (head+v(-.015*s,.127),.001)],'8f603c','ad804d',TIMBER,12)
        for i in range(2):
            start=bend+.039*s*i*X
            q=start-(.146+.084*i+.041*s)*Y
            m.tube(joint,BOOT,start,q,.005,n=7)
            if doctor and i:
                skull(m,joint,q,.043,X+Z)
            else:
                m.loft(joint,'987341' if doctor else LINEN,[(q-.047*Y,.011,.009),
                    (q-.019*Y,.032,.029),(q+.009*Y,.03,.027),(q+.034*Y,.011,.012)],
                    13,CLOTH,smooth=3)
                fang(m,joint,q-.021*Y,q-.092*Y,.016,IVORY,.013*s*X)
    shell(m,joint,head,unit(.67*X+Z),.104)
    for i in range(4):
        t=.21+i*.209
        q=(1-t)*base+t*fork
        path=[(q+(.033*u-.012)*axis+.031*(cos(15*u)*X+sin(15*u)*Z),.004)
              for u in np.linspace(0,1,26)]
        horn(m,joint,path,'6d472b','c49d5b',LEATHER,6)
    # Braided branches grip the shell. Bone charms hang from the fork.
    for s in SIDES:
        for i in range(3):
            path=[]
            for t in np.linspace(0,1,14):
                a=t*3.23-1.6
                q=head+v(.109*s*cos(a),.13*sin(a),.042+.013*sin(12*t+i))
                path.append((q+.01*v(s*cos(12*t+i),.19,i-1),.01*(1-.83*t*t)))
            horn(m,joint,path,'52391f','c8a265',TIMBER,7)


def hood(m,h,spine,doctor):
    m.loft(h,'492925' if doctor else '5d5430',
           [(v(.017,.788),.191,.216),(v(.056,.933),.189,.206),
            (v(.068,1.066),.182,.171),(v(.036,1.139),.144,.135),
            (v(.018,1.171),.101,.102),(v(-.012,1.188),.044,.056)],
           28,CLOTH,folds=.057,smooth=3)
    if doctor:
        mask=[(.273,.791,.017,.016),(.269,.855,.038,.057),(.257,.944,.057,.105),
              (.262,1.046,.064,.141),(.251,1.154,.061,.14),(.226,1.222,.052,.11)]
        m.loft(h,'6f302c',[(v(x,y),a,b) for x,y,a,b in mask],25,CLOTH,smooth=3)
        horn(m,h,[(v(.277,.791),.006),(v(.325,.898),.016),(v(.341,1.034),.024),
                  (v(.309,1.16),.017),(v(.28,1.21),.009)],'c29464','ebcb9c',CLOTH,13)
        for i in range(-4,5):
            q=v(.224,1.189,.036*i)
            fang(m,h,q,q+v(-.046,.142-.014*abs(i),.021*i),.024,IVORY,.012*X)
    else:
        m.loft(h,INK,[(v(-.027,1.049),.121,.128,'43432a'),(v(.162,1.005),.164,.152,'624d29'),
                       (v(.261,.984),.147,.139,MOSS),(v(.307,.971),.138,.129,'99774b'),
                       (v(.319,.969),.133,.118,'70522d'),(v(.32,.969),.112,.106,'231a12'),
                       (v(.26,.967),.096,.092)],28,CLOTH,X,Y,.07)
        # Twisted willow bands wrap the hood and meet at the back seam.
        for i in range(11):
            t=i/10
            q=v(-.073+.355*t,1.052-.069*t)
            for side in SIDES:
                path=[]
                for j in range(16):
                    a=j*.173
                    p=q+v(.025*sin(2*a+i),(.132+.03*sin(t*3.14))*cos(a),
                          side*(.143+.037*sin(t*3.14))*sin(a))
                    path.append((p,.005+.004*abs(cos(i*1.1+a))))
                m.loft(h,'7b6139',[(p,r,r) for p,r in path],7,LEATHER,-Y,X)
        for j in range(22):
            a=j*tau/22
            d=cos(a)*Y+sin(a)*Z
            q=v(.303,.967)+.129*d
            horn(m,h,[(q+.007*d,.008),(q+.018*X,.012),
                      (q+.023*X-.014*d,.009),(q+.014*X-.028*d,.005)],
                 '826038','bd9164',LEATHER,7)
    for s in SIDES:
        z=s*Z
        if doctor:
            q=v(.312,1.04)+.069*z
            n=unit(X+.29*z)
            # A dark, bevelled aperture between the bone-white inlaid bands.
            m.loft(h,'331e1c',[(q-.018*n,.044,.061),(q,.039,.057,'bd9061'),
                                 (q+.007*n,.031,.051,'ddbd92'),(q+.009*n,.026,.046,INK),
                                 (q+.003*n,.022,.037,INK)],24,CLOTH,n,Y+.29*z)
            eye(m,h,q+.006*n,n,.016,'58e4db',True,'291614')
            m.oval(h,'93fff3',q+.024*n+.006*z+.004*Y,(.003,.004,.004),12,LIGHT)
            # A carved scroll flows from the eye socket into the brow.
            spiral=[]
            for j in range(25):
                a=j*.43
                r=.004+.0016*j
                p=v(.322-.014*sin(a)*r,1.117+r*cos(a))+(.064+r*sin(a))*z
                spiral.append((p,.005+.002*j/24))
            horn(m,h,spiral,'cb9b68','f3cf96',CLOTH,7)
            horn(m,h,[(v(.334,1.007)+.013*z,.005),(v(.343,1.059)+.049*z,.011),
                      (v(.326,1.087)+.092*z,.009),(v(.298,1.09)+.145*z,.004)],
                 'ae8258','e9c28d')
            for i in range(2):
                edge=.063+i*.041
                horn(m,h,[(v(.28,.824)+.028*z,.006),(v(.308,.93)+.71*edge*z,.009),
                           (v(.318,1.007)+.86*edge*z,.006),(v(.309,1.087)+edge*z,.01),
                           (v(.295,1.19)+.76*edge*z,.007)],'ceb68a','937150')
            for j in range(3):
                q=v(.304,1.116+.027*j)+(.067+.013*j)*z
                stud(m,h,q,X+.38*z,.013,'c7a677','552c28')
            for i in range(14):
                a=v(.21,1.197-.021*i)+.105*z
                end=a+v(-.457+.014*i-.043*sin(i*2.7),.184-i*.034)+(.095+.008*i)*z
                plume(m,h,a,end,.034,Y+.61*z,BLOOD if i%3==0 else '292327',INK,2.4)
                # The war bonnet flares above a second, shorter tier of russet coverts.
                for layer in range(4):
                    q=a+(.006+.019*layer)*z-.012*layer*Y
                    tip=q+(.89-.15*layer)*(end-a)+.049*z
                    plume(m,h,q,tip,.033-.002*layer,z+.19*Y,'371f23',
                          '993b37' if (i+layer)%4==0 else '422d2f',1.18)
        else:
            # Uneven torn ends break up the round lip of the woven hood.
            for i in range(12):
                a=.22+.207*i
                d=cos(a)*Y+sin(a)*z
                p=v(.295,.967)+.14*d
                tip=p+v(.028+.017*sin(i*3.1),-.059+.029*sin(i*4.31))+.009*z
                horn(m,h,[(p-.05*X,.007),(p,.008),(p+.022*X,.005),(tip,.001)],
                     '7c6632','b6934a',FUR,8)
                if i%2==0:
                    moss(m,h,p,.086+.051*sin(4*i),s,3)
            for i in range(9):
                q=v(.244-.034*i,1.103-.022*i)+.119*z
                moss(m,h,q,.158+.078*cos(i),s)
                horn(m,h,[(q+.023*X,.008),(q+.057*z-.065*Y,.01),
                          (q+.092*z-.142*Y,.008),(q+.058*z-.221*Y,.003)],
                     '896736','c89c69',LEATHER,7)
            # Alternating strands of sedge interlock with the willow hoops.
            for i in range(18):
                a=.146*i
                d=cos(a)*Y+sin(a)*z
                path=[]
                for j in range(24):
                    t=j/23
                    p=v(-.074+.374*t,1.056-.088*t)
                    p+=(.143+.036*sin(3.14*t)+.006*cos(32*t+3.14*i))*d
                    path.append((p,.004,.006))
                m.loft(h,'908044' if i%3 else MOSS,path,7,FUR,X,d)
        for j in range(3):
            for i in range(9):
                a=v(.104-.033*i,.928-.047*j)+(.11+.031*j)*z
                q=a+v(-.166-.016*j,-.254+.043*sin(i)-.03*j)+.136*z
                colour='825252' if doctor and i%3==1 else '988d83' if doctor else 'c2b5a2'
                plume(m,spine,a,q,.05,z,'362525' if doctor else DARK,colour,.76)
        for i in range(4):
            q=v(.207-.017*i,.733+.035*i)+(.026+.046*i)*z
            if doctor:
                skull(m,spine,q,.045,X+.41*z)
            fang(m,spine,q,q+v(.014,-.097),.017,LINEN,.015*X)


def attire(m,spine,mantle,doctor,warrior):
    caster=mantle is not None
    # Ragged hanging panels, stitched at the belt and split for the stride.
    for j in range(18):
        a=tau*(j+.37)/18
        d=cos(a)*X+sin(a)*Z
        u=np.cross(Y,d)
        p=v(-.036,.502)+.159*d
        length=.287+.043*sin(j*2.7)+(.083 if caster else 0)-.101*abs(d[2])
        for i in range(14):
            t=i/13
            q=p+(.103*sin(2*t)+.021*t)*d-length*t*Y+.017*sin(6*t+j)*u
            for k in range(11):
                x=k/5-1
                pleat=.007*cos(6*x+t*2)+.003*cos(12*x+j)
                r=.041+.013*sin(pi*t)-.028*t**3
                fringe=(.009*cos(16*x+j)+.024*abs(x))*t**6
                c='783931' if doctor else '66512f' if caster else '554b2f'
                tone='aa8959' if k in (1,9) or i==12 else c
                m.point(spine, q-x*r*u+pleat*d+fringe*Y,tone,LEATHER)
            if i:
                strip(m,11)
        if warrior:
            for i in range(4):
                t=i/4
                q=p+(.028+.102*sin(2*t))*d-(.009+.18*t)*Y
                scute(m,spine,q,d,Y,.063,.048,'495752','928868',METAL,13)
    for s in SIDES:
        z=s*Z
        if caster:
            # A wide gathered shoulder fan with a strand of carved skulls.
            for j in range(21):
                a=.133*j+.14
                d=cos(a)*X+sin(a)*z
                for row in range(5):
                    wave=sin(j*3.25+row*2.42)
                    q=v(-.012-.024*row,.867-.058*row)+(.178+.019*row)*d
                    tip=q+v(-.087,-.179+.037*wave)+.093*d
                    tint='a03c32' if doctor and j%4 else '837164' if doctor else 'd7c8b3'
                    plume(m,mantle,q,tip,.026+.007*wave,d,'462c2b' if doctor else DARK,tint,.95)
            for row in range(2):
                for j in range(17):
                    a=.17*j
                    d=cos(a)*X+sin(a)*z
                    q=v(-.036,.55+.063*row-.049*cos(a))+.232*d
                    m.loft(mantle,'94603b',[(q-.018*Y,.008,.008),(q-.009*Y,.016,.016),
                                              (q,.014,.014,LINEN),(q+.009*Y,.016,.016),
                                              (q+.018*Y,.008,.008)],10,LEATHER)
            for j in range(10):
                a=.27*j
                d=cos(a)*X+sin(a)*z
                p=v(-.028,.815)+.213*d
                for row in range(3):
                    q=p-.062*row*Y+.018*row*d
                    tip=q-.158*Y-.092*X+.048*d+.023*sin(j+row)*Y
                    plume(m,mantle,q,tip,.05,d,'463530' if doctor else '534940',
                          '8e3b37' if doctor else 'b4a797',.55)
                if doctor and j%2==0:
                    skull(m,mantle,p+.028*d,.037,d)
                elif not doctor:
                    moss(m,mantle,p+.022*d,.194+.057*cos(j),s,3)
            # Frayed hems, woven bindings, shell charms and a hanging gourd.
            for j in range(14):
                a=v(.083-.026*j,.799)+(.169+.037*sin(j*2.4))*z
                b=a+v(-.058-.081*sin(j*3),-.57+.061*cos(j*2.29))+.074*z
                c='70342b' if doctor else '635338'
                m.loft(mantle,c,[(a,.021,.013),(.57*a+.43*b,.041,.018,'865b37'),
                                 (.23*a+.77*b+.022*z,.026,.014),(b,.003,.007,MOSS)],
                       8,FUR,-Y,X,smooth=3)
                if j%3==0:
                    moss(m,mantle,.72*a+.28*b,.31,s)
            for j in range(3):
                path=[]
                for i in range(11):
                    t=i/10
                    q=v(.133-.285*t,.666-.051*j-.091*sin(t*3.14))+(.187+.048*sin(t*3.14))*z
                    path.append((q,.009))
                    if i%3==1:
                        m.oval(mantle,'af8057',q+.013*z,(.016,.018,.017),8)
                horn(m,mantle,path,'825438','cb9f6b',LEATHER,8)
            q=v(-.043,.495)+.246*z
            if doctor:
                m.loft(mantle,'985634',[(q-.095*Y,.019,.019),(q-.079*Y,.048,.048),
                                         (q-.038*Y,.066,.059),(q,.058,.051),
                                         (q+.031*Y,.022,.021),(q+.059*Y,.024,.026,LINEN)],
                       16,CLOTH,smooth=2)
            else:
                stud(m,mantle,q,z,.041,'c7a775','9b8659')
        else:
            for j in range(7):
                t=j/6
                q=v(.082+.092*sin(2.69*t),.472+.361*t)+(.164*t-.056)*z
                stud(m,spine,q,X+.41*z,.012,'917c57','573d27')
            if warrior:
                for i in range(5):
                    for j in range(5):
                        a=(j+.47*(i%2))*.306
                        q=v(.022,.853-.055*i)+(.168-.011*i)*cos(a)*X+(.204-.017*i)*sin(a)*z
                        scute(m,spine,q,cos(a)*X+sin(a)*z,Y,.053,.041,'51605a','968a67',METAL)
        for i in range(9):
            a=.21*i
            d=cos(a)*X+sin(a)*z
            p=v(-.038,.491)+.151*d
            q=p+(.067+.051*sin(3*i))*d-(.183+.061*sin(2.44*i))*Y
            m.loft(spine,'665535',[(p,.031,.013),(.61*p+.39*q,.043,.017,'786038'),
                                    (.28*p+.72*q,.024,.014),(q,.006,.003,MOSS)],
                   10,LEATHER,q-p,np.cross(Y,d),smooth=2)
            if i%2:
                stud(m,spine,p+.017*d,d,.019,'90714b','503925')
    stud(m,spine,v(.139,.482),X,.038,'ad895e','735431')


def hunter(m, spine, paint, warrior):
    # Continue the neck into the angled jaw, with the throat skin pleated
    # transversely and the upper ribs under the crossed leather shoulder straps.
    h=next(i for i,(name,_,_) in enumerate(m.joints) if name.startswith('Skull'))
    m.loft(spine,paint,[(v(.022,.784),.13,.148),(v(.027,.836),.127,.129),
                        (v(.034,.888),.119,.12),(v(.052,.937),.105,.096,paint,blend(spine,h,.36)),
                        (v(.078,.989),.093,.084,paint,blend(spine,h,.75)),
                        (v(.093,1.018),.076,.071,paint,h)],20,SCALE)
    courses(m,20,6,9,16,paint,'7b734a',reverse=True,arc=(.63,5.02))
    for i in range(6):
        p=v(.137+.006*i,.858+.018*i)
        m.loft(spine,'83704b',[(p-.043*X-.089*Z,.011,.014),
                               (p-.045*Z,.017,.016),(p+.011*X,.016,.018),
                               (p+.045*Z,.017,.016),(p-.043*X+.089*Z,.011,.014)],
               10,SCALE,Z,Y,smooth=2)
    for s in SIDES:
        z=s*Z
        m.loft(spine,paint,[(v(.104,.576)+.034*z,.028,.039),
                            (v(.118,.653)+.052*z,.039,.049),
                            (v(.122,.725)+.087*z,.058,.099),
                            (v(.118,.784)+.083*z,.064,.109),
                            (v(.11,.821)+.079*z,.051,.087),
                            (v(.071,.859)+.067*z,.028,.037)],18,SCALE,smooth=3)
        for i in range(4):
            q=v(.089+.014*i,.546+.039*i)+.044*z
            scute(m,spine,q,X,Y,.035,.049,paint,'917956' if not warrior else '52665e')
        # A diagonal chest baldric follows the rib cage up to the shoulder.
        path=[]
        for i in range(17):
            t=i/16
            q=v(.064+.14*sin(t*2.61),.476+.366*t)+(.294*t-.128)*z
            path.append((q,.019,.009))
            if i%3==0:
                stud(m,spine,q+.008*X,X,.009,'926e43','614f2f')
        m.loft(spine,'533b22',path,16,LEATHER,Y+.8*z,z)
        for side in SIDES:
            edge=[(q+.016*side*unit(z-.8*Y)+.008*X,.0025) for q,_,_ in path]
            horn(m,spine,edge,'8d6840','b08a55',LEATHER,6)
        if warrior:
            for i in range(4):
                for j in range(6):
                    a=.47*j-.8
                    q=v(.032,.845-.04*i)+(.149+.023*i)*z
                    d=unit(cos(a)*X+sin(a)*z+.78*Y)
                    scute(m,spine,q+.092*d,d,Y-.12*X,.055,.041,'50645e','a49670',METAL,14)


def build(m, caster, doctor, warrior):
    pts=np.asarray(m.xyz)
    x,y,z=pts.T
    bone=np.array([n.split('_')[0] for n,_,_ in m.joints])[np.asarray(m.bones)[:,0]]
    head=np.isin(bone,('Skull','Jaw'))
    hip=np.isin(bone,('Shin','Thigh'))
    if caster:
        # Keep the staff hand and the release point together. Lower the bowl
        # hand across the chest so that it does not hide the eye sockets.
        cast=bone=='Cast'
        t=np.clip((x[cast]-.029)/.282,0,1)
        y[cast]-=(.106 if doctor else .072)*t
        x[cast]+=.083*t
        x[head]=.098+.94*(x[head]-.098)
        y[head]=.941+.89*(y[head]-.941)
        z[head]*=.89
        torso=bone=='Spine'
        z[torso]*=.89
        cloth=bone=='Mantle'
        y[cloth]-=.068*np.clip((.545-y[cloth])/.43,0,1)
        z[cloth]*=.95
    else:
        x[head]=.082+.84*(x[head]-.082)
        z[head]*=.84
        y[head]=1+.78*(y[head]-1)
        if warrior:
            mask=bone=='Shield'
            x[mask]-=.039
        tail=bone=='Tail'
        y[tail]-=.079*np.clip((-.123-x[tail])/.31,0,1)
        x[tail]-=.084*np.clip((-.2-x[tail])/.386,0,1)
        # Extend the lower leg while keeping the rear javelins together.
        y+=.091*np.clip(y/.419,0,1)
    z[hip]*=.91
    m.xyz=list(pts)


def digit(m,arm,path,normal,paint,tip,thumb=False):
    """Curved phalanges, widening at the knuckles and tapering into keratin."""
    scale=1.16 if thumb else 1
    a,b,c,d=path
    horn(m,arm,[(a,.016*scale),(.5*(a+b),.013*scale),(b,.015*scale),
                (.51*b+.49*c,.011*scale),(c,.012*scale),(d,.0085*scale)],
         paint,'79633e',SCALE,14)
    for knuckle,next_point,r in ((b,c,.013),(c,d,.01)):
        axis=unit(next_point-knuckle)
        outward=unit(normal-axis*np.dot(normal,axis))
        scute(m,arm,knuckle+r*scale*outward,outward,axis,r*scale,r*.8*scale,
              paint,'94805a',n=12)
    fang(m,arm,d-.002*unit(tip-d),tip,.009*scale,'ad966e',.007*normal)


def casting_hand(m,arm,p,axis,paint,doctor):
    # Turn the palm upward under the offering bowl. The shaman extends a
    # longer, splayed set of spell fingers with a separate inside thumb.
    m.loft(arm,paint,[(p-.056*axis,.028,.029),(p-.027*axis,.032,.039),
                      (p,.031,.054),(p+.029*X,.024,.059),
                      (p+.053*X,.018,.046)],18,SCALE,X,Y,smooth=3)
    for j in range(4):
        i=j-1.5
        h=.013*cos(2.2*j)
        a=p+v(.026,.002,.025*i)
        if doctor:
            b=p+v(.059,.026,.032*i)
            c=p+v(.082-.012*abs(i),.053,.042*i)
            d=p+v(.093-.013*abs(i),.077,.052*i)
            digit(m,arm,(a,b,c,d),X,paint,d+v(-.005,.028,.009*i))
        else:
            b=p+v(.066,.018+h,.037*i)
            c=p+v(.106-.012*abs(i),.024+h,.049*i)
            d=p+v(.128-.012*abs(i),-.002+.68*h,.059*i)
            digit(m,arm,(a,b,c,d),Y,paint,d+v(.009,-.038,.006*i))
    a=p+v(-.024,.012,-.018)
    b=p+v(-.035,.035,-.054)
    c=p+v(-.018,.057,-.085)
    d=p+v(.014,.067,-.096)
    digit(m,arm,(a,b,c,d),-Z,paint,d+v(.026,.011,.016),True)
    if doctor:
        m.loft(arm,'b5a07c',[(p+.024*Y,.041,.042),(p+.049*Y,.061,.062),
                              (p+.086*Y,.103,.106),(p+.108*Y,.112,.115,IVORY),
                              (p+.114*Y,.112,.114),(p+.114*Y,.101,.103,LINEN),
                              (p+.099*Y,.096,.096,BLOOD)],36)


def wrist(m,arm,fist,elbow,paint,s,caster,warrior,doctor):
    z=s*Z
    axis=unit(fist-elbow)
    for i in range(4):
        t=.549+i*.078
        p=elbow+t*(fist-elbow)
        r=.049-.002*i
        m.loft(arm,'705135',[(p,r,r,BOOT),(p+.006*axis,r+.002,r+.002),
                              (p+.016*axis,r,r),(p+.021*axis,r,r,'9d744e')],
               14,LEATHER,axis,Y)
        if i%2==0:
            stud(m,arm,p+r*z,z,.011,'b58d57','735436')
    for i in range(3):
        q=elbow+(.19+.114*i)*(fist-elbow)+.059*z
        scute(m,arm,q,z,axis,.037,.023,paint,'756340')
    if caster and s>0:
        return casting_hand(m,arm,fist,axis,paint,doctor)
    shield=warrior and s>0
    if shield:
        d=Y
        inward=unit(X+Z)
        m.tube(arm,'56331c',fist-.094*Y,fist+.094*Y,.016,n=16,finish=LEATHER)
        for side in SIDES:
            q=fist+side*.091*Y
            m.tube(arm,BRONZE,q,q+.084*inward,.021,.027,16,METAL)
    elif caster:
        d=unit(v(.295,1))
    else:
        d=unit(v(.315,1) if warrior else v(.223,.195,.12))
    # The four flexed fingers cross the front of the haft. Keep the palm
    # behind it and project the thumb around the opposite side.
    a=unit(axis-d*np.dot(d,axis))
    w=unit(np.cross(d,a))
    if w[2]*s<0:
        w=-w
    r=.038 if caster else .027
    palm=fist-r*a
    m.loft(arm,paint,[(fist-.073*axis,.031,.032),(fist-.053*axis,.036,.044),
                      (palm,.027,.057),(palm+.012*a+.021*w,.021,.052)],
           18,SCALE,axis,d,smooth=3)
    for j in range(4):
        p=fist+(.038-.025*j)*d
        root=p-.87*r*a+.022*w
        b=p+.37*r*a+1.23*r*w
        c=p+1.12*r*a+.21*r*w
        end=p+.82*r*a-.83*r*w
        digit(m,arm,(root,b,c,end),unit(a+w),paint,end-.024*a-.006*w)
        horn(m,arm,[(p-.061*axis,.008),(.65*root+.35*palm+.016*w,.011),
                    (root+.009*w,.008)],paint,'887449',SCALE,9)
    b=palm+.056*d-.029*w
    c=fist+.048*d-1.29*r*w
    end=c+.028*a-.019*d
    digit(m,arm,(palm-.017*w,b,c,end),-w,paint,end+.004*a-.021*d+.014*w,True)
