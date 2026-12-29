"""Closer anatomy for the moon spirits, winged riders, firebirds and old trees."""
from math import cos, sin, tau

import numpy as np

from skin import (BOOT, BRONZE, CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, METAL, PALE,
                  SHADOW, SIDES, STEEL, TEAM, X, Y, Z, blend, colour, unit, v)
from wings import sample
from .sylvan_detail import (EMERALD, LEATHER, MALT, PINE, SILVER, SKIN, TIMBER, UMBER,
                            band, cord, fingers, jewel, leaf_panel, lens, wind)
from .sylvan_relief import tracery


def conformation(m, deer, mounted):
    """High withers, tucked flank, arching crest and tapered pasterns."""
    p = np.array(m.xyz)
    x,y,z = p.T
    group = np.array([name.split('_')[0] for name,_,_ in m.joints])[np.array(m.bones)[:,0]]
    head = np.isin(group,('Rein','Jaw'))
    # Shorten the stag's face relative to the other coursers. Keep the bit attached.
    ratio = .82 if deer else .92 if mounted else .89
    x[head] = .392+(x[head]-.392)*ratio
    y[head] = .969+(y[head]-.969)*(.94 if deer else .965)
    z[head] *= .91
    if mounted:
        # Preserve the bridle end of the blended reins.
        reins = (group=='Arm') & (x>.30)
        t = np.clip((x[reins]-.30)/.275,0,1)
        x[reins] -= (1-ratio)*(x[reins]-.392)*t
        z[reins] *= 1-.09*t
        rider = np.isin(group,('Rider','Arm','Joust','Skull')) & (x<.21)
        y[rider] += np.clip((y[rider]-.71)/.32,0,1)*.036
        face = group=='Skull'
        z[face] *= .92
        x[face] = -.057+(x[face]+.057)*.91
    else:
        # The unicorn carries the poll above its crest. The doe has a finer throatlatch.
        neck = group=='Ram'
        z[neck] *= .89
        x[neck] -= (.025 if deer else .032)*np.exp(-((y[neck]-.765)/.121)**2)
    z *= np.interp(y,[0,.15,.4,.6,.8,1.05],[.91,.96,.93,.95,.98,1])
    belly = (group=='Body') & (y<.56)
    y[belly] += .034*np.exp(-((x[belly]+.14)/.15)**2)*np.clip((.56-y[belly])/.15,0,1)
    if not mounted:
        # Round the croup and tighten the flanks just behind the rib cage.
        barrel = (group=='Body') & (y>.4)
        z[barrel] *= 1+.08*np.exp(-((x[barrel]+.335)/.085)**2)-.08*np.exp(-((x[barrel]+.16)/.079)**2)
        if deer:
            z[neck] *= 1-.105*np.exp(-((y[neck]-.75)/.22)**2)
    y += np.interp(y,[0,.09,.26,.43,.65,.82,1.04,1.58],
                   [0,0,.026,.046,.054,.072,.088,.088])*(1.3 if deer else 1)
    m.xyz = list(p)


def raptor_profile(m, high):
    """A longer neck and a leaner face give the two birds their painted S-curve."""
    p = np.array(m.xyz)
    x,y,z = p.T
    group = np.array([name.split('_')[0] for name,_,_ in m.joints])[np.array(m.bones)[:,0]]
    face = np.isin(group,('Skull','Jaw','Plume'))
    neck = np.isin(group,('Body','Neck'))
    x[face] = .194+(x[face]-.194)*.91
    z[face] *= .86
    y[face] = 1.038+(y[face]-1.038)*.84
    x[neck] = .129+(x[neck]-.129)*np.interp(y[neck],[.51,.82,1],[.96,.79,.93])
    x[neck] -= .044*np.exp(-((y[neck]-.872)/.103)**2)
    z[neck] *= np.interp(y[neck],[.34,.62,.86,1],[.98,.92,.79,.84])
    y[neck|face] += np.interp(y[neck|face],[.55,.76,.98,1.19],[0,.016,.105,.105])
    train = group=='Train'
    x[train] = -.15+(x[train]+.15)*(1.12 if high else 1.065)
    m.xyz = list(p)


def heartwood(m, crown, girth, ancient):
    """Split the brow and sink the old knot sockets into a crooked bole."""
    for s in SIDES:
        eye = v(.083+.093*girth,.922+.018*s,.046*girth*s)
        for i in range(4):
            root = eye+v(.012-.004*i,-.023-.008*i,.021*s)
            path = [root,root+v(.015,-.029,.018*s),root+v(-.002,-.081,.011*s),
                    root+v(-.046,-.131,-.029*s),root+v(-.092,-.243-.017*i,-.012*s)]
            cord(m,crown,'705337' if ancient else '856544',path,
                 [.006,.009,.011,.008,.001],TIMBER,9,5,'b69b6b')
        for i in range(3):
            p = eye+v(.019,.028+.014*i,-.041*s)
            path = [p,p+v(.009,.011,.038*s),p+v(-.025,.024,.098*s),
                    p+v(-.112,.045,.147*s),p+v(-.199,.099,.156*s)]
            cord(m,crown,'584328',path,[.005,.014,.017,.008,.002],TIMBER,10,5,'a0845c')
    # Bark furrows meet to form a cleft beneath the central burl. Leave
    # the sockets irregular so the face still reads as living wood.
    c = v(.083+.093*girth,.922)
    for s in SIDES:
        path = [c+v(.003,.051),c+v(.016,.017,.007*s),c+v(.027,-.038,.004*s),
                c+v(.025,-.054,.018*s),c+v(.006,-.079,.034*s)]
        branch(m,crown,path,[.008,.014,.017,.012,.004],6,None,None,
               '342517','745437','614528','666a21')
        for j in range(3):
            p = c+v(.022,-.093-.012*j,.001*s)
            split = [p,p+v(-.009,.005*s,.022*s),p+v(-.028,-.005+.009*s,.044*s),
                     p+v(-.051,-.017+.018*s,.064*s),p+v(-.098,-.042,.073*s)]
            branch(m,crown,split,[.007,.009,.006,.003,.0009],6,
                   '291f16' if j==1 else None,None,
                   '342517','745437','614528','666a21')
    p = np.array(m.xyz)
    x,y,z = p.T
    z *= np.interp(y,[0,.19,.44,.68,1,1.2],[1,.98,.89,.98,.97,1.07 if ancient else .95])
    x += np.interp(y,[.09,.39,.61,.92,1.23],[0,-.038,-.014,.037,-.025])
    y += np.interp(y,[0,.25,.49,.79,1,1.37],[0,0,.016,.077,.081,.132])
    m.xyz = list(p)


