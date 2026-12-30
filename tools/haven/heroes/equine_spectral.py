"""Bay of exposed ribs, articulated skull, mourning tack and cold-fire mane."""
from math import sin, cos

import numpy as np

from equine_detail import _lock
from roster.necro_sculpt import ball, curve, ring, tatter, ribbon, BONE_SURFACE
from skin import LIGHT, METAL, SIDES, X, Y, Z, Skin, colour, unit, v

IRON, DARK, EDGE = '534c50', '25212a', 'b7a593'
BONE, SHADOW = 'ead8b8', '292126'
HIDE, ASH = '453534', 'a38b73'


def _bone(m, joint, line, width):
    """Waisted shaft, with condyles at each end and shade at the joint."""
    curve(m,joint,line,width,(ASH,BONE,BONE,'c8ac8c',BONE,BONE,ASH),
          BONE_SURFACE,Z,1.08,19,4)


def _leg(m, s, front):
    root = v(.409 if front else -.417, .543, s*.123)
    if front:
        knee = v(.461,.274,.14) if s>0 else v(.247,.255,-.109)
        ankle = v(.572,.085,.141) if s>0 else v(.169,.085,-.112)
        elbow = v(.291 if s>0 else .244,.41,.162*s)
    else:
        knee = v(-.563,.259,.12) if s>0 else v(-.385,.27,-.128)
        ankle = v(-.671,.085,.12) if s>0 else v(-.293,.085,-.138)
        elbow = v(-.403 if s>0 else -.297,.391,.142*s)
    thigh = m.bone('Foreleg' if front else 'Haunch',0,root,s)
    shank = m.bone('Hoof' if front else 'Hock',thigh,knee,s)
    for bone,a,b,r in ((thigh,root,elbow,28),(thigh,elbow,knee,21),(shank,knee,ankle,16)):
        bend=unit(np.cross(b-a,Z))
        line=[a+(b-a)*t+.007*sin(3.14*t)*bend for t in (0,.09,.26,.55,.78,.92,1)]
        _bone(m,bone,line,[r*k for k in (1.07,1.14,.91,.79,.92,1.17,1.06)])
        # Vary the width from the elbow through the narrower fetlock.
        joint = .019 if bone==shank else .022 if r==21 else .027
        ball(m,bone,b,(joint,1.08*joint,.89*joint),BONE,BONE_SURFACE,18,12)
        if bone==thigh:
            curve(m,bone,[a+.018*s*Z,line[2]+.019*s*Z,line[4]+.017*s*Z,b+.014*s*Z],
                  (9,5,4,9),'cbb696',BONE_SURFACE,n=12,smooth=5)
    axis=unit(knee-ankle)
    m.loft(shank,IRON,[(ankle+u*(knee-ankle),r,r*.94,c) for u,r,c in (
        (.08,.03,DARK),(.13,.034,EDGE),(.19,.03,IRON),(.45,.024,'373037'),
        (.67,.027,IRON),(.71,.03,EDGE),(.75,.028,DARK))],24,METAL,axis,Z,smooth=3)
    base=ankle+v(.029,-.085)
    m.loft(shank,DARK,[(base+v(dx,y),rx,rz,c) for y,dx,rx,rz,c in (
        (0,0,.052,.04,DARK),(.008,-.002,.054,.04,'40353a'),(.014,-.004,.053,.039,IRON),
        (.046,-.016,.043,.033,'342e34'),(.052,-.018,.039,.033,EDGE),
        (.064,-.023,.031,.027,ASH),(.084,-.029,.023,.024,BONE))],28,METAL,smooth=3)


