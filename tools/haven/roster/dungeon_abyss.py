"""Close battle anatomy for floating eyes and walking shadows."""
from math import cos, sin, tau

import numpy as np

from roster.dungeon_fine import (BONE, EDGE, INK, IRIS, MOUTH, PLATE, POLISH, SCALES,
                                SKIN, SLATE, VIOLET, cabochon, cord, leaf, muscle)
from skin import CLOTH, FUR, LIGHT, METAL, PALE, SIDES, X, Y, Z, curved_sections, unit, v


def cornea(m, joint, c, size, elite):
    """Convex cornea and vertical pupil under the overhanging brow."""
    n = 192 if size == 1 else 36
    tip = m.point(joint,c,INK,LIGHT)
    start = len(m.xyz)
    for k,(ry,rz,depth,paint) in enumerate((
            (.064,.009,.003,INK),(.076,.014,.006,'160d19'),
            (.078,.018,.007,'ecafff'),(.079,.021,.008,'b93de7'),
            (.081,.028,.009,'a929c3'),(.084,.035,.01,'ce61fd'),
            (.086,.046,.012,'ae52c9'),(.088,.054,.014,'ae3eed'),
            (.09,.064,.016,'8a21bf'),(.092,.074,.019,'9b46b6'),
            (.095,.081,.022,'701b94' if elite else '7b34ae'),
            (.098,.085,.025,'370d46'),(.099,.092,.028,'240e2a'),
            (.104,.126,.041,'471a3d'),(.113,.149,.055,'39112a'),
            (.123,.177,.081,'280f20'),(.131,.212,.114,'140d16'))):
        for i in range(n):
            a = -tau*i/n
            y,z = ry*cos(a),rz*sin(a)
            pos = v(-depth,y,z)
            j = m.point(joint,c+size*pos,paint,LIGHT)
            if 2<=k<=10:
                # The outer fibres fan away from the long pupil, each with a
                # slightly different radial band of contraction.
                wave = .59+.28*sin(a*39+.18*k)+.16*cos(a*61-.33*k)
                m.colours[j] *= wave*(.94-3.1*y)
            elif k>12:
                m.colours[j] *= .64+.35*cos(9*a+.69*k)**12
            if k == 0:
                m.tris.append((tip,start+(i+1)%n,start+i))
        if k:
            m.join(start+n*(k-1),n)
    m.oval(joint, PALE,c+size*v(-.009,.041,.025),size*v(.005,.009,.006),12,LIGHT)
    m.oval(joint,'c49fe4',c+size*v(-.008,.033,.016),size*v(.003,.003,.003),10,LIGHT)
    if size==1:
        # Fine radial iris fibres lie against the same convex sections as
        # the pupil. The bright fibres stop short of the pigmented limbus.
        surface = np.asarray(m.xyz[start:start+n*17]).reshape(17,n,3)
        for i in range(0,n):
            last = 9+int(2*cos(i*4.31))
            line = []
            for k in range(2,last+1):
                j = i+.66*sin(.71*k+2.72*i)
                u = int(np.floor(j))
                q = surface[k,u%n]*(1-j%1)+surface[k,(u+1)%n]*(j%1)
                line.append(q+.00031*X)
            radii = [.00036+.00063*sin(tau*.5*k/(len(line)-1)) for k in range(len(line))]
            cord(m,joint,line,radii,'702283' if i%3 else 'cc75ee',LIGHT,6,
                 'ac56c4' if i%2 else '4d165c',steps=2)
        # Thin, branching blood vessels at the two exposed corners.
        for s in SIDES:
            for j in range(17):
                k = s*(n//4+j-8)
                line = [surface[r,(k+round(2*sin(j*4+r*2)))%n]+.001*X
                        for r in range(12,17)]
                cord(m,joint,line,[.00042,.001,.0013,.002,.003],'713351',SKIN,7,MOUTH)
                cord(m,joint,[line[2],surface[13,(k+2)%n],surface[12,(k+5)%n]],
                     [.001,.00077,.00029],'813650',SKIN,6,MOUTH)


def carapace(m, head, p, plate, elite):
    cornea(m,head,p+v(.413,.045),1,elite)
    for s in SIDES:
        side=s*Z
        for sign in SIDES:
            path=[p+v(.381,.045+sign*.105),p+v(.37,.05+sign*.104,.056*s),
                  p+v(.349,.059+sign*.093,.111*s),p+v(.33,.066+sign*.058,.163*s),
                  p+v(.297,.072+sign*.028,.199*s),p+v(.264,.077,.226*s)]
            cord(m,head,path,[.011,.012,.014,.019,.021,.012],'582743',SKIN,14,'855870')
            for i in range(3):
                seam=[q+v(-.011,.018*sign,.009*s)*(i+1) for q in path]
                cord(m,head,seam,[.006,.009,.011,.014,.011,.007],
                     '32122c' if i%2 else '583047',SKIN,11)
        # Lateral skin tears into small warts against the harder shell.
        for i in range(7):
            a=p+v(.313+.012*sin(i*3),-.035+.025*i,(.185+.022*cos(i*4))*s)
            r=.008+.006*cos(i*1.63)
            muscle(m,head,a-.009*X,a+.008*X,r,r,'713550',SKIN)
        # Cheek plates below the brow are shorter toward the front of the eye.
        for j in range(7):
            theta=.671+.36*j
            d=cos(theta)*X+sin(theta)*side
            cross=np.cross(d,Y)
            for k in range(3):
                a=p+(.279-.061*k)*Y+(.166+.053*k)*d
                b=p+(.046-.103*k+.091*max(0,d[0]))*Y+(.362+.011*k)*d
                b+=.058*cross*s*(k%2)
                if j==0 and k>0:
                    continue
                leaf(m,head,a,b,.124,d,plate,EDGE if not elite else SLATE,POLISH,.67,True)
                cord(m,head,[a,.61*a+.39*b+.071*d,.34*a+.66*b+.085*d,b],
                     [.006,.009,.006,.003],plate,POLISH,8,EDGE)
                if elite:
                    cord(m,head,[a,.5*(a+b)+.071*d,b],
                         [.004,.006,.002],VIOLET,LIGHT,7,IRIS)
    for j in range(9):
        a=p+v(.206,.272,.038*(j-4))
        b=p+v(.336,.196,.059*(j-4))
        leaf(m,head,a,b,.043,Y,plate,EDGE,POLISH,.57,True)


def maw(m, head, jaw, p, elite):
    for s in SIDES:
        upper=[p+v(.352,-.121),p+v(.336,-.116,.079*s),p+v(.302,-.137,.144*s),
               p+v(.253,-.157,.206*s),p+v(.206,-.184,.252*s)]
        lower=[p+v(.343,-.219),p+v(.331,-.221,.084*s),p+v(.297,-.21,.154*s),
               p+v(.244,-.187,.209*s),p+v(.206,-.184,.252*s)]
        for bone,path in ((head,upper),(jaw,lower)):
            cord(m,bone,path,[.014,.015,.017,.021,.013],'865873',SKIN,14,'4e2840')
            for j in range(4):
                t=j*.196
                a=(1-t)*path[0]+t*path[3]
                b=(1-t)*path[1]+t*path[4]
                cord(m,bone,[a,b,b+v(-.074,-.105,.075*s)],[.004,.012,.007],'553046',SKIN,8)
        # Needle teeth lean into the opposing row, interleaved at the midline.
        for j in range(9):
            a=p+v(.349-.0015*j*j,-.132-.0007*j*j,s*(.014+.025*j))
            b=a+v(-.004,-.086+.00054*j*j,-.011*s)
            width=.009+.0015*sin(j*2.08)
            length=.042+.011*cos(2.3*j)+.012*elite
            muscle(m,head,a+.014*Y,a-.011*Y,.012,.013,'753753',SKIN,n=9)
            muscle(m,jaw,b-.012*Y,b+.008*Y,.011,.012,'633148',SKIN,n=9)
            for bone,base,d,h in ((head,a,-1,length),(jaw,b,1,.031+.007*sin(j*3.47))):
                cord(m,bone,[base-.007*d*Y,base+.003*X,base+v(.006,h*.39*d),
                     base+v(.003,h*.77*d,.002*s),base+v(-.005,h*d,-.003*s)],
                     width*np.array([1.13,1,.72,.36,.069]),'9d7158',SKIN,10,'eed8ae')
            if elite:
                q=a+v(-.017,.002,.013*s)
                cord(m,head,[q,q+v(.005,-.026),q+v(.001,-.054+.013*sin(j))],
                     [.008,.006,.001],BONE,SKIN,7)


def stalk(m, joint, a, b, d, plate, elite):
    # Curl a thin tendon around each stalk and overlap it with the ocular hood.
    across=np.cross(d,Y)
    for s in SIDES:
        path=[a+.037*s*across,.77*a+.23*b-.035*d+.026*s*across,
              .5*(a+b)+.059*Y-.063*d+.026*s*across,b-.106*d-.008*Y+.018*s*across,
              b-.052*d+.019*Y+.019*s*across,b+.026*s*across]
        cord(m,joint,path,[.014,.008,.006,.008,.008,.012],'764867',SKIN,8)
        eye=b+v(.05,.002,.004*s)
        cord(m,joint,[eye+.023*Y,eye+v(-.016,.031,.034*s),
             eye+v(-.046,.026,.056*s),eye+v(-.076,.007,.051*s)],
             [.009,.014,.012,.006],plate,POLISH,9,SLATE)
        leaf(m,joint,b+v(-.067,.01),b+v(.059,.026,.042*s),.052,Y,plate,EDGE,POLISH,.51,True)
    m.oval(joint,plate,b,(.056,.042,.054),12,POLISH)
    cornea(m,joint,b+.072*X,.228,elite)
    # Socket lips partially hood the smaller eyes. Interrupt the top line
    # with a ridge of chitin rather than leaving a bare luminous hemisphere.
    for sign in SIDES:
        for k in range(3):
            path = []
            radii = []
            for j in range(19):
                t = (j-9)/9
                p = b+v(.062-.023*t*t-.006*k,
                        .004+sign*(.023+.005*k)*(1-.65*t*t),.047*t)
                path.append(p)
                radii.append(.0012+.0033*(1-t*t))
            cord(m,joint,path,radii,SLATE if k!=1 else plate,POLISH,8,INK,steps=1)
    for j in range(5):
        on = a+(b-a)*(.29+j*.029)-d*(.046+j*.004)+Y*(.013+.004*j)
        axis = unit(b-a+.063*Y)
        m.loft(joint,plate,[(on+t*axis,r,r,c) for t,r,c in
               ((-.004,.026,INK),(-.001,.031,plate),(.001,.032,SLATE),(.005,.027,plate))],
               16,SCALES,axis,across)


def tendril(m, joint, path, out, elite, i):
    # Longitudinal folds converge on the point. Small raised tubercles
    # separate the fleshy root of each tendril from its neighbours.
    across=np.cross(out,Y)
    radii=[.073,.059,.041,.031,.025,.016,.009,.001]
    # Stagger the paired suckers over the two free flanks. Follow the
    # original tendril's curved sections and narrow the cups toward the tip.
    rings = curved_sections([(p,r,r) for p,r in zip(path,radii)],3,INK)
    steps = 11 if elite else 20
    for s in SIDES:
        for j in range(steps):
            t = 1.7+(j+.21*s)*15.9/steps
            k = int(t)
            center,r,_ = [(1-t%1)*a+t%1*b for a,b in zip(rings[k][:3],rings[k+1][:3])]
            axis = unit(rings[k+1][0]-rings[k][0])
            radial = unit(out-np.dot(axis,out)*axis)
            normal = unit(.54*radial+s*np.cross(axis,radial))
            q = center+.91*r*normal
            w = min(.0125 if elite else .0096,.33*r)
            m.loft(joint,SLATE,[(q+h*w*normal,w*width,.89*w*width,c) for h,width,c in (
                   (-.48,.61,'3c263c'),(-.11,.82,'5d3d5a'),(.16,.76,'6c4457'),
                   (.43,.96,'784a65'),(.58,1,'93647c'),(.64,.86,'a87588'),
                   (.57,.62,'6d415e'),(.39,.53,MOUTH),(.25,.32,INK))],
                   14,SKIN,normal,axis)
    for j in (-1,0,1):
        vein=[p+r*(.79*out+.51*j*across) for p,r in zip(path,radii)]
        cord(m,joint,vein,[.014,.011,.008,.006,.004,.003,.002,.0005],
             '6f4863' if j else '382437',SKIN,7,'382339',steps=2)
    for j in range(4):
        t=.19*j+.1
        a=(1-t)*path[0]+t*path[1]+(.068-.009*t)*out
        m.oval(joint,'885876',a,(.009,.011,.009),9,SKIN)
    if elite and i%2:
        cord(m,joint,[path[0],path[1]+.038*across,path[2]+.057*across,
             path[3]-.086*across,path[4]+.072*out,path[5]-.079*Y],
             [.024,.017,.015,.012,.007,.001],'352235',SKIN,9,'56394a')


def smoke(m,bone,path,thickness,phase,locks):
    """Split the wake off the main strand, with a second, slower rolling wave.

    The flattened strands start inside their parent and open out near the
    tip. A half turn exposes their brighter edges as they curl back under.
    """
    from roster.dungeon_fine import sweep_frames
    radii = [thickness*(1-.91*i/(len(path)-1)) for i in range(len(path))]
    rings = curved_sections([(p,r,r) for p,r in zip(path,radii)],4,INK)
    frames = list(sweep_frames([r[0] for r in rings]))
    for j in range(locks):
        ribbon = []
        width = []
        theta = j*tau/locks+.56*phase
        for i,(p,u,w) in enumerate(frames):
            t = i/(len(frames)-1)
            a = theta+t*(1.63+.8*sin(phase+j))+.34*sin(11*t+phase)
            d = cos(a)*u+sin(a)*w
            drift = .72+.97*t+.22*cos(t*13+2*phase)
            q = p+thickness*drift*d+.013*t*Y*sin(18*t+j)
            ribbon.append(q)
            width.append((thickness*(.031+.37*(1-t)**.65),thickness*(.014+.119*(1-t))))
        cord(m,bone,ribbon,width,('464157','69647b','423c51','58526f')[j%4],
             FUR,10,'242033',steps=1)


def fascia(m,joint,a,b,s,upper):
    # Muscle fibres twist around the elbow and narrow into the extensor
    # tendons. A few fissures let the light of the heart through the skin.
    axis = unit(b-a)
    lateral = unit(Z*s-axis*np.dot(axis,Z*s))
    front = np.cross(axis,lateral)
    for j in range(19):
        path, widths = [],[]
        phase = tau*j/19
        for i in range(15):
            t = i/14
            angle = phase+(.68 if upper else -.93)*t+.067*cos(t*12+j)
            normal = cos(angle)*lateral+sin(angle)*front
            swell = sin(t*tau*.5)**.77
            radius = np.interp(t,[0,.15,.31,.52,.78,1],
                      [.056,.087,.08,.072,.062,.032] if upper else [.037,.061,.068,.064,.05,.024])
            path.append(a+t*(b-a)+radius*normal)
            widths.append((.0016+.0097*swell,.0013+.0061*swell))
        cord(m,joint,path,widths,('4c465a','676581','4f4a61','52506a')[j%4],SKIN,10,PLATE)
        if j%4==1:
            line = [p+.005*unit(np.cross(np.cross(axis,p-a),axis))
                    for p in path[1:-1]]
            cord(m,joint,line,[.0007+.0016*sin(i*tau/24) for i in range(13)],
                 VIOLET,LIGHT,7,SLATE,steps=2)


def torso(m,chest,head,p,elite):
    # A narrow, polished blank mask. Keep the front uninterrupted from
    # the chin to the crown, with the tendon roots behind the ear line.
    start=len(m.xyz)
    m.loft(head,'66738d',[(p+v(.097,-.139),.006,.006,PLATE),
           (p+v(.063,-.108),.041,.039,SLATE),(p+v(.043,-.071),.068,.057,'494762'),
           (p+v(.019,-.029),.096,.076,'48455b'),(p+v(.002,.012),.108,.081),
           (p+v(-.009,.043),.105,.078,'8993ab'),
           (p+v(-.026,.074),.086,.069,'989db6'),(p+v(-.043,.098),.055,.049,SLATE),
           (p+v(-.048,.107),.018,.021,PLATE)],60,METAL,smooth=5)
    # One uninterrupted, eyeless surface. A recessed diagonal fold and
    # tapering cuticle catch the rim light along the edge of the mask.
    pts=np.array(m.xyz[start:])
    dye=np.array(m.colours[start:])
    x,y,z=(pts-p).T
    vline=y+.042-abs(z)*.86
    fold=np.exp(-(vline/.014)**2)*np.clip(x/.072,0,1)
    pts[:,0]-=.009*fold
    dye*= (1-.43*fold)[:,None]
    m.xyz[start:]=list(pts)
    m.colours[start:]=list(dye)
    # A returned rim around the smooth mask exposes a layered cuticle
    # over the temples. No sockets or mouth on this eyeless creature.
    surface = pts.reshape(-1,60,3)
    for s in SIDES:
        for j in range(12):
            line = []
            widths = []
            for row in range(2,40):
                t = row/40
                col = s*(6+j*.92+2.17*cos(4.5*t+j*.17))
                k = int(np.floor(col))
                q = surface[row,k%60]*(1-col%1)+surface[row,(k+1)%60]*(col%1)
                line.append(q+.0006*unit(q-p))
                widths.append(.00053+(.0015+.001*sin(2*j))*sin(t*tau*.5))
            cord(m,head,line,widths,SLATE if j%4 else PLATE,METAL,9,'8c8fa1',steps=1)
    # The glowing core sits behind thin septa, recessed below the sternum.
    core = v(.104,.963)
    for j in range(22):
        a = tau*j/22
        d = unit(Y*cos(a)+Z*sin(a)*.56)
        r = .045+.036*abs(cos(a))
        path = [core+X*x+d*h*r for h,x in
                ((-.08,.021),(.15,.024),(.46,.021),(.71,.017),(.94,.009),(1.24,-.014))]
        cord(m,chest,path,[.001,.0035,.004,.005,.003,.001],
             'd8a4ff' if j%3 else VIOLET,LIGHT,10,INK)
    for i in range(13):
        t=tau*i/13
        d=cos(t)*Y+sin(t)*Z
        a=p-.047*X+.078*d
        cord(m,head,[a,a-.057*X+.013*d,a-.118*X+.031*d,a-.213*X-.068*Y+.058*d],
             [.009,.018,.012,.001],SLATE,SKIN,9,PLATE)
        wave=.043*cos(4.29*i)
        path=[a,a-.07*X+.013*d,a-.137*X+.032*d+wave*Y,
              a-.211*X+.051*d,a-.303*X+.105*d+wave*Z,
              a-.381*X+.137*d+.042*Y,a-.478*X+.156*d+.096*Y+wave*Z]
        cord(m,head,path,[.007,.014,.014,.012,.009,.006,.0007],
             '9c9bb3' if elite else SLATE,SKIN,12,INK)
        cord(m,head,[q+.009*d for q in path[:-1]],[.001,.003,.004,.004,.002,.00035],
             PLATE,FUR,8,SLATE)
    for s in SIDES:
        side=s*Z
        muscle(m,chest,v(-.121,.923,.107*s),v(.028,1.139,.041*s),
               .047,.057,'555268',SKIN)
        for j in range(6):
            a=v(.014+.017*j,.712+.048*j)
            b=v(-.093,.775+.053*j,s*(.108+.022*j))
            mid=.52*a+.48*b+v(.051,-.015)
            edge=.19*a+.81*b+.029*X
            # Distinct bone arches interleaved with elastic intercostal fibres.
            rib = [a,mid,edge,b,b-.063*X]
            for k in range(7):
                theta = (k-3)*.51
                d = Y*sin(theta)+unit(X+side)*cos(theta)
                line = [q+d*r for q,r in zip(rib,(.009,.02,.021,.017,.006))]
                cord(m,chest,line,[.001,.0035,.004,.0028,.0006],
                     INK if elite else SLATE,POLISH if elite else SKIN,10,
                     '5f5778' if elite else '86849c',steps=4)
            if j<5:
                for k in range(5):
                    f = k/5
                    p0 = mid+f*(edge-mid)
                    line = [p0,p0+v(.003,.019,.008*s),p0+v(.006,.039,.018*s),
                            p0+v(.008,.054,.024*s)]
                    cord(m,chest,line,[.005,.003,.004,.003],PLATE,SKIN,8,SLATE)
            cord(m,chest,[a-.018*Y,mid-.016*Y,edge-.021*Y,b-.012*Y],
                 [.006,.014,.013,.008],'332d4b',SKIN,12)
            cord(m,chest,[a+.014*Y,mid+.014*Y,edge+.014*Y,b+.013*Y],
                 [.004,.006,.004,.002],VIOLET,LIGHT,9,PLATE)
            if elite:
                leaf(m,chest,a,b+v(-.141,.089,.066*s),.062,X+side,PLATE,SLATE,POLISH,.94,True)
        for j in range(4):
            a=v(.015,.683,.009*s)
            b=v(-.114,.948,.144*s)
            cord(m,chest,[a-.011*j*X,a+v(-.013,-.089,.028*s),a+v(-.086,-.14,.074*s),
                 b+v(-.038*j,-.214,.073*s),b+v(-.04*j,-.018,.133*s)],
                 [.011,.014,.019,.016,.007],'40394d',SKIN,9,SLATE)
        for j in range(5):
            a=v(.113,.961)
            b=v(.11,.888+.031*j,.044*s)
            cord(m,chest,[a,b,.6*b+.4*v(-.014,.831+.065*j,.191*s)],
                 [.009,.005,.0005],IRIS,LIGHT,8,VIOLET)
        for j in range(4):
            a=v(-.135-.017*j,.973-.057*j,.123*s)
            path=[a,a+v(-.127,.053,.069*s),a+v(-.233,-.133,.118*s),
                  a+v(-.353,-.231,.043*s),a+v(-.294,-.371,.077*s),
                  a+v(-.164,-.497,.151*s),a+v(-.231,-.612+.157*cos(j),.197*s)]
            cord(m,chest,path,[.039,.044,.036,.023,.019,.009,.001] if elite else
                 [.019,.016,.013,.011,.008,.004,.001],INK,FUR,11,SLATE)


def arm(m,upper,fore,hand,root,elbow,wrist,s,elite):
    side=Z*s
    fascia(m,upper,root,elbow,s,True)
    fascia(m,fore,elbow,wrist,s,False)
    muscle(m,upper,root+.079*Y,elbow-.027*Y,.069,.077,'545066',SKIN,n=21)
    muscle(m,upper,root+.079*Y,root-.108*Y,.087,.089,SLATE,SKIN,n=21)
    muscle(m,fore,elbow+.033*Y,wrist-.033*Y,.071,.061,PLATE,SKIN,n=18)
    for i in range(4):
        a=root+v(.062-.039*i,.046,.039*s)
        b=elbow+v(.058-.037*i,-.023,.033*s)
        c=wrist+v(.052-.032*i,-.038,.046*s)
        cord(m,upper,[a,.64*a+.36*b+.057*side,.36*a+.64*b+.042*side,b],
             [.017,.019,.017,.009],SLATE,SKIN,11,INK)
        cord(m,fore,[b,.74*b+.26*c+.047*side,.44*b+.56*c+.029*side,c],
             [.013,.021,.019,.006],SLATE,SKIN,11,INK)
        cord(m,fore,[b+.017*side,.65*b+.35*c+.073*side,c+.017*side],
             [.002,.004,.001],VIOLET,LIGHT,7,IRIS)
        if elite:
            leaf(m,upper,a-.053*Y,a+v(-.117-.04*i,.144-.061*i,.103*s),
                 .071,Y+side,PLATE,SLATE,POLISH,.52,True)
            leaf(m,fore,b-.112*Y,b+v(-.114,.109-.056*i,.103*s),
                 .062,side,INK,SLATE,POLISH,.73,True)
        else:
            q=wrist+v(.061-.028*i,-.043,.031*(i-2))
            r=q+v(.114-.019*i,-.093)
            cord(m,hand,[q+.062*Y,q,.5*(q+r)+.014*X,r],
                 [.017,.023,.021,.014],PLATE,SKIN,11,SLATE)
            muscle(m,hand,r+.023*Y,r-.022*Y,.018,.017,SLATE,SKIN,n=14)
            cord(m,hand,[r+.011*Y,r+v(.008,-.026),r+v(.009,-.071,.009*s),
                 r+v(-.004,-.103,.014*s),r+v(-.032,-.13,.019*s)],
                 [.016,.015,.011,.007,.0008],SLATE,POLISH,14,INK)
            cord(m,hand,[q+.016*X,q+.038*X-.013*Y,r+.018*X,r+v(.023,-.031)],
                 [.002,.004,.003,.0004],PLATE,SKIN,8,SLATE)
    if elite:
        d=unit(v(cos(-.91),sin(-.91)))
        u=np.cross(Z,d)
        tip=wrist+.294*d-.214*u
        path=[wrist-.093*d,wrist+.065*d,wrist+.168*d-.019*u,
              wrist+.248*d-.066*u,wrist+.289*d-.138*u,tip]
        cord(m,hand,path,[(.069,.054),(.086,.048),(.064,.039),(.041,.026),(.022,.014),(.003,.002)],
             INK,POLISH,20,PLATE,u)
        for j in range(4):
            q=[p+side*(.048-.008*k)+(.014*j-.025)*u for k,p in enumerate(path[:-1])]
            cord(m,hand,q,[.007,.011,.008,.005,.002],SLATE,POLISH,8,INK)
            a=wrist+v(.043-.029*j,.055,.047*s)
            cord(m,hand,[a,q[1],q[2],q[3],tip], [.012,.017,.011,.004,.00045],
                 PLATE,POLISH,10,SLATE)
    else:
        muscle(m,hand,wrist+.06*Y,wrist+v(.037,-.09),.068,.062,PLATE,SKIN,n=20)
        cord(m,hand,[wrist,wrist+v(.066,-.071,.029*s),wrist+v(.103,-.126,.074*s),
             wrist+v(.114,-.179,.053*s)], [.026,.021,.013,.001],PLATE,SKIN,10,SLATE)


def leg(m,thigh,shin,hip,knee,foot,s,elite):
    side=Z*s
    muscle(m,thigh,hip+.079*Y,knee-.033*Y,.089,.081,PLATE,FUR,n=21)
    muscle(m,shin,knee+.061*Y,foot-.031*Y,.053,.051,INK,FUR,n=18)
    for j in range(7):
        a=hip+v(.032*j-.113,-.013*j,.061*s)
        b=knee+v(-.219+.077*sin(2*j),.051+.047*cos(j),.061*s)
        c=foot+v(-.14-.054*sin(j),.037+.032*cos(j),.043*s)
        path=[a,a+v(-.079,-.091,.066*s),b,b+v(-.04,-.071,.066*s),
              b+v(.071,-.116,.064*s),c+.087*Y,c]
        smoke(m,thigh,path,.042 if elite else .027,j*s,7 if elite else 10)
        cord(m,thigh,path,[.038,.042,.034,.027,.014,.01,.001] if elite else
             [.024,.028,.022,.017,.009,.005,.001],INK,FUR,10,'484454')
        a=knee+v(.027*j-.094,-.046,.03*s)
        cord(m,shin,[a,a+v(-.089,-.041,.033*s),a+v(-.082,-.098,.041*s),
             a+v(-.044,-.177+.031*sin(j),.013*s)], [.022,.017,.009,.001],PLATE,SKIN,9,INK)
    for j in range(-2,3):
        q=foot+v(.172-.017*abs(j),-.057,.031*j)
        a=foot+v(.061,-.026,.018*j)
        cord(m,shin,[a,.5*(a+q)+.019*Y,q+.017*Y,q+.039*X],
             [.019,.017,.013,.001],SLATE,SKIN,9,INK)
