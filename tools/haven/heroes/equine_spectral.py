"""Exposed equine skeleton and the spectral fire shared by both necromancers."""
from math import sin, cos, tau

from equine_detail import _lock
from roster.necro_sculpt import (ball, bony_joint, collar, curve, ring, tatter,
                                 BONE_SURFACE)
from skin import BOOT, FUR, LIGHT, METAL, SIDES, X, Y, Z, Skin, unit, v

IRON, DARK = '5e5d66', '201e2b'
CYAN, BONE, SHADOW = '4efcff', 'd4c6a9', '302928'


def _leg(m, s, front):
    root = v(.215 if front else -.331, .512, s*.123)
    if front:
        knee = v(.328, .276, .133) if s == 1 else v(.436, .367, -.135)
        ankle = v(.43, .082, .128) if s == 1 else v(.529, .188, -.127)
    else:
        knee = v(-.312, .273, .128) if s == 1 else v(-.512, .306, -.134)
        ankle = v(-.216, .082, .133) if s == 1 else v(-.609, .082, -.14)
    thigh = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
    shank = m.bone('Hoof' if front else 'Hock', thigh, knee, s)
    elbow = (root+knee)*.5+X*(-.072 if front else .103)
    ball(m, thigh, root, (.052, .063, .047), 'aea084', BONE_SURFACE, 22, 16)
    bony_joint(m, thigh, root, elbow, 31)
    bony_joint(m, thigh, elbow, knee, 24)
    bony_joint(m, shank, knee, ankle, 18)
    collar(m,shank,.42*knee+.58*ankle,ankle-knee,.026,.097,'504745',METAL,'9f907c')
    for p in (.19, .65):
        collar(m, shank, p*knee+(1-p)*ankle, ankle-knee, .031, .012, IRON, METAL, 'bbab93')
    base = ankle+v(.029, -.082)
    m.loft(shank, DARK, [(base, .063, .045), (base+.013*Y, .061, .044, IRON),
                         (base+.018*Y, .06, .043, DARK), (base+.051*Y-.017*X, .04, .033),
                         (ankle, .034, .031, IRON)], 22, METAL)


def _skull(m, head):
    axis = unit(X-Y)
    p = v(.438, .988)
    m.loft(head, BONE, [(p+h*axis, r, d, tone) for h,r,d,tone in (
           (-.092,.039,.037,SHADOW),(-.055,.082,.084,'a99982'),(.009,.098,.103,BONE),
           (.07,.098,.099,BONE),(.139,.059,.076,'b7a688'),(.237,.048,.057,BONE),
           (.296,.046,.048,BONE),(.318,.029,.03,'b7a688'))],
           32, BONE_SURFACE, axis, Z, smooth=4)
    jaw = m.bone('Jaw', head, p-.069*Y)
    for s in SIDES:
        eye = p+v(.054, -.012, .094*s)
        ball(m, head, eye, (.034,.031,.013), '322b29', BONE_SURFACE, 26, 18)
        ball(m, head, eye+.009*s*Z, (.023,.019,.009), '155460', BONE_SURFACE, 18, 12)
        ball(m, head, eye+.016*s*Z, (.009,.008,.006), CYAN, LIGHT, 20, 12)
        ball(m, head, eye+v(.003,.002,.021*s), (.004,.003,.003), 'cdffff', LIGHT, 14, 8)
        # A deep irregular socket bounded by a projecting supraorbital ridge.
        rim = [eye+v(.036*cos(a),.031*sin(a)-.009*cos(a),s*(.006-.008*cos(a)))
               for a in (tau*i/20 for i in range(21))]
        curve(m,head,rim,[5+5*max(0,sin(tau*i/20)) for i in range(21)],'b3a68e',
              BONE_SURFACE,n=12,smooth=3)
        for i in range(3):
            root = eye+v(-.076+.008*i,-.023*i,.001*s)
            curve(m,head,[root,root+v(.012,-.048,.013*s),
                          root+v(.061,-.074,.005*s),root+v(.098,-.111,-.018*s)],
                  (11,16,10,2),'b3a68e',BONE_SURFACE,n=14,smooth=4)
        for i in range(2):
            hole = p+v(.083+.024*i,-.063-.026*i,(.084-.011*i)*s)
            ball(m,head,hole,(.006,.005,.006),'44352b',BONE_SURFACE)
        nostril = p+v(.217, -.17, .035*s)
        curve(m,head,[nostril+v(-.07,.098,.02*s),nostril+v(-.05,.049,.016*s),
                      nostril+v(-.022,.026,.015*s),nostril+v(0,0,.011*s)],
              (1,10,15,4),SHADOW,BONE_SURFACE,n=14,smooth=4)
        curve(m, jaw, [p+v(-.015,-.046,.06*s), p+v(.032,-.137,.062*s),
                       p+v(.091,-.204,.043*s),p+v(.167,-.254,.014*s)],
              (36, 27, 16, 18), BONE, BONE_SURFACE, n=18, smooth=6)
        for i in range(7):
            root = p+v(.104+.013*i,-.202-.009*i,.042*s)
            m.tube(head, BONE, root, root+.056*Y, .007, .01, 11, BONE_SURFACE)
        ear = p+v(-.036, .081, .045*s)
        for j in range(4):
            tip = ear+v(-.041*j,-.045*j,0)
            m.spike(head, IRON, tip-.026*Y, tip+v(-.054,.073-.006*j,.029*s), .038, n=14)
        curve(m, head, [ear,eye+.064*Y,eye+v(.043,.029,-.02*s),
                        nostril+v(0,.039,-.04*s)], (21,17,11,1), IRON, METAL,
              n=17, smooth=6)
        curve(m, head, [ear,eye-.051*X,eye-.062*Y,nostril-.032*Y],
              (10,12,11,7), BOOT, 7, n=11, smooth=5)
        ring(m, head, nostril+v(-.029,-.021,.028*s), X, Y, .023,.023, 4, IRON)
        for i in range(3):
            root=eye+v(-.029+.037*i,.052-.023*i,.015*s)
            curve(m,head,[root-.024*X,root,root+v(.037,-.014,-.011*s),
                          root+v(.056,-.037,-.019*s)],(3,8,7,1),IRON,METAL,n=10,smooth=4)


