"""Mounted captains. Anatomical controls below are in millimetres in eye space."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, FUR, GOLD, IVORY, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v
from hair import lock
import revenant
from roster.sylvan_detail import band, cord, lens


FLESH = 10
INK = '110d10'


def p(x,y,z=0):
    return .001*v(x,y,z)


def ridge(m,h,tone,edge,points,radii,finish=FLESH,n=9):
    cord(m,h,tone,points,np.array(radii)*.001,finish,n,3,edge)


def turn(m,first,yaw,pitch=0):
    points = np.asarray(m.xyz[first:])
    x,y,z = points.T.copy()
    xx = x*cos(pitch)-y*sin(pitch)
    points[:,1] = y*cos(pitch)+x*sin(pitch)
    points[:,0] = xx*cos(yaw)-z*sin(yaw)
    points[:,2] = z*cos(yaw)+xx*sin(yaw)
    m.xyz[first:] = list(points)


def skull(m,h,tone,mage):
    first=len(m.xyz)
    revenant.sculpt(m,h,tone,mage)
    turn(m,first,.37,.056)


def _eye(m,h,s,demon,base,light):
    # Sweep the upper and lower lid over the cornea so the iris is partly hooded.
    c=p(48,15,51*s)
    d=unit(.468*X+s*Z)
    w=unit(X-.468*s*Z)
    lens(m,h,'201512',c,d,.014,.009,.006,CLOTH)
    iris=c+.005*d+.001*w
    lens(m,h,'ae3c1a' if demon else '6b3b0d',iris,d,.0086,.007,.003,CLOTH)
    for i in range(32):
        a=i*tau/32
        outward=w*cos(a)+Y*sin(a)
        edge='ffc460' if demon else 'f4ce79' if i%3 else 'c09138'
        q=iris+.0029*d
        ridge(m,h,'972b10' if demon else 'a56812',edge,
              [q+.001*outward,q+.0045*outward,q+.0067*outward-.001*d],
              [.26,.79,.32],LIGHT if demon else CLOTH,6)
    lens(m,h,'ffca59' if demon else INK,iris+.003*d,d,.00165,.0053,.0013,LIGHT if demon else CLOTH)
    lens(m,h,'fff2b3',iris+.004*d+.002*w+.002*Y,d,.0011,.00085,.0007,LIGHT)
    for a in SIDES:
        path=[]
        for i in range(-5,6):
            t=i/5
            path.append(c+.015*t*w+(.001+.005*(1-t*t))*d+
                        (a*(.0068-.0053*t*t)-.0021*t)*Y)
        ridge(m,h,base,light,path,[.9+1.4*cos(i*.265) for i in range(-5,6)])
    # A full outer ridge overhangs the upper lid. The lower rim blends into
    # the cheek instead of forming a second brow.
    path=[p(74,16,39*s),p(58,21,51*s),p(38,28,54*s),p(17,30,51*s),p(-6,31,53*s)]
    ridge(m,h,base,light,path,[1.5,4,8,10,5],n=17)
    ridge(m,h,base,light,[p(69,6,40*s),p(53,5,50*s),p(31,8,56*s),
          p(12,10,62*s)],[1,3.8,5.3,.8],n=13)
    for i in range(4):
        q=p(34-4*i,16-4*i,(55+i)*s)
        ridge(m,h,base,light,[q,q+p(-4,1,s),q+p(-12,1+i*3,2*s)],
              [.4,1.3,.25])


def _nape(m,h,demon,base,shadow,light):
    """A broad throat with overlapping gular scales runs into the breastplate."""
    m.loft(h,base,[(p(x,y),rx*.001,rz*.001,tone) for x,y,rx,rz,tone in (
           (-14,-142,44,47,shadow),(-12,-121,49,49,shadow),
           (-11,-99,55,53,base),(-9,-81,55,53,base),(-7,-66,57,52,base),
           (-4,-44,62,54,shadow),(-6,-19,50,45,base))],64,FLESH,smooth=5)
    for s in SIDES:
        ridge(m,h,shadow,base,[p(-29,-22,43*s),p(-28,-52,49*s),
              p(-17,-87,49*s),p(5,-112,44*s),p(15,-128,34*s)],[9,10,8,6,2],n=14)
        ridge(m,h,base,light,[p(35,-32,41*s),p(20,-58,51*s),
              p(-4,-91,53*s),p(-41,-120,48*s)],[7,6,4,.6])
    for i in range(10):
        q=p(38+1.23*i,-116+i*6)
        path=[]
        for j in range(-6,7):
            t=j/6
            path.append(q+p(-41*t*t,9*t*t,49*t))
        ridge(m,h,base,light,path,[.4+4.8*cos(j*.245) for j in range(-6,7)],n=11)
    if demon:
        for s in SIDES:
            for j in range(4):
                q=p(-14-j*6,-57-13*j,s*48)
                ridge(m,h,shadow,light,[q+p(19,5,0),q,q+p(-23,3,9*s),
                      q+p(-39,13,16*s)],[2,8,5,.3])


def _jaw(m,h,s,demon,base,edge):
    # The upper and lower gum lines meet at the masseter, behind the teeth.
    path=[]
    mandible=[]
    # Continue both gum lines around the front of the snout. A shallow lip
    # follows the teeth, which hook backwards towards the throat.
    arch=((24,56,-17),(38,54,-14),(48,53,-13),(58,52,-12),(68,50,-11),
          (78,47,-11),(87,45,-12),(96,41,-14),(105,38,-16),(113,33,-17),
          (119,27,-18),(123,20,-18),(125,12,-18),(126,4,-18),(126,0,-18))
    for j,(x,z,y) in enumerate(arch):
        width=min(1,max(0,(j-1)/4))
        drop = (27 if demon else 3)*width
        q=p(x,y,z*s)
        r=p(x-2,y-drop-2-(4 if demon and j<10 else 0),(z-1.6)*s)
        path.append(q)
        mandible.append(r)
        if not demon or j<2 or j==14:
            continue
        for sign,gum in ((1,r),(-1,q)):
            # Stagger the two rows around the forward-facing tusks. Smaller
            # teeth at the back sit mostly beneath the overhang of the lip.
            canine=j in ((7,11) if sign>0 else (5,9))
            root=gum+p(-1+1.6*sign,.6*sign,(-1-sign)*s)
            reach=sign*width*((18.5 if canine else 10.1)-1.4*sign+2.7*sin(j*4+sign))
            size=4.4 if canine else 2.85+.61*sin(j*2.7+sign)
            hook=3.9 if canine else 2.3
            ridge(m,h,'995933','edce94',[root-p(0,2*sign),root,
                  root+p(.6,.36*reach,.7*s),root+p(-.8,.72*reach,.5*s),
                  root+p(-hook,reach,-1.2*s)],
                  [.9*size,size,.78*size,.44*size,.23],CLOTH,12)
    for line,paint in ((path,base),(mandible,edge)):
        ridge(m,h,base,paint,line,[(4.4 if demon else 2.45)+.68*sin(j*1.1) for j in range(len(arch))])
    # Nasal recess and its raised, curling rim.
    q=p(108,1,s*31)
    d=unit(.67*X+.68*Y+s*Z)
    lens(m,h,'271913',q,d,.0047,.0028,.0028,CLOTH)
    ridge(m,h,base,edge,[q+p(4,-1,0),q+p(1,4,1*s),q+p(-4,4,3*s),
                        q+p(-7,1,3*s)],[1.1,2.4,1.8,.4])
    for i in range(4):
        q=p(101-i*8,-10+i,(38+i*2.45)*s)
        ridge(m,h,base,edge,[q,q+p(-4,9,-s*4),q+p(-12,15,-s*8),
                             q+p(-19,18,-s*14)],[.8,2.6,2,.4])


def _gog(m,h,s,base,edge):
    """Serrated cheek plates track the jaw. Three small spines follow the horn."""
    for j in range(4):
        q=p(46-13*j,-3-5*j,(55+j)*s)
        ridge(m,h,'5a2218',edge,[q+p(3,5,0),q+p(-9,-2,s*5),
              q+p(-23,-4,s*11),q+p(-37,-6+j,s*14)],[3.1,7,5,.3])
    for j in range(5):
        q=p(74-j*19,29+10*sin(j*.73),s*(24+j*3))
        ridge(m,h,'76311f',edge,[q,q+p(-22,13,s*4),q+p(-47,24,s*8),
              q+p(-69,18,s*10)],[3,12,8,.35],FLESH,14)
    for i in range(3):
        q=p(24-14*i,-2-4*i,54*s)
        ridge(m,h,base,edge,[q,q+p(-36,10,9*s),q+p(-67,13,16*s)],
              [6,8,.4])
    ridge(m,h,'602313',base,[p(106,-62,s*13),p(109,-70,s*9),
          p(107,-79,s*6),p(97,-87,0)],[5,7,5,.4])


def _gog_mane(m,h):
    """Combed back between the horns, then breaking into a silver cascade."""
    for i in range(32):
        spread=(i%16-7.5)/7.5
        layer=i//16
        phase=spread*2.1+layer*1.1+.44*cos(3*i)
        path=[]
        widths=[]
        for u in np.linspace(0,1,18):
            wave=sin(14*u+phase)
            drift=sin(13*u+phase+1.8)
            path.append(p(-39-(213+31*layer+19*sin(i))*u+u*19*wave,
                          44-(252+25*cos(i)-48*layer)*u**1.25+15*wave*u+27*layer*sin(3.14*u),
                          spread*(51+68*u)+u*13*drift))
            widths.append(.016*(1+.18*sin(i))*(1-.966*u**2.25))
        lock(m,h,'beb1a0','fff4e9',path,widths,i,2,across=Z,flat=.78,loose=1)


def beast(m,h,tone,demon):
    """Build the lizard and Gog with a common orbit and distinct jaw mechanics."""
    first=len(m.xyz)
    jade=tone=='428578'
    base,shadow,light = (('963b25','562219','d57a4c') if demon else
                         ('367468','1b4142','79a397') if jade else
                         ('796939','443921','bb9e56'))
    _nape(m,h,demon,base,shadow,light)
    m.loft(h,tone,[(p(x,y),r*.001,w*.001,paint) for x,y,r,w,paint in (
           (-68,-7,26,34,shadow),(-43,2,57,51,base),(-14,4,64,62,base),
           (13,6,56,62,tone),(42,5,43,56,base),(60,4,32,52,tone),
           (83,0,23,46,tone),(104,-5,18,40,base),(118,-10,13,32,tone),
           (124,-14,8,19,base),(126,-16,4,6,shadow))],64,FLESH,X,Y,smooth=7)
    drop=26 if demon else 0
    m.loft(h,'210f0e',[(p(x,y),r*.001,w*.001) for x,y,r,w in (
           (5,-20,16,45),(34,-20,11,53),(55,-17-drop*.45,6+drop*.52,48),
           (85,-19-drop*.5,6+drop*.51,39),(114,-22-drop*.5,4+drop*.5,31),
           (119,-22-drop*.5,3+drop*.47,14))],25,CLOTH,X,Y,smooth=3)
    m.loft(h,base,[(p(x,y),r*.001,w*.001,paint) for x,y,r,w,paint in (
           (-53,-28,18,28,shadow),(-27,-34,29,53,shadow),(4,-37,28,56,base),
           (32,-34,22,55,tone),(54,-32-drop*.74,14,52,base),
           (82,-30-drop,12,44,base),(109,-29-drop,10,36,light),
           (119,-28-drop,8,26,base),(124,-25-drop,4,10,shadow))],
           36,FLESH,X,Y,smooth=5)
    for s in SIDES:
        _eye(m,h,s,demon,base,light)
        _jaw(m,h,s,demon,base,light)
        # Rows of overlapping faceted scutes graduate from small cheek scales
        # to a raised, swept rim on the lower jaw.
        for row in range(7):
            for j in range(9):
                x=-38+8*j+3.4*(row%2)+1.2*sin(row*3.1+j)
                y=27-row*9+2.6*sin(j*1.7+row*2.3)
                z=62-.0041*x*x-.0038*(y+4)**2
                d=unit(v(x*.013,y*.016,s))
                q=p(x,y,z*s)
                lens(m,h,tone if (j+2*row)%4 else base,q,d,
                     .0048,.0051,.0024,FLESH,sides=7)
        for k in range(3):
            ridge(m,h,base,light,[p(39,-24-k*5,54*s),
                  p(8,-31-k*6,59*s),p(-34,-13-k*7,57*s)],
                  [1.1,2.8,1.2])
        if demon:
            _gog(m,h,s,base,light)
        elif jade:
            q=p(-33,-21,s*57)
            band(m,h,GOLD,q,Z,.009,.0018)
            lens(m,h,IVORY,q-.016*Y,s*Z,.0054,.009,.005,CLOTH)
    # Dark scale sutures and a pale ventral stripe run back into the neck.
    points=np.asarray(m.xyz[first:])
    x,y,z=points.T
    x-=(.22 if demon else .08)*np.maximum(0,x-.053)
    m.xyz[first:]=list(points)
    paint=np.asarray(m.colours[first:])
    skin=np.array([f[0]==FLESH for f in m.finish[first:]])
    fleck=np.cos(697*x+45*y)*np.sin(540*z+33*y)
    groove=np.exp(-16*(np.cos(602*x+80*y)+.6*np.cos(412*y+97*z)-.84)**2)
    mottling=np.sin(223*x-108*y)*np.sin(141*z-116*y)
    # A thin healed rake across the near temple.
    scar=np.exp(-((x+.41*y+.012)/.0019)**2-((y-.006)/.023)**4)
    value=.99+.18*fleck-.26*groove+.17*np.tanh(33*y)+.15*mottling+.54*scar*(z>0)
    paint[skin]*=value[skin,None]
    throat=np.clip((-y-.025-.001*drop)*34,0,1)*(.36 if not demon else .14)
    paint[skin]+=throat[skin,None]*colour(light)
    m.colours[first:]=list(paint.clip(0,1))
    turn(m,first,.27 if demon else .218,-.044 if demon else .079)
    if demon:
        _gog_mane(m,h)


def coral_crest(m,h):
    """A continuous scalloped sail, stiffened by long, swept rays."""
    first=len(m.xyz)
    def at(t,u):
        a = -.19+u*.44+.26*t
        r = 43+t*(123+52*sin(u*.4)-27*abs(sin(u*tau*.5)))
        # Fluted membrane between the embedded spines. Give the fan a
        # compound curve so it also has volume when viewed head on.
        fold=(4.6*sin(tau*u)+6.2*sin(2.4*u))*sin(t*2.7)
        return p(-13-r*sin(a),7+r*cos(a)*.863,16*sin(u*.8)*t+fold)
    for i in range(23):
        t=i/22
        for j in range(97):
            u=j/16
            q=at(t,u)
            shade=.69+.19*cos(2*tau*u)+.083*sin(u*13+t*3)
            pigment=(1-t)*colour('a6401f')+t*colour('f0a568')
            m.point(h,q,pigment*shade,CLOTH)
            if i and j:
                n=len(m.xyz)-1
                m.tris.extend(((n-98,n-97,n),(n-98,n,n-1)))
    for i in range(7):
        ridge(m,h,'86492c','f2c689',[at(t,i) for t in (0,.23,.55,.88,1.055)],
              [10,8,4,2,.4],CLOTH,12)
        for j in range(1,6):
            if i<6:
                ridge(m,h,'c5683c','f1a86c',[at(.08,i),at(.36,i+j/10),
                      at(.61,i+j/8),at(.92,i+j/6)],[1,.9,.6,.35],CLOTH,6)
    for s in SIDES:
        line=[p(54,41,0),p(36,47,38*s),p(2,44,55*s),
              p(-27,29,60*s),p(-44,5,52*s),p(-48,-24,36*s)]
        ridge(m,h,'7b4c29','f6c471',line,[4,5,6,6,6,3],METAL,12)
        for q in line[1:-1]:
            lens(m,h,GOLD,q+p(0,0,s*5),s*Z,.0036,.0036,.0026,METAL)
    turn(m,first,.218,.079)
