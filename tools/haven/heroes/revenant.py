"""Crowned death knight and lich. Measurements in the rider's orbital plane."""
from math import cos, sin

import numpy as np

from skin import CLOTH, LIGHT, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import cord, lens


def _p(x,y,z=0):
    return .001*v(x,y,z)


def _bone(m,h,tone,slices,sides=48,smooth=4):
    m.loft(h,tone,[(_p(x,y),r*.001,w*.001,shade) for x,y,r,w,shade in slices],
           sides,CLOTH,smooth=smooth)


def _dental_arc(m,h,s):
    """The upper incisors close in front of the lower row. Each tapers to a root."""
    for i,(x,z,width) in enumerate(((66,4,4.2),(64,11.8,3.8),(60,18.3,4.1),
                                     (54.3,24,3.8),(47.6,27.6,4.1),
                                     (40,30,4.6),(31.5,31,4.7))):
        tangent = unit(_p(-z*.063,0,s))
        wear = .93*sin(i*3.67+s*2.9)
        for upper in (True,False):
            direction = 1 if upper else -1
            crown = -52+wear+(1.45 if i==2 and upper else 0)
            if i==2 and upper and s==-1:
                crown+=1.3
            section = ((.0,.62),(.7,.93),(3.1,1.),(7,.89),(9,.82),(13,.58),(15,.25))
            root = _p(x-(0 if upper else 1.7),crown,s*z)
            line=[]
            for j,(rise,r) in enumerate(section):
                length=rise*(1-.23*i/6)
                centre=root+_p(-.175*rise,length*direction,.042*s*rise)
                shade=('917457','b9a582','cfbf9e','b8a283','907051','664331','634a36')[j]
                line.append((centre,.00098*r*width,.001*r*(3.28+.18*i),shade))
            m.loft(h,'d2be9c',line,13,CLOTH,direction*Y,tangent,smooth=2)


def _face(m,h,tone,mage):
    # One continuous surface through brow ridge, orbital rims, zygoma, temples
    # and maxilla keeps the socket in the bone even at oblique viewing angles.
    first=len(m.xyz)
    _bone(m,h,tone,(
        (38,-47,24,29,'695337'),(38,-43,28,34,'927a5b'),(37,-38,30,36,tone),
        (32,-32,33,37,'b4a080'),(23,-26,40,41,'af936c'),
        (9,-19,54,49,tone),(-5,-14,68,56,tone),
        (-10,-7,75,61,tone),(-12,3,78,62,tone),(-13,15,80,62,tone),
        (-12,24,82,64,tone),(-14,38,81,66,tone),(-13,58,77,64,'d5c09b'),
        (-17,74,63,55,'bca580'),(-21,87,41,38,tone),(-24,92,16,14,tone)
    ),164,8)
    pts=np.asarray(m.xyz[first:])*1000
    x,y,z=pts.T
    col=np.asarray(m.colours[first:])
    w=np.abs(z)
    front=np.clip((x+1)/26,0,1)
    u=(w-30)/18.7
    vertical=(y-3.1-.28*(w-30))/14.4
    radius=(np.abs(u)**2.4+np.abs(vertical)**2.4)**(1/2.4)
    orbit=front/(1+np.exp(np.clip(12*(radius-.973),-60,60)))
    rim=front*np.exp(-((radius-1.11)/.193)**2)
    cheek=np.exp(-((w-45)/13)**2-((y+13)/9)**2)*front
    pit=np.exp(-((y+28)/10)**2-((w-31)/12)**2)*front
    temple=np.exp(-((x-8)/28)**2-((y-10)/18)**2)
    bridge=np.exp(-((y+5)/15)**2-(w/9)**2)*front
    nose_radius=((w/np.clip(6.7-.245*(y+16),3.8,11))**2+
                 ((y+16)/13)**2)**.5
    nose=front/(1+np.exp(np.clip(15*(nose_radius-1),-60,60)))
    brow=np.exp(-((y-18-.26*(w-17))/6.5)**2-((w-23)/16)**2)*front
    x+=10.4*brow+3.8*rim-21*orbit+8*cheek-7*pit+7.8*bridge-15*nose
    z*=1-.104*temple-.089*orbit+.061*cheek
    # Stain the recesses and the sutures between the maxillary roots.
    root=np.exp(-((y+41)/6)**2)*(.5+.5*np.cos(w*.827))
    pore=.062*np.sin(1.54*x+1.79*z)*np.cos(1.13*y+.5*z)+.038*np.sin(2.4*y+z)
    mineral=.102*np.cos(x*.238-y*.193)*np.cos(z*.315+.10*y)
    scar=np.exp(-((z-42-.34*(y-25)-.9*np.sin(y*.62))/1.06)**2)*np.exp(-((y-28)/15)**2)*front
    col*=np.maximum(.3,.978+pore+mineral+.17*rim-.41*pit-.32*root-.4*temple-.72*scar)[:,None]
    x-=scar*1.35
    void=np.clip((orbit+nose)*1.41,0,1)[:,None]
    col=col*(1-void)+colour('170e09')*void
    pts[:,0]+=pore*1.32
    m.xyz[first:]=list(pts*.001)
    m.colours[first:]=list(col.clip(0,1))
    for s in SIDES:
        # A subdued rim of reflected cyan within the deep lich sockets.
        if mage:
            d=unit(X+s*Z*.33)
            lens(m,h,'17434a',_p(44,4,s*25),d,.009,.0054,.004,CLOTH)
            lens(m,h,'38b6cd',_p(47,4,s*26),d,.0051,.003,.002,LIGHT)
            lens(m,h,'f1ffff',_p(49,4,s*26),d,.0016,.001,.001,LIGHT)
        # Shallow chips on the orbital rim and the infraorbital foramen.
        d=unit(.86*X+s*Z)
        lens(m,h,'4a3221',_p(50,-17,s*34),d,.0021,.0017,.0014,CLOTH)
        # Lateral arch continues behind the plane of the face.
        path=[_p(x,y,s*z) for x,y,z in
              ((41,-20,32),(34,-14,46),(14,-11,57),(-6,-13,58),(-31,-13,51))]
        cord(m,h,'b59872',path,[.002,.007,.006,.0038,.002],CLOTH,18,4,tone)
    cord(m,h,'af926c',[_p(58,-29),_p(55,-24),_p(52,-20)],
         [.002,.001,.0006],CLOTH,9,3,tone)


