"""Combed hair surfaces. U follows the width of a tress, V runs root to tip."""
from math import cos, pi, sin, tau

import numpy as np

from skin import BRONZE, DARK, EDGE, FUR, GOLD, METAL, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import cord


def _curve(values, count):
    """Uniform cubic splines through the parting, hairline and drape guides."""
    data=np.asarray(values)
    ends=np.r_[data[:1],data,data[-1:]]
    q=np.linspace(0,len(data)-1,count)
    i=np.minimum(q.astype(int),len(data)-2)
    t=(q-i).reshape((-1,)+(1,)*(data.ndim-1))
    a,b,c,d=(ends[i+j] for j in range(4))
    return b+.5*t*(c-a+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)))


def _normalise(d):
    return d/np.maximum(np.linalg.norm(d,axis=-1,keepdims=True),1e-12)


def _grid(m,h,points,pigment,closed=True):
    """Store strand coordinates on the original vertices before any reduction."""
    rows,n,_=points.shape
    index=len(m.xyz)
    if not hasattr(m,'hair_uv'):
        m.hair_uv={}
    # Fold the mapping on the hidden half of the section. The two vertices
    # either side of the wrap must sample neighbouring hairs in the atlas.
    u=(1-np.abs(1-2*np.arange(n)/n)) if closed else np.linspace(0,1,n)
    for j in range(rows):
        begin=len(m.xyz)
        for i in range(n):
            key=m.point(h,points[j,i],pigment[j,i],FUR)
            m.hair_uv[key]=(float(u[i]),j/(rows-1))
        if j and closed:
            m.join(begin-n,n)
        elif j:
            for a in range(begin-n,begin-1):
                m.tris.extend(((a,a+1,a+n),(a+1,a+1+n,a+n)))
    if closed:
        for i in range(1,n-1):
            m.tris.extend(((index,index+i+1,index+i),(begin,begin+i,begin+i+1)))


def _frame(path, across):
    d=_normalise(np.gradient(path,axis=0))
    if across is None or abs(np.dot(d[0],across))>.95:
        across=Z if abs(d[0,2])<.9 else X
    a=[]
    for t in d:
        across=across-t*np.dot(t,across)
        if np.dot(across,across)<1e-10:
            across=np.cross(t,Z if abs(t[2])<.9 else X)
        across=unit(across)
        a.append(across)
    return np.array(a),np.cross(d,a)


def _filament(m,h,path,r,tone,light,index):
    """Slightly arched filaments lift away from the mass at the ends."""
    a,b=_frame(path,None)
    t=np.linspace(0,1,len(path))[:,None]
    theta=tau*np.arange(4)/4
    spread=np.maximum(.00019,r*(.39+.72*np.sin(t*3.13)))
    points=path[:,None]+a[:,None]*(spread*np.cos(theta))[...,None]+b[:,None]*(spread*np.sin(theta))[...,None]
    colour_mix=.26+.14*cos(index*2.7)+.11*np.sin(index+6*t+theta)
    pigment=tone+(light-tone)*colour_mix[...,None]
    _grid(m,h,points,pigment)


def lock(m,h,tone,glint,line,widths,index,steps=3,*,across=None,flat=.58,loose=2):
    """Twisted, lenticular locks with tapered, separated tips."""
    body,light=colour(tone),colour(glint)
    count=(len(line)-1)*steps+1
    path=_curve(line,count)
    width=np.maximum(.00042,_curve(widths,count))[:,None]
    t=np.linspace(0,1,count)[:,None]
    a,b=_frame(path,across)
    n=18 if max(widths)>.009 else 12 if max(widths)>.006 else 8
    theta=tau*np.arange(n)/n
    phase=index*2.39
    # Turn the section itself. Merely rotating its samples across a fixed
    # ellipse produces a series of flat, faceted panels on tight bends.
    twist=.37*np.sin(4*t+phase)+.43*t*np.cos(phase)
    a,b=a*np.cos(twist)+b*np.sin(twist),b*np.cos(twist)-a*np.sin(twist)
    rib=np.cos((6 if n>14 else 3)*theta+.6*t+index)
    x=width*np.cos(theta)
    z=width*flat*np.sin(theta)*(1+.041*rib*np.sin(t*tau*.5))
    points=path[:,None]+a[:,None]*x[...,None]+b[:,None]*z[...,None]
    base=.59+.107*cos(phase)+.104*rib+.086*np.sin(7*t+phase)+.16*t
    glimmer=(.085+.2*np.cos(5*t+index)**4)*(.75+.34*rib)
    # Fine, bright threads laid over the broad light travelling down a curl.
    glimmer+=.16*np.maximum(0,np.cos(5*theta+phase+.62*np.sin(5*t)))**8
    pigment=body*base[...,None]+light*glimmer[...,None]
    _grid(m,h,points,pigment.clip(0,1))
    if max(widths)<.003:
        return
    for j in range(loose):
        f=phase+tau*j/loose
        lift=.98+.14*np.sin(8*t+f)+.29*t**3
        d=a*np.cos(f+.81*t)+b*np.sin(f+.81*t)*flat
        hair=path+width*lift*d
        hair+=d*np.sin(10*t+f)*t**3*min(.008,max(widths)*.46)
        hair[-1]+=(path[-1]-path[-2])*(.33+.36*sin(f))
        _filament(m,h,hair[::2] if count>26 else hair,.00048+.00011*cos(f),body,light,index+j)


