"""Mounted portraits. Dimensions in millimetres, relative to the eye plane."""
from math import atan2, cos, exp, sin, tau
from typing import NamedTuple

import numpy as np

from skin import FUR, GOLD, LIGHT, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import band, cord, lens
from portrait_paint import paint as portrait_paint
from hair import scalp


FLESH = 10

# Jaw breadth, nasal projection/width, cheek height, brow, age and mouth breadth.
# Columns are Might male, female and Magic male, female. Helmets and creature
# heads without an exposed human face have no entry.
SCULPTS = {
    'academy': [(6,18,8,2,6,.1,18),(-1,15,7,3,3,0,19),
                (4,20,8,-2,6,.85,19),(-3,13,6,3,2,0,16)],
    'dungeon': [(-1,18,6,3,5,.3,17),(-3,16,6,4,4,.1,18),
                (1,19,7,4,5,.6,16),(-4,14,6,3,3,.1,16)],
    'haven': [None,(1,16,7,1,3,.1,17),None,(-2,14,6,0,2,0,16)],
    'stronghold': [(8,13,11,-2,9,.6,23),(2,16,7.6,2,4,.21,16.9),
                   (6,19,10,-3,9,1,22),(3,15,9,2,6,.4,20)],
    'sylvan': [(1,17,6,3,5,.3,17),(-3,15,6,4,3,0,16),
               (0,20,7,1,6,1,17),(-2,13,6,2,2,.1,18)],
    'swamp-bestiary': [None,None,None,(.2,20,7.55,1,4.6,.89,17.4)],
    'dragon-utopia': [(4,19,8,0,6,.6,19),(1,15,7,1,3,.25,18)],
    'inferno': [None,(1,17,7,2,4,.2,18),None,(-2,15,7,3,4,0,20)],
    'conflux': [None,None,None,(-1,16,7,2,3,.1,19)],
    'necropolis': [None,(-3,16,6,2,4,.25,17),None,(-4,15,6,3,3,.4,18)]
}


class Profile(NamedTuple):
    """Lengths and offsets in the frontal plane, relative to the eye line."""
    spacing: float
    half_eye: float
    tilt: float
    brow_arc: float
    bridge_length: float
    nose_curve: float
    smile: float
    lip_depth: float
    chin: float
    length: float
    cheek: float
    iris: str


# The ranger has a high malar arch and fine lifted eyes. The sun knight has a
# longer nose, square chin and level gaze. The priestess has a softer midface.
# Keep the family resemblance of each court while varying skeletal proportions.
PROFILES = {
    'academy': [
        Profile(20,9.5,.4,2.4,1.8,1.2,-1,.74,2,1.03,1,'775729'),
        Profile(21.3,11,2.2,5.1,-.2,-.8,.9,1.28,-1,.99,1,'685dc6'),
        Profile(20.8,9.9,.15,2.7,2.2,2,-1.7,.76,1,1.04,-.3,'694525'),
        Profile(20,9.6,1.2,3.8,-1.7,-.6,.24,.89,-.8,.975,-1,'63a8bb')],
    'dungeon': [
        Profile(21.9,10.8,2.6,2.4,1,1.2,-.9,.89,2,1.04,1.5,'897366'),
        Profile(22.5,10.3,2.7,4.4,.9,.4,-.8,.84,0,1.01,2.4,'915589'),
        Profile(20.5,10.4,2,3,2,.8,-1.5,.87,2,1.07,1,'745c98'),
        Profile(20.8,10.8,2.45,5.2,.3,-1,.92,1.14,-1.2,1.02,1.5,'66468b')],
    'haven': [None,
        Profile(20.2,9.7,.68,2.4,1.4,1.1,-.96,.89,2,1.01,-.2,'355965'),
        None,Profile(21.6,10.3,.28,4.8,-1.5,-1.5,.92,1.17,-2.3,.948,-1.5,'875334')],
    'stronghold': [
        Profile(21.4,9.5,-.4,2.1,-1.9,1.1,-2,.92,3.1,.98,1,'8d5c1f'),
        Profile(20.3,9.63,1.71,3.46,.92,1.03,-1.89,1.025,2.3,1.053,2.4,'532f21'),
        Profile(21.1,9.15,.85,2.7,2.5,2,-2.4,.8,2.5,1.046,.5,'8b8862'),
        Profile(20.7,9.81,1.86,3.75,-.1,-.8,-1.37,1,1,.99,1.4,'854926')],
    'sylvan': [
        Profile(21.2,10.6,1.65,2.1,1.3,1.5,-.6,.74,1.8,1.04,1.3,'546830'),
        Profile(22.3,10.75,2.15,3.1,.95,.32,.2,.91,-.6,1.036,2.1,'407563'),
        Profile(21,10.1,1.72,3.8,2.5,2.2,-1.4,.85,.85,1.06,1.8,'596f68'),
        Profile(21.9,10.3,1.5,5.4,-1.1,-1.53,1.75,1.06,-.9,.978,1,'657c3f')],
    'swamp-bestiary': [None,None,None,
        Profile(19.8,9.44,.34,2.57,2.35,2.6,-.91,.73,1.82,1.093,1.68,'674220')],
    'dragon-utopia': [
        Profile(21.1,9.4,.48,2.7,1.3,2,-1.4,1,1.94,1.045,.4,'74531f'),
        Profile(21.45,10.4,1.45,4.2,.2,.4,.52,1.13,.91,1.02,.76,'845822')],
    'inferno': [None,Profile(20.9,10.3,1.42,3.2,.9,1.1,-1,1.04,.84,1.01,.36,'9b4115'),
        None,Profile(21.7,10.9,2.18,5.5,-.6,-1.2,1.46,1.36,-.5,.98,1.6,'b64b1e')],
    'conflux': [None,None,None,
        Profile(21,10.9,1.64,4.65,.3,-.48,.2,1.22,-.41,1.018,.93,'364bc0')],
    'necropolis': [None,Profile(20.4,10.3,.66,3.1,.84,.86,-1,.86,.6,1.022,1.93,'45668a'),
        None,Profile(21.1,10.2,1.64,4.8,.51,-.66,-.48,1,-1,1.035,1.6,'51726c')]
}


