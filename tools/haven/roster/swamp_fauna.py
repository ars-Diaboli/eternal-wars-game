"""Marsh animal portraits. The game skeletons are laid out in swamp.py."""
from math import cos, sin, tau

import numpy as np

from skin import (BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, IVORY, LIGHT, LINEN, METAL, SHADOW,
                  SIDES, TEAM, X, Y, Z, blend, unit, v)
from .swamp_anatomy import (BLOOD, INK, MOSS, SCALE, VEIN, coil, eye, fang, horn, moss, nostril,
                             plume, scute, strip, stud)
from . import swamp_hide as hide


def mantid(m, h, jaw, spine, s, paint, trim):
    z=s*Z
    origin = v(.218,1.016)+.103*z
    # The many bicoloured facets give the eye a cyan reflection without a pupil.
    d = unit(.67*X+.12*Y+z)
    x = unit(np.cross(Y,d))
    w = np.cross(d,x)
    m.loft(h,'193c37',[(origin-.048*d,.047,.049),(origin-.016*d,.063,.071,paint),
                        (origin,.061,.067,trim),(origin+.007*d,.056,.061),
                        (origin+.023*d,.043,.046),(origin+.034*d,.028,.03),
                        (origin+.041*d,.011,.012)],24,METAL,d,x,smooth=3)
    for i in range(-6,7):
        for j in range(-6,7):
            a = (i+.5*(j%2))*.164
            b = j*.142
            if a*a+b*b>.86:
                continue
            normal = unit(a*x+b*w+(1-a*a-b*b)**.5*d)
            q = origin+.059*a*x+.063*b*w+.043*(1-a*a-b*b)**.5*d
            shine = (a-.26*s)**2+(b-.23)**2<.029
            colour = 'c0fff3' if shine else '286858' if b<-.28 else '589b83' if (i+j)%3 else '428275'
            # Each ommatidium has a dark hexagonal socket and a convex lens.
            m.loft(h,colour,[(q-.004*normal,.006,.006,'173936'),(q,.0056,.0056,'153830'),
                             (q+.0011*normal,.0054,.0054),(q+.002*normal,.0048,.0048),
                             (q+.003*normal,.0034,.0034),
                             (q+.0034*normal,.0014,.0014,'8cddbd' if b>.07 else colour)],
                   6,LIGHT if shine else METAL,normal,x)
    # Hard lateral cutting edge articulated by the mandible.
    horn(m,jaw,[(v(.208,.95)+.044*z,.022),(v(.263,.931)+.067*z,.026),
                (v(.301,.906)+.044*z,.017),(v(.319,.898)+.013*z,.011),
                (v(.325,.917)-.007*z,.001)],'542f1d','c3843d',METAL,16)
    for i in range(4):
        q=v(.269+.009*i,.922-.005*i)+(.049-.01*i)*z
        fang(m,jaw,q,q+v(.003,.019)-.012*z,.005,'af8851',.004*X)
    for i in range(9):
        a=i*.347-.25
        q=origin+.056*(sin(a)*w+cos(a)*x)+.015*d
        fang(m,h,q,q+.012*d+.012*w-.018*X,.004,trim,.004*w)
    horn(m,h,[(origin+.065*X,.008),(origin+.034*X+.024*Y+.028*z,.013),
              (origin-.062*X+.062*Y+.033*z,.019),(origin-.133*X+.089*Y+.043*z,.012),
              (origin-.177*X+.106*Y+.05*z,.001)],paint,trim,METAL,13)
    # A tapered labrum and two nested sets of feeding palps below the eyes.
    for j in range(3):
        q=v(.246-.021*j,.961+.018*j)+(.043+.012*j)*z
        horn(m,h,[(q,.022),(q+v(.025,.002)+.019*z,.018),
                  (q+v(.048,-.039)+.012*z,.014),(q+v(.062,-.069)-.006*z,.002)],
             '706034',trim,METAL,11)
    horn(m,jaw,[(v(.222,.96)+.026*z,.016),(v(.268,.919)+.036*z,.012),
                (v(.289,.887)+.032*z,.008),(v(.286,.863)+.019*z,.001)],
         '533926','8b6842',SCALE,10)
    for j in range(3):
        q = v(.222-.036*j,1.02+.032*j)+.058*z
        tip = q+v(-.129,.097-.019*j)+.132*z
        m.loft(h,paint,[(q,.023,.014),(q+.22*(tip-q),.036,.025,trim),
                        (q+.67*(tip-q)+.013*Y,.021,.011),(tip,.001,.001,trim)],
               10,METAL,tip-q,Y,smooth=3)
    for i in range(6):
        p = v(.063-.037*i,.858-.059*i)+(.049+.009*i)*z
        m.loft(spine,paint,[(p+.054*Y,.025,.016,trim),(p,.071,.033),
                            (p+v(-.038,-.046)+.023*z,.043,.027),
                            (p+v(-.09,-.093)+.044*z,.004,.006,trim)],
               12,METAL,-X-Y,z,smooth=2)
        fang(m,spine,p-.056*X,p-.11*X+.047*Y,.017,trim,-.019*X,METAL)
    moss(m,spine,v(-.068,.616)+.094*z,.214,s)
    for j in range(3):
        q = v(.233+.019*j,.946-.014*j)+(.043-.009*j)*z
        horn(m,jaw,[(q,.014),(q+v(.025,-.018)+.011*z,.009),
                    (q+v(.026,-.058)-.024*z,.001)],'956538','8c4c28',METAL)
    # A recessed midline and raised longitudinal ridge along each cheek.
    m.loft(h,trim,[(v(.291,.926)+.013*z,.011,.008),(v(.264,.971)+.026*z,.024,.016),
                    (v(.239,1.038)+.041*z,.027,.02),(v(.193,1.091)+.061*z,.007,.01)],
           12,METAL,Y,X,smooth=3)


