"""Anatomy of the grave crawlers, weavers, and the two mounted knights."""
from math import cos, sin, tau

import numpy as np

from beasts import horse_leg
from skin import (BLUE, BOOT, CLOTH, FUR, LIGHT, METAL, SIDES, STEEL, TEAM,
                  X, Y, Z, blend, unit, v)
from .necropolis import ASH, BLACK, BLOOD, BONE, BRASS, CYAN, IRON, VOID, blade, cape
from .necro_body import pauldron, winding
from .necro_faces import skull
from .necro_sculpt import (BONE_SURFACE, SKIN_SURFACE, ball, collar, curl, curve,
                           finger_grip, ribbon, ring, rivets, tatter)


def taper(m,start,a,b,profile):
    """Re-contour a complete limb, including its attached tendons or armour."""
    data = np.asarray(m.xyz[start:])
    axis = b-a
    t = ((data-a)@axis)/np.dot(axis,axis)
    centers = a+t[:,None]*axis
    scale = np.interp(t,*zip(*profile))
    m.xyz[start:] = list(centers+(data-centers)*scale[:,None])


def talons(m,bone,p,s,flesh,reach):
    """Splayed plantar pads, extended joints and a deeply curved keratin tip."""
    field = SKIN_SURFACE
    ball(m,bone,p,(.067,.037,.071),flesh,field,14)
    for i in range(-2,3):
        spread = .042*s*i
        length = reach*(1.31-.092*i*i+.046*sin(i))
        a = p+v(.029,.013,spread*.68)
        b = p+v(.049+length*.16,.022-.007*abs(i),spread*1.14)
        d = p+v(.034+length*.46,.002-.008*abs(i),spread*1.57)
        e = p+v(.027+length*.66,-.039,spread*1.69)
        end = v(e[0]+.029,.003,e[2]+spread*.096)
        curve(m,bone,[p,a,b,.5*(b+d),d,e],(21,17,17,11,15,12),flesh,field,Y,n=14,smooth=4)
        for q in (b,d,e):
            ball(m,bone,q,(.018,.017,.016),flesh,field,14,9)
            for k in (-1,1):
                curve(m,bone,[q+v(.004*k,.016*cos(t),.015*sin(t))
                      for t in np.linspace(-1.5,1.5,8)],1.1,'6f4f3d',field,X,n=6)
        # A fluted horn emerges under a fleshy cuticle and hooks into the earth.
        path=[d,e,e+v(.027,-.006),.44*e+.56*end+.031*X,end+.014*Y+.014*X,end]
        curve(m,bone,path,(7,17,15,11,6,.7),
              (ASH,ASH,'917155','593922','38261a',VOID),14,Z,1.15,16,4)
        for side in (-1,1):
            curve(m,bone,[q+Z*side*r for q,r in zip(path,(.006,.015,.013,.01,.004,0))],
                  (1,2.1,2.2,1.5,1,.4),'463122',14,Z,n=8)
        curve(m,bone,[p+Y*.026,a+Y*.017,b+Y*.014,d+Y*.014],
              (4,4,3,1),BONE,field,Y,n=7)


