"""Close battle anatomy for the reptile, bovine and feline families."""
from math import cos, sin, tau

import numpy as np

from arms import direction
from roster.academy_detail import hoop, smooth_samples, tress
from roster.dungeon_fine import (BONE, EDGE, ELF, INK, LEATHER, MOUTH, PLATE, POLISH,
                                SCALES, SKIN, SLATE, cabochon, close, cord, fingers,
                                leaf, muscle, wrap)
from skin import (BELT, BOOT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  PALE, SIDES, STEEL, TEAM, WOOD, X, Y, Z, blend, colour, unit, v)


def animal_eye(m, joint, p, outward, iris, size, lid, finish=FUR, glow=False, slit=False):
    """Convex iris between the lids. Sloping outer corners on predators,
    horizontal pupils and deeper upper folds on the bull."""
    out = unit(outward)
    side = np.sign(out[2])
    u = side*unit(np.cross(out,Y))
    center = p+.34*size*out
    muscle(m,joint,p-.73*size*out,p+.19*size*out,1.47*size,.84*size,INK,finish,u,24)
    def surface(t,h):
        arch = (1-t*t)**.69
        x = .19-.56*t*t-.17*h*h*arch
        y = (.19 if slit else .07)*t+.54*h*arch
        return center+size*(x*out+y*Y+1.23*t*u),y
    n = 49
    base = colour(iris)
    dark = colour('180e14')
    for j in range(19):
        h = j/9-1
        for i in range(n):
            t = (2*i/(n-1)-1)*.999
            point,y = surface(t,h)
            a = np.arctan2(y,1.23*t)
            r = np.hypot(y,1.23*t)
            pupil = np.hypot(y/.56,t/.146) if slit else np.hypot(y/.22,t/.5)
            tone = base*(.68+.21*sin(24*a+3*r)+.139*cos(17*a)-.19*h)
            if r>.68 or pupil<1:
                tone = dark
            if (t+.173)**2+(y-.134)**2 < .013:
                tone = colour('fff4cc')
            k = m.point(joint,point,tone,LIGHT if glow else SKIN)
            if i and j:
                a,b = (k-n,k-1) if side > 0 else (k-1,k-n)
                m.tris.extend([(k-n-1,b,a),(k,a,b)])
    for sign in SIDES:
        path=[surface(t,sign)[0] for t in np.linspace(-1,1,13)]
        cord(m,joint,path,[.074*size]*13,INK,SKIN,8,steps=2)
        fold=[q+size*(.154*sign*Y-.112*out) for q in path]
        cord(m,joint,fold,[size*(.18+.056*sign)]*13,lid,finish,10,steps=2)
        # A wet lower margin rounds the socket. Leave a small tear duct
        # between the two rims at the inside corner.
        wet = [q+size*(.053*out-.033*sign*Y) for q in path]
        cord(m,joint,wet,[size*(.017+.017*sin(tau*i/24)) for i in range(13)],
             '654041',SKIN,8,'8f756b')
    if finish==FUR:
        for j in range(25):
            t = (j-12)/13
            a = surface(t,1)[0]+size*(.193*Y+.063*out)
            d = (.65+.29*sin(j*7))*u+(.67+.19*sin(3*j))*Y
            cord(m,joint,[a-.18*size*out,a,a+size*.46*d,a+size*d-.21*size*out],
                 size*np.array([.056,.074,.039,.013]),lid,FUR,7,INK)


def saurian(m, head, jaw, p, hide, trim, blind, elite):
    if blind:
        sections=[(-.166,.002,.058,.068),(-.119,.003,.112,.129),(-.049,.011,.123,.143),
                  (.032,.018,.112,.136),(.126,.017,.101,.121),(.211,.004,.078,.099),
                  (.262,-.008,.054,.084),(.302,-.032,.03,.067),(.328,-.051,.009,.038)]
    else:
        sections=[(-.15,0,.074,.088),(-.071,.009,.137,.148),(.026,.02,.124,.143),
                  (.085,.009,.103,.124),(.152,-.007,.064,.106),(.215,-.011,.052,.098),
                  (.285,-.026,.055,.089),(.324,-.037,.033,.059)]
    m.loft(head,hide,[(p+v(x,y),h,w) for x,y,h,w in sections],32,SCALES,X,Y,smooth=3)
    drop=.015 if not blind else 0
    m.loft(jaw,hide,[(p+v(-.039,-.069),.071,.115),(p+v(.042,-.094),.058,.114),
           (p+v(.137,-.116),.034,.099),(p+v(.246,-.131-drop),.026,.077),
           (p+v(.285,-.131-drop),.021,.067,trim),(p+v(.302,-.129-drop),.009,.041,trim)],
           24,SCALES,X,Y,smooth=3)
    m.loft(jaw,MOUTH,[(p+v(.009,-.071),.058,.111),(p+v(.131,-.073),.041,.101),
           (p+v(.237,-.086-drop),.031,.076),(p+v(.291,-.094-drop),.027,.049)],
           24,SKIN,X,Y,smooth=3)
    for s in SIDES:
        side=s*Z
        # A series of raised labial scales follows the curve of the lip,
        # tapering into the thinner bone near the incisors.
        for i in range(13):
            t=i/12
            a=p+v(.015+.28*t,-.018-.035*t,s*(.133-.02*t-.051*t*t))
            b=a+v(-.013,.028-.014*t,.004*s)
            muscle(m,head,a,b,.012-.006*t,.006,hide,SCALES,X,10,trim)
        for i in range(5):
            a=p+v(.074-.027*i,.102,.016*s)
            cord(m,head,[a,a+v(.044,.014,.028*s),a+v(.083,.002,.056*s),
                 a+v(.112,-.039,.078*s),a+v(.134,-.102,.085*s)],
                 [.001,.005,.005,.004,.001],hide,SCALES,8,trim)
        if blind:
            # Four gill arches continue the swept ribcage behind an eyeless dome.
            for j in range(4):
                a=p+v(.08-.047*j,.034+.011*j,.12*s)
                cord(m,head,[a,a+v(-.024,.012,.014*s),a+v(-.053,-.02,.022*s),
                     a+v(-.057,-.083,.012*s),a+v(-.021,-.11,-.006*s)],
                     [.004,.011,.012,.009,.002],hide,SCALES,10,trim)
            cord(m,jaw,[p+v(.266,-.141,.036*s),p+v(.272,-.183,.044*s),
                 p+v(.285,-.211,.031*s),p+v(.268,-.24,.037*s)],
                 [.009,.006,.003,.001],hide,SKIN,8,trim)
        else:
            eye=p+v(.083,.032,.124*s)
            animal_eye(m,head,eye,X*.47+side,'ffbc66',.025,hide,SCALES,True,True)
            cord(m,head,[p+v(.145,.044,.086*s),p+v(.081,.074,.112*s),
                 p+v(-.005,.098,.119*s),p+v(-.091,.132,.136*s),p+v(-.198,.142,.159*s)],
                 [.012,.029,.041,.026,.002],PLATE if elite else hide,
                 POLISH if elite else SCALES,14,trim)
            muscle(m,head,p+v(.263,-.019,.084*s),p+v(.303,-.012,.081*s),.009,.014,INK,SKIN,Y)
        upper=[p+v(-.07,.009,.127*s),p+v(.042,-.015,.134*s),p+v(.158,-.047,.113*s),
               p+v(.26,-.056,.079*s),p+v(.307,-.058,.049*s),p+v(.32,-.056,.001*s)]
        cord(m,head,upper,[.019,.018,.015,.013,.012,.009],trim,SCALES,12,hide)
        cord(m,jaw,[p+v(.012,-.052,.114*s),p+v(.104,-.083,.108*s),p+v(.236,-.111-drop,.077*s),
             p+v(.29,-.113-drop,.056*s),p+v(.299,-.119-drop,.004*s)],
             [.027,.016,.009,.01,.007],trim,SCALES,10,hide)
        for i in range(17):
            t=(i+.1)/17
            a=p+v(.052+.263*t,-.026-.037*t-.011*sin(3*t),s*(.128-.029*t-.051*t*t))
            length=.031+.009*cos(i*2.7)+(.019 if i%5==1 else 0)
            cord(m,head,[a+.009*Y,a,a+v(.003,-.014),a+v(-.009,-length,-.004*s)],
                 [.008,.007,.005,.00055],'a17e59',SKIN,10,IVORY)
            b=a+v(.004,-.05-.009*t-drop,-.005*s)
            cord(m,jaw,[b,b+v(.003,.011),b+v(-.006,.026+.007*sin(i))],
                 [.006,.005,.0006],BONE,SKIN,7,IVORY,steps=2)
        for i in range(4):
            a=p+v(.316-.001*i,-.058,(.006+.012*i)*s)
            b=p+v(.295-.001*i,-.112-drop,(.012+.012*i)*s)
            cord(m,head,[a+.004*Y,a+.005*X-.009*Y,a+v(-.006,-.028-.01*cos(i*3))],
                 [.006,.004,.0005],BONE,SKIN,8,IVORY)
            cord(m,jaw,[b-.006*Y,b+.004*X+.006*Y,b+v(.001,.027+.005*sin(i))],
                 [.006,.005,.0006],BONE,SKIN,8,IVORY)
        for j in range(6):
            a=p+v(.084-.035*j,.109-.002*j,.045*s)
            leaf(m,head,a,a+v(-.067,.014,.028*s),.027,Y+side,hide,trim,SCALES,.24)
    if elite and not blind:
        for i in range(4):
            a=p+v(.253-.1*i,.023+.038*i)
            leaf(m,head,a,a+v(-.189,.084),.138,Y,PLATE,EDGE,POLISH,.349,True)
            cabochon(m,head,a+v(-.069,.082),Y,.012,EDGE)
        leaf(m,head,p+v(-.061,.193),p+v(.167,.055),.043,Y,'703b8a',PALE,TEAM)