def sickle(m, limb, blade, bend, hinge, arc, tip, s, paint, trim):
    z=s*Z
    upper=hinge-bend
    for i in range(9):
        t = .127+.091*i
        p = bend+t*upper+.041*z
        scute(m,limb,p,z,upper,.044,.032,paint,trim)
        a = p+v(.035,-.035)-.026*z
        fang(m,limb,a,a+v(.054,-.058),.016,trim,v(.017,.002),METAL)
    # A sinuous hooked blade, orange along the cutting edge and dark at the tip.
    rings=arc+[(tip+v(-.026,-.074),.011,.005,'683326'),
               (tip+v(-.083,-.163),.001,.001,'442419')]
    m.loft(blade,trim,rings,17,METAL,-Y,X,smooth=4)
    hide.courses(m,17,29,14,8,'87451f',trim,finish=METAL,extent=(.08,.72))
    for side in SIDES:
        path=[(p+side*d*z,.53*d) for p,r,d,_ in rings]
        horn(m,blade,path,'865027','c5954a',METAL)
    # Split the outer edge into small backward teeth, leaving the long
    # interior hooks free. Reinforce the cutting face with an amber keel.
    for sign in SIDES:
        path=[(p+.73*r*X+.61*d*sign*z,.19*d) for p,r,d,_ in rings[:-1]]
        horn(m,blade,path,'6b331f','dcad4d',METAL,9)
    for i in range(12):
        t=i/3
        j=int(t)+1
        a,r,d,_=rings[j]
        b,r1,d1,_=rings[j+1]
        q=a+(t%1)*(b-a)+(.8*r+.2*r1)*X
        fang(m,blade,q,q+v(.029-.001*i,-.039),.008,trim,.007*X,METAL)
    for i in range(14):
        j=1+i//3
        t=(i%3)/3
        p=(1-t)*rings[j][0]+t*rings[j+1][0]
        r=1-i/19
        a=p-.6*rings[j][1]*X
        fang(m,blade,a,a+v(-.094*r,-.056*r),.015*r,'995225',
             -.016*r*X+.012*r*Y,METAL)
        scute(m,blade,p+.92*rings[j][2]*z,z,-Y,.031*r,.023*r,
              '734522' if i%2 else 'b87439','d0a04c')
    for i in range(5):
        q = hinge+v(.022*i,.026-.025*i)+.013*z
        scute(m,blade,q+.018*z,z,Y,.034,.021,paint,trim)
    for face in SIDES:
        # A sclerotised hinge bridges both sides of the serrated tibia.
        n=face*z
        q=hinge+.046*n
        m.loft(limb,paint,[(q-.03*n,.062,.047),(q,.051,.041,trim),
                           (q+.009*n,.044,.032),(q+.011*n,.031,.023,INK),
                           (q+.017*n,.022,.018,trim),(q+.023*n,.012,.007)],
               20,METAL,n,Y,smooth=2)
        for i in range(10):
            t=.091*i+.023
            p=.947*bend+.053*hinge+t*upper+(.043+.009*sin(t*3.14))*n
            fang(m,limb,p,p-.021*X+.024*n,.004,'c99451',.006*Y)


def forewing(m, wing, a, b, t, z, paint, trim):
    """Gold-veined fly wings with a concave lower edge, a reinforced costa
    and oblique secondaries branching from the dark radius."""
    tangent = b-a
    n = unit(np.cross(tangent,t))
    def point(u,w):
        width = .009+.116*(sin(3.14159265*u)**.54)*(.46+.96*u)
        bend = (.054-.033*w*w)*sin(3.14*u)
        return a+u*tangent+t*width*w+n*bend
    for i in range(33):
        u=i/32
        for j in range(15):
            w=j/7-1
            q=point(u,w)
            c='dbb678' if abs(w)<.7 else '8a6341'
            m.point(wing,q,c,VEIN)
            m.finish[-1]=(VEIN,j/14,u)
        if i:
            strip(m,15,True)
    for w in (-1,-.38,0,1):
        path=[]
        for i in range(14):
            u=i/13
            path.append((point(u,w),.003+(.006 if abs(w)==1 else .004)*(1-u)))
        horn(m,wing,path,'805225',trim,CLOTH,8)
    for side in SIDES:
        for i in range(7):
            u=.09+.109*i
            path=[(point(u+.134*f,side*f),.0036-.002*f) for f in (0,.4,.7,1)]
            horn(m,wing,path,'9f6836','bd8449',CLOTH,6)
            if i<6:
                # Amber cells between adjacent branches in the pterostigma.
                for j in range(5):
                    w=.17+j*.17
                    vein=[(point(u+.134*w+.109*k,side*(w+.034*sin(3.14*k))),
                           .0017-.0008*k) for k in (0,.5,1)]
                    horn(m,wing,vein,'ad793c','d0a151',CLOTH,6)


def insect_legs(m, leg, lower, a, b, c, z, paint, trim, s):
    m.loft(lower,paint,[(b,.034,.029),(.86*b+.14*c,.046,.032,trim),
                        (.36*b+.64*c,.027,.02),(c,.015,.013,'623926')],
           15,SCALE,c-b,X,smooth=3)
    # Rows of short lateral spurs alternate with the heavy rear-facing barbs.
    for j in range(14):
        t=.052+.063*j
        axis=unit(c-b)
        edge=unit(np.cross(axis,z))
        for side in (-1,0,1):
            d=unit(z+.9*side*edge)
            q=b+t*(c-b)+(.034-.019*t)*d
            tip=q+.043*d-.049*axis+.011*sin(4.36*j)*edge
            fang(m,lower,q,tip,.008*(1-.48*t),trim,.01*d,METAL)
    for j in range(5):
        q = a+(.14+.176*j)*(b-a)
        r=.043+.01*sin(4*j)
        scute(m,leg,q+r*z,z,b-a,.046,.026,paint,trim)
    for i in range(7):
        q = b+(.053+.129*i)*(c-b)
        r = .042-.0034*i
        m.loft(lower,paint,[(q,r,r*.79),(q+.041*(c-b),r*1.14,r*.93,trim),
                            (q+.107*(c-b),r*.69,r*.69)],11,SCALE,c-b,X)
        fang(m,lower,q+.011*z,q+v(-.05,.043)+.033*z,.014,trim,v(-.011,0),METAL)
    moss(m,leg,.8*b+.2*a,.15,s,3)
    m.oval(lower,'64391d',c,(.032,.024,.027),10)
    for i in (-1,0,1):
        d = unit(X+.46*i*z)
        toe = c+.071*d-.014*Y
        m.loft(lower,paint,[(c,.018,.016),(c+.043*d,.016,.014),
                            (toe,.012,.014,trim)],12,SCALE,d,Y,smooth=2)
        fang(m,lower,toe,toe+.053*d-.014*Y,.012,'91613c',.015*Y,METAL)