def _skull(m,head):
    p=v(.583,1.034)
    axis=unit(.62*X-.79*Y)
    brow=unit(.79*X+.62*Y)
    jaw=m.bone('Jaw',head,p-.081*brow)
    # Hollow the orbital, temporal and nasal fossae into one continuous bone.
    start=len(m.xyz)
    m.loft(head,BONE,[(p+h*axis+b*brow,w,d) for h,b,w,d in (
        (-.111,0,.032,.029),(-.082,0,.081,.075),(-.032,0,.104,.096),
        (.027,0,.112,.098),(.081,.007,.101,.084),(.132,.026,.072,.062),
        (.186,.029,.063,.056),(.229,.025,.048,.045),(.269,.014,.042,.032),
        (.302,-.005,.046,.026),(.315,-.01,.026,.015))],
        80,BONE_SURFACE,axis,Z,smooth=12)
    pts=np.asarray(m.xyz[start:])
    h=(pts-p)@axis
    y=(pts-p)@brow
    z=pts[:,2]
    def cavity(x,b,w,d):
        r=((h-x)/w)**2+((y-b)/d)**2
        return np.exp(-np.minimum(40,r**2.5))
    orbit=cavity(.042,.032,.04,.027)
    temple=cavity(-.046,.008,.029,.021)
    nasal=cavity(.236,.043,.048,.017)
    hollows=cavity(.115,.017,.017,.011)+cavity(.163,.005,.014,.01)+cavity(.194,.002,.009,.007)
    depth=np.minimum(1,orbit+temple+nasal+hollows)
    z*=1-.47*orbit-.31*temple-.62*nasal-.36*hollows
    patina=.83+.072*np.cos(163*h+37*y)+.046*np.cos(89*y-358*h)
    patina-=.14*np.exp(-((y+.03)/.035)**2)
    pigment=colour(BONE)*patina[:,None]
    m.colours[start:]=list(pigment*(1-depth[:,None])**2+colour(SHADOW)*depth[:,None])
    m.xyz[start:]=list(pts)
    for s in SIDES:
        side=s*Z
        def at(t,lateral,width):
            return p+axis*t+brow*lateral+side*width
        eye=at(.041,.032,.07)
        ball(m,head,eye,(.03,.024,.012),'164755',BONE_SURFACE,21,14)
        curve(m,head,[eye+.014*side+t*axis+t*.31*brow for t in (-.023,-.01,0,.012,.021)],
              (1,9,12,8,1),('11687b','1aa2bd','8be7fa','32acca','185a71'),LIGHT,side,.88,16,4)
        # A broken orbital shelf flows from the metal brow into the cheek.
        curve(m,head,[at(-.048,.035,.086),at(-.009,.052,.095),at(.033,.065,.09),
              at(.072,.048,.083),at(.09,.022,.079),at(.118,.012,.066)],
              (3,12,10,7,5,1),(ASH,BONE,'bdab8a',BONE,ASH,BONE),BONE_SURFACE,n=16,smooth=5)
        curve(m,head,[at(-.045,-.011,.092),at(.009,.001,.109),at(.047,-.004,.104),
              at(.082,-.006,.089),at(.104,.006,.078)],(4,8,5,4,1),ASH,BONE_SURFACE,n=12,smooth=4)
        curve(m,head,[at(-.079,-.012,.066),at(-.031,-.032,.094),at(.033,-.03,.099),
              at(.119,-.017,.069),at(.173,-.017,.054)],(14,18,11,7,2),BONE,BONE_SURFACE,n=14,smooth=6)
        curve(m,head,[at(.103,.078,.044),at(.176,.079,.031),at(.233,.068,.025),
              at(.274,.047,.015)],(10,9,6,1),BONE,BONE_SURFACE,n=12,smooth=5)
        curve(m,jaw,[at(-.044,-.029,.058),at(-.005,-.09,.068),at(.053,-.104,.064),
              at(.137,-.09,.049),at(.238,-.078,.034),at(.306,-.057,.012)],
              (24,33,26,13,9,14),BONE,BONE_SURFACE,n=18,smooth=6)
        for i in range(8):
            t=.088+.013*i if i<5 else .28+.011*(i-5)
            root=at(t,-.029 if i<5 else -.021,.046 if i<5 else .031-.007*(i-5))
            m.loft(head,'d5c6a9',[(root-brow*d,r,r*.79,c) for d,r,c in (
                 (0,.009,ASH),(.022,.008,BONE),(.031+.004*cos(i),.006,'f3e8cc'))],
                 10,BONE_SURFACE,-brow,Z,smooth=3)
        strap=[at(-.093,.025,.062),at(-.055,-.023,.093),at(.012,-.069,.083),
               at(.107,-.081,.059),at(.211,-.079,.047)]
        _strap(m,head,strap,side,.009)
        ring(m,head,strap[-1],X,Y,.021,.021,4,EDGE)
        line=[strap[-1],v(.623,.707,.119*s),v(.427,.695,.163*s),v(.114,.768,.119*s)]
        curve(m,head,line,(5,7,7,6),HIDE,7,Y,.72,12,8)
        curve(m,head,[q+.004*side+.004*Y for q in line],1.2,EDGE,METAL,n=7,smooth=7)
        # A fluted two-piece chamfron. Project the angular temple piece
        # behind the socket so the hollow remains legible from the side.
        for i in range(2):
            def surface(u,t):
                length=.118-.036*u+.014*cos(6.28*u)
                distance=-.124+.087*i-.022*u*u+t*length
                lift=.067+.042*i+.038*t-.038*i*t-.068*u*u
                lift+=.012*abs(2*u-1)+.009*sin(u*6.28)**2
                return at(distance,lift,(.112-.031*max(0,t+i-1))*u)
            for j in range(17):
                row=len(m.xyz)
                for k in range(25):
                    dye=EDGE if k==24 or j==16 else DARK if k==23 or j==15 else IRON
                    m.point(head,surface(k/24,j/16),dye,METAL)
                    if j and k:
                        n=row+k
                        faces=((n-26,n-25,n),(n-26,n,n-1))
                        m.tris.extend(faces if s>0 else (face[::-1] for face in faces))
            curve(m,head,[surface(k/24,1) for k in range(25)],2.8,EDGE,METAL,n=8,smooth=1)
            point=surface(.84,.24)
            curve(m,head,[point+.05*axis,point,point-.034*axis+.011*brow,
                  point-.071*axis+.021*brow+.011*side],(4,18,13,1),IRON,METAL,n=12,smooth=5)
            ball(m,head,surface(.73,.65),(.007,.007,.007),EDGE,METAL)
    for i in range(3):
        q=p+v(-.048-.064*i,.058-.028*i)
        curve(m,head,[q-.05*Y,q,q+v(-.037,.034),q+v(-.069,.061-.018*i)],
              (28,34,17,1),IRON,METAL,n=16,smooth=5)


