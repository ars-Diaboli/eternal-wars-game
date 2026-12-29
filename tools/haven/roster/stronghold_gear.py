"""Hide aprons, forged fittings and natural protection on the Badlands combat skins."""
from math import cos, sin, tau

import numpy as np

from roster.stronghold_detail import (BONE, CORD, IRON, LEATHER, OCHRE, RUST, TAR,
                                      band, blade, horn, lock, loop, quill, stud, tint, trail)
from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, FUR, IVORY, LINEN, METAL, SIDES,
                  STEEL, X, Y, Z, blend, unit, v)


def riding_cape(t,u):
    """The cloth drops from the withers and settles onto the croup."""
    drop = .314*(1-(1-t)**3)-.021*t**4
    fold = (.016-.007*t)*sin(11*u+3*t)+.006*cos(24*u-4*t)
    return v(.209-.618*t+.056*t*u*u,1.022-drop-(.077+.039*t)*u*u+fold,
             u*(.186+.017*t))


def leather(m, bone, at, dye, lining, steps=14, cols=26, thick=.004, mat=LEATHER):
    """A closed flexible panel. Along is shoulder to hem, across is -1 to 1."""
    start = len(m.xyz)
    stride = cols+1
    layer = stride*(steps+1)
    for inside in (False, True):
        for i in range(steps+1):
            for j in range(cols+1):
                u,t = j*2/cols-1,i/steps
                p = at(t,u)
                du = at(t,u+.001)-at(t,u-.001)
                dt = at(t+.001,u)-at(t-.001,u)
                normal = unit(np.cross(du,dt))
                # Both faces are exposed where hides turn out at a hem or
                # wrap around the opposite flank. Bind the reverse as well.
                if j in (0,cols) or i==steps:
                    c = lining
                elif j in (1,cols-1) or i==steps-1:
                    c = tint(dye,.61)
                else:
                    c = tint(dye,(.87 if inside else .98)+.11*sin(t*16+u*6)+.06*cos(u*19))
                k = m.point(bone,p+normal*thick*(-1 if inside else 1),c,mat)
                if j and i:
                    for a,b,c in ((k-stride-1,k-stride,k),(k-stride-1,k,k-1)):
                        m.tris.append((b,a,c) if inside else (a,b,c))
    for i in range(steps+1):
        for j in range(cols+1):
            a = start+i*stride+j
            for b in (a+1 if i==0 and j<cols else None,a-1 if i==steps and j else None,
                      a+stride if j==cols and i<steps else None,a-stride if not j and i else None):
                if b is not None:
                    m.tris.extend([(a,b+layer,b),(a,a+layer,b+layer)])