def features(m, neck, head, jaw, eye, nose, coat, w, mounted, deer, silver):
    shade = '8897b5' if deer else 'aea59c'
    mouth = '403f4c' if deer else '706665'
    muzzle = unit(nose-eye)
    up = np.cross(Z,muzzle)
    # Curved velvet muzzle. The upper lip belongs to the skull, the lower one
    # to the animated jaw. The line between them follows the bit under tension.
    for bone,base,stations in [
        (head,nose, [(-42,-15,41,23,shade),(-21,-18,51,24,shade),
                     (2,-20,51,23,mouth),(23,-19,43,21,mouth),
                     (35,-18,28,13,mouth),(39,-18,8,7,mouth)]),
        (jaw,nose, [(-61,-35,32,16,shade),(-43,-45,42,18,shade),
                    (-16,-50,44,21,'766867'),(3,-52,39,19,'66565a'),
                    (18,-50,28,14,'594949'),(25,-50,8,6,'453836')])]:
        m.loft(bone,mouth,[(base+.001*w*(x*muzzle+y*up),.001*w*z,.001*w*r,pigment)
                           for x,y,z,r,pigment in stations],26,FUR,muzzle,Z,smooth=4)
    for s in SIDES:
        n = s*Z
        ear = v(.393,1.003,.047*s)
        apex = ear+v(-.08,.125,.146*s) if deer else ear+v(.014,.113,.041*s)
        across = unit(np.cross(apex-ear,X))
        # A cupped pinna with a folded rim. The opening faces forward.
        width = .048 if deer else .031
        for i in range(13):
            t = i/12
            k = len(m.xyz)
            p = ear+t*(apex-ear)+.013*X*sin(t*3.14)
            r = width*(.039+.34*(1-t)+.78*sin(t*3.14))
            for j in range(24):
                a = j*tau/24
                y = .68*cos(a)-.86*max(0,cos(a))**4
                tint = '8d7473' if cos(a) > .71 else IVORY if cos(a) > 0 else coat
                m.point(head,p+r*(across*sin(a)+X*y),tint,FUR)
            if i:
                m.join(k-24,24)
        p = eye+v(-.011,-.003,.08*s*w)
        lens(m,head,shade,p,n,.033,.024,.012,FUR)
        lens(m,head,'201d25',p+.009*n,n,.022,.015,.009,CLOTH)
        lens(m,head,'3a4552' if deer else '4e3226',p+.017*n,n,.013,.012,.003,CLOTH)
        lens(m,head,'120d11',p+.02*n,n,.011,.006,.003,CLOTH)
        lens(m,head,IVORY,p+.023*n+v(.005,.006),n,.0021,.0017,.001,LIGHT)
        # Sparse upper lashes sweep dorsally from the temporal corner.
        for j in range(14):
            u = -.87+j*.101
            a = p+.018*n+.024*u*X+(.014*(1-u*u)+.004*u)*Y
            cord(m,head,'342524',[a,a+.005*n-.003*X,
                 a+(.008+.003*sin(j))*n-.007*X+.005*Y],[.0011,.00069,.00028],FUR,6,3)
        for side in SIDES:
            path = [p+.015*n+.026*i*X/5+(side*.014*(1-(i/5)**2)+.004*i/5)*Y for i in range(-5,6)]
            cord(m,head,SHADOW,path,.0018,FUR,7)
            cord(m,head,shade,[q+.004*side*Y-.004*n for q in path],
                 [.001,.003,.004,.005,.006,.006,.005,.005,.004,.003,.001],FUR,9,3,coat)
        # The pupil sits in a warm or moonlit iris beneath the upper lid.
        # Each radial strand terminates at the darker limbal ring.
        iris = []
        for i in range(41):
            a = tau*i/41
            iris.append([p+(.0238-.0025*t)*n+(.009+.005*t)*cos(a)*X
                         +(.0055+.005*t)*sin(a)*Y for t in np.linspace(0,1,6)])
        tracery(m,head,iris,[.00027,.00055,.0007,.00067,.00055,.00024],
                ('566a89','9aadbd','748697') if deer else ('69442b','432d1e','966238'),CLOTH)
        # A fan of pale hairs parts over the inner fold of the ear.
        paths = []
        for i in range(28):
            t = (i+.35)/29
            a = ear+t*.79*(apex-ear)+(.011+.009*sin(t*3.14))*X
            paths.append([a+u*.026*unit(apex-ear)+(.009*u+.004*sin(3.14*u))*X+
                          width*(.33+.14*u)*sin(i*2.39)*across for u in np.linspace(0,1,8)])
        tracery(m,head,paths,.00035+.0013*np.sin(np.linspace(.11,3.14,8)),(coat,PALE,shade),FUR)
        cord(m,head,coat,[p+v(-.062,.003),p+v(-.031,.021,.005*s),
             p+v(.007,.023,.003*s),p+v(.042,.012,-.018*s)],
             [.006,.009,.009,.002],FUR,12,4,PALE)
        # Masseter, facial crest, bridge and the two rims of the nostril.
        lens(m,head,coat,v(.416,.929,.077*s*w),n,.062*w,.071*w,.031*w,FUR,sides=22)
        cord(m,head,shade,[p+v(-.048,-.041,.008*s)*w,p+v(.003,-.048,-.004*s)*w,
             nose+v(-.044,.006,.045*s)*w,nose+v(-.017,.009,.033*s)*w],
             [.006,.011,.005,.002],FUR,10,5,coat)
        # The folded alar wing flares over a dark, oblique breathing slit.
        pit = nose+w*(.012*muzzle+.011*up+.043*n)
        tangent = unit(.55*up+.84*muzzle)
        normal = unit(.79*n+.37*up+.39*muzzle)
        lens(m,head,mouth,pit,normal,.024*w,.03*w,.015*w,FUR,tangent,24)
        lens(m,head,'251d1c',pit+.012*w*normal,normal,.012*w,.021*w,.004*w,FUR,tangent,22)
        rim = []
        for j in range(33):
            t = j*tau/32
            rim.append(pit+w*(.013*cos(t)*(1+.25*sin(t))*np.cross(normal,tangent)
                              +.021*sin(t)*tangent+(.012+.002*sin(t))*normal))
        cord(m,head,mouth,rim,[w*(.004+.002*sin(j*tau/32)) for j in range(33)],FUR,10,1,shade)
        line = [nose+.001*w*(x*muzzle+h*up+z*n) for x,h,z in
                ((-72,-31,39),(-52,-39,41),(-26,-39,48),(-5,-38,46),
                 (16,-37,37),(25,-35,18),(26,-35,0))]
        cord(m,jaw,'392d32',line,[.002,.003,.0038,.0032,.003,.002,.001],FUR,9,4)
        cord(m,head,mouth,[q+.005*w*up for q in line],
             [.002,.005,.006,.005,.004,.004,.002],FUR,9,4,shade)
        for j in range(7):
            t = .24+.063*j
            root = sample(line,t)+.008*up
            ray = (.009+.004*cos(j))*n+.009*muzzle-.005*up
            cord(m,head,shade,[root,root+.5*ray+.003*up,root+ray],
                 [.0005,.00033,.00024],FUR,5,3)
        # Neck muscles descending towards the shoulder.
        cord(m,neck,coat,[v(.349,.931,.072*s*w),v(.307,.807,.099*s*w),
             v(.264,.71,.129*s*w),v(.189,.607,.123*s*w)],
             [.014,.023,.031,.011],FUR,16,6,PALE)
        if mounted:
            bit = nose+v(-.025,-.009,.063*s)
            temple = v(.397,.954,.109*s)
            cord(m,head,UMBER,[temple+.069*Y,temple,temple+v(.054,-.057,-.004*s),bit],
                 .012,LEATHER,10,5,MALT)
            cord(m,head,UMBER,[temple+.068*Y,temple+.076*Y+.049*X,v(.489,1.014,.051*s),
                 v(.502,1.014)],.009,LEATHER,10,4,MALT)
            band(m,head,GOLD if silver else MALT,bit,n,.024,.005)
            jewel(m,head,temple+.007*n,n,.023,GOLD if silver else MALT)
        elif deer:
            p = ear+.045*X
            limb = [p+d for d in (v(0,0),v(-.015,.063,.083*s),v(-.073,.108,.174*s),
                    v(-.116,.177,.221*s),v(-.111,.233,.226*s),
                    v(-.073,.292,.191*s),v(.015,.341,.087*s))]
            cord(m,head,'a4b7cf',limb,[.023,.022,.02,.017,.013,.008,.0006],FUR,28,12,PALE)
            for t, d in ((.237,v(.027,.059,.006*s)),(.395,v(-.011,.088,-.028*s)),
                         (.579,v(-.039,.044,.036*s))):
                q = sample(limb,t)
                cord(m,head,PALE,[q,q+.31*d+.011*n,q+d],[.013,.009,.0008],FUR,16,8,IVORY)
            for i in range(6):
                a = tau*i/6
                rib = []
                for j,q in enumerate(limb):
                    d = unit(limb[min(j+1,6)]-limb[max(j-1,0)])
                    out = unit(np.cross(d,X))
                    rim = cos(a)*out+sin(a)*np.cross(d,out)
                    rib.append(q+(.022,.021,.019,.016,.012,.007,.0004)[j]*rim)
                cord(m,head,PALE,rib,[.003,.003,.0025,.002,.0016,.001,.0003],
                     LIGHT if i==0 else FUR,8,9)
            # Narrow ribbons lift from the nape, unfurl and vanish over the withers.
            for j in range(8):
                points = []
                for i in range(24):
                    t = i/23
                    u = j/7
                    q = v(.339-.164*u-.441*t,.951-.274*u-.242*t+.058*t*sin(9*t+2*u),
                          s*(.067+.083*u+.096*t+.024*sin(7*t+u)))
                    points.append(q)
                cord(m,neck,'b2c8e4',points,[.0004+.006*sin(3.14*i/23)**1.4 for i in range(24)],
                     FUR,8,1,PALE)
            for j in range(7):
                p = v(.273,.561+.012*j,.126*s)
                q = v(-.364,.504+.019*j,.109*s)
                cord(m,0,'adc2df',[p,v(.142,.556+.014*j,.122*s),v(-.133,.517+.011*j,.115*s),
                     q,q+v(-.141,.088*sin(j*3),.019*s)],[.001,.002,.003,.003,.0003],
                     LIGHT if j%3==0 else FUR,6,5,PALE)
    if m.name == 'unicorn':
        base = v(.488,1.004)
        axis = unit(v(.76,1))
        # A continuous spiral of ivory dentine with shallow golden growth
        # ridges. Increase the pitch as the flutes converge at the point.
        n = 36
        start = len(m.xyz)
        for i in range(157):
            t = i/156
            q = base+.431*t*axis
            for j in range(n):
                a = tau*j/n
                d = Z*cos(a)+np.cross(axis,Z)*sin(a)
                ridge = (.5+.5*cos(a-tau*(9.4*t+2.6*t*t)))**2
                r = (.027*(1-t)**.81+.00034)*(1+.173*ridge)
                shade = colour('c39249')*(1-ridge)+colour('ffe4a3')*ridge
                m.point(head,q+r*d,shade,METAL)
            if i:
                m.join(start+n*(i-1),n)
        tip = len(m.xyz)-n
        for j in range(1,n-1):
            m.tris.extend([(start,start+j+1,start+j),(tip,tip+j,tip+j+1)])
        for j in range(13):
            d = cos(tau*j/13)*Z+sin(tau*j/13)*np.cross(axis,Z)
            q = base+.029*d
            cord(m,head,'ede7dc',[q-.012*axis,q+.014*axis,q+.047*axis+.011*d],
                 [.008,.006,.0004],FUR,7,4,IVORY)