def _interpolate(y,stations,values):
    """Cubic cross sections without rings at the construction stations."""
    i=np.clip(np.searchsorted(stations,y),1,len(stations)-1)
    span=stations[i]-stations[i-1]
    t=(y-stations[i-1])/span
    slope=np.gradient(values,stations)
    return (values[i-1]+t*t*(3-2*t)*(values[i]-values[i-1])
            +span*t*(1-t)*((1-t)*slope[i-1]-t*slope[i]))


def _patch(m,h,grid,paint,finish,positive=True):
    """Join strips without closing the outer edge across the face."""
    width=len(grid[0])
    for i,strip in enumerate(grid):
        for j,p in enumerate(strip):
            d=m.point(h,p,paint[i][j],finish)
            if i and j:
                for tri in ((d-width-1,d-width,d),(d-width-1,d,d-1)):
                    m.tris.append(tri if positive else tri[::-1])


def _lips(x,y,z,front,pigment,profile,mouth,woman,spirit,age):
    """Sculpt two mobile lip pads and a recessed seam into the same skin sheet.

    The lower lip spreads farther to the sides than the upper tubercle. The
    corners turn in towards the modiolus and the white roll loses definition
    before reaching either corner.
    """
    t=z/(mouth*(1.016 if woman else 1.056))
    at=np.abs(t)
    extent=1/(1+np.exp(np.clip(22*(at-.93),-30,30)))
    extent*=np.clip(front*2,0,1)
    roundness=np.maximum(.025,1-t*t)
    pit=-39.6-.61*profile.bridge_length
    seam=pit+.55*np.exp(-((at-.25)/.17)**2)
    seam+=(profile.smile*1.24-.4*age)*np.minimum(t*t,1)+(.31+.33*profile.smile)*t
    seam-=.49*np.exp(-((at-.73)/.21)**2)
    offset=y-seam
    bow=(4.34+1.39*np.exp(-((at-.238)/.168)**2))*(1-.42*at)
    top=np.maximum(1.0,bow*profile.lip_depth*roundness**.35)
    bottom=.97+4.88*profile.lip_depth*roundness**.7*(1-.32*age)
    u=offset/np.where(offset>0,top,bottom)
    width=roundness**.6
    def lobe(centre,radius):
        return extent*np.exp(-((u-centre)/radius)**2)
    tubercle=np.exp(-(t/.19)**2)
    pads=np.exp(-((at-.225)/.23)**2)
    upper=lobe(.38,.60)*(1+.12*tubercle)
    lower=lobe(-.47,.53)*(.87+.16*pads)
    closed=extent*np.exp(-(offset/(.41+.38*width))**2)
    groove=extent*np.exp(-(offset/.37)**2)
    vermilion=lobe(.91,.18)
    corner=np.exp(-((at-.97)/.094)**2-(offset/1.26)**2)*front
    flesh=(1-.17*age)*profile.lip_depth**.6*width
    x+=flesh*(3.15*upper+3.09*lower-1.31*closed+.39*vermilion)
    x-=corner*.54
    # Incised radial furrows break up the reflection on the lower pad.
    furrows=np.sin(3.2*z+.93*np.sin(z+.3*y)+.24*t*offset)
    x+=.055*furrows*lower
    stain=colour('714e83' if spirit else 'a84847' if woman else '874f43')
    wet=colour('342138' if spirit else '431e20')
    coverage=np.clip(1.12*lobe(0,1.04),0,1)*(.72 if woman else .43)*(1-.37*age)
    tone=stain*(.81+.054*furrows+.42*lower-.26*upper)[:,:,None]
    pigment[:]=pigment*(1-coverage[:,:,None])+tone*coverage[:,:,None]
    shadow=np.clip(.61*closed+.39*groove+.52*corner,0,1)[:,:,None]
    pigment[:]=pigment*(1-shadow)+wet*.58*shadow
    glint=lobe(-.46,.19)*width*(.029+.053*np.cos(z*2.7+.2*y)**4)
    pigment+=glint[:,:,None]*np.array([1,.77,.71])
    pigment*=1+(.09*vermilion-.19*lobe(-1.28,.45))[:,:,None]


