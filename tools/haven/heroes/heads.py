"""Mounted hero portraits. Model in the local eye plane, then fit to the rider's neck."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, METAL, PALE,
                  SIDES, STEEL, Skin, X, Y, Z, colour, unit, v)
import beast_portrait
from hero_portrait import face
from hair import beard, braid, lock, locks, mane, plume
from roster.sylvan_detail import band, cord, jewel, lens


def complexion(town, role, sex):
    """Linear paint comes from this same sRGB swatch on the neck and hands."""
    i = 2 * (role == 'magic') + (sex == 'female')
    return {
        'haven': ('bf8662', 'e2b698', 'c69375', 'e9c2a6'),
        'sylvan': ('ba906e', 'ebcdb3', 'b28b70', 'e4bea2'),
        'academy': ('b3a896', '4256c4', 'b68c70', 'cdd8f6'),
        'necropolis': ('d5c6a9', 'ead9d7', 'd4c199', 'e3d3cc'),
        'inferno': ('652b23', 'bc815f', 'ac4f2c', 'df9b79'),
        'dungeon': ('827b91', 'b0a1bc', '958ba7', 'b7a4be'),
        'stronghold': ('907655', 'ba8968', '9c855c', 'a29560'),
        'swamp-bestiary': ('847539', '428578', '726343', 'b58963'),
        'dragon-utopia': ('a37c60', 'cf9f7d'),
        'conflux': (None, None, '8e8481', '869de8')
    }[town][i]


BLACK, SILVER, EBONY, INK = '241e24', 'c7c9d0', '342d40', '131422'
FLESH = 10
ZERO = v(0, 0)


def strand(m, h, pigment, highlight, path, radii, material=FUR):
    cord(m,h,pigment,path,radii,material,10,4,highlight)


def coronet(m,h,tone,r=.071,y=.046,kind='spires'):
    if kind in ('spires','diadem'):
        from helms import death_guard, gothic
        if kind == 'spires':
            death_guard(m,h,r>.09)
        gothic(m,h,tone,r,y,kind=='diadem')
        return
    base = -.008*X + y*Y
    m.tube(h,tone,base-.009*Y,base+.008*Y,r,r*.984,32,METAL)
    trim = GOLD if kind in ('gold','fang') else '70c6ff' if kind=='ice' else SILVER
    band(m,h,trim,base-.008*Y,Y,r,.0023,count=32)
    count=20 if kind=='gold' else 14 if kind=='fang' else 10
    for i in range(count):
        a=tau*i/count
        d=X*cos(a)+Z*sin(a)
        p=base+d*r
        size=.087 if i==0 else .058 if i%2==0 else .037
        if kind=='ice':
            size*=.86
        if kind=='gold':
            lens(m,h,trim,p,d,.007,.006,.004,METAL)
        elif kind=='fang':
            # Seat each curved tooth in its own gold collet.
            m.loft(h,GOLD,[(p+Y*elev,w,w*.9,c) for elev,w,c in [
                (-.006,.011,BRONZE),(.005,.012,GOLD),(.008,.010,BRONZE),
                (.011,.011,EDGE),(.012,.009,GOLD)]],16,METAL)
            size=.061 if i==0 else .047 if i%2==0 else .034
            strand(m,h,'dabb8e',IVORY,[p+.007*Y,p+.33*size*Y+.002*d,
                                     p+.71*size*Y+.004*d-.002*X,
                                     p+Y*size-.009*X],[.009,.0088,.005,.00055],CLOTH)
        else:
            m.loft(h,tone,[(p-.005*Y,.009,.018),(p+.011*Y,.012,.017,trim),
                           (p+size*.51*Y,.009,.009),(p+size*Y+.012*d,.0008,.0008,trim)],
                   5 if kind=='ice' else 8,METAL,Y,d)
    jewel(m,h,base+(r+.004)*X,X,.012,trim,
          '9bcfff' if kind=='ice' else 'd59b3c' if kind=='gold' else '9c2324')


def cap(m,h,tone,trim):
    from helms import cap as parade_cap
    parade_cap(m,h,tone,trim)


def daedric(m,h,woman):
    from helms import infernal
    infernal(m,h,woman)


def shell_helm(m,h):
    # Form the crown from the shell itself. The central cap stays below its rim.
    start = len(m.xyz)
    m.loft(h,'6f727b',[(v(.064,-.096),.018,.008),(v(.02,-.067),.065,.047),
                       (ZERO,.091,.076),(v(-.005,.031),.096,.084),
                       (v(-.008,.067),.087,.078),(v(-.008,.084),.077,.07),
                       (v(-.008,.084),.073,.065),(v(-.008,.08),.067,.056)],
           80,METAL,smooth=3)
    for i in range(start,len(m.xyz)):
        p = m.xyz[i]
        if p[1] > .067:
            crest = (.5+.5*cos(tau*(i-start)/10))**2
            m.xyz[i] = p+Y*(p[1]-.067)*crest*1.14
    # Both lattice and inset follow one convex surface. The two outer arches
    # spring from the chin, cross the centreline and join the opposite rim.
    from wings import sample
    outline=np.array([(-96,85,1),(-67,94,22),(-35,100,42),(-4,103,56),
                      (22,101,58),(51,93,42),(79,76,1)])*.001
    def arch(t,u,lift=0):
        y,x,r=sample(outline,t)
        return v(x-.31*r*u*u+lift,y,r*u)
    for j,t in enumerate(np.linspace(0,1,55)):
        for i,u in enumerate(np.linspace(1,-1,35)):
            k=m.point(h,arch(t,u),'0d0b11',CLOTH)
            if j and i:
                m.tris.extend([(k-36,k-35,k),(k-36,k,k-1)])
    for s in SIDES:
        cord(m,h,'cb9246',[arch(t,s,.0009) for t in np.linspace(0,1,55)],
             .0037,METAL,12,1,EDGE)
        for radial,top in (([.13,.19,.29,.48,.73,1],.57),
                           ([.77,.68,.59,.42,.18,-.21,-1],.87)):
            line=[arch(t*top,s*sample(radial,t),.0025) for t in np.linspace(0,1,45)]
            cord(m,h,'e6ae5d',line,.00235,METAL,10,1,EDGE)


def _heron_plume(m,h,b,s,white,i,t,layer):
    """Swept primaries with asymmetric vanes, parted barbs and a pale rachis."""
    length = (1 if not layer else .68)*(.94+.068*sin(i*8+s))
    tip = b+length*v(-.137-.108*sin(2.46*t),.107-.271*t**1.53,
                     s*(.023+.042*t+.022*layer))
    control = b+length*v(-.078-.151*t,.169-.188*t,s*(.064+.026*layer))
    pigment = colour(('fff4dd' if i%2 else 'eee0c7') if white else
                     ('873f39','3e3231','29272a','583633','302b30')[i%5])
    shaft = colour('b79b70' if white else 'b18559')
    end = colour('534c48' if white else '181516')
    n=11
    for row in range(26):
        f=row/25
        point=b*(1-f)**2+control*2*f*(1-f)+tip*f*f
        axis=unit((1-f)*(control-b)+f*(tip-control))
        out=unit(s*Z+.38*X+.18*sin(5*f+i)*Y)
        across=unit(np.cross(out,axis))
        out=np.cross(axis,across)
        radius=(.019 if not layer else .016)*(.12+.88*sin(f*3.14159)**.87)*(1-.99*f**14)
        ink=min(1.,max(0.,(f-.62)*3.2)) if (not white or i%3!=1) else .08
        hue=pigment*(1-ink)+end*ink
        for col,w in enumerate((-1,-.92,-.65,-.34,-.063,0,.063,.34,.65,.92,1)):
            nick=max(0,sin(row*2.48+i+w*1.3))**8
            split=.63*abs(w)**5*nick
            width=w*radius*(1-.38*split)*(1+.18*w)
            lift=(1-w*w)*radius*.34+(.0021*(1-f) if col==5 else 0)
            q=point+width*across+lift*out+axis*radius*(.54*abs(w)+.26*split)
            dye=shaft if col==5 else hue
            tint=(.87+.28*w+.19*cos(row*2.2+w*3+i)-.19*split)*(.51+.54*min(1,f*3))
            idx=m.point(h,q,dye*tint,FUR)
            if row and col:
                m.tris.extend([(idx-n-1,idx-1,idx),(idx-n-1,idx,idx-n)])


def _shell_mask(m,h):
    """Carved hardwood and ivory face, tapering to a long keel below the chin."""
    from wings import sample
    shape=np.array([(97,-132,2),(96,-99,19),(92,-55,38),(91,-16,56),
                    (89,13,65),(81,45,68),(70,75,60),(53,92,42)])*.001
    def point(t,u,lift=0):
        x,y,w=sample(shape,t)
        ridge=.018*np.exp(-(u/.16)**2)+.004*cos(10*u)
        return v(x+lift+(ridge-.047*u*u)*min(1,w/.047),y,w*u)
    for row in range(50):
        t=row/49
        for col,u in enumerate(np.linspace(-1,1,55)):
            tint='37211e' if abs(u)>.92 or abs(u)<.04 else '884939' if t>.57 else '703b2e'
            grain=.78+.15*sin(34*u+6*t)+.079*cos(87*u-9*t)
            q=m.point(h,point(t,u),colour(tint)*grain,7)
            if row and col:
                m.tris.extend([(q-56,q-1,q),(q-56,q,q-55)])
    for s in SIDES:
        for u,c,r in ((.108,IVORY,.0022),(.204,'edb689',.00135),(.931,'ce8e60',.0023)):
            cord(m,h,c,[point(t,s*u,.002) for t in np.linspace(.075,.98,26)],r,14,7,1)
        # Recesses have an angled rim and a single dim glint under each lid.
        d=unit(X+.54*s*Z)
        p=point(.496,.482*s,.005)
        lens(m,h,'170e12',p,d,.024,.009,.005,7,sides=22)
        lens(m,h,'f5dd9b',p+.005*d,d,.0021,.0026,.001,14)
        for side in SIDES:
            line=[point(.486+.055*t+side*.053*sin(t*3.14),s*(.189+t*.622),.008)
                  for t in np.linspace(0,1,13)]
            cord(m,h,IVORY if side>0 else 'be7756',line,
                 [.0009+.0027*sin(t*3.14) for t in np.linspace(0,1,13)],14,7,1)
        scroll=[]
        for a in np.linspace(0,7.8,29):
            scroll.append(point(.304+.123*cos(a)*(1-a/8.5),
                                s*(.564+.352*sin(a)*(1-a/8.5)),.006))
        cord(m,h,'f6dcc0',scroll,np.linspace(.0031,.0013,29),14,10,1)
        for i in range(3):
            p=point(.19-i*.043,.51*s,.004)
            m.oval(h,IVORY,p,(.003,.003,.002),8,14)
        for i in range(5):
            u=i*.221*s+.09*s
            p=point(.932-.023*i,u,.004)
            strand(m,h,'c99461',IVORY,[p,p+v(-.002,.018,.006*u),
                   p+v(-.015,.043,.014*u)],[.009,.008,.00045],14)
            band(m,h,BRONZE,p+.006*Y,Y,.009,.0023)


def fan(m,h,white):
    """A woven headband supports graduated rows of long marsh-bird quills."""
    leather='634328' if white else '382223'
    if not white:
        # A dark inner coif reaches the neck behind the carved mask.
        m.loft(h,'2f1e1b',[(v(x,y),rx,rz) for x,y,rx,rz in (
            (.011,-.119,.064,.06),(.006,-.074,.069,.056),
            (.002,-.018,.081,.071),(.001,.028,.074,.068))],32,CLOTH,smooth=3)
    m.loft(h,leather,[(v(-.009,y),rx,rz) for y,rx,rz in (
            (.011,.078,.073),(.023,.084,.078),(.053,.081,.075),
            (.081,.068,.071),(.103,.045,.052),(.111,.008,.013))],38,7,smooth=3)
    for s in SIDES:
        def arch(t):
            return v(.078-.179*t,.057+.066*sin(t*2.93)-.063*t,
                     s*(.012+.084*sin(t*2.29)))
        # A continuous woven cap fills the gaps between the quill bindings.
        for j,t in enumerate(np.linspace(0,1,39)):
            foot=v(.049-.123*t,.026-.032*t,s*(.066+.018*sin(t*3)))
            for i,f in enumerate(np.linspace(0,1,11)):
                p=foot*(1-f)+f*arch(t)+Z*s*(.011*sin(3.14*f)-.003)
                k=m.point(h,p,colour(leather)*(.84+.19*sin(61*t+27*f)),7)
                if i and j:
                    for tri in ((k-12,k-11,k),(k-12,k,k-1)):
                        m.tris.append(tri if s<0 else tri[::-1])
        for layer in (0,1):
            count=9 if not layer else 7
            for i in range(count):
                t=(i+layer*.4)/count
                b=arch(t)+s*.011*layer*Z
                _heron_plume(m,h,b,s,white,i+layer*7,t,layer)
                foot=v(.049-.123*t,.026-.032*t,s*(.066+.018*sin(t*3)))
                path=[foot,.5*(foot+b)+s*.016*Z,b]
                cord(m,h,'bc8c54' if white else '603323',path,[.0034,.005,.004],7,8,4,EDGE)
                if layer:
                    for f in (.35,.52,.67):
                        m.oval(h,GOLD,foot*(1-f)+b*f+s*.015*Z,(.0026,)*3,7,METAL)
        for direction in SIDES:
            braidline=[arch(t)+.005*v(0,cos(38*t),s*sin(38*t))*direction+s*.016*Z
                       for t in np.linspace(0,1,86)]
            cord(m,h,'c7904b' if direction>0 else '8f5d33',braidline,.0045,METAL,7,1,EDGE)
        brow=[v(.084,.039),v(.064,.039,s*.058),v(.015,.021,.084*s),
              v(-.018,.004,.083*s),v(-.091,-.019,.067*s)]
        cord(m,h,BRONZE,brow,.006,METAL,10,5,GOLD)
        if white:
            for i in range(2):
                q=v(-.003,-.012-.031*i,s*.081)
                band(m,h,GOLD,q,s*Z,.014,.0021,METAL,28,.010)
                lens(m,h,IVORY,q,s*Z,.009,.014,.006,14)
                m.oval(h,EDGE,q+.015*Y,(.0038,)*3,8,METAL)
    if white:
        jewel(m,h,v(.085,.05),X,.019,GOLD,'f48e21')
    else:
        _shell_mask(m,h)


def horns(m,h,tone,wide=False):
    for s in SIDES:
        if wide:
            p=[v(.006,.041,s*.059),v(.007,.053,s*.119),v(.018,.079,s*.179),
               v(.025,.132,s*.194),v(.033,.172,s*.164)]
        else:
            p=[v(.013,.055,s*.045),v(-.019,.084,s*.078),v(-.091,.096,s*.085),
               v(-.148,.07,s*.079),v(-.165,.026,s*.085)]
        strand(m,h,tone,'c89961',p,[.026,.027,.02,.012,.0006],METAL if wide else FUR)
        band(m,h,GOLD if wide else BRONZE,p[0],p[1]-p[0],.028,.004)


def solar_visor(m,h):
    from helms import solar_visor as bascinet
    bascinet(m,h)


def portrait(m,h,town,mage,woman,skin):
    if town=='conflux' and not woman:
        shell_helm(m,h)
        return
    if town=='necropolis' and not woman:
        beast_portrait.skull(m,h,skin,mage)
        crown_start=len(m.xyz)
        if mage:
            from helms import reliquary
            reliquary(m,h)
        else:
            coronet(m,h,'5a514b',.093,.063)
        for q in m.xyz[crown_start:]:
            q *= v(.775,.78,.743) if mage else v(.83,.82,.83)
        beast_portrait.turn(m,crown_start,.37,.056)
        return
    if town=='haven' and not woman:
        if mage:
            c=v(.004,-.009)
            m.loft(h,INK,[(c-.096*Y,.042,.032),(c,.059,.062),(c+.087*Y,.045,.029)],
                   24,CLOTH,smooth=4)
            priest_hood(m,h)
        else:
            solar_visor(m,h)
        return
    if town=='inferno' and not mage and not woman:
        daedric(m,h,False)
        return
    if town=='swamp-bestiary' and not mage:
        beast_portrait.beast(m,h,skin,False)
        if woman:
            beast_portrait.coral_crest(m,h)
        else:
            cap(m,h,'58503d','bd8640')
            horns(m,h,'e8d2a4',True)
        return
    if town=='swamp-bestiary' and not woman:
        start=len(m.xyz)
        fan(m,h,False)
        beast_portrait.turn(m,start,.25,.06)
        return
    if town=='inferno' and mage and not woman:
        beast_portrait.beast(m,h,skin,True)
        horns(m,h,'633f31')
        for s in SIDES:
            for j in range(8):
                p=v(.057-.017*j,.054,.03*s)
                m.vane(h,p,p+v(-.091,.029-.007*j,.029*s),.019,s*Z,'672e1e','d6854c',FLESH,.75)
        return
    human(m,h,town,mage,woman,skin)


def priest_hood(m,h,forest=False):
    """Fitted mantle with a peaked hem, pleated nape and dark lining."""
    cloth,shadow,braid=('354535','18201b','625438') if forest else ('f4e4c9','8d7863','527da6')
    n=84
    start=len(m.xyz)
    rings=[(-141,-63,13,9,cloth),(-126,-43,53,38,cloth),(-100,-22,82,62,cloth),
           (-78,-12,97,77,cloth),(-53,-8,107,81,cloth),(-26,-6,111,85,cloth),
           (5,-7,109,82,cloth),(12,-8,108,81,GOLD),(14,-8,108,81,braid),
           (27,-9,107,79,braid),(30,-9,107,79,GOLD),(31,-9,104,76,cloth),
           (29,-9,100,72,shadow),(-19,-8,91,67,shadow),(-78,-8,79,51,shadow)]
    for k,(x,y,r,w,paint) in enumerate(rings):
        for i in range(n):
            a=tau*i/n
            u=cos(a)
            fold=(4*cos(8*a+.41*k)+3*sin(5*a+.67*k))*(1-.8*max(0,u))
            sweep=min(1,max(0,(k-2)/4))
            peak=(max(0,u)**2.6*45 + 10*u + 32*max(0,-u)**2)*sweep
            ridge=4*cos(2*a+.4*k)+1.4*cos(15*a-.5*k)
            turn=max(0,1-abs(k-10)/5)
            pleat=(1-turn*.58)*fold+ridge*.6
            crown=10*turn*max(0,u)**5
            tuck=8*turn*(1-max(0,u))**.5*max(0,-u)
            p=.001*v(x+peak+pleat+3*turn,y+(r+pleat)*u+crown,(w+pleat-tuck)*sin(a))
            pigment=colour(paint)*(.85+.022*pleat+.065*cos(a*3+k*.8))
            m.point(h,p,pigment.clip(0,1),CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    last=start+n*(len(rings)-1)
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(last,last+i,last+i+1)])
    for k in (7,10):
        line=m.xyz[start+k*n:start+(k+1)*n]
        cord(m,h,'c49349',line+[line[0]],.0019,CLOTH,7,2,EDGE)
    for i in range(0,n,2):
        p=m.xyz[start+7*n+i]
        q=m.xyz[start+10*n+(i+1)%n]
        a=tau*(i+.5)/n
        outward=Y*cos(a)+Z*sin(a)
        t=m.xyz[start+9*n+(i+2)%n]
        cord(m,h,GOLD,[p,(p+q)*.5+.002*outward,q,t],
             [.0005,.0015,.0013,.0005],CLOTH,6,2,EDGE)
    # Draw the fabric together under the chin in folds that emerge from
    # the nape, descending to the clasp on the mantle.
    for s in SIDES:
        for i in range(3):
            line=[v(-.117,-.042-.014*i,s*.012),v(-.092,-.041-.014*i,s*.062),
                  v(-.042,-.059-.012*i,s*(.092+.004*i)),v(.018,-.077-.014*i,s*.073),
                  v(.066,-.089-.011*i,s*.029),v(.079,-.106-.008*i)]
            cord(m,h,cloth,line,[.003,.009,.012,.012,.009,.003],CLOTH,10,4,
                 '64705a' if forest else 'ffefd3')


def human(m,h,town,mage,woman,skin):
    tone,glint={
        'academy': ('e7ecfa','ffffff') if woman and mage else ('63616a','aba392') if mage else (BLACK,'443747'),
        'dungeon': (BLACK,'624853') if mage and woman else ('d4cad4','fffef3'),
        'haven': ('57392a','865837') if mage else ('ac5427','dd8c41'),
        'sylvan': (('a45128','e19e54') if mage else ('ddd2a3','ffe5a7')) if woman else (
                  ('d4cbb9','f0ede7') if mage else ('392a20','775137')),
        'dragon-utopia': ('302323','65442e'),
        'swamp-bestiary': ('999184','d7c8b7'),
        'inferno': ('c83a1e','ff7630') if mage else (BLACK,'553437'),
        'necropolis': (BLACK,'564246') if mage else ('e0d9d4','fffdfa'),
        'stronghold': ('c8bda2','ede2cb') if mage and not woman else ('29201f','695247'),
        'conflux': ('201e30','756f89')
    }[town]
    spirit = ('366dff' if town=='conflux' else 'afdeff' if town=='academy' and woman else None)
    whiskers = not woman and (town in ('stronghold','dragon-utopia') or
                              (town in ('academy','sylvan') and mage))
    elf = town in ('dungeon','conflux') or (town=='sylvan' and mage) or (town=='stronghold' and not woman) or spirit
    face(m,h,town,mage,skin,tone,woman,elf or (town=='inferno' and mage),spirit)
    long = (town in ('dragon-utopia','swamp-bestiary') or
              (mage and town in ('sylvan','inferno','academy','dungeon')) or
            (town=='academy' and woman))
    start=len(m.xyz)
    length=(.269 if woman else .16) if long else .067 if town=='conflux' else .06
    wind=1.09 if town in ('dragon-utopia','inferno','academy') else .61
    locks(m,h,tone,glint,length,wind,town,mage,woman)
    if not mage and town in ('haven','dungeon','inferno','academy','necropolis') and length<=.06:
        # Tuck the swept hairline below the close-fitting metal shell.
        for p in m.xyz[start:]:
            p *= (.82,.8,.82)
    if town=='haven' and mage or town=='sylvan' and not mage:
        # Tuck the hair into the cowl, leaving the fringe visible.
        for p in m.xyz[start:]:
            p[2]*=.94
            if p[0]<0:
                p[0]*=.82
    if whiskers:
        beard(m,h,tone,glint,.14 if town=='sylvan' or town=='stronghold' and mage else .052,town)
    if town=='haven':
        if mage:
            priest_hood(m,h)
        else:
            from helms import winged
            winged(m,h)
            braid(m,h,tone,glint,v(-.061,.012),v(-.248,-.283,.044),.022)
    elif town=='inferno':
        if mage:
            from succubus import horns as swept_horns
            swept_horns(m,h)
        else:
            daedric(m,h,True)
            braid(m,h,tone,glint,v(-.062,.019),v(-.256,-.242,.039),.022)
    elif town=='conflux':
        braid(m,h,tone,glint,v(-.044,.004,.041),v(.092,-.234,.075),.019,True,True)
    elif town=='dragon-utopia' and woman:
        coronet(m,h,'a87a31',.077,.055,'fang')
    elif town=='swamp-bestiary':
        fan(m,h,True)
    elif town=='necropolis':
        if mage:
            braid(m,h,tone,glint,v(-.059,.024),v(-.195,-.352),.024)
        else:
            mane(m,h,tone,glint)
        coronet(m,h,'6e6564',.074 if mage else .08,kind='diadem' if mage else 'spires')
    elif town=='academy':
        if woman or mage:
            coronet(m,h,'64b2ef' if woman and mage else GOLD,kind='ice' if mage and woman else 'gold')
            if woman and not mage:
                # Leave room for the lifted chin. All three hoops show a
                # continuous inner opening from the portrait and saddle views.
                for y,r,tilt in ((.098,.133,.123),(.148,.102,.093),(.181,.042,.163)):
                    band(m,h,GOLD,y*Y,unit(Y-tilt*Z),r,.0039,count=56)
                mane(m,h,tone,glint)
        else:
            cap(m,h,STEEL,GOLD)
            plume(m,h,'ded2c3','ffffff',True)
    elif town=='dungeon':
        if not mage:
            from helms import raider
            raider(m,h,woman)
            plume(m,h,'772979' if woman else tone,'c97acc' if woman else glint,False)
            if woman:
                braid(m,h,tone,glint,v(-.032,-.011,.062),v(.071,-.214,.082),.016,True)
        elif woman:
            p=v(-.05,.029,.065)
            jewel(m,h,p,Z,.016,GOLD,'8f479e')
            for i in range(5):
                q=p+v(-.098-.016*sin(i*.88),.023*i-.018,.019)
                strand(m,h,GOLD,EDGE,[p,(p+q)*.5+.009*Y,q],[.004,.0024,.0015],METAL)
                lens(m,h,'b264b5',q,Z,.004,.006,.003,METAL)
                band(m,h,GOLD,q,Z,.0057,.0016,count=14)
        else:
            # Wrap the blindfold over the nasal bridge with a soft bias fold.
            n=66
            first=len(m.xyz)
            for j in range(15):
                t=j/14
                start=len(m.xyz)
                for i in range(n):
                    a=tau*i/n
                    fold=.0017*cos(12*t+sin(2*a))+.0015*sin(7*t+2*a)
                    nose=max(0,cos(a))**22
                    y=.033*t-.017+.004*sin(a+t)+.008*nose*(1-t)
                    p=v(-.005+(.072+fold+.006*nose)*cos(a),y,-(.062+fold)*sin(a))
                    m.point(h,p,colour('dedce1')*(.85+55*fold),CLOTH)
                if j:
                    m.join(start-n,n)
            for idx in (first,first+14*n):
                cord(m,h,SILVER,m.xyz[idx:idx+n]+[m.xyz[idx]],.0012,METAL,6,1)
    elif town=='sylvan':
        if not mage:
            priest_hood(m,h,True)
            if woman:
                for s in SIDES:
                    end=v(.109,-.231,.082) if s>0 else v(.098,-.212,-.074)
                    braid(m,h,tone,glint,v(.009,.027,.049*s),end,.015,True)
        elif woman:
            for i in range(3):
                path=[]
                for j in range(49):
                    a=tau*j/48
                    twist=11*a+tau*i/3
                    path.append(v(-.008,.042+.004*cos(twist)+.011*cos(a)+.004*sin(2*a))+
                                (.062+.005*sin(twist))*(X*cos(a)+Z*sin(a)))
                lock(m,h,'9c4927','e6ae6e',path,[.0065]*len(path),i,3,flat=.82)
        else:
            coronet(m,h,'957047',.067,.037,'gold')
            for s in SIDES:
                root=v(.016,.038,.06*s)
                line=[root,v(-.023,.053,.107*s),v(-.072,.083,.132*s),
                      v(-.105,.134,.143*s),v(-.094,.189,.117*s)]
                strand(m,h,'986442','e3c18f',line,[.012,.013,.01,.006,.0007])
                for i in range(3):
                    p=line[i+1]
                    bud=p+v(.031-.003*i,.034,-.006*s)
                    tip=p+v(.042-.016*i,.076-.009*i,-.027*s)
                    strand(m,h,'b5875d','efd6ae',[p,bud,tip],[.008,.005,.0005])
                    if i==1:
                        strand(m,h,'b5875d','efd6ae',[bud,bud+v(.018,.011,.002*s),
                            bud+v(.024,.033,.007*s)],[.004,.003,.0004])
    elif town=='stronghold':
        if mage:
            from helms import shaman
            shaman(m,h,woman)
        elif woman:
            for s in SIDES:
                pos=v(-.011,-.038,s*.063)
                band(m,h,'bd843e',pos,unit(s*Z+.38*X),.011,.0023,count=28,width=.009)
                m.oval(h,GOLD,pos+.011*Y,(.0038,)*3,8,METAL)
                m.oval(h,'cb9250',pos-.011*Y,(.0028,.004,.0028),8,METAL)
        if woman:
            for i in range(-2,3):
                braid(m,h,tone,glint,v(-.05,.071,.016*i),
                      v(-.173-.031*cos(i),-.216+.024*sin(i),.036*i),.014)
        else:
            for s in SIDES:
                m.spike(h,IVORY,v(.056,-.056,s*.025),v(.083,-.021,.031*s),.008,CLOTH,10)


def add(m,town,role,sex,bone,center):
    """Fit the eye plane to the rider. Only this head's vertices move."""
    start = len(m.xyz)
    portrait(m,bone,town,role=='magic',sex=='female',complexion(town,role,sex))
    actual = (town=='necropolis' and sex=='male' or town=='conflux' and sex=='male' or
              town=='haven' and sex=='male' or town=='swamp-bestiary' and role=='might' or
              town=='inferno' and sex=='male')
    scale = 1.01 if actual else 1.036 if sex=='female' else 1.057
    points = np.asarray(m.xyz[start:])
    if not actual or town in ('conflux','haven') or town=='inferno' and role=='might':
        # A slight three-quarter turn shows the far eye past the nasal ridge.
        x, y, z = points.T.copy()
        turn = .43 if town=='conflux' and actual else {
            'conflux':.041, 'dungeon':.065, 'haven':.018, 'swamp-bestiary':.099,
            'stronghold':.13, 'inferno':.039 if role=='magic' else .215 if actual else .017,
            'sylvan':.058 if role=='magic' else .102, 'necropolis':.025,
        }.get(town,.068)
        # Braids resting on the collar should follow the sternum at their ends.
        if not actual:
            turn += .065 if sex=='female' else .04
        turn *= np.clip((y+.162)/.105,0,1)
        if not actual:
            # A slight lift of the chin gives a level gaze under the brow.
            pitch = {
                'sylvan':.228 if role=='magic' else .124,
                'stronghold':.194 if sex=='male' else .137,
                'academy':.205 if role=='might' else .167,
                'dragon-utopia':.243 if sex=='female' else .148,
                'necropolis':.223, 'haven':.153, 'inferno':.303 if role=='magic' else .205,
            }.get(town,.173 if sex=='female' else .121)
            # Let long locks fall naturally behind the shoulders. Blend the
            # pitch smoothly from the back of the head into the free lengths.
            behind=np.maximum(0,-x-.051)
            blend=np.clip((y+.243-.54*behind)/.173,0,1)
            angle=pitch*blend*blend*(3-2*blend)
            x,y=x*np.cos(angle)-y*np.sin(angle),y*np.cos(angle)+x*np.sin(angle)
            points[:,1]=y
        points[:,0] = x*np.cos(turn)-z*np.sin(turn)
        points[:,2] = z*np.cos(turn)+x*np.sin(turn)
    m.xyz[start:] = list(center+scale*points)