def insect_build(m, fly):
    # The pronotum forms a spined collar above the folding scythes.
    spine=next(i for i,(name,_,_) in enumerate(m.joints) if name.startswith('Spine_'))
    tail=next(i for i,(name,_,_) in enumerate(m.joints) if name.startswith('Tail_'))
    shade='7d4d2d' if fly else '5d5e28'
    edge='c99554' if fly else 'b3a050'
    for s in SIDES:
        z=s*Z
        for row in range(8):
            t=row/7
            center=v(-.099+.171*t,.538+.316*t)
            for k in range(4):
                a=.85*k-1.42
                d=unit(cos(a)*z+sin(a)*(X-.51*Y))
                r=.101-.061*t+.027*t**8
                q=center+.96*r*d
                scute(m,spine,q,d,Y+.57*X,.057,.039,shade,edge,METAL,13)
                if k==1:
                    tip=q+v(-.049,.057)+.042*z
                    fang(m,spine,q,tip,.021,edge,-.015*X,METAL)
        if not fly:
            for i in range(6):
                a=.242*i
                d=cos(a)*Y+sin(a)*z
                path=[]
                for j in range(11):
                    t=j/10
                    q=v(-.119-.55*t,.505-.219*t*t)+(.104+.059*sin(t*3.14)-.1*t**4)*d
                    path.append((q,.008-.006*t))
                    if j in (2,4,6,8):
                        scute(m,tail,q,d,-X-.4*Y,.108,.042,shade,edge,METAL,12)
                horn(m,tail,path,shade,edge,METAL,7)
    p=np.asarray(m.xyz)
    names=np.array([n.split('_')[0] for n,_,_ in m.joints])
    bone=names[np.asarray(m.bones)[:,0]]
    x,y,z=p.T
    head=np.isin(bone,('Skull','Jaw'))
    x[head]=.132+.87*(x[head]-.132)
    z[head]*=.78
    y[head]=.96+.93*(y[head]-.96)-.15*(x[head]-.14)
    trunk=bone=='Spine'
    z[trunk]*=.84
    x[trunk]-=.025*np.clip((y[trunk]-.44)/.28,0,1)*np.clip((.91-y[trunk])/.22,0,1)
    if not fly:
        # Extend the tarsus and the folded elytra behind the walking legs.
        walk=np.isin(bone,('Thigh','Shin'))
        y[walk]*=1.17
        y[~walk]+=.102
        tail=bone=='Tail'
        x[tail]-=.12*np.clip((-.11-x[tail])/.51,0,1)
        y[tail]-=.057*np.clip((-.11-x[tail])/.51,0,1)
        z[walk]*=1.1
    else:
        wing=bone=='Wing'
        x[wing]+=.21*np.minimum(0,x[wing]+.172)
        y[wing]+=.021
        tail=bone=='Tail'
        y[tail]*=1.093
        y[~tail]+=.042
    m.xyz=list(p)


def shell(m, spine, base, k, elder, paint, shell, start):
    # Vaulted shell covered with a central series of worn vertebral plates and
    # two concentric rows of marginal scutes. Wet moss hangs from the outer rim.
    tufts = []
    scute(m,spine,base-.309*k*X,-X,Y,.206*k,.146*k,shell,'81764e',SCALE,21)
    for i in range(18):
        t=tau*i/18
        d=cos(t)*Y+sin(t)*Z
        q=base+k*v(-.031,.407*cos(t),.338*sin(t))
        n=unit(d-.31*X)
        scute(m,spine,q,n,X,.121*k,.091*k,shell,'756342',SCALE,17)
        if elder and d[1]>-.87:
            side=1 if d[2]>0 else -1
            tufts.append((q+.057*k*n,.26+.068*sin(i*1.62),side,6))
    # Interlocking carapace panels span the previously bare equatorial
    # seam. Raised rings trace successive years of shell growth.
    for layer in range(2):
        for i in range(15):
            a=tau*(i+.48*layer)/15
            d=cos(a)*Y+sin(a)*Z
            q=base+k*v(-.097-.084*layer,(.407-.046*layer)*cos(a),(.348-.044*layer)*sin(a))
            n=unit(d-(.22+.48*layer)*X)
            u=unit(X-n[0]*n)
            w=np.cross(n,u)
            scute(m,spine,q,n,u,.137*k,.112*k,shell,'8e7c55',METAL,18)
            for j in range(2):
                path=[]
                for t in np.linspace(0,tau,14):
                    r=(.69-.24*j)*(1+.045*cos(6*t))
                    p=q+k*((.033+.01*j)*n+r*(.132*cos(t)*u+.108*sin(t)*w))
                    path.append((p,.004*k))
                horn(m,spine,path,'5e4d32','91825b',METAL,6)
            if elder and d[1]>.11 and i%2:
                tufts.append((q+.05*n,.231+.076*sin(a),1 if d[2]>0 else -1,3))
    for i in range(11):
        t=tau*i/11
        d=cos(t)*Y+sin(t)*Z
        q=base+k*v(-.216,.284*cos(t),.238*sin(t))
        n=unit(-X+.74*d)
        scute(m,spine,q,n,d,.181*k,.119*k,shell,'837456',SCALE,20)
        for j in range(3):
            a=q+k*(.049*n+(.063-.055*j)*np.cross(X,d))
            scute(m,spine,a,n,d,.104*k,.021*k,'514633','716243')
        if elder:
            tufts.append((q+.054*n,.197+.093*cos(i),1 if d[2]>0 else -1,4))
    # The scute rings were built around -X. Turn their vault onto the back
    # before adding the ventral plates, keeping the rim clear of the knees.
    def vault(points):
        x, y, z = (points-base).T
        return np.stack((.53*x+.76*y-.065, .56*y-1.19*x+.585, z), axis=-1)

    m.xyz[start:] = list(vault(np.asarray(m.xyz[start:])))
    # Keep the moss hanging vertically as the dorsal plates tilt.
    for anchor, length, side, count in tufts:
        moss(m, spine, vault(anchor), length, side, count)
    for s in SIDES:
        for i in range(5):
            q=v(.178,.341+.051*i)+.161*s*Z
            scute(m,spine,q,X+.64*s*Z,Y,.054,.074,paint,'928061')


