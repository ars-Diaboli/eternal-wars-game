"""Layered field dress, horse trappings and carapaces for the deep court."""
from math import cos, sin, tau

import numpy as np

from roster.academy_detail import hoop, smooth_samples, tress
from roster.dungeon_fine import (EDGE, INK, LEATHER, PLATE, POLISH, SCALES,
                                SLATE, cabochon, cord, leaf, wrap)
from skin import (BELT, BOOT, BRONZE, CLOTH, FUR, GOLD, LINEN, METAL, SIDES,
                  X, Y, Z, blend, colour, unit, v)


def panel(m, bone, rails, normal, face, rim, finish, seed=0, resolution=13):
    """Interpolate centre and half-width together. Return the surface under
    the turned edges, with a central crease for plate or a bias fold for cloth.
    """
    samples = smooth_samples(np.asarray(rails), 4)
    n = resolution
    start = len(m.xyz)
    outer = unit(normal)
    metal = finish in (METAL, POLISH, SCALES)
    invert = np.dot(np.cross(rails[0][1],rails[-1][0]-rails[0][0]),outer)<0
    face, rim = colour(face),colour(rim)
    for k,(p,w) in enumerate(samples):
        t = k/(len(samples)-1)
        radius = np.linalg.norm(w)
        for i in range(2*n):
            front = i<n
            u = (i if front else 2*n-1-i)/(n-1)*2-1
            if invert:
                u = -u
            lip = abs(u)>.97 or k==len(samples)-1
            if metal:
                relief = .32*(1-u*u)+.091*(1-abs(u))**6+.052*lip
                shade = .71+.26*abs(u)+.14*sin(6*t+seed)
            else:
                wave = cos(u*5.7+1.23*sin(4*t+seed))+.38*sin(11*u-3*t)
                relief = .18*wave+.14*(1-u*u)
                shade = .75+.21*wave
            q = p+u*w+outer*(radius*relief+(.0027 if front else -.0027))
            tone = rim if lip else face
            m.point(bone,q,tone*(shade if front else .47),finish)
        if k:
            m.join(start+2*n*(k-1),2*n)
    for k in (0,len(samples)-1):
        for i in range(n-1):
            a = start+2*n*k+i
            b = start+2*n*k+2*n-1-i
            for tri in ((a,b,a+1),(b,b-1,a+1)):
                m.tris.append(tri if k==0 else tri[::-1])


def binding(m,bone,base,axis,radius,length,turns,tint):
    """Continuous helical lacing instead of disconnected bands."""
    d=unit(axis)
    u=unit(np.cross(d,Z))
    w=np.cross(d,u)
    path=[base+length*t*d+radius*(cos(tau*t*turns)*u+sin(tau*t*turns)*w)
          for t in np.linspace(0,1,14*turns+1)]
    cord(m,bone,path,[(.0035,.0022)]*len(path),tint,LEATHER,7,BOOT,d,steps=1)


def stock(m,bone,base,d,nose):
    """Carved butt, a channel between polished runners and a sprung prod."""
    up=np.cross(Z,d)
    m.loft(bone,'59352b',[(base+x*d+y*up,r,w,tone) for x,y,r,w,tone in [
        (-.126,-.016,.046,.026,BOOT),(-.116,-.016,.048,.027,BELT),
        (-.047,-.01,.036,.023,'784432'),(.046,-.016,.024,.021,BOOT),
        (.109,-.011,.029,.022,'85513a'),(.181,0,.033,.026,'613427'),
        (.373,0,.028,.023,'81513e'),(.441,0,.026,.021,BOOT)]],
        22,LEATHER,d,up,smooth=3)
    for sign in SIDES:
        side=sign*Z
        cord(m,bone,[base+.109*d+.016*up+.019*side,
             base+.203*d+.027*up+.017*side,nose+.024*up+.014*side],
             [.007,.006,.004],SLATE,POLISH,9,EDGE)
        tip=nose+v(-.096,.209*sign,.067*sign)
        path=[nose,nose+.43*(tip-nose)+.027*d,tip+.018*d-.017*sign*Y,tip]
        cord(m,bone,path,[(.031,.016),(.025,.013),(.014,.008),(.008,.006)],
             PLATE,POLISH,16,EDGE,d)
        m.tube(bone,LINEN,tip,base+.162*d,.0027,n=12)
        cabochon(m,bone,base+.154*d+.026*side,side,.014,EDGE)
    binding(m,bone,base+.368*d,d,.029,.054,4,BELT)
    hoop(m,bone,base+.162*d-.046*up,d,up,.023,.004,EDGE)