def apron(m, joints):
    name = m.name
    cyclops = name.startswith('cyclops')
    brute = name.startswith('ogre') or cyclops or name=='troll'
    goblin = name in ('goblin','hobgoblin')
    berserk = name=='orc-berserker'
    radius = .262 if brute else .148 if goblin else .207
    # A supple centre panel overlaps the narrow flank hides. The rear
    # panel stops higher to allow a long stride. One belt binds both.
    for side in SIDES:
        width = .144 if brute else .11 if goblin else .132
        length = (.269 if brute else .263 if goblin else .328) if side==1 else .244
        def surface(t,u):
            point = (.078 if cyclops else .052)*t**3*(1-u*u)
            drop = (length+.023*sin(9*u)+.014*cos(21*u))*t+point
            fold = .012*sin(9*u+3*t)+.006*sin(16*u-t)
            x = .163+.079*t+.02*sin(3*t)+t*fold-.039*u*u
            return v(-.014+x*side,.529-drop,width*u*(1-.35*t)+.019*sin(t*3))
        red = name.startswith('orc') or name=='ogre-mage'
        dye = 'b2885f' if red else '75513a' if brute else '664532'
        leather(m,0,surface,dye,'b7905b',17,32)
        for sign in SIDES:
            for i in range(13):
                p,q = (surface(t,.917*sign)+.005*side*X for t in ((i+.1)/14,(i+.62)/14))
                m.tube(0,CORD,p,q,.00185,n=6,finish=LEATHER)
        if side>0 and red:
            for j in range(3):
                trail(m,0,[(surface(.18+j*.127+t*.29,.73-t*1.41)+.008*X,
                      .003+.011*sin(t*tau*.5),OCHRE) for t in np.linspace(0,1,16)],LEATHER,8,1,X)
        if brute:
            for i in range(-9,10):
                p = surface(.09,i*.102)
                lock(m,0,p,p+v(.054*side,-.11+.028*cos(i*4),.004*i),.015,
                     side*X,'62432e','936949',cos(3*i))
    if brute:
        # Spun rope across the waist and a double knot with hanging ends.
        for j in range(3):
            path = []
            for i in range(151):
                t = i*tau/150
                a = t*27+j*tau/3
                p = v(-.011+(.193+.006*cos(a))*cos(t),.514+.006*sin(a),
                      (radius+.035+.006*cos(a))*sin(t))
                path.append((p,.0057,'b8966d' if j==1 else '927353'))
            trail(m,0,path,LEATHER,7,1,Y)
        for sign in SIDES:
            loop(m,0,v(.196,.514,.024*sign),Y,Z,.028,.034,.011,CORD,LEATHER,24)
    elif berserk or name=='orc':
        # Broad punched hide belt with layered, hammered studs.
        for i in range(-6,7):
            a = i*.208
            if abs(a)<.29:
                continue
            d = v(cos(a),0,sin(a))
            root = v(-.011+.182*d[0],.529,(radius+.029)*d[2])
            band(m,0,root,d,.016,.009,'8c6b4b',BRONZE,METAL,14)
            stud(m,0,root+.006*d,d,.007,'d7b079')
    if name in ('orc','ogre','cyclops','troll'):
        # Continue each shoulder sling around the back to the opposite hip.
        bone = joints['Spine_C'][0]
        for s in SIDES if name=='orc' else (1,):
            def back(t,u):
                width = .194 if brute else .14
                return v(-(.184 if brute else .15)-(.062 if brute else .047)*sin(2.6*t)
                         +.043*t-.027*(1-u*u),.965-.425*t-.021*u,
                         s*(width*(1-1.72*t)+.039*u))
            leather(m,bone,back,'67402e','ab7849',19,10)
            for i in range(8):
                p = back(.12+.097*i,0)
                stud(m,bone,p-.004*X,-X,.007,BRONZE)
    if goblin or name=='gnoll':
        # Joined back panels, side seams and a patch over the kidneys.
        bone = joints['Spine_C'][0]
        def jacket(t,u):
            w = (.128 if goblin else .18)*(.95-.228*t)
            return v(-.14-.048*sin(t*2.7)+.043*u*u,.978-.44*t-.049*u*u,
                     u*w)
        leather(m,bone,jacket,'6b482d','a77a4b',16,24)
        for i in range(10):
            a = .16+.072*i
            for s in SIDES:
                m.tube(bone,'ad855d',jacket(a,.139*s)-.005*X,
                       jacket(a+.059,-.139*s)-.006*X,.0038,n=7,finish=LEATHER)
    if name=='gnoll':
        # Spotted fur shows where the studded hide ends at the knees.
        for s,tag in ((1,'R'),(-1,'L')):
            thigh,hip = joints['Thigh_'+tag]
            _,knee = joints['Shin_'+tag]
            for i in range(19):
                t = .19+.104*(i%6)
                a = i*2.4
                d = v(cos(a),0,sin(a))
                p = knee*(1-t)+hip*t+.095*d
                lock(m,thigh,p-.018*d,p+.013*d-.047*Y,.012,d,'59432b','533a24',cos(i))


def bark(m, bone, hand, axis, head):
    """Split bark, cut end grain and hemp binding of a branch club."""
    radial = unit(np.cross(axis,Z))
    side = unit(np.cross(radial,axis))
    for i in range(24):
        t = i*tau/24
        d = radial*cos(t)+side*sin(t)
        path = []
        for j in range(12):
            u = .18+.815*j/11
            r = .049+.084*u+.005*cos(j*2.31+i)
            path.append((hand+(head-hand)*u+d*r,.005+.004*u,'734327' if i%2 else '4a3223'))
        trail(m,bone,path,6,7,2,d)
    # Uneven spiral in the sawn end, surrounded by torn sapwood.
    band(m,bone,head,axis,.105,.017,'96643b','6f4022',6,32)
    path = []
    for i in range(140):
        t = i*tau/22
        d = radial*cos(t)+side*sin(t)
        path.append((head+.009*axis+d*(.006+.00064*i)*(1+.065*sin(4*t)),.0024,'623b20'))
    trail(m,bone,path,6,6,1,axis)
    for i in range(3):
        p = head-axis*(.142+.019*i)
        band(m,bone,p,axis,.124-.002*i,.021,'916e4a',CORD,LEATHER,32)