def courser_leg_detail(m, leg, hock, hip, knee, ankle, coat, s, front, deer, raised, silver):
    width = .59 if deer else 1
    muscle = .53*hip+.47*knee+X*(-.023 if front else .078)
    shade = '8a90a7' if deer else 'b2a69f'
    direction = unit(hip-knee)
    # Distinct triceps, thigh and gaskin, tapering to the narrow lower leg.
    stations = [(knee-.019*direction,.033,.036),(knee+.017*direction,.043,.044),
                (.68*knee+.32*muscle,.05,.048),(muscle,.074 if front else .099,.067),
                (hip-.068*direction,.107 if front else .129,.084),(hip+.013*Y,.108 if front else .139,.086),
                (hip+v(-.042 if front else -.017,.11),.084,.051),(hip+v(-.062 if front else .012,.144,-.049*s),.029,.026)]
    m.loft(leg,coat,[(p,a*width,b*width) for p,a,b in stations],26,FUR,direction,X,smooth=4)
    for i in SIDES:
        p = hip+v(.052*i,.041,.067*s)*width
        q = muscle+v(.036*i,0,.053*s)*width
        cord(m,leg,coat,[p,.5*(p+q)+.019*s*Z*width,q,knee+.033*s*Z*width],
             np.array([.017,.038,.024,.006])*width,FUR,14,5,PALE)
    # A spiral of fine coat follows the powerful muscle on the upper leg.
    # Stop above the knee where the hock takes over the motion.
    paths = []
    for i in range(36):
        a = i*tau/36
        line = []
        for t in np.linspace(0,1,11):
            c = hip+(.033-.12*t)*Y+(muscle-hip)*(.72*t)
            u = a+.22*t+.07*sin(8*t+i)
            line.append(c+width*((.114-.043*t)*cos(u)*X+(.09-.024*t)*sin(u)*Z))
        paths.append(line)
    tracery(m,leg,paths,width*(.00048+.0019*np.sin(np.linspace(.3,3.14,11))),
            (coat,shade,coat,PALE),FUR)
    d = unit(knee-ankle)
    stations = [(-.024,.024,.029),(-.009,.038,.037),(.009,.041,.039),
                (.033,.033,.033),(.059,.026,.024),(.121,.026,.025),
                (.151,.031,.029),(.17,.043,.041),(.192,.044,.042),(.21,.036,.035)]
    m.loft(hock,coat,[(ankle+u*d,a*width,b*width,shade if u < .015 else coat)
                       for u,a,b in stations],24,FUR,d,Z,smooth=3)
    for i in SIDES:
        cord(m,hock,coat,[ankle+.027*i*Z*width,ankle+.061*d+.023*i*Z*width,
             knee-.054*d+.024*i*Z*width,knee+.031*i*Z*width],np.array([.01,.006,.007,.013])*width,
             FUR,9,4,shade)
    if silver:
        m.loft(hock,SILVER,[(ankle+t*d,r,r,col) for t,r,col in
               ((.022,.044,GOLD),(.036,.039,STEEL),(.082,.037,PALE),(.145,.043,SILVER),(.191,.052,GOLD))],
               22,METAL,d,X,smooth=3)
        leaf_panel(m,hock,knee+v(.039,.061),ankle+.038*X,X,.045,PALE,GOLD,METAL,.015)
        for t,r in ((.024,.044),(.139,.044),(.184,.052)):
            band(m,hock,GOLD,ankle+t*d,d,r,.004)
    else:
        # Uneven fringe at the coronet, longer on the unicorn's fetlocks.
        paths = []
        for i in range(32 if not deer else 19):
            a = i*2.4
            length = (.045 if deer else .066)+.009*sin(i)
            line = []
            for t in np.linspace(0,1,10):
                radial = cos(a+.14*t)*X+sin(a+.14*t)*Z
                p = ankle+.024*d+(.033+.021*t+.005*sin(4*t+i))*width*radial
                line.append(p+t*(.004*X-length*Y))
            paths.append(line)
        tracery(m,hock,paths,width*(.00043+.0027*np.sin(np.linspace(.29,3.14,10))),
                (shade,coat,coat,IVORY),FUR)
        for i in range(14):
            a = tau*i/14
            radial = v(cos(a),0,sin(a))
            p = ankle+.036*width*radial+.025*d
            q = p+width*(.016*radial+v(-.012,-.056+.012*cos(3*a)))
            cord(m,hock,shade,[p,.5*(p+q)+.003*radial,q],[.006,.009,.0005],FUR,6,3,coat)
    for h in SIDES if deer else (0,):
        base = ankle+(v(-.05,-.063) if raised else v(.031,-.067))+h*.013*Z
        w = .013 if deer else .043
        m.loft(hock,'574c4a',[(base,.055*width,w), (base+.009*Y,.057*width,w,'655e5e'),
               (.69*base+.31*ankle,.053*width,w*.98,'787476'),
               (.47*base+.53*ankle,.046*width,w*.91,'958b86'),
               (ankle+.01*h*Z,.038*width,w*.83,shade)],24,FUR,
               ankle-base if raised else Y,X,smooth=3)


