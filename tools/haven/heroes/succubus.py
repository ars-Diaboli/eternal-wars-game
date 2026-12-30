"""Folded flight anatomy and fitted relief for the mounted Inferno sorceress."""
from math import cos, exp, pi, sin, tau

import numpy as np

from rider_armour import forged
from roster.sylvan_detail import band, cord
from skin import METAL, SIDES, X, Y, Z, colour, unit, v
from wings import sample


HIDE, HORN = 7, 8
IRON, RIM = '46353a', 'ce925e'


def wing(m, parent, seat, s):
    """Five rays and the returning forearm bound one scalloped membrane."""
    out = s*Z
    def at(x,y,z):
        return seat+v(x,y,s*z)
    root = at(-.041,.263,.063)
    joint = m.bone('Wing',parent,root,s,'hero')
    # The wing behind the staff folds in more tightly than the near one.
    wrist = at(-.25,.567,.172) if s>0 else at(-.40,.469,.089)
    elbow = at(-.216,.277,.145)
    cord(m,joint,'632323',[root,at(-.108,.239,.11),elbow],
         [.036,.031,.023],HIDE,16,6,'99302a')
    # Each tuple specifies the bent knuckle and the distal claw in saddle space.
    # The long second finger folds past the short spur on the leading edge.
    bones = [
        ((-.389,.462,.254),(-.526,.291,.345)),
        ((-.465,.35,.325),(-.581,.039,.398)),
        ((-.433,.284,.307),(-.487,-.126,.32)),
        ((-.365,.285,.256),(-.359,-.039,.245)),
        ((-.306,.297,.21),(-.242,.011,.173))]
    fingers = []
    for i,(knuckle,tip) in enumerate(bones):
        a,b = at(*knuckle),at(*tip)
        bow = v(-.012,.01,.004*s) if i<3 else v(-.009,.003,.003*s)
        if s<0:
            a += v(-.068,-.06,.04)
        fingers.append([wrist,.48*wrist+.52*a+.31*bow,a,.53*a+.47*b+bow,b])
    # The last ray rides over the elbow, curving back into the waist.
    forearm = at(-.256,.435,.18) if s>0 else at(-.327,.389,.132)
    fingers.append([wrist,forearm,elbow,at(-.149,.212,.115),at(-.056,.148,.061)])
    for i,axis in enumerate(fingers):
        r = (.011,.014,.017,.011,.009,.021)[i]
        cord(m,joint,'511a20',axis,[.015,r*1.12,r,.65*r,.001],HIDE,15,12,'9b3c30')
        m.oval(joint,'692527',axis[2],(r*1.1,r*1.35,r*1.14),12,HIDE)
        if i==0:
            continue
        left = fingers[i-1]
        # Higher tension at the wrist and between the two leading spurs.
        depth = (.023,.087,.134,.097,.083)[i-1]
        rows,cols = 49,25
        start = len(m.xyz)
        red,shade = colour('b53c32'),colour('56191e')
        for row,t in enumerate(np.linspace(.019,1,rows)):
            a,b = sample(left,t),sample(axis,t)
            for col,u in enumerate(np.linspace(0,1,cols)):
                span = sin(pi*u)
                fluting = sin(6*pi*u+1.6*t+.7*sin(13*t))
                billow = span*sin(pi*t)*(.016+.002*fluting)
                p = (1-u)*a+u*b+out*billow
                p += (Y+.16*X)*depth*(span**.71)*t**4
                # Raised capillaries split as they spread away from each finger.
                vein = abs(sin(19*t+5*u+sin(11*u+7*t)+.47*sin(44*t-8*u)))
                thread = exp(-24*vein*vein)*span*t
                p += .0021*thread*out
                warmth = (.14+.74*span**.6)*sin(pi*t*.94)**.45
                pigment = shade+warmth*(red-shade)
                grain = 1+.08*fluting+.094*cos(43*t+21*u)+.18*thread
                m.point(joint,p,pigment*grain,HIDE)
                if row and col:
                    k = start+row*cols+col
                    for face in [(k-cols-1,k-cols,k),(k-cols-1,k,k-1)]:
                        m.tris.append(face[::-1] if s<0 else face)
        cord(m,joint,'6d2023',m.xyz[-cols:],.003,HIDE,8,1)
    m.oval(joint,'6d2023',wrist,(.024,.023,.021),16,HIDE)
    # Turn the folded thumb back over the membrane, clear of the rider's horn.
    direction = X if s>0 else -X
    cord(m,joint,'48151b',[wrist-.057*X-.054*Y,wrist-.015*X,wrist+.017*Y,
         wrist+.025*direction+.018*Y,wrist+.045*direction-.007*Y],
         [.002,.016,.014,.01,.0004],HORN,16,6,'9e4539')


def horns(m,h):
    """Ridged horn sheaths sweep back above each ear, then curl inwards."""
    for s in SIDES:
        path = [v(.025,.042,.044*s),v(.004,.07,.062*s),v(-.044,.096,.074*s),
                v(-.093,.109,.077*s),v(-.135,.098,.074*s),v(-.15,.066,.066*s),
                v(-.14,.043,.056*s)]
        for i,t in enumerate(np.linspace(0,1,97)):
            p = sample(path,t)
            tangent = unit(sample(path,min(1,t+.005))-sample(path,max(0,t-.005)))
            right = unit(np.cross(tangent,s*Z))
            up = np.cross(tangent,right)
            ring = (t*16)%1
            ridge = .5-.5*cos(tau*ring)
            radius = .00045+.021*(1-t**1.75)*(.96+.047*ridge)
            dye = colour('815032')*(.26+.8*ridge+.14*cos(t*16))
            start = len(m.xyz)
            for a in np.linspace(0,tau,18,endpoint=False):
                m.point(h,p+radius*(cos(a)*right+sin(a)*up),dye,HORN)
            if i:
                m.join(start-18,18)
        band(m,h,'96542e',path[0],path[1]-path[0],.022,.0026)


def pauldron(m,j,p,s):
    """Fan of swept steel blades sitting on the outside of the shoulder."""
    out = s*Z
    m.oval(j,IRON,p,(.071,.058,.068),28,METAL)
    for i in range(4):
        path = [p+.073*X+.024*out+.009*Y,
                p+.045*X+.064*out+(.012-.014*i)*Y,
                p+.073*out+(.047-.023*i)*Y,
                p-.056*X+.067*out+(.071-.026*i)*Y,
                p-(.096+.007*i)*X+.05*out+(.118-.047*i)*Y]
        forged(m,j,'52454a','d49c6f',path,[.001,.016,.021,.015,.0005],out+.28*Y,.51,28)
    m.oval(j,RIM,p+.07*X+.044*out+.009*Y,(.011,.012,.009),14,METAL)