def weapon(m, joints):
    for key,(bone,hand) in joints.items():
        if not key.startswith(('Pike_','Sword_')):
            continue
        name = m.name
        axis,length = {
            'orc':(v(.96,-.31),.088),'orc-berserker':(v(.82,.57),.37),
            'goblin':(v(.08,1),.74),'hobgoblin':(v(.53,1),.48),
            'gnoll':(v(.53,1),.32),'ogre-mage':(v(.09,1),.78),
            'ogre':(v(-1,.24,-.24),.63),'troll':(v(.51,.84),.63),
            'wolf-rider':(v(.99,.08),.071),'wolf-raider':(v(.99,.08),.071),
        }[name]
        axis = unit(axis)
        edge = unit(np.cross(axis,Z))
        side = unit(np.cross(edge,axis))
        head = hand+length*axis
        if name in ('troll','ogre'):
            bark(m,bone,hand,axis,head)
            continue
        if name=='goblin':
            for j in range(2):
                path = []
                for i in range(99):
                    t = i*tau/13+j*tau*.5
                    p = head-axis*(.024+.00129*i)+.038*(edge*cos(t)+side*sin(t))
                    path.append((p,.005,CORD if j else '806047'))
                trail(m,bone,path,LEATHER,6,1,axis)
            for i in range(3):
                p = head-axis*(.052+.034*i)
                q = p+v(-.13-.024*i,-.202,.033*i)
                lock(m,bone,p,q,.015,Z,OCHRE if i%2 else BELT,BOOT,.88*cos(i))
        elif name in ('hobgoblin','gnoll'):
            band(m,bone,head-.182*axis,axis,.037,.054,IRON,'9b7955',METAL)
            loop(m,bone,hand-.143*axis,axis,edge,.039,.024,.006,BRONZE)
            if name=='gnoll':
                loop(m,bone,head,axis,side,.041,.027,.009,BRONZE)
        elif name=='ogre-mage':
            for i in range(13):
                t = tau*i/13
                d = edge*cos(t)+side*sin(t)
                p = head-.106*axis+.026*d
                q = p+v(-.047,-.291+.067*sin(3*i))+.112*d
                trail(m,bone,[(p,.005,BOOT),(.5*(p+q),.005,CORD),(q,.003,BOOT)],LEATHER)
                horn(m,bone,q,q-.044*Y,q-.095*Y+.021*d,.016,'ac7954',BONE)
                band(m,bone,q,Y,.019,.016,BRONZE,IRON,METAL)
        else:
            # A pierced ferrule sits against the blade. Cut visible nicks
            # through the grind and stop the guard well above the knuckles.
            if name.startswith('wolf'):
                trail(m,bone,[(head+edge*u+axis*t,r,c) for u,t,r,c in (
                    (-.119,.067,.007,BRONZE),(-.082,.021,.017,IRON),
                    (0,0,.026,'a57446'),(.084,-.014,.016,IRON),
                    (.133,-.059,.011,BRONZE))],METAL,16,3)
            for s in SIDES:
                d = s*side
                p = head+d*(.05 if name=='orc-berserker' else .057)
                loop(m,bone,p,axis,edge,.021,.024,.004,'bb8a4d')
                stud(m,bone,p,d,.016,'b28858')
                if name=='orc':
                    for i in range(4):
                        stud(m,bone,head+(.06+.063*i)*axis-.031*edge+.019*d,d,.008,BRONZE)