def mane(m,bone,nodes,radius,normal,moon,mounted):
    # The doe trails light, the horse has distinct locks with shorter pale guard hairs.
    count = 3 if mounted else 5
    loose = 8 if m.name=='silver-pegasus' else 12 if mounted else 27 if moon else 23
    locks = []
    # Let neighbouring hairs follow the same curling mass before the ends
    # separate into smaller waves. Follow the existing tail and neck bones.
    u = np.linspace(0,1,21)
    centers = np.array([sample(nodes,t) for t in u])
    tangents = np.gradient(centers,axis=0)
    edge = np.cross(normal,tangents)
    edge /= np.linalg.norm(edge,axis=1,keepdims=True)
    for i in range(loose):
        phase = i*2.399+nodes[1][1]*61
        roll = phase+1.4*u+.51*np.sin(9*u+phase)
        spread = radius*(.49+.54*(i%4)/3)*(1.-.52*u)
        path = centers+spread[:,None]*(edge*np.cos(roll)[:,None]+normal*np.sin(roll)[:,None])
        path += ((.011 if mounted else .022)*u**2*np.sin(10*u+phase))[:,None]*Y
        path -= (.028*u**3*cos(phase))[:,None]*X
        locks.append(path)
    tracery(m,bone,locks,.00033+.113*radius*(1-u**2.5),
            ('b2bdd6','dfecff','a5bedd',PALE) if moon else ('a2988c',IVORY,'c8bfb6','f5ede1'),FUR)
    for i in range(count):
        t = i/(count-1)-.5
        path = []
        for j in range(17):
            u = j/16
            p = sample(nodes,u)
            along = sample(nodes,min(1,u+.04))-sample(nodes,max(0,u-.04))
            across = unit(np.cross(normal,along))
            p += radius*(across*(t*1.76+.145*sin(i+u*12))+normal*.36*cos(3*i+u*9))
            path.append(p)
        r = radius*(.29 if moon else .39)
        if i in (0,count-1):
            from haven_hair import lock
            lock(m,bone,path[0],1000*(np.array(path)-path[0]),
                 [r*1000*(1-(j/16)**2)+.32 for j in range(17)],normal,
                 ('98adcd','b8d5ee',PALE) if moon else ('afa393','e2dacf',IVORY),
                 i,.7,9,20,2)
        cord(m,bone,'98adcd' if moon else 'cfc5b9',path,
             [r*(.042+(.74+.46*sin(j*.26))*(1-(j/16)**1.92)) for j in range(17)],
             LIGHT if moon and i == 1 else FUR,6,1,PALE if moon else IVORY)


def caparison(m,s,plate,trim,cloth,silver):
    """Fringed saddle-cloth and a graduated fan of silver flank lames."""
    z = s*Z
    def panel(t,h):
        x = .118-.578*t-.141*t*t*(1-h)
        wave = .025*sin(23*t+2*h)+.012*cos(42*t-3*h)
        hem = .285+.078*t+.049*cos(9*t)+wave
        y = hem+(.675-hem)*h
        w = .205+.026*cos(6*t)+.043*(1-h)+wave*(1-h)
        return v(x,y,s*w*(1-h**11))
    for i in range(73):
        for j in range(27):
            p = panel(i/72,j/26)
            shade = trim if j in (0,3) or i in (0,72) else '26482b' if j<3 else cloth
            k = m.point(0,p,shade,CLOTH)
            if i and j:
                m.tris.extend([(k-28,k-27,k),(k-28,k,k-1)] if s>0 else
                              [(k-28,k,k-27),(k-28,k-1,k)])
    for i in range(20):
        q = panel((i+.5)/20,.05)+.004*z
        for sign in SIDES:
            p = panel((i+.5+.42*sign)/20,.095)+.004*z
            m.vane(0,q,p,.007,z,trim,IVORY,METAL,.42)
    if silver:
        for row in range(2):
            for i in range(6):
                t = .092+.147*i
                p = panel(t,.74+.16*row)+.004*z
                q = panel(t+.081,.16+.28*row)+.037*z-.045*X
                leaf_panel(m,0,p,q,z,.083-.006*row,plate,trim,METAL,.041)
    # Gilt leather harness with silver lamellae turning round the breast.
    for i in range(51):
        t = i/50
        a = 1.94*t
        d = X*cos(a)+z*sin(a)
        q = v(.211,.444+.162*t)+d*(.218+.019*t)
        for j in range(9):
            h = j/8
            p = q+(h-.5)*.084*Y+.011*sin(3.14*h)*d
            k = m.point(0,p,trim if j in (0,1,7,8) else plate if silver else UMBER,
                        METAL if silver else LEATHER)
            if i and j:
                m.tris.extend([(k-10,k-1,k),(k-10,k,k-9)] if s>0 else
                              [(k-10,k,k-1),(k-10,k-9,k)])
    for i in range(8):
        t = (i+.5)/8
        a = 1.94*t
        d = X*cos(a)+z*sin(a)
        q = v(.211,.444+.162*t)+d*(.231+.019*t)
        if silver:
            p = q-.116*Y+.02*d+.043*np.cross(Y,d)*s
            leaf_panel(m,0,q,p,d,.05,plate,trim,METAL,.02)
        lens(m,0,trim,q,d,.012,.012,.007,METAL)