def saurian_leg(m, thigh, shin, foot, root, knee, hock, ankle, skin, claws, s, mount, elite):
    radius=.145 if mount else .113
    side=s*Z
    m.loft(thigh,skin,[(knee-.044*Y,.059,.059),(knee,.082,.074),
           (.46*knee+.54*root,radius,.105),(root,radius,.86*radius),
           (root+.112*Y,.083,.074)],24,SCALES,smooth=3)
    muscle(m,thigh,root+.087*side,knee+.048*side,.087,.069,skin,SCALES)
    muscle(m,thigh,root+.048*Y,knee+.046*X,.071,.074,skin,SCALES)
    d=unit(hock-knee)
    m.loft(shin,skin,[(knee,.069,.074),(.8*knee+.2*hock,.084,.085),
           (.62*knee+.38*hock,.077,.081),(.38*knee+.62*hock,.059,.061),
           (hock,.042,.044),(hock+.019*d,.032,.031)],24,SCALES,d,Z,smooth=3)
    muscle(m,shin,knee+.053*side,hock+.021*side,.038,.057,skin,SCALES)
    cord(m,shin,[hock-.023*d,hock,.53*hock+.47*ankle,ankle,ankle+.049*X],
         [.043,.052,.04,.05,.024],skin,SCALES,18)
    muscle(m,foot,ankle-.047*X,ankle+.144*X-.021*Y,.076,.05,skin,SCALES)
    for j in range(3):
        a=hock+.24*j*(ankle-hock)
        leaf(m,shin,a+.046*X,a+v(.089,-.05),.033,X,skin,SLATE,SCALES)
    for i in (-1.5,-.5,.5,1.5):
        start=ankle+v(.038,-.007,.033*i)
        end=ankle+v(.183-.029*abs(i),-.031,.055*i)
        cord(m,foot,[start,.68*start+.32*end,.37*start+.63*end+.012*Y,end],
             [.032,.029,.031,.023],skin,SCALES,12)
        for j in range(3):
            a=(.6-.197*j)*start+(.4+.197*j)*end
            muscle(m,foot,a-.012*X,a+.013*X,.026,.031,skin,SCALES,n=14)
            cord(m,foot,[a-.026*Z,a+.017*Y-.021*Z,a+.029*Y,a+.017*Y+.021*Z,a+.026*Z],
                 [.002,.003,.003,.003,.002],skin,SCALES,7,SLATE)
        cord(m,foot,[end-.016*X,end+.012*X+.019*Y,end+.04*X+.012*Y,
             end+v(.053,-.007,.004*i),end+v(.055,-.032,.009*i)],
             [(.021,.025),(.014,.019),(.009,.014),(.006,.009),(.0007,.001)],
             BOOT,METAL if mount else SKIN,14,claws,Z)
    if mount:
        for i in range(5):
            a=root+v(.033*i,.063-.038*i,.117*s)
            leaf(m,thigh,a,a+v(-.109,-.044,.034*s),.053,side,PLATE if elite else skin,
                 EDGE if elite else SLATE,POLISH if elite else SCALES,.41,elite)
        if elite:
            for j in range(3):
                a=.257*j*hock+(1-.257*j)*knee
                wrap(m,shin,a,a+.213*(hock-knee),.105-.009*j,.089-.011*j,PLATE,EDGE,POLISH)
                leaf(m,shin,a+.069*side,a+v(-.108,.06,.171*s),.033,Y+side,PLATE,EDGE,border=True)
    else:
        wrap(m,shin,.24*knee+.76*hock,.37*knee+.63*hock,.062,.07,BELT,LINEN)


def stone_spear(m, grip, hand, d, u, point, butt, elite):
    m.tube(grip,WOOD,butt,point,.022,.018,22,6)
    for j in range(6):
        normal=u*cos(tau*j/6)+Z*sin(tau*j/6)
        cord(m,grip,[butt+.021*normal,hand+.021*normal,point+.017*normal],
             [.001,.002,.001],BELT,6,5)
    wrap(m,grip,point-.107*d,point+.028*d,.024,.029,BOOT,LINEN)
    for j in range(7):
        a=point+d*(.014*j-.089)
        m.tube(grip,BELT,a,a+.009*d,.029+(j%2)*.002,n=16,finish=LEATHER)
    # Irregular flint facets taper to a triangular point above the bindings.
    rows=[(-.024,.024,.017),(.03,.061,.024),(.061,.053,.019),(.09,.047,.021),
          (.131,.037,.014),(.181,.023,.011),(.23,.002,.002)]
    m.loft(grip,'887873',[(point+t*d,w,r) for t,w,r in rows],12,14,d,u,folds=.17)
    for s in SIDES:
        for i in range(4):
            a=point+(.036*i+.033)*d
            leaf(m,grip,a+.018*s*Z,a+(.064-.009*i)*u+.028*d,.017,s*Z,'726865','b2a7a3',14,.29)
        if elite:
            m.spike(grip,BONE,point+.043*d,point-.061*d+.086*s*u,.021,SKIN,14)


