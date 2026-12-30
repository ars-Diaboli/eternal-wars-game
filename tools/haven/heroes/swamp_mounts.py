"""Mounted swamp beasts. Preserve the combat skeleton beneath the walking pose."""
from math import cos, sin, tau

import numpy as np

from roster.drake import spline
from roster.swamp_anatomy import plume
from roster.swamp_fauna import shield_plate
from roster.swamp_hide import lock
from skin import CLOTH, FUR, METAL, SIDES, TEAM, X, Y, Z, colour, v


def _paw(m, bone, centre, front, elder):
    """Four splayed digits on a deep heel. The claw tips turn down to the ground."""
    pale = front and elder
    dark, light = ('85634b', 'ecdbc1') if pale else ('412d24', '9c7050')
    width = 1 if front else .86
    m.loft(bone, dark, [(centre+v(x,y), h, width*w, c) for x,y,h,w,c in (
        (-.126,.077,.022,.063,dark),(-.088,.089,.073,.102,dark),
        (-.035,.092,.091,.131,light),(.038,.085,.084,.144,light),
        (.105,.074,.066,.123,dark),(.129,.058,.032,.066,dark))],
        24,FUR,X,Y,smooth=4)
    for j in range(4):
        t = j-1.5
        p = centre+v(.096-.021*abs(t),.063,.068*width*t)
        m.loft(bone,dark,[(p+v(x,y,.093*t*x), h, w*width, c) for x,y,h,w,c in (
            (-.065,.024,.041,.039,dark),(-.012,.013,.072,.047,light),
            (.024,.003,.067,.046,light),(.055,-.005,.057,.039,dark),
            (.078,-.01,.028,.026,dark))],18,FUR,X,Y,smooth=4)
        # A low wrist and staggered toe pads carry the weight. The nail
        # follows the arch of its individual toe, with a dark polished tip.
        size = (1.1 if elder else 1.) if front else .82
        spline(m,bone,'684e3b',[(p+v(x*size,y,x*t*.087),r,c) for x,y,r,c in (
            (.031,.013,.034,'48332a'),(.057,.014,.032,'8b705a'),
            (.086,.005,.026,'695042'),(.11,-.019,.018,'48352e'),
            (.124,-.044,.009,'332621'),(.131,-.061,.001,'1b1412'))],METAL,16,5)
        for i in range(9):
            a = (i-4)*.36
            d = cos(a)*Y+sin(a)*Z
            lock(m,bone,p-.046*X+.055*d,v(.094+.011*cos(3*i),-.022),
                 d,.011,dark,light)


def _limb(m, side, front, elder):
    """Slope the massive shoulders forward into the wrists and back into the hips."""
    upper = next(i for i,(name,_,p) in enumerate(m.joints)
                 if name.startswith('Foreleg' if front else 'Haunch') and p[2]*side>0)
    lower = next(i for i,(_,parent,_) in enumerate(m.joints) if parent==upper)
    root = v(.218 if front else -.278,.545,.184*side)
    elbow = v(.298 if front else -.405,.311,.221*side)
    foot = v((.478 if side>0 else .44) if front else (-.442 if side>0 else -.325),0,.237*side)
    m.joints[upper] = (*m.joints[upper][:2],root)
    m.joints[lower] = (*m.joints[lower][:2],elbow)
    brown, tawny = ('392522','955435') if elder else ('5e3b29','b37a46')
    colour1 = 'eed8bc' if front and elder else '9c704c'
    m.loft(upper,brown,[(root+v(-.034,.166),.104,.088),
                        (root+v(-.016,.087),.196,.158),(root,.218,.173),
                        (.55*root+.45*elbow,.192,.153),(elbow,.155,.132),
                        (elbow-.079*Y,.108,.103)],28,FUR,-Y,X,smooth=4)
    wrist = foot+.106*Y
    m.loft(lower,brown,[(elbow+.095*Y,.142,.118),(elbow,.159,.138),
                        (.55*elbow+.45*wrist,.167,.139,colour1),
                        (wrist,.126,.121,colour1),(foot+.056*Y,.097,.097)],
           28,FUR,-Y,X,smooth=4)
    # Rounded tips over the shoulders, smoother short guard hairs on
    # the wrists. The cream bands sweep diagonally around the Elder's claws.
    for row in range(5):
        for i in range(18):
            a = (i-8.5+.47*(row%2))*.21
            d = sin(a)*X+cos(a)*side*Z
            wave = sin(2.93*i+4.4*row)
            p = root+v(.017*row,.139-.058*row+.012*wave)+(.109+.023*min(row,3))*d
            tip = p+v(-.103,-.154+.023*wave)+.066*d
            plume(m,upper,p,tip,.044+.003*wave,d,brown,
                  tawny if (row+i)%3 else '774526',.47)
    for row in range(9):
        t = -.29+row*.151
        for i in range(26):
            a = tau*(i+.48*(row%2))/26
            wave = sin(i*4.29+row*2.7)
            d = sin(a)*X+cos(a)*Z
            p = elbow+(t+.034*wave)*(wrist-elbow)+(.132-.024*t*t)*d
            delta = (.345+.055*wave)*(wrist-elbow)+.039*d
            lock(m,lower,p,delta,d,.021+.002*wave,brown,colour1)
    _paw(m,lower,foot,front,elder)
    if elder and front:
        indices = np.flatnonzero(np.asarray(m.bones)[:,0]==lower)
        x,y,z = np.asarray(m.xyz)[indices].T
        bar = y+.34*(x-.35)+.021*np.sin(z*29)+.009*np.sin(z*82+x*54)
        cream = np.clip(.50+1.13*np.sin(bar*55),0,1)
        cream = np.maximum(cream,np.clip((.156-y)*24,0,1))
        pigment = colour('392b24')+cream[:,None]*(colour('fff2da')-colour('392b24'))
        for idx,c in zip(indices,pigment):
            if m.finish[idx][0]==FUR:
                m.colours[idx] = c