def knight_detail(m, knight, head, bridle, nose, hinge, seat, plate, trim, cloth, silver):
    from .sylvan_heads import features as face
    c = hinge+v(.018,.056)
    start = len(m.xyz)
    face(m,head,c,False,False,False,silver,False,woodland=True)
    for i in range(start,len(m.xyz)):
        m.xyz[i] = c+.896*(m.xyz[i]-c)
    m.loft(head,plate if silver else '97673a',[(c+v(-.026,-.036),.032,.048),
          (c+v(-.022,.013),.061,.061),(c+v(-.007,.032),.069,.063,trim),
          (c+v(-.012,.059),.063,.055),(c+v(-.014,.078),.019,.025)],
          24,METAL if silver else FUR,smooth=3)
    band(m,head,trim,c+v(-.007,.033),Y,.069,.004,METAL,32,.063)
    m.tube(knight,UMBER,hinge-.047*Y,hinge+.024*Y,.047,.034,18,LEATHER)
    jewel(m,knight,hinge+v(.081,-.079),X,.025,trim)
    for j in range(4):
        q = seat+Y*(.063+.029*j)
        r = .103-.006*j
        m.loft(knight,plate,[(q+h*Y,r*k,(r+.014)*k,c0) for h,k,c0 in (
               (-.011,.98,BRONZE),(-.007,1,trim),(-.003,1.02,IVORY),
               (.004,1,plate),(.027,.91,plate),(.032,.88,UMBER))],
               28,METAL,smooth=2)
    for s in SIDES:
        caparison(m,s,plate,trim,cloth,silver)
        from haven_hair import lock
        for i in range(7):
            lock(m,head,c,[(41-9*i,37,5*s),(27-9*i,53,36*s),
                           (8-9*i,29,60*s),(-64-5*i,13,64*s),
                           (-105-8*i,14-6*i,s*(59+11*sin(i))),
                           (-172-11*i,9-9*i,73*s)],
                 [2,8,9,11,7,.38],Y,('845633','c69455','ecd299'),i,.71,10,20,3)
        for i in range(10):
            root = hinge+v(.011,.089-.004*i,.041*s)
            end = hinge+v(-.222+.027*sin(i*3),.038-.01*i,s*(.064+.019*sin(i)))
            cord(m,head,'a47848',[root,root+v(-.066,.007,.018*s),
                 .65*end+.35*root+.014*Y,end],[.009,.014,.009,.0006],FUR,6,4,'e7c68b')
        if silver:
            for i in range(5):
                p = hinge+v(.032,.077,.047*s)
                q = hinge+v(-.061-.018*i,.189-.026*i,.084*s)
                leaf_panel(m,head,p,q,Z*s,.019,SILVER,trim,METAL,.012)
        for i in range(3):
            leaf_panel(m,knight,hinge+v(.017,-.057-.036*i,.106*s),
                       hinge+v(.082,-.143-.031*i),unit(X+.52*s*Z),.043,plate,trim,METAL,.021)
        knee,foot = seat+v(.12,-.114,.189*s),seat+v(.028,-.295,.208*s)
        lens(m,0,plate,knee+.039*s*Z,s*Z,.055,.063,.029,METAL)
        jewel(m,0,knee+.065*s*Z,s*Z,.014,trim,MALT)
        for i in range(4):
            q = knee+i*.17*(foot-knee)
            r = .056-.005*i
            m.loft(0,plate,[(q+t*(foot-knee),r*w,.88*r*w,c0) for t,w,c0 in (
                   (0,.97,UMBER),(.022,1,trim),(.059,.991,plate),(.244,.83,plate))],
                   22,METAL,foot-knee,Z,smooth=2)
        cord(m,0,'443e37',[seat+.089*s*Z,seat+v(.078,-.059,.178*s),knee],
             [.066,.059,.047],LEATHER,16,5)
        cord(m,0,UMBER,[knee,knee*.67+foot*.33,foot],[.046,.048,.03],LEATHER,16,5)
        lens(m,0,BOOT,foot+.035*X,s*Z,.068,.035,.038,LEATHER)
        leaf_panel(m,0,knee+.057*Y,foot+.036*Y,Z*s,.048,plate,trim,METAL,.042)
        stirrup = foot+.056*X+.027*s*Z
        cord(m,0,MALT,[knee+.058*s*Z,stirrup+.04*Y,stirrup-.036*Y,
             stirrup-.036*Y-.08*s*Z],[.007,.006,.008,.008],METAL,8,3)
        a = hinge+v(0, -.048, .101*s)
        b = a+v(-.034 if s == 1 else .043, -.109, .044*s)
        hand = b+v(.106, .12 if s == 1 else -.006, .125 if s == 1 else .021)
        arm = m.bone('Arm', knight, a, s)
        cord(m,arm,cloth,[a,a*.58+b*.42,b],[.046,.043,.033],CLOTH,15,4)
        cord(m,arm,plate if silver else UMBER,[b,.64*b+.36*hand,hand],
             [.034,.037,.023],METAL if silver else LEATHER,15,4)
        band(m,arm,trim,hand*.82+b*.18,hand-b,.028,.004)
        for j in range(3):
            leaf_panel(m,arm,a+v(.071,.044-.016*j,-.011*s),
                       a+v(-.098,-.018-.028*j,.073*s),unit(Y+s*Z),.071,plate,trim,METAL,.048)
        if s == -1:
            fingers(m,arm,hand,Y,s*Z-X,s,UMBER,.007,.009,LEATHER)
            for z in SIDES:
                # The bit follows the horse. Let both reins sag from their rider's hand.
                end = nose+v(-.025,-.009,.063*z)
                for j in range(13):
                    t = j/12
                    p = (1-t)*hand+t*end-.083*sin(t*3.14)*Y
                    p += z*.132*Z*sin(t*3.14)
                    if j:
                        m.tube(blend(arm,bridle,(j-1)/12),BOOT,q,p,.005,n=12,finish=LEATHER,
                               tip=blend(arm,bridle,t))
                    q = p
        else:
            grip = m.bone('Joust', arm, hand)
            axis = unit(v(.216,1))
            top = hand+axis*(.417 if silver else .366)
            fingers(m,grip,hand,axis,-X+s*Z,s,plate if silver else UMBER,.007,.016,
                    METAL if silver else LEATHER)
            m.tube(grip,plate,hand-.691*axis,top,.016,.011,18,METAL if silver else TIMBER)
            wind(m,grip,hand-.083*axis,axis,.151,.015,8,UMBER)
            for d in (-.681,-.655,.181,.272,.334):
                band(m,grip,trim,hand+d*axis,axis,.017,.003)
            m.loft(grip,trim,[(top+t*axis,r,r) for t,r in
                   ((-.069,.017),(-.035,.021),(-.031,.029),(.009,.028),(.042,.014))],
                   16,METAL,axis,Z,smooth=3)
            # A double-edged steel head with a central diamond section.
            across = unit(np.cross(Z,axis))
            for j in range(41):
                t = j/40
                width = .0008+(.022+.046*sin(t*3.14))*(1-t)**.74
                q = top+t*axis*.283+.016*X*t
                for sign in SIDES:
                    for x,h,c0 in ((-1,0,IVORY),(-.86,.09,PALE),(-.47,.117,STEEL),
                                   (-.26,.14,SHADOW),(-.12,.28,STEEL),(0,.44,PALE),
                                   (.17,.26,SILVER),(.29,.144,STEEL),(.84,.087,PALE)):
                        m.point(grip,q+sign*width*(x*across+h*Z),c0,METAL)
                if j:
                    m.join(len(m.xyz)-36,18)
            for i in range(4):
                p = top-axis*(.026+.014*i)
                band(m,grip,trim,p,axis,.028-.003*i,.0032)
            for j in SIDES:
                leaf_panel(m,grip,top+.051*j*X,top+.183*axis,Z,.019,GOLD,EDGE,METAL,.006)
        # Two embroidered trains curve round the raised roots of the wings.
        m.vane(knight,hinge+.071*s*Z,seat+v(-.333,.144,.108*s),.026,s*Z,PINE,cloth,TEAM,.57)
        for j in range(43):
            t = j/42
            start = len(m.xyz)
            for i in range(31):
                h = i/30
                p = hinge+v(-.06,.004,.087*s*t)
                end = v(-.679-.13*t+.049*cos(13*t),.839-.412*t,.305*s*t)
                tint = trim if j in (38,42) or i in (0,3) else cloth
                wave = .031*cos(21*t+4*h)+.013*sin(42*t-3*h)
                m.point(knight,h*p+(1-h)*end+.077*Y*sin(3*h)+wave*Y*(1-h),tint,CLOTH)
            if j:
                for k in range(start,start+30):
                    m.tris.extend([(k-31,k,k+1),(k-31,k+1,k-30)])
        strap = [v(.083,.641,s*.174),v(.238,.565,s*.194),v(.347,.536,s*.146),
                 v(.388,.46,.051*s),v(.386,.432)]
        cord(m,0,plate if silver else UMBER,strap,.021,METAL if silver else LEATHER,14,4,trim)
        for i in range(5):
            p = sample(strap,.27+.119*i)
            d = unit(X+.52*Z*s)
            leaf_panel(m,0,p-.059*X,p+v(.073,-.049,-.043*s),d,.041,plate,trim,METAL,.037)
    jewel(m,0,v(.451,.445),X,.039,GOLD)
    if silver:
        m.loft(0,STEEL,[(v(.302,.355),.081,.127),(v(.24,.501),.162,.209,SILVER),
                         (v(.24,.609),.141,.195,PALE)],24,METAL,smooth=3)
        leaf_panel(m,bridle,v(.411,1.059),nose+.057*X,unit(X+Y),.057,SILVER,GOLD,METAL,.047)