def cave_hide(m, chest, neck, hip, skin, trim, elite):
    for s in SIDES:
        side=Z*s
        muscle(m,chest,v(-.211,.612,.067*s),v(.034,.931,.077*s),.077,.091,skin,SCALES)
        muscle(m,neck,v(-.074,.859,.094*s),v(.191,.989,.094*s),.046,.055,skin,SCALES)
        for i in range(7):
            a=v(.061-.009*i,.773-.033*i)
            cord(m,chest,[a,a+v(-.041,.009,.091*s),a+v(-.118,.048,(.169-.012*i)*s),
                 a+v(-.197,.038,(.145-.009*i)*s)], [.008,.018,.022,.009],skin,SCALES,10,trim)
        for i in range(6):
            a=v(.191-.087*i,1.073-.029*i-.005*i*i,.081*s)
            j=neck if i<3 else chest
            leaf(m,j,a,a+v(-.136,.032-.019*i,.017*s),.026,side,skin,trim,SCALES)
    for i in range(15):
        d=v(cos(i*tau/15),0,sin(i*tau/15))
        a=hip+.177*d+.032*Y
        b=hip+.245*d-v(.053,.169+.112*sin(3*i)**2)
        cord(m,0,[a,.67*a+.33*b+.021*d,.37*a+.63*b+.013*d,b],
             [(.042,.012),(.053,.017),(.038,.013),(.003,.002)],
             '654e40',LEATHER,10,'392a23',guide=np.cross(d,Y))
    for j in range(3):
        path=[hip+v(.198*cos(t),.037+.009*sin(t*16+j*tau/3),.207*sin(t)) for t in np.linspace(0,tau,71)]
        cord(m,0,path,[.011]*len(path),('6d5740','846b56','b48f63')[j],LEATHER,7,steps=1)


def cave_arm(m, arm, fore, grip, root, elbow, hand, skin, trim, s, elite):
    side=Z*s
    muscle(m,arm,root+.081*Y,root+.46*(elbow-root),.093,.101,skin,SCALES,n=20)
    muscle(m,arm,root+.023*Y,elbow-.047*Y,.076,.083,skin,SCALES,n=20)
    muscle(m,arm,root+.044*side,elbow+.041*side,.039,.043,skin,SCALES,edge=trim)
    m.loft(fore,skin,[(elbow-.026*X,.044,.045),(elbow,.067,.067),(.74*elbow+.26*hand,.075,.069),
           (.54*elbow+.46*hand,.059,.055),(.27*elbow+.73*hand,.038,.041),(hand,.037,.041)],
           21,SCALES,hand-elbow,Z,smooth=3)
    for i in range(3):
        off=side*cos(.79*i)+Y*sin(.79*i)
        cord(m,fore,[elbow+.053*off,.754*elbow+.246*hand+.067*off,
             .32*elbow+.68*hand+.039*off,hand+.033*off],
             [.006,.013,.007,.004],skin,SCALES,8,trim)
    if s>0:
        fingers(m,grip,hand,s,direction(.54),skin,1.45,SCALES)
    else:
        muscle(m,grip,hand-.034*X,hand+.077*X,.055,.044,skin,SCALES)
        for j in range(4):
            p=hand+v(.041,-.014,(j-1.5)*.026)
            q=p+v(.094-.013*abs(j-1.5),-.048,(j-1.5)*.015)
            cord(m,grip,[p,.5*(p+q)+.023*Y,q,q+v(-.027,-.03)],
                 [.016,.015,.011,.003],skin,SCALES,10,BONE)
        cord(m,grip,[hand,hand+v(.03,.03,.059),hand+v(.098,-.012,.061)],
             [.027,.019,.005],skin,SCALES)
    if elite:
        for j in range(3):
            a=elbow+(.17+.16*j)*(hand-elbow)
            wrap(m,fore,a,a+.123*(hand-elbow),.079-j*.005,.074-j*.005,BELT,BRONZE)
            for i in range(3):
                d=side*cos(.94*i)+Y*sin(.94*i)
                cord(m,fore,[a+.05*d,a+.094*d-.017*X,a+(.147-.014*j)*d-.071*X],
                     [.024,.017,.001],BONE,SKIN,10,IVORY)


def raider_harness(m,rider,head,neck,tail,path,elite):
    for s in SIDES:
        side=s*Z
        # The bit, bridle and cheek studs follow the reptile's head.
        hoop(m,head,v(.543,.761,.151*s),X,Y,.026,.005,EDGE)
        for i in range(5):
            a=v(.547+.031*i,.762+.019*i,(.156-.01*i)*s)
            cabochon(m,head,a,side,.007,EDGE)
        for i in range(6):
            a=v(.223+.032*i,.534+.052*i,(.137-.003*i)*s)
            for j in range(3):
                b=a+v(.051*j,-.036*j,0)
                leaf(m,neck,b+.063*Y,b+v(-.066,-.036,.014*s),.041,side,
                     PLATE if elite else '5d485b',EDGE if elite else SLATE,
                     POLISH if elite else SCALES,.39,elite)
        for i in range(4):
            a=path[i]+(.123-.021*i)*side
            leaf(m,tail,a+.06*X,a+v(-.117,.057,.024*s),.055,side,SLATE,EDGE,
                 POLISH if elite else SCALES,.46,elite)
        for i in range(4):
            a=v(-.003+.013*i,.823+.04*i,.017*s)
            cord(m,rider,[a,a+v(-.012,.019,.071*s),a+v(-.059,.063,.104*s)],
                 [.008,.009,.004],EDGE,POLISH,8)
        cabochon(m,rider,v(.049,.967,.05*s),X+side,.018,EDGE,'ab59af')
        for i in range(4):
            a=v(.143-.079*i,.549,.192*s)
            b=a+v(-.094,-.237+.014*i,.094*s)
            leaf(m,0,a,b,.073,side,PLATE,EDGE if elite else '845679',POLISH if elite else LEATHER,.46,True)
            cabochon(m,0,a+.035*side,side,.011,EDGE)
        if not elite:
            for j in SIDES:
                a=v(-.187+.037*j,.561,.259*s)
                b=v(-.188+.038*j,.441,.272*s)
                wrap(m,0,a,b,.013,.011,BELT,BRONZE)
                cabochon(m,0,b+.026*Y+.011*side,side,.008,GOLD)
            for r in (.014,.029,.041):
                hoop(m,0,v(-.259,.624,.221*s),X,Y,r,.003,BOOT)


def horsehair(m, plume, elite):
    for i in range(23):
        t=i/11-1
        a=v(-.058,1.222,.031*t)
        rise=.049 if elite else -.013
        path=[a,v(-.103,1.286+rise,.041*t),v(-.169,1.302+rise+.029*sin(i*.88),.067*t),
              v(-.248,1.231+rise,.073*t),v(-.33,1.135+.018*sin(i*1.7),.096*t),
              v(-.425+.053*sin(i),1.114-.049*cos(i),.103*t)]
        cord(m,plume,path,[.006,.009,.012,.011,.007,.0003],
             '70396f' if elite else 'c9babc',FUR,8,'cb74b7' if elite else PALE)