def bear_stride(m, elder, stance):
    """Fit the unchanged saddle to the broad back, then plant all four feet."""
    n = len(m.xyz)
    points = np.vstack((m.xyz,[p for _,_,p in m.joints]))
    stance(*points.T)
    points *= (1.024,.734,.749)
    m.xyz = list(points[:n])
    for i,(name,parent,_) in enumerate(m.joints[1:],1):
        m.joints[i] = name,parent,points[n+i]
    neck = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Bite_C')
    # Wrap cream throat feathers around the base of the facial disc.
    for row in range(5):
        for i in range(-10,11):
            t = (i+.51*(row%2))/10
            wave = cos(4.6*i+1.97*row)
            p = v(.564-.026*row-.106*t*t,.639-.05*row+.038*t*t,.053+.191*t)
            d = v(1,0,t)
            tip = p+v(.041-.025*row,-.139+.047*abs(t)+.018*wave,.023*t)
            shade = ('ffebcc' if row<3 else 'c8a07b') if elder else 'be9264'
            plume(m,neck,p,tip,.032,d,'947359' if elder else '684331',shade,.5)
    for side in SIDES:
        _limb(m,side,False,elder)
        _limb(m,side,True,elder)


def gorgon_hide(m, base):
    """Separate keratin from metal and graduate the rear scale fields."""
    x,y,z = np.asarray(m.xyz).T
    names = np.array([n.split('_')[0] for n,_,_ in m.joints])[np.asarray(m.bones)[:,0]]
    finish = np.array([s[0] for s in m.finish])
    pigment = np.asarray(m.colours)
    if base:
        iris = (names=='Skull') & (finish==CLOTH) & (pigment[:,1]>pigment[:,0]*1.8)
        pigment[iris] *= (1.42,.51,.23)
    hoof = (names=='Hock') & (finish==CLOTH) & (y<.148)
    pigment[hoof] *= 1.65
    # Assign the keratin finish to complete lofts, including the horn
    # root inside the skull. A face must never interpolate between tiles.
    faces = np.asarray(m.tris)
    span = np.bincount(faces.min(1),minlength=len(x))
    span -= np.bincount(faces.max(1),minlength=len(x))
    part = np.r_[0,np.cumsum(np.cumsum(span)[:-1]==0)]
    selected = (names=='Skull') & (y>1.094) & (np.abs(z)>.23) & np.isin(finish,(METAL,TEAM))
    horn = np.isin(part,np.unique(part[selected]))
    ring = .95+.047*np.sin(238*np.abs(z)+64*y)
    t = np.clip((y-1.13)*2.65+.95*(np.abs(z)-.162),0,1)
    a,b = ('c5a078','fff1cd') if base else ('b69a75','433326')
    pigment[horn] = ring[horn,None]*(colour(a)+t[horn,None]*(colour(b)-colour(a)))
    for i in np.flatnonzero(horn):
        m.finish[i] = (8,0)
    if not base:
        hind = np.isin(names,('Body','Ram','Haunch','Hock','Foreleg')) & (y>.15)
        blend = np.clip(.45-x*1.17+.115*np.sin(19*y+12*x),0,1)
        tone = colour('224143')+blend[:,None]*(colour('753844')-colour('224143'))
        pigment[hind] = .46*pigment[hind]+.6*tone[hind]
    m.colours = list(pigment)
    if not base:
        for side in SIDES:
            for row in range(4):
                for j in range(4):
                    p = v(.056+.091*j+.038*(row%2),.942-.106*row+.02*sin(j),
                          side*(.254+.065*sin(row*.87)-.019*j))
                    shield_plate(m,0,p,side*Z+.33*Y,-X-.86*Y,.146,.086,
                                 '284443' if j>0 else '404045','847657')


def saddle_throw(m, start):
    """Narrow the embroidered throw to reveal the carapace over the haunch."""
    data = np.asarray(m.xyz[start:])
    data[:,0] = -.211+.66*(data[:,0]+.211)
    data[:,1] = .758+.92*(data[:,1]-.758)
    m.xyz[start:] = list(data)