def scalp(m,h,tone,angle,x,y,z,pigment):
    """Seat the first row of roots in the skin and comb it back over the dome.

    Sample the actual forehead, including the swept-back temples of narrow
    heads. The shorter hairs blend from the local skin tone into the roots.
    """
    a=np.arctan2(-np.sin(angle),np.cos(angle))
    ids=np.argsort(a)
    ids=ids[np.abs(a[ids])<1.53]
    theta=a[ids]
    bend=np.abs(theta)
    line=35.1+2.2*np.sin(4.6*bend-.24)+1.1*np.sin(3.*theta)
    line-=24.8/(1.+np.exp(-10*(bend-1.024)))
    line+=.36*np.sin(33*theta)+.22*np.sin(49*theta)
    t=np.linspace(0,1,23)[:,None]
    level=line-1.45+t*(20.4-5*bend)
    # Interpolate each column separately. The cheek and chin loops at
    # negative heights need not be monotonic, the forehead is.
    def follow(field,levels):
        return np.stack([np.interp(levels[:,j],y[:,i],field[:,i])
                         for j,i in enumerate(ids)],axis=1)
    points=np.stack((follow(x,level),level,follow(z,level)),axis=-1)
    skin=np.stack([follow(c,line[None,:]) for c in pigment.transpose(2,0,1)],axis=-1)
    normal=_normalise((points+[9,0,0])*[1,.74,1.3])
    grain=np.cos(74*theta-4*t+.64*np.sin(21*theta+3*t))
    offset=-.86+4.9*np.sin(t*2.35)+.24*grain-.8*t**3
    points=(points+offset[...,None]*normal)*.001
    base=colour(tone)
    density=(.83+.195*grain+.109*np.cos(37*theta-3*t))[...,None]
    blend=np.clip((t-.065)*2.76+.074*grain,0,1)[...,None]
    tint=skin*(.93-.29*blend)*(1.-blend)+base*density*blend
    _grid(m,h,points[:,::-1],tint[:,::-1].clip(0,1),False)
    for j in range(3,len(theta)-3,2):
        k=j+int(np.sign(theta[j]))*3
        path=points[:,j]+(points[:,k]-points[:,j])*t**.94
        path+=normal[:,j]*(.00036+.00016*sin(j))*np.sin(t*3.14)
        _filament(m,h,path[3::2],.00022,base,base*1.52,j)


def _part(m,h,tone,glint,side,swept,salt):
    """Comb hair away from the forehead, turning over and behind the ear.

    Each row is a transverse section in millimetres. Keep the first two
    sections near the scalp, well before the hair puffs up at the crown.
    """
    guides=np.array([
        [[50,34,-5],[49,36,9],[45,37,21],[38,34,32],[32,26,38],
         [26,16,42],[17,10,46],[3,9,47],[-15,8,47],[-31,-8,44],[-40,-29,36]],
        [[53,43,-5],[52,44,10],[47,44,23],[40,39,34],[34,30,42],
         [26,20,47],[16,13,51],[1,11,53],[-19,10,52],[-36,-9,48],[-43,-31,39]],
        [[40,62,-5],[39,62,11],[32,59,25],[27,52,36],[20,42,45],
         [12,30,51],[2,22,55],[-14,16,56],[-31,8,53],[-45,-11,48],[-51,-34,36]],
        [[-2,79,-5],[-4,79,12],[-9,73,28],[-14,64,39],[-20,51,49],
         [-25,40,55],[-31,29,59],[-38,18,57],[-46,1,53],[-56,-17,46],[-58,-38,30]],
        [[-43,66,-4],[-44,65,11],[-48,58,25],[-52,51,35],[-58,40,41],
         [-62,30,43],[-66,18,43],[-67,6,42],[-68,-9,38],[-68,-24,31],[-63,-46,22]],
        [[-68,41,-5],[-69,40,6],[-71,35,13],[-73,28,21],[-75,20,26],
         [-76,11,29],[-77,2,30],[-78,-12,28],[-76,-22,27],[-71,-37,22],[-54,-53,18]]
    ],float)
    # Offset a narrow part, fanning from it across the brow.
    span=np.linspace(1.,0.,11)**2
    guides[:,:,2]=side*(guides[:,:,2]+2*span)-(5-salt*4)*span
    guides[1:4,:5,1]+=(1.8 if swept else .3)*np.array([.25,1.4,1])[:,None]
    guides[1:4,1:7,2]+=side*np.array([1.3,4,1.2])[:,None]
    guides[:2,:4,1]+=side*salt*1.9
    guides[2:4,:,2]+=np.array([3,5])[:,None]*span
    # Comb in a continuous curve. The height of the raised tendrils varies
    # independently of their width to break up parallel bands at the temples.
    points=_curve(np.swapaxes(_curve(guides,49),0,1),101)
    outer=_normalise((points-np.array([-10,1,0]))*np.array([.92,.88,1.27]))
    u=np.linspace(0,1,len(points))[:,None]
    t=np.linspace(0,1,points.shape[1])[None,:]
    f=16.7*u+.34*np.sin(7*u+4*t)+.18*np.cos(8*t+3*u)+side
    ridges=np.cos(tau*f)
    lift=(1.16*np.sin(36*u+6*t+side)+.55*ridges+.23*np.cos(2*tau*f))*np.sin(t*3.14)
    lift-=np.exp(-t*15)*(4.3+.38*ridges+.8*np.sin(33*u))+5*t**15
    # Recess the edge into the scalp. Individually swept hairs below run
    # past the transition, softening their outlines against the forehead.
    points[:,:,1]+=np.exp(-11*t)*(1.7*np.sin(19*u+side)+.45*ridges)
    points=(points+lift[...,None]*outer)*.001
    pigment=colour(tone)*(.74+.095*ridges+.06*np.sin(10*t))[...,None]
    pigment+=colour(glint)*(.126+.071*ridges+.051*np.sin(t*7+u*5))[...,None]
    order=slice(None,None,-side)
    _grid(m,h,points[order].transpose(1,0,2),pigment[order].transpose(1,0,2).clip(0,1),False)
    for k in range(57):
        q=(k+.39+.27*sin(5*k))*len(points)/57
        frac=np.clip(q+1.72*np.sin(6*t[0]+k)+2.4*np.sin(t[0]*3.14),.01,len(points)-1.01)
        idx=frac.astype(int)
        j=np.arange(points.shape[1])
        hair=points[idx,j]+(points[idx+1,j]-points[idx,j])*(frac-idx)[:,None]
        offset=.95+.72*np.sin(8*t[0]+k)+.81*np.cos(3*t[0]+k)
        if k%7==3:
            offset+=3.8*np.exp(-((t[0]-.48)/.25)**2)
        hair+=outer[idx,j]*(offset*.001*np.sin(t[0]*3.14))[:,None]
        hair[:13]-=outer[idx[:13],j[:13]]*(.0028*np.linspace(1.,0.,13)**2)[:,None]
        if k%7==0:
            lock(m,h,tone,glint,hair[::4],[.0005,.0009,.0014,.002,.0028,.0032,.0038,
                 .004,.004,.003,.002,.001,.0005],k+side,3,across=Z,flat=.38,loose=1)
        else:
            _filament(m,h,hair[::2],.00037,colour(tone),colour(glint),k)