def dark_court(m,chest,witch,medusa,elite):
    """Overlapping front plates, a pointed waist, and hanging split panels."""
    rim = 'b88a69' if medusa else '9d908a' if elite else '665e64'
    base = '64404a' if medusa else '302834' if witch else '342f36'
    for s in SIDES:
        side=s*Z
        if medusa:
            # Short silk tabs leave the coils free to move. The belt frame
            # continues the metal of the bow around the hips.
            panel(m,0,[(v(.119,.554,.044*s),.051*Z),
                       (v(.113,.489,.072*s),.062*Z),
                       (v(.091,.407,.115*s),.041*Z),
                       (v(.056,.311,.139*s),.004*Z)],X+.39*side,
                  '943c68' if elite else '6b2e4a','bb7c8f',CLOTH,s,9)
            cord(m,0,[v(.143,.54),v(.122,.567,.079*s),v(.041,.578,.154*s),
                 v(-.082,.555,.128*s)],[.005,.007,.006,.003],rim,POLISH,9,GOLD)
            leaf(m,chest,v(.146,.811,.045*s),v(.097,.887,.129*s),.027,
                 X+side,base,rim,POLISH,.31,True)
            continue
        thigh=next(i for i,(name,_,_) in enumerate(m.joints)
                   if name==('Thigh_R' if s>0 else 'Thigh_L'))
        # A long back hem, cut away over the leading thigh, and a short
        # overlap on the inside. Wear the near-black side of the cloak out.
        for j in range(4):
            angle=.39+.66*j
            out=cos(angle)*X+sin(angle)*side
            w=np.cross(out,Y)
            drop=(.33+.046*j if witch else .24+.041*j)+.032*sin(j*7+s)
            end=v(-.039*j+.056*s,.542-drop)+(.195+.026*j)*out
            if m.name=='shadow-matriarch':
                end=v(-.016*j+.025*s,max(.112,.542-drop))+.18*out
            rails=[(v(0,.542)+.118*out,.045*w),
                   (v(.003,.451)+.159*out,.071*w),
                   (v(.034*s-.024*j,.54-.62*drop)+.186*out,.077*w),
                   (.12*v(.028,.43)+.88*end,.062*w),
                   (end+.033*sin(j+s)*w,.009*w)]
            first = len(m.xyz)
            hinge = blend(0,thigh,.46 if j<2 else .2)
            panel(m,hinge,rails,out,
                  ('60202f' if j==0 else '271f28') if witch else ('2c262e' if j%2 else '363239'),
                  '98374b' if witch and j==0 else '453b42',CLOTH,j+s)
            skirt = np.asarray(m.xyz[first:]).reshape(-1,26,3)
            # Raised twisted piping sewn to each split skirt panel. Sample
            # the fitted cloth to preserve its local folds and bone weights.
            for col in (0,12):
                for strand in (SIDES if witch or not elite else (1,)):
                    points=[]
                    for row,section in enumerate(skirt):
                        points.append(section[col]+.0009*out+strand*.0014*(
                                      out*sin(row*2.35)+w*cos(row*2.35)))
                    paint = 'b6a6a8' if witch and strand>0 else '51454f' if elite else '473a3e'
                    cord(m,hinge,points,[.0015]*len(points),paint,
                         POLISH if witch else CLOTH,8,'6d545a',steps=2)
        for i in range(4):
            y=.574+i*.052
            r=.102+(.66-y)**2*2.7
            panel(m,chest,[(v(r+.021,y-.021,.012*s),.009*Y),
                   (v(r+.008,y+.019,.049*s),.029*Y),
                   (v(r*.74,y+.048,.101*s),.035*Y),
                   (v(.015,y+.063,.135*s),.03*Y),
                   (v(-.046,y+.078,.127*s),.008*Y)],X+side,
                  base,rim,POLISH if witch else LEATHER,i)
        if witch:
            # Raised steel collar, clasp and black enamel over the upper chest.
            first = len(m.xyz)
            panel(m,chest,[(v(.129,.772,.023*s),.017*Z),
                  (v(.141,.812,.062*s),.051*Z),
                  (v(.131,.842,.074*s),.058*Z),
                  (v(.079,.894,.124*s),.023*Z),
                  (v(.044,.938,.14*s),.006*Z)],X+.37*side,base,rim,POLISH)
            pauldron = np.asarray(m.xyz[first:]).reshape(-1,26,3)
            for col in (1,3,6,9,11):
                line = pauldron[:,col]+.001*X
                cord(m,chest,line,[.0015+.0011*sin(k*tau/32) for k in range(len(line))],
                     rim if col in (1,11) else '57485a',POLISH,8,SLATE,steps=2)
            for k in range(3,14,2):
                cabochon(m,chest,pauldron[k,6]+.002*X,X+.37*side,.0033,rim)
            for j in range(4):
                a=v(.117-.029*j,.83+.017*j,(.083+.013*j)*s)
                leaf(m,chest,a,a+v(-.036,.073,.028*s),.018,
                     side+X,PLATE,EDGE,POLISH,.43,True)
        else:
            # Pull the heavy shoulder wrap from the throat to the outer arm.
            for j in range(3):
                y=.94-.031*j
                panel(m,chest,[(v(.122,y-.014,.008*s),.021*Y),
                      (v(.103,y,.1*s),.033*Y),
                      (v(.041,y-.014,.193*s),.035*Y),
                      (v(-.093,y-.032,.235*s),.028*Y),
                      (v(-.171,y-.142,.179*s),.009*Y)],X+.72*side,
                      '312c36','4e474e',CLOTH,s+j)
            cabochon(m,chest,v(.138,.897,.064*s),X,.017,rim)
        cord(m,0,[v(.148,.536),v(.124,.563,.071*s),v(.018,.566,.166*s),
             v(-.109,.53,.105*s)],[(.016,.005)]*4,'523a38',LEATHER,10,BOOT,Y)
    if not medusa:
        cabochon(m,0,v(.165,.546),X,.028,rim,'ab4267' if witch else None)
        hoop(m,0,v(.168,.546),Y,Z,.033,.003,rim)