def flight_feather(m,bone,root,tip,width,normal,curve,palette,short=False):
    from wings import flight_feather as remex
    edge = unit(np.cross(tip-root,normal))
    face = unit(np.cross(edge,tip-root))
    remex(m,bone,root,tip,width,curve,palette,edge,face,short)
    # Barbs separate along the swept edge, with a second layer over the
    # shoulder. Taper into the vane where the flight feather narrows.
    barb = []
    for sign in SIDES:
        for i in range(4 if short else 8):
            t = .16+.65*i/(3 if short else 7)
            path = []
            for u in np.linspace(0,1,7):
                a = t+.127*u
                p = root+(tip-root)*a+curve*(4*a*(1-a))
                w = width*sin(a*3.14)**.78
                path.append(p+w*(sign*u*(.88 if sign>0 else 1.04)*edge+
                            (.24-.224*u+.063*sin(u*3.14))*face))
            barb.append(path)
    tracery(m,bone,barb,[.001,.002,.0026,.0023,.0018,.0012,.00035],
            (palette[3],palette[2],palette[4]),FUR,4)
    if not short:
        path = [root+t*(tip-root)+(curve+.021*face)*(4*t*(1-t)) for t in (0,.18,.41,.62,.81,.94)]
        cord(m,bone,palette[4],path,[.007,.007,.005,.004,.002,.0008],FUR,6,3)


def fire_feather(m, bone, a, end, normal, width, colours, curve, flame):
    """Swept barbs, asymmetric scorch notches and a hot rachis at each feather's centre."""
    along = unit(end-a)
    edge = unit(np.cross(along,normal))
    face = np.cross(edge,along)
    outer = np.linalg.norm(end-a) > .441
    phase = a[1]*87+a[2]*67+end[0]*52
    if flame:
        # Turn the flame towards the wind on the last third of each tongue.
        path = [a+(end-a)*t+curve*sin(t*tau)+edge*(width*.69*sin(t*tau*1.6)*t)
                for t in np.linspace(0,1,16)]
        for i,p in enumerate(path):
            t = i/15
            k = len(m.xyz)
            r = width*(.039+.52*(1-t)+.37*sin(t*tau*.5))*(1+.19*sin(phase+t*tau*2))
            for j in range(6):
                u = tau*j/6
                tint = colours[0 if j%3 == 0 else 1 if t > .71 else 2]
                m.point(bone,p+r*(cos(u)*edge-.34*sin(u)*face),tint,LIGHT)
            if i:
                m.join(k-6,6)
        if width>.009:
            # A bright inner fork breaks free of the broader outer flame.
            forks = [[p+edge*width*sign*(.39+.29*sin(.51*j+phase)+.44*(j/15)**2)
                      +width*.16*face+.024*(j/15)**3*along for j,p in enumerate(path)]
                     for sign in SIDES]
            tracery(m,bone,forks,.00047+width*.084*np.sin(np.linspace(.1,3.14,16)),
                    (colours[1],colours[2]),LIGHT)
        if m.name == 'phoenix' and sin(phase) > .63:
            p = path[11]+edge*width*1.24
            m.vane(bone,p,p+.042*along+.017*Y,.008,face,EDGE,PALE,LIGHT)
        return
    rows = 16 if outer else 9
    ribs = (-1,-.74,-.45,-.09,0,.09,.43,.69,1) if outer else (-1,-.59,-.085,0,.085,.59,1)
    colour_a,colour_b,colour_c = [colour(code) for code in colours]
    for sign in SIDES:
        for i in range(rows):
            t = i/(rows-1)
            p = a+(end-a)*t+curve*(4*t*(1-t))
            p += face*(width*.38*sin(t*3.14))+edge*width*.15*sin(phase+t*3.7)
            w = width*(.022+sin(t*tau*.5)**.77)*(1.09-.29*t)
            tint = ((1-2*t)*colour_a+2*t*colour_b) if t <= .5 else (
                (2-2*t)*colour_b+(2*t-1)*colour_c)
            k = len(m.xyz)
            for u in ribs[::sign]:
                notch = .21 if i%5 == 3 and abs(u) == 1 else 0
                height = (1-abs(u))*(.108+.084*sign)+(.086*sign if not u else 0)
                barb = w*(u*(1-notch)*(.91 if u>0 else 1.03)*edge+height*face+.36*abs(u)*along)
                idx = m.point(bone,p+barb,colour_c if u==0 else tint*(.89+.08*sin(i*7+u)),11)
                m.finish[idx] = (11,.5+.5*u,t)
            if i:
                for b in range(k,k+len(ribs)-1):
                    q = b-len(ribs)
                    m.tris.extend([(q,q+1,b),(q+1,b+1,b)])
    # Rib the visible web with swept, tapering filaments. Longer primaries
    # split near the edge; smaller breast feathers keep a single V-shaped barb.
    tufts = []
    for sign in SIDES:
        for i in range(7 if outer else 1):
            line = []
            root = .184+.102*i if outer else .44+.081*sin(phase)
            for u in np.linspace(0,1,8):
                t = root+u*(.154 if outer else .37)
                w = width*(.022+sin(t*tau*.5)**.77)*(1.09-.29*t)
                p = a+(end-a)*t+curve*4*t*(1-t)
                p += face*(width*.38*sin(t*3.14))+edge*width*.15*sin(phase+t*3.7)
                drift = .06*sin(phase+i*5+u*3.14)*u
                line.append(p+w*(edge*sign*u*(1+drift)+face*(.238-.216*u)
                             +.36*u*along))
            tufts.append(line)
    tracery(m,bone,tufts,.00032+width*(.033 if outer else .048)*np.sin(np.linspace(.42,3.14,8)),
            (colours[2],colours[1],colours[1]),FUR,4)


def breast_feathers(m,neck,high):
    """Interlock short, dark coverts under the long mantle of hot flight feathers."""
    stations = ((.17,1.008,.076),(.143,.952,.105),(.131,.902,.135),
                (.117,.843,.161),(.103,.788,.193),(.085,.729,.211),
                (.061,.668,.237),(.041,.594,.252),(.015,.517,.258),
                (-.012,.447,.225),(-.046,.382,.181),(-.079,.311,.139))
    for row,(x,y,r) in enumerate(stations[:-2]):
        x1,y1,r1 = stations[row+2]
        count = round(140*r)
        bone = neck if row<3 else blend(0,neck,.62) if row==3 else 0
        for i in range(count):
            a = (i+.49*row)*tau/count
            d = cos(a)*X+sin(a)*Z
            side = np.cross(d,Y)
            drift = .015*sin(i*3+.97*row)
            p = v(x,y)+r*d
            q = v(x1,y1+drift)+(r1+.023+drift)*d
            q += (.045*sin(a)+drift)*side+.024*cos(a)*X
            throat = cos(a)>.63 and row<6
            if high:
                palette = ('ba5a23','ffd39b','fff1ca') if throat else ('8b260e','eb7524','ffbf72')
            else:
                palette = ('97220f','ec550c','ffac1d') if throat else ('4f120a','9f1e0e','e34513')
            fire_feather(m,bone,p,q,d,.029+.005*sin(i*4.9),palette,.015*d,False)
            if throat and (i+row)%3==0:
                fire_feather(m,bone,p+.011*d,q+.013*d-.015*Y,d,.005,palette,.008*d,True)