def _fringe(m,h,tone,glint,side,salt,woman):
    """Split at the brow, then flow diagonally across the temple.

    The two arcs start at the same off-centre part. Stagger the short hairs
    along the brow so a continuous edge is never visible against the skin.
    """
    s=side
    part=-.011+.006*salt
    body,light=colour(tone),colour(glint)
    for i in range(21):
        k=i/20
        lift=.004*cos(i*2.7)+.004*salt
        crest=(.009+.009*(s>0))*(.46+.54*k)
        path=[v(.049,.036+.009*k,part+.011*k*s),
              v(.054,.041+.011*k+lift,part+.012*s),
              v(.044,.045+crest+.007*k,(.026+.004*s)*s),
              v(.031,.035+crest+.011*k,(.045-.004*k)*s),
              v(.01,.025+.018*k+lift,(.055+.001*k)*s),
              v(-.019,.015+.018*k+lift,.059*s),
              v(-.048,.012+.016*k+lift,.056*s),
              v(-.067-.003*cos(i),-.022+.031*k,.042*s)]
        if i%4==0:
            widths=[.001,.002,.004,.005,.006,.005,.003,.00054]
            lock(m,h,tone,glint,path,widths,i,4,across=Y,flat=.62,loose=1)
        else:
            _filament(m,h,_curve(path,25),.00062,body,light,i)
    if not woman:
        return
    # A longer separated curl in front of the ear breaks the silhouette,
    # with a thin companion catching the light below the cheekbone.
    for j in range(4):
        q=j/3
        line=[v(.039,.039,.037*s),v(.034,.033,.048*s),
              v(.02+.003*q,.018,.055*s),v(.017+.003*q,.004,.057*s),
              v(.023+.004*q,-.014,.055*s),v(.024+.003*q,-.029,.054*s),
              v(.014,-.044,.056*s),v(-.003-.009*q,-.053-.009*q,.059*s)]
        lock(m,h,tone,glint,line,[.001,.0035,.0044,.0036,.003,.0022,.0014,.0005],
             j,4,across=X,flat=.55,loose=1)


def _wisps(m,h,tone,glint,side,salt,woman):
    """Loose locks brushing the temple and curling away from the ear."""
    for k in range(12):
        q=k/11
        bend=.007*sin(salt+side+.44*k)
        curl=.01*cos(k*.55+side)
        end=(.052 if woman else .027)+.012*sin(k+side)
        path=[v(.039,.042,.024*side),v(.043,.04,(.032+.004*q)*side),
              v(.036+.003*q,.032,(.042+.003*q)*side),
              v(.022+.011*q,.026,(.051+.002*q)*side),
              v(.009+.018*q,.016,(.054+.002*q)*side),
              v(.001+.015*q+bend,.002,(.055+.004*q)*side),
              v(.002+.018*q+bend,-end*.42,(.055+.003*q)*side),
              v(.012+.015*q,-end*.74,(.053+.005*q)*side),
              v(.012+.014*q+curl,-end,(.051+.004*q)*side)]
        if k<5:
            path[5:]=[v(-.002,.015,.055*side),v(-.021,.014,(.056+.005*q)*side),
                      v(-.039,.007,.054*side),v(-.054,-.02-.01*q,.05*side)]
        if k in (1,5,9):
            lock(m,h,tone,glint,path,[.0007,.0013,.0021,.0026,.0028,.0022,.0014,.001,.00048],
                 k,4,across=X,flat=.53)
        else:
            _filament(m,h,_curve(path,26),.00042,colour(tone),colour(glint),k)