def boulder(m, joints):
    """Fracture the thrown stone while keeping the grasp and socket together."""
    bone,_ = joints['Throw_C']
    _,centre = joints['Grip_C_muzzle']
    size = v(.293,.232,.377) if m.name.endswith('king') else v(.205,.192,.193)
    for i,(skin,paint) in enumerate(zip(m.bones,m.finish)):
        if skin[0]!=bone or paint[0]!=14:
            continue
        x,y,z = (m.xyz[i]-centre)/size
        r = 1+.067*sin(4*y+2*x)+.046*sin(8*x-6*z)+.039*cos(7*y+5*z)
        m.xyz[i] = centre+size*r*v(x+.095*z,y+.13*x,z)
        m.colours[i] *= 1+.19*sin(7*y+3*x)


def tack(m, joints):
    wolf = m.name.startswith('wolf')
    chief = m.name=='centaur-warchief'
    raid = m.name=='wolf-raider'
    rider,_ = joints['Rider_C']
    if wolf:
        # Side plates and side seams of the rider's doublet.
        for i in range(3):
            band(m,rider,v(-.068,.703+i*.031),Y,.143-.004*i,.034,BOOT,CORD)
        for s in SIDES:
            p = v(-.173,.968,s*.098)
            q = v(-.186,.749,-s*.078)
            trail(m,rider,[(p,.026,BOOT),(.5*(p+q)-.033*X,.031,'805032'),
                  (q,.022,'76492a')],LEATHER,12,4)
    if chief:
        # Trace the same drape as the velvet, just above the surface.
        mantle,_ = joints['Mantle_C']
        def cape(t,u):
            return riding_cape(t,u)+.004*Y
        for s in SIDES:
            for u in (.88,.975):
                trail(m,mantle,[(cape(t,s*u),.005,'d09741') for t in np.linspace(.035,.985,24)],
                      CLOTH,7,2)
        for i in range(-5,6):
            t = i*.144
            trail(m,mantle,[(cape(.771,t-.068),.004,BRONZE),
                  (cape(.949,t),.006,'dab05e'),(cape(.771,t+.068),.004,BRONZE)],CLOTH,8,2)
        wrist,hand = joints['Grip_R']
        shaft = unit(v(1,-.063))
        tip = hand+.473*shaft
        blade(m,wrist,tip,shaft,unit(np.cross(shaft,Z)),[
             (-.094,-.008,.008),(-.035,-.038,.038),(.018,-.029,.029),
             (.095,-.002,.002)],.011,'988373')
        for i in range(7):
            band(m,wrist,tip-shaft*(.084+i*.011),shaft,.022,.0115,
                 BOOT if i%2 else CORD,'886042')
        # The spare shafts travel flat on the horse's back, lashed together.
        for x in (-.244,-.073):
            for j in range(3):
                loop(m,0,v(x+.015*j,.721),Y,Z,.028,.074,.009,CORD,LEATHER)
        for i in (-1,0,1):
            p = v(-.36,.721,.046*i)
            blade(m,0,p,-X,Y,[(-.021,-.013,.013),(.021,-.04,.04),(.13,-.002,.002)],.012,'837158')
    else:
        if not wolf:
            # Laminated horn under the string nocks follows the bow's limbs.
            bow,root = joints['Bow_C']
            d,up = v(cos(.48),-sin(.48)),v(sin(.48),cos(.48))
            handle = root+.536*d
            for s in SIDES:
                bowtip = handle+.314*s*up-.156*d
                bend = handle+.162*s*up-.023*d
                for sign in SIDES:
                    trail(m,bow,[(handle+.057*s*up+.019*sign*Z,.007,'9a623b'),
                          (bend+.022*sign*Z,.009,BONE),
                          (.5*(bend+bowtip)+.017*sign*Z-.02*d,.007,'b48a51'),
                          (bowtip+.015*sign*Z,.005,BONE)],LEATHER,9,3)
            for i in range(10):
                band(m,bow,handle+(.012*i-.054)*up,up,.027,.014,BOOT,'875e3c')
    for s in SIDES:
        # Cropped blanket with a scalloped edge and a double border. Leave
        # the narrow strip of team colour on the existing near-side tie.
        def blanket(t,u):
            drop = .228-.036*u*u+.018*cos(7*u)
            return v(-.118+.206*u-.044*t,.61-drop*t,s*(.168+.047*t+.019*cos(6*u+t)))
        leather(m,0,blanket,OCHRE if chief else '663e2f','b68b4d')
        for t in (.808,.903):
            trail(m,0,[(blanket(t,u)+.005*s*Z,.004,'cb995d') for u in np.linspace(-1,1,29)],
                  LEATHER,7,1,Y)
        for i in range(-6,7):
            a = blanket(.974,i*.158)
            lock(m,0,a,a+v(-.034,-.096+.039*cos(i*3),.019*s),.014,
                 s*Z,'8e3f24' if chief else '685136','ad7247',cos(3*i))
        if wolf:
            boot = v(.049,.381,.221*s)
            # Curved stirrup iron, descending leathers and buckle.
            trail(m,rider,[(v(-.007,.573,.274*s),.009,BELT),
                (boot+v(-.064,.061,.071*s),.011,BELT),(boot+v(-.045,-.046,.072*s),.01,IRON),
                (boot+v(.054,-.046,.072*s),.011,IRON),(boot+v(.048,.038,.068*s),.009,IRON),
                (v(-.007,.573,.274*s),.009,BELT)],METAL,10,3)
            loop(m,rider,v(-.008,.526,.288*s),X,Y,.021,.029,.006,BRONZE)
        if raid:
            for j in range(4):
                def flank(t,u):
                    return v(-.116-.091*j+.073*u-.072*t,
                             .691-.023*j-.238*t+.043*t*u*u,
                             s*(.164+.071*t+.053*sin(t*3)-.021*u*u))
                leather(m,0,flank,'645347','ba845c',11,16,.006,METAL)
                for u in (-.69,0,.69):
                    stud(m,0,flank(.78,u)+.007*s*Z,s*Z,.009,'c29059')
        if not wolf:
            # A double sling distributes the draw across the shoulder.
            path = [v(.113,.89,.147*s),v(.168,.978,.131*s),v(.243,.98,.12*s),
                    v(.35,.913,.113*s),v(.376,.854,.076*s),v(.353,.778,.028*s)]
            for d in SIDES:
                trail(m,rider,[(p+.011*d*s*Z,.012,'906240' if d<0 else BOOT)
                               for p in path],LEATHER,10,3)
            for p in path[2:]:
                stud(m,rider,p+.008*X,X,.008,BRONZE)