def _nose(x,y,z,front,profile,nose,bridge,woman,age):
    """From the radix to the subnasale, including a turned-under nasal tip.

    The alar rim is part of the continuous cheek surface. Each nostril is a
    depressed oval under that rim, with dark occlusion in the cup.
    """
    side=np.abs(z)
    tip=-23.3+.64*woman-.99*profile.bridge_length
    gate=np.clip(front*2,0,1)
    local=y-tip
    scale=bridge/7
    span=side/scale
    def pad(height,depth,centre,radius):
        return gate*np.exp(-((local-height)/depth)**2-((span-centre)/radius)**2)
    # A softly convex bridge, a distinct supratip break and paired cartilage.
    x+=nose*(.78*pad(11.9,17.1,0,6.96)+.445*pad(.65,5.73,0,6.69))
    x+=profile.nose_curve*pad(10.2,6,0,6.1)
    x-=.34*pad(4.1,2.1,0,4)
    x+=1.41*pad(.98,3.8,2.65,2.9)
    x+=2.95*pad(1,6.8,5.1,3.86)
    ala=pad(-1.94,4.2,8.52,4.25)
    x+=(5.56 if woman else 6.43)*ala
    # Septal column projects below the alar base, with a round underside.
    x+=5.16*pad(-4.37,3.06,0,2.74)
    x-=1.5*pad(-6.9,1.58,0,4.62)
    crease=pad(-1.38,4.27,12.72-.04*(local+2)**2,1.62)
    x-=(.69+age*.73)*crease
    arch=local+4.6-.19*(span-6.3)+.108*(span-6.3)**2
    r=((span-6.35)/2.64)**2+(arch/1.07)**2
    cup=gate*np.exp(-np.minimum(45,r**1.45))
    rim=gate*np.exp(-((np.sqrt(r)-1.4)/.48)**2)
    x+=.38*rim-1.72*cup
    # Carry the tip's protrusion into the underside before turning it back.
    x+=2.13*pad(-2.17,2.89,0,5.24)
    return tip,ala,crease,cup,rim


def _brow_shape(t,s,profile,woman,age):
    """The brow bone carries the full arc. Break symmetry at the outer third."""
    arc=profile.brow_arc*(.58+.14*woman)
    level=8.24+arc*np.sin(t*4.32-1.08)+1.19*t-1.69*t*t
    level+=s*(.19+.81*t+.35*profile.smile)-.56*age+.25*profile.smile
    level+=min(0.,profile.smile)*(1.23-1.72*t)
    width=(1.68 if woman else 2.31)*(.1+.9*(1-t**2.16))*np.minimum(1,.19+6*t)
    return level,width


def _brow(m,h,surface,s,profile,base,hair,woman,age):
    """Individual short overlapping strokes, rooted in the pigmented skin."""
    fibre=colour(hair)
    if fibre.max()>.31:
        fibre*=.26+.48*age
    for i in range(64):
        t=(i+.45)/64
        root=t*.91
        reach=.029+.105*t+.016*sin(i*1.72)
        height=.67*cos(i*2.39)
        path=[]
        for u in (0.,.32,.68,1.):
            step=root+u*reach
            lateral=profile.spacing-13+31.7*step
            level,width=_brow_shape(step,s,profile,woman,age)
            y=level+width*(height+.94*(u-.5)*(1.47-t))
            p=surface(y,s*lateral)
            p[0]+=.00014+.00032*sin(u*3.14)
            path.append(p)
        r=(.00018 if woman else .00025)*(1-.52*t)
        dye=fibre*(.56+.21*sin(i*.88))+base*.053
        grid=[[p-Y*w,p+.53*w*X,p+Y*w] for p,w in zip(path,[.67*r,r,.74*r,.25*r])]
        _patch(m,h,grid,[[dye,dye*1.35,dye] for _ in grid],FUR,s>0)