def locks(m,h,tone,glint,length,wind,town,mage,woman):
    """Choose comb, parting and movement from the rider's hairstyle."""
    salt=sin(sum(map(ord,town)))
    topknot=town=='stronghold' and not mage
    compact=town in ('haven','dungeon','inferno','academy','necropolis') and not mage and length<.07
    long=length>.075
    # Under the open helms only the nape is visible. Keep the hair cap
    # inset so the rim remains clean at each articulated cheek plate.
    if not (topknot and not woman):
        start=len(m.xyz)
        m.loft(h,tone,[(v(-.044,-.047),.013,.018),(v(-.04,-.006),.034,.046),
                       (v(-.025,.028),.047,.05),(v(-.015,.043),.058,.047),
                       (v(-.016,.061),.047,.04),(v(-.012,.071),.031,.022),
                       (v(-.008,.074),.009,.008)],30,FUR,smooth=3)
        if not hasattr(m,'hair_uv'):
            m.hair_uv={}
        for i in range(len(m.xyz)-start):
            m.hair_uv[start+i]=(1-abs(1-2*(i%30)/30),1-i//30/18)
    if topknot and not woman:
        for i in range(-14,15):
            q=i/14
            start=.041-.011*q*q+.006*sin(2.7*i)
            path=[v(.045,start,.018*q),v(.051,start+.008,.021*q),
                  v(.04,.067-.019*q*q,.024*q+.001*sin(i)),
                  v(.013,.083-.021*q*q,.026*q+.004),
                  v(-.021,.086-.014*q*q,.026*q+.002),
                  v(-.045,.075-.01*q*q,.023*q),
                  v(-.062,.056,.017*q),v(-.075,.033,.014*q)]
            for j in range(2,len(path)):
                path[j]+=v(.002*cos(i+j),.004*sin(2*i+j*.7),.002*sin(i+j))
            if i%3==0:
                # Combed tufts flick up behind the crown.
                path[-3:]=[v(-.042,.084+.006*cos(i),.026*q),
                           v(-.063,.078+.008*sin(i),.024*q),
                           v(-.081,.058+.007*cos(i),.022*q)]
            lock(m,h,tone,glint,path,[.0007,.002,.005,.006,.007,.006,.003,.0005],
                 i,4,across=Z,flat=.73)
        return
    if compact:
        return
    for s in SIDES:
        _part(m,h,tone,glint,s,town in ('conflux','inferno','dragon-utopia'),salt)
        if (town=='sylvan' and not mage) or (town=='haven' and mage):
            # A few short wisps in the shadow of the hood break the straight
            # line where the combed-back parting meets the forehead.
            for j in range(5):
                w=.0016*j
                path=[v(.045,.044,.022*s),v(.047,.036+w,.029*s),
                      v(.034,.031-w,.041*s),v(.026-w,.015,.05*s),
                      v(.021-w,-.005-w,.053*s),v(.011,-.02-2*w,.052*s)]
                lock(m,h,tone,glint,path,[.001,.002,.003,.002,.001,.0004],
                     j,4,across=Y,flat=.54,loose=1)
        else:
            _wisps(m,h,tone,glint,s,salt,woman)
            if topknot or town not in ('stronghold','swamp-bestiary'):
                _fringe(m,h,tone,glint,s,salt,woman)
    if topknot:
        # A sheaf of hair gathered upward in leather wraps. Guide the
        # separate plaits through the centre of the binding below.
        for i in range(-11,12):
            t=i/11
            lock(m,h,tone,glint,[v(.036,.038,.03*t),v(.026,.066-.017*t*t,.042*t),
                 v(-.012,.084-.018*t*t,.04*t),v(-.042,.086-.006*t*t,.023*t),
                 v(-.061,.09,.019*t),v(-.073,.1,.026*t)],
                 [.001,.005,.007,.008,.006,.003],i,across=Z)
        axis=unit(-X+.48*Y)
        for j in range(3):
            p=v(-.055,.087)+axis*.0068*(j-1)
            m.loft(h,'763a24',[(p+d*axis,r,r*.97,c) for d,r,c in (
                (-.004,.025,'613421'),(-.003,.027,'a86136'),(0,.028,'c88045'),
                (.002,.027,'a45b2f'),(.004,.024,'523126'))],24,METAL,axis,Z)
    if town=='swamp-bestiary' or town=='stronghold' and mage and woman:
        # Shadows beneath the headdress break into short, loose curls over
        # the jaw and longer locks fanning back over the shoulders.
        for s in SIDES:
            for i in range(9):
                q=i/8
                path=[v(.009,.034,.044*s),v(.01-.037*q,.015,.057*s),
                      v(.008-.056*q,-.003,.061*s),
                      v(-.008-.053*q,-.026,.061*s),
                      v(-.004-.064*q,-.054,.068*s),
                      v(-.029-.065*q,-.081,(.073+.004*sin(i))*s),
                      v(-.033-.086*q,-.103-.014*q,.082*s),
                      v(-.051-.107*q,-.129-.021*sin(i),.088*s)]
                lock(m,h,tone,glint,path,[.001,.004,.005,.006,.007,.005,.003,.00052],
                     i,4,across=X,flat=.75,loose=1)
    if long:
        _waves(m,h,tone,glint,town,woman,length,wind)


def _waves(m,h,tone,glint,town,woman,length,wind):
    # A cascade for the snow maiden, billowing ringlets for the djinn,
    # and a lower, denser silhouette for the battlemage.
    tight=town in ('inferno','dragon-utopia') or town=='academy' and glint!='ffffff'
    djinn=town=='academy' and woman and glint!='ffffff'
    if town=='dungeon' and not woman:
        length,wind=.259,.91
    elf=town=='sylvan' and woman
    if elf:
        length,wind=.318,.76
    if town=='academy' and woman and glint=='ffffff':
        length,wind=.366,.56
    if tight and woman:
        length=.296
    if djinn:
        length,wind=.302,.79
    flame = town=='inferno' and woman
    if flame:
        length,wind=.346,.62
    # Curl in a plane perpendicular to the fall of the hair. The original
    # curves doubled back on their own length, especially on shorter styles.
    for i in range(48 if flame or djinn else 36):
        layer=i//12
        q=(i%12-5.5)/5.5+.036*sin(2.4*i)
        wave=2.3*q+1.19*layer+.39*sin(2.4*i)
        size=1-.12*q*q+.104*cos(3*i)-.035*layer
        path=[v(-.024,.047,.036*q),v(-.048,.043,.049*q),
              v(-.058-.011*layer,.026,.057*q)]
        widths=[.003,.009,.012]
        for a in np.linspace(0,1,24):
            # Bound the tangent change relative to the fall of the lock.
            # A large sinusoid along the axis can fold the tip back on itself.
            rate=(14.5 if tight else 11.6)+.82*cos(i*.79)
            turn=rate*a+wave
            curl=min(.034,1.22*length/rate)*(.16+.84*sin(1.95*a))
            flight=wind*(.54+.19*layer+.09*cos(3.57*i))
            twist=curl*sin(turn)
            # Start the outer layer well clear of the collar. Keep waves
            # concentrated on the sides with a quieter central mass.
            billow=length*(.078*layer-.058*q*q)*sin(a*3.14)
            x=-.067-.014*layer-a*length*flight*(.66+.34*a)-billow+twist
            drop=.002-a*length*size-flight*.47*twist
            z=q*(.061+.042*a)+curl*cos(turn)*1.31+.006*sin(12*a+i)
            if djinn or elf:
                # Keep the layers overlapped in profile by sweeping their
                # roots and ends in a shared arc. Wave the outside locks
                # more than the centre to retain a dark, continuous core.
                swell=sin(1.57*a)
                swing=.023*sin(13*a+1.6*q+.67*layer)*swell
                x=-.067-.009*layer-a*length*wind*(.74+.11*layer)+swing
                x-=.028*layer*sin(pi*a)
                drop=.002-a*length*size-.45*swing
                drop+=(.014 if djinn else .005)*layer*swell
                z=q*(.061+.055*a)+.019*cos(turn)*swell
            if flame:
                # The outer curls cascade down the front edge of the folded wing.
                # Underneath, the centre locks fall between the two shoulder blades.
                fan=sin(min(1.,a*1.52)*1.57)
                x=-.067-.01*layer-.112*fan+.026*sin(13*a+wave)*fan
                x+=.055*a*a
                z=q*(.06+.151*fan)+curl*cos(turn)*1.31
                # Lift the outer tier in a crest below the horn roots.
                swell=sin(pi*a)**2*(.55+.45*cos(wave))
                x-=.027*swell
                drop+=.007*sin(13*a+wave)*fan+.028*sin(1.7*pi*a)*(1-a)
            path.append(v(x,drop,z))
            widths.append((.016 if flame else .021 if djinn or elf else .0155)*
                          (1-.969*a**(3.2 if djinn or elf else 2.2))*(.98+.21*cos(i)))
        # Round the bunch at the crown but flatten and stagger the tips.
        lock(m,h,tone,glint,path,widths,i,2,across=Z,flat=.73,loose=2)


def braid(m,h,tone,glint,base,end,r,front=False,mantle=False):
    """Interlace three locks perpendicular to a curved line over the shoulder."""
    count=129 if r>.016 else 97
    phase=np.linspace(0,1,count)[:,None]
    gathered=base[1]>.06 and not front
    beard_plait=base[0]>0 and not front
    seed=base[2]*117+end[2]*42
    if gathered:
        # Five separate plaits arc out of the binding and fall under their
        # own weight. The shaman's braids emerge lower, below the skull cap.
        side=base[2]/.032
        high=m.name=='stronghold-might-female'
        start=v(-.055,.087,.013*side) if high else v(-.058,.026,.038*side)
        end=end+v(-.026-.012*cos(seed),.023*sin(2.4*side),.019*side)
        guide=[start,
               v(-.084,.107 if high else .035,.028*side),
               v(-.113-.006*cos(seed),.106-.025*side**2 if high else .015,.045*side),
               v(-.137,.063-.021*side**2 if high else -.012,.064*side),
               v(-.146+.011*sin(seed),.001 if high else -.051,.071*side),
               .64*end+v(-.061,.04,.021*side),.83*end+v(-.035,.022,.003*sin(seed)),end]
        centre=_curve(guide,count)
    elif beard_plait:
        s=np.sign(end[2])
        centre=_curve([base,v(.062,-.074,.052*s),v(.071,-.091,.055*s),
                       .78*end+v(.021,-.007,.019*s),end],count)
    elif front and r<.016:
        # Come out beneath the ranger's hood, then rest on the shoulder.
        s=np.sign(base[2])
        centre=_curve([base,v(.014,.007,.052*s),v(.018,-.033,.056*s),
                       v(.038,-.071,.063*s),v(.079,-.105,.075*s),
                       v(.099,-.144,.088*s),v(.108,-.185,.089*s),end],count)
    elif mantle:
        centre=_curve([base,v(-.029,-.035,.065),v(.009,-.069,.082),v(.056,-.092,.1),
                       v(.091,-.125,.102),v(.103,-.177,.095),end],count)
    elif front:
        centre=_curve([base,v(-.011,-.043,.075),v(.018,-.073,.089),
                       v(.057,-.115,.098),v(.072,-.167,.092),end],count)
    else:
        sweep=.012*Y-.043*X
        centre=base+phase*(end-base)+sweep*np.sin(tau*.5*phase)
    # Equal travel per sample keeps the weave open around the shoulder
    # and prevents a sharp concertina at the root and tassel.
    arc=np.r_[0,np.cumsum(np.linalg.norm(np.diff(centre,axis=0),axis=1))]
    centre=np.column_stack([np.interp(phase[:,0]*arc[-1],arc,row) for row in centre.T])
    a,b=_frame(centre,unit(np.cross(centre[1]-centre[0],Z)))
    angle=.48*np.sin(5.1*phase+seed)+.75*phase
    a,b=a*np.cos(angle)+b*np.sin(angle),b*np.cos(angle)-a*np.sin(angle)
    taper=r*(.94-.29*phase-.11*phase**8)*(.99+.06*np.sin(phase*9+seed))
    if front and r<.016:
        taper*=1+.28*phase
    if mantle:
        taper*=.84+.18*np.sin(phase*3.14)
    if gathered:
        taper*=1-.59*np.exp(-(phase/.105)**2)
    # The fibres slide past one another in a common cross-section. Keeping
    # that plane steady prevents the bends from swelling into separate beads.
    theta=tau*np.arange(20)/20
    body,light=colour(tone),colour(glint)
    cycles=np.clip(arc[-1]/(r*(7.5 if gathered else 6.9)),1.35,3.8)
    for i in range(3):
        turn=phase*tau*cycles*(.87+.13*phase)+tau*i/3+.21*sin(seed)
        path=centre+taper*(a*np.sin(turn)*.488+b*np.sin(turn*2)*.25)
        ring=theta+.63*np.sin(turn)+i
        ridge=.025*np.cos(7*theta+.2*turn+i)
        u=taper*(.7+ridge)*np.cos(ring)
        w=taper*(.54+ridge)*np.sin(ring)
        points=path[:,None]+a[:,None]*u[...,None]+b[:,None]*w[...,None]
        pigment=.69+.12*np.cos(3*theta+turn)+.087*np.cos(8*theta)
        shine=.14+.095*np.cos(5*theta+i)+.07*np.sin(turn+theta)
        shine+=.11*np.maximum(0,np.cos(3*theta-turn))**6
        _grid(m,h,points,(body*pigment[...,None]+light*shine[...,None]).clip(0,1))
        for j in (1,5,9,13,16):
            drift=.092*np.sin(2*turn+.8*j)+.28*np.maximum(0,np.cos(turn*.6+j))**4
            strand=points[:,j]+(points[:,j]-path)*drift
            _filament(m,h,strand[::2],.0004,body,light,i+j)
    d=unit(centre[-1]-centre[-2])
    m.loft(h,BRONZE,[(end+d*t,r*w*.74,r*w*.69,c) for t,w,c in (
           (-.014,1.08,GOLD),(-.012,1.1,EDGE),(-.009,.95,BRONZE),
           (-.004,.92,GOLD),(.001,1,EDGE),(.003,.97,GOLD))],14,METAL,d,a[-1])
    for j in range(-4,5):
        wind=.012*sin(seed+.43*j)
        if front:
            wind*=.56
        lock(m,h,tone,glint,[end,end+.013*d+r*.132*a[-1]*j,
             end+.019*d-.003*Y+r*.167*a[-1]*j+.52*wind*b[-1],
             end+(.022+.008*cos(2.4*j))*d-.009*Y+r*.19*a[-1]*j+wind*b[-1]],
             [r*.34,r*.31,r*.21,.00048],j,4,loose=1)


def beard(m,h,tone,glint,length,town):
    """Continuous cheek-to-chin fan, with longer tresses following its grain."""
    body,light=colour(tone),colour(glint)
    orc=town=='stronghold'
    if orc:
        length=.101 if length>.1 else .068
    elif town=='dragon-utopia':
        length=.036
    elif town=='sylvan':
        length=.118
    # Round out the hair under the jaw. The outer tresses take up the sides
    # of this volume and leave uneven tapered ends below it.
    theta=tau*np.arange(36)/36
    t=np.linspace(0,1,29)[:,None]
    profile=_curve([[.026,-.036,.016,.026],[.033,-.054,.027,.046],
                    [.039,-.068,.031,.048],[.047,-.075-.27*length,.024,.041],
                    [.057,-.062-.65*length,.016,.031],
                    [.062,-.06-.94*length,.003,.006]],len(t))
    centre_x,level,rx,rz=profile.T[:,:,None]
    ripple=1+.064*np.sin(10*theta+6*t)
    layer=np.stack([centre_x+rx*ripple*np.cos(theta),level+0*ripple,
                    rz*ripple*np.sin(theta)],-1)
    _grid(m,h,layer,body*(.52+.08*np.sin(theta*7+t*3))[...,None])
    # The upper row seats in the cheek and under the lower lip. Outer columns
    # start above the jaw and turn in under the chin before falling freely.
    rows,n=39,87
    spread=np.linspace(-1,1,n)
    side=spread**2
    cheek=np.abs(spread)**5
    reach=length*(1-.34*side-.16*cheek+.076*np.cos(16*spread)+.062*np.sin(23*spread))
    forward=.017 if length>.1 else .006
    xx=np.array([.046-.037*side,.058-.043*side,.066-.044*side,
                 .073-.033*side+forward*.39,.072-.025*side+forward*.78,
                 .066-.017*side+forward,.055-.011*side+forward])
    yy=np.array([-.044+.031*side+.013*cheek,-.05+.025*side+.014*cheek,
                 -.059+.021*side,-.068-.23*reach,-.065-.58*reach,
                 -.066-.84*reach,-.065-reach])
    zz=np.array([.037+.003*cheek,.045+.005*cheek,.052+.003*cheek,
                 .051-.003*side,.048-.005*side,.036-.006*side,.027-.008*side])*spread
    sheet=_curve(np.stack((xx,yy,zz),axis=-1),rows)
    t=np.linspace(0,1,rows)[:,None]
    phase=spread*56+1.9*np.sin(t*7+spread*4)+.47*np.sin(17*spread)
    relief=.0012*np.sin(phase)+.0006*np.sin(phase*1.93)+.00045*np.cos(phase*2.7)
    sheet[:,:,0]+=relief+.0021*np.sin(8*t+spread*5)
    sheet[:,:,2]+=.006*np.sin(t*8+4*spread)*t
    sheet[:,:,0]+=.004*np.cos(9*t+5*spread)*t
    sheet[:,:,0]+=.0042*np.sin(t*13+spread*14)*np.sin(pi*t)
    sheet[:,:,1]+=t**5*(.003*np.cos(phase)+.002*np.sin(2.6*phase))
    tint=.59+.13*np.sin(phase)+.087*np.cos(phase*1.93)-.18*np.exp(-6*t)
    shine=.11+.069*np.sin(1.48*phase)+.04*np.sin(6*t+spread)
    dye=body*tint[...,None]+light*shine[...,None]
    _grid(m,h,sheet,dye.clip(0,1),False)
    for i in range(1,n-1):
        guide=sheet[:,i].copy()
        normal=unit(X+1.7*spread[i]**3*Z)
        sweep=.0028+.0031*np.sin(t*9+.34*i)+.0074*np.cos(3*i)*t
        guide+=normal*sweep
        guide[:,1]-=t[:,0]**3*(.008+.01*cos(i*1.3))
        guide[:,2]+=t[:,0]**2*(.011*np.sin(9*t[:,0]+.68*i))
        if i%3==0:
            lock(m,h,tone,glint,guide[::6].tolist()+[guide[-1]],
                 [.001,.0035,.0043,.0045,.0044,.0039,.002,.00055],
                 i,4,across=Z,flat=.78,loose=1)
        else:
            _filament(m,h,guide[::2],.00054,body,light,i)
    # The whiskers reach across to the moustache. Gradually shorten the
    # outer ends towards the ear to keep the jaw line legible.
    for s in SIDES:
        for i in range(18):
            q=i/17
            start=.007-.036*q+.003*cos(i)
            reach=length*(.29+.28*q+.083*cos(i*2.7))
            outline=[v(.004+.036*q,start,(.042-.012*q*q)*s),
                     v(.011+.035*q,start-.012,(.05-.012*q*q)*s),
                     v(.012+.042*q,-.036-.012*q,(.055-.014*q*q)*s),
                     v(.02+.042*q,-.054-.009*q,(.057-.018*q*q)*s),
                     v(.03+.037*q,-.069,(.053-.017*q*q)*s),
                     v(.049+.023*q,-.07-.49*reach,(.046-.006*q)*s),
                     v(.053+.026*q,-.069-reach,(.038-.007*q+.003*cos(i))*s)]
            lock(m,h,tone,glint,outline,[.00048,.0016,.0048,.0066,.006,.004,.0005],
                 i,3,across=X,loose=1)
            # Softer roots and short stray whiskers above the denser fan.
            strand=_curve(outline[:5],16)
            strand[:,2]+=s*.0029*np.sin(np.linspace(0,3.14,len(strand)))
            strand[:,1]+=.004+.003*sin(5*i)
            _filament(m,h,strand,.00048,body,light,i)
        # Bridge the gap under the nose, then sweep out over the sides of
        # the upper lip to end near the chin.
        for j in range(12):
            q=j/11
            path=[v(.054,-.028-.004*q,.0004*s),v(.061,-.031-.005*q,.004*s),
                  v(.063+.002*q,-.033-.005*q,.012*s),
                  v(.061+.002*q,-.037-.004*q,.02*s),
                  v(.058+.002*q,-.042-.005*q,.027*s),v(.06,-.052,(.031+.004*q)*s),
                  v(.067+.003*sin(j),-.062-.017*q+.004*cos(j),(.036+.008*q)*s)]
            if orc:
                path=[p+.001*X-.001*Y for p in path]
            lock(m,h,tone,glint,path,[.0007,.0025,.0031,.0039,.004,.002,.0005],
                 j,4,across=Y,loose=1)
        if orc:
            braid(m,h,tone,glint,v(.046,-.06,.047*s),
                  v(.084,-.103-length*.37,.041*s),.01)


def plume(m,h,hair,glint,high):
    """A comb of overlapping swept horsehair fans out above the crest."""
    trim=GOLD if high else 'c7c9d0'
    cord(m,h,DARK,[v(-.073,.047),v(-.041,.084),v(-.005,.092),v(.034,.079)],
         [.009,.014,.014,.01],METAL,12,4,trim)
    for s in SIDES:
        cord(m,h,trim,[v(-.075,.053,s*.009),v(-.042,.089,s*.011),
             v(-.005,.096,s*.012),v(.034,.085,s*.008)],.0024,METAL,8,4)
    # Each tuft leaves a different point along the comb, curves back into
    # the wind and thins to a separate tip. Outer tufts stand up, inner
    # tufts drop, with the brightest hairs brushing the upper silhouette.
    violet=hair=='772979'
    body,light=colour(hair),colour(glint)
    for j in range(86):
        k=j/85
        z=sin(j*2.39)
        fan=sin(k*tau*.5)
        top=v(.033-.106*k,.078+.008*fan-.032*k*k,.013*z)
        drift=.012*cos(j*2.9)
        if high:
            a=(.302+.344*k)*tau+.032*sin(1.7*j)
            foot=v(-.016,.053)
            def radial(angle,r,spread):
                return foot+v(cos(angle)*r*1.14,sin(angle)*r,.023*z*spread)
            line=[top,top+v(.015-.043*k,.02-.008*k,.003*z),
                  radial(a-.66,.089,.7),radial(a-.44,.111,.98),
                  radial(a-.28,.128,1.08),radial(a-.17,.139+drift*.32,1.12),
                  radial(a-.047,.149+drift*.68,1.19),
                  radial(a+.081+.033*sin(j),.151+drift,1.24)]
            # Keep the inner fan above the collar.
            for q,p in enumerate(line):
                p[1]+=.024*k*k*min(1,q*.33)
        else:
            if not violet:
                top=v(-.019-.041*k,.078-.015*k,.006*z)
            line=[top,top+v(.01-.028*k,.028,.009*z),
                  v(.012-.112*k,.147-.082*k,.032*z),
                  v(-.04-.077*k,.168-.094*k,.036*z),
                  v(-.087-.051*k,.153-.119*k,.037*z),
                  v(-.14-.015*k,.1-.128*k,.035*z),
                  v(-.187+.009*k,.03-.114*k,.032*z),
                  v(-.237+.022*k+drift,-.028-.092*k+.009*sin(j),.026*z),
                  v(-.297+.059*k+1.7*drift,-.053-.087*k+.02*sin(j),.02*z)]
            if not violet:
                line=[v(-.026+(p[0]+.026)*.76,p[1]*.88,p[2]*.74) for p in line]
        for q,p in enumerate(line):
            p+=v(.004*sin(j+q),.005*cos(j+q),.004*sin(j-q))*q/8
        widths=np.array([.007,.008,.007,.006,.005,.0035,.0017,.00045] if high else
                        [.008,.011,.012,.013,.012,.009,.0055,.003,.0005])
        lock(m,h,hair,glint,line,widths*(.94+.19*cos(j)),j,4,across=Z,flat=.66,loose=1)
        if j%2==0:
            plume=_curve(line,29)
            t=np.linspace(0,1,len(plume))
            plume[:,1]+=.018*np.sin(4*t+j)*np.sin(t*3.14)
            plume[:,2]+=.01*z*t
            _filament(m,h,plume,.00051,body,light,j)


def mane(m,h,tone,glint):
    """Two overlapping cascades of swept hair with staggered wave crests."""
    for j in range(24):
        t=(j%12-5.5)/5.5
        layer=j//12
        line=[v(-.037,.041,.046*t),v(-.065,.033,.052*t)]
        widths=[.004,.012]
        for u in np.linspace(0,1,13):
            wave=13*u+2.7*t+1.6*layer
            lift=.023*sin(wave)*(.36+.64*u)
            line.append(v(-.073-.157*u-.017*layer+lift,
                          .01-(.226+.031*cos(j)-.034*layer)*u-.66*lift,
                          (.055+.05*u)*t+.019*cos(wave)))
            widths.append(.015*(1-.96*u**2.5))
        lock(m,h,tone,glint,line,widths,j,3,across=Z,flat=.82)