def frog(m, h, jaw, paint, elder):
    shell='665c42' if elder else '7a5433'
    # Wide frog mouth or keratinous snapping-turtle beak, both with fleshy lips.
    if elder:
        m.loft(h,'87734e',[(v(.35,.914),.178,.097),(v(.456,.914),.117,.076),
                            (v(.504,.891),.077,.059),(v(.539,.853),.049,.042),
                            (v(.557,.814),.022,.023),(v(.55,.785),.005,.006,BOOT)],
               18,CLOTH,X-.76*Y,Z,smooth=3)
        m.loft(jaw,'806d56',[(v(.219,.765),.178,.066),(v(.341,.716),.172,.057),
                              (v(.45,.684),.11,.041),(v(.512,.697),.045,.019),
                              (v(.523,.719),.023,.008,LINEN)],20,SCALE,X,Z,smooth=3)
        m.loft(jaw,'55322d',[(v(.23,.817),.158,.048),(v(.339,.773),.151,.042),
                              (v(.437,.734),.101,.022),(v(.496,.726),.044,.009)],
               15,CLOTH,X,Z,smooth=3)
        m.loft(jaw,'904d48',[(v(.294,.805),.082,.031),(v(.373,.788),.104,.032),
                              (v(.44,.767),.074,.024),(v(.483,.753),.031,.014,'b37261')],
               18,CLOTH,X,Z,smooth=3)
    else:
        m.loft(jaw,'a28b64',[(v(.153,.73),.127,.074),(v(.235,.747),.19,.114),
                              (v(.36,.757),.212,.091),(v(.459,.769),.153,.069),
                              (v(.523,.793),.069,.037)],21,SCALE,X,Z,smooth=3)
        m.loft(h,paint,[(v(.259,.858),.207,.065),(v(.353,.872),.211,.069),
                        (v(.456,.879),.161,.052),(v(.527,.862),.069,.035)],20,SCALE,X,Z,smooth=3)
    for s in SIDES:
        z=s*Z
        # The lower, receding lip follows the jaw. The cheeks stretch with it.
        if elder:
            for i in range(21):
                t=i/20
                for j in range(10):
                    u=j/9
                    q=v(.261+.208*t-.037*t*sin(3.14*u),.827-.011*t-(.024+.072*t)*u)
                    q+=(.207-.083*t*t-.024*u-.017*t*sin(u*3.14))*z
                    m.point(blend(h,jaw,u),q,'754035' if i>17 else '52322c',CLOTH)
                if i:
                    strip(m,10,s<0)
        else:
            for j in range(13):
                a=.094+.114*j
                q=v(.248+.28*sin(a),.795+.021*sin(a))+.218*cos(a)*z
                n=sin(a)*X+cos(a)*z
                scute(m,jaw,q,n,Y,.01,.013,'9d8159','bfa16d',n=12)
        for j in range(3):
            path=[]
            for i in range(9):
                t=i/8
                a=t*1.56
                y=.812+(j-1)*.014+.018*t-.112*t*(elder and j==0)
                p=v(.248+.279*sin(a),y)+.217*cos(a)*z
                path.append((p,.014 if j!=1 else .007))
            horn(m,jaw if j==0 else h,path,
                 ('957e51',INK,paint)[j],('b89a6b',INK,'a39467')[j],SCALE)
        brow = v(.348,1.022)+.17*z
        d=unit(.74*X+.09*Y+z)
        m.loft(h,paint,[(brow-.093*Y,.078,.073),(brow-.044*Y,.099,.085),
                        (brow,.086,.073),(brow+.056*Y,.064,.057),
                        (brow+.078*Y,.033,.036)],16,SCALE,smooth=3)
        eye(m,h,brow+.07*d,d,.053 if not elder else .039,'efa328',True,shell)
        horn(m,h,[(brow+v(.059,-.012)+.047*z,.013),(brow+v(.021,.061)+.056*z,.021),
                  (brow+v(-.051,.071)+.042*z,.018),(brow+v(-.114,.013)+.053*z,.006)],
             shell,'917753',SCALE,12)
        nostril(m,h,v(.475,.936)+.078*z,X+Y+.42*z,Z,.018,paint,'967a49')
        for j in range(16):
            a=.21+j*.208
            radial=cos(a)*unit(np.cross(Y,d))+sin(a)*Y
            q=brow+.065*d+.077*radial
            r=.014+.006*sin(j*4.8)
            scute(m,h,q,d,radial,r*1.52,r,paint,shell,n=12)
        for i in range(9):
            for j in range(4):
                q=v(.386-.032*i,.853+.032*j+.007*cos(i*3))+.226*z
                q-=z*(.026*max(0,3-i)+.007*j)
                w=.014+.01*abs(sin(i*3.71+j))
                scute(m,h,q,z,X,w*1.27,w,paint,shell)
                if elder and j==1 and i%2:
                    m.oval(h,'539579',q+.013*z,(.01,.008,.004),8,LIGHT)
        if elder:
            for i in range(5):
                p=v(.36+.032*i,.831)+(.158-.019*i)*z
                fang(m,h,p,p-.028*Y,.009,LINEN,.005*X)


def terrapin(m, spine, neck, h, jaw, paint, elder):
    # A thickly folded throat and broad cheek connect the lower jaw to the
    # plastron even when the head lifts to spit. Keep the muzzle socket fixed.
    hide='6f6546' if elder else '95744d'
    m.loft(neck,hide,[(v(.092,.329),.224,.216,paint,spine),
                      (v(.119,.437),.237,.238,hide,blend(spine,neck,.24)),
                      (v(.153,.553),.231,.253,hide,blend(spine,neck,.64)),
                      (v(.199,.653),.218,.238),
                      (v(.221,.741),.202,.239,paint),
                      (v(.243,.826),.177,.198,paint,blend(neck,h,.64))],
           32,SCALE)
    for i in range(7):
        y=.468+.038*i
        x=.142+.012*i
        points=[]
        for j in range(19):
            a=(j-9)*.13
            q=v(x+.222*cos(a),y+.052*(1-cos(a)),.247*sin(a))
            points.append((q,.016+.004*cos(3*a+i)))
        # Fold the throat across the plastron, tapering into each side.
        m.loft(neck,hide,[(q-.009*X,r*.76,r*1.16) for q,r in points],16,SCALE,Z,Y,smooth=2)
        for j in range(1,18):
            q,r=points[j]
            d=unit(X+q[2]*4*Z)
            scute(m,neck,q+.004*d,d,Y,.013,.017,hide,'92795a',n=8)
    for s in SIDES:
        z=s*Z
        m.loft(h,paint,[(v(.133,.853)+.132*z,.086,.051),
                        (v(.23,.872)+.173*z,.102,.081),
                        (v(.315,.881)+.168*z,.077,.067),
                        (v(.422,.875)+.138*z,.047,.046),
                        (v(.494,.861)+.085*z,.024,.021)],18,SCALE,X,Y,smooth=3)
        for i in range(3):
            path=[]
            for j in range(11):
                a=.15*j
                p=v(.213+.301*sin(a),.82+.016*i+.022*sin(a),s*(.237-.009*i)*cos(a))
                path.append((p,.014-.002*i))
            horn(m,h,path,paint,hide,SCALE,9)
    positions=np.asarray(m.xyz)
    names=np.array([n.split('_')[0] for n,_,_ in m.joints])
    bone=names[np.asarray(m.bones)[:,0]]
    head=np.isin(bone,('Skull','Jaw'))
    x,y,z=positions.T
    if not elder:
        x[head]=.233+.81*(x[head]-.233)
        z[head]*=1.09
    # Lower the turtle into its shell. Free the folded hindquarter from the
    # front legs and carry the shoulder over the elbow instead of behind it.
    shell=(bone=='Spine') & (x<.02)
    f=np.clip((.02-x[shell])/.22,0,1)
    y[shell]+=(.081+.037*y[shell])*f
    z[shell]*=1+.19*f
    hind=np.isin(bone,('Thigh','Shin'))
    x[hind]-=.074
    fore=np.isin(bone,('Foreleg','Hock'))
    x[fore]+=.061
    z[fore]*=1.06
    m.xyz=list(positions)