def plumage(m,joints):
    harpy = m.name in ('harpy','fury')
    dark,pale = {'roc':('574033','c1a677'),'thunderbird':('252e41','899ab7'),
                 'harpy':('59473c','ab977e'),'fury':('261d1e','56413b')}[m.name]
    for s,suffix in ((1,'_R'),(-1,'_L')):
        wing,root = joints['Wing'+suffix]
        fore,elbow = joints['Forewing'+suffix]
        fan,wrist = joints['Fan'+suffix]
        if harpy:
            # Lay short protective coverts down the leading edge and below
            # the shoulder. Keep light fronts barred on both folded wings.
            for i in range(11):
                t = i/10
                a = root+v(.016,.047,.039*s)+t*(wrist-root)
                end = a+v(-.179,-.166+.016*cos(i*3),.083*s)
                quill(m,blend(wing,fore,t),a,end,.042,X+s*Z,dark,pale,dark,True)
            if m.name=='fury':
                toe,ankle = joints['Toe'+suffix]
                band(m,toe,ankle+v(.012,-.039),v(.064,-.157),.052,.037,IRON,STEEL,METAL)
                for i in range(7):
                    a = tau*i/7
                    d = v(cos(a),.38*cos(a),sin(a))
                    stud(m,toe,ankle+v(.012,-.039)+.051*d,d,.006,BRONZE)
            continue
        for d in SIDES:
            face = unit(d*X-Y*.1+.29*s*Z)
            for j in range(3):
                for i in range(12):
                    t = i/11
                    p = root*(1-t)+elbow*t+(wrist-elbow)*t*t+.083*face
                    p += v(-.067*j,-.086*j,.035*j*s)
                    end = p+v(-.195-.022*j,-.157+.06*sin(i*.655),(.073+.033*j)*s)
                    quill(m,blend(wing,fore,t),p,end,.069,face,dark,pale if (i+j)%3==0 else dark,
                          '816747' if m.name=='roc' else '50617b',True)
        # Scaled ankle shield below the feathered thigh.
        toe,ankle = joints['Toe'+suffix]
        for i in range(8):
            p = ankle+v(.029+.007*i,-.041-.014*i)
            m.loft(toe,'a4783a',[(p+v(x,y),r,w,col) for x,y,r,w,col in (
                (.002,-.018,.012,.03,BOOT),(.003,-.012,.013,.032,'b78a42'),
                (.002,-.002,.011,.029,'dcac59'),(0,.001,.006,.02,'74522b'))],
                14,LEATHER)