def rider_arm(m, arm, root, elbow, hand, knee, boot, s, elite):
    side=s*Z
    for i in range(4):
        a=root+v(.046-.033*i,.07,.009*s)
        leaf(m,arm,a,a+v(-.083,.044-.049*i,.143*s),.072,Y+side,PLATE,EDGE,POLISH,.34,True)
        a=knee+v(.038,-.041*i,.024*s)
        leaf(m,0,a,a+v(-.077,-.064,.051*s),.042,side,SLATE,EDGE,POLISH,.42,True)
    hoop(m,0,boot+v(.025,-.006,.047*s),X,1.24*Y,.063,.008,EDGE)
    wrap(m,arm,.76*elbow+.24*hand,.19*elbow+.81*hand,.059,.046,PLATE,EDGE,POLISH)
    for j in range(4):
        a=elbow+(.27+.144*j)*(hand-elbow)+(.056-.004*j)*side
        leaf(m,arm,a+.026*X,a+v(-.071,.042,.042*s),.028,side,SLATE,EDGE,border=True)
    fingers(m,arm,hand,s,direction(.539) if s>0 else Y,'60505b',1.22,LEATHER)


def lance(m, bone, hand, d, u, point, elite):
    wrap(m,bone,hand-.674*d,point,.018,.015,'542b42',EDGE)
    m.spike(bone,STEEL,hand-.646*d,hand-.77*d,.021,POLISH,14)
    for j in range(9):
        a=point-(.031+.135*j)*d
        m.tube(bone,EDGE,a,a-.011*d,.021,n=16,finish=METAL)
    m.loft(bone,SLATE,[(point,.024,.012),(point+.072*d,.043,.016,EDGE),
           (point+.163*d+.009*u,.042,.014),(point+.253*d+.036*u,.026,.009,STEEL),
           (point+.334*d+.096*u,.002,.002,PALE)],12,METAL,d,u,smooth=4)
    for s in SIDES:
        cord(m,bone,[point+s*.023*u,point+.089*d+s*.043*u,point+.15*d+(.01+.042*s)*u,
             point+.249*d+(.034+.024*s)*u,point+.334*d+.096*u],
             [.003,.005,.005,.003,.0004],EDGE,POLISH,9,PALE)
        if elite or s<0:
            for j in range(4):
                a=point+(.059+.052*j)*d+(.027*s+.003*j*j)*u
                leaf(m,bone,a,a-.048*d+.039*s*u,.012,Z,SLATE,EDGE,POLISH,.22,True)


def shag(m, bone, a, end, size, normal, base, tip, phase):
    """A lock separates into three pointed tufts, each following the coat."""
    t=unit(end-a)
    out=unit(normal-np.dot(t,normal)*t)
    across=np.cross(out,t)
    for j in (-1,0,1):
        p=a+.44*j*size*across
        q=end+size*(.84*j*across+.26*out*sin(phase+j)-.81*t*abs(j))
        cord(m,bone,[p,.68*p+.32*q+size*(.51*out+.14*sin(phase)*across),
             .36*p+.64*q+size*(.46*out+.23*sin(phase+j)*across),q],
             [(.29*size,.19*size),(.49*size,.31*size),(.34*size,.17*size),(.00043,.00037)],
             base,FUR,6,tip,across,2)


def horn_sheath(m, head, path, elite):
    """Transverse growth rings on a dark horn root, worn smooth at its tip."""
    data = np.column_stack((path,[.072,.065,.061,.057,.044,.023,.001]))
    samples = smooth_samples(data,12)
    start = len(m.xyz)
    n = 32
    axis = X
    for i,(row, tangent) in enumerate(zip(samples,np.gradient(samples,axis=0))):
        pivot, radius = row[:3],row[3]
        t = i/(len(samples)-1)
        d = unit(tangent[:3])
        axis = unit(axis-d*np.dot(d,axis))
        normal = np.cross(d,axis)
        bone = colour('573b2b' if elite else '473734')*(1-t)+colour('d5aa75' if elite else 'b09881')*t
        for j in range(n):
            a=tau*j/n
            ridge = max(0,cos(141*t+.52*sin(3*a)+.11*sin(13*a)))**3*(1-t)
            shade = .91+.09*sin(13*a+9*t)-.34*ridge
            delta = radius*(1-.067*ridge)*(cos(a)*axis+sin(a)*normal)
            m.point(head,pivot+delta,bone*shade,SKIN)
        if i:
            m.join(start+n*(i-1),n)
    close(m,start,n)