def _strap(m,bone,line,side,w):
    curve(m,bone,line,w*1000,HIDE,7,Y,.54,16,6)
    for k in SIDES:
        curve(m,bone,[p+side*.49*w+Y*k*.84*w for p in line],1.65,EDGE,METAL,n=7,smooth=6)
    for p in line[1:-1]:
        ball(m,bone,p+side*.53*w,(.005,.005,.004),EDGE,METAL)


def _thorax(m,neck):
    curve(m,0,[v(-.479,.59),v(-.354,.655),v(-.098,.637),v(.234,.666),v(.383,.614)],
          (42,49,32,55,43),BONE,BONE_SURFACE,n=19,smooth=6)
    curve(m,neck,[v(.349,.563),v(.383,.762),v(.419,.922),v(.537,1.021)],
          (64,48,41,43),'594537',BONE_SURFACE,n=23,smooth=7)
    for i in range(10):
        t=i/9
        p=v(.358+.071*t+.095*t**4,.602+.412*t)
        ball(m,neck,p,(.064-.015*t,.034,.058-.014*t),ASH,BONE_SURFACE,20,10)
        for s in SIDES:
            curve(m,neck,[p,p+v(.029,.002,.048*s),p+v(.046,-.026-.01*cos(i),.054*s)],
                  (24,23,8),('84735b',BONE,'a48b6d'),BONE_SURFACE,n=12,smooth=4)
    for s in SIDES:
        side=s*Z
        # The two fans sweep around a hollow thorax. Recessed cold light
        # belongs to the inside of each rib and fades towards the sternum.
        for j in range(11):
            t=j/10
            x=-.102+.49*t
            w=(.145+.056*sin(2.84*t))*s
            line=[v(x,.657),v(x-.048,.629,w*.61),v(x-.064,.566,w*.94),
                  v(x-.063,.495,w),v(x-.041,.41,w*.88),v(x+.014,.366,w*.61),
                  v(x+.04,.349,.013*s)]
            start=len(m.xyz)
            breadth=.8+.36*sin(2.84*t)
            curve(m,0,line,[breadth*r for r in (12,13,13,12,11,8,6)],BONE,BONE_SURFACE,X,.74,16,6)
            pts=np.asarray(m.xyz[start:])
            x,y,z=pts.T
            fall=np.exp(-((y-.497)/.123)**2)
            dye=np.asarray(m.colours[start:])
            dye*=.72+.24*np.abs(z[:,None]/w)
            dye+=fall[:,None]*colour('2f9da8')*.23
            m.colours[start:]=list(dye)
            if j in (0,10):
                continue
            line=[p-.052*side for p in line[1:-1]]
            curve(m,0,line,(3,10,14,9,2),'1f8a9e',LIGHT,X,.61,12,6)
        _strap(m,0,[v(.038,.696,.118*s),v(.151,.674,.19*s),v(.26,.605,.21*s),
                     v(.385,.544,.179*s),v(.453,.527,.105*s),v(.466,.535)],side,.021)
        for i in range(12):
            p=v(-.491+.046*i,.643,.115*s)
            q=p+v(-.104,-.282-.179*sin(i*1.41)**2,.082*s)
            tatter(m,0,p,q,side,.072,'494449',DARK,.084,.085)
        for i in range(6):
            p=v(.366+.012*i,.553,.084*s)
            tatter(m,0,p,p+v(-.032,-.18-.092*sin(i*1.54)**2,.034*s),
                   side,.036,'43393b',DARK,.026,.076)
        for j in range(6):
            p=v(.302+.024*j,.653+.059*j,.074*s)
            tatter(m,neck,p,p+v(-.094,-.095-.026*sin(j),.024*s),
                   side,.036,'383035',DARK,.015,.038)
        for i in range(4):
            q=v(.458-.055*i,.999-.072*i,.096*s)
            ribbon(m,neck,[q+.047*X,q+.019*side,q-.064*X,q-.143*X-.054*Y],
                   [.003,.042,.035,.001],side,IRON,DARK,METAL,18,0,1,EDGE)
    pin=v(.473,.533)
    ball(m,0,pin,(.034,.041,.039),EDGE,METAL,22,14)
    ball(m,0,pin-.031*Y,(.027,.03,.021),EDGE,METAL,16,12)
    for s in SIDES:
        ball(m,0,pin+v(.028,.004,.018*s),(.008,.015,.013),SHADOW,METAL)