def turtle_fit(vertices, elder):
    # Retain the tall circular eyes, while the top of the shell domes
    # over the hind limbs and the webbed feet stay planted.
    points=np.array(vertices, dtype=float)
    x,y,z=points.T
    y*=.88 if elder else .85
    x*=1.08
    z*=1.13
    y+=.128*np.clip((x+.08)/.51,0,1)*np.clip((y-.4)/.29,0,1)
    return points


def forearm(m, hand, elbow, foot, s, elder, paint):
    z=s*Z
    axis=unit(foot-elbow)
    normal=unit(np.cross(z,axis))*s
    for i in range(6):
        t=.16+.126*i
        for j in range(6):
            a=.57*(j+.5*(i%2))-.64
            d=cos(a)*z+sin(a)*normal
            q=elbow+t*(foot-elbow)+(.113+.013*cos((t-.35)*6))*d
            if elder:
                scute(m,hand,q,d,axis,.058,.043,paint,'716a4d')
            else:
                r=.018+.009*cos(3*i+6*j)
                m.oval(hand,'7c613e' if j%2 else '5d432e',q-.019*d,(r,r,r),8,SCALE)
    if elder:
        for i in range(4):
            q=elbow+(.22+.17*i)*(foot-elbow)
            for j in range(5):
                d=unit(z*cos(.57*j-.87)+normal*sin(.57*j-.87))
                shield_plate(m,hand,q+.119*d,d,axis,.056,.046,paint,'95855f')
        path=[]
        for i in range(20):
            a=.54*i
            d=.008+.0024*i
            q=elbow+.45*(foot-elbow)+.145*z+d*(cos(a)*normal+sin(a)*axis)
            path.append((q,.004))
        horn(m,hand,path,'6fc6a2','b9dfb1',LIGHT,7)


def owl(m, h, jaw, neck, coat, disc, edge, elder):
    # The upper bill grows from the cere between the two facial disks.
    m.loft(h,'554639',[(v(.496,.824),.063,.052),(v(.541,.818),.076,.071,'817460'),
                        (v(.588,.809),.058,.061,'645948'),(v(.619,.791),.046,.044),
                        (v(.636,.759),.032,.039,'382d26'),(v(.636,.724),.023,.024),
                        (v(.619,.681),.003,.004,INK)],19,METAL,X-Y,Z,smooth=3)
    m.loft(jaw,'573a32',[(v(.47,.763),.079,.045),(v(.512,.712),.063,.04),
                          (v(.554,.625),.044,.034),(v(.584,.594),.025,.022),
                          (v(.596,.579),.005,.006,INK)],15,CLOTH,X-Y,Z,smooth=3)
    m.loft(jaw,BLOOD,[(v(.527,.761),.059,.028),(v(.549,.698),.049,.022),
                       (v(.572,.648),.034,.014,'ad6256'),(v(.588,.616),.014,.009)],
           15,CLOTH,X-Y,Z,smooth=3)
    m.loft(h,'231714',[(v(.49,.798),.062,.037),(v(.544,.777),.054,.031),
                        (v(.589,.759),.037,.018),(v(.618,.733),.018,.006)],
           18,CLOTH,X-Y,Z,smooth=3)
    for s in SIDES:
        z=s*Z
        center=v(.552,.868)+.091*z
        look=unit(X+.34*z)
        eye(m,h,center+.025*X,look,.041,'ffbe1d' if elder else 'ff7516',False,INK)
        # A bristly pale eyebrow turns into the swept ear tuft. The softer
        # down on the lower disk narrows toward the cere and leaves the eye clear.
        for i in range(52):
            a=.079*i-.38
            d=sin(a)*z+cos(a)*Y
            for j in range(3):
                wave=cos(7.84*i+3.1*j)
                w=.051+.033*j+.007*wave
                p=center+w*d+(.039-.31*w*max(0,sin(a)))*X-.011*j*Y
                tip=(.063+.012*wave)*d-.037*Y-.017*X+.006*wave*z
                tone='d5b999' if cos(a)>.83 else 'a46130' if elder else 'dfc8a9'
                hide.lock(m,h,p,tip,look,.008,INK if j==0 else disc,tone)
        nostril(m,h,v(.583,.841)+.046*z,X+.52*Y+z,X-Y,.012,'7d6a53','ab937a')
        # A narrow, dark lower bill frames the red tongue even in profile.
        horn(m,jaw,[(v(.481,.754)+.071*z,.013),(v(.539,.702)+.054*z,.012),
                    (v(.568,.636)+.037*z,.011),(v(.59,.594)+.011*z,.007)],
             '2f241d','817465',METAL,12)
        for i in range(10):
            t=i/9
            for j in range(8):
                u=j/7
                q=v(.499+.086*t-.022*sin(3.14*u),.759-.017*t-u*(.016+.096*t))
                q+=(.063-.021*t-.012*sin(3.14*u))*z
                m.point(blend(h,jaw,u),q,'351b19' if i<8 else '773630',CLOTH)
            if i:
                strip(m,8,s<0)
        # Fine facial down follows the cheekbone into a heart-shaped ruff.
        # Break up the lower border near the bill and darken the outer edge.
        for i in range(31):
            a=i*.142-.36
            d=sin(a)*z+cos(a)*Y
            start=center+.041*d+.012*X
            for row in range(3):
                reach=.093+.053*row+.015*sin(3.1*row+i*2.7)
                height=reach*cos(a)-.035-.016*row
                width=max(-.068,reach*sin(a))+.011*row
                tip=center+height*Y+width*z-(.008+.017*row+.36*width)*X
                plume(m,h,start,tip,.016+.005*row,look,INK if row==0 else disc,
                      edge if row==2 else disc,.79)
                start=.51*tip+.49*start+.011*look
        # Small contour feathers fill the round skull above the brows and
        # soften the cheeks below the bill without covering the pupils.
        for row in range(5):
            for j in range(11):
                wave=sin(j*3.13+row*4.41)
                p=v(.541-.026*row-.0009*j*j,.931+.024*row+.009*wave)+(.018*j)*z
                end=p+v(-.099-.017*wave,.075-.008*row)+(.024+.003*j)*z
                plume(m,h,p,end,.023,X+Y+z,coat,disc if (j+row)%5==0 else edge,.72)
        for j in range(16):
            q=v(.543-.003*j,.805-.006*j)+(.043+.005*j)*z
            plume(m,h,q,q+v(.025,-.091+.013*sin(j*3.82))+.038*z,.014,look,
                  INK,disc if j%4 else coat,.63)
        # The inner edge of the brow crosses in front of the upper eyelid.
        for i in range(13):
            p=center+v(.047,-.018+.007*i)-.069*z
            q=p+v(-.123+.032*sin(1.7*i),.105+.009*i+.031*cos(i*3.3))+(.219+.022*sin(i))*z
            plume(m,h,p,q,.019,X+z,'d1baa0' if i<3 else disc,coat,.94)
            p=v(.459-.016*i,.921+.009*cos(i))+.145*z
            q=p+v(-.118,.246-.007*i)+(.084+.009*i)*z
            plume(m,h,p,q,.036,z+.6*X,coat,edge if i%3==1 else '2b221f',.92)
        for j in range(4):
            for i in range(11):
                p=v(.474-.025*i,.949-.056*j)+(.147+.017*j)*z
                q=p+v(-.107,-.092-.017*j+.016*sin(i*1.7+j))+.096*z
                plume(m,h,p,q,.032,z,coat,'976342' if i%4==0 else edge,.72)
        for row in range(4):
            for i in range(9):
                p=v(.459-.016*i-.027*row,.699-.058*row)+(.024+.031*i)*z
                q=p+v(.059-.009*i,-.156+.01*i+.014*sin(i*2.35+row))+.033*z
                shade='d7c3a9' if elder and i<6 else '68432f' if elder else '956143'
                plume(m,neck,p,q,.038,X+z,coat,shade,.67)
        for i in range(10):
            for j in range(8):
                wave=sin(4.17*i+2.03*j)
                p=v(.247-i*.062+.02*wave,.977-.041*j-.0022*i*i)+(.021+.038*j)*z
                q=p+v(-.19+.037*wave,-.025-.023*j-.012*i+.029*wave)+.101*z
                shade='754629' if (i+j)%3==0 else '412622' if elder else '855234'
                plume(m,0,p,q,.067+.009*wave,Y+z,coat,shade,.68)
        # Longer scapular feathers overlap the elbow and flank.
        for i in range(10):
            for j in range(4):
                p=v(.27-.065*i,.841-.066*j-.0019*i*i)+(.225+.031*j)*z
                q=p+v(-.204,-.214+.031*sin(2*i+6*j))+.061*z
                plume(m,0,p,q,.049,z+.34*Y,coat,'9a582b' if (i+j)%4==0 else '673f2d',.87)