def saddle(m,rider,neck,elite):
    """The paired breast straps cross the saddle cloth, with the longer
    metal scales curving past the knee on the grim raider."""
    trim=EDGE if elite else '91807b'
    for s in SIDES:
        side=s*Z
        for i in range(4):
            a=v(.061,.792+.054*i,.007*s)
            panel(m,rider,[(a,.012*Y),(a+v(-.019,.026,.076*s),.036*Y),
                  (a+v(-.061,.051,.121*s),.033*Y),
                  (a+v(-.129,.066,.148*s),.02*Y)],
                  X+side,PLATE,trim,POLISH,i)
        for i in range(5):
            a=v(.163-.094*i,.585+.043*sin(i*.88),.17*s)
            panel(m,0,[(a,.05*X),(a+v(-.022,-.072,.081*s),.087*X),
                  (a+v(-.053,-.147,.117*s),.069*X),
                  (a+v(-.141,-.244-.032*cos(i),.138*s),.005*X)],
                  side,'433249' if elite else '593248',trim if elite else '894768',
                  POLISH if elite else CLOTH,i)
        for i in range(4):
            a=v(.424-.048*i,.837-.072*i,.102*s)
            panel(m,neck,[(a,.029*X),(a+v(-.025,-.023,.048*s),.079*X),
                  (a+v(-.066,-.051,.073*s),.058*X),
                  (a+v(-.148,-.093,.101*s),.005*X)],side,
                  '524658' if elite else '674f55',trim,POLISH if elite else SCALES,i)
            cabochon(m,neck,a+v(-.017,-.041,.079*s),side,.009,trim)
        knee,boot=v(.073,.571,.242*s),v(-.062,.359,.268*s)
        wrap(m,0,boot+.11*(knee-boot),knee-.039*Y,.051,.077,PLATE,trim,POLISH)
        path=[knee+v(-.072,.094,.024*s),knee+v(-.053,-.034,.073*s),
              boot+v(.025,-.01,.066*s),boot+v(.019,-.051,.033*s)]
        cord(m,0,path,[(.016,.006)]*4,BOOT,LEATHER,10,BELT,X)