def haunches(m,chest,neck,head,c,flesh,savage):
    field = SKIN_SURFACE
    # Raised dorsal processes follow the arched back into the neck.
    for i in range(13):
        t = i/12
        p = v(.287-.596*t,.909-.208*t+.063*sin(t*4.3))
        ball(m,chest,p,(.047,.048,.057),flesh,field,15)
        if savage:
            curl(m,chest,p,p+v(-.167,.126+.059*cos(i*.8)),v(.035,.068),26,ASH,BONE)
        else:
            curl(m,chest,p,p+v(-.046,.054),v(.008,.002),21,ASH,BONE)
    for i in range(5):
        p = c+v(-.129+.053*i,.071)
        curl(m,head,p,p+v(-.089,.053-.006*i),v(.011,.013),18,ASH,BONE,field)
    for s in SIDES:
        for i in range(8):
            x = -.137+.047*i
            t = i/7
            y = .692+.053*sin(t*1.8)
            w = .136+.087*t
            h = .116+.071*t
            path = [v(x-.048,y+h,.021*s),v(x-.023,y+h*.89,w*.59*s),
                    v(x,y+h*.53,w*.91*s),v(x+.011,y,w*1.07*s),
                    v(x+.031,y-h*.51,w*.94*s),v(x+.052,y-h*.84,w*.63*s),
                    v(x+.053,y-h*.96,w*.26*s)]
            curve(m,chest,path,(13,21,17,18,16,13,7),
                  ('947f6f',flesh,'ad9581',flesh,'a5876c',ASH,flesh),field,X,.77,12,3)
        for i in range(5):
            p = v(.185-.034*i,.836,.111*s)
            q = c+v(-.024,.018,.071*s)
            line = [p,p+v(.081,.022,.03*s),q-.128*X+.056*Y,q]
            curve(m,neck,line,(17,23,12,5),flesh if i%2 else ASH,field,Y,n=11,smooth=3)
        hip = v(-.249,.537,.114*s)
        knee = v(-.026-.042*s,.252,.196*s)
        ankle = v(-.369-.071*s,.127,.217*s)
        leg = m.bone('Haunch',0,hip,s)
        shank = m.bone('Hock',leg,knee,s)
        start = len(m.xyz)
        m.loft(leg,flesh,[(hip+v(-.095,.062),.068,.069),(hip,.126,.135),
               (.69*hip+.31*knee+.017*X,.123,.131),(.34*hip+.66*knee,.081,.097),
               (knee-.036*Y,.056,.059)],22,field,knee-hip,Z,smooth=4)
        m.loft(shank,flesh,[(knee+.038*X,.052,.05),(knee,.077,.081),
               (.68*knee+.32*ankle,.072,.077),(.27*knee+.73*ankle,.039,.042),
               (ankle,.045,.052)],18,field,ankle-knee,Z,smooth=4)
        for i in range(3):
            off = v((i-1)*.063,.0,s*.081)
            curve(m,leg,[hip+.047*Y+off,hip+off,.64*hip+.36*knee+off,
                  .38*hip+.62*knee+.83*off,knee+.45*off],
                  (9,41,51,32,8),flesh,field,Z,1.21,12,3)
            off = v(.0,(i-1)*.037,s*.056)
            curve(m,shank,[knee+.53*off,.64*knee+.36*ankle+off,
                  .37*knee+.63*ankle+.83*off,ankle+.51*off],
                  (7,24,13,5),ASH if i==0 else flesh,field,Y,n=10,smooth=3)
        taper(m,start,hip,knee,((0,.93),(.31,.87),(.58,.8),(.93,.97),(1,1)))
        ball(m,shank,ankle,(.059,.052,.054),flesh,field)
        curve(m,shank,[ankle,ankle+v(.043,-.043),ankle+v(.079,-.04),ankle+v(.108,-.022)],
              (52,41,37,48),flesh,field,Z,.76,13)
        talons(m,shank,ankle+v(.108,-.022),s,flesh,.084)
        hinge = v(.186,.746,.184*s)
        elbow = v(.079-.061*s,.428,.303*s)
        reach = .179 if savage else .13
        hand = v(.371-.132*s,.066+.46*reach,.32*s)
        arm = m.bone('Foreleg',chest,hinge,s)
        wrist = m.bone('Talon',arm,elbow,s)
        start = len(m.xyz)
        m.loft(arm,flesh,[(hinge+.146*Y,.049,.06),(hinge+.071*Y,.117,.132),
               (hinge-.011*Y,.124,.143),(.64*hinge+.36*elbow,.103,.097),
               (.19*hinge+.81*elbow,.057,.078),(elbow,.059,.062)],
               22,field,elbow-hinge,Z,smooth=4)
        m.loft(wrist,flesh,[(elbow-.041*X,.041,.052),(elbow,.064,.081),
               (.72*elbow+.28*hand,.062,.074),(.35*elbow+.65*hand,.036,.041),
               (hand,.037,.033)],20,field,hand-elbow,Z,smooth=4)
        for i in range(6):
            a = .24+.51*i
            side = v(cos(a),0,s*sin(a))
            path = [hinge+.073*Y+.064*side,hinge+.103*side,
                    .7*hinge+.3*elbow+.111*side,.33*hinge+.67*elbow+.078*side,
                    elbow+.041*side]
            curve(m,arm,path,(11,22,25,15,7),flesh,field,Y,n=12,smooth=3)
            path = [elbow+.051*side,.86*elbow+.14*hand+.067*side,
                    .63*elbow+.37*hand+.058*side,.3*elbow+.7*hand+.037*side,hand+.025*side]
            curve(m,wrist,path,(13,21,17,9,4),flesh if i%2 else ASH,field,Z,n=10,smooth=3)
            if savage and i<4:
                p = hinge+v(.056-.036*i,.073,s*(.064+.019*i))
                curl(m,arm,p,p+v(-.116,.162-.017*i,.122*s),v(.024,.039),34,ASH,BONE)
                p = elbow+.029*side
                curl(m,wrist,p,p+v(-.142,.092,.062*s),v(.031,.024),24,ASH,BONE)
        taper(m,start,hinge,elbow,((0,.95),(.45,.87 if savage else .77),(.91,.97),(1,1)))
        talons(m,wrist,hand,s,flesh,reach)
        m.vane(arm,hinge+.11*s*Z,elbow+.06*s*Z,.017,s*Z,BLUE,BLUE,TEAM,.48)