def _orbit(m,h,surface,s,profile,base,hair,woman,spirit,age):
    """An occluded eyeball with radial iris fibres and independently turned lids."""
    iris=colour(profile.iris)
    cold=colour('342c47' if spirit else '522831')
    skin=base*.71+cold*.29
    lining=skin*np.array([.78,.52,.56])
    upper,lower=[],[]
    upper_tint,lower_tint=[],[]
    eye,paint=[],[]
    edge=skin*.12+cold*.37
    mid,half=profile.spacing,profile.half_eye*.99
    inner=surface(-1.35,s*(mid-half))[0]*1000
    outer=surface(profile.tilt,s*(mid+half))[0]*1000
    eyelashes=[]
    lower_edge=[]
    # Interpolate a sphere under the lids with its pole subtly directed
    # inward. Keep the high point below the upper lid so it meets the cornea.
    for j in range(57):
        t=j/28-1
        lateral=s*(mid+half*t)
        tilt=profile.tilt*t+.11*s-.37-.47*age
        aperture=(.835+.085*woman-age*.069)*(.953+.046*profile.smile+.025*s)
        medial=exp(-((t+.81)/.155)**2)
        sweep=(1-.992*t*t)**.68
        top=tilt+2.94*aperture*sweep*(1-.26*t)-.56*medial
        bottom=tilt-2.44*aperture*sweep*(1+.48*t)-.26*medial
        x0=inner+(.5+.5*t)*(outer-inner)
        grid,dyes=[],[]
        for k in range(19):
            u=k/18
            level=bottom+u*(top-bottom)
            p=surface(level,lateral)
            dx=abs(lateral)-mid+.38-.72*s
            dy=level+.35+.35*age
            r=np.hypot(dx,dy)
            # Curved sclera and a clear, slightly more convex cornea.
            sphere=(12.95**2-(half*t)**2-level**2)**.5
            dome=x0+sphere-(12.95**2-half**2)**.5-1.32*sweep
            p[0]=max(p[0]+.00034,.001*(.22+dome))
            p[0]+=.00077*exp(-(r/3.69)**2)
            sheen=exp(-((dx+1.18*s)**2+(dy-.68)**2)/.69)
            if spirit:
                c=colour(spirit)*(.079+.84*exp(-(r/3.89)**2))+.43*exp(-(r/1.17)**2)
            else:
                theta=atan2(dy,dx)
                striae=.85+.14*sin(theta*33+2*r)+.11*sin(theta*17+r)
                centre=iris*(1.49-1.02*u)*striae
                centre+=colour('966735')*.22*exp(-((r-2.15)/.56)**2)
                pupil=exp(-min(60,(r/1.94)**8))
                centre=centre*(1-pupil)+colour('110e0d')*pupil
                centre*=1-.77*exp(-((r-3.98)/.55)**2)
                white=colour('d5ccc8')*(.54-.48*abs(t)**2)+cold*abs(t)**2*.55
                blend=min(1.,max(0.,(r-3.95)/.57))
                c=white*blend+centre*(1-blend)
                c*=.93+.045*cos(3.2*r+theta)
                c+=.043*exp(-((dy+.77)/.22)**2-((r-3.1)/.92)**2)
            grid.append(p)
            dyes.append(np.clip(c*(1-.83*u**2)+.69*sheen,0,1))
        eye.append(grid)
        paint.append(dyes)
        # Each station gives its distance from the edge, depth fraction and
        # tint. Roll the upper rim forward, undercut the crease, then fade the
        # outer rows into the brow. The lower lid is narrower and translucent.
        upper_rows=[
            (-.13,.97,edge*.37),(.16,1.04,edge*.11),
            (.57,1.12,edge*.19),(.94,1.08,lining*.82),
            (1.45,1.02,skin*.74),(2.07,.94,skin*.92),(2.66,.71,skin*.66),
            (3.15,.47,skin*.52),(3.54,.29,skin*.22),(3.88,.35,skin*.52),
            (4.4,.27,skin*.57),(5.5,.15,skin*.78),(6.1,-.12,base*.85)]
        lower_rows=[
            (-.06,.96,cold*.52),(.18,1.02,lining*.82),
            (.37,1.05,skin*.86),(.54,1.01,lining*.89),(.82,.93,skin*.59),
            (1.24,.77,skin*.78),(1.78,.51,skin*.82),(2.25,.27,skin*.71),
            (2.96,.14,skin*(.71-.2*age)),(3.66,.035,skin*.83),(4.44,-.13,skin*.84)]
        for rows,geo,tint,bound,sign in ((upper_rows,upper,upper_tint,top,1),
                                         (lower_rows,lower,lower_tint,bottom,-1)):
            crest=grid[-1 if sign==1 else 0][0]
            row=[]
            for y,portion,c in rows:
                q=surface(bound+y*sign*(.09+.91*sweep),lateral)
                # Beyond the rim blend into the skin without ever folding
                # it back out through the overlying ridge.
                q[0]+=portion*max(.00042,crest-q[0])+.00026*sin(portion*1.5)
                row.append(q)
            geo.append(row)
            tint.append([np.clip(c,0,1) for y,portion,c in rows])
        eyelashes.append(upper[-1][1])
        lower_edge.append(lower[-1][1])
    _patch(m,h,eye,paint,LIGHT if spirit else FLESH,s>0)
    _patch(m,h,upper,upper_tint,FLESH,s>0)
    _patch(m,h,lower,lower_tint,FLESH,s<0)
    # The upper and lower lash lines anchor both canthi. Lashes turn out
    # tangentially and become shorter towards the nose.
    cord(m,h,'221617',eyelashes,[.00028+.00023*(1-t*t)
         for t in np.linspace(-1,1,len(eyelashes))],FUR,7,1)
    for j in range(10,55,2):
        t=j/56
        p=eyelashes[j]
        size=(1.16 if woman else .68)*(.49+.52*t)*(.91+.21*cos(j))
        forward=size*v(.00202,-.00015,.00137*s*t)
        curl=size*v(.00049,.00086,.00084*s*t)
        cord(m,h,'211824',[p,p+.57*forward,p+forward,p+forward+curl],
             [.00018,.00015,.00012,.00007],FUR,5,1)
        if j>31:
            p=lower_edge[j]
            cord(m,h,'49302a',[p,p+.5*forward,p+.66*forward-.62*curl],
                 [.00019,.00014,.00008],FUR,5,1)
    duct=eye[3][6]
    lens(m,h,'663337' if not spirit else '465282',duct,X,.00099,.00063,.00053,FLESH)
    if spirit:
        for j in range(2):
            path=[surface(-11-j*3+.29*i+np.sin(i),s*(24+2*i))+.00038*X for i in range(10)]
            cord(m,h,'9cc8ff',path,.00036,LIGHT,6)
    _brow(m,h,surface,s,profile,base,hair,woman,age)


