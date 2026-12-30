"""Fit the cavalry harness to a striding courser. Units are pre-fit metres."""
from math import cos, sin, tau

import numpy as np

from equine_detail import _brush, _lock, _stride
from roster.necro_sculpt import ball, curve, ribbon, tatter
from skin import FUR, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v


def _mantle(m,bone,surface,edge,reverse,hot=False):
    """Razor edge, dark undercut and midrib on a wing-shaped plate."""
    for j in range(57):
        u = j/56
        start = len(m.xyz)
        for i in range(17):
            t = i/16
            lift = .017*(1-t) + .008*max(0.,1-abs(i-10)*.39)
            shade = ('18161e' if i in (0,3) else edge if i in (1,16) or j in (0,56)
                     else '6b626e' if i in (2,10) else '383543' if i<10 else '25222e')
            m.point(bone,surface(u,t,lift),shade,METAL)
            if j and i:
                a = start+i
                faces = [(a-18,a-1,a),(a-18,a,a-17)]
                m.tris.extend([face[::-1] for face in faces] if reverse else faces)
    line = [surface(u,.064,.017) for u in np.linspace(0,1,57)]
    curve(m,bone,line,2.1,edge,METAL,n=7,smooth=1)
    if hot:
        line = [surface(u,.245,.016) for u in np.linspace(.015,.462,23)]
        curve(m,bone,line,[.4+3.4*sin(tau*i/44) for i in range(23)],'f03817',LIGHT,n=7)


def _barding(m,neck,demon):
    edge = '988e9d' if demon else 'bba888'
    for s in SIDES:
        for front in (False,True):
            for level in range(3):
                def flank(u,t,lift):
                    # An ogee arch opens up over the moving shoulder. The
                    # trailing points kick back clear of each fetlock.
                    a = u*2.39
                    depth = (1-t)**1.9
                    notch = (abs(sin(tau*u*1.57))**.61)
                    y = (.471 if front else .451)+level*.076+.124*t
                    if not demon:
                        y -= .072*(1-t)*(.66+.34*cos(tau*u*3))
                    y += .069*sin(a)+(.054*notch-.098*(1-u)**7)*depth
                    y += .026*(1-notch)**2*t*t
                    scale = (1-max(0.,y-.629)*1.58)*(1-.59*u**6)
                    flare = depth*(1-notch)*.028
                    rx = (.201 if front else .222)*scale+lift+.009*level
                    x = (.251 if front else -.309)+(rx*cos(a))*(1 if front else -1)
                    x -= (.057*depth+.016*level)*sin(a)+(flare if not front else 0)
                    z = (.206*scale+.013*level+lift+flare)*sin(a)
                    return v(x,y,s*z)
                _mantle(m,0,flank,edge,(s>0)==front,demon and level == 1)
                if not demon and level==0:
                    for j in range(7):
                        u = .062+.134*j
                        p = flank(u,.35,-.004)
                        direct = unit((X if front else -X)*cos(u*2.39)+Z*s*sin(u*2.39))
                        q = p+direct*.023-v(.011+.031*sin(j*4),.127+.121*cos(j*1.52)**2)
                        ribbon(m,0,[p,p-.084*Y+.004*direct,q+.084*Y,q],
                               [.029,.063,.042,.014+.011*sin(2.1*j)],direct,'882136','360f1d',
                               steps=22,fray=.034,folds=2,piping='6d2535')
        for level in range(4):
            def nape(u,t,lift):
                # Broad black blades on the Nightmare. On the Death
                # Knight the throat stays bare beneath the spiked crest.
                a = tau*.5-(3.14159 if demon else 1.67)*u
                y = .708+.078*level+.116*t-(.085 if demon else .02)*u
                y += .031*abs(sin(tau*u*(1.46 if demon else .56)))**.68
                q = (y-.64)/.44
                flare = (1-u)**4*(1-t)**2
                x = .274+.24*q+(.206-.117*q+lift)*cos(a)-.059*flare
                y += .023*flare
                z = (.179-.093*q+lift+(0 if demon else .016))*sin(a)
                return v(x,y,s*z)
            _mantle(m,neck,nape,edge,s<0,demon and level in (1,3))
            if not demon and s>0:
                p = nape(.165,.23,.012)
                m.spike(neck,'605b65',p,p+v(-.087,.077,.022),.031,n=12)
    center = v(.483,.541)
    if not demon:
        for s in SIDES:
            curve(m,0,[center+.074*s*Y,center+v(.029,.006,.034*s),center-.08*Y],
                  (1,9,1),edge,METAL,n=10,smooth=6)
        ball(m,0,center+.024*X,(.018,.032,.024),'cc1b2d',METAL,10,5)
        return
    ball(m,0,center,(.029,.041,.046),'625e69',METAL,18,11)
    for s in SIDES:
        eye = center+v(.027,.005,.021*s)
        ball(m,0,eye,(.007,.008,.015),'fb3612',LIGHT)
        curve(m,0,[eye+v(.006,-.003,-.02*s),eye+v(.003,.014,.006*s),
                   eye+v(-.019,.037,.036*s)],(3,8,1),edge,METAL,n=9,smooth=5)
        m.spike(0,'66616e',center+v(.019,-.018,.014*s),center+v(.014,-.066,.01*s),.012)