def bull(m,chest,elite):
    """A split oxhide apron and hinged bronze tassets over the waist sash."""
    trim=GOLD if elite else '877263'
    for j in range(14):
        angle=tau*(j+.45)/14
        out=cos(angle)*X+sin(angle)*Z
        w=np.cross(out,Y)
        a=v(-.042,.536)+.188*out
        drop=.242+.133*cos(angle)**6+.041*cos(7.43*j)
        panel(m,0,[(a,.054*w),(a+.054*out-.078*Y,.066*w),
              (a+.105*out-drop*.63*Y,.077*w),
              (a+.132*out-drop*.89*Y,.053*w),
              (a+.112*out-drop*Y+.031*w,.005*w)],out,
              '743949' if j%2 else '57293b','915362',CLOTH,j)
        if elite:
            panel(m,0,[(a+.013*out,.052*w),(a+.066*out-.049*Y,.058*w),
                  (a+.099*out-.114*Y,.049*w),(a+.136*out-.177*Y,.033*w),
                  (a+.127*out-.209*Y,.006*w)],out,'754936',trim,LEATHER,j)
        cabochon(m,0,a+.039*out+.028*Y,out,.012,trim)
    wrap(m,0,v(-.04,.521),v(-.04,.604),.213,.201,BELT,trim,LEATHER,48)
    if not elite:
        return
    for s in SIDES:
        side=s*Z
        for j in range(4):
            a=v(.145+.022*j,.62+.071*j,.014*s)
            panel(m,chest,[(a,.033*Y),(a+v(-.012,.037,.119*s),.052*Y),
                  (a+v(-.076,.054,.198*s),.058*Y),
                  (a+v(-.169,.062,.243*s),.041*Y),
                  (a+v(-.241,.065,.211*s),.011*Y)],X+side,'a26734',GOLD,METAL,j)
        path=[v(.13,.893,.213*s),v(.063,1.016,.241*s),
              v(-.069,1.087,.249*s),v(-.191,1.044,.208*s),v(-.226,.919,.194*s)]
        cord(m,chest,path,[(.049,.021)]*5,BELT,LEATHER,18,BOOT,Z)
        hoop(m,chest,path[0]+.029*X,Y,Z,.043,.007,GOLD)


def cave_scales(m,chest,neck,hip,skin,trim,elite):
    """Osteoderms along the shoulders. The larger upper spines sweep
    backwards from a broad base before tapering to a worn ivory tip."""
    for s in SIDES:
        side=s*Z
        for i in range(8):
            a=v(.16-.057*i,1.036-.018*i-.0032*i*i,.077*s)
            joint=neck if i<3 else chest
            tip=a+v(-.157-.009*i,.115-.026*i,.058*s)
            cord(m,joint,[a-.042*Y,a,.6*a+.4*tip+.045*Y,
                 .31*a+.69*tip+.033*Y,tip],
                 [(.025,.013),(.033,.02),(.02,.012),(.011,.007),(.0007,.0007)],
                 skin,SCALES,14,trim,Y)
            for j in range(3):
                b=a+v(.029*j,-.046*j-.057,.029*s)
                leaf(m,joint,b,b+v(-.068,.011,.04*s),.026,side,
                     skin,trim,SCALES,.34,True)
        for j in range(6):
            angle=.23+.47*j
            d=cos(angle)*X+sin(angle)*side
            w=np.cross(Y,d)
            a=hip+.177*d+.032*Y
            panel(m,0,[(a,.034*w),(a+.048*d-.074*Y,.064*w),
                  (a+.078*d-.142*Y,.059*w),
                  (a+.093*d-(.241+.05*cos(j*4.8))*Y-.061*X,.008*w)],
                  d,'503428' if elite else '675645','97775b',LEATHER,j)
            if elite:
                cabochon(m,0,a+.055*d-.041*Y,d,.012,BRONZE)


def mantle(m,arm,root,side,elite):
    """Obsidian layers on the reaper, thinner sinew on the unarmoured rank."""
    out=side*Z
    for i in range(5 if elite else 3):
        a=root+v(.015-.019*i,.062-.048*i,.022*side)
        tip=a+v(-.193+.013*i,.173-.053*i,.136*side)
        if elite:
            panel(m,arm,[(a+.01*Y,.051*X),(a+.069*out,.107*X),
                  (a+.087*out+.025*Y-.041*X,.078*X),(.34*a+.66*tip,.031*X),
                  (tip,.003*X)],out,'30293e','79708c',POLISH,i)
            cord(m,arm,[a,a+.088*out,.29*a+.71*tip,tip],
                 [.008,.013,.008,.001],SLATE,METAL,11,'998597')
        else:
            tress(m,arm,[a,a+.068*out,a+.078*out-.058*Y,
                  a+v(-.087,-.137,.061*side),a+v(-.134,-.227,.051*side)],
                  [.019,.031,.023,.011,.0006],INK,'716782',i)