def bear_paw(m,leg,bend,foot,s,front,elder,fur,coat):
    z=s*Z
    axis=unit(foot-bend)
    hide.sleeves(m,leg,bend,foot,s,coat,elder and front,True)
    m.loft(leg,fur,[(bend-.13*(foot-bend),.106,.11,coat),
                    (.77*bend+.23*foot,.152,.135),(.47*bend+.53*foot,.149,.129),
                    (.23*bend+.77*foot,.129,.114),(foot,.096,.117)],
           23,FUR,axis,Z,smooth=3)
    m.loft(leg,fur,[(foot-.08*X,.041,.086),(foot-.046*X,.063,.117),
                    (foot+.041*X,.074,.128),(foot+.096*X,.06,.113),
                    (foot+.147*X,.041,.088)],19,FUR,X,Y,smooth=3)
    for j in range(4):
        t=j-1.5
        a=foot+.074*X+.061*t*Z
        b=a+v((.094 if elder else .07)-abs(t)*.021,.001,.012*t)
        m.loft(leg,fur,[(a-.026*X,.061,.037),(a,.064,.039),
                        (.53*a+.47*b,.062,.041),(b,.049,.034),
                        (b+.022*X,.032,.029,coat)],13,FUR,X,Y,smooth=3)
        tip=b+v(.098 if elder else .071,-.116 if front and s>0 else -.052)
        # A broad keratin root and a recurved point emerging from the fur.
        horn(m,leg,[(b-.009*X,.033),(b+.022*X+.012*Y,.032),
                    (b+.05*X+.013*Y,.024),(tip+.044*Y+.009*X,.012),(tip,.001)],
             '72543b','30221d',METAL,18)
        for i in range(9):
            a=i*.367
            d=sin(a)*Y+cos(a)*Z
            q=b-.041*X+.04*d
            plume(m,leg,q,q+v(.074+.008*sin(j+i),.004)+.012*d,.011,d,coat,fur,.49)
        if front and s>0:
            m.loft(leg,'362421',[(b-.03*Y,.025,.014),(b-.047*Y,.037,.026),
                                  (b-.059*Y,.029,.019)],16,CLOTH,-Y,X,smooth=3)
    tangent=unit(np.cross(axis,z))
    for row in range(3):
        for i in range(14):
            angle=tau*(i+.48*row)/14
            d=cos(angle)*z+sin(angle)*tangent
            p=bend+(.232*row-.13)*(foot-bend)+(.115+.008*row)*d
            q=p+(.48+.13*sin(i*2.7))*(foot-bend)+.056*d
            shade=fur if i%4 or not elder else '795741'
            plume(m,leg,p,q,.04,d,coat if row==0 or elder else fur,shade,.51)
    if front:
        # Distinct barred ivory sleeves on elders. Short guard hairs
        # gather around the wrist and frame the claw roots in both ranks.
        for i in range(24):
            a=tau*i/24
            d=cos(a)*z+sin(a)*tangent
            for row in range(4):
                t=.05+.19*row+.028*sin(3*i)
                q=bend+t*(foot-bend)+(.146+.017*sin(4*t))*d
                tip=q+.27*(foot-bend)+.031*d+.012*sin(6*i+row)*tangent
                shade='eadac2' if elder else 'b0825a'
                base='634736' if elder else '603726'
                plume(m,leg,q,tip,.024,d,base,shade,.38)
        m.tube(leg,'8c4122',bend,bend+.125*(foot-bend),.132,.131,17,TEAM)


def shoulder_ruff(m,limb,root,bend,s,coat,elder):
    """Layer shaggy fur over the rounded upper arm and the shoulder joint."""
    hide.sleeves(m,limb,root,bend,s,coat,elder,False)
    m.loft(limb,coat,[(root+.223*Y,.072,.062),(root+.185*Y,.141,.129),
                      (root+.099*Y,.191,.159),(root,.209,.179),
                      (.56*root+.44*bend,.182,.153),(bend,.122,.114)],
           24,FUR,-Y,X,smooth=3)
    # Layered scapular feathers overlap the leading shoulder to protect
    # the upper arm. Backward rake lets the forepaw swing underneath.
    for row in range(4):
        for j in range(17):
            a=.18*j-1.41
            d=cos(a)*s*Z+sin(a)*X
            wave=sin(j*3.71+row*7.26)
            p=root+(.235-.054*row)*Y+(.122+.035*row+.017*wave)*d
            end=p+v(-.137,-.174+.028*wave)+.066*d
            tint='ad6334' if j%3 else '643426'
            plume(m,limb,p,end,.048+.007*wave,d,'432924',tint,.62)
    for row in range(6):
        for j in range(14):
            a=.21*(j+.48*(row%2))-.91
            wave=sin(7.7*j+4.53*row)
            d=sin(a)*X+cos(a)*s*Z
            p=root+.142*Y+.28*row*(bend-root)+(.131+.031*sin(.83*row))*d
            tip=p+v(.024*wave,-.127+.024*wave)+.056*d
            colour='d3b797' if elder and row>=4 else 'a35c34' if j%4==0 else coat
            plume(m,limb,p,tip,.031+.007*wave,d,coat,colour,.68)