def hide(m,joints):
    if m.name=='mammoth':
        # Dense woven wool over the exposed ridge and hindquarters.
        for s in SIDES:
            for j in range(4):
                for i in range(25):
                    t = i/24
                    p = v(-.498+.728*t,.92+.177*t-.108*j,.251*s)
                    p[2] *= .73+.241*sin(t*2.7)+.09*j
                    q = p+v(-.14+.051*sin(i*3),-.327+.054*cos(i*4+j),s*(.184-.021*j))
                    lock(m,0,p,q,.029,s*Z,'805334' if i%3 else 'a17550','3c261e',cos(i*3))
            for i in range(45):
                t = i/44
                p = v(-.57-.031*sin(i*4),.783-.116*t,.188*s*t)
                q = p+v(-.133+.039*cos(i),-.41+.073*cos(i*3),.104*s*t)
                lock(m,0,p,q,.027,-X+s*Z,'6d4029','2b1d1b',sin(i*3))
        for key,(bone,root) in joints.items():
            if not key.startswith('Tusk_'):
                continue
            s = 1 if root[2]>0 else -1
            # Bark-coloured grain gives way to polished ivory beyond the
            # socket. Thin growth marks follow each tusk's own tangent.
            for i in range(11):
                t = i/10
                p = v(.671+.069*t,.661-.15*t,s*(.177+.044*t))
                axis = unit(v(.41,-1,.29*s))
                u = unit(np.cross(axis,Z))
                loop(m,bone,p,u,np.cross(axis,u),.082-.015*t,.082-.015*t,.0025,
                     'a48a61' if i%2 else 'bba781',LEATHER,22)
        return
    spine,_ = joints['Spine_C']
    ancient = m.name=='ancient-behemoth'
    fur,tuft = ('82776e','c8c0b7') if ancient else ('5f3323','90492b')
    for s in SIDES:
        # Saddle of defensive guard hair down the back and the shoulder.
        for j in range(4):
            for i in range(19):
                t = i/18
                a = v(-.26-.056*j+.026*cos(i*3),1.114-.068*j-.119*t,.033*s+.251*s*t)
                b = a+v(-.17+.051*cos(i),-.184+.072*sin(i*3+j),.102*s)
                lock(m,spine,a,b,.032,-X+s*Z,tuft if i%4==0 else fur,fur,.93*sin(i*4))
        if ancient:
            for i in range(4):
                p = v(-.293+.063*i,1.044-.04*i,.229*s+.042*i*s)
                horn(m,spine,p,p+v(-.117,.067,.088*s),p+v(-.176,.141,.174*s),
                     .046,'77512f',BONE)
        wrist,palm = joints['Grip_R' if s==1 else 'Grip_L']
        for i in range(4):
            base = palm+v(.079,.091-.015*i,.084*(i-1.5))
            trail(m,wrist,[(base-.116*X,.017,fur),(base-.042*X+.024*Y,.021,tuft),
                           (base+.048*X,.013,fur)],FUR,12,3)


def equip(m):
    joints = {key:(i,p) for i,(key,parent,p) in enumerate(m.joints)}
    if m.name in ('goblin','hobgoblin','orc','orc-berserker','gnoll','troll',
                  'ogre','ogre-mage','cyclops','cyclops-king'):
        apron(m,joints)
        if m.name.startswith('cyclops'):
            boulder(m,joints)
    elif m.name.startswith(('wolf-','centaur')):
        tack(m,joints)
    elif m.name in ('roc','thunderbird','harpy','fury'):
        plumage(m,joints)
    else:
        hide(m,joints)
    weapon(m,joints)