def _ear(m,h,s,skin,elf,woman):
    """Fold a raised helix and inner ridge around the recessed ear bowl."""
    origin=v(-.006,-.009,s*.049)
    base=colour(skin)
    rows,paint=[],[]
    # Travel from the concha over the lip and back under the skull.
    for r,depth,tone in ((.05,4,.29),(.26,5,.44),(.49,9,.89),(.61,8,.61),
                         (.72,7,.55),(.81,10,.91),(.91,10,1.08),(1,8,.83),
                         (.97,5,.68),(.81,2,.56),(.42,-3,.43),(.05,-5,.4)):
        row=[]
        shades=[]
        for i in range(41):
            a=tau*i/40
            u,w=cos(a),sin(a)
            point=max(0,.8*w-.6*u)**12*r**2 if elf else 0
            dx=(11.8*u-4*w)*r-22*point
            dy=19.8*w*r+18*point
            dz=depth-.19*dx+5*point
            row.append(origin+.001*v(dx,dy,s*dz))
            shades.append(base*tone*np.array([1,.88,.86]))
        rows.append(row)
        paint.append(shades)
    _patch(m,h,rows,paint,FLESH,s<0)
    lens(m,h,skin,origin+v(.008,-.002,.007*s),s*Z,.004,.005,.003,FLESH)
    if woman:
        band(m,h,GOLD,origin+v(.004,-.02,.007*s),X,.006,.0011,count=20)