def spectral_veil(m,chest,elite):
    for s in SIDES:
        side=s*Z
        for i in range(6):
            a=v(.092+.017*i,.713+.052*i,.006*s)
            b=v(-.037,.751+.057*i,(.121+.024*i)*s)
            q=v(-.171,.752+.059*i,(.102+.022*i)*s)
            if elite:
                panel(m,chest,[(a,.004*Y),(.52*a+.48*b+.039*X,.024*Y),
                      (b,.038*Y),(q,.025*Y),(q-.136*X+.09*Y+.034*side,.004*Y)],
                      X+side,'372c49','796187',POLISH,i)
            else:
                cord(m,chest,[a,.49*a+.51*b+.018*X,b,q],
                     [.004,.013,.017,.007],'554659',SCALES,12,'847994')
        for j in range(7):
            a=v(-.129+.029*j,.689+.021*sin(j),(.084+.009*sin(j*2.7))*s)
            controls=[a,a+v(-.046,-.139,.063*s),a+v(-.127,-.244,.081*s),
                      a+v(-.1+.043*sin(j),-.345,.13*s),
                      a+v(-.214+.047*sin(j),-.436,.176*s),
                      a+v(-.303,-.481+.039*cos(j),.149*s)]
            rails=[(p,X*w) for p,w in zip(controls,[.024,.031,.024,.016,.009,.001])]
            panel(m,chest,rails,side,INK,'514763',CLOTH,j,10)
            cord(m,chest,controls,[.012,.013,.01,.006,.003,.0004],
                 '352946',FUR,7,'6f6380')


def shell(m,head,p,elite):
    """A continuous shell of overlapping curved scutes, open at the gaze."""
    for s in SIDES:
        for j in range(8):
            angle=.54+.345*j
            d=v(cos(angle),0,s*sin(angle))
            tangent=np.cross(d,Y)
            for k in range(3 if j else 1):
                a=p+(.309-.088*k)*Y+(.157+.079*k)*d
                b=p+(.146-.103*k+.029*cos(angle))*Y+(.372+.017*k)*d
                tip=b-.117*Y+.031*d-.054*s*tangent
                if j==0:
                    tip+=.127*Y
                rails=[(a,.039*tangent),(.67*a+.33*b+.037*d,.088*tangent),
                       (.29*a+.71*b+.057*d,.097*tangent),
                       (b+.017*d,.076*tangent),(tip,.005*tangent)]
                panel(m,head,rails,d,'403349' if elite else '50434f',
                      '887385' if elite else 'a49994',SCALES,k,11)
                seam=[q+.34*np.linalg.norm(w)*d for q,w in rails]
                cord(m,head,seam,[.003,.009,.008,.006,.0007],SLATE,SCALES,9,EDGE)


def striped_hide(m,cross,fur,mane,bib,elite):
    """Split the flank stripes into narrow streaks. Keep each tuft seated
    on the shifting contours of the ribcage and loin."""
    stations,y,height,width=np.asarray(cross).T
    for s in SIDES:
        def surface(x,angle,offset):
            level,h,w=(np.interp(x,stations,values) for values in (y,height,width))
            return v(x,level+(h+offset)*cos(angle),(w+offset)*sin(angle)*s)
        for i in range(13):
            x=-.36+.043*i
            for j in range(4):
                phase=.009*j+.012*sin(i*1.72)
                path=[surface(x+phase,.02,-.008),surface(x+phase-.012,.41,.002),
                      surface(x+phase-.036,.86,.004),surface(x+phase-.017,1.31,.003),
                      surface(x+phase-.026,1.72,.004),surface(x+phase-.053,2.1,.003),
                      surface(x+phase-.073,2.57+.17*sin(2*i),-.005)]
                tress(m,0,path,[.002,.009,.01,.008,.007,.006,.00038],
                      mane if j<2 else fur,fur if j<2 else bib,i+j)
        for i in range(9):
            a=v(-.38+.015*i,.531+.044*sin(.41*i),.08*s)
            wave=.072*sin(i*.88)
            path=[a,a+v(-.034,-.042,.061*s),a+v(-.069,-.143,.133*s),
                  a+v(-.173,-.159,.139*s),a+v(-.256,-.207+wave,.158*s)]
            if elite:
                tress(m,0,path,[.006,.013,.012,.007,.0006],fur,mane,i)
            else:
                cord(m,0,path,[.005,.009,.007,.004,.00047],'917644',FUR,8,'b69b4c')


def tail_tufts(m,tail,points,radii,fur,mane):
    for i in range(1,len(points)-1):
        a,b=points[i:i+2]
        d=unit(b-a)
        for j in range(8):
            angle=tau*j/8
            out=cos(angle)*Z+sin(angle)*np.cross(d,Z)
            p=a+(radii[i]-.006)*out
            tress(m,tail,[p,p+.028*d+.007*out,p+.052*d+.002*out,p+.064*d],
                  [.002,.008,.006,.0005],mane,fur,i+j)