def bear_build(m):
    # Lengthen the supporting legs and pull the low belly up under the ribcage.
    # A wider near shoulder exposes the lifted striking paw.
    pts=np.asarray(m.xyz)
    x,y,z=pts.T
    names=np.array([n.split('_')[0] for n,_,_ in m.joints])
    bone=names[np.asarray(m.bones)[:,0]]
    standing=np.isin(bone,('Hock','Haunch','Foreleg'))
    core=~standing
    shoulder=np.clip((y-.14)/.48,0,1)
    step=np.clip((y-.09)/.35,0,1)
    z[core]*=.9
    y[core]+=.104+.044*np.clip((.61-y[core])/.31,0,1)
    y[standing]+=.117*step[standing]
    strike=standing & (z>0) & (x>.066)
    x[strike]+=.094*np.clip((x[strike]-.066)/.42,0,1)
    z[strike]+=.065*shoulder[strike]
    x[core]+=.032*np.clip((y[core]-.61)/.36,0,1)
    m.xyz=list(pts)


def shield_plate(m,bone,p,d,tangent,reach,width,paint,edge):
    """Pointed armour on the Mighty Gorgon with an inset ridge and swept tip."""
    d=unit(d)
    u=unit(tangent-d*np.dot(tangent,d))
    w=unit(np.cross(d,u))
    controls=((-1,.21,-.13),(-.74,.72,.03),(-.42,1,.29),(-.07,.91,.39),
              (.26,.73,.34),(.57,.46,.29),(.85,.21,.23),(1,.013,.21))
    rings=[]
    for t,b,h in controls:
        q=p+reach*t*u+h*width*d+.104*width*t*t*w
        rings.append((q,width*b,width*(.19*b+.002),edge if t>.79 else paint))
    start=len(m.xyz)
    m.loft(bone,paint,rings,16,METAL,u,w,smooth=2)
    # Fold the shoulder crest, dish each edge and raise a contrasting lip.
    for idx in range(start,len(m.xyz)):
        a=tau*(idx-start)/16
        t=((idx-start)//16)/14
        m.xyz[idx]+=width*sin(3.14*t)*(.12-.28*cos(a)**2)*d
    shell=np.asarray(m.xyz[start:]).reshape(-1,16,3)
    for j in (1,7):
        path=[(q,.052*width*(1-.82*t)) for q,t in zip(shell[::2,j],np.linspace(0,1,len(rings)))]
        m.loft(bone,edge,[(q,r,r) for q,r in path],6,METAL,u,w)
    path=[(q+(r*.93)*d,.27*r) for q,_,r,_ in rings]
    m.loft(bone,edge,[(q,r,r) for q,r in path],7,METAL,u,w,smooth=2)


def bull_face(m,h,jaw,neck,s,coat,plate,mighty):
    z=s*Z
    edge='758579' if mighty else '8e7950'
    d=unit(.48*X+z)
    center=v(.616,.787)+.174*z
    eye(m,h,center+.026*d,d,.026,'81d9bd',True,coat)
    # Bridge the cheek to the nostril, then turn the orbit into the brow.
    m.loft(h,coat,[(v(.443,.777)+.122*z,.085,.043),
                   (v(.513,.733)+.147*z,.102,.056),
                   (v(.602,.696)+.139*z,.084,.049),
                   (v(.674,.645)+.123*z,.069,.038),
                   (v(.744,.625)+.111*z,.041,.023)],
           17,SCALE,X-.45*Y,Y,smooth=3)
    for j in range(5):
        q=v(.55+.039*j,.868-.032*j)+(.128-.009*j)*z
        scute(m,h,q,X+Y+z,X-Y,.058,.042,plate,coat,METAL,13)
    horn(m,h,[(center+.083*X-.054*z,.011),(center+.029*X+.018*Y,.027),
               (center-.041*X+.042*Y+.021*z,.038),(center-.148*X+.094*Y+.024*z,.014)],
         coat,plate,METAL,15)
    for i in range(4):
        q=v(.564-.022*i,.776-.062*i)+.156*z
        if mighty:
            shield_plate(m,h,q,z,-.75*X-Y,.138,.073,plate,edge)
        else:
            hide.tortoise_plate(m,h,q,z,X,.092,.065,plate,coat)
    # Flaring muzzle with a curled upper lip and wet nostril.
    p=v(.829,.611)+.087*z
    n=unit(X+.5*z+.09*Y)
    nostril(m,h,p,n,Y+.26*z,.039,'674938','ab8165')
    m.loft(jaw,'584136',[(v(.63,.516)+.069*z,.061,.071),(v(.709,.51)+.074*z,.056,.073),
                           (v(.785,.504)+.056*z,.042,.062),(v(.832,.51)+.029*z,.025,.04)],
           20,CLOTH,X,Y,smooth=3)
    for i in range(12):
        a=.47+.091*i
        q=v(.753+.086*sin(a),.564+.011*sin(i*3.2))+.142*cos(a)*z
        d=unit(sin(a)*X+cos(a)*z)
        m.oval(h,'412d27',q,(.006,.005,.006),12)
        horn(m,h,[(q,.0023),(q+.021*d,.0019),(q+.041*d-.013*Y,.0011),
                   (q+.061*d-.031*Y,.00045)],'765841','b2956b',FUR,7)
    for j in range(16):
        q=v(.773-.009*j,.491-.009*cos(j*2.4))+(.012+.006*j)*z
        tip=q+v(-.032,-.126+.018*sin(j*4.74))+.027*z
        plume(m,jaw,q,tip,.018,X+z,'524032','231e19',.26)
    for j in range(3):
        xoff=.007*(j!=1)
        yoff=.017*(j-1)
        path=[(v(x+xoff,y+yoff)+width*z,r) for x,y,width,r in (
            (.643,.561,.112,.011),(.723,.541,.134,.012),(.779,.532,.119,.012),
            (.819,.529,.081,.013),(.831,.532,.042,.01),(.833,.536,0,.009))]
        horn(m,jaw if j==0 else h,path,INK if j==1 else '544239',
             INK if j==1 else '725547',CLOTH,12)
    horn(m,h,[(v(.441,.822)+.14*z,.021),(v(.396,.806)+.218*z,.051),
               (v(.354,.792)+.285*z,.038),(v(.327,.781)+.348*z,.003)],plate,coat,SCALE,14)
    for i in range(7):
        q=v(.412-.008*i,.824-.005*i)+(.217+.013*i)*z
        plume(m,h,q,q+v(-.082,.031*sin(4.09*i))+.042*z,.011,Y+z,coat,'967456',.57)
    base=v(.492,.896)+.13*z
    # Rounded plates bridge the otherwise smooth forehead to the horn
    # cores. Short directional hair follows the masseter into the dewlap.
    for row in range(4):
        for j in range(6):
            t=j/5
            p=v(.496+.201*t+.014*row,.96-.151*t-.019*row)+(.024+.033*row)*z
            d=unit(Y+.92*X+row*.43*z)
            scute(m,h,p,d,X-Y,.048,.035,plate,edge,METAL,15)
    for row in range(6):
        for i in range(19):
            wave=sin(4.5*i+2.6*row)
            p=v(.492+.011*i,.76-.039*row-.005*i)+(.164+.017*sin(i*.21))*z
            delta=v(-.054+.024*wave,-.081+.019*wave)+.035*z
            hide.lock(m,h,p,delta,z,.011+.003*wave,coat,'484031' if not mighty else '293733')
    for row in range(7):
        for j in range(14):
            wave=sin(j*3.1+row*2.7)
            p=v(.645-.033*row,.522-.014*row)+(.012*j)*z
            tip=v(-.109+.024*wave,-.193+.036*wave)+.047*z
            hide.lock(m,neck,p,tip,unit(X+z),.017,coat,'342d25' if not mighty else '182425')
    horn(m,h,[(base,.089),(base+v(-.016,.006)+.104*z,.084),
              (base+v(-.021,.021)+.192*z,.069),(base+v(-.017,.056)+.247*z,.058),
              (base+v(.008,.113)+.282*z,.042),(base+v(.038,.169)+.293*z,.029),
              (base+v(.094,.229)+.281*z,.014),(base+v(.142,.259)+.246*z,.002)],
         '55442e','ac8e68',METAL,24)
    for i in range(11):
        t=i/10
        q=base+v(-.018*t,.015*t)+(.033+.149*t)*z
        r=.095-.021*t
        m.loft(h,coat,[(q,r,r),(q+.006*z,r+.004,r+.004,edge),(q+.011*z,r,r)],
               21,TEAM if i in (0,1) else METAL,z,Y)
    for i in range(6):
        for j in range(3):
            p = v(.396-.06*i,.86-.094*j+.018*sin(i))+(.159+.019*i)*z
            if mighty:
                shield_plate(m,neck,p,z,-.57*X-Y,.162,.076,plate,edge)
            else:
                hide.tortoise_plate(m,neck,p,z,X-Y,.091,.069,plate,coat)
    moss(m,h,v(.513,.67)+.178*z,.207,s)
    moss(m,neck,v(.271,.57)+.274*z,.197,s)
    for i in range(8):
        q=v(.606-.019*i,.571-.014*i)+(.02+.015*i)*z
        plume(m,neck,q,q+v(-.066,-.156+.024*cos(i))+.048*z,.036,X+z,
              '403225',INK,.71)


def bull_build(m):
    # Pull the muzzle toward the nasal bridge, raking the face forward under
    # the horns. Widen the shoulders and carry the weight higher on long shins.
    pts=np.asarray(m.xyz)
    x,y,z=pts.T
    names=np.array([n.split('_')[0] for n,_,_ in m.joints])
    bone=names[np.asarray(m.bones)[:,0]]
    head=np.isin(bone,('Skull','Jaw'))
    muzzle=np.clip((x-.51)/.28,0,1)
    z[head]*=1-.26*muzzle[head]
    y[head]+=.152*muzzle[head]
    x[head]-=.048*muzzle[head]
    horns=head & (np.abs(z)>.245)
    z[horns]*=1+.15*np.clip((np.abs(z[horns])-.245)/.16,0,1)
    back=(bone=='Body') | (bone=='Ram')
    y[back]+=.057*np.clip((x[back]+.31)/.36,0,1)*np.clip((y[back]-.42)/.24,0,1)
    x[back]*=.972
    y+=.146*np.clip(y/.43,0,1)
    m.xyz=list(pts)


def bull_leg(m,leg,shin,root,knee,ankle,s,plate,coat,mighty):
    z=s*Z
    m.loft(leg,plate,[(knee-.039*Y,.068,.064),(knee,.085,.081),
                      (.6*knee+.4*root,.112,.104),(.34*knee+.66*root,.146,.138),
                      (root,.161,.148),(root+.116*Y,.134,.117),(root+.181*Y,.077,.081)],
           19,SCALE,smooth=3)
    m.loft(shin,plate,[(knee+.053*Y,.079,.077),(knee,.096,.083),
                        (.58*knee+.42*ankle,.072,.066),(ankle,.063,.068)],17,METAL,-Y,smooth=3)
    for i in range(7):
        t=.21*i-.235
        bone=leg if t<.898 else shin
        a=(1-t)*root+t*knee if bone==leg else knee+(t-.84)*(ankle-knee)*2.6
        r=.15-.077*max(0,t)
        if mighty:
            for j in range(5):
                d=cos(.98*(j-2))*z+sin(.98*(j-2))*X
                shield_plate(m,bone,a+.91*r*d,d,-Y,.84*r,.69*r,plate,'617365')
        else:
            m.loft(bone,plate,[(a-.061*Y,r*.88,r*.89,coat),(a-.051*Y,r*.99,r*.98),
                               (a-.028*Y,r*1.14,r*1.15),(a+.009*Y,r*1.12,r*1.1),
                               (a+.044*Y,r*.83,r*.82,coat)],21,METAL,smooth=2)
            hide.tortoise_plate(m,bone,a+1.04*r*z,z,Y,.061,r*.88,plate,'918057')
    # Tuck successively smaller protective scales over the shin and fetlock.
    for i in range(4):
        t=.089+.23*i
        for j in range(5):
            a=.84*(j-2)
            d=unit(cos(a)*z+sin(a)*X)
            q=knee+t*(ankle-knee)+(.09-.023*t)*d
            if mighty:
                scute(m,shin,q,d,Y,.061,.041,plate,'737d70',METAL,10)
            else:
                scute(m,shin,q,d,Y,.061,.049,plate,'89784c',METAL,14)
    for j in SIDES:
        p=ankle+.039*j*Z
        m.loft(shin,'332b24',[(p+v(.049,-.097),.109,.046),(p+v(.05,-.09),.112,.046,'59483b'),
                               (p+v(.047,-.082),.111,.044),(p+v(.024,-.031),.09,.042),
                               (p,.068,.034,'6d5b44'),(p+.013*Y,.057,.032,coat)],
               18,CLOTH,smooth=2)
    for row in range(3):
        for i in range(24):
            a=.184*i-2.11
            d=cos(a)*z+sin(a)*X
            wave=sin(7.1*i+row*2.46)
            p=ankle+(.082+.005*wave)*d+(.015+.019*row)*Y
            hide.lock(m,shin,p,.025*d-(.043+.014*wave)*Y,d,.009,coat,'463929')