def spectral():
    m = Skin('spectral-horse', 1.8, True)
    neck = m.bone('Neck', 0, v(.212,.592))
    tail = m.bone('Tail', 0, v(-.392,.632))
    head = m.bone('Rein', neck, v(.402,.978))
    _skull(m, head)
    curve(m, 0, [v(-.405,.593), v(-.318,.658), v(-.098,.637), v(.198,.642)],
          (42,49,32,55), BONE, BONE_SURFACE, n=19, smooth=6)
    ball(m, 0, v(.051,.524), (.236,.117,.127), '136679', LIGHT, 40, 26)
    curve(m,neck,[v(.221,.599),v(.27,.753),v(.322,.902),v(.432,.982)],
          (67,49,47,45),'897861',BONE_SURFACE,n=18,smooth=6)
    # Distinct overlapping vertebrae with tapered transverse processes.
    for i in range(9):
        t = i/8
        p = v(.22+.139*t+.041*t**4,.602+.342*t)
        ball(m,neck,p,(.068-.017*t,.046,.063-.012*t),BONE,BONE_SURFACE,20,10)
        for s in SIDES:
            curve(m,neck,[p,p+v(.023,.002,.048*s),p+v(.045,-.041,.051*s)],
                  (26,19,2),'baac90',BONE_SURFACE,n=12,smooth=4)
    for s in SIDES:
        for front in (False, True):
            _leg(m, s, front)
        for j in range(9):
            x = -.164+.047*j
            width = .183-.019*((j-4)*.25)**2
            curve(m, 0, [v(x,.641), v(x-.016,.592,width*s*.81),
                         v(x-.018,.498,width*s), v(x+.002,.407,width*s*.77),
                         v(x+.04,.358,.023*s)], (12,14,15,12,8), BONE,
                  BONE_SURFACE, X, 1.11, 13, 5)
        curve(m, 0, [v(-.114,.681),v(.065,.606,.177*s),v(.238,.519,.219*s),
                     v(.344,.543)], (19,21,24,17), BOOT, 7, Y, .58, 13, 6)
        curve(m, head,[v(.655,.786,.046*s),v(.522,.708,.092*s),
                       v(.329,.638,.147*s),v(.058,.747,.153*s)],(6,7,8,7),BOOT,7,n=10,smooth=6)
        for i in range(8):
            p = v(-.415+.044*i,.639,.099*s)
            q = p+v(-.131,-.295-.117*sin(i*1.41)**2,.083*s)
            tatter(m, 0, p, q, s*Z, .067, '484651', DARK, .074, .056)
        for i in range(33):
            t = i/32
            a = v(.381-.199*t,1.041-.326*t, .054*s)
            b = v(-.391,.627,.058*s*t)
            wave = sin(6.76*i)
            tint = CYAN if i%7 == 0 else ('403b40' if i%3 else DARK)
            field = LIGHT if i%7 == 0 else FUR
            r = 4 if field == LIGHT else 19
            line = [a,a+v(-.08,.04+.014*wave,.021*s),a+v(-.126,.04*wave,.035*s),
                    a+v(-.176,-.081+.033*wave,.05*s),a+v(-.247,-.12+.05*wave,.063*s),
                    a+v(-.314,-.211+.067*wave,.09*s)]
            radii = [r,1.21*r,.93*r,.72*r,.46*r,.5]
            if field == LIGHT:
                curve(m,neck,line,radii,tint,field,n=8,smooth=5)
            else:
                _lock(m,neck,line,radii,tint,'70696c',i)
            path=[b,b+v(-.143,.041*wave,.018*s),b+v(-.222,-.103,.028*s),
                  b+v(-.273+.042*wave,-.238+.076*t,.041*s),
                  b+v(-.37+.048*wave,-.338+.119*t,.033*s),
                  b+v(-.431+.119*t,-.462+.067*t+.04*wave,.017*s),
                  b+v(-.412+.087*t,-.562+.084*t+.051*wave,.01*s)]
            taper=(r,1.11*r,1.13*r,.94*r,.74*r,.42*r,.5)
            if field == LIGHT:
                curve(m,tail,[p+.021*s*Z for p in path],taper,tint,field,n=8,smooth=5)
            else:
                _lock(m,tail,path,taper,tint,'70696c',i)
    return m, v(-.083,.727), .157