def _shaffron(m,head,demon):
    from roster import inferno_close
    edge = '9e99a5' if demon else 'baac97'
    for s in SIDES:
        if demon:
            path = [v(x,y,z*s) for x,y,z in
                    ((.624,1.001,.05),(.581,1.066,.077),(.525,1.102,.104),
                     (.478,1.132,.119),(.433,1.143,.131),(.394,1.142,.136))]
            inferno_close.horn(m,head,path,[.038,.033,.027,.02,.012,.001],
                               '14121b','453633',ribs=15)
        eye = v(.655,.961,.078*s) if demon else v(.602,.936,.102*s)
        side = Z*s
        # The raised eyebrow branches towards the horn root and lower
        # cheek, enclosing the glowing eye in the open part of the mask.
        lower = eye+v(.126,-.142,-.044*s)
        for j in (0,1):
            brow = eye+v(.006,.026 if j else -.026,.009*s)
            path = [eye+v(-.117,.089 if j else -.014,.023*s),
                    brow+v(-.04,.012,.017*s),brow+v(.04,-.003,.009*s),lower]
            ribbon(m,head,path,[.001,.051,.021,.003],side,
                   '524f59','15131c',METAL,28,0,1,edge)
            curve(m,head,path,(1,6,6,1),edge,METAL,n=9,smooth=5)
        curve(m,head,[eye+v(-.025,.013,.017*s),eye+.021*side,eye+v(.018,-.009,.013*s)],
              (2,10,2),'ff4613' if demon else '35faff',LIGHT,n=11,smooth=6)
        curve(m,head,[eye+v(-.058,.107,-.048*s),eye+v(.041,.032,-.041*s),
                      lower+v(-.043,.089,-.025*s),lower+v(.018,.014,-.034*s)],
              (4,13,9,2),'635c65',METAL,n=12,smooth=5)
        if not demon:
            p = eye+v(.059,.057,-.102*s)
            if s>0:
                ball(m,head,p,(.011,.016,.012),'a62334',METAL,9,5)


def _mane(m,neck,flame):
    for i in range(78):
        t = i/77
        s = 1 if i%2 else -1
        wave = sin(2.4*i)
        p = v(.494-.281*t,1.052-.333*t**1.4,.026*s)
        line = [p,p+v(-.065,.058+.019*wave,.028*s),
                p+v(-.107,.046+.035*wave,.051*s),p+v(-.165,-.014+.037*wave,.066*s),
                p+v(-.211,-.014+.022*wave,.081*s),
                p+v(-.254,-.076+.037*wave,.088*s),
                p+v(-.293+.037*wave,-.128+.037*wave,.097*s)]
        ember = flame and i%11 in (2,7)
        if ember:
            line = [q+v(-.009,.008,.011*s) for q in line]
        if not flame:
            line = [q+v(.026,-.036,-.018*s) for q in line]
        widths = [6,8,7,5,4,2,.25] if ember else [19,22,18,14,12,7,.4]
        _lock(m,neck,line,widths,'e54611' if ember else '362e37',
              'ff891a' if ember else '726366',i)


