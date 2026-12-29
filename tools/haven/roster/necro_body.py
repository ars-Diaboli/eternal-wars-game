"""Anatomy, costume and smithing for the walking dead and neutral travellers."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, LIGHT, LINEN, METAL, SIDES, STEEL,
                  WOOD, X, Y, Z, blend, colour, unit, v)
from .necropolis import (ASH, BLACK, BLOOD, BONE, BRASS, CYAN, GUARD, IRON, LICH,
                         RISEN, RUST, SHADE, VAMPIRE, VOID, WRAP)
from .necro_faces import skull
from .necro_sculpt import (BONE_SURFACE, SKIN_SURFACE, ball, bony_joint, collar, curl,
                           curve, finger_grip, open_hand, ribbon, ring, rivets, tatter)


def throat(m,chest,c,flesh):
    """Flared trapezius, sternomastoid and the narrower inset under the jaw."""
    weight = 1.83 if m.name=='flesh-golem' else .81 if m.name=='zombie' else 1.
    base = v(0,.881)
    m.loft(chest,flesh,[(base+t*(c-base),weight*r,weight*w)
           for t,r,w in ((0,.097,.14),(.21,.081,.102),(.38,.063,.071),
           (.59,.05,.052),(.81,.048,.045),(.91,.042,.034))],22,
           SKIN_SURFACE,c-base,Z,smooth=3)
    for s in SIDES:
        path = [base+v(.072,.014,.026*s),base+.29*(c-base)+v(.047,.01,.043*s),
                c+v(-.012,-.068,.048*s),c+v(-.025,-.027,.049*s)]
        curve(m,chest,path,[weight*i for i in (3,11,8,2)],flesh,SKIN_SURFACE,X,n=10,smooth=3)


def tailor(m):
    """Bring in the belt and chest. Leave the hands, props and thigh sockets fixed."""
    name = m.name
    bulk = (.14 if name in LICH+GUARD else .19 if name in VAMPIRE else
            .26 if name=='zombie' else .06 if name=='flesh-golem' else
            .12 if name in SHADE else .15)
    points = np.asarray(m.xyz)
    attached = np.isin(np.asarray(m.bones)[:,0],[0,1])
    x,y,z = points.T
    bound = np.clip((.33-np.abs(z))/.119,0,1)*np.clip((.28-np.abs(x))/.09,0,1)
    waist = np.interp(y,[.29,.49,.59,.78,.9,.98],[0,.91,1,.69,.24,0])
    scale = 1-bulk*bound*waist*attached
    z *= scale
    x *= scale
    m.xyz = list(points)


def ribcage(m,chest,arch):
    # Seven visible vertebral bodies between the shoulders and occiput.
    for i in range(7):
        p = v(-.021+.0045*i,.906+.0195*i)
        p -= (.004*i)*Y
        ball(m,chest,p,(.026,.011,.021),ASH,BONE_SURFACE)
        m.loft(chest,BONE,[(p+v(x,y),r,r*.82,tone) for x,y,r,tone in (
               (0,-.008,.022,ASH),(.006,-.005,.023,BONE),(.004,.002,.019,BONE),
               (.004,.006,.022,BONE),(.002,.009,.019,ASH))],18,BONE_SURFACE,smooth=2)
        for s in SIDES:
            path = [p+.012*s*Z,p+v(-.009,.002,.022*s),p+v(-.015,.007,.029*s)]
            curve(m,chest,path,(7,9,4),BONE,BONE_SURFACE,X,n=12)
            curl(m,chest,p-.012*X,p+v(-.054+.002*i,-.012,.011*s),.007*Y,8,ASH,BONE,n=10)
    # The upper costal arches attach to the sternum. Shorter lower ribs float.
    for i in range(15):
        p = v(-.046-.039*sin(i*.24),.536+.027*i)
        collar(m,chest,p,Y,.034+.002*cos(i),.028,BONE,BONE_SURFACE,ASH,12)
        curl(m,chest,p-.015*X,p+v(-.073,.024),v(-.005,.014),13,ASH,BONE,n=8)
        for s in SIDES:
            m.spike(chest,ASH,p,p+v(-.024,.007,.051*s),.013,BONE_SURFACE,8)
    curve(m,chest,[v(.082,.674),v(.108,.734),v(.109,.794),v(.092,.84),v(.074,.884)],
          (7,14,15,19,23),BONE,BONE_SURFACE,Z,.54,12,3)
    if arch:
        ball(m,chest,v(0,.78),(.074,.112,.081),CYAN,LIGHT,18,11)
        for s in SIDES:
            curve(m,chest,[v(.042,.648),v(.071,.72,s*.083),v(.039,.842,s*.1),v(.003,.885)],
                  (1,9,7,1),CYAN,LIGHT,Y)
    for s in SIDES:
        curve(m,chest,[v(.081,.875),v(.059,.884,.057*s),v(.018,.878,.119*s),
                       v(-.004,.872,.165*s),v(.016,.86,.189*s)],
              (12,11,9,16,19),BONE,BONE_SURFACE,Y,1.26,12,3)
        curve(m,chest,[v(-.066,.74,.074*s),v(-.108,.788,.094*s),
              v(-.114,.848,.099*s),v(-.057,.875,.118*s),v(-.006,.863,.171*s)],
              (6,31,45,38,12),BONE,BONE_SURFACE,Z,.42,14,3)
        for i in range(10):
            t = i/9
            y = .622+.026*i
            w = .116+.047*sin(t*3.67)
            f = min(.1,.031+.164*t)
            line = [v(-.082,y+.028,.013*s),v(-.119,y+.029,w*.48*s),
                    v(-.116,y+.01,w*.82*s),v(-.064,y-.017,w*s),
                    v(.001,y-.031,w*.98*s),v(f*.64,y-.021,w*.75*s),
                    v(f,y+.002,w*.35*s),v(f+.006,y+.009,0)]
            k = 6 if i==0 else 7 if i<3 else 8
            curve(m,chest,line[:k],(10,9,9,9,8,7,7,6)[:k],
                  (ASH,BONE,BONE,BONE,BONE,BONE,LINEN,ASH)[:k],
                  BONE_SURFACE,Y,.69,9,2)
        path = [v(-.032,.513),v(-.052,.551,.056*s),v(-.066,.563,.116*s),
                v(-.034,.506,.122*s),v(.013,.473,.097*s),v(.067,.465,.064*s),
                v(.075,.478,.005*s)]
        curve(m,0,path,(16,38,29,25,19,12,10),BONE,BONE_SURFACE,Y,.86,13,3)
        bony_joint(m,0,v(.02,.492,.086*s),v(-.018,.531,.089*s),15)


def winding(m,bone,a,b,r0,r1,cloth,count=6):
    """Continuous strip crossing the previous turn with a visible rolled edge."""
    d = unit(b-a)
    u = unit(np.cross(d,Z if abs(d[2])<.9 else X))
    w = np.cross(d,u)
    path = []
    for t in np.linspace(0,1,16*count):
        angle = tau*count*t
        p = a+(b-a)*t+.004*sin(angle*2.1)*d
        path.append(p+((1-t)*r0+t*r1)*(u*cos(angle)+w*sin(angle)))
    width = np.linalg.norm(b-a)/count*.63
    curve(m,bone,path,1000*width,cloth,CLOTH,d,.32,8,1)
    curve(m,bone,[p+width*.77*d for p in path],2,LINEN if cloth==WRAP else ASH,
          CLOTH,d,n=5,smooth=1)


def stride(m,s,thigh,shin,foot,hip,knee,ankle,flesh,cloth,size):
    name = m.name
    bony = name in GUARD+LICH
    heavy = name=='flesh-golem'
    naked = name in RISEN+('mummy','halfling')
    hide = '372829' if name in VAMPIRE else BOOT
    field = BONE_SURFACE if bony else SKIN_SURFACE if naked else 7
    if bony:
        bony_joint(m,thigh,hip,knee,22)
        bony_joint(m,shin,knee,ankle,17)
        bony_joint(m,shin,knee-.008*X+.035*s*Z,ankle+.025*s*Z,8)
        ball(m,shin,knee+.022*X,(.018,.031,.023),LINEN,BONE_SURFACE)
    else:
        d = knee-hip
        m.loft(thigh,flesh if heavy else BOOT if name=='halfling' else cloth,[(hip+t*d+X*o,r*size,q*size)
               for t,o,r,q in ((-.12,-.019,.051,.056),(.03,-.008,.08,.092),
               (.24,.006,.088,.098),(.5,.008,.078,.092),(.77,.003,.065,.076),
               (.93,0,.057,.058),(1.06,0,.048,.045))],18,
               SKIN_SURFACE if heavy else CLOTH,d,Z,smooth=3)
        m.loft(shin,flesh if naked else hide,[(ankle+(knee-ankle)*t+X*o,r*size,q*size)
               for t,o,r,q in ((-.07,0,.043,.046),(.06,0,.04,.038),
               (.25,-.002,.037,.036),(.47,-.009,.053,.058),
               (.69,-.011,.063,.071),(.81,-.006,.059,.069),
               (.94,0,.051,.057),(1.04,0,.049,.048))],18,field,knee-ankle,Z,smooth=3)
        ball(m,shin,knee+.023*X,np.array([.04,.056,.046])*size,
             flesh if heavy else cloth,SKIN_SURFACE if heavy else CLOTH)
        if name in RISEN:
            for j in range(4):
                path = [ankle+(knee-ankle)*t+s*Z*size*(.035+.023*sin(3*t))
                       +X*(j-1.6)*.017 for t in (0,.24,.63,.83,.94)]
                curve(m,shin,path,(3,6,9,13,4),flesh,SKIN_SURFACE,Z,1.27)
        if heavy:
            for i in range(3):
                path = [hip+d*t+v(.088*size,.0,(i-1)*.056) for t in (.05,.22,.46,.74,.87)]
                curve(m,thigh,path,(12,32,28,21,5),flesh,SKIN_SURFACE,X,1.35)
        elif name not in VAMPIRE:
            for i in range(5 if name=='zombie' else 3):
                a = tau*i/5
                direction = v(cos(a),0,sin(a))
                p = hip+.59*d+.069*size*direction
                tatter(m,thigh,p,knee+.097*direction-.082*Y,direction,.046,cloth,BOOT)
        if name=='halfling':
            for j in range(4):
                t=.55+.117*j
                collar(m,thigh,hip+t*d,d,(.082-.006*j)*size,.037,
                       BOOT,7,BELT,20)
        if name in ('peasant','bandit','mummy'):
            winding(m,shin,ankle+.016*Y,knee-.023*Y,.048,.063,
                    WRAP if name=='mummy' else '685340')
        elif not naked:
            collar(m,shin,knee-.026*Y,knee-ankle,.073,.065,hide,7,IRON)
            for i in range(6):
                p = ankle+(knee-ankle)*(.15+.11*i)
                u = .048+.019*sin(i*.5)
                ring(m,shin,p,X+.13*(-1)**i*Y,Z,u*1.1,u,4,'51373a',7,18)
    if name=='skeleton-warrior':
        m.loft(shin,RUST,[(ankle+.016*Y,.043,.034),(ankle+.061*Y,.056,.045),
               (.5*knee+.5*ankle,.071,.047),(knee-.04*Y,.079,.061),
               (knee,.071,.064)],18,METAL,knee-ankle,X,smooth=3)
        ball(m,shin,knee+.026*X,(.061,.071,.063),IRON,METAL,18,9)
        for t in (.18,.83):
            collar(m,shin,ankle+t*(knee-ankle),knee-ankle,.058+.019*t,.021,IRON,METAL,BRASS)
    if bony or naked:
        heel = ankle+v(.01,-.039)
        ball(m,foot,heel,np.array([.051,.041,.041])*[size,.87,size],flesh,field)
        if naked:
            m.loft(foot,flesh,[(ankle+v(.043,-.071),.097*size,.051*size),
                   (ankle+v(.043,-.058),.101*size,.062*size),
                   (ankle+v(.034,-.04),.086*size,.053*size),
                   (ankle+v(.011,-.022),.059*size,.047*size),
                   (ankle,.037*size,.039*size)],18,field,smooth=3)
        for i in range(5):
            p = heel+v(.078*size,-.009,s*(.023*i-.048)*size)
            q = p+v((.06-.007*i)*size,-.012,0)
            r = (.014-.001*i)*size
            curve(m,foot,[heel,p-.031*X+.012*Y,p,q-.018*X+.006*Y,q],
                  (10,9,12,10,7),flesh,field,Z,n=10)
            ball(m,foot,q,(r,r*.61,r*.78),flesh,field,9,5)
            if naked:
                ball(m,foot,q+.008*Y,(r*.69,.004,r*.61),ASH,14,8,5)
    else:
        m.loft(foot,hide,[(ankle+v(x,y),rx*size,rz*size,tone) for x,y,rx,rz,tone in (
               (.055,-.074,.12,.061,VOID),(.055,-.063,.124,.063,BOOT),
               (.055,-.054,.119,.06,VOID),(.056,-.045,.117,.058,hide),
               (.048,-.034,.105,.054,hide),(.016,-.016,.064,.043,hide),
               (0,.011,.043,.041,hide))],22,7,smooth=3)
        for i in range(4):
            path = [ankle+v(.027+.018*i,-.041+.029*sin(a)-.003*i,.054*cos(a))
                    for a in np.linspace(0,tau*.5,11)]
            curve(m,foot,path,3.,BELT,7,X,n=6,smooth=1)


def pauldron(m,arm,shoulder,s,metal,trim,size=1.,spikes=False):
    # Flatten the crown and lift the inside edge over the collarbone.
    # Each overlapping shell has a pointed lateral flange and a rolled rim.
    old = m.name in ('skeleton-warrior','lich','arch-lich')
    dark = IRON if old else BLACK
    for i in range(3):
        base = shoulder+v(-.017,-.101+.048*i,s*(.033-.014*i))*size
        n=40
        start=len(m.xyz)
        for k,(h,w,d,tint) in enumerate((
              (0,.123,.114,dark),(.004,.139,.129,trim),
              (.008,.14,.132,trim),(.013,.136,.128,dark),
              (.016,.137,.127,metal),(.036,.122,.111,metal),
              (.052,.096,.084,metal),(.064,.058,.056,dark),
              (.071,.022,.021,dark))):
            for j in range(n):
                a=tau*j/n
                flare=max(0,-s*sin(a))**4
                raised=max(0,1-k/8)
                y=h+raised*(.026-.052*flare-.014*cos(6*a)*flare)
                z=-d*sin(a)+s*.044*flare*raised**2
                p=base+size*v(w*cos(a),y,z)
                m.point(arm,p,tint,METAL)
            if k:
                m.join(start+n*(k-1),n)
        last=len(m.xyz)-n
        for j in range(1,n-1):
            m.tris.extend([(start,start+j+1,start+j),(last,last+j,last+j+1)])
        for j in range(1,20,3):
            idx=(-s*j)%n
            p=m.xyz[start+4*n+idx]
            ball(m,arm,p,(.005,.005,.005),trim,METAL,8,4)
        for j in (5,10,15):
            idx=(-s*j)%n
            path=[m.xyz[start+n*k+idx] for k in range(2,8)]
            curve(m,arm,path,(1,3,4,4,3,1),trim if i==2 else dark,
                  METAL,Z,n=7,smooth=2)
    if spikes:
        for i in range(4):
            p = shoulder+v(.081-.056*i,.033,.049*s)
            curl(m,arm,p,p+v(-.051,.109+.018*i,.077*s),v(.016,.023),27,metal,trim,13)


def armature(m,s,arm,fore,shoulder,elbow,hand,flesh,heavy,r):
    """Deltoid fans and extensor tendons tied to the original arm segments."""
    for joint,a,b in ((arm,shoulder,elbow),(fore,elbow,hand)):
        upper = a is shoulder
        axis = unit(b-a)
        front = unit(np.cross(Z,axis))
        side = unit(np.cross(axis,front))*s
        for i in range(7):
            angle = .14+i*.466
            line = []
            for t,reach in ((.01,.71),(.19,.98),(.32,1.),(.54,.89),(.76,.71),(.96,.5)):
                theta = angle+(.37 if upper else -.56)*t
                normal = np.cos(theta)*front+np.sin(theta)*side
                line.append(a+t*(b-a)+reach*r*normal)
            profile = (11,28,30,19,11,4) if upper else (11,19,17,11,6,3)
            curve(m,joint,line,[w*r/.1 for w in profile],flesh,SKIN_SURFACE,axis,1.28,12,3)
        if heavy:
            # Suture the graft circumferentially with interrupted knots.
            path=[]
            for i,angle in enumerate(np.linspace(-.37,3.55,36)):
                normal = np.cos(angle)*front+np.sin(angle)*side
                p = a+(.27+.04*sin(angle*4))*(b-a)+1.2*r*normal
                path.append(p)
                if i%2:
                    curve(m,joint,[p-.016*axis-.013*normal,p-.012*axis+.007*normal,
                          p+.009*normal,p+.014*axis+.005*normal,p+.019*axis-.014*normal],
                          (2,3,2,3,2),'39231f',7,axis,n=7)
            curve(m,joint,path,6,'632e24',SKIN_SURFACE,axis,n=8)


def reach(m,s,arm,fore,shoulder,elbow,hand,flesh,cloth,gripped):
    name = m.name
    guard = name in GUARD
    heavy = name=='flesh-golem'
    ghost = name in SHADE
    wide = name in SHADE+LICH
    if guard or name in LICH:
        bony_joint(m,arm,shoulder,elbow,18)
        for i in SIDES:
            bony_joint(m,fore,elbow+.017*Z*i,hand+.014*Z*i,12)
        if name in LICH:
            pauldron(m,arm,shoulder,s,cloth,BRASS if name=='arch-lich' else IRON,
                     .83,name=='arch-lich')
        elif name=='skeleton-warrior':
            pauldron(m,arm,shoulder,s,RUST,BRASS,.91)
            for t in (.24,.44,.69):
                collar(m,fore,elbow+t*(hand-elbow),hand-elbow,.046,.069,IRON,METAL,RUST)
            curl(m,fore,elbow,elbow+v(-.083,.095,.073*s),v(.022,.003),25,IRON,STEEL)
        else:
            for j in range(4):
                a = .71+j*.71
                d = v(cos(a),0,s*sin(a))
                p = shoulder+.039*d+.036*Y
                tatter(m,arm,p,p+v(-.083,-.14-.051*j,.073*s),d,.032,'6b594b',BOOT)
    else:
        r = .104 if heavy else .043 if name=='zombie' else .056 if name in (
            'halfling','mummy','bandit') else .061
        skin = SKIN_SURFACE if heavy else CLOTH
        cloth0 = flesh if heavy else cloth
        ball(m,arm,shoulder,(r*1.12,r*1.24,r*1.21),cloth0,skin,18,10)
        m.loft(arm,cloth0,[(shoulder+(elbow-shoulder)*t,r*rx,r*ry)
               for t,rx,ry in ((0,1,1),(.26,1.07,1.14),(.48,1.,1.16),
                               (.8,.83,.93),(.93,.8,.86),(1.04,.69,.72))],
               18,skin,elbow-shoulder,Z,smooth=3)
        field = SKIN_SURFACE if name in RISEN+('halfling','mummy') else CLOTH
        exposed = field==SKIN_SURFACE
        sleeve = flesh if exposed else cloth
        ball(m,fore,elbow,(r*.83,r*.9,r*.89),sleeve,field)
        m.loft(fore,sleeve,[(elbow+(hand-elbow)*t,r*rx,r*ry)
               for t,rx,ry in ((0,.91,.93),(.19,1.19,1.12),(.39,1.02,1.1),
               (.68,.72,.81),(.91,.58,.64),(1,.54,.56))],
               18,field,hand-elbow,Z,smooth=3)
        if wide:
            for j in range(12):
                a = tau*j/12
                direction = v(.31*cos(a),cos(a),sin(a))
                p = elbow+.058*direction
                drape = .22
                q = hand+.095*direction+v(-.018,-drape*(1-cos(a)),.021*s)
                tatter(m,fore,p,q,direction,.052,cloth,VOID,twist=.041)
        elif name in ('mummy','bandit'):
            winding(m,fore,elbow,hand,.061,.038,WRAP if name=='mummy' else BELT,5)
            if name=='mummy':
                winding(m,arm,shoulder,elbow,.074,.054,WRAP,7)
        elif exposed:
            armature(m,s,arm,fore,shoulder,elbow,hand,flesh,heavy,r)
            for i in range(4):
                line = [elbow+(hand-elbow)*t+v((i-1.5)*.021,0,z*s*r) for t,z in
                       ((.06,.75),(.29,1.07),(.5,.87),(.72,.67),(.96,.43))]
                curve(m,fore,line,(5,12,7,5,3),flesh,SKIN_SURFACE,Z,1.37)
        else:
            collar(m,fore,hand+.187*(elbow-hand),hand-elbow,.061,.041,IRON,7,BRASS)
            for i in range(9):
                a = tau*i/9
                p = hand+.043*v(cos(a),0,sin(a))
                tatter(m,fore,p+.074*Y,p-.019*Y,v(cos(a),0,sin(a)),.021,LINEN,ASH,fray=.009)
        if name=='mummy':
            pauldron(m,arm,shoulder,s,cloth,BRASS,.68)
    if gripped:
        axis = (Y if name=='skeleton-warrior' and s<0 else
                v(.123,.62) if name in LICH else v(.91,-.44) if name in GUARD+('bandit',)
                else Y)
        finger_grip(m,fore,hand,axis,s,flesh,1.37 if heavy else .93,14 if guard or wide else 10)
    else:
        open_hand(m,fore,hand,s,flesh,.138 if ghost else .086,VOID if ghost else ASH,
                  ghost or name in LICH+GUARD)


def double_grip(m,s,chest,bent,grip,hinge,elbow,hand,axis,cloth,flesh,lord):
    ball(m,chest,hinge,(.085,.087,.089),cloth)
    ball(m,bent,elbow,(.061,.059,.065),cloth)
    for a,b,start,end in ((hinge,elbow,chest,bent),(elbow,hand,bent,grip)):
        sections = [(a+t*(b-a),rx,rz,cloth,start if t<.58 else end)
                    for t,rx,rz in ((0,.068,.071),(.18,.077,.081),(.38,.069,.074),
                    (.49,.072,.076),(.54,.064,.069),(.68,.061,.059),
                    (.81,.056,.052),(.89,.049,.047),(1,.036,.038))]
        m.loft(start,cloth,sections,18,CLOTH,b-a,Z)
    winding(m,bent,elbow+.14*(hand-elbow),hand,.072,.044,
            '651325' if lord else 'ac8b65',6)
    if lord:
        pauldron(m,chest,hinge,s,BLOOD,IRON,.94)
        collar(m,grip,hand+.09*(elbow-hand),hand-elbow,.063,.039,BLOOD,7,BRASS)
    finger_grip(m,grip,hand,axis,s,flesh)


def sword(m,joint,hand,axis,length,steel,trim):
    """Hollow-ground longitudinal bevels, wired grip and swept quillons."""
    edge = axis[1]*X-axis[0]*Y
    wide = length>.6
    guard = hand+(.15 if wide else .085)*axis
    end = hand-(.19 if wide else .11)*axis
    w = .045 if wide else .024 if m.name=='bandit' else .029
    m.tube(joint,BOOT,end,guard,.022,n=14)
    winding(m,joint,end,guard,.023,.023,'62312c',13 if wide else 9)
    ball(m,joint,end,(w*.62,w*.84,w*.63),trim,METAL)
    collar(m,joint,end+.025*axis,axis,.033,.033,trim,METAL,IRON)
    base = len(m.xyz)
    section = ((1,0,'ebe3d2'),(.86,.43,STEEL),(.78,.56,'d0c6b7'),
               (.74,.6,steel),(.34,1.,steel),(.29,.98,STEEL),(.23,.66,IRON),
               (0,.53,DARK),(-.23,.66,IRON),(-.29,.98,STEEL),(-.34,1.,steel),
               (-.74,.6,steel),(-.78,.56,'d0c6b7'),(-.86,.43,STEEL))
    n = len(section)*2
    for k,(t,width) in enumerate(((0,1.03),(.056,1.11),(.071,1.09),
            (.087,1.03),(.127,.99),(.236,.94),(.34,.91),(.58,.85),(.71,.81),
            (.76,.78),(.82,.72),(.91,.49),(.96,.27),(.981,.16),(1,.022))):
        for s in SIDES:
            for x,z,col in section:
                z *= 1+max(0.,1-abs(x)*3.3)*min(1.,max(0.,(t-.71)*11))
                p = guard+axis*t*length+s*w*width*(edge*x-.28*z*Z)
                m.point(joint,p,col,METAL)
        if k:
            m.join(base+n*(k-1),n)
    last = len(m.xyz)-n
    for k in range(1,n-1):
        m.tris.extend([(base,base+k+1,base+k),(last,last+k,last+k+1)])
    collar(m,joint,guard-.032*axis,axis,.026,.015,trim,METAL,IRON)
    if not wide:
        # Straight crosspieces match the short infantry swords.
        for s in SIDES:
            tip=guard+s*edge*w*3.1
            collar(m,joint,tip,s*edge,.021,.022,trim,METAL,IRON)
            curve(m,joint,[guard,guard+s*edge*w,tip],(21,17,14),
                  trim,METAL,Z,n=16,smooth=4)
        return
    for s in SIDES:
        curve(m,joint,[guard,guard+edge*w*s,guard+edge*w*s*2.7+.021*axis,
                       guard+edge*w*s*3.1+.069*axis,guard+edge*w*s*3.4+.096*axis],
              (28,24,17,11,1),trim,METAL,Z,n=14,smooth=3)
        p = guard+s*.026*Z
        ball(m,joint,p,(.031,.034,.014),IRON,METAL)
        ring(m,joint,p+s*.01*Z,X,Y,.023,.024,4,trim)
        ball(m,joint,p+s*.013*Z,(.017,.021,.011),BLOOD if wide else BRASS,METAL)
        for j in SIDES:
            path=[guard+s*.01*Z+edge*j*x*w+axis*y for x,y in (
                   (.33,.016),(.36,.052),(.57,.074),(.45,.094),(.29,.12))]
            curve(m,joint,path,(1,2.7,2.3,1.6,.6),BRASS,METAL,Z,n=8,smooth=5)
        for i in range(5):
            a = guard+axis*(.048+.036*i)+s*w*.216*Z
            m.vane(joint,a,a+axis*.028,.008,s*Z,BRASS,IRON,METAL,.46)


def axe(m,joint,hand,top):
    shaft = unit(top-hand)
    m.tube(joint,WOOD,hand-v(.126,-.056),top+.038*X,.022,.019,18)
    winding(m,joint,hand-.102*shaft,hand+.063*shaft,.023,.021,BOOT,10)
    collar(m,joint,top-.074*shaft,shaft,.028,.049,RUST,METAL,ASH)
    collar(m,joint,top-.036*shaft,shaft,.032,.043,IRON,METAL,RUST)
    collar(m,joint,hand-.113*shaft,shaft,.024,.021,IRON,METAL,RUST)
    # Flared beard and the crescent cutting edge.
    n = 27
    start = len(m.xyz)
    for k,(shift,depth,tone) in enumerate(((-.041,.03,IRON),(.026,.037,RUST),(.084,.026,RUST),
                                         (.132,.018,RUST),(.147,.012,IRON),(.178,.002,STEEL))):
        for i in range(n):
            t = i/(n-1)*2-1
            r = k/5
            m.point(joint,top+v(shift-.048*t*t*r,
                    t*(.04+.086*r)-.019*r*t*t,-depth*(1-.12*t*t)),tone,METAL)
        for i in range(n):
            t = 1-i/(n-1)*2
            r = k/5
            m.point(joint,top+v(shift-.048*t*t*r,
                    t*(.04+.086*r)-.019*r*t*t,depth*(1-.12*t*t)),tone,METAL)
        if k:
            m.join(start+2*n*(k-1),2*n)
    for s in SIDES:
        ball(m,joint,top+s*.035*Z,(.021,.021,.009),IRON,METAL)
        path = [top+v(x,y,s*z) for x,y,z in
                ((.009,-.03,.035),(.064,-.054,.031),(.096,-.09,.024),
                 (.123,-.058,.019),(.134,-.002,.018),(.112,.064,.019))]
        curve(m,joint,path,(1,3,2,2,3,1),IRON,METAL,Z,n=9,smooth=4)
        for i in range(6):
            p=top+v(.043+.012*i,.015*sin(5*i),(.034-.002*i)*s)
            m.spike(joint,ASH,p,p+v(-.004,.012*sin(i*3),s*.001),.003,13,6)
    for k in range(n-1):
        a,b = start+k,start+2*n-1-k
        m.tris.extend([(a,b,a+1),(b,b-1,a+1)])
        a,b = a+10*n,b+10*n
        m.tris.extend([(a,a+1,b),(b,a+1,b-1)])


def kite(m,arm,p):
    """Curved coffin shield with an articulated bone-hand device in relief."""
    handle = p-v(.091,.013)
    m.tube(arm,BOOT,handle-.085*Y,handle+.085*Y,.021,n=16,finish=7)
    for s in SIDES:
        seat = handle+.075*s*Y
        curve(m,arm,[seat,seat+.013*X,seat+.07*X+.008*s*Y,seat+.103*X],
              (23,17,14,24),IRON,METAL,Y,n=14,smooth=3)
    heights = (-.357,-.236,-.127,.074,.21,.243,.281,.314)
    widths = (.007,.086,.128,.159,.171,.164,.081,.006)
    n = 17
    start = len(m.xyz)
    for k,(height,w) in enumerate(zip(heights,widths)):
        for s in SIDES:
            for i in range(n):
                u = s*(i/8-1)
                x = -.019*s+.027*(1-u*u)
                tone = RUST if i in (0,16) else IRON if i in (1,15) else '592b29' if s<0 else BOOT
                m.point(arm,p+v(x,height,u*w),tone,7)
        if k:
            m.join(start+2*n*(k-1),2*n)
    for s in SIDES:
        line = [p+v(.021,h,s*w) for h,w in zip(heights,widths)]
        # Hammered, inset brass scrolls frame the skeletal device.
        for f in (.86,.91):
            rail = [p+v(.02+.027*(1-f*f),h*.95,f*s*w)
                    for h,w in zip(heights,widths)]
            curve(m,arm,rail,3.8,BRASS if f==.86 else IRON,METAL,X,n=8,smooth=3)
        for h,w in ((.215,.06),(-.119,.053)):
            scroll = []
            for t in np.linspace(0,1,29):
                r=.046*(1-.82*t)
                z=w+r*cos(tau*t)
                dist = .17 if h>0 else .128
                scroll.append(p+v(.047-.027*(z/dist)**2,h+r*sin(tau*t),z*s))
            curve(m,arm,scroll,3.3,BRASS,METAL,X,n=8,smooth=1)
        curve(m,arm,line,12,RUST,METAL,X,n=12)
        for a,b in zip(line,line[1:]):
            for t in (0,.5):
                ball(m,arm,a+t*(b-a)+.012*X,(.006,.007,.007),BRASS,METAL,8,5)
    bony_joint(m,arm,p+v(.046,-.205),p+v(.05,-.027),13)
    for i in range(-2,3):
        q = p+v(.054,-.032)
        d = v(-.014,.204-.021*abs(i),.046*i)
        for a,b in ((0,.45),(.45,.72),(.72,.88),(.88,1)):
            bony_joint(m,arm,q+a*d,q+b*d,6)


def reliquary(m,joint,p,hand,arch):
    axis = unit(p-hand)
    top = p+.072*Y
    trim = BRASS if arch else IRON
    curve(m,joint,[hand-v(.139,.699),hand-.58*axis,hand-.13*axis,hand,hand+.28*axis,
                   p-.21*axis,p-.11*axis,p],
          (13,24,19,21,24,31,21,33),BLACK if arch else BOOT,7,n=16,smooth=3)
    winding(m,joint,hand-.126*axis,hand+.161*axis,.023,.024,BOOT,12)
    for i in range(4):
        collar(m,joint,p-axis*(.026+.066*i),axis,.041-.002*i,.032,trim,METAL,ASH)
    for j in range(6):
        d = v(cos(j*tau/6),0,sin(j*tau/6))
        path = [p-h*axis+d*w for h,w in
                ((.24,.025),(.188,.038),(.126,.038),(.07,.042),(0,.035))]
        curve(m,joint,path,(3,6,4,7,3),trim,METAL,Y,n=9,smooth=3)
        curl(m,joint,path[1],path[1]+d*.036+.04*Y,-.018*d,9,IRON,trim,METAL)
    if arch:
        ball(m,joint,top,(.068,.102,.069),CYAN,LIGHT,22,12)
        for j in range(9):
            a = tau*j/9
            d = v(cos(a),0,sin(a))
            u = np.cross(Y,d)
            line = [p+.015*d,p+.057*d+.008*Y,p+.089*d+.055*Y,
                    p+.104*d+.124*Y+.029*u,p+.065*d+.182*Y+.067*u,p+.021*d+.216*Y+.033*u]
            curve(m,joint,line,(12,19,13,9,7,1),trim,METAL,Y,n=11,smooth=3)
    else:
        skull(m,joint,joint,top,BONE,False)
        for s in SIDES:
            q = top+s*.068*Z
            curve(m,joint,[q,q+.038*s*Z+.036*Y,q+.061*s*Z+.088*Y,
                  q+.044*s*Z+.15*Y-.039*X,q+.021*s*Z+.201*Y-.071*X],
                  (29,24,18,11,1),ASH,BONE_SURFACE,X,n=13,smooth=3)


def cloak(m,joint,tail,root,cloth,rider):
    """Gather at the shoulders, then fall beside the legs or over the cantle."""
    lich = m.name in LICH
    ornate = m.name in ('arch-lich','vampire-lord')
    depth = .556 if rider else .802 if ornate else .753
    lining = BLOOD if m.name in VAMPIRE else '574448'
    if m.name=='death-knight':
        cloth, lining = '851828', '581426'
    elif lich:
        lining = '792433' if ornate else '586478'
    n, rows = (97,43) if m.detail else (25,9)
    start = len(m.xyz)
    for k in range(rows):
        t = k/(rows-1)
        weight = blend(joint,tail,min(1.,t*(1.9 if lich else 2.9)))
        for i in range(n):
            u = 2*i/(n-1)-1
            fold = cos(tau*4.3*u+1.6*t+.36*sin(u*6+t*3))
            drift = (.013+.011*t)*fold
            x = -.079+.142*u*u+drift
            y = -depth*t+.024*u*u*t
            z = (.189+.029*t+.009*sin(4*t)+drift*.51)*u
            if rider:
                x -= .393*t+.043*sin(3*t)
                y += .096*(1-u*u)*sin(t*3.14)
                z += .047*sin(2.42*t)*u
            else:
                x -= (.089 if lich else .112)*t+.019*sin(3*t)
            if not ornate:
                y += (.048 if rider else .036)*sin(u*43)**2*t**9
            edge = min(i,n-1-i)
            tone = lining if edge<3 else cloth
            m.point(weight,root+v(x,y,z),colour(tone)*(.82-.28*fold),CLOTH)
            if k and i:
                a = start+(k-1)*n+i-1
                m.tris.extend([(a,a+n,a+1),(a+1,a+n,a+n+1)])
    if ornate:
        # Keep the gold edging separate so a simplified fold cannot spread
        # a single gold vertex across a whole panel on the adventure map.
        for col in (0,n-1):
            for k in range(rows):
                p = m.xyz[start+k*n+col]
                weight = blend(joint,tail,min(1.,k/(rows-1)*(1.9 if lich else 2.9)))
                for j in range(6):
                    a = j*tau/6
                    m.point(weight,p+.004*v(cos(a),0,sin(a)),BRASS,METAL)
                if k:
                    m.join(len(m.xyz)-12,6)
        curve(m,tail,m.xyz[start+(rows-1)*n:start+rows*n],4,BRASS,METAL,Y,n=6,smooth=1)


def vestment(m,chest,hem,cloth,trim):
    ghost = m.name in SHADE
    arch = m.name=='arch-lich'
    if ghost:
        m.loft(chest,VOID,[(v(0,.52),.114,.12),(v(.03,.867),.158,.231),
               (v(.058,.971),.133,.143)],20,folds=.12,smooth=3)
    else:
        ball(m,chest,v(-.075,.733),(.076,.263,.166),cloth)
        cloak(m,chest,hem,v(-.084,.913),cloth,False)
    n = 88
    start = len(m.xyz)
    for k in range(26):
        t = k/25
        for i in range(n):
            a = tau*i/n+.19*t+.032*sin(t*4+i*.44)
            fold = cos(13*a+.72*t)*.5+.5
            if ghost:
                r = (.122+t*.128)*(1-.18*fold)
                sweep = -.068*t-.419*t*t
                y = .604-.571*t+.17*sin(i*.94)**2*t**8
            else:
                r = (.122+t*.066)*(1-.16*fold)
                sweep = -.023*t
                y = .604-.489*t+.072*sin(i*.94)**2*t**8
            tone = colour(cloth)*(1-.81*fold)
            m.point(blend(0,hem,min(1.,t*5)),v(sweep+r*cos(a),y,r*sin(a)),tone,CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    for i in range(20):
        a = tau*i/20
        d = v(cos(a),0,sin(a))
        p = v(0,.577+.11*sin(i*4))+.141*d
        if ghost:
            q = v(-.58-.18*sin(4*a)**2,.043+.142*sin(i*3)**2)+.252*d
        else:
            q = v(-.023,.098+.092*sin(i*3)**2)+.189*d
        tatter(m,hem,p,q,d,.058,cloth,'484149' if ghost else BLACK,.066,.059)
    for s in SIDES:
        if ghost:
            for j in range(11):
                d = v(cos(.51+j*.23),0,s*sin(.51+j*.23))
                root = v(-.021,.76+.084*cos(4*j))+.167*d
                mid = root+.118*d-.123*Y
                end = v(-.654-.104*sin(j),.084+.059*cos(j*6.83))+.226*d
                ribbon(m,hem,[root,mid,end+.243*Y+.135*d,end],
                       [.043,.102,.056,.009],d,cloth,VOID,steps=25,fray=.045,folds=3)
            for i in range(6):
                a = .71+i*.51
                d = v(cos(a),0,s*sin(a))
                p = v(0,.927+.051*cos(a))+.155*d
                q = v(-.269,.208+.082*sin(i))+.283*d
                ribbon(m,chest,[p,p+.177*d-.191*Y,q+.39*Y+.07*d,q],
                       [.077,.132,.095,.044],d,cloth,BLACK,steps=23,fray=.094)
        p = v(.096,.887,.139*s)
        ball(m,chest,p,(.023,.04,.038),trim,METAL)
        ring(m,chest,p+.017*X,Y,Z,.031,.031,4,BRASS if arch else IRON)
        if not ghost:
            for i in range(5):
                q = v(.127,.559,(.022+.033*i)*s)
                curve(m,hem,[q,q+.026*X-.056*Y,q+.045*X-Y*(.11+.056*sin(i*4))],3,BOOT)
                bony_joint(m,hem,q+.045*X-Y*(.11+.056*sin(i*4)),
                           q+.068*X-Y*(.194+.056*sin(i*4)),7)
    if ghost:
        for j in range(7):
            line = [v(.014+.176*cos(a),.97-.037*j-.091*cos(a)+.022*sin(2.7*a+.83*j),
                      (.184+.011*sin(3*a+j))*sin(a))
                    for a in np.linspace(-2.2,2.2,20)]
            curve(m,chest,line,29 if j<3 else 21,cloth,CLOTH,Y,.39)
        if m.name=='wraith':
            for j in range(19):
                a = v(-.106,.544+.369*sin(j*9)**2,.167*cos(j*4))
                q = a+v(-.541-.163*sin(j),.176-.021*j,.106*cos(j*4))
                path = [a,a+v(-.159,.103*sin(j*3),.091*cos(j)),
                        q+v(.214,-.18*cos(j*2),.086*sin(j)),q]
                ribbon(m,chest,path,[.029,.069,.033,.004],Z,BLACK,'483f44',
                       steps=19,fray=.026)


def costume(m,chest,cloth,flesh):
    from .necro_garb import regalia
    regalia(m,chest,cloth)
    name = m.name
    if name in SHADE:
        return
    if name in VAMPIRE+('bandit','mummy','peasant'):
        # Keep the cutaway coat inside the cloak. The liches already have
        # a separate tattered skirt following their hem joint.
        long = name=='mummy'
        for s in SIDES:
            for i in range(7):
                a = .66+.38*i
                d = v(cos(a),0,s*sin(a))
                p = v(0,.564)+.147*d
                if name in VAMPIRE:
                    q = v(-.023,.149+.033*cos(i*8)**2)+.184*d
                    ribbon(m,0,[p,p+.024*d-.149*Y,q+.18*Y-.021*d,q],
                           [.052,.076,.074,.065],d,cloth,BLACK,steps=23,fray=.009,
                           piping=BRASS if name=='vampire-lord' and not i else None)
                else:
                    q = v(-.122 if long else -.065,.058 if long else .312)+.306*d
                    q += Y*(.083*cos(i*8)**2+.043*cos(a))
                    ribbon(m,0,[p,p+.071*d-.149*Y,q+.18*Y-.044*d,q],
                           [.052,.089,.092,.073],d,cloth,BLACK,steps=23,fray=.058)
    if name in RISEN+GUARD+('mummy','bandit','peasant'):
        for i in range(17):
            a = tau*i/17
            d = v(cos(a),0,sin(a))
            h = .21 if name=='mummy' else .31 if name not in GUARD else .34
            p = v(0,.578)+.126*d
            q = v(-.034,h+.057*cos(i*3))+.226*d
            tatter(m,0,p,q,d,.062,cloth,BOOT,.041)
    if name not in LICH:
        ring(m,0,v(0,.535),X,Z,.139,.166,7,BELT,7,32)
        ring(m,0,v(0,.581),X,Z,.135,.164,6,BELT,7,32)
        rivets(m,0,v(0,.557),X,Z,.137,.162,.006,BRASS,19)
        ring(m,0,v(.159,.56),Y,Z,.027,.039,6,BRASS)
    if name in VAMPIRE+('halfling','peasant','bandit'):
        for s in SIDES:
            lapel = v(.073,.935,s*.129)
            end = v(.128,.563,.037*s)
            ribbon(m,chest,[lapel,v(.184,.856,s*.097),v(.168,.672,s*.052),end],
                   [.064,.066,.033,.027],X,cloth,VOID,fray=0,piping=ASH)
            if name in VAMPIRE:
                p = v(.103,.607,.084*s)
                q = v(.134,.153,.158*s)
                # Pin the braid and embroidery to the sampled folds of the
                # moving cutaway, including the pointed tips of the train.
                start=len(m.xyz)
                ribbon(m,0,[p,p+v(.079,-.139,.058*s),q+.232*Y,q],
                       [.087,.088,.106,.091],X,cloth,BLACK,steps=36,fray=.016,piping=RUST)
                trim=BRASS if name=='vampire-lord' else ASH
                for j in (1,11):
                    line=[m.xyz[start+13*k+j]+.001*X for k in range(37)]
                    curve(m,0,line,2.6,trim,7,X,n=6,smooth=1)
                for k in range(1,34,4):
                    for t in SIDES:
                        line=[m.xyz[start+13*(k+i)+6+t*j]+.002*X
                              for i,j in ((0,0),(1,2),(2,3),(3,2),(3,1))]
                        curve(m,0,line,(1,1.8,2,1.4,.5),trim,7,X,n=6,smooth=2)
            else:
                p = v(.043,.484,s*.178)
                ball(m,0,p,(.084,.093,.074),BELT,7,15,9)
                ball(m,0,p+v(.044,.014,.026*s),(.049,.044,.063),'8f6546',7)
                ball(m,0,p+v(.087,.004,.046*s),(.009,.014,.014),BRASS,METAL,8,5)
        for i in range(6):
            ball(m,chest,v(.146+.017*sin(i*.57),.617+.042*i),(.012,.012,.013),BRASS,METAL,9,5)
        if name in ('peasant','bandit'):
            for j in range(3):
                line = [v(.161*cos(a),.936-.027*j-.041*cos(a)+.016*sin(3*a+j),.207*sin(a))
                        for a in np.linspace(-3.1,3.1,26)]
                curve(m,chest,line,26,cloth,CLOTH,Y,.46)
    if name=='mummy':
        # A variable-radius wrap conforms to the ribs and crosses at the sternum.
        for i in range(10):
            line = []
            for a in np.linspace(0,tau,37):
                w = .152+.038*sin(.18*i)
                h = .562+.034*i+.024*sin(a+i*.66)+.014*cos(2*a+.13*i)
                line.append(v(w*.84*cos(a),h,w*sin(a)))
            curve(m,chest,line,31,WRAP if i%2 else '91805f',CLOTH,Y,.24,n=11,smooth=1)
            curve(m,chest,[p+.021*Y for p in line],3,LINEN,CLOTH,Y,n=6,smooth=1)
        for s in SIDES:
            path = [v(.032,.953,.136*s),v(.218,.868,.092*s),
                    v(.176,.713,-.147*s),v(.036,.621,-.159*s)]
            ribbon(m,chest,path,[.044,.067,.053,.044],X,WRAP,BOOT,piping=LINEN)
        collar(m,chest,v(.011,.903),Y,.161,.044,'907252',METAL,BRASS)
        ball(m,chest,v(.168,.891),(.017,.041,.039),BRASS,METAL)
        for i in range(9):
            p = v(.11,.923-.055*i,.138*(-1)**i)
            tatter(m,chest,p,p+v(-.376,-.286,.081*(-1)**i),Z,.031,WRAP,ASH)
    if name=='zombie':
        for i in range(9):
            a = tau*i/9
            d = v(cos(a),0,sin(a))
            tatter(m,chest,v(0,.921)+.146*d,v(-.062,.475)+.183*d,d,.066,cloth,BOOT,.052)
        for s in SIDES:
            for i in range(6):
                p = v(.12,.728+i*.023,.052*s)
                curve(m,chest,[p,p+v(.033,-.027,.049*s),p+v(-.021,-.074,.095*s)],
                      (6,13,4),BONE,BONE_SURFACE,Y)
    if name=='flesh-golem':
        for s in SIDES:
            for j in range(3):
                p = v(.163,.628+.053*j,.066*s)
                ball(m,chest,p,(.049,.045,.067),flesh,SKIN_SURFACE)
            for i in range(5):
                p = v(.159,.745+i*.037,.025*s)
                path = [p,p+v(.03,.013,.067*s),p+v(.011,.026,.134*s),
                        p+v(-.013,.051,.172*s),v(.083,.873,.239*s)]
                curve(m,chest,path,(21,32,31,24,8),'92745f' if s>0 else 'aa897a',
                      SKIN_SURFACE,Y,1.08,14,4)
            p = v(-.023,.983,.077*s)
            curve(m,chest,[p,p+v(-.029,.009,.067*s),p+v(-.037,-.013,.152*s),
                  p+v(-.029,-.094,.203*s)],(42,57,51,13),flesh,SKIN_SURFACE,X,n=12)
            # Raised scar follows the intersection of chest and grafted shoulder.
            path = [v(.101,.949,.176*s),v(.133,.898,.227*s),v(.142,.854,.225*s),
                    v(.138,.786,.222*s),v(.093,.719,.189*s)]
            curve(m,chest,path,(4,9,7,9,3),'532e25',10,X,n=8,smooth=3)
    if name=='skeleton-warrior':
        for s in SIDES:
            # Crossed cuirass straps terminate under the shoulder plates.
            line=[v(.016,.913,.151*s),v(.108,.873,.082*s),
                  v(.136,.783,-.036*s),v(.112,.674,-.097*s),v(.037,.569,-.146*s)]
            curve(m,chest,line,(27,26,23,21,19),BOOT,7,Z,.32,16,6)
            for j in SIDES:
                curve(m,chest,[p+.018*j*Z+.005*X for p in line],2.6,RUST,7,Z,n=7,smooth=5)
            for k in range(4):
                p = v(.106+.011*k,.874-.019*k,s*(.082-.021*k))
                ball(m,chest,p,(.006,.007,.006),BRASS,METAL)
            for i in range(3):
                p = v(-.007,.5-.043*i,.117*s)
                m.loft(0,RUST,[(p,.119,.078,BRASS),(p+.008*Y,.123,.078),
                       (p+.059*Y,.094,.069)],18,METAL,smooth=2)
        boss=v(.144,.809)
        ball(m,chest,boss,(.011,.037,.036),RUST,METAL)
        ring(m,chest,boss+.009*X,Y,Z,.031,.031,4,BRASS)
        rivets(m,chest,boss+.011*X,Y,Z,.022,.022,.003,BRASS)


def pitchfork(m,grip,fork,axis,edge):
    collar(m,grip,fork-.055*axis,axis,.028,.108,IRON,METAL,RUST)
    winding(m,grip,fork-.183*axis,fork-.097*axis,.023,.024,BOOT,5)
    for s in SIDES:
        for i in range(4):
            q=fork-(.015+i*.021)*axis+.027*s*Z
            ball(m,grip,q,(.004,.004,.004),RUST,METAL,7,4)
    for i in (-1,0,1):
        d = edge*i
        path = [fork-.009*axis,fork+.044*d+.012*axis,
                fork+.087*d+.052*axis,fork+.094*d+.117*axis,
                fork+.098*d+.213*axis+.011*X,fork+.097*d+.289*axis+.024*X]
        curve(m,grip,path,(15,13,12,10,7,.6),(RUST,IRON,IRON,IRON,STEEL,STEEL),
              METAL,Z,n=12,smooth=3)