def sculpt(m,h,tone,mage):
    _face(m,h,tone,mage)
    # The mandible is an arch surrounding a recessed, dark oral cavity.
    _bone(m,h,'31261c',((36,-66,21,23,'281d13'),(35,-52,28,30,'160f0c'),
          (34,-37,24,25,'251b15')),34)
    _bone(m,h,tone,((46,-82,11,13,'967e63'),(45,-79,19,23,'b8a47f'),
          (45,-75,21,27,tone),(44,-69,20,29,'bda584'),
          (44,-64,21,31,'a89071'),(45,-60,19,29,'715735')),54)
    for s in SIDES:
        _dental_arc(m,h,s)
        lens(m,h,'3d3024',_p(14,-42,39*s),s*Z,.025,.024,.004,CLOTH)
        path=[_p(x,y,s*z) for x,y,z in ((46,-72,20),(31,-69,31),
              (8,-65,39),(-8,-60,44),(-12,-43,46),(-16,-23,48),(-19,-16,45))]
        cord(m,h,'b9a17c',path,[.008,.01,.009,.010,.009,.007,.005],CLOTH,20,5,tone)
        m.loft(h,tone,[(_p(x,y,z*s),w*.001,r*.001,shade) for x,y,z,w,r,shade in
             ((-4,-67,44,7,5,'795d47'),(-5,-60,45,11,6,tone),
              (-4,-44,45,14,5,'ad9574'),(-7,-32,45,13,5,tone),
              (-4,-23,45,9,4,tone),(1,-18,45,3,2,'866948'))],18,CLOTH,smooth=3)
        # Age lines on the thinner plate of the temporal bone.
        for j in range(3):
            path=[_p(-5-8*j-2*k,31-4*k,s*(60.3-1.06*k+.63*j)) for k in range(6)]
            cord(m,h,'8e704f',path,[.00025,.00064,.0006,.00048,.00036,.0002],CLOTH,7,2)