def _courser(m,demon,armour):
    from equines import _retain
    bones = {j[0]:i for i,j in enumerate(m.joints)}
    head = bones['Skull_C' if demon else 'Rein_C']
    neck = bones['Neck_C']
    # Keep the original fangs, eyes, bridle and horn roots. Raise the poll,
    # shorten the muzzle and fit the jaw and both bind pivots with it.
    face = [head,bones['Jaw_C']] if demon else [head]
    keep = np.isin(np.asarray(m.bones)[:,0],face)
    if armour and demon:
        keep &= ~((np.asarray(m.finish)[:,0]==7) & (np.asarray(m.xyz)[:,1]>.915))
    _retain(m,keep)
    def fit(p):
        return (p-v(.57,.852))*v(.82,.87,.79)+v(.553,.947)
    m.xyz = list(fit(np.asarray(m.xyz)))
    for i in face:
        name,parent,p = m.joints[i]
        m.joints[i] = name,parent,fit(p)
    coat = '4c3e3d' if demon else '464243'
    dye = np.asarray(m.colours)
    hide = np.array([f[0] not in (METAL,LIGHT,7) for f in m.finish])
    dye[hide] = dye[hide]*1.16 + colour(coat)*.42
    m.colours = list(dye)
    m.loft(0,coat,[(v(x,y),h,w) for x,y,h,w in [
        (-.53,.59,.041,.046),(-.471,.566,.132,.137),(-.347,.558,.181,.178),
        (-.203,.561,.147,.152),(-.076,.536,.173,.169),(.075,.537,.19,.174),
        (.235,.556,.183,.165),(.358,.567,.115,.134),(.411,.578,.046,.048)]],
        48,FUR,X,Y,smooth=6)
    m.loft(neck,coat,[(v(x,y),h,w) for x,y,h,w in [
        (.25,.424,.074,.071),(.261,.542,.16,.157),(.273,.642,.186,.158),
        (.322,.753,.166,.136),(.375,.849,.126,.103),(.421,.932,.114,.092),
        (.467,1.004,.096,.081),(.52,1.044,.088,.072),(.562,1.061,.026,.027)]],
        44,FUR,smooth=6)
    for s in SIDES:
        side = s*Z
        for front in (False,True):
            start = len(m.xyz)
            _stride(m,bones,s,front,coat,False,True)
            hoof = [i for i in range(start,len(m.xyz)) if m.finish[i][0]==7]
            raised = front and s < 0
            wall = 0 if raised else 1
            base = min(m.xyz[i][wall] for i in hoof)
            for i in hoof:
                heat = demon and not armour
                t = (m.xyz[i][wall]-base)/.055
                light = (.012+.88*np.exp(-6.9*t)+.048*t**3) if heat else 0
                m.colours[i] = colour('39323a')+light*colour('ff5112')
                m.finish[i] = (7 if heat else METAL,0)
            if demon and not armour:
                # Set the flames on the coronary band, including the raised foot.
                idx = bones[('Hoof' if front else 'Hock')+('_R' if s>0 else '_L')]
                for j in range(13):
                    root = m.xyz[hoof[-32+int(32*j/13)]]
                    tip = root+v(-.019+.013*sin(2.4*j),.022+.026*cos(j*2.7)**2,.007*sin(j))
                    curve(m,idx,[root-.013*Y,root,tip+.019*X-.021*Y,tip],
                          (6,7,3,.3),('a32106','fb5411','b51e08','4a0b06'),LIGHT,n=7,smooth=4)
            if not demon:
                # Fitted cannon guards end above the fetlock.
                idx = bones[('Hoof' if front else 'Hock')+('_R' if s>0 else '_L')]
                knee = m.joints[idx][2]
                raised = front and s < 0
                ax = (.494 if raised else .15) if front else -.399+.174*s
                ankle = v(ax,.19 if raised else .099,.112*s)
                axis = unit(knee-ankle)
                m.loft(idx,'48434f',[(ankle+u*(knee-ankle),r,r*.94,material)
                        for u,r,material in ((.05,.049,'302e39'),(.091,.05,'baa68d'),
                                            (.16,.045,'534c56'),(.34,.04,'393440'),
                                            (.63,.044,'48434f'),(.741,.05,'bba68f'),
                                            (.78,.048,'302e39'))],22,METAL,axis,Z,smooth=3)
        if not (demon and armour):
            curve(m,head,[v(.698,.782,.069*s),v(.561,.739,.113*s),v(.319,.758,.20*s),
                          v(.089,.798,.146*s)],(7,8,7,5),'46342f',7,n=10,smooth=7)
        if not demon:
            for j in range(19):
                p = v(-.412+.042*j,.62+.026*cos(1.81*j),.149*s)
                q = p+v(-.127+.056*cos(4.17*j),-.232-.171*sin(1.46*j+.6*s)**2,.085*s)
                tatter(m,0,p,q,side,.065+.019*sin(3.9*j),'781727' if armour else '6b6265',
                       '28202a',.074,.042)
            curve(m,0,[v(.421,.493),v(.381,.538,.13*s),v(.244,.58,.21*s),
                       v(.093,.68,.172*s)],(24,22,22,15),'504543',7,Y,.52,16,6)
    start = len(m.xyz)
    _brush(m,bones['Tail_C'],'312b30','635550',True)
    if demon:
        x,y,z=np.asarray(m.xyz[start:]).T
        t = np.clip((.442-y+.036*np.sin(48*x+22*y+12*z))/.222,0.,1.)[:,None]**2
        m.colours[start:] = list((1-t)*np.asarray(m.colours[start:])+t*colour('ff6d13'))
    _mane(m,neck,demon)
    if armour:
        _barding(m,neck,demon)
        _shaffron(m,head,demon)


def refine(m,town,role,sex):
    if role == 'might' and town in ('inferno','necropolis'):
        _courser(m,town=='inferno',sex==('male' if town=='inferno' else 'female'))