def face(m,h,town,mage,skin,hair,woman,elf,spirit):
    """Carve continuous facial planes and paint the relief before reduction."""
    jaw,nose,bridge,cheek,brow,age,mouth = SCULPTS[town][2*mage+woman]
    profile=PROFILES[town][2*mage+woman]
    first=len(m.xyz)
    complexion=colour(skin)
    # Chin through crown. The mandibular angle rises separately at the ears.
    stations=np.array([
        (-69,7,44,30),(-67,15,51,16),(-64,21,55,0),(-59,28,56,-19),
        (-53,35,55,-34),(-44,40,56,-40),(-29,46,57,-50),(-13,50,56,-62),
        (0,50,56,-68),(14,50,58,-69),(30,49,56,-66),(47,44,48,-57),
        (60,34,36,-44),(68,21,20,-28),(71,9,6,-14)])
    # Concentrate loops along the centreline and in the two expression bands
    # without paying for the same resolution across the nape and scalp.
    y=np.r_[np.arange(-69,-50,1.25),np.arange(-49.5,-32,.47),
            np.arange(-31.8,-15,.48),np.arange(-14.55,17,.66),
            np.arange(17.2,44,1.51),np.arange(45,68,3.4),68.9,71]
    y=y[:,None]
    count=232
    a=np.arange(count)*tau/count
    a-=.54*np.sin(a)+.045*np.sin(2*a)
    front=np.maximum(0,np.cos(a))
    width,browline,nape=[_interpolate(y,stations[:,0],p) for p in stations.T[1:]]
    width+=(1.46*jaw-4.93*woman)*np.exp(-((y+45)/21)**2)
    width-=(5.8 if woman else 1.6)*np.exp(-((y+57)/12.6)**2)
    width+=(profile.cheek*.75+(.24 if woman else 2.1))*np.exp(-((y+9)/22)**2)
    width-=1.74*np.exp(-((y-10)/10)**2)
    z=-np.sin(a)*width
    x=(browline+nape)/2+(browline-nape)/2*np.cos(a)
    # Fade the broad facial plane into the narrower, rounded tip of the chin.
    chin_weight=np.clip((y+68)/27,0,1)
    chin_weight=chin_weight**2*(3-2*chin_weight)
    x+=front*(1-front**2)*chin_weight*(
        15+(1.4 if woman else 4.7)*np.exp(-((y+40)/21)**2))
    # Raise the jaw towards the ear by physical distance from the midline.
    # An angular falloff also lifts the sides of the very last loop, pinching
    # the underside of the chin into a point.
    jaw_blend=np.clip((-y-19)/49,0,1)
    angle=(z/32)**2+.38*np.maximum(0,(22-x)/45)
    jaw_angle=angle/(1.+angle**5)**.2
    y=y+jaw_blend**1.6*jaw_angle*(12.1 if woman else 9.3)
    y+=1.2*jaw_blend**6
    y+=woman*2.1*jaw_blend**1.7
    x-=woman*1.65*jaw_blend**2*front
    side=np.abs(z)
    def relief(level,height,lateral,span):
        return np.clip(front*2,0,1)*np.exp(-((y-level)/height)**2-((side-lateral)/span)**2)
    socket=relief(.9,7.2,profile.spacing,15)
    ridge=relief(5.5+.16*side,6.1,profile.spacing,17)
    malar=relief(-21+cheek+.24*side,9,30+profile.cheek,14)
    hollow=relief(-36+cheek+.55*(side-29),11,34,14)
    fold_axis=(bridge+6.6)-.71*(y+27)-.013*(y+27)**2
    fold=relief(-34,9.3,fold_axis,2.1)
    pad=relief(-32,13,fold_axis+5.9,7.17)
    fossa=relief(9,12,43,8)
    trough=relief(-9+.016*(side-24)**2,2.4,19,12)
    lower_lid=relief(-5.6+.012*(side-22)**2,2.2,22,11)
    x+=(brow*.79+.54)*ridge-5.77*socket+(2.84+.81*profile.cheek)*malar
    # Carry the expression into the cheek and lower eyelid. Keep the
    # compression on the same side as the raised corner of the mouth.
    lift=profile.smile*(.73+.24*np.sign(z))
    x+=lift*(.94*relief(-25+.26*side,9,24,12)+.43*lower_lid)
    x+=.74*profile.cheek*relief(-17+cheek+.37*(side-29),8,34,11)
    # Brow compression and two oblique folds at the root of the nose.
    tension=max(0.,-profile.smile)*.42
    knit=relief(9,8,4.7+.31*(y-8),1.72)
    x+=tension*(1.9*relief(4,4.3,12,8)-1.04*knit+.8*relief(9,6,2,4))
    # Continue the high zygomatic arch into the side plane of the face.
    x+=1.38*relief(-14+cheek+.37*(side-29),5.5,35,10)
    x-=.94*relief(-29+cheek+.72*(side-29),7.4,39,9)
    x-=(1.72+2.69*age+.45*profile.cheek)*hollow+1.53*fossa
    # A continuous plane from the cheek arch to the chin and an inset temple
    # keep the silhouette angular without a hard seam across the lower cheek.
    x-=relief(-41,15,28,10)*(.38+.81*woman)
    x-=relief(-10,24,44,7)*1.44
    # Carry the forehead into the nasal root. The brow projects farther in
    # the broad male skulls, while the temples turn away on the finer faces.
    x-=relief(29,22,0,32)*(.35+.39*brow)
    x+=relief(4,8,0,7)*(1.12+.36*brow)
    x-=relief(-19,16,8,3.8)*.72
    x-=age*1.29*trough
    x+=(.83+.68*age)*lower_lid
    x-=(.28+age*1.58)*fold
    x+=1.67*relief(8,10,0,9)+(1.07+age*.86)*pad
    x+=1.36*relief(-19,13,20,12)
    tip,ala,crease,cup,rim=_nose(x,y,z,front,profile,nose,bridge,woman,age)
    # Orbicularis pad and the twin columns from the columella to the lip.
    mouth_y=-39.6-.61*profile.bridge_length
    x+=1.11*relief(mouth_y+7,4.8,3.4-.13*(y-mouth_y),1.68)
    x-=.53*relief(mouth_y+7,5.3,0,1.54)
    x+=(2.05+profile.lip_depth*.84)*relief(mouth_y,11.38,0,mouth*.93)
    x-=1.29*relief(mouth_y,12,15,7)
    x-=1.82*relief(mouth_y-8.5,2.83,0,11.1)
    x+=(2.23+profile.chin*.93)*relief(-57,7.93,0,12.2)
    x-=(.19+.45*age)*relief(-57,4.45,0,2.79)
    x-=1.06*relief(mouth_y+profile.smile,3,mouth,3.1)
    # Malar furrows, fine age lines and a slight asymmetry to the brows.
    lines=relief(23+1.25*np.cos(side*.19),1.2,0,28)
    lines+=.67*relief(29+1.6*np.cos(side*.17),1.1,0,25)
    lines+=relief(13,6,4.2+.16*(y-12),1.35)
    for angle in (-.38,-.16,.19):
        lines+=relief(-1+angle*(side-30),.93,36,6.3)
    x-=lines*.7*age**1.5
    x+=ridge*np.sign(z)*.31
    # Glaze cool occlusion in the orbit, warm the cheek, deepen the lip seam.
    value=1-.66*socket+.125*ridge+.18*malar-.255*hollow-(.024+.29*age)*fold
    value-=tension*(.21*knit+.22*relief(1,5,12,7))
    value-=.17*fossa+(.12+.26*age)*trough+.23*crease
    value+=.13*lower_lid+.106*ala+.06*rim
    value-=.37*age*lines+.28*relief(2,5,33,7)+.19*relief(-4.4,4,22,13)
    value-=.14*relief(-53,9,22,17)+.14*relief(21,13,39,9)
    value-=.44*relief(tip-5.3,2.16,4.1,9.8)+.22*relief(mouth_y-8,3,0,14)
    value-=.22*age*relief(-8,1.6,22,12)+.19*relief(-41,3,mouth,3.1)
    value-=.19*relief(-3,6,11,5)+.22*relief(-24,4,bridge+4,1.8)
    value+=.16*relief(tip+1,3,0,3)+.13*relief(-9,10,0,3)
    value-=.17*relief(-17,11,bridge,3.8)+.22*relief(1,8,8,4)
    value+=.17*relief(-56,4.7,0,8)-.12*relief(-47,5,15,7)
    # Feathered underpainting prevents the brow breaking up into disconnected
    # points at LOD0. Preserve lighter heads and the cold hue of the spirits.
    t=(side-profile.spacing+13)/31.7
    level,radius=_brow_shape(np.clip(t,0,1),np.sign(z),profile,woman,age)
    brow_pad=np.exp(-((y-level)/(.48+radius))**2-np.maximum(0,np.abs(t-.5)-.417)**2*184)
    value*=1-.77*brow_pad*np.clip(front*2,0,1)
    value*=(.73+.27*front)*(1-.24*jaw_blend**5)
    pigment=np.maximum(.12,value[:,:,None])*complexion
    blush=relief(-23+cheek,14,26,16)+.85*relief(tip,7,0,12)
    pigment*=1+blush[:,:,None]*np.array([.086,-.097,-.094])
    # A thin, blue-violet half-tone along the rim of the orbit gives way to
    # diffuse reflected warmth on the underside of the brow and jaw.
    orbit=relief(-5.3+.021*(side-21)**2,4.5,23,14)
    pigment*=1+orbit[:,:,None]*np.array([-.103,-.124,.049])
    bounce=relief(2.8,4.2,22,18)+relief(-53,12,18,23)+.7*relief(-28,7,10,9)
    pigment+=bounce[:,:,None]*complexion*np.array([.084,.034,.027])
    # Cool the shadow under the cheekbone and vary the beard shadow with age.
    pigment*=1+hollow[:,:,None]*np.array([-.11,-.052,.052])
    if not woman:
        beard_zone=relief(-55,18,23,24)+.61*relief(-34,4,8,7)
        pigment*=1+beard_zone[:,:,None]*np.array([-.33,-.21,-.064])
    pigment+=socket[:,:,None]*np.array([.011,.002,.006])
    nostril=np.clip(cup*1.78,0,1)[:,:,None]
    pigment[:]=pigment*(1-nostril)+colour('201722' if spirit else '260f0c')*nostril
    pigment*=1+relief(-4,7,22,14)[:,:,None]*np.array([.024,-.19,.049])
    pigment*=1+relief(-11,11,0,2.9)[:,:,None]*np.array([.12,.11,.08])
    # Break up the complexion with small capillary shifts, weathering and
    # freckles on areas where pigment naturally gathers in the sun.
    flecks=np.sin(14.381*y+32.743*z)*np.cos(21.817*y-3.5*z)
    variations=np.sin(.74*y+.18*z)*np.cos(.679*z+np.sin(.426*y))
    pigment*=1+flecks[:,:,None]*.039+variations[:,:,None]*np.array([.015,.042,.049])
    pigment*=1+fossa[:,:,None]*np.array([-.07,.014,.1])
    freckles=town in ('haven','stronghold') or (town=='sylvan' and mage)
    if freckles or age>.5:
        mask=np.clip((flecks-.61)*3,0,1)*(relief(-13,11,19,23)+.32*relief(22,14,31,16))
        pigment*=1-mask[:,:,None]*np.array([.19,.31,.39])
    portrait_paint(pigment,town,2*mage+woman,profile,y,z,front)
    _lips(x,y,z,front,pigment,profile,mouth,woman,spirit,age)
    # Keep the open helmets clear and the male wolf rider's temples shaved.
    if mage or town in ('sylvan','dragon-utopia') or (town=='stronghold' and woman):
        scalp(m,h,hair,a,x,y,z,pigment)
    start=len(m.xyz)
    for k,row in enumerate(np.stack((x,y,z),axis=-1)*.001):
        for p,c in zip(row,pigment[k].clip(0,1)):
            m.point(h,p,c,FLESH)
        if k:
            m.join(start+(k-1)*count,count)
    end=len(m.xyz)-count
    # Cap to the section centre. A fan anchored at the perimeter creates
    # slivers next to the tightly spaced midline vertices under the chin.
    for ring,dy in ((start,-.00035),(end,.00062)):
        middle = np.mean(m.xyz[ring:ring+count],axis=0)+dy*Y
        shade = np.mean(m.colours[ring:ring+count],axis=0)
        hub = m.point(h,middle,shade,FLESH)
        for j in range(count):
            a,b = ring+j,ring+(j+1)%count
            m.tris.append((hub,b,a) if ring==start else (hub,a,b))

    def surface(level,lateral):
        # Sample only the frontal quadrant. Lid corners follow the temples.
        j=np.searchsorted(y[:,0],level)
        rows=range(j-2 if level<-18 else j-1,j+1)
        stop=count//4+1
        xx=[np.interp(abs(lateral),side[k,:stop],x[k,:stop]) for k in rows]
        yy=[np.interp(abs(lateral),side[k,:stop],y[k,:stop]) for k in rows]
        depth=np.interp(level,yy,xx)
        if lateral>0:
            depth+=.62*exp(-((level-5.5-.16*lateral)/6.1)**2-((lateral-profile.spacing)/17)**2)
        return .001*v(depth,level,lateral)

    for s in SIDES:
        _orbit(m,h,surface,s,profile,complexion,hair,woman,spirit,age)
        # The captain's gold hoop and shaman's shell drops belong to their
        # headdresses and already cover the earlobes.
        small_hoop=woman and town!='swamp-bestiary' and (town!='stronghold' or mage)
        _ear(m,h,s,skin,elf,small_hoop)
    # Lengthen just the lower face, keeping the helmet and neck anchors intact.
    face_points=np.asarray(m.xyz[first:])
    face_points[:,1]*=1+(profile.length-.978)*np.clip(-face_points[:,1]/.04,0,1)
    m.xyz[first:]=list(face_points)