def bull_head(m,head,jaw,hair,rust,elite):
    # The broad bare muzzle ends in a split dark lip and a pair of flared
    # nostrils with a raised upper rim. Keep the lower lip on the jaw.
    m.loft(head,rust,[(v(.355,1.03),.068,.096),(v(.406,1.012),.075,.111),
           (v(.443,.996),.064,.109,'855f58'),(v(.471,.994),.052,.094,'997066'),
           (v(.486,.992),.036,.068,'75544b')],24,SKIN,X,Y,smooth=3)
    cord(m,head,[v(.487,1.013),v(.492,.986),v(.481,.96)],[.002,.004,.002],MOUTH,SKIN)
    # A curly poll between the horns and tufts hanging over the forehead.
    for i in range(-19,20):
        t=i/19
        h=.019*sin(i*1.14)-.059*t*t
        path=[v(.086,1.23+h,.13*t),v(.141,1.274+h,.143*t),
              v(.238,1.273+h,.144*t+.015*sin(i)),v(.276,1.229+h,.121*t),
              v(.308,1.207+h,.11*t+.014*cos(i)),v(.318,1.157+h,.078*t)]
        tress(m,head,path,[.008,.022,.021,.015,.013,.00048],hair,rust,i)
    for s in SIDES:
        side=s*Z
        nostril=v(.473,1.011,.062*s)
        muscle(m,head,nostril-.007*X,nostril+.016*X,.026,.014,'1c1219',SKIN)
        cord(m,head,[nostril+v(0,-.013,-.012*s),nostril+v(.012,.002,-.026*s),
             nostril+v(.01,.017,-.015*s),nostril+v(.004,.016,.017*s),
             nostril+v(-.007,-.009,.022*s)], [.003,.005,.008,.008,.004],'ac7a69',SKIN)
        cord(m,jaw,[v(.456,.919),v(.434,.925,.058*s),v(.383,.937,.079*s),
             v(.32,.954,.09*s)],[.014,.016,.019,.016],'72504a',SKIN)
        cord(m,head,[v(.483,.959),v(.465,.962,.03*s),v(.445,.951,.074*s),v(.371,.956,.092*s)],
             [.006,.009,.012,.008],MOUTH,SKIN)
        eye=v(.309,1.146,.126*s)
        animal_eye(m,head,eye,X+.94*side,'bd692c' if elite else 'dbaf71',.024,hair)
        for i in range(5):
            a=eye+v(-.009-.005*i,-.023-.009*i,.014*s)
            cord(m,head,[a,a+v(-.023,-.003,.022*s),a+v(-.062,.021,.038*s)],
                 [.002,.006,.003],rust,FUR,8,hair)
        for i in range(4):
            a=v(.412-.022*i,1.066+.011*i,.005*s)
            cord(m,head,[a,a+v(.003,.005,.044*s),a+v(.006,-.012,.076*s),
                 a+v(.016,-.046,.094*s)], [.001,.005,.004,.001],rust,SKIN,10,hair)
        for i in range(12):
            a=v(.441-.016*(i%4),.977+.012*(i//4),.096*s)
            cord(m,head,[a,a+v(.018,-.003,.022*s),a+v(.024-.003*i,-.033,.051*s)],
                 [.0025,.0018,.00043],rust,FUR,6,'b79078')
        cord(m,head,[eye+v(.023,.002,-.046*s),eye+v(.003,.026,-.019*s),
             eye+v(-.051,.045,.034*s),eye+v(-.096,.037,.054*s)],
             [.014,.026,.043,.013],hair,FUR,16,rust)
        muscle(m,head,v(.212,1.11,.164*s),v(.344,1.036,.082*s),.052,.044,rust,FUR)
        for i in range(4):
            a=v(.336,.997+.026*i,.095*s)
            cord(m,head,[a,a+v(-.042,.018,.041*s),a+v(-.089,.024,.059*s)],
                 [.003,.009,.002],hair,FUR,8,rust)
        # Horn sheaths grow in fine stages. Follow the swept ear underneath.
        scale=1.22 if elite else .935
        a=v(.133,1.163,.117*s)
        b=a+v(.028,-.009,.217*s)*scale
        for i in range(6):
            center=(.74-.099*i)*a+(.26+.099*i)*b
            hoop(m,head,center,X,Y,.068-.0012*i,.002,BRONZE if elite else '98816c',METAL,22)
        ear=v(.108,1.107,.143*s)
        end=v(.053,1.056,.306*s)
        cord(m,head,[ear,ear+v(.019,.011,.061*s),end+v(.013,.031,-.018*s),end,
             ear+v(.009,-.058,.061*s),ear-.039*Y],[.022,.017,.013,.004,.01,.021],
             hair,FUR,10,rust)
        leaf(m,head,ear+.026*X,end,.043,X,'693638',rust,SKIN,.14)
        for j in range(14):
            h=.031*sin(j*2.7)
            a=v(.374-.011*j,.938,(.038+.009*cos(j))*s)
            tress(m,jaw,[a,a+v(-.016,-.039,.021*s),a+v(-.041,-.09,.032*s),
                  a+v(-.103,-.147+h,.03*s),a+v(-.126,-.176+h,.015*s)],
                  [.004,.018,.015,.009,.0005],hair,rust,j)
        for j in range(7):
            a=v(.224-.031*j,1.177,.117*s)
            shag(m,head,a,a+v(-.121,.064,.043*s),.032,Y,hair,rust,j)
            a=v(.291-.022*j,.935,.073*s)
            shag(m,jaw,a,a+v(-.062,-.148-.026*sin(j),.012*s),.027,side,hair,rust,j)


def bull_harness(m,chest,tail,hair,rust,elite):
    for i in range(12):
        t=tau*i/12
        out=v(cos(t),0,sin(t))
        p=v(-.042,.523)+.192*out
        q=p+.118*out-(.23+.053*cos(i*2)+.126*out[0]**6)*Y
        cord(m,0,[p,.74*p+.26*q+.013*out,.31*p+.69*q+.034*out,q],
             [(.071,.011),(.067,.009),(.049,.009),(.004,.001)],
             '693955',CLOTH,10,'462538',np.cross(Y,out))
        cabochon(m,0,p+.033*Y,out,.013,BRONZE)
        if elite:
            leaf(m,0,p+.034*Y,p+.152*out-.177*Y,.064,out,'684235',BRONZE,LEATHER,.27,True)
            for j in range(3):
                cabochon(m,0,p+(.054+.041*j)*out-(.031+.048*j)*Y,out,.011,GOLD)
    for i in range(4):
        a=v(-.487,.228,.008*(i-2))
        shag(m,tail,a,a+v(.046,-.158,.02*(i-2)),.019,Z,rust,hair,i)
    if elite:
        cabochon(m,0,v(.184,.558),X,.067,BRONZE)
        hoop(m,0,v(.216,.558),Y,Z,.042,.006,GOLD)
        for i in range(10):
            d=cos(tau*i/10)*Y+sin(tau*i/10)*Z
            leaf(m,0,v(.219,.558),v(.216,.558)+.049*d,.011,X,GOLD,BRONZE)
        for s in SIDES:
            cord(m,chest,[v(.172,.656),v(.19,.727,.08*s),v(.182,.818,.136*s),
                 v(.132,.924,.201*s),v(.047,.969,.233*s)],
                 [.013,.019,.019,.016,.013],GOLD,METAL)
            for j in range(4):
                p=v(.19-.014*j,.711+.046*j,(.084+.038*j)*s)
                cabochon(m,chest,p,X+s*Z,.014,GOLD)


def bull_arm(m,arm,fore,grip,root,elbow,hand,d,s,hair,rust,elite):
    side=Z*s
    muscle(m,arm,root+.104*Y,root+v(.038,-.131,.036*s),.139,.152,rust,FUR,n=21)
    muscle(m,arm,root+.078*side,elbow+.042*side,.083,.086,hair,FUR,n=17)
    muscle(m,arm,root+.1*X,elbow+.053*X,.096,.073,rust,SKIN,n=19)
    muscle(m,fore,elbow-.079*X,.23*elbow+.77*hand,.115,.118,hair,FUR,n=17)
    for j in range(5):
        a=root+v(.099-.032*j,.027,.128*s)
        shag(m,arm,a,a+v(-.041,-.141,.017*s),.031,side,rust,hair,j)
    if elite:
        hoop(m,arm,root+v(.191,.054,.047*s),Y,Z,.045,.009,GOLD)
        hoop(m,arm,root+v(.186,.129,.054*s),Y,Z,.049,.008,GOLD)
    axis=unit(hand-elbow)
    tangent=unit(np.cross(axis,Y))
    for j in range(3):
        p=elbow+(.24+.175*j)*(hand-elbow)
        r=.132-.011*j
        wrap(m,fore,p,p+.139*(hand-elbow),r,r-.009,'624335' if elite else '553d37',
             BRONZE if elite else EDGE)
        for i in range(8 if elite else 4):
            a=i*tau/(8 if elite else 4)
            out=tangent*cos(a)+np.cross(axis,tangent)*sin(a)
            cabochon(m,fore,p+.066*(hand-elbow)+(r-.004)*out,out,.012,GOLD if elite else EDGE)
    fingers(m,grip,hand,s,d,rust,2.38,SKIN)


def bull_leg(m,thigh,shin,hoof,hip,knee,ankle,s,hair,rust,elite):
    side=s*Z
    muscle(m,thigh,hip+.061*side,knee+.037*side,.078,.099,rust,FUR)
    muscle(m,shin,knee,ankle+v(-.052,.072),.089,.087,hair,FUR)
    wrap(m,shin,ankle+.025*Y,ankle+.093*Y,.093,.104,BOOT,BRONZE if elite else BELT)
    for j in range(7):
        a=tau*j/7
        out=v(cos(a),0,sin(a))
        if elite:
            cabochon(m,shin,ankle+.059*Y+.098*out,out,.012,GOLD)
        p=ankle+.079*out+.032*Y
        shag(m,shin,p,p+.026*out-.055*Y,.026,out,rust,hair,a)
    for t in SIDES:
        toe=ankle+v(.049,-.089,.05*t)
        m.loft(hoof,INK,[(toe,.115,.047),(toe+.008*Y,.124,.05,'554744'),
               (toe+.031*Y,.121,.049),(toe+.063*Y,.098,.046,'594e4e'),
               (ankle-.017*X+.028*t*Z,.067,.041)],22,SKIN,smooth=3)


def labrys(m,haft,pivot,top,d,cross,broad,elite):
    # Sharpened convex edge, thick shoulder and crescent-shaped cutouts.
    # Loft across a varying thickness profile along the axis of the haft.
    scale=1.22 if elite else .935
    for s in SIDES:
        across=cross*s*scale
        n=47
        start=len(m.xyz)
        section=[(0,.27),(.033,.71),(.11,.87),(.35,1),(.62,.95),(.76,.88),
                 (.81,.82),(.837,.83),(.974,.11),(1,0)]
        section += [(w,-h) for w,h in section[-2:0:-1]]+[(0,-.27)]
        for i in range(n):
            t=i/(n-1)*2-1
            r=abs(t)
            inn=.028+.098*(1-(1-r)**3)-.021*r**9
            outer=.263-.131*r**2.29
            for w,h in section:
                col=PALE if w>.942 else STEEL if w>.814 else '4b4142' if elite else SLATE
                p=top+.211*t*d+(inn+(outer-inn)*w)*across+s*broad*(.027-.019*r*r)*h
                m.point(haft,p,col,POLISH)
            if i:
                m.join(start+(i-1)*len(section),len(section))
        close(m,start,len(section))
        # Follow the forged blade on both faces. Run a narrow line of
        # inlay just inside the bright grind, widening at the two horns.
        blades = np.asarray(m.xyz[start:]).reshape(n,len(section),3)
        for normal,col in ((s*broad,5),(-s*broad,-6)):
            path = []
            for row in range(n):
                p = blades[row,col]
                path.append(p+.0009*normal)
            cord(m,haft,path,[.0017+.0009*cos(j*tau/(n-1)) for j in range(n)],
                 BRONZE if elite else INK,POLISH,8,GOLD if elite else SLATE,steps=2)
            for j in range(4,n-4,3):
                a = blades[j,col]+.001*normal
                b = blades[j-1,col-np.sign(col)]+.0007*normal
                c = blades[j,col-2*np.sign(col)]+.001*normal
                cord(m,haft,[a,b,c],[.0014,.0026,.00071],BRONZE if elite else INK,
                     POLISH,7,GOLD if elite else STEEL)
        # Damascened chevrons follow the arc, on both sides.
        for sign in SIDES:
            for j in SIDES:
                points=[top+a*across+j*b*d+sign*z*broad for a,b,z in [
                       (.063,.02,.026),(.167,.024,.026),(.15,.089,.023),(.179,.069,.023),
                       (.196,.021,.025),(.202,.068,.021),(.153,.141,.017)]]
                cord(m,haft,points,[.005]*len(points),GOLD if elite else EDGE,POLISH,7,steps=1)
    for j in range(24):
        a=pivot+(.032*j-.299)*d
        m.tube(haft,BOOT,a,a+.027*d,.037,.036,17,LEATHER)
        # An asymmetric wrap compressed under the fists. A raised welt
        # closes the joint and follows the pitch of the leather strip.
        welt = []
        for k in range(25):
            angle=tau*k/24
            welt.append(a+.032*(k/24)*d+.0368*(cross*cos(angle)+broad*sin(angle)))
        cord(m,haft,welt,[.0021]*25,'865646',LEATHER,7,BOOT,steps=1)
    for t in (-.351,.503,.631,.732):
        p=pivot+t*d
        r=.076 if t>0 else .052
        wrap(m,haft,p,p+.049*d,r,r*.94,BRONZE if elite else SLATE,GOLD if elite else EDGE,POLISH)
    m.spike(haft,GOLD if elite else STEEL,top+.121*d,top+.202*d,.043,METAL,16)


def cat_face(m,head,jaw,neck,p,fur,mane,bib,jungle,elite):
    # The frontal ridge blends into the whisker pads and a triangular nose.
    m.loft(head,fur,[(p+v(.065,.065),.059,.083),
           (p+v(.101,.046),.054,.064),(p+v(.166,.012),.039,.044),
           (p+v(.209,-.018),.036,.058,bib)],23,FUR,X,Y,smooth=3)
    m.loft(head,'2a171c',[(p+v(.239,-.067),.019,.009),
           (p+v(.242,-.043),.021,.044),(p+v(.232,-.026),.043,.061,'483031'),
           (p+v(.211,-.014),.03,.033)],20,SKIN,smooth=3)
    # The curled tongue and the thin black gum ridge follow the lower jaw.
    muscle(m,jaw,p+v(.051,-.131),p+v(.213,-.139),.058,.026,'a75b5b',SKIN)
    cord(m,jaw,[p+v(.084,-.116),p+v(.156,-.113),p+v(.192,-.124)],
         [.002,.004,.002],'6f3637',SKIN)
    for s in SIDES:
        side=s*Z
        eye=p+v(.125,.032,.111*s)
        animal_eye(m,head,eye,X+.8*side,'ffd43d' if jungle else 'd99b42',
                   .025,mane,FUR,jungle and elite,True)
        # Dark tear stripe around the lower orbit, carried into the lip.
        cord(m,head,[eye+v(.021,.002,-.021*s),eye+v(.023,-.013,-.009*s),
             eye+v(.003,-.022,.012*s),eye+v(-.044,-.016,.031*s)],
             [.005,.009,.006,.002],mane,FUR,11,fur)
        for j in range(4):
            a=p+v(.21-.017*j,.012+.009*j,.002*s)
            cord(m,head,[a,a+v(.004,.002,.021*s),a+v(.003,-.009,.042*s),
                 a+v(.005,-.032,.053*s)], [.002,.005,.007,.002],fur,FUR,10,mane)
        a=eye+v(.027,.005,-.037*s)
        cord(m,head,[a,eye+v(.007,.023,-.004*s),eye+v(-.046,.044,.032*s),
             eye+v(-.089,.053,.05*s)], [.008,.013,.017,.007],fur,FUR,14,mane)
        for j in range(5):
            a=p+v(.106-j*.013,.072+.01*j,.069*s)
            shag(m,head,a,a+v(-.113,.059,.068*s),.024,Y,fur,mane,j)
        ear=p+v(-.058,.083 if jungle else .123,.121*s)
        leaf(m,head,ear+v(.047,-.034),ear+v(-.013,.111,.051*s),
             .049,X,'703f36',mane,SKIN,.39)
        cord(m,head,[ear+v(.037,-.014,-.047*s),ear+v(.036,.054,-.02*s),
             ear+v(-.009,.101,.039*s),ear+v(.011,.063,.071*s),
             ear+v(.034,-.012,.052*s)], [.021,.013,.008,.017,.013],mane,FUR,12,fur)
        for j in range(5):
            a=ear+v(.045,.004,.014*j*s)
            leaf(m,head,a,a+v(.025,.051-.006*j,.023*s),.009,X,bib,mane,FUR)
        cord(m,head,[p+v(.267,-.037,.013*s),p+v(.266,-.032,.031*s),p+v(.256,-.027,.049*s)],
             [.004,.009,.006],INK,SKIN,10)
        m.loft(head,fur,[(p+v(.101,-.041,.089*s),.024,.035),
               (p+v(.146,-.054,.081*s),.047,.048),
               (p+v(.191,-.063,.068*s),.047,.05,bib),
               (p+v(.222,-.072,.053*s),.039,.047,bib),
               (p+v(.244,-.073,.043*s),.028,.037,bib),
               (p+v(.249,-.063,.028*s),.013,.021,bib)],24,FUR,X,Y,smooth=4)
        upper=[p+v(.248,-.072),p+v(.244,-.1,.033*s),p+v(.21,-.11,.073*s),
               p+v(.163,-.093,.106*s),p+v(.109,-.083,.116*s),p+v(.069,-.101,.129*s)]
        cord(m,head,upper,[.006,.009,.01,.011,.014,.006],'27171c',SKIN,14,mane)
        lower=[p+v(.21,-.147),p+v(.197,-.143,.053*s),p+v(.144,-.142,.092*s),
               p+v(.076,-.131,.109*s),p+v(.038,-.092,.109*s)]
        cord(m,jaw,lower,[.006,.008,.013,.022,.012],'201317',SKIN,14,'723136')
        # A triangular fold of skin at the back seals the cheek in profile.
        m.loft(jaw,'63262d',[(p+v(.035,-.106,.084*s),.026,.028),
               (p+v(.081,-.103,.091*s),.043,.022),
               (p+v(.142,-.114,.09*s),.039,.011)],16,SKIN,X,Y,smooth=3)
        for j in range(4):
            for i in range(3):
                a=p+v(.218-.019*i,-.046-.013*j,.093*s+.012*i*s)
                m.oval(head,mane,a,(.004,.003,.004),6,FUR)
                if i==1:
                    cord(m,head,[a,a+v(.035,-.007,.037*s),
                         a+v(.054-.017*j,-.026-.012*j,.089*s),
                         a+v(.024-.022*j,-.054-.014*j,.148*s)],
                         [.0014,.0011,.0008,.00028],LINEN,FUR,6,PALE)
        for j in range(7):
            a=p+v(.188-.017*j,-.149,.074*s)
            shag(m,jaw,a,a+v(-.043,-.063-.027*sin(j),.013*s),.017,side,bib,fur,j)
        # Exposed lower canine and two rows of incisors between the lips.
        cord(m,jaw,[p+v(.178,-.148,.069*s),p+v(.19,-.126,.076*s),
             p+v(.195,-.083,.073*s)], [.019,.013,.001],BONE,SKIN,12,IVORY)
        for j in range(4):
            a=p+v(.212,-.105,(.007+.014*j)*s)
            m.spike(head,BONE,a,a+v(-.005,-.025),.008,SKIN,12)
            b=p+v(.202,-.158,(.007+.014*j)*s)
            m.spike(jaw,BONE,b,b+v(.005,.023),.008,SKIN,12)
        # Tight tufts behind the whisker pad grow into a loose cheek ruff.
        for i in range(26):
            t=i/25
            a=p+v(.082-.021*cos(5*i),.106-.215*t,(.107+.041*sin(t*3))*s)
            w=.027*sin(i*1.74)
            tress(m,head,[a,a+v(-.036,.022-.047*t,.023*s),
                  a+v(-.102,.046-.091*t,(.046+w*.5)*s),
                  a+v(-.154+w,.059-.172*t,.063*s),
                  a+v(-.192+w,.089-.235*t,(.059+w)*s)],
                  [.005,.018,.015,.009,.00041],bib if jungle and t>.53 else fur,mane,i)
        for i in range(10):
            a=p+v(.046-.022*(i%3),.096-.022*i,.137*s)
            shag(m,head,a,a+v(-.159,.062-.016*i,.072*s),.039,side,
                 bib if jungle and i>3 else fur,mane,i)
    if jungle:
        for i in range(7):
            a=v(-.331+.083*i,.587+.011*i)
            if elite:
                cord(m,0,[a,a+v(-.021,.058),a+v(-.049,.101),a+v(-.091,.119)],
                     [.029,.031,.016,.001],'72523a',SKIN,10,BONE)
            for s in SIDES:
                b=a+v(-.061,.041,.119*s)
                shag(m,0,a,b,.023,Y,fur,mane,2*i)
    else:
        # Uneven guard hairs over the short undercoat. Vary length with the
        # turn of the neck to avoid a regular fan around the skull.
        for i in range(118):
            angle=tau*i/118
            d=v(0,cos(angle),sin(angle))
            u=np.cross(X,d)
            a=p+v(.043,-.021)+(.127+.012*cos(i*9))*d
            w=.036*sin(i*2.18)
            v1=.035*cos(i*3.1)
            path=[a,a+v(-.056,.016)+.078*d+w*.4*u,
                  a+v(-.138,-.008)+(.117+v1*.38)*d+w*u,
                  a+v(-.243+w,-.065)+(.139+v1)*d+.038*u,
                  a+v(-.311+w,-.123+w)+(.127+v1)*d+w*u,
                  a+v(-.354+2*w,-.213+v1)+(.114+v1)*d]
            tress(m,neck,path,[.008,.021,.024,.016,.009,.00043],
                  mane,fur if i%5 else '9d5838' if not elite else '8b3740',i)
        for i in range(40):
            angle=tau*i/40
            d=v(0,cos(angle),sin(angle))
            a=p+v(.012,-.024)+.154*d
            b=a+v(-.267,-.083+.038*sin(i*2.7))+.13*d
            shag(m,neck,a,b,.044,d,fur,mane,angle)
            a=p-.119*X+.202*d
            b=a+v(-.245,-.191+.034*sin(2.3*i))+.039*d
            shag(m,neck,a,b,.039,d,mane,fur,angle)
        for i in range(-9,10):
            a=p+v(.033,-.126,.021*i)
            b=a+v(-.078,-.369+.061*sin(i*1.41),.003*i)
            shag(m,neck,a,b,.031,X,fur,mane,i)


def paw(m, joint, ankle, fur, bib, front):
    scale=1 if front else .86
    muscle(m,joint,ankle-.042*X,ankle+v(.091,-.029)*scale,
           .065*scale,.052*scale,bib,FUR)
    for j in (-1.5,-.5,.5,1.5):
        a=ankle+v(.024,-.017,.018*j)*scale
        q=ankle+v(.146-.012*abs(j),-.042,.039*j)*scale
        muscle(m,joint,a,q,.027*scale,.034*scale,fur,FUR,n=12,edge=bib)
        cord(m,joint,[q-.015*X,q+v(.004,.009),q+v(.024,.005),q+v(.034,-.014),
             q+v(.032,-.018)],[.014,.013,.009,.005,.0008],BOOT,SKIN,12,BONE)
        for k in (-1,0,1):
            b=q+v(-.058,.031,.009*k)
            tress(m,joint,[b,b+v(.026,.006,.004*k),b+v(.043,-.004,.003*k),
                  b+v(.061,-.019,.005*k)],[.004,.009,.006,.0004],fur,bib,k)


def hind_leg(m,s,fur,mane,bib,jungle):
    thigh,shin,foot=range(len(m.joints)-3,len(m.joints))
    hip,hock,ankle=[m.joints[j][2] for j in (thigh,shin,foot)]
    side=s*Z
    muscle(m,thigh,hip+.108*Y,hip+v(.063,-.243,.046*s),.116,.122,fur,FUR,n=22)
    muscle(m,thigh,hip+v(-.029,.025,.069*s),hock,.068,.071,fur,FUR,n=15)
    muscle(m,shin,hock+.038*Y,ankle-.024*Y,.047,.049,fur,FUR)
    for i in range(5):
        a=hip+v(-.086+.039*i,.062,.088*s)
        if jungle:
            cord(m,thigh,[a,a+v(-.033,-.032,.024*s),a+v(-.031,-.102,.021*s),
                 a+v(.032,-.142,.015*s)], [.005,.012,.014,.002],mane,FUR,8)
        else:
            shag(m,thigh,a,a+v(-.078,-.141,.017*s),.028,side,fur,mane,i)
    paw(m,foot,ankle,fur,bib,False)


def front_leg(m,s,arm,fore,foot,root,elbow,ankle,fur,mane,bib,jungle):
    side=Z*s
    muscle(m,arm,root+v(-.028,.116),elbow-.047*Y,.089,.111,fur,FUR,n=23)
    muscle(m,fore,elbow+.059*Y,ankle-.022*Y,.071,.074,fur,FUR,n=18)
    for j in range(3):
        a=elbow+v(.043-.037*j,0,.05*s)
        cord(m,fore,[a,.57*a+.43*ankle+v(.021,.016,.031*s),ankle+v(.013,.029,.048*s)],
             [.013,.019,.011],fur,FUR,9,bib)
    if jungle:
        for i in range(5):
            t=.11+.162*i
            p=t*elbow+(1-t)*ankle
            q=t*root+(1-t)*elbow
            for joint,c,r in ((fore,p,.067),(arm,q,.097)):
                cord(m,joint,[c+r*X,c+v(.64*r,.016,.71*r*s),c+v(.031,.01,r*s),
                     c+v(-.058,-.024,.81*r*s)], [.004,.011,.014,.003],mane,FUR,9)
    paw(m,foot,ankle,fur,bib,True)


def bat_wing(m, wing, fore, fan, root, elbow, hub, s, elite):
    # An upper arm emerges from the shoulder blade, then turns back towards
    # the long metacarpals. The sail is pinched at the elbow on the upstroke.
    side=s*Z
    membrane='542834' if elite else '573a3a'
    muscle(m,wing,root-.054*Y,elbow+.037*Y,.071,.083,membrane,SKIN,n=19)
    muscle(m,fore,elbow-.067*Y,hub+.023*Y,.057,.063,membrane,SKIN,n=19)
    cord(m,fan,[hub,hub+v(.057,.014),hub+v(.094,-.008),hub+v(.103,-.063)],
         [.041,.028,.017,.001],BOOT,SKIN,14,BONE)
    tips=[v(-.447,1.279,.649*s),v(-.644,1.061,.784*s),
          v(-.586,.885,.644*s),v(-.397,.674,.467*s),v(-.166,.572,.301*s),root]
    def rib(i,t):
        arc=v(-.1+.018*i,.037+.014*i,.063*s) if i<5 else elbow-.5*(hub+root)
        return (1-t)*hub+t*tips[i]+4*t*(1-t)*arc
    for i in range(6):
        if i<5:
            cord(m,fan,[rib(i,j/9) for j in range(10)],
                 [.034,.031,.024,.021,.019,.017,.015,.013,.01,.002],
                 '40252b',SKIN,12,'865c53',steps=2)
        if not i:
            continue
        def web(u,t):
            f=4*u*(1-u)
            t=t*(1-.18*f*t**4)
            return (1-u)*rib(i-1,t)+u*rib(i,t)-v(.016,.017,.052*s)*f*sin(2.94*t)
        n=unit(np.cross(web(1,.59)-web(0,.59),web(.5,.9)-hub))
        nu,nt=24,30
        start=len(m.xyz)
        stride=(nu+1)*(nt+1)
        for sign in SIDES:
            for j in range(nt+1):
                for k in range(nu+1):
                    u,t=k/nu,.042+.958*j/nt
                    p=web(u,t)
                    # Longitudinal folds follow the pull of each finger,
                    # thinning and fraying at the free edge of the web.
                    ripple=sin(u*32+2.7*t+.82*sin(13*t+u))
                    tension=sin(17*u+1.6*t+.6*i)
                    fold=ripple*.003+tension*.006
                    p+=n*(fold*4*u*(1-u)*t)
                    if i<5:
                        p+=Y*(t**9*.012*sin(19*u+2.7*i)*sin(u*tau*.5))
                    if i==5:
                        joint=blend(fan,fore,u*t*1.74) if t<.51 else blend(fan,wing,u*t)
                    else:
                        joint=fan
                    dye=membrane if 1<k<nu-1 else '362328'
                    jx=m.point(joint,p+.004*sign*n,dye,9)
                    m.colours[jx]*=.78+.11*ripple+.14*tension+.27*t*t
        for j in range(nt):
            for k in range(nu):
                a=start+j*(nu+1)+k
                b=a+nu+1
                m.tris.extend([(a,b,a+1),(b,b+1,a+1),
                               (a+stride,a+stride+1,b+stride),(b+stride,a+stride+1,b+stride+1)])
        border=([start+k for k in range(nu)]+[start+nu+k*(nu+1) for k in range(nt)]
                +[start+stride-k-1 for k in range(nu)]+[start+(nt-k)*(nu+1) for k in range(nt)])
        for a,b in zip(border,border[1:]+border[:1]):
            m.tris.extend([(a,b,a+stride),(b,b+stride,a+stride)])
        if i<5:
            for sign in SIDES:
                # Smaller veins branch toward the curved trailing edge.
                for j in range(3):
                    u=.19+.26*j
                    path=[web(.04+.014*j,.18),web(.12*u,.34),web(.58*u,.59),
                          web(.81*u,.74),web(u,.96)]
                    cord(m,fan,[p+.004*sign*n for p in path],
                         [.004,.004,.003,.002,.00043],'492b30',SKIN,7,'754441')
                    q=path[2]+.004*sign*n
                    cord(m,fan,[q,web(.62*u+.12,.69)+.005*sign*n,
                         web(.73*u+.17,.86)+.004*sign*n],
                         [.0024,.0016,.00039],'543034',SKIN,6,'7b4c42')
            for k in range(4):
                t=.244+.12*k
                cord(m,fan,[web(.02,t),web(.158,t+.091),web(.27,t+.127),web(.386,t+.241)],
                     [.005,.004,.003,.0004],'79524c',SKIN,6)


def sting_plate(m, bone, a, b, r, venom):
    # Each overlapping shell returns under the next. Two raised ridges
    # follow the sides of each section into a small backward barb.
    m.loft(bone,venom,[(a+t*(b-a),r*x,r*x,col) for t,x,col in [
           (-.092,.64,INK),(.021,.86,INK),(.078,1,venom),(.264,1.066,venom),
           (.61,1.181,venom),(.793,1.138,venom),(.877,1.079,'80514d'),
           (.923,.942,INK),(1.019,.73,INK)]],23,SCALES,b-a,Z,smooth=2)
    for s in SIDES:
        out=s*Z
        cord(m,bone,[a+.88*r*out,.5*(a+b)+1.16*r*out,b+1.23*r*out],
             [.005,.013,.002],INK,SCALES,9,venom)
    d=unit(b-a)
    across=np.cross(d,Z)
    for i in range(10):
        angle=tau*i/10
        out=Z*cos(angle)+across*sin(angle)
        path=[a+.83*r*out,a+.26*(b-a)+1.068*r*out,
              a+.59*(b-a)+1.19*r*out,a+.84*(b-a)+1.127*r*out,
              b+.89*r*out]
        cord(m,bone,path,[.002,.005,.007,.004,.001],INK,SCALES,8,'945442')
        if i%2==0:
            p=path[2]
            cord(m,bone,[p-.016*out,p+.012*out,p+.044*d+.028*out],
                 [.019,.013,.0007],venom,SCALES,10,'a57e65')
