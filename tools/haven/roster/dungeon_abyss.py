"""Close battle anatomy for floating eyes and walking shadows."""
from math import cos, sin, tau

import numpy as np

from roster.dungeon_fine import (BONE, EDGE, INK, IRIS, MOUTH, PLATE, POLISH, SCALES,
                                SKIN, SLATE, VIOLET, cabochon, cord, leaf, muscle)
from skin import CLOTH, FUR, LIGHT, METAL, PALE, SIDES, X, Y, Z, unit, v


def cornea(m, joint, c, size, elite):
    """Convex cornea and vertical pupil under the overhanging brow."""
    n = 96 if size == 1 else 28
    tip = m.point(joint,c,INK,LIGHT)
    start = len(m.xyz)
    for k,(ry,rz,depth,paint) in enumerate((
            (.066,.012,.008,INK),(.078,.016,.011,'160d19'),
            (.082,.019,.012,'df90f9'),(.088,.044,.015,'ae52c9'),
            (.095,.076,.022,'8622a1' if elite else '9b50c6'),
            (.101,.087,.026,'351137'),(.104,.126,.041,'4a2345'),
            (.131,.212,.114,'201327'))):
        for i in range(n):
            a = -tau*i/n
            pos = v(-depth,ry*cos(a),rz*sin(a))
            j = m.point(joint,c+size*pos,paint,LIGHT)
            if 2<=k<=4:
                m.colours[j] *= .79+.17*sin(a*22)+.19*cos(a*37)
            if k == 0:
                m.tris.append((tip,start+(i+1)%n,start+i))
        if k:
            m.join(start+n*(k-1),n)
    m.oval(joint, PALE,c+size*v(-.01,.047,.03),size*v(.007,.012,.009),10,LIGHT)


def carapace(m, head, p, plate, elite):
    cornea(m,head,p+v(.413,.045),1,elite)
    for s in SIDES:
        side=s*Z
        for sign in SIDES:
            path=[p+v(.381,.045+sign*.136),p+v(.36,.045+sign*.114,.077*s),
                  p+v(.318,.045+sign*.084,.157*s),p+v(.266,.05,.22*s)]
            cord(m,head,path,[.014,.016,.024,.021],'5c354b',SKIN,14,'7c4c6a')
            path=[q+v(-.009,.017*sign,.011*s) for q in path]
            cord(m,head,path,[.008,.013,.01,.015],'43273c',SKIN)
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
            muscle(m,head,a+.014*Y,a-.011*Y,.012,.013,'753753',SKIN,n=9)
            muscle(m,jaw,b-.012*Y,b+.008*Y,.011,.012,'633148',SKIN,n=9)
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


def tendril(m, joint, path, out, elite, i):
    # Longitudinal folds converge on the point. Small raised tubercles
    # separate the fleshy root of each tendril from its neighbours.
    across=np.cross(out,Y)
    radii=[.073,.059,.041,.031,.025,.016,.009,.001]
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


def torso(m,chest,head,p,elite):
    # A narrow, polished blank mask. Keep the front uninterrupted from
    # the chin to the crown, with the tendon roots behind the ear line.
    m.loft(head,'66738d',[(p+v(.093,-.126),.011,.012,PLATE),
           (p+v(.057,-.098),.054,.056,SLATE),(p+v(.032,-.057),.086,.072,'494762'),
           (p+v(.005,-.009),.112,.089),(p+v(-.009,.038),.112,.086,'8993ab'),
           (p+v(-.025,.074),.088,.076,'989db6'),(p+v(-.043,.098),.055,.052,SLATE),
           (p+v(-.048,.107),.018,.021,PLATE)],34,METAL,smooth=4)
    for i in range(13):
        t=tau*i/13
        d=cos(t)*Y+sin(t)*Z
        a=p-.047*X+.078*d
        cord(m,head,[a,a-.057*X+.013*d,a-.118*X+.031*d,a-.213*X-.068*Y+.058*d],
             [.009,.018,.012,.001],SLATE,SKIN,9,PLATE)
    for s in SIDES:
        side=s*Z
        muscle(m,chest,v(-.121,.923,.107*s),v(.028,1.139,.041*s),
               .047,.057,'555268',SKIN)
        for j in range(6):
            a=v(.014+.017*j,.712+.048*j)
            b=v(-.093,.775+.053*j,s*(.108+.022*j))
            mid=.52*a+.48*b+v(.051,-.015)
            edge=.19*a+.81*b+.029*X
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
            cabochon(m,hand,r+.012*side,side,.015,SLATE)
            leaf(m,hand,r,r+v(.016,-.103,.016*s),.012,side,SLATE,INK,SKIN)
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
    else:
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