def carapace(m,thorax,belly,head,plate,rim,pale):
    """Raised ivory mask on the abdomen and articulated tarsal blades."""
    border = BRASS if pale else '81736a'
    m.loft(head,plate,[(v(.298,.508),.088,.141),(v(.409,.497),.16,.202),
           (v(.51,.467),.14,.197),(v(.557,.469),.133,.176),
           (v(.589,.464),.096,.128),(v(.614,.458),.063,.092,rim)],
           24,14,X,Y,smooth=4)
    origin = v(-.221,1.022)
    axis,normal = unit(v(.72,-.69)),unit(v(.69,.72))
    # A full relief tilted into the slope of the abdomen, with the teeth
    # tapering into the armoured lower rim.
    start = len(m.xyz)
    skull(m,belly,belly,v(0,0),'ebd8a6' if pale else '8b807a',False)
    for p in m.xyz[start:]:
        x,y,z = p
        p[:] = origin+(x*1.41-.025)*normal-y*2.35*axis+z*2.76*Z
    ring(m,belly,origin-.034*normal,axis,Z,.245,.247,12,border,METAL,44)
    for s in SIDES:
        for i in range(6):
            p = v(.453-.076*i,.629+.041*i-.007*i*i,s*(.102+.014*i))
            q = p+v(-.173,.132-.014*i,.093*s)
            path = [p-.04*Y,p,p+v(-.067,.056,.091*s),q]
            curve(m,thorax,path,(43,78,61,6),plate,BONE_SURFACE,X,.42,14,3)
            curve(m,thorax,[k+.024*Y for k in path],(4,9,7,2),border,METAL,X)
        # Radial ribs on the dome break the broad dark shell between the spines.
        for i in range(8):
            t = i/7
            x = -.69+.51*t
            h = .95+.236*sin(.39+2.64*t)
            w = .188+.198*sin(.39+2.58*t)
            line = [v(x-.024,h-.024,.053*s),v(x,h+.013,.115*s),
                    v(x+.044,h-.097,.82*w*s),v(x+.027,.841,w*s),
                    v(x-.021,.702,w*.97*s),v(x-.063,.601,.78*w*s)]
            curve(m,belly,line,(7,21,34,32,28,3),plate,14,X,.63,11,3)
            if pale or i%2==0:
                curve(m,belly,[p+.021*s*Z for p in line],(4,7,9,6,6,1),rim,METAL,X)
            p = line[2]
            curl(m,belly,p,p+v(-.086,.109,.089*s),v(.034,.009),31,rim,border)
            if i<6:
                q = v(x-.062,.337+.082*sin(i),s*(w+.016))
                tatter(m,belly,line[3],q,s*Z,.061,BLOOD if pale else BLACK,VOID,.083)
        m.vane(belly,v(-.59,.78,s*.251),v(-.733,.472,s*.329),.08,s*Z,BLUE,BLUE,TEAM,.42)
        for i in range(4):
            p = v(.606-.023*i,.518+.022*(i%2),s*(.047+.039*i))
            r = .022 if i==0 else .013
            ball(m,head,p,(r*1.29,r*1.31,r*1.41),VOID,14,20,12)
            d=unit(v(1,.32,(.41+.19*i)*s))
            tangent=unit(np.cross(d,Y))
            up=np.cross(tangent,d)
            ring(m,head,p+d*r*.36,tangent,up,1.36*r,1.32*r,4.8,plate,14)
            ball(m,head,p+d*r,(r*.59,r*.55,r*.64),CYAN,LIGHT,15,10)
            ball(m,head,p+d*r*1.43+.19*r*up,(r*.22,r*.21,r*.26),'f7ffff',LIGHT)
            for j in range(6):
                a=tau*j/6
                root=p+(cos(a)*tangent+sin(a)*up)*r*1.54
                curl(m,head,root,root-.032*X+.031*Y+.014*s*Z,.011*d,2.1,plate,rim,FUR,7)
            q = p+.03*Y
            curl(m,head,q,q+v(-.042,.059,.014*s),.024*X,15,plate,border)
            curve(m,head,[p+v(.025,.002,-.018*s),p+v(.018,.021,.005*s),
                  p+v(.004,.023,.024*s),p+v(-.027,.007,.035*s)],
                  (2,7,9,3),border,14,Y,1.15,10,3)
            p = v(.591-.014*i,.458-.006*i,s*(.028+.017*i))
            curl(m,head,p,p+v(.059,-.097-.015*i,.027*s),v(.043,-.004),15,rim,BONE)
        root = v(.548,.421,s*.083)
        jaw = m.bone('Jaw',head,root,s)
        joint = root+v(.092,-.041,.051*s)
        curve(m,jaw,[root,root+v(.046,-.024,.016*s),joint,
                      joint+v(.041,-.044,.009*s)],(47,73,61,34),plate,14,Y,1.19,16,3)
        tip = root+v(.123,-.254,-.062*s)
        bend=v(.098,-.042,.041*s)
        tusk=[joint+(tip-joint)*t+4*t*(1-t)*bend for t in np.linspace(0,1,18)]
        curve(m,jaw,tusk,[42*(1-t)**.81+.7 for t in np.linspace(0,1,18)],
              tuple([plate]*4+[rim]*5+['6c4639']*5+[VOID]*4),14,Z,1.1,18,3)
        for j in range(6):
            t=.23+j*.096
            p=joint+(tip-joint)*t+4*t*(1-t)*bend
            curl(m,jaw,p,p+v(.016,-.038,-.052*s),v(.011,.005),12-j,rim,border,n=10)
            p=joint+v(.026,-.008*j,.044*s)
            curl(m,jaw,p,p+v(.026,-.071,.041*s),.024*X,4,plate,border,FUR,n=7)
        # Short segmented pedipalps on either side of the main chelicerae.
        line=[root+.036*s*Z,root+v(.039,.015,.103*s),
              root+v(.095,-.027,.149*s),root+v(.14,-.066,.142*s)]
        curve(m,jaw,line,(27,31,24,16),plate,14,X,n=16,smooth=3)
        for p in line[1:]:
            ball(m,jaw,p,(.023,.024,.021),rim,14)
        curl(m,jaw,line[-1],line[-1]+v(.017,-.101,-.038*s),.028*X,17,rim,VOID)
        for i,(x,y,z) in enumerate(((.687,.85,.379),(.276,.989,.565),
                                    (-.159,.911,.567),(-.584,.867,.428))):
            hip = v(.323-.117*i,.521,.144*s)
            knee = v(x,y,z*s)
            end = v(x*1.14+.025,.192,(z+.137)*s)
            toe = v(x*1.11,.005,(z+.103)*s)
            side = s if i%2 else -s
            leg = m.bone('Shoulder',thorax,hip,side,str(i))
            shank = m.bone('Wrist',leg,knee,side,str(i))
            hook = m.bone('Toe',shank,end,side,str(i))
            ball(m,leg,hip+.041*s*Z,(.087,.092,.102),rim,14)
            m.loft(leg,plate,[(hip+t*(knee-hip),r,q,tone) for t,r,q,tone in (
                   (0,.056,.054,VOID),(.15,.05,.058,IRON),(.21,.072,.077,rim),
                   (.27,.085,.081,plate),(.35,.076,.064,plate),(.64,.058,.066,plate),
                   (.83,.054,.053,plate),(.95,.051,.056,rim),(1,.042,.049,VOID))],
                   16,14,knee-hip,X,smooth=3)
            start = len(m.xyz)
            ball(m,shank,knee,(.073,.078,.075),rim,14,14)
            m.loft(shank,plate,[(knee+t*(end-knee)+s*dz*Z,r,q,col) for t,dz,r,q,col in (
                   (0,0,.052,.061,rim),(.09,0,.076,.083,plate),(.12,0,.084,.093,rim),
                   (.156,0,.073,.079,plate),(.34,0,.057,.062,plate),(.4,.006,.064,.061,plate),
                   (.46,.022,.091,.088,rim),(.5,.024,.083,.079,plate),
                   (.69,.024,.057,.054,plate),(.85,.024,.043,.039,rim),
                   (.98,0,.03,.032,IRON),(1,0,.029,.026,VOID))],
                   18,14,end-knee,X,smooth=3)
            for t in (.12,.46):
                collar(m,shank,knee+t*(end-knee)+(.021 if t>.2 else 0)*s*Z,
                       end-knee,.09,.024,rim,METAL,border)
                for j in range(3):
                    a = .45+1.12*j
                    d = v(cos(a),0,s*sin(a))
                    p = knee+t*(end-knee)+.061*d
                    curl(m,shank,p,p-.113*Y+.047*d,.026*d,18,plate,border,n=8)
            path = [knee+t*(end-knee)+s*z0*Z for t,z0 in ((0,.051),(.09,.089),
                    (.36,.061),(.48,.111),(.71,.079),(.96,.034))]
            curve(m,shank,path,(8,13,9,17,8,2),rim,METAL,X)
            taper(m,start,knee,end,((0,.96),(.15,.83),(.31,.73),(.49,.84),(.79,.65),(1,.83)))
            p = knee*.81+hip*.19
            if pale:
                tatter(m,leg,p,p+v(-.107,-.463,.031*s),s*Z,.055,BLOOD,VOID,.036,.048)
                curl(m,shank,knee,knee+v(-.067,.14,.077*s),v(.023,.017),43,plate,border)
            else:
                for j in range(11):
                    p = hip+(.25+.051*j)*(knee-hip)+s*.049*Z
                    m.spike(leg,ASH,p,p+v(-.027,-.05,.053*s),.003,14,5)
            line=[end+.025*Y,end,end-.033*Y+.018*s*Z,
                  .51*end+.49*toe+.059*s*Z,toe+.024*Y+.024*s*Z,toe]
            curve(m,hook,line,(19,29,33,23,9,.9),(IRON,rim,rim,plate,rim,VOID),14,X,1.19,16,4)
            for face in SIDES:
                ridges=[p+r*face*X for p,r in zip(line,(.018,.026,.031,.021,.007,0))]
                curve(m,hook,ridges,(2,4,5,3,1,.4),border,14,X,n=9)