def raptor(m,head,jaw,core,down,quill,pale):
    # The upper bill continues into a recurved cutting point. Follow the
    # culmen around the hooked tip, leaving the movable mandible in its socket.
    m.loft(head,'af6f39',[(v(.306,1.042),.048,.038),
           (v(.342,1.043),.047,.039,'d39a55'),
           (v(.379,1.039),.038,.033,'e4af63'),
           (v(.407,1.029),.03,.026,'db9950'),
           (v(.432,1.014),.018,.021,'ae6036'),
           (v(.443,.995),.011,.013,'743520'),
           (v(.445,.974),.006,.007,'48251c'),
           (v(.438,.957),.0008,.001,'301b17')],26,LEATHER,X-.64*Y,Z,smooth=4)
    m.loft(jaw,'854326',[(v(.274,1.005),.043,.032),(v(.338,.996),.037,.018),
                          (v(.386,.99),.024,.016,'c58442'), (v(.429,.993),.006,.005,'4d261c')],
           18,LEATHER,X,Z,smooth=3)
    for s in SIDES:
        n = s*Z
        p = v(.276,1.057,s*.078)
        lens(m,head,'421a10',p,n,.033,.021,.012,FUR)
        lens(m,head,SHADOW,p+.006*n,n,.024,.016,.009,CLOTH)
        lens(m,head,'cf7423',p+.013*n,n,.012,.011,.006,CLOTH)
        lens(m,head,'231412',p+.019*n+.003*X,n,.007,.007,.002,CLOTH)
        lens(m,head,IVORY,p+.021*n+v(.005,.004),n,.0018,.0018,.001,LIGHT)
        cord(m,head,core,[p+v(.042,.006,-.013*s),p+v(.016,.01,.009*s),
             p+v(-.017,.021,.012*s),p+v(-.049,.03),p+v(-.101,.086)],
             [.004,.01,.013,.017,.0008],FUR,11,4,quill)
        cord(m,head,down,[p+v(.024,-.006,.004*s),p+v(-.004,-.016,.005*s),
             p+v(-.027,-.011),p+v(-.081,-.008)],[.004,.006,.006,.001],FUR,9,4,pale)
        nostril = v(.361,1.051,.042*s)
        lens(m,head,'451e0f',nostril,n,.009,.005,.005,LEATHER)
        cord(m,head,'e2a766',[nostril-.011*X,nostril-.005*X+.006*Y,
             nostril+.004*X+.005*Y,nostril+.009*X],
             [.001,.0035,.0029,.0006],LEATHER,10,5,'ffd27e')
        cord(m,head,'491d13',[v(.305,1.009,.047*s),v(.352,1.001,.038*s),
             v(.401,.997,.022*s),v(.431,.993,.01*s)],
             [.002,.003,.0027,.00052],LEATHER,9,5)
        for side in SIDES:
            path = [p+n*(.016-.005*t*t)+.023*t*X+
                    (side*.013*(1-t*t)-.005*t)*Y for t in np.linspace(-1,1,18)]
            cord(m,head,'4c2117',path,.0018,FUR,8,2,'a54221')
        # Fine lanceolate feathers radiate from the cere into the hackles.
        for j in range(19):
            a = (j-9)*.113
            q = p+v(.014-.036*cos(a),.046*sin(a),.013*s)
            d = v(-.082,.071*sin(a),.016*s)
            cord(m,head,down if j%3 else core,[q,q+.37*d+.005*Y,
                 q+.76*d+.006*n,q+d+.009*sin(j*6)*Y],
                 [.002,.006,.003,.00033],FUR,8,5,quill)
        cord(m,head,'c88038',[v(.307,1.015,.043*s),v(.366,1.007,.033*s),
             v(.407,1.001,.018*s),v(.433,.996,.009*s)],[.008,.006,.004,.001],LEATHER,8,4,EDGE)
        for i in range(5):
            root = p+v(.017,-.022-.009*i,.001*s)
            m.vane(head,root,root+v(-.104,-.041,.018*s),.012,n,down,quill,FUR,.61)


def talons(m,toe,knee,foot,s):
    d = unit(foot-knee)
    for i in range(8):
        t = .26+i*.078
        radius = .034-.014*t
        band(m,toe,'ce8940',knee+(foot-knee)*t,d,radius,.0032,LEATHER,14)
    for i in (-1,0,1):
        joint = foot+v(.113-.032*abs(i),-.015,.062*i)
        nodes = [foot,foot*.72+joint*.28+.008*Y,foot*.38+joint*.62+.004*Y,joint]
        cord(m,toe,'b5763b',nodes,[.027,.023,.019,.016],LEATHER,14,4,'efbd6d')
        # Overlapping dorsal scutes taper towards the black keratin sheath.
        forward = unit(joint-foot)
        for k in range(8):
            p = sample(nodes,.22+.105*k)
            r = .024-.001*k
            m.loft(toe,'96562c',[(p+t*forward,.95*r*w,r*w,tint)
                   for t,w,tint in [(-.009,.94,'7f3f21'),(-.005,1.08,'bf793b'),
                                    (.004,1.14,'d89449'),(.007,1.06,'efb464')]],
                   14,LEATHER,forward,Y,smooth=2)
        claw = [joint-.007*forward,joint+.012*forward+.003*Y,
                joint+.028*forward-.001*Y,joint+.04*forward-.012*Y,
                joint+.045*forward-.026*Y,joint+.041*forward-.038*Y]
        cord(m,toe,'341f1b',claw,[.017,.016,.013,.009,.005,.00055],
             LEATHER,18,5,'775344')
        cord(m,toe,'956a44',[q+h*Y for q,h in zip(claw,(.015,.016,.014,.009,.003,0))],
             [.002,.0028,.002,.0016,.00072,.00028],LEATHER,7,5)
    cord(m,toe,'744727',[foot,foot+v(-.049,-.003,.009*s),foot+v(-.079,-.055)],
         [.021,.013,.0007],LEATHER,12,4)


def bark_plates(m,line,radii,joints,ancient):
    """Split bark into overlapping scales that ride the existing trunk and arm bones."""
    count = 17 if len(line)==5 else 10
    along = unit(line[1]-line[0])
    normal = unit(np.cross(along, X if abs(along[0])<.84 else Y))
    for j in range(len(line)-1):
        a,b = line[j],line[j+1]
        axis = unit(b-a)
        normal = unit(normal-axis*np.dot(normal,axis))
        across = np.cross(axis,normal)
        for i in range(count):
            theta = (i+.53*j)*tau/count
            u = cos(theta)*normal+sin(theta)*across
            tang = np.cross(axis,u)
            chip = sin(17*i+5*j)
            p = a+radii[j]*(.81*u+.13*tang)
            q = b+radii[j+1]*(1.11*u-.24*tang)+(.19+.23*chip)*(b-a)
            width = radii[j]*(3.88+.4*chip)/count
            body = ('493722','705635','594329','403122')[(i+2*j)%4]
            edge = '847254' if not ancient else '706035'
            bone = joints[j]
            leaf_panel(m,bone,p,q,u,width,body,edge,TIMBER,width*.38)
            mid = .53*p+.47*q+.48*width*u
            cord(m,bone,body,[p,mid,q-.24*width*tang,q+.09*(b-a)],
                 [.007,.25*width,.12*width,.0008],TIMBER,7,3,edge)
            if (i+j)%3 == 1:
                for k in range(3 if ancient else 1):
                    start = mid+.24*(k-1)*width*tang
                    end = start+width*(.63*u+.51*(k-1)*tang)-(.04+.029*k)*Y
                    cord(m,bone,'4d5221',[start,.5*(start+end)+.012*u,end],
                         [.008,.006,.0007],FUR,6,3,'86813b')