def _hair(m,neck,tail):
    for s in SIDES:
        # Loose guard hairs blow across the plates and break up the crest.
        for i in range(24):
            t=i/23
            a=v(.528-.145*t,1.05-.232*t,.041*s)
            wave=.023*sin(2.4*i)
            line=[a,a+v(-.044,.045+wave,.033*s),a+v(-.095,.046+wave,.057*s),
                  a+v(-.132,.014,.079*s),a+v(-.154,-.027-wave,.094*s),
                  a+v(-.172,-.058-wave,.1*s),a+v(-.205-.028*sin(i),-.091+wave,.109*s)]
            _lock(m,neck,line,[6,13,12,10,7,4,.45],DARK,'837e84',i)
        for i in range(40):
            t=i/39
            phase=2.397*i
            wave=sin(phase)
            a=v(.518-.19*t,1.064-.349*t**1.5,.032*s)
            b=v(-.437,.623,.059*s*t)
            glow=i%7==0
            tint='403b40' if i%3 else DARK
            r=6.9 if glow else 11+4*cos(phase)
            reach=.211+.036*cos(phase)
            line=[a,a+v(-.065,.044+.019*wave,.023*s),a+v(-.118,.021+.032*wave,.036*s),
                  a+v(-.144,-.015+.026*wave,.056*s),a+v(-.188,-.047+.04*wave,.071*s),
                  a+v(-reach,-.139+.053*wave,.096*s)]
            radii=[.5 if glow else r,1.26*r,1.12*r,.82*r,.45*r,.5]
            path=[b,b+v(-.154,.076+.038*wave,.022*s),b+v(-.25,-.011+.055*wave,.044*s),
                  b+v(-.317+.055*wave,-.171+.081*t,.046*s),
                  b+v(-.382+.052*wave,-.272+.094*t,.047*s),
                  b+v(-.453+.037*wave,-.395+.139*t,.026*s),
                  b+v(-.497+.121*t,-.46+.085*t+.041*wave,.017*s),
                  b+v(-.522+.149*t+.047*cos(phase),-.53+.103*t+.048*wave,.011*s)]
            taper=(.5 if glow else r,1.22*r,1.41*r,1.18*r,.97*r,.83*r,.56*r,.5)
            if glow:
                for bone,base,radii in ((neck,line,radii),(tail,path,taper)):
                    points=[]
                    widths=[]
                    shades=[]
                    for j in range((len(base)-1)*3+1):
                        k=min(j//3,len(base)-2)
                        t=j/3-k
                        p=(1-t)*base[k]+t*base[k+1]
                        wave=sin(j*.8+i)*.012
                        offset=(.017*Y+.035*s*Z+wave*Y if bone==neck else
                                .016*s*Z+wave*X+.011*sin(j*.47+i)*X)
                        points.append(p+offset)
                        widths.append(max(.32,((1-t)*radii[k]+t*radii[k+1])*(.94+.49*sin(.67*j+i))))
                        shades.append(('163340','266071','3295a8','5fc8d6','26768a','16465a','172e39')[
                            int(np.clip(3+3.4*sin(j*.69+i),0,6))])
                    curve(m,bone,points,widths,tuple(shades),LIGHT,n=8,smooth=3)
            else:
                _lock(m,neck,line,radii,tint,'70696c',i)
                _lock(m,tail,path,taper,tint,'70696c',i)


def spectral():
    m=Skin('spectral-horse',1.8,True)
    neck=m.bone('Neck',0,v(.324,.592))
    tail=m.bone('Tail',0,v(-.437,.623))
    head=m.bone('Rein',neck,v(.525,1.012))
    _skull(m,head)
    _thorax(m,neck)
    for s in SIDES:
        for front in (False,True):
            _leg(m,s,front)
    _hair(m,neck,tail)
    return m,v(-.083,.727),.157