def knight(m,rider,helm,neck,tail,head,throat,muzzle,seat,trim,coat,death):
    cape(m,rider,throat-.069*X,trim if death else BLACK,True)
    # Lobstered cuirass and articulated ridges just above the saddle.
    for j in range(5):
        p = seat+v(.015,.039+.043*j)
        rx = .141+.008*j
        rz = .156+.004*j
        m.loft(rider,IRON,[(p,rx,rz,trim),(p+.006*Y,rx+.005,rz+.005,IRON),
               (p+.014*Y,rx+.003,rz+.003,BLACK),(p+.041*Y,rx-.007,rz-.014,BLACK),
               (p+.068*Y,rx-.016,rz-.019,IRON)],20,METAL,smooth=2)
    collar(m,rider,throat-.026*Y,Y,.107,.078,IRON,METAL,trim,26)
    # A pinched brow hangs above a deep dark visor slit.
    m.loft(helm,BLACK,[(throat+v(dx,h),r,d,paint) for dx,h,r,d,paint in (
           (.019,-.007,.086,.084,trim),(.024,.012,.097,.092,IRON),
           (.032,.038,.105,.094,BLACK),(.031,.067,.111,.095,BLACK),
           (.031,.079,.114,.098,IRON),(.032,.086,.108,.096,VOID),
           (.027,.102,.105,.096,VOID),(.021,.11,.128,.116,IRON),
           (.015,.119,.133,.119,STEEL),(.017,.13,.128,.117,IRON),
           (.013,.137,.108,.099,BLACK),(.008,.165,.099,.098,BLACK),
           (.002,.189,.086,.081,IRON),(-.003,.207,.061,.063,BLACK),
           (-.008,.217,.024,.021,IRON))],28,METAL,smooth=2)
    curve(m,helm,[throat+v(x,y) for x,y in
          ((.114,-.013),(.148,.046),(.151,.123),(.113,.169),(.063,.214),(-.052,.222))],
          (4,13,16,11,8,2),IRON,METAL,Z,1.22,12,3)
    for i in range(20):
        phase = i*tau/20
        p = v(.387-.016*i,.995-.016*i,.037*sin(phase*3))
        q = p+v(-.236+.064*sin(i),.038-.012*i,.051*sin(phase))
        curve(m,neck,[p,p+.047*Y-.092*X,.35*p+.65*q+.077*Y,q],
              (17,24,18,1),coat if i%2 else VOID,FUR,Y,.69,9,3)
        p = v(-.389,.612,.048*sin(phase))
        q = p+v(-.287+.073*sin(i),-.426+.063*cos(i),.038*sin(phase))
        curve(m,tail,[p,p-.094*X+.025*Y,.56*p+.44*q-.059*X+.055*Y,
                       .28*p+.72*q+.034*X,q],
              (19,26,21,17,1),coat if i%2 else VOID,FUR,Z,1.23,9,3)
    for s in SIDES:
        eye = throat+v(.142,.088,.014*s)
        curve(m,helm,[eye,eye+v(-.009,.006,.041*s),eye+v(-.046,.014,.074*s)],
              (1,4,1),CYAN,LIGHT,Y,.93,9,3)
        curve(m,helm,[eye-.008*Y,eye+v(-.006,-.007,.039*s),
              eye+v(-.038,.002,.07*s),eye+v(-.09,-.01,.087*s)],
              (2,6,9,2),IRON,METAL,Y,n=10,smooth=3)
        for i in range(5):
            p = throat+v(.137-.0032*i*i,.043,s*(.021+.015*i))
            curve(m,helm,[p+.027*Y,p+.003*X,p-.027*Y],
                  (2,5,2),VOID,METAL,Z,n=7)
        p = throat+v(.016,.099,.106*s)
        m.tube(helm,trim,p,p+.013*s*Z,.023,.02,16,METAL)
        rivets(m,helm,p+.013*s*Z,X,Y,.017,.017,.004,IRON,8)
        if death:
            p = throat+v(-.014,.156,.086*s)
            line = [p,p+v(-.05,.021,.063*s),p+v(-.081,.059,.103*s),
                    p+v(-.092,.107,.116*s),p+v(-.071,.149,.124*s),
                    p+v(-.029,.191,.119*s)]
            curve(m,helm,line,(38,33,25,18,9,1),IRON,METAL,X,n=16,smooth=3)
            for i in range(1,4):
                collar(m,helm,line[i],line[i+1]-line[i-1],.039-.006*i,.009,BLACK)
        horse_leg(m,coat,s,False,death)
        horse_leg(m,coat,s,True,death)
        ear = v(.406,.972,.051*s)
        bit = muzzle+v(-.042,.027,.091*s)
        curve(m,head,[ear,ear+v(.005,.046,.017*s),ear+v(.021,.109,.029*s),
                      ear+v(.037,.147,.044*s)],(25,33,19,1),coat,FUR,X,.76,12,3)
        eye = v(.501,.91,.109*s)
        ball(m,head,eye,(.036,.025,.023),VOID,14,20,12)
        ball(m,head,eye+v(.007,.002,.013*s),(.018,.014,.017),CYAN,LIGHT,18,12)
        ball(m,head,eye+v(.013,.005,.028*s),(.006,.004,.004),'d9ffff',LIGHT)
        for upper in SIDES:
            path=[eye+v(.037*t,.018*upper*(1-t*t)-.011*t,.022*s*(1-.83*t*t))
                  for t in np.linspace(-1,1,14)]
            curve(m,head,path,[3+5*sin(i*.24) for i in range(14)],coat,FUR,Y,n=12)
        for j in range(8):
            p=eye+v(.011-.004*j,.018+.001*j,.019*s)
            curl(m,head,p,p+v(-.057-.008*j,.036+.004*j,.042*s),.021*Y,
                 6 if death else 3,'38898c' if death else coat,
                 CYAN if death else VOID,LIGHT if death else FUR,8)
        curve(m,head,[eye+v(.034,-.012,-.014*s),eye+v(.011,-.017,.014*s),
              eye+v(-.026,-.008,.021*s),eye+v(-.051,.014,.007*s)],
              (2,5,7,2),IRON,METAL,Y,n=11,smooth=3)
        curve(m,head,[eye+v(-.083,.017,-.014*s),eye+v(-.072,-.061,.012*s),
              eye+v(-.041,-.115,.008*s),muzzle+v(-.058,.01,.063*s)],
              (14,33,24,7),coat,FUR,Z,1.42,14,3)
        curve(m,head,[eye+v(.053,.002,-.021*s),eye+v(.016,.021,.016*s),
                     eye+v(-.039,.042,.016*s),eye+v(-.083,.037,-.004*s)],
              (6,17,21,3),IRON,METAL,Y,n=14,smooth=3)
        p = muzzle+v(.053,.011,.051*s)
        ball(m,head,p,(.017,.026,.014),VOID)
        ring(m,head,p,unit(X-s*Z),Y,.018,.023,4,'544143',7)
        mouth=[muzzle+v(x,y,z*s) for x,y,z in
               ((.061,-.074,.003),(.067,-.059,.028),(.057,-.034,.058),
                (.023,-.023,.077),(-.029,-.016,.082),(-.068,.022,.076))]
        curve(m,head,mouth,(7,9,10,9,5,2),VOID,CLOTH,Y,n=14,smooth=4)
        for j in SIDES:
            curve(m,head,[q+v(.008*j,.009*j,0) for q in mouth],(9,12,13,9,7,3),
                  '4b3938' if j>0 else coat,FUR,Y,n=14,smooth=4)
        for j in range(19):
            a=j*.34
            p=muzzle+v(.048+.011*sin(a),-.021+.021*cos(a),s*(.049+.013*cos(a)))
            curl(m,head,p,p+v(.021,-.026+.017*cos(a),.017*s),.009*X,1.2,coat,
                 '796157',FUR,n=6)
        curve(m,head,[ear,ear+v(-.013,-.089,.078*s),bit+.041*Y,bit],
              (11,16,11,9),BOOT,7,X,.47,10,3)
        ring(m,head,bit+.012*s*Z,X,Y,.034,.036,7,IRON)
        ball(m,head,bit,(.022,.023,.019),trim,METAL)
        # Hanging cheek and chest scales fan out over the breast collar.
        for i in range(6):
            p = v(.26+.026*i,.603+.053*i,s*(.17-.011*i))
            ribbon(m,neck,[p+.14*X,p+.078*X+.05*s*Z,p-.096*X+.051*s*Z,
                   p+v(-.211,.027,.011*s)],[.056,.077,.064,.006],s*Z,IRON,BLACK,
                   METAL,12,0,1,trim)
            if death:
                curl(m,neck,p-.112*X,p+v(-.204,.128,.046*s),v(.019,.007),23,IRON,STEEL,13)
        for i in range(13):
            x = -.421+.056*i
            p = v(x,.634-.053*cos(i*.61),.159*s)
            q = v(x-.137,.134+.087*sin(i*7)**2,.234*s)
            tatter(m,0,p,q,s*Z,.074,trim,BLACK,.055,.047)
            ribbon(m,0,[p,p+v(-.011,-.078,.119*s),q+.207*Y+.053*s*Z,
                   q+.138*Y+.014*s*Z],[.049,.104,.081,.013],s*Z,IRON,BLACK,METAL,13,0,1,trim)
        knee,boot = v(.049,.552,.241*s),v(-.051,.349,.241*s)
        m.loft(0,BLACK,[(seat+.087*s*Z,.089,.092),(.5*(seat+knee)+.036*s*Z,.104,.099),
               (knee+.013*Y,.071,.074)],18,METAL,knee-seat,Z,smooth=4)
        m.loft(0,IRON,[(knee,.071,.074),(.73*knee+.27*boot,.068,.071),
               (.53*knee+.47*boot,.059,.054),(boot,.044,.041)],16,METAL,boot-knee,Z,smooth=4)
        ball(m,0,knee,(.081,.086,.071),IRON,METAL)
        ball(m,0,boot+.047*X,(.113,.058,.054),VOID,7)
        for i in range(4):
            collar(m,0,boot+(.047+.021*i)*X,X,.058-.003*i,.032,IRON,METAL,trim)
        ring(m,0,boot+v(.052,.031,.044*s),X,Y,.072,.097,6,IRON)
        m.vane(0,seat+.148*s*Z,boot+v(-.086,-.073,.044*s),.054,s*Z,BLUE,BLUE,TEAM,.55)
        hinge = throat+v(-.009,-.063,s*.154)
        arm = m.bone('Arm',rider,hinge,s) if s>0 else rider
        elbow = hinge+v(-.032,-.167,.063*s)
        hand = elbow+v(.151,.029,.054*s)
        pauldron(m,arm,hinge,s,IRON,trim,.79,death)
        m.tube(arm,BLACK,hinge,elbow,.079,.052,18,METAL)
        m.tube(arm,IRON,elbow,hand,.067,.038,18,METAL)
        for j in range(4):
            collar(m,arm,elbow+(.21*j)*(hand-elbow),hand-elbow,.073-.006*j,.042,
                   BLACK,METAL,IRON)
        axis = unit(v(.537,-.844) if death else v(.38,.93))
        finger_grip(m,arm,hand,axis if s>0 else Y,s,IRON,1.08,METAL)
        if s<0:
            for j in SIDES:
                end = bit+.091*(j+1)*Z
                path = [hand+(end-hand)*t-.089*sin(t*3.14)*Y for t in np.linspace(0,1,15)]
                start = len(m.xyz)
                curve(m,arm,path,9,BOOT,7,Y,.52,8,1)
                for k in range(len(path)):
                    for idx in range(start+k*8,start+(k+1)*8):
                        t = k/(len(path)-1)
                        m.bones[idx] = (arm,head,0,0)
                        m.weights[idx] = (1-t,t,0,0)
        elif death:
            blade(m,m.bone('Sword',arm,hand),hand,v(.537,-.844),.758,'79737a',IRON)
        else:
            lance = m.bone('Joust',arm,hand)
            tip = hand+.946*axis
            m.tube(lance,VOID,hand-.413*axis,tip,.033,.018,18)
            m.loft(lance,IRON,[(tip-.019*axis,.025,.025),(tip+.031*axis,.044,.028),
                   (tip+.069*axis,.038,.023),(tip+.262*axis,.001,.001,STEEL)],
                   8,METAL,axis,Z)
            winding(m,lance,hand-.17*axis,hand+.073*axis,.031,.033,BOOT,10)
            collar(m,lance,hand+.097*axis,axis,.073,.085,IRON,METAL,BLACK)
            flag = m.bone('Pennon',lance,tip)
            tatter(m,flag,tip,tip-v(.342,.171),Z,.059,BLACK,IRON,.042)
    # Match the rider's helm to his seated height, taper the horse's muzzle.
    points = np.asarray(m.xyz)
    bones = np.asarray(m.bones)[:,0]
    points[bones==helm] = throat+(points[bones==helm]-throat)*v(.74,.82,.71)
    face = points[bones==head]
    face[:,2] *= np.interp(face[:,0],[.4,.51,.574,.65],[1,.93,.8,.93])
    points[bones==head] = face
    m.xyz = list(points)