def branch(m, bone, path, radii, n, paint, joints, bark, outer, root, moss):
    """Twisted bark plates meet in dark radial fissures. Keep the root and finger pins."""
    mature = m.name == 'ancient-treant'
    size = max(radii)
    count = 3*n if size > .038 else 2*n
    steps = 5 if size > .038 else 4 if size > .019 else 3
    span = steps*(len(path)-1)
    origin = len(m.xyz)
    directions = []
    phase = path[-1][0]*31+path[0][1]*57
    for i in range(span+1):
        t = i/span
        p = sample(path,t)
        axis = unit(sample(path,min(1,t+.005))-sample(path,max(0,t-.005)))
        if not i:
            edge = X if abs(axis[0]) < .79 else Z
        edge = unit(edge-axis*np.dot(axis,edge))
        normal = np.cross(axis,edge)
        directions.append((edge,normal))
        radius = max(.0012,sample(radii,t))
        node = bone
        if joints:
            index, step = divmod(i,steps)
            node = joints[index]
            if step:
                nxt = joints[index+1]
                if isinstance(node,tuple):
                    node = blend(node[0],node[1],node[2]+(1-node[2])*step/steps)
                elif isinstance(nxt,tuple):
                    node = blend(nxt[0],nxt[1],nxt[2]*step/steps)
                else:
                    node = blend(node,nxt,step/steps)
        for j in range(count):
            theta = j*tau/count+.66*t+.074*sin(t*16+phase+j*.56)
            raised = .92+.11*cos(j*2.7+t*4)+.053*sin(t*19+phase+j*7.9)
            if j%4 == 0:
                raised *= .76
            d = cos(theta)*edge+sin(theta)*normal
            pigment = paint or (bark if j%4 == 0 else root if j%4 == 1 else outer)
            pigment = colour(pigment)*(.72+.21*sin(j*6.91+phase)+.17*raised)
            m.point(node,p+raised*radius*d,pigment,TIMBER)
        if i:
            m.join(origin+(i-1)*count,count)
    last = origin+span*count
    for i in range(1,count-1):
        m.tris.extend([(origin,origin+i+1,origin+i),(last,last+i,last+i+1)])
    # Strip bark follows the existing spiral of the bough, including the
    # animated bends around wrists and knees. Young bare twigs carry buds.
    if size>.020 or not mature:
        grid = np.asarray(m.xyz[origin:]).reshape(span+1,count,3)
        amount = (18 if mature else 21) if size>.038 else 12 if size>.020 else 10
        splits = []
        weights = []
        for i in range(amount):
            line = []
            offset = int((.12+.1*sin(i*8))*span)
            for t in np.linspace(0,1,11):
                u = offset+t*(span-offset)*.89
                k = int(u)
                a = count*i/amount+.45*sin(i*7+6*t)
                j = int(a%count)
                p = (1-u+k)*grid[k,j]+(u-k)*grid[k+1,j]
                d = unit(p-sample(path,u/span))
                q = p+size*d*(.04*sin(8*t+i*3)+.02)
                q[1] = max(.009,q[1])
                line.append(q)
                weights.append(origin+round(u)*count+j)
            splits.append(line)
        first = len(m.xyz)
        radii = .00045+min(.006,size*.107)*np.sin(np.linspace(.06,3.14,11))
        tracery(m,bone,splits,radii,(outer,bark,root,moss if mature else outer),TIMBER)
        if joints:
            for j,idx in enumerate(weights):
                a = first+5*j
                m.bones[a:a+5] = [m.bones[idx]]*5
                m.weights[a:a+5] = [m.weights[idx]]*5
    if m.joints[bone][0].startswith('Grip') and radii[-1] < .007:
        # Splintered tips grow out along the hooked branch fingers.
        direction = unit(path[-1]-path[-2])
        for j in range(4):
            normal = unit(X*cos(j*tau/4)+Z*sin(j*tau/4))
            root_pos = sample(path,.66)+.006*normal
            tip = path[-1]+.016*direction+.004*normal-.008*X
            cord(m,bone,outer,[root_pos,.5*(root_pos+tip)+.006*X+.005*normal,tip],
                 [.005,.004,.00039],TIMBER,8,5,root)
    if size < .014:
        return
    # Split strips and moss pads only where the wood is thick enough to carry them.
    for j in range(0,count,4):
        start = (j*7+1) % (span-2)
        runs = min(span-start,6)
        points = []
        for k in range(runs+1):
            idx = origin+(start+k)*count+(j+1)%count
            points.append(m.xyz[idx])
        pin = joints[round((start+.5*runs)/steps)] if joints else bone
        d = unit(points[0]-sample(path,start/span))
        width = min(size*.16,.016)
        if j%8 == 0:
            m.vane(pin,points[0],points[-1]+d*width,width,d,root,outer,TIMBER,1.3)
        if (j%8 or mature) and size > .029:
            p = points[runs//2]
            edge,normal = directions[start+runs//2]
            for k in range(4):
                q = p+width*(sin(4*k)*edge+cos(4*k)*normal)
                m.vane(pin,q-width*d,q+width*(1.9*d+.49*Y),
                       width*.76,Y,moss,'858948' if mature else '8b7439',12,.66)


def foliage(m, bone, p, count, radius, seed, ancient):
    """Thin red petioles carry lobed green blades in layered sprays."""
    if not ancient:
        count += 11
    for j in range(count):
        angle = 2.4*j+seed
        d = v(cos(angle),0,sin(angle))
        t = (j+.5)/count
        a = p+.022*d+radius*.17*t*Y
        b = p+radius*((.43+.75*t)*d+(.54-.83*t+.31*sin(j*5))*Y)
        if not ancient:
            b += d*.019
        start = a+.18*(b-a)
        m.tube(bone,'8b6743',p,start,.0028,.0014,12,TIMBER)
        side = np.cross(Y,d)+Y*.32*sin(4*j)
        width = radius*(.234+.083*cos(j*7))
        tone = ('839642','586816','6e7429','a9a947','304617')[j%5] if ancient else (
                '919531','6c6d14','829032','827923','545f19')[j%5]
        # Two opposing lobes and an extended central tip.
        origin = len(m.xyz)
        for i,(u,r) in enumerate(((0,.05),(.17,.61),(.27,.96),(.35,.68),
                                  (.52,1.22),(.64,.42),(.76,.52),(.88,.24),(1,.011))):
            centre = start+u*(b-start)+.23*radius*sin(u*tau*.5)*Y
            k = len(m.xyz)
            for h in (-1,-.28,0,.28,1):
                q = centre+side*width*r*h+(1-abs(h))*width*r*.33*Y
                pigment = 'b7ad51' if h == 0 else tone if h > 0 else '526522'
                m.point(bone,q,pigment,12)
            if i:
                for k2 in range(k,k+4):
                    m.tris.extend([(k2-5,k2-4,k2),(k2-4,k2+1,k2)])
        grid = np.array(m.xyz[origin:]).reshape(9,5,3)
        tracery(m,bone,[grid[:,2]],np.linspace(.0017,.00033,9),
                ('adb954' if ancient else 'c7b458',),12,4)
        for s in SIDES:
            for k in (1,3):
                a,c = grid[k,2],grid[k+1,2+s*2]
                m.vane(bone,a,c,.002,Y,'c4ba67',tone,12,.53)


def knot(m,crown,eye,s,bark,root):
    # Concentric growth rings stop short of an uneven, recessed knot.
    n = unit(X+.46*s*Z)
    edge = unit(np.cross(n,Y))
    for k in range(4):
        path = []
        for i in range(29):
            a = i*tau/28
            w = .016+.006*k+.003*sin(4*a)
            h = .023+.008*k+.002*cos(3*a)
            p = eye+edge*w*cos(a)+Y*h*sin(a)+n*(.015+.003*sin(7*a+s)-.002*k)
            path.append(p)
        cord(m,crown,bark if k%2 else root,path,.0048,TIMBER,7,1,'98704b')
    lens(m,crown,'1d1811',eye+.009*n,n,.016,.026,.004,TIMBER)
