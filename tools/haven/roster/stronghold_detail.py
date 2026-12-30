"""Combat-scale anatomy, costume and equipment of the Badlands clans."""
from math import cos, sin, tau

import numpy as np

from roster import stronghold_sculpt as sculpt
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, GOLD,
                  IVORY, LIGHT, LINEN, METAL, PALE, SHADOW, SIDES, SKIN,
                  STEEL, TEAM, X, Y, Z, blend, curved_sections,
                  unit, v)

FLESH, LEATHER, FEATHER = 10, 7, 11
BONE, CORD, TAR, COAL = 'd3bc93', 'ad8856', '35251f', '181010'
OCHRE, IRON, RUST = '912f1c', '544d47', '804322'


def tint(paint, factor):
    return bytes(min(255,round(value*factor**.46)) for value in bytes.fromhex(paint)).hex()


def trail(m, bone, rows, material, n=10, smooth=2, ref=Z):
    """Variable-section path with parallel transport through sharp bends."""
    rings = [(p,r,r,col) for p,r,col in rows]
    if smooth > 1:
        rings = curved_sections(rings, smooth, rows[0][2])
    start = len(m.xyz)
    u = ref
    for j,(p,r,_,col) in enumerate(rings):
        d = unit(rings[min(j+1,len(rings)-1)][0]-rings[max(0,j-1)][0])
        if abs(d@u)>.995:
            u = X if abs(d[0])<.9 else Y
        u = unit(u-d*(d@u))
        w = np.cross(d,u)
        for k in range(n):
            t = k*tau/n
            m.point(bone,p+r*(cos(t)*u+sin(t)*w),col,material)
        if j:
            m.join(start+n*(j-1),n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])


def band(m, bone, p, axis, r, h, col, trim, mat=LEATHER, n=18):
    """Rolled edges around leather and forged cuffs."""
    axis = unit(axis)
    ref = X if abs(axis[0]) < .8 else Z
    m.loft(bone,col,[(p+t*h*axis,r*s,r*s,c) for t,s,c in (
        (-.5,.935,TAR),(-.42,1.027,trim),(-.31,1.015,col),(.31,1,col),
        (.43,1.03,trim),(.5,.947,TAR))],n,mat,axis,ref)
    sculpt.welts(m,bone,p,axis,r,h,col,trim,mat)


def stud(m, bone, p, normal, r, col=BRONZE):
    m.tube(bone,col,p-.21*r*normal,p+.58*r*normal,r,.73*r,10,METAL)


def loop(m, bone, p, u, w, width, height, r, col, mat=METAL, sides=18):
    """Oval link. The final cross-section closes against the first."""
    normal = unit(np.cross(u,w))
    a = len(m.xyz)
    for i in range(sides):
        t = i*tau/sides
        q = p+u*width*cos(t)+w*height*sin(t)
        outward = unit(u*height*cos(t)+w*width*sin(t))
        for j in range(7):
            angle = j*tau/7
            m.point(bone,q+r*(cos(angle)*outward-sin(angle)*normal),col,mat)
    for i in range(sides):
        b,c = a+7*i,a+7*((i+1)%sides)
        for j in range(7):
            k = (j+1)%7
            m.tris.extend([(b+j,b+k,c+j),(b+k,c+k,c+j)])


def lump(m, bone, p, size, col, mat=FLESH, n=14):
    x,y,z = size
    m.loft(bone,col,[(p+Y*y*sin(a),x*cos(a),z*cos(a))
                     for a in np.linspace(-1.48,1.48,8)],n,mat)


def horn(m, joint, base, bend, tip, radius, colour=BONE, end=IVORY):
    trail(m,joint,[(base,radius,colour),(.52*base+.48*bend-.057*(tip-bend),.88*radius,colour),
                   (bend,.68*radius,colour),(.44*bend+.56*tip-.041*(bend-base),.38*radius,end),
                   (tip,.036*radius,end)],CLOTH,16,4)


def lock(m, bone, root, tip, r, facing, base, end, kink=0, n=7):
    """A lock lifts away from the hide before falling into the next layer."""
    sculpt.guard_hair(m,bone,root,tip,r,facing,base,end,kink)
    d = tip-root
    u = unit(facing)
    w = np.cross(unit(d),u)
    trail(m,bone,[(root,.59*r,base),(root+.28*d+r*(.79*u+kink*w),r,base),
                  (root+.66*d+r*(.91*u-.29*kink*w),.64*r,end),(tip,.036*r,end)],
          FUR,n,2)


def strands(m, joint, points, width, normal, dark, light, wave):
    """Ribbon-shaped locks with a split end, longitudinal grooves and flyaways."""
    count = (4 if m.name.startswith('centaur') else 5 if m.name in ('harpy','fury') else 2)
    sculpt.fibres(m,joint,points,normal,width,count,dark,light,.139)
    for i in range(3):
        path = []
        for j,q in enumerate(points):
            d = unit(points[min(j+1,len(points)-1)]-points[max(0,j-1)])
            edge = np.cross(normal,d)
            t = j/(len(points)-1)
            pigment = light if (i+j)%3 and j else dark
            r = width*(.073+.74*sin(t*3.06)+.32*(1-t))*(1 if i==0 else .34)
            p = q+width*(.72*normal*sin(t*5+wave)+.49*edge*cos(wave+7*t))
            if i:
                p += width*((i-.5)*.49*normal+(-1)**i*(.43+.74*t)*edge)
            path.append((p,r,pigment))
        trail(m,joint,path,FUR,7,2,normal)


def locks(m, bone, p, count, length, spread, dark, high):
    for i in range(-count*3,count*3+1):
        t = i/(3*count)
        start = p+v(.045-.056*abs(t),.075-.083*t*t+.011*sin(i*1.7),spread*t*.65)
        tip = p+v(-.282+.085*abs(t)+.05*cos(3*i),-length*(.84+.26*cos(i*4)),spread*t)
        lock(m,bone,start,tip,.015+.004*sin(i*4),-X+Y+2*t*Z,
             high if i%2 else dark,dark if i%3 else BOOT,1.2*cos(i*2))


def pelt(m, joint, p, rx, rz, length, count, colour, end, outward):
    for i in range(count*3):
        t = tau*i/(count*3)
        normal = v(cos(t),0,sin(t))
        a = p+v(rx*cos(t),.017*sin(7*t),rz*sin(t))
        b = a+outward*normal+v(.032*sin(5*t),-length*(.91+.26*cos(i*4)),.021*cos(t))
        lock(m,joint,a,b,1.39*max(rx,rz)/count,normal,
             colour if i%3 else end,end,.83*sin(i*4))


def eye(m, h, p, normal, width, skin, iris, tilt=.12, light=False):
    """Concentric cornea and iris under lids that turn back into the socket."""
    normal = unit(normal)
    u = unit(np.cross(normal,Y))
    up = unit(np.cross(u,normal))
    w = width
    single = m.name.startswith('cyclops')
    human = m.name.startswith('centaur') or m.name in ('harpy','fury')
    hunter = m.name in ('roc','thunderbird','gnoll','wolf-rider','wolf-raider') and width>=.024
    a = .422 if single else .393 if hunter else .326 if human else .372
    pupil = .269 if single else .287 if hunter else .236
    pale = 'b7a294' if human else 'a38a77' if single else 'a58356'
    low,high = tint(skin,.48),tint(skin,1.18)
    def at(x,y,z):
        return p+w*(u*x+up*y+normal*z)

    m.loft(h,pale,[(at(0,0,t),w*r,w*r*a,c) for t,r,c in (
        (-.69,.55,SHADOW),(-.27,1.03,SHADOW),(-.04,1.01,low),(.077,.91,pale),
        (.17,.702,pale),(.217,.54,pale),(.24,.23,pale))],28,FLESH,normal,u,smooth=2)
    # The iris darkens towards both its outer edge and its central opening.
    start = len(m.xyz)
    for j,(r,d,c) in enumerate(((1.48,.117,SHADOW),(1.39,.223,COAL),(1.28,.26,iris),
           (.98,.289,tint(iris,1.5)),(.72,.299,iris),(.653,.302,COAL),(.29,.313,'090808'))):
        for i in range(40):
            t = i*tau/40
            point = at(pupil*r*cos(t),-pupil*r*sin(t),d)
            shade = tint(c,1+.32*sin(13*t)+.18*cos(9*t)) if 2<=j<=4 else c
            m.point(h,point,shade,LIGHT if light else FLESH)
        if j:
            m.join(start+40*(j-1),40)
    for i in range(1,39):
        end = start+240
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
    lump(m,h,at(.134,.128,.321),w*v(.069,.069,.069),PALE,LIGHT,12)
    lump(m,h,at(-.079,.077,.322),w*v(.029,.029,.029),IVORY,CLOTH,12)
    for s in SIDES:
        for offset,depth,r,col in ((.23,-.098,.193,low),(.125,-.018,.214,skin),
                                   (.018,.068,.106,high),(-.057,.069,.047,SHADOW)):
            path = []
            for t in np.linspace(-1,1,16):
                curve = (1-t*t)**.69
                y = s*(a+offset)*curve + tilt*t
                z = .197-.327*t*t+depth+.014*sin(3*t)
                path.append((at(t,y,z),w*r*(.43+.58*curve),col))
            trail(m,h,path,FLESH,12,2,normal)
        if human:
            for i in range(13):
                t = (i-6)*.131
                y = s*a*(1-t*t)**.69 + tilt*t
                z = .232-.327*t*t
                trail(m,h,[(at(t,y,z),w*.036,BOOT),(at(t*1.096,y+s*.081,z+.081),w*.033,TAR),
                           (at(t*1.134,y+s*.133,z+.127),w*.011,TAR)],FUR,6,1)


def ear(m, h, c, scale, s, hide, span, rise, rear):
    """Carve the helix, concha and inner fork from a tapered shell."""
    cup = c+scale*v(-rear*.16,.008,s*(.092+.21*span))
    outline = [c+scale*v(x*rear,y*rise,(.094+z*span)*s) for x,y,z in (
        (.08,-.41,0),(.01,-.42,.16),(-.13,-.31,.32),(-.34,-.03,.53),
        (-.62,.45,.77),(-1,1,1),(-.61,.94,.76),(-.28,.81,.56),
        (-.12,.68,.39),(.09,.47,.14),(.16,.19,0))]
    # Smooth the curled rim without rounding off the point.
    arc = np.asarray(outline)
    tangent = (np.roll(arc,-1,0)-np.roll(arc,1,0))*.5
    tangent[5] *= .19
    outline = [p+(arc[(i+1)%11]-p)*(3-2*t)*t*t
               +t*(1-t)*((1-t)*tangent[i]-t*tangent[(i+1)%11])
               for i,p in enumerate(arc) for t in (0,.25,.5,.75)]
    n = len(outline)
    first = len(m.xyz)
    for k,(t,d,col) in enumerate(((.32,-.033,hide),(.87,-.019,hide),
            (1,0,hide),(.919,.013,hide),(.74,.017,tint(hide,.81)),
            (.6,.008,'7e4838'),(.31,-.004,'412520'))):
        for p in outline:
            m.point(h,cup+(p-cup)*t+scale*d*X,col,FLESH)
        if k:
            m.join(first+(k-1)*n,n)
    for i in range(1,n-1):
        a = first+6*n
        m.tris.extend([(first,first+i+1,first+i),(a,a+i,a+1+i)])
    if s>0:
        count = 14*n-4
        m.tris[-count:] = [t[::-1] for t in m.tris[-count:]]
    trail(m,h,[(outline[0]+scale*.014*X,.012*scale,hide),
               (cup+.02*scale*X,.009*scale,'ad8053'),
               (.71*cup+.29*outline[20]+.02*scale*X,.004*scale,tint(hide,1.18))],FLESH)
    for j in range(2):
        path = []
        for i in range(1,42):
            t = i/42
            q = cup+(outline[i]-cup)*(.73+.192*j)+(.016-.003*j)*X*scale
            path.append((q,scale*(.0052-.0011*j)*(.43+.56*sin(t*3.14)),hide))
        trail(m,h,path,FLESH,8,1,X)


def snarl(m, h, jaw, centre, scale, hide, goblin, cyclops, roar):
    troll = m.name=='troll'
    orc = m.name.startswith('orc')
    s = scale
    low,high = tint(hide,.56),tint(hide,1.32)
    def p(x,y,z=0):
        return centre+v(x,y,z)*s*.001

    # Recess the sockets into a continuous cheek and taper to the mandible.
    first = len(m.xyz)
    m.loft(h,hide,[(p(x,y),d*s*.001,w*s*.001,col) for y,x,d,w,col in (
          (-101,28,92,82,low),(-78,33,119,107,hide),(-59,28,133,117,hide),
          (-42,25,133,123,hide),(-24,17,129,137,high),(-9,4,137,147,hide),
          (17,1,132,142,low),(34,-5,147,139,hide),(47,-6,154,141,high),
          (66,-13,149,137,hide),(93,-24,133,122,hide),(122,-28,109,108,hide),
          (145,-33,79,81,high),(159,-35,38,43,hide),(161,-33,12,17,low))],
          112,FLESH,smooth=10)
    skull = np.array(m.xyz[first:])
    x,y,z = ((skull-centre)*1000/s).T
    # A cyclops has a single deep orbital vault under its supraorbital arch.
    face = np.clip((x-25)/80,0,1)
    lateral = np.abs(z)
    brow = np.exp(-((y-48)/16)**2)
    socket = np.exp(-((lateral-(0 if cyclops else 71))/(57 if cyclops else 31))**2
                    -((y-(27 if cyclops else 17))/19)**2)
    malar = np.exp(-((lateral-95)/37)**2)
    skull[:,0] += .001*s*face*(9*brow - 9*socket + malar*(
        22*np.exp(-((y+12)/23)**2) - 13*np.exp(-((y+52)/18)**2))
        + 7*np.exp(-((y+44)/19)**2-(z/69)**2))
    # Creases belong to the skin surface and fade away at the temples.
    arch = (76 if cyclops else 46) + .22*lateral
    crease = (y-arch+.004*(lateral-39)**2)
    ridge = (18 if cyclops else 12)*np.exp(-((y-arch+9)/18)**2)
    skull[:,0] += .001*s*face*(ridge+2.6*np.cos(crease*.489)*np.exp(-((crease-22)/23)**2)
        - 4.1*np.exp(-((lateral-12)/6)**2-((y-63)/22)**2))
    # Pinch the bridge and draw the mouth corners down into the masseter.
    # Relief in the original skin follows both sides of each crease.
    furrow = lateral-(54-1.11*(y+36))
    muscle = np.exp(-((y+44)/30)**2)
    skull[:,0] += .001*s*face*(muscle*(7*np.exp(-((furrow-11)/12)**2)
        - 4.8*np.exp(-(furrow/5)**2)) + 6*np.exp(-((lateral-21)/12)**2-((y-53)/23)**2)
        - 3.2*np.exp(-((lateral-8-.11*(y-62))/4)**2-((y-62)/24)**2))
    m.xyz[first:] = list(skull)
    sculpt.patina(m,first,centre,False,s)
    gape = 49 if roar else 11 if troll or m.name.startswith('wolf') else 0
    first = len(m.xyz)
    m.loft(jaw,hide,[(p(x,y-gape+(0 if roar or troll else 10)),d*s*.001,w*s*.001,col) for y,x,d,w,col in (
          (-169,122,28,39,low),(-156,101,68,85,hide),(-133,93,97,113,high),
          (-111,87,108,119,hide),(-94,88,103,114,hide),
          (-84,97,83,104,low),(-82,111,59,86,'502420'))],76,FLESH,smooth=7)
    chin = np.array(m.xyz[first:])
    x,y,z = ((chin-centre)*1000/s).T
    # Corrugator of the chin, labiomental groove and sagging cheek crease.
    relief = np.exp(-((y+gape+119)/27)**2)*(
        4.2*np.exp(-((abs(z)-31)/18)**2)-3.4*np.exp(-(z/10)**2)
        -4.3*np.exp(-((y+gape+111-.003*z*z)/4.3)**2)+1.4*np.cos(16*x*.03+z*.138))
    chin[:,0] += .001*s*relief*np.clip((x-86)/56,0,1)
    m.xyz[first:] = list(chin)
    lump(m,h,p(121,-74-.44*gape),s*v(.062,.019+.013*(gape>0)+.00046*gape,.108),'321516')
    if roar:
        lump(m,jaw,p(141,-130),s*v(.051,.021,.063),'a44c41')
    m.loft(h,hide,[(p(x,y),s*d*.001,s*w*.001,col) for x,y,d,w,col in (
        (125,-74,36,47,low),(133,-66,46,87,low),(134,-56,49,98,hide),
        (133,-44,49,99,high),(121,-24,42,76,hide),(113,-14,22,32,hide))],
        52,FLESH,smooth=6)
    if cyclops:
        eye(m,h,p(143,22),X,.048*s,hide,'935029',0)
        # A continuous heavy brow bridges the eye and the temporal fossae.
        for j in range(3):
            ridge = []
            for t in np.linspace(-1,1,49):
                cave = abs(t)
                x = 157-85*t*t-9*j+2*cos(16*t+j)
                y = 41+13*j+17*cave-15*t*t
                ridge.append((p(x,y,117*t),s*(.026-.0087*j)*(.98-.69*t*t),hide))
            trail(m,h,ridge,FLESH,17,2,X)
    else:
        length = 258 if troll else 209 if goblin else 186
        m.loft(h,hide,[(p(x,y),s*d*.001,s*w*.001,col) for x,y,d,w,col in (
            (length-19,-53,8,15,low),(length-24,-45,24,28,hide),
            (length-33,-35,35,43,high),(length-41,-19,36,39,hide),
            (140,3,28,27,hide),(136,31,21,24,high),(129,59,18,22,hide))],
            22,FLESH,smooth=3)
    for side in SIDES:
        def q(x,y,z):
            return p(x,y,z*side)

        if cyclops:
            ear(m,h,centre,s,side,hide,.077,.037,.049)
            trail(m,h,[(q(x,y,z),s*.001*r,c) for x,y,z,r,c in (
               (120,10,7,9,low),(138,-12,13,16,hide),(153,-29,26,18,high),
               (153,-37,43,13,hide),(139,-32,56,6,low))],FLESH,16,3)
            lump(m,h,q(166,-39,31),s*v(.009,.005,.011),COAL)
        else:
            eye(m,h,q(122,15,68),X+.48*side*Z,(.025 if goblin else .028)*s,hide,'b48d37',.213*side)
            lump(m,h,q(length-51,-33,36),s*v(.029,.018,.021),hide)
            lump(m,h,q(length-35,-42,41),s*v(.014,.007,.012),COAL)
            ear(m,h,centre,s,side,hide,.213 if goblin else .116 if orc or troll else .067,
                .096 if goblin else .073 if orc else .055,.128 if goblin else .082)
            # Frown and cheek pad meet at a soft, oblique hollow under the eye.
            trail(m,h,[(q(x,y,z),s*.001*r,c) for x,y,z,r,c in (
                (143,46,11,11,low),(144,39,35,18,hide),(128,45,68,22,high),
                (98,52,102,18,hide),(64,44,124,7,hide))],FLESH,20,4)
            for i in range(3):
                trail(m,h,[(q(x-2*i,y-6*i,z+3*i),s*.001*r/(1+.43*i),col)
                      for x,y,z,r,col in ((134,4,43,3,low),(124,-3,64,5,hide),
                           (107,0,89,6,high),(85,12,111,3,hide),(57,13,127,1,low))],
                      FLESH,12,3,X)
            trail(m,h,[(q(x,y,z),s*.001*r,col) for x,y,z,r,col in (
                (length-37,-41,25,4,low),(length-42,-37,37,8,hide),
                (length-52,-33,45,8,high),(length-62,-37,52,3,low))],FLESH,12,3)
        # Transversely curved lip line. Animate the lower lip with its tusks.
        for joint,d,col in ((h,1,tint(hide,.69)),(jaw,-1,tint(hide,.81))):
            path = []
            for t in np.linspace(0,1,16):
                arch = 5*sin(t*4.6)-12*t*t
                y = -72+10*d-(gape if d<0 else 0)*(1-t**4)+arch
                pos = q((188 if d>0 else 197)-71*t*t,y,109*t)
                path.append((pos,s*(.0095-.005*t),col))
            trail(m,joint,path,FLESH,16,2,X)
            trail(m,joint,[(a+s*v(.002,-.006*d),r*.39,'683c30') for a,r,_ in path],FLESH,12,2,X)
        for i in range(2):
            trail(m,h,[(q(x-5*i,y-3*i,z+7*i),s*.001*r,col) for x,y,z,r,col in (
                (160,-33,43,3,hide),(159,-41,63,6,high),(151,-52,81,8,hide),
                (136,-64,97,5,hide),(117,-87,102,2,low))],FLESH,12,3)
        for i in range(5):
            t = (i+.49)*.156
            a = q(183-65*t*t,-61-3*t,104*t)
            horn(m,h,a,a+s*v(.005,-.009),a+v(.004,-.019-.005*(i%2))*s,.009*s)
            if roar or troll:
                base = q(184-51*t*t,-93-gape,104*t)
                horn(m,jaw,base,base+s*v(.004,.008),base+s*v(.003,.017),.008*s)
        if orc or m.name.startswith('wolf'):
            horn(m,jaw,q(154,-104-gape,76),q(182,-81-gape,89),
                 q(188,-48-gape*.66,88),s*(.009 if goblin else .015))
        else:
            horn(m,jaw,q(167,-92-gape,64),q(184,-79-gape,71),
                 q(186,-67-gape,73),s*.009)
        if m.name in ('hobgoblin','wolf-raider','orc-berserker','ogre-mage','cyclops-king'):
            for j in range(2):
                m.vane(h,q(117-6*j,-3,98+8*j),q(77-15*j,-67,116+4*j),.009*s,
                       X+side*Z,OCHRE,RUST,FLESH,.75)
        # The lower lid joins the skin in nested folds. Weathered creases
        # fan out from the glabella and fade into the temple.
        for j in range(5):
            path = []
            for t in np.linspace(0,1,14):
                x = 151-79*t*t-2.4*j
                y = (4-22*t+24*t*t if cyclops else 59+23*t)+6*j+3*cos(t*8+j)
                path.append((q(x,y,10+104*t),s*(.0028+.0016*sin(t*3.15)),low if j%2 else hide))
            trail(m,h,path,FLESH,8,1,X)
        if troll:
            # Lichen-like curls frame the long nose of the forest troll.
            for j in range(10):
                a = q(157-j*9,-111+4*j,82+4*j)
                lock(m,jaw,a,a+s*v(-.023,-.163+.043*cos(j),.014*side),s*.013,
                     X+side*Z,'51422f','998569',sin(j*3))
        if orc or troll:
            loop(m,h,q(-6,-47,144),X,Y,.018*s,.026*s,.004*s,BRONZE)


def helm(m, h, c, scale, crown=False):
    base = c+scale*Y*(.109 if crown else .062)
    if not crown:
        m.loft(h,IRON,[(base+y*scale*Y,r*scale,r*.99*scale,col) for y,r,col in (
             (-.007,.145,TAR),(0,.169,STEEL),(.016,.175,IRON),(.029,.17,IRON),
             (.061,.159,'806552'),(.097,.134,IRON),(.12,.092,'6e594b'),
             (.137,.048,IRON),(.14,.011,STEEL))],32,METAL,smooth=3)
        trail(m,h,[(base+scale*v(.169*cos(t),.13*sin(t)),.014*scale,IRON)
                   for t in np.linspace(0,tau*.5,19)],METAL)
        if m.name=='hobgoblin':
            m.loft(h,'694b33',[(base+v(.015,.091),.091,.025),
                       (base+v(-.007,.132),.083,.022,'8f694d'),
                       (base+v(-.045,.17),.058,.014),(base+v(-.081,.19),.021,.009)],12,METAL,smooth=3)
    band(m,h,base+.009*Y,Y,.176*scale,.047*scale,IRON,'916c4c',METAL,32)
    for i in range(19):
        t = i*tau/19
        d = X*cos(t)+Z*sin(t)
        stud(m,h,base+.176*scale*d+.009*Y,d,.009*scale,'ad8763')
        if crown and i%2==0:
            end = base+.204*scale*d+Y*(.146-.035*(i%4))
            m.vane(h,base+.171*scale*d-.023*Y,end,.043,d,'7b5c42',STEEL,METAL,.34)
    if not crown:
        for s in SIDES:
            trail(m,h,[(base+v(.017,0,.151*s)*scale,.018*scale,IRON),
                       (base+v(.046,-.057,.154*s)*scale,.026*scale,'754735'),
                       (base+v(.038,-.163,.126*s)*scale,.021*scale,BOOT)],LEATHER)
            stud(m,h,base+v(.046,-.057,.171*s)*scale,s*Z,.011*scale)


def skull(m, bone, c, size, horns=True):
    """Sun-bleached trophy with flared zygoma, open orbits and nasal notch."""
    m.loft(bone,BONE,[(c+size*v(x,y),size*d,size*w,col) for x,y,d,w,col in (
        (.061,-.099,.028,.022,'896449'),(.058,-.079,.047,.034,LINEN),
        (.032,-.041,.071,.061,BONE),(.009,-.023,.081,.083,LINEN),
        (-.01,.021,.093,.092,BONE),(-.019,.063,.078,.073,IVORY),
        (-.025,.082,.043,.039,BONE))],20,CLOTH,smooth=3)
    for s in SIDES:
        lump(m,bone,c+size*v(.069,.008,.052*s),size*v(.029,.031,.026),COAL,CLOTH)
        lump(m,bone,c+size*v(.092,-.069,.013*s),size*v(.016,.018,.009),TAR,CLOTH)
        trail(m,bone,[(c+size*v(x,y,s*z),r*size,col) for x,y,z,r,col in (
            (.084,.027,.02,.009,LINEN),(.068,.042,.053,.015,IVORY),
            (.029,.022,.089,.012,BONE),(.03,-.015,.083,.009,LINEN),
            (.073,-.026,.061,.008,BONE))],CLOTH,8)
        if horns:
            trail(m,bone,[(c+size*v(x,y,s*z),r*size,col) for x,y,z,r,col in (
                (-.026,.024,.062,.047,TAR),(-.059,.028,.131,.043,'654739'),
                (-.076,.046,.169,.034,'976c43'),(-.087,.098,.189,.026,'a68361'),
                (-.073,.143,.171,.016,BONE),(-.034,.173,.125,.002,IVORY))],CLOTH,16,4,X)


def headdress(m, h, c):
    if m.name=='hobgoblin':
        helm(m,h,c,.91)
        locks(m,h,c-.055*Y,5,.097,.117,TAR,'635042')
    if m.name=='goblin':
        for i in range(-29,30):
            t = i/29
            a = c+v(.019,.121-.066*t*t,.077*t)
            strands(m,h,[a,a+v(-.039,.021,.006*t),a+v(-.104,.026,.014*t),
                    a+v(-.141,.007+.015*cos(i*4),.017*t),
                    a+v(-.202+.039*sin(i*7),-.027+.031*cos(i*3),.038*t)],
                    .0057,Y+t*Z,'493727','806642',2.4*sin(i*2))
    if m.name.startswith('orc'):
        lump(m,h,c+v(-.042,.069),(.088,.054,.083),TAR,FUR)
        lump(m,h,c+v(-.141,.088),(.047,.046,.049),'56382c',FUR)
        for i in range(-17,18):
            t = i/17
            strands(m,h,[c+v(.038,.085-.049*t*t,.069*t),c+v(-.017,.117-.042*t*t,.073*t),
                c+v(-.077,.123-.031*t*t,.058*t),c+v(-.117,.102,.016*t),
                c+v(-.158,.085,.011*t)],.0072,Y+.52*t*Z,'33221b','594334',cos(i*3))
            lock(m,h,c+v(-.081,.074,.042*t),
                 c+v(-.268+.035*sin(i*8),-.142+.076*cos(i*4),.083*t),
                 .017,Y+t*Z,TAR,'5b4135',cos(i*3))
        for s in SIDES:
            for j in range(7):
                a = c+v(.105-.012*j,-.087,.051*s)
                lock(m,h,a,a+v(-.022,-.048-.033*cos(j),.014*s),.009,s*Z,TAR,BOOT)
    if m.name=='ogre-mage':
        skull(m,h,c+v(-.021,.121),1.19)
        for s in SIDES:
            for j in range(18):
                p = c+v(.041-.011*j,.087,.113*s)
                end = p+v(-.083+.083*cos(j*2.7),-.372+.041*cos(j*4),.095*s)
                lock(m,h,p,end,.021,s*Z,TAR,OCHRE if j%4==0 else '673f2c',sin(j*3))
                if j%4==0:
                    band(m,h,p*.57+end*.43,end-p,.022,.032,BONE,BRONZE)
    if m.name=='troll':
        locks(m,h,c,16,.432,.172,'392d21','716249')
        for i in range(-16,17):
            t = i/16
            a = c+v(.006,.111-.072*t*t,.093*t)
            lock(m,h,a,a+v(-.311,-.238+.053*cos(i),.123*t),
                 .024,Y+.68*t*Z,'655440','2c211c',sin(i*4))
        for s in SIDES:
            for i in range(18):
                a = c+v(.023-.012*i,.084,.093*s)
                end = a+v(-.045+.088*sin(i*3),-.437+.071*cos(i*4),.118*s)
                lock(m,h,a,end,.016,s*Z,'655440','2c211c',1.8*cos(i*4))
            for i in range(8):
                a = c+v(.116,-.097,.009*i*s)
                lock(m,h,a,a+v(-.035+.014*cos(i),-.173+.044*sin(i*3),.006*s),
                     .013,X,'625840','a2936c')


def leg(m, thigh, shin, foot, hip, knee, ankle, s, hide, w, boot, paws):
    dark,high = tint(hide,.56),tint(hide,1.22)
    d = hip-knee
    sculpt.muscle(m,thigh,hide,[(knee+t*d+w*x*X,r*w,b*w,col) for t,x,r,b,col in (
         (-.18,0,.33,.41,dark),(-.09,-.02,.593,.59,hide),(.06,.018,.73,.68,hide),
         (.18,.04,.74,.72,high),(.32,.08,.91,.85,hide),(.48,.04,1.03,.96,hide),
         (.72,0,1.1,1.01,hide),(.91,0,1.09,.98,dark),(1.19,0,.69,.65,dark))],
         'thigh',Y,X)
    for side in SIDES:
        trail(m,thigh,[(knee+t*d+w*v(x,0,z*side),w*r,col) for t,x,z,r,col in (
            (.12,.54,.27,.11,dark),(.32,.56,.47,.29,hide),
            (.53,.57,.53,.36,high),(.72,.49,.59,.35,hide),
            (.96,.42,.49,.19,dark))],FLESH,12)
    patella = blend(thigh,shin,.43)
    lump(m,patella,knee+w*.517*X,w*v(.329,.467,.423),hide)
    d = knee-ankle
    sculpt.muscle(m,shin,hide,[(ankle+t*d-w*x*X,r*w,b*w,col) for t,x,r,b,col in (
          (-.17,0,.41,.42,BOOT if boot else dark),(0,.05,.54,.53,hide),
          (.16,.13,.51,.47,hide),(.32,.2,.56,.52,hide),(.51,.22,.71,.67,hide),
          (.68,.21,.78,.71,high),(.81,.17,.71,.63,hide),(.93,.08,.62,.56,dark),
          (1.07,0,.63,.61,hide))],'calf',Y,X)
    if boot:
        m.loft(shin,BOOT,[(ankle+t*d-w*x*X,r*w,b*w,col) for t,x,r,b,col in (
            (-.13,0,.69,.64,BOOT),(.11,.03,.69,.57,'75513d'),(.21,.12,.65,.62,TAR),
            (.34,.14,.76,.71,BOOT),(.51,.19,.81,.76,BELT),(.7,.19,.89,.83,BOOT),
            (.81,.16,.84,.83,TAR),(.86,.12,.89,.85,BELT))],24,LEATHER,smooth=3)
        for j in range(4):
            t = .111+j*.22
            band(m,shin,ankle+t*d-w*t*.21*X,d,w*(.77+.066*j),.027,'714833','a67c59')
        m.loft(foot,BOOT,[(ankle+v(x,y),a,w*b,col) for x,y,a,b,col in (
            (.047,-.069,.129,.754,TAR),(.047,-.065,.134,.817,'634231'),
            (.047,-.055,.132,.817,'76563b'),(.049,-.051,.13,.798,'2d211b'),
            (.052,-.038,.133,.803,'765340'),(.055,-.019,.122,.78,BOOT),
            (.032,.001,.097,.737,'6f4a35'),(.003,.021,.069,.621,BOOT))],26,LEATHER,smooth=2)
        for i in range(13):
            t = (i-6)*.226
            a = ankle+v(.048+.133*cos(t),-.052,.081*sin(t))
            m.tube(foot,CORD,a,a+v(-.005,0,.008),.002,n=5,finish=LEATHER)
        return
    if m.name in ('ogre','ogre-mage','goblin','hobgoblin'):
        for i in range(6):
            t = .061+i*.106
            axis = d+.053*sin(i*4)*Z+.044*cos(i*3)*X
            band(m,shin,ankle+t*d-.238*t*w*X,axis,(.667+.053*i)*w,.027,
                 '76523f' if i%3 else CORD,'9f805f')
        pelt(m,shin,ankle+.673*d,.78*w,.74*w,.058,9,BOOT,'79513a',.017)
    else:
        trail(m,shin,[(ankle+t*d+w*v(x,0,.23*s),r*w,hide)
              for t,x,r in ((.02,.37,.09),(.42,.39,.11),(.65,.46,.12),(.93,.45,.05))],FLESH)
    m.loft(foot,hide,[(ankle+v(x,y),a,b*w,col) for x,y,a,b,col in (
         (.041,-.069,.106,.66,dark),(.045,-.061,.115,.79,dark),
         (.046,-.044,.118,.838,hide),(.043,-.021,.107,.743,high),
         (.019,.002,.083,.609,hide),(-.002,.021,.048,.464,hide))],24,FLESH,smooth=3)
    count = 4 if paws else 5
    for i in range(count):
        u = (i-(count-1)*.5)*s
        a = ankle+v(.091,-.033 if paws else -.04,w*u*.298)
        b = a+v(.064-.007*i,.008,.009*u)
        c = b+v(.029,-.016,.005*u)
        r = w*(.233 if paws else .19)*(1-.042*i)
        trail(m,foot,[(a,.99*r,hide),(.45*a+.55*b,.934*r,hide),
                      (b,r,high),(c,.91*r,hide),(c+.009*X,.57*r,dark)],FLESH,12)
        if paws:
            horn(m,foot,c+Y*.006,c+v(.037,.013),c+v(.066,-.018),r*.81,
                 '74543a',COAL)
        else:
            lump(m,foot,c+v(.006,.012),v(.014,.007,.76*r),'a48a61',CLOTH,10)


def kilt(m, radius):
    cyclops = m.name.startswith('cyclops')
    orc = m.name.startswith('orc')
    rag = m.name in ('ogre','ogre-mage','troll')
    n = 104
    start = len(m.xyz)
    for k,(t,d,col) in enumerate(((.22,-.019,TAR),(0,-.013,BOOT),(0,0,'865a3d'),
            (.025,.001,'a1744f'),(.053,.002,'634331'),(.22,.003,'614531'),
            (.49,.002,'66452e'),(.68,.002,'785537'),(.92,.001,'674631'),(1,0,TAR))):
        for i in range(n):
            a = i*tau/n
            hem = .286+.066*abs(sin(a))+.027*sin(a*7)+.018*cos(a*14)+.015*(i%3)
            if cyclops:
                hem += .113*abs(sin(a))
            wrinkle = .013*sin(a*12+t*.91)+.007*cos(a*19)
            r = (.041+wrinkle)*(1-t)+d
            p = v(-.023+(.162+r)*cos(a),hem*(1-t)+.55*t,-(radius+r)*sin(a))
            m.point(0,p,tint(col,.62) if wrinkle<-.011 else col,LEATHER)
        if k:
            m.join(start+n*(k-1),n)
    for i in range(20):
        a = i*tau/20
        normal = v(cos(a),0,sin(a))
        if cyclops and abs(normal[2])>.44:
            continue
        p = v(-.018+.156*cos(a),.535,radius*sin(a))
        q = p+v(.062*cos(a),-.236+.063*sin(i*4),.071*sin(a))
        m.vane(0,p,q,.041,normal,'785437','926746' if i%3 else BOOT,LEATHER,.732)
        for j in range(3):
            b = .84*q+.16*p
            m.vane(0,b,q+v(.014*sin(j*4),-.017*j,.012*cos(j)),.008,
                   normal,'674431',CORD,LEATHER,.63)
    if rag:
        pelt(m,0,v(-.013,.55),.166,radius,.179,21,TAR,'846249',.061)
    m.loft(0,BOOT,[(v(-.011,h),r,radius+x,col) for h,r,x,col in (
        (.498,.166,.019,BOOT),(.505,.181,.028,'9c714e'),(.514,.181,.027,BOOT),
        (.549,.181,.026,'745038'),(.557,.178,.028,'9b7955'),(.564,.164,.019,TAR))],
        44,LEATHER,smooth=2)
    if cyclops or rag:
        for i in range(3):
            loop(m,0,v(-.011,.51+i*.019),X,Z,.186,radius+.031,.012,
                 '816044' if i%2 else 'b28b62',LEATHER,40)
        for s in SIDES:
            trail(m,0,[(v(.18,.536),.014,CORD),(v(.201,.489,.021*s),.011,'805931'),
                  (v(.233,.332+s*.031,.035*s),.009,CORD)],LEATHER)
    else:
        loop(m,0,v(.177,.529),Y,Z,.043,.054,.009,'976b45')
        m.tube(0,BRONZE,v(.18,.53,-.01),v(.18,.53,.049),.007,n=8,finish=METAL)
        for i in range(14):
            a = (i+1)*tau/15
            p = v(-.011+.182*cos(a),.53,(radius+.024)*sin(a))
            stud(m,0,p,v(cos(a),0,sin(a)),.009,IRON)
    if orc or m.name=='ogre-mage':
        m.vane(0,v(.159,.523),v(.256,.154,-.041),.099,X,
               'be8b59','99704e',LEATHER,.353)
        for i in range(2):
            m.vane(0,v(.193,.434-.054*i,.078),v(.244,.312-.054*i,-.064),
                   .017,X,OCHRE,'b53923',LEATHER,.63)
        for i in range(4):
            p = v(.167,.524,.071+.029*i)
            horn(m,0,p,p+v(.031,-.052),p+v(.042,-.109+.043*sin(i*3)),.019)
    for s in SIDES:
        m.vane(0,v(-.012,.536,radius*s),v(-.097,.31,(radius+.069)*s),
               .041,s*Z,BLUE,BLUE,TEAM,.45)


def plate(m, joint, p, scale, s, layers=3, iron=False):
    """Lapped rawhide or blackened metal, rolled edges, peened rivets."""
    col,trim,mat = ('5a5350','987050',METAL) if iron else ('61422f','966747',LEATHER)
    for i in range(layers):
        a = p+scale*v(-.004*i,-.041*i,.037*s*i)
        r = scale*(1-.056*i)
        start = len(m.xyz)
        m.loft(joint,col,[(a+r*v(0,y),r*d,r*w,c) for y,d,w,c in (
            (-.051,.119,.108,TAR),(-.048,.143,.132,TAR),(-.044,.146,.133,trim),
            (-.039,.146,.133,trim),(-.035,.142,.13,tint(col,.69)),
            (-.029,.141,.129,col),(-.016,.136,.123,col),(.025,.122,.114,col),
            (.053,.097,.097,tint(col,1.11)),(.074,.065,.067,col),
            (.08,.039,.042,col),(.082,.008,.01,col))],40,mat,smooth=2)
        # A downward sweeping outer skirt leaves the armpit free. Distinct
        # scallops on the piece nearest the elbow cover the fastening holes.
        def drop(t):
            return .029*cos(t)+.008*cos(t*5+i)+.006*sin(t*7)
        for j,q in enumerate(m.xyz[start:]):
            t = tau*j/40
            q[1] -= drop(s*t+tau*.25)*r*(1-(j//40)/22)
        for j,t in enumerate(np.linspace(-1.61,1.61,11)):
            normal = v(sin(t),0,s*cos(t))
            q = a+r*v(.138*sin(t),-.022-.72*drop(t),.127*s*cos(t))
            stud(m,joint,q,normal,.0067*r,BRONZE if iron else 'a07852')
            if not iron:
                # Blanket stitching across the cut edge.
                for u in (-.06,.06):
                    e = a+r*v(.146*sin(t+u),-.043-.866*drop(t+u),.133*s*cos(t+u))
                    m.tube(joint,CORD,e-.007*r*Y,e+.01*r*Y,.00195*r,n=5,finish=LEATHER)
        if i==0:
            for t in (-.86,0,.86):
                normal = v(sin(t),0,s*cos(t))
                trail(m,joint,[(a+r*(d*normal+y*Y),r*w,trim) for d,y,w in (
                    (.017,.081,.002),(.071,.064,.004),(.106,.037,.005),
                    (.124,.004,.004),(.129,-.018,.002))],mat,8,2,Y)


def chest(m, spine, hide, w, gob, gnoll, fat):
    name = m.name
    troll = name=='troll'
    cyclops = name.startswith('cyclops')
    mage = name=='ogre-mage'
    raid = name=='orc-berserker'
    clad = gob or gnoll
    base = '755237' if clad else hide
    low,high = tint(base,.64),tint(base,1.139)
    # Continuous belly from pelvis to sternum. Weight the lower half across
    # the spine joint, with the grafted pectorals following its upper half.
    rows = [(.464,-.016,.147,.92,low),(.512,-.008,.161,.93,base),
            (.569,.002,.186 if fat else .145,.849,base),
            (.611,.009,.21 if fat else .135,.826,high),
            (.658,.011,.221 if fat else .131,.879,base),
            (.71,.008,.214 if fat else .133,.944,base),
            (.774,-.006,.195 if fat else .73*w,1.03,base),
            (.832,-.019,.854*w,1.128,base),(.902,-.035,.836*w,1.146,base),
            (.944,-.026,.769*w,1.018,high),(.991,-.004,.613*w,.77,base),
            (1.024,.033,.104,.53,low),(1.05,.075,.081,.423,low)]
    start = len(m.xyz)
    sculpt.muscle(m,spine,base,[(v(x,y),d,r*w,col) for y,x,d,r,col in rows],
                  'trunk',leather=clad)
    for i in range(start,len(m.xyz)):
        t = min(1.,max(0.,(m.xyz[i][1]-.51)/.178))
        m.bones[i] = (0,spine,0,0)
        m.weights[i] = (1-t,t,0,0)
    if clad:
        for i in range(5):
            p = v(.128,.763+.044*i)
            for s in SIDES:
                trail(m,spine,[(p+v(-.014,.016,.051*s),.007,BOOT),
                          (p+v(.004,0,.002*s),.008,CORD),
                          (p+v(-.016,-.016,-.051*s),.006,'ad8257')],LEATHER,7)
        for s in SIDES:
            path = [(v(.125-.008*sin(i*3),.562+.045*i,s*(.021+.007*i)),.013,
                     '9c7450' if i%2 else '745235') for i in range(10)]
            trail(m,spine,path,LEATHER)
        plate(m,spine,v(.002,.915,w),.81 if gob else .976,1,
              3 if gnoll or name=='hobgoblin' else 1)
        if gnoll:
            for j in range(3):
                for i in range(16):
                    p = v(-.104-.052*j+.019*sin(i),.723+.019*i,.041*sin(i*4))
                    lock(m,spine,p,p+v(-.161+.023*sin(i*4),.072,.081*sin(i)),
                         .023,-X,hide,'412d20')
        return
    for s in SIDES:
        # Rounded clavicle and trapezius, then rib cage, serratus, pectorals.
        trail(m,spine,[(v(-.011,1.008,.04*s),.083,hide),
                        (v(-.048,.942,.67*w*s),.448*w,high),
                        (v(-.021,.886,1.06*w*s),.359*w,hide)],FLESH,16,3,X)
        m.loft(spine,base,[(v(w*x,y,w*z*s),w*r,w*b,col) for y,x,z,r,b,col in (
             (.751,.526,.42,.217,.227,low),(.766,.577,.423,.283,.448,base),
             (.806,.556,.475,.387,.508,high),(.865,.498,.537,.398,.543,base),
             (.909,.389,.576,.329,.531,base),(.943,.277,.623,.173,.404,low))],
             24,FLESH,smooth=3)
        trail(m,spine,[(v(.119,.929,.028*s),.008,low),
             (v(w*.604,.935,.349*w*s),.018,high),
             (v(w*.484,.938,.759*w*s),.024,base),(v(.031,.908,w*s),.013,low)],FLESH)
        for j in range(3):
            p = v(.153 if fat else .117,.736-j*.061,.228*w*s)
            if not fat:
                lump(m,spine,p,v(.201*w,.054,.238*w),base)
            a = v(.546*w,.762-.046*j,.584*w*s)
            trail(m,spine,[(a,.012,base),(a+v(-.017,-.036,.031*s),.029,high),
                           (a+v(-.043,-.063,.059*s),.008,low)],FLESH)
        if name=='cyclops-king' or raid:
            for i in range(2):
                start = v(.724*w,.936-i*.041,.868*w*s)
                mid = v(.919*w,.853-i*.039,.471*w*s)
                end = v(.834*w,.79-i*.034,.037*w*s)
                trail(m,spine,[(start,.007,OCHRE),(mid,.013,'9d3927'),(end,.004,OCHRE)],FLESH)
        if troll or mage or raid:
            normal = X+.23*s*Z
            for i in range(3):
                a = v(.854*w,.9-i*.015,(.687*w+i*.016)*s)
                m.vane(spine,a,a+v(.033,-.124,-.086*s),.013,normal,
                       'b0946d' if troll else OCHRE,RUST,FLESH,.45)
    if fat:
        for s in SIDES:
            trail(m,spine,[(v(.229,.618,.024*s),.004,low),
                  (v(.212,.609,.085*s),.008,base),(v(.179,.62,.148*s),.004,low)],FLESH)
        lump(m,spine,v(.231,.645),(.005,.011,.009),low)
    if name in ('ogre','cyclops','orc','troll'):
        for s in SIDES if name=='orc' else (1,):
            path = [v(-.164,.791,.59*w*s),v(-.156,.932,.65*w*s),
                    v(-.055,1.019,.77*w*s),v(.071,.995,.751*w*s),
                    v(.178 if fat or cyclops else .151,.902,.689*w*s),
                    v(.227 if fat or cyclops else .184,.824,.426*w*s),
                    v(.218 if fat else .172,.757,.135*w*s),
                    v(.231 if fat else .163,.657,-.214*w*s),
                    v(.179 if fat else .131,.546,-.51*w*s)]
            trail(m,spine,[(p,.031 if i<5 else .026,'6e442c' if i%2 else '5e3926')
                           for i,p in enumerate(path)],LEATHER,14,3)
            for p in path[3:-1]:
                stud(m,spine,p+v(.027,0),X,.009,'956641')
            for d in SIDES:
                trail(m,spine,[(p+v(.021,0,.019*d),.005,'96704e') for p in path[2:]],
                      LEATHER,7,2)
    if name=='orc':
        plate(m,spine,v(.001,.94,w),.89,1,2)
        loop(m,spine,v(.199,.761),Y,Z,.044,.044,.009,'97795a')
    if mage or raid:
        for i in range(-5,6):
            p = v(.98*w-.003*i*i,.832+.004*i*i,.037*i)
            horn(m,spine,p,p+v(.016,-.028),p+v(.023,-.081+.008*abs(i)),.014)
        if mage:
            skull(m,0,v(.193,.514,.064),.83,False)
            pelt(m,spine,v(-.037,.988),.111,.221,.208,19,'785032',TAR,.093)
            for s in SIDES:
                p = v(.234,.693)
                for i in (-1,1):
                    trail(m,spine,[(p+v(-.021,.071*i,.082*s),.005,OCHRE),
                          (p+v(.001,0),.008,'ad3821'),
                          (p+v(-.03,-.078*i,.104*s),.005,OCHRE)],FLESH)
    if troll:
        for j in range(3):
            for i in range(-11,12):
                p = v(-.103-.055*j,.989-.117*j,.019*i)
                lock(m,spine,p,p+v(-.137,-.22+.031*sin(4*i+j),.016*i),
                     .027,-X+.12*i*Z,'858346','4a442c',.66*sin(i))


def nail(m, bone, joint, tip, outward, w, hide):
    """Convex keratin plate inset in the last phalanx with a pale free edge."""
    d = unit(tip-joint)
    n = unit(outward-d*(outward@d))
    start = joint + .121*w*n
    m.loft(bone,hide,[(start+w*(t*d+z*n),w*r,w*thickness,c) for t,z,r,thickness,c in (
        (-.088,.009,.056,.031,tint(hide,.79)),(-.047,.031,.089,.033,'937454'),
        (.032,.042,.101,.031,'b49c74'),(.112,.034,.093,.028,'baa47e'),
        (.151,.023,.084,.023,'cfb58c'),(.174,.012,.06,.012,BONE))],
        14,FLESH,d,np.cross(n,d),smooth=2)


def grip(m, wrist, hand, axis, s, hide, w, radius, free=False):
    """Orient the knuckles around the held haft, fingers closing on its far side."""
    axis = unit(axis)
    normal = s*unit(Z-(axis@Z)*axis)
    outward = unit(np.cross(axis,normal))*s
    high,low = tint(hide,1.34),tint(hide,.54)
    radius = radius+w*.176
    m.loft(wrist,hide,[(hand+w*y*axis+normal*radius*.71,r*w,d*w,col)
                     for y,r,d,col in ((-.86,.26,.27,low),(-.69,.42,.483,hide),
                        (-.36,.448,.62,hide),(.06,.497,.718,high),(.57,.376,.586,hide),
                        (.781,.24,.373,low))],20,FLESH,axis,normal,smooth=3)
    for i in range(4):
        base = hand+(i-1.5)*.391*w*axis
        path = []
        for j,(t,r,col) in enumerate(((-.687,.201,hide),(.04,.236,high),(.42,.202,hide),
                                    (.904,.219,high),(1.223,.188,low),(1.62,.182,hide),
                                    (2.03,.185,high),(2.32,.161,low),(2.68,.145,hide),
                                    (2.98,.088,hide))):
            a = t+(.158 if i in (1,2) else -.071)+.019*j*sin(i*3)
            p = base+radius*(normal*cos(a)+outward*sin(a))-.013*j*w*axis
            if free:
                curl = (.224,.106,.08,.173)[i]
                p = (base + w*(.37*cos(t*.81)*normal+
                     (.51*sin(t*.71)-.021*j)*outward-.028*j*Y+curl*j*.091*normal))
            path.append((p,w*r*(.91 if i==0 else .981),col))
        trail(m,wrist,path,FLESH,14,3,axis)
        nail(m,wrist,path[-2][0],path[-1][0],-normal+.54*outward,w,hide)
        # Two skin rolls over each flexed finger joint continue into the
        # extensor tendon on the back of the hand.
        for j in (1,3,6):
            point,r,_ = path[j]
            tangent = unit(path[j+1][0]-path[j-1][0])
            outside = unit(np.cross(tangent,axis))*s
            for k in (-1,1):
                q = point+outside*r*.947+k*.033*w*tangent
                trail(m,wrist,[(q-.106*w*axis-.029*w*outside,w*.009,hide),
                             (q,w*.021,high),(q+.084*w*axis-.014*w*outside,w*.012,hide)],
                      FLESH,7,2,outside)
        trail(m,wrist,[(hand-.63*w*outward+.51*w*normal,.046*w,low),
              (base+.81*radius*normal-.23*w*outward,.112*w,hide),
              (path[1][0]+normal*.19*w,.072*w,high)],FLESH,8,2,axis)
    thumb = [(hand+.47*w*normal-.44*w*outward,.368*w,hide),
                 (hand+.69*w*axis+.365*w*normal-.37*w*outward,.301*w,high),
                 (hand+.81*w*axis-radius*outward,.262*w,hide),
                 (hand+.53*w*axis-radius*(.81*outward+.72*normal),.223*w,high),
                 (hand+.26*w*axis-radius*(.47*outward+normal),.195*w,hide),
                 (hand+.12*w*axis-radius*normal,.129*w,low)]
    trail(m,wrist,thumb,FLESH,16,4,normal)
    nail(m,wrist,thumb[-2][0]-.071*w*normal,thumb[-1][0],-normal,1.14*w,hide)


def arm(m, upper, lower, wrist, a, elbow, hand, s, hide, w, bracer):
    name = m.name
    # Narrow the limb envelopes around the original shoulder, elbow and
    # grip centres. Leave the stone-throwing hand broad enough to carry its load.
    w *= {'troll':.822,'ogre':.883,'ogre-mage':.85,'gnoll':.811,
          'centaur':.817,'centaur-warchief':.861,'orc-berserker':.947}.get(name,.901)
    high,low = tint(hide,1.14),tint(hide,.73)
    d = elbow-a
    joint = blend(upper,lower,.45)
    sculpt.muscle(m,upper,hide,[(a+d*t+X*w*x,r*w,b*w,col) for t,x,r,b,col in (
        (-.301,0,.41,.42,low),(-.246,0,.853,.85,hide),(-.096,0,1.19,1.226,high),
        (.031,0,1.291,1.27,hide),(.217,.04,1.19,1.137,hide),(.36,.085,1.1,1.034,low),
        (.537,.136,1.22,1.02,high),(.682,.077,1.078,.923,hide),
        (.816,.012,.843,.831,low),(.95,0,.761,.73,hide),(1.069,0,.48,.456,low))],
        'biceps',d,X)
    # Deltoid, inner biceps and triceps curve into a narrow elbow.
    for side in SIDES:
        trail(m,upper,[(a+t*d+w*v(x*side,0,z*s),w*r,col) for t,x,z,r,col in (
            (.136,.571,.311,.291,hide),(.285,.593,.393,.507,high),
            (.449,.594,.431,.575,hide),(.584,.62,.407,.576,high),
            (.737,.527,.311,.439,hide),(.924,.473,.204,.155,low))],FLESH,12,3)
    lump(m,joint,elbow,w*v(.862,.8,.82),hide)
    d = hand-elbow
    axis = unit(d)
    sculpt.muscle(m,lower,hide,[(elbow+d*t,r*w,b*w,col) for t,r,b,col in (
        (-.111,.537,.6,low),(.003,.866,.856,hide),(.141,1.097,1.029,hide),
        (.272,1.119,1.143,high),(.431,.983,1.063,hide),(.594,.805,.89,low),
        (.755,.681,.736,hide),(.911,.614,.636,hide),(1.083,.494,.524,hide))],
        'forearm',d,Z)
    norm = s*unit(Z-(axis@Z)*axis)
    across = unit(np.cross(axis,norm))
    for j in (-1,0,1):
        trail(m,lower,[(elbow+t*d+w*(z*norm+u*across*j),r*w,col)
                for t,z,u,r,col in ((.079,.749,.306,.109,low),(.228,.897,.389,.217,high),
                    (.382,.859,.378,.181,hide),(.59,.689,.271,.129,hide),
                    (.77,.611,.216,.107,high),(.936,.531,.207,.063,hide))],FLESH,10)
    if bracer or name in ('ogre','ogre-mage','orc-berserker','wolf-rider'):
        count = 5 if name!='gnoll' else 4
        for i in range(count):
            t = .328+i*.123
            r = (1.184-.096*i)*w
            iron = name in ('cyclops-king','wolf-raider')
            band(m,lower,elbow+t*d,axis,r,.139*np.linalg.norm(d),
                 IRON if iron else '64402b' if i%2 else '704d37','916a4b',METAL if iron else LEATHER)
            if i%2==0:
                for j in range(7):
                    q = j*tau/7
                    normal = norm*cos(q)+across*sin(q)
                    stud(m,lower,elbow+t*d+normal*r,normal,.086*w,BRONZE if iron else IRON)
        # A backing strip and two rows of crossed lashings join all bands.
        def strap(t, angle):
            return elbow+t*d+w*(1.459-.783*t)*(norm*cos(angle)+across*sin(angle))
        for angle in (-.239,.239):
            trail(m,lower,[(strap(t,angle),w*.071,'a67c58') for t in np.linspace(.283,.856,8)],
                  LEATHER,7,1,axis)
        for j in range(4):
            t = .293+.126*j
            for sign in SIDES:
                start = strap(t,.21*sign)
                end = strap(t+.106,-.21*sign)
                trail(m,lower,[(start,.036*w,TAR),(.5*(start+end)+.059*w*norm,.044*w,CORD),
                               (end,.038*w,'8b6744')],LEATHER,7,2,axis)
    if name in ('hobgoblin','orc-berserker','ogre-mage','troll'):
        for i in range(3):
            p = a+(.11+.059*i)*(elbow-a)+w*(1.15*s*Z+.52*X)
            q = p+v(.019,-.094,-.028*s)
            m.vane(upper,p,q,.013,X+s*Z,
                   OCHRE if name!='troll' else 'ba9b7e',RUST,FLESH,.45)
    if name.endswith('behemoth'):
        lump(m,wrist,hand,w*v(1.134,.869,1.127),hide)
        return
    raising = name.startswith('cyclops') and (name.endswith('king') or s<0)
    opened = name=='gnoll' and s>0 or name.startswith('cyclops')
    if opened:
        up = 1 if raising else -1
        lump(m,wrist,hand,w*v(.951,.818,.721),hide)
        for i in range(4):
            p = hand+w*v(.366*(i-1.5),up*.299,s*.43)
            finger = [(p+w*v(.031*i,y*up*(.86 if i in (0,3) else 1),z*s),r*w,col) for y,z,r,col in (
                 (0,0,.24,hide),(.36,.19,.246,high),(.69,.24,.199,hide),
                 (1.02,.16,.188,high),(1.32,-.03,.166,hide),(1.48,-.41,.117,low))]
            trail(m,wrist,finger,FLESH,16,4)
            nail(m,wrist,finger[-2][0],finger[-1][0],Y*up,w,hide)
            trail(m,wrist,[(hand+w*v(-.07,0,.53*s),.16*w,hide),
                (p+w*v(.014*i,.094*up,.165*s),.131*w,high),
                (finger[1][0]+.139*w*s*Z,.103*w,hide),
                (finger[2][0]+.15*w*s*Z,.06*w,high)],FLESH,12,3)
            if name=='gnoll':
                horn(m,wrist,p+w*v(0,-1.19,-.02*s),p+w*v(0,-1.44,-.26*s),
                     p+w*v(0,-1.59,-.76*s),w*.149,BOOT,COAL)
        trail(m,wrist,[(hand+w*v(.54,0,-.31*s),w*.362,hide),
             (hand+w*v(.853,.45*up,-.64*s),w*.306,high),
             (hand+w*v(.761,.82*up,-.83*s),w*.204,hide)],FLESH)
        return
    axes = {'goblin':v(.08,1),'hobgoblin':v(.53,1),'orc':v(.96,-.31),
            'orc-berserker':v(.82,.57),'ogre':v(-1,.24,-.24),'ogre-mage':v(.09,1),
            'troll':v(.51,.84),'gnoll':v(.53,1),'wolf-rider':v(.99,.08),
            'wolf-raider':v(.99,.08),'centaur':v(sin(.48),cos(.48)),
            'centaur-warchief':v(1,-.063)}
    armed = s==-1 if name!='centaur-warchief' else s==1
    armed = armed or name=='orc-berserker'
    haft = .054 if name in ('ogre','troll') else .019 if name=='centaur-warchief' else .028
    grip(m,wrist,hand,axes[name] if armed else Y,s,hide,w,haft if armed else w*.234,not armed)


def blade(m, joint, p, axis, edge, rows, width, colour):
    """Forged plate with a fuller and two distinct grind bevels."""
    normal = unit(np.cross(axis,edge))
    start = len(m.xyz)
    row = ((.018,.32,STEEL),(.091,.98,colour),(.179,.97,IRON),
           (.215,.74,'564337'),(.266,.739,IRON),(.311,1,colour),(.49,1.03,colour),
           (.765,.88,colour),(.816,.84,IRON),(.832,.83,STEEL),(.965,.238,STEEL))
    section = [(0,0,STEEL)]+[(u,-r,c) for u,r,c in row]+[(1,0,PALE)]+list(reversed(row))
    n = len(section)
    stations = np.linspace(rows[0][0],rows[-1][0],67)
    xs,backs,edges = np.array(rows).T
    for i,t in enumerate(np.unique(np.concatenate([xs,stations]))):
        b,a = np.interp(t,xs,backs),np.interp(t,xs,edges)
        loss = .054 if i%19==8 else .025 if i%17==2 else .006*abs(sin(i*3))
        for u,w,col in section:
            wear = .037*cos(i*3.1+u*12)*sin(u*tau)
            depth = min(width,(a-b)*.397)
            pt = p+t*axis+edge*(b+(a-b)*(u-loss*u**24))+normal*depth*w*(1+wear)
            m.point(joint,pt,col,METAL)
        if i:
            m.join(start+n*(i-1),n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])


def weapon(m, joint, hand, axis, head, butt, kind, s):
    edge = unit(np.cross(axis,Z))
    side = unit(np.cross(edge,axis))
    thick = kind=='tree'
    r = .035 if thick else .024
    m.tube(joint,'775136',butt,head,r,.106 if thick else r,16,6)
    band(m,joint,butt,axis,r*1.14,.043,IRON,'9c7348',METAL)
    for i in range(10):
        p = hand+(.021*i-.117)*axis
        band(m,joint,p,axis,r*(1.17 if not thick else 1.59),.022,BOOT,'875533',n=14)
    if kind in ('spear','axe','staff','tree','club'):
        for i in range(4):
            p = head-axis*(.044+i*.027)
            band(m,joint,p,axis,.037 if not thick else .113,.027,
                 '74502e' if i%2 else 'b38958',CORD)
    if kind=='spear':
        blade(m,joint,head,axis,edge,[(-.051,-.017,.017),(.016,-.048,.048),
             (.053,-.046,.046),(.146,-.022,.022),(.208,-.001,.001)],.014,'897765')
        trail(m,joint,[(head+.019*side,.011,IRON),(head+.09*axis+.011*side,.009,STEEL),
                       (head+.196*axis,.002,IRON)],METAL)
    elif kind=='staff':
        skull(m,joint,head,1.046)
        for t in range(5):
            p = head-axis*(.15+.221*t)
            band(m,joint,p,axis,.039,.037,'7d5634',CORD)
            for i in range(3):
                q = p+v(-.073,-.123,.042*(i-1))
                lock(m,joint,p,q,.018,Z,OCHRE if i%2 else BOOT,LINEN)
                horn(m,joint,p,p+v(.025,-.051,.022),p+v(.018,-.121,.029*i),.012)
    elif kind=='tree':
        sculpt.wood(m,joint,hand,head,axis,edge,side)
        for i in range(20):
            t = i*tau/20
            d = edge*cos(t)+side*sin(t)
            p = hand+.121*axis+d*.054
            tip = head+(.003+.023*sin(3*i))*axis+.092*d
            trail(m,joint,[(p,.009,'70432b'),(.67*p+.33*tip+.005*d,.021,'5e3926'),
                        (.33*p+.67*tip+.011*d,.029,'70462e'),
                        (tip,.009,'986437')],6,9,2)
            if i%5==1:
                a = head-.197*axis+d*.05
                trail(m,joint,[(a,.054,'704327'),(a+d*.097+axis*.058,.049,'67402c'),
                      (a+d*.148+axis*.096,.027,'a77853')],6)
    elif kind in ('club','flail'):
        if kind=='flail':
            joint = m.bone('Censer',joint,head,s)
            for i in range(8):
                loop(m,joint,head+v(.007*i,-.047*i),Y,X if i%2 else Z,
                     .035,.022,.008,IRON)
            head = head+v(.056,-.391)
            lump(m,joint,head,(.103,.106,.102),IRON,METAL,24)
            band(m,joint,head,Y,.108,.028,DARK,STEEL,METAL)
        else:
            m.loft(joint,BOOT,[(head+axis*t,d,d,col) for t,d,col in (
                 (-.161,.043,'473323'),(-.116,.061,BELT),(-.063,.079,BOOT),
                 (.029,.093,IRON),(.087,.091,IRON),(.125,.076,'715036'),
                 (.148,.039,TAR))],18,METAL,axis,Z,.067,3)
            for t in (-.033,.068):
                band(m,joint,head+t*axis,axis,.099,.037,IRON,'9c7951',METAL)
        for i in range(17):
            t = i*2.399963
            y = (i-8)/9
            normal = (edge*cos(t)+side*sin(t))*(1-y*y)**.5+y*axis
            p = head+normal*(.097 if kind=='flail' else .084)
            m.tube(joint,IRON,p-.018*normal,p+.012*normal,.031,.023,12,METAL)
            m.spike(joint,'978776',p,p+.071*normal,.024,METAL,8)
    elif kind=='axe':
        band(m,joint,head,axis,.047,.155,IRON,'92674c',METAL)
        blade(m,joint,head,axis,edge,[(-.187,.129,.135),(-.143,.087,.154),
              (-.098,.041,.171),(-.043,0,.183),(.032,-.011,.189),
              (.089,.028,.169),(.141,.056,.145),(.184,.117,.123)],.026,'827669')
        blade(m,joint,head,axis,-edge,[(-.087,.076,.081),(-.054,.004,.098),
              (0,-.013,.106),(.052,-.007,.102),(.11,.076,.081)],.023,'827669')
        for d in SIDES:
            stud(m,joint,head+.045*d*side,d*side,.021,'937050')
            for i in range(-2,3):
                stud(m,joint,head+i*.034*axis+.064*edge+.022*d*side,d*side,.008)
    else:
        cleaver = kind=='cleaver'
        r = 1. if kind=='scimitar' else .9
        band(m,joint,head,axis,.056,.046,IRON,'896446',METAL)
        if cleaver:
            blade(m,joint,head,axis,edge,[(0,-.041,.053),(.046,-.061,.108),
                  (.287,-.061,.119),(.369,-.058,.113),(.374,-.049,.101)],.021,'847268')
            for d in SIDES:
                stud(m,joint,head+.324*axis-.029*edge+.017*d*Z,d*Z,.014,TAR)
        else:
            blade(m,joint,head,axis,edge,[(r*t,b,a) for t,b,a in (
                (0,-.035,.035),(.064,-.048,.049),(.344,-.048,.048),
                (.459,-.051,.041),(.523,-.073,.021),(.566,-.124,-.026),
                (.61,-.112,-.084),(.689,-.147,-.144))],.016,'988878')
            m.tube(joint,IRON,head-.099*edge,head+.091*edge,.023,n=14,finish=METAL)


def canine(m, head, jaw, p, fur, gnoll):
    pale = 'a3835a' if gnoll else 'cabda6'
    dark = '553c2b' if gnoll else '604e40'
    m.loft(head,fur,[(p+v(x,y),d,r,col) for x,y,d,r,col in (
       (-.141,0,.058,.071,dark),(-.085,.005,.117,.124,fur),(-.034,.014,.141,.15,fur),
       (.022,.017,.127,.144,fur),(.076,.003,.107,.116,fur),(.11,-.006,.079,.094,dark),
       (.147,-.023,.067,.077,fur),(.18,-.033,.058,.079,pale),
       (.212,-.043,.053,.08,pale),(.238,-.043,.046,.057,BOOT if gnoll else pale))],
       30,FUR,X,Y,smooth=3)
    m.loft(head,COAL,[(p+v(x,y),r,z,c) for x,y,r,z,c in (
         (.244,-.078,.011,.014,COAL),(.253,-.066,.022,.042,'211713'),
         (.251,-.039,.031,.062,COAL),(.246,-.018,.032,.066,'3a2a27'),
         (.237,-.006,.028,.05,'49382c'),(.232,.003,.013,.024,'342622'))],
         22,FLESH,smooth=3)
    m.loft(jaw,dark,[(p+v(x,y),d,r,col) for x,y,d,r,col in (
            (.011,-.067,.076,.113,dark),(.058,-.098,.064,.089,fur),
            (.116,-.137,.052,.077,pale),(.175,-.159,.038,.06,pale),
            (.221,-.152,.025,.048,dark),(.237,-.144,.017,.025,pale))],
            22,FUR,X,Y,smooth=3)
    lump(m,head,p+v(.096,-.097),(.093,.066,.081),'3f1e20')
    trail(m,jaw,[(p+v(.071,-.102),.048,'6e3031'),(p+v(.157,-.121),.036,'a85d55'),
                 (p+v(.196,-.125),.024,'a7655e')],FLESH)
    for s in SIDES:
        eye(m,head,p+v(.102,.034,.098*s),X+.91*s*Z,.032,fur,'cd9240',.18*s)
        ear(m,head,p+v(-.024,.075,-.014*s),.943,s,fur,.087,.159,.079)
        lump(m,head,p+v(.275,-.034,.029*s),(.011,.012,.017),'060604')
        trail(m,head,[(p+v(.283,-.044,.019*s),.004,COAL),(p+v(.279,-.024,.029*s),.006,'44342c'),
                 (p+v(.266,-.021,.045*s),.004,'312520'),(p+v(.254,-.031,.057*s),.002,COAL)],FLESH,12)
        trail(m,head,[(p+v(.12,.046,.069*s),.009,dark),(p+v(.086,.069,.101*s),.018,fur),
                      (p+v(.018,.081,.132*s),.023,fur),(p+v(-.068,.068,.14*s),.011,dark)],FUR,16,3)
        trail(m,head,[(p+v(x,y,z*s),r,c) for x,y,z,r,c in (
             (.135,.024,.069,.006,dark),(.11,.009,.101,.009,dark),(.077,.011,.122,.013,pale),
             (.047,.023,.139,.014,fur),(.02,.041,.134,.009,fur))],FUR,14,3)
        # Turn the lip up over the canine. Short incisors run round the
        # front of the snout instead of leaving a toothless gap in front.
        upper = [(.034,-.064,.095,.023),(.071,-.081,.087,.015),(.121,-.077,.079,.014),
                 (.173,-.072,.071,.016),(.216,-.079,.066,.014),(.238,-.084,.044,.011),(.241,-.085,.002,.013)]
        lower = [(.041,-.077,.087,.019),(.092,-.107,.079,.012),(.136,-.126,.069,.013),
                 (.176,-.137,.057,.012),(.21,-.135,.045,.011),(.226,-.138,.009,.011)]
        for joint,rows in ((head,upper),(jaw,lower)):
            trail(m,joint,[(p+v(x,y,z*s),r,'50292a') for x,y,z,r in rows],FLESH,14,4)
            trail(m,joint,[(p+v(x,y+(.008 if joint==head else -.007),(z+.007)*s),
                .82*r,COAL if gnoll else '412927') for x,y,z,r in rows],FLESH,12,4)
        for i in range(6):
            a = p+v(.102+.022*i,-.073-.002*i,(.079-.004*i)*s)
            b = p+v(.099+.02*i,-.115-.003*i,(.067-.003*i)*s)
            horn(m,head,a,a+v(.002,-.022 if i==4 else -.014),
                 a+v(-.013,-.069 if i==4 else -.024-.004*(i%2)),.016 if i==4 else .011)
            horn(m,jaw,b,b+v(.001,.012),b+v(.006,.043 if i==5 else .021),.009)
        for i in range(3):
            a = p+v(.244-.003*i,-.085,(.007+.014*i)*s)
            horn(m,head,a,a+v(.002,-.012),a+v(-.004,-.02-.003*i),.0077)
            b = p+v(.228-.003*i,-.137,(.007+.014*i)*s)
            horn(m,jaw,b,b+v(.002,.011),b+v(.001,.019+.003*i),.007)
        for i in range(8):
            a = p+v(.18+.023*cos(i*4),-.039+.018*sin(i*3),.074*s)
            trail(m,head,[(a,.002,dark),(a+v(.017,-.004,.012*s),.0014,LINEN),
                        (a+v(.02,-.021,.067*s),.00061,LINEN)],FUR,6)
        for i in range(35):
            t = i/34
            a = p+v(.028-.031*sin(i*3),.097-.179*t,.117*s)
            lock(m,head,a,a+v(-.162+.036*cos(i),-.067-.074*t,.071*s),
                 .016,s*Z,fur,dark if gnoll or i%3==0 else pale,.7*cos(i))
            if i%2==0:
                root = a+v(-.033,.013,.026*s)
                strands(m,head,[root,root+v(-.044,-.026,.03*s),root+v(-.118,-.067,.056*s),
                    root+v(-.17,-.104+.034*cos(i*4),.084*s)],.008,s*Z,fur,dark if gnoll else pale,sin(i))
        if gnoll:
            for i in range(13):
                a = p+v(-.022+.033*sin(i),.124-.002*i,.009*i*s)
                strands(m,head,[a,a+v(-.047,.042,.008*s),a+v(-.101,.051,.014*s),
                   a+v(-.189,.028+.046*sin(i*3),.027*s)],.011,Y+s*Z,TAR,COAL,cos(i))
        if m.name=='wolf-raider':
            a = p+v(.006,.081,.116*s)
            m.vane(head,a+.062*Y,a+v(-.094,-.223,.071*s),.095,s*Z,'896048',IRON,METAL,.56)
            q = p+v(.151,.049,.067*s)
            trail(m,head,[(q,.011,BRONZE),(p+v(.074,.106,.106*s),.017,IRON),
                          (a,.013,BRONZE),(a+v(-.114,-.142,.074*s),.011,RUST)],METAL)
            for j in range(3):
                stud(m,head,a+v(-.018*j,-.029*j,(.041+.01*j)*s),s*Z,.011)
    if m.name=='wolf-raider':
        m.vane(head,p+v(-.156,.146),p+v(.185,.022),.157,Y,IRON,'916447',METAL,.51)


def human_face(m, h, p, woman=False):
    """Continuous cheek, temple and jaw planes under the mane."""
    skin,low,high = ('b8856a','8d543d','d59f7e') if woman else ('b77c50','81462c','d3956c')
    first = len(m.xyz)
    # Ring profiles in thousandths. At each height the jaw narrows toward the
    # chin while the back of the mandible runs up to the ear.
    jaw = 43 if woman else 52
    m.loft(h,skin,[(p+.001*v((rear+front)/2,y),.0005*(front-rear),.001*w,c)
           for y,rear,front,w,c in (
            (-91,64,82,11,low),(-87,34,94,23,skin),(-79,13,99,33,skin),
            (-71,-2,98,jaw,skin),(-64,-14,96,jaw+5,skin),(-56,-27,101,jaw+8,skin),
            (-43,-52,101,58,skin),(-33,-62,100,61,skin),(-20,-72,101,66,high),
            (-10,-76,99,66,skin),(0,-78,97,64,low),(12,-79,101,65,skin),
            (24,-79,100,66,high),(39,-72,95,67,skin),(60,-65,86,62,skin),
            (78,-51,65,49,low),(89,-31,39,28,low),(91,-7,14,9,low))],
            132,FLESH,smooth=9)
    head = np.array(m.xyz[first:])
    x,y,z = ((head-p)*1000).T
    # Flatten the face across the midline, carve the eye sockets, then shape
    # the malar arch and hollow below it. The bridge sits on the midline.
    cheek = np.exp(-((abs(z)-41)/17)**2)
    socket = np.exp(-((abs(z)-30)/16)**2-(y/9)**2)
    front = np.clip((x-21)/40,0,1)
    head[:,0] += .001*front*(
        10*cheek - 7*socket + (6 if woman else 5)*cheek*np.exp(-((y+16)/9)**2)
        - 8*cheek*np.exp(-((y+40)/17)**2)
        + 4*np.exp(-((y-12)/7)**2)*np.exp(-((abs(z)-24)/19)**2))
    # Upper lip, hollow under the lower lip and the two columns of the
    # philtrum. The worn steppe archer has deeper nasolabial folds.
    mid = np.exp(-(z/19)**2)
    nasolabial = abs(z)-14+.562*(y+32)
    head[:,0] += .001*front*(mid*(2.5*np.exp(-((y+52)/7)**2)
        - 3.9*np.exp(-((y+64)/5)**2) + 1.6*np.exp(-((y+78)/7)**2))
        + 2.7*np.exp(-((abs(z)-4)/3)**2-((y+42)/7)**2)
        + np.exp(-((y+41)/12)**2)*((1.8 if woman else 3.2)*np.exp(-((nasolabial-4)/6)**2)
                - (1 if woman else 2.2)*np.exp(-(nasolabial/2)**2)))
    head[:,2] *= 1+.08*np.exp(-((y+20)/15)**2)-(.12 if woman else .02)*np.exp(-((y+61)/15)**2)
    m.xyz[first:] = list(head)
    sculpt.patina(m,first,p,woman)
    # Hair parts above the temple, then follows the crown before falling.
    dark,shine = ('341b19','78452c') if m.name=='fury' else ('30201b','684733')
    for i in range(-28,29):
        t = i/28
        top = .051-.024*t*t+.004*sin(i*3)
        tip = -.219+.061*cos(i*2.7)
        strands(m,h,[p+v(.083-.036*t*t,top,.056*t),
                p+v(.075-.034*t*t,top+.018,.062*t),p+v(.042,.092-.038*t*t,.067*t),
                p+v(-.022,.103-.041*t*t,.079*t),p+v(-.079,.088-.049*t*t,.089*t),
                p+v(-.142,.044-.061*t*t+.029*cos(i*2),.093*t),
                p+v(-.186,-.014+.046*sin(i*4),.116*t),
                p+v(tip,-.137+.082*sin(i*3),.123*t)],
                .0086,Y+.93*t*Z,dark,shine,2.1*sin(i*3))
    for s in SIDES:
        eye(m,h,p+v(.091,.001,.029*s),X+.31*Z*s,.0134,skin,'716434',.14*s)
        for i in range(3):
            trail(m,h,[(p+v(x,y+i*.0014,z*s),r,c) for x,y,z,r,c in (
                (.103,.009,.012,.0017,BOOT),(.099,.012,.026,.0027,TAR),
                (.092,.015,.04,.0025,BOOT),(.077,.011,.051,.0009,TAR))],FUR,7,3,X)
        trail(m,h,[(p+v(x,y,z*s),r,c) for x,y,z,r,c in (
              (.095,-.004,.016,.001,low),(.092,-.008,.03,.002,skin),
              (.081,-.006,.043,.001,skin))],FLESH,9,3,X)
        lump(m,h,p+v(.103,-.028,.011*s),(.009,.006,.007),skin)
        lump(m,h,p+v(.109,-.031,.01*s),(.0038,.002,.0035),'633826')
        for i,col in ((1,'873e31' if woman else '784837'),(-1,'b26756' if woman else '9f624f'),(0,'45231f')):
            path = []
            for t in np.linspace(0,1,14):
                bow = .0013*sin(6*t) if i==1 else 0
                y = -.0525-.0025*t*t+(.0034 if woman else .0029)*i*(1-t**3)+bow
                depth = .1055-.013*t*t+.001*cos(t*5)
                path.append((p+v(depth,y,.023*t*s),
                             (.0013 if i==0 else .0034)*(1-.73*t*t),col))
            trail(m,h,path,FLESH,12,2,X)
        lump(m,h,p+v(.013,-.009,.059*s),(.012,.024,.016),skin)
        loop(m,h,p+v(.011,-.034,.063*s),X,Y,.009,.014,.002,BRONZE)
        for i in range(21):
            a = p+v(.055-.006*i,.033-.0015*i,.051*s)
            end = a+v(-.181+.036*sin(i*3),-.246+.073*cos(i*4),.068*s)
            strands(m,h,[a,a+v(-.029,.009,.019*s),a+v(-.065,.001,.029*s),
                         a+v(-.091,-.093,.049*s),a+v(-.151,-.123,.042*s),end],
                         .008,s*Z,dark,shine,2.4*sin(i*4))
            if not woman:
                t = i/20
                b = p+v(.093-.052*t*t,-.067+.036*t*t,.055*t*s)
                strands(m,h,[b,b+v(.004,-.012,.003*s),b+v(.002,-.028,.002*s),
                         b+v(-.009,-.058+.016*cos(i*4),.007*s)],
                         .0055,X+s*t*Z,'43291b','765039',.94*sin(i))
                a = p+v(.104-.012*t*t,-.036-.005*t,.028*t*s)
                lock(m,h,a,a+v(-.002-.014*t,-.011-.009*t,.006*s),.0028,X,'4a3223',TAR)
    m.loft(h,skin,[(p+v(x,y),r,w,col) for x,y,r,w,col in (
          (.102,-.035,.004,.004,low),(.106,-.031,.009,.009,skin),
          (.109,-.026,.012,.01,high),(.106,-.018,.011,.008,skin),
          (.099,.003,.008,.008,skin),(.095,.014,.009,.011,skin))],20,FLESH,smooth=3)


def mount(m, rider, head, p, x, brush, wolf, chief, raider, coat):
    joints = {name:(i,q) for i,(name,parent,q) in enumerate(m.joints)}
    if wolf:
        for i in range(46):
            t = i*tau/46
            radial = v(0,cos(t),sin(t))
            a = v(-.446,.512)+.061*radial
            end = v(-.824+.042*sin(i*7),.307+.025*cos(i*3))+.044*radial
            lock(m,brush,a,end,.024,radial,coat,'baa88f',cos(i*4))
    else:
        human_face(m,head,p)
        for i in range(-23,24):
            z = .0033*i
            hair = [v(-.392,.654,z),v(-.527+.02*sin(i*3),.528,.99*z),
                    v(-.573+.024*cos(i*4),.313,.99*z),
                    v(-.707+.066*sin(i),.068+.037*cos(i*3),1.27*z)]
            sculpt.fibres(m,brush,hair,-X,.017,4 if chief else 7,TAR,'966954')
            trail(m,brush,[(v(-.392,.654,z),.012,TAR),
                  (v(-.527+.02*sin(i*3),.528,.99*z),.015,'604637'),
                  (v(-.573+.024*cos(i*4),.313,.99*z),.01,'815337'),
                  (v(-.707+.066*sin(i),.068+.037*cos(i*3),1.27*z),.001,TAR)],FUR,7,3)
        if chief:
            skull(m,head,p+v(.017,.077),.765,False)
            for s in SIDES:
                trail(m,rider,[(v(x+.115,.949,.141*s),.013,BRONZE),
                      (v(x+.168,.901,.064*s),.019,OCHRE),
                      (v(x+.179,.889),.011,GOLD)],CLOTH)
                loop(m,rider,v(x+.144,.929,.102*s),Y,Z,.033,.033,.006,GOLD)
            for i in range(13):
                t = (i-6)*.41
                stud(m,rider,v(x+.145*cos(t),.714,.144*sin(t)),v(cos(t),0,sin(t)),.011)
    for s in SIDES:
        suffix = '_R' if s>0 else '_L'
        for front in (False,True):
            leg,hip = joints[('Foreleg' if front else 'Haunch')+suffix]
            shank,knee = joints[('Hoof' if front else 'Hock')+suffix+('_front' if wolf and front else '')]
            if wolf:
                foot,ankle = (shank,knee) if front else joints['Hoof'+suffix]
                pelt(m,leg,hip-.061*Y,.097,.083,.167,8,coat,'ac997e',.036)
                for i in range(4):
                    a = ankle+v(.052,-.029 if front else -.016,(i-1.5)*.032)
                    b = a+v(.067 if front else .044,-.008,.009*(i-1.5))
                    trail(m,foot,[(a,.029,coat),(.5*(a+b)+.008*Y,.03,'cfbfa9'),
                          (b,.026,'a79b86'),(b+.02*X,.014,'877962')],FUR,10)
                    horn(m,foot,b,b+v(.03,.002),b+v(.051,-.017),.012,TAR,COAL)
            else:
                ankle = knee+v(-.018*s if front else .042+.028*s,-.179)
                sculpt.muscle(m,leg,coat,[(knee+t*(hip-knee)+b*X,w,d,col) for t,b,w,d,col in (
                    (-.08,.003,.037,.037,coat),(.13,0,.053,.051,'966044'),
                    (.31,-.027 if front else .065,.076,.068,coat),
                    (.57,-.03 if front else .071,.099,.085,coat),(.8,0,.115,.11,coat),
                    (1.1,0,.117,.103,'854d37'),(1.38,0,.068,.054,coat))],
                    'thigh',horse=True)
                for i in SIDES:
                    trail(m,shank,[(knee+v(.012*i,0,.019*s),.017,coat),
                         (.49*(ankle+knee)+v(.013*i,.003,.023*s),.012,'cd9b72'),
                         (ankle+v(.014*i,0,.021*s),.014,'a07854')],FUR)
                pelt(m,shank,ankle+.049*Y,.034,.031,.069,7,coat,'ba916e',.025)
                m.loft(shank,TAR,[(ankle+v(.032,y),d,r,col) for y,d,r,col in (
                    (-.075,.063,.048,SHADOW),(-.069,.064,.05,IRON),(-.061,.063,.049,TAR),
                    (-.016,.052,.043,BOOT),(-.009,.043,.039,coat))],24,LEATHER,smooth=2)
        if wolf:
            neck = joints['Neck_C'][0]
            knee = v(.042,.554,.217*s)
            for j in range(5):
                band(m,rider,knee+v(-.009*j,-.036*j),v(-.047,-.169),.078-.004*j,.029,
                     '64432e','916346')
            for i in range(20):
                a = v(.457-.016*i,.751-.008*i,.1*s)
                lock(m,neck,a,a+v(-.15+.03*sin(i),-.222+.038*cos(i*3),.122*s),
                     .024,s*Z,coat,'604e3c' if raider else 'cebfa7')
            trail(m,neck,[(v(.576,.654,.119*s),.011,TAR),(v(.399,.599,.218*s),.014,BOOT),
                          (v(.199,.653,.197*s),.012,BELT),
                          (v(.181,.752,.164*s),.009,CORD)],LEATHER)
            if raider:
                plate(m,rider,v(x,.933,.139*s),.817,s,3,True)
                for i in range(3):
                    a = v(-.171-.09*i,.639-.014*i,.103*s)
                    q = a+v(-.163,-.219,.125*s)
                    m.vane(0,a,q,.108,s*Z,'865534',IRON,METAL,.77)
                    for j in range(4):
                        stud(m,0,q+v(.029*j,.038+.01*j,.014*s),s*Z,.008)
        else:
            for i in range(11):
                a = v(-.229+.031*i,.534,.183*s)
                b = a+v(-.014,-.156+.026*cos(i*4),.034*s)
                m.vane(0,a,b,.023,s*Z,'86512e',OCHRE if chief else '7b4d2f',LEATHER,.67)
            loop(m,0,v(.184,.454,.206*s),X,Y,.042,.042,.009,BRONZE)


def archery(m, bow, draw, nock, string, handle, up, d, elbow):
    grip(m,nock,string,up,1,SKIN,.054,.014)
    for j in range(6):
        t = .25+.077*j
        band(m,draw,elbow*(1-t)+string*t,string-elbow,.067-.0013*j,.023,'815334','b28252')
    for s in SIDES:
        for j in range(5):
            p = handle+s*up*(.097+.014*j)-.02*d
            band(m,bow,p,s*up-.27*d,.025,.014,
                 'b58a54' if j%2 else '644128',BONE,n=12)
        a = handle+.312*s*up-.156*d
        horn(m,bow,a-.061*s*up,a,a+.075*s*up+.047*d,.02,'986137',BONE)
    rim = v(-.316,.615,.22)
    axis = unit(v(-.332,.199,-.02))
    for j in range(3):
        band(m,0,rim-axis*(.032+.138*j),axis,.079-.007*j,.036,BOOT,'b38250')


def quill(m, bone, root, tip, width, normal, base, barb, dark, short=False):
    """Camber, swept outer vane and split barbs; retain the atlas rachis UV."""
    axis = tip-root
    cross = unit(np.cross(normal,axis))
    face = unit(np.cross(axis,cross))
    steps = 13 if short else 22
    span = 4
    pitch = 2*span+1
    first = len(m.xyz)
    striped = m.name=='harpy' and np.linalg.norm(axis)>.541
    for j in range(steps+1):
        t = j/steps
        breadth = width*(.039+.961*sin(t*tau*.5)**.493)*(1-.17*t)
        p = root+t*axis+width*(sin(t*tau*.5)*.51*face+.41*t*t*cross)
        for i in range(-span,span+1):
            u = i/span
            rake = .086*abs(u)*sin(t*tau*.5)
            split = .68 if j>steps*.5 and (j+2*int(u))%6==1 and abs(i)==span else 1
            q = p+u*breadth*(1+.19*u)*cross*split+rake*axis
            q += (.28-.27*u*u+.06*(i==0))*breadth*face
            dye = base if t<.24 or i==0 else barb if i<0 or t>.81 else dark
            if striped and t>.34:
                dye = '9d8976' if cos(46*(t+rake))>.12 else '47362b'
            k = m.point(bone,q,dye,FEATHER)
            m.finish[k] = (FEATHER,.5+.5*u,t)
            if j and i>-span:
                m.tris.extend([(k-pitch-1,k-1,k),(k-pitch-1,k,k-pitch)])
    sculpt.barbs(m,bone,first,steps,pitch,face,short)
    if not short or striped:
        trail(m,bone,[(root+axis*t+width*(.821*sin(t*tau*.5)*face+.41*t*t*cross),
                       (.035-.027*t)*width,base) for t in np.linspace(0,.961,12)],FUR,6,1)


def coverts(m, fore, fan, root, elbow, wrist, normal, folded, dark, middle, pale):
    for side in SIDES:
        facing = side*unit(normal)
        for j in range(3):
            for i in range(7):
                t = (i+.23*j)/7
                p = (1-t)*elbow+t*wrist+.064*facing
                d = v(-.042,-.193,.014) if folded else v(-.129,-.087,.026)
                p += d*(.421*j)
                quill(m,fore,p,p+1.24*d+.041*facing,.051,facing,
                      middle,pale if (i+j)%3==0 else middle,dark,True)
        for i in range(5):
            p = wrist+v(-.034*i,-.023*i,.016*i)+.053*facing
            q = p+v(-.107,-.216 if folded else .125,.024*normal[2])
            quill(m,fan,p,q,.049,facing,middle,pale,dark,True)
    if folded:
        for i in range(8):
            t = i/7
            p = wrist+.059*normal+(elbow-wrist)*.469*t
            q = v(.029-.436*t,.142+.151*t,.383*normal[2])
            quill(m,fan,p,p*.276+q*.724,.067,normal,middle,pale,dark)


def harpy(m, neck, h, p, fury, dark, middle, pale):
    human_face(m,h,p,True)
    m.loft(neck,middle,[(v(x,y),d,r,col) for x,y,d,r,col in (
         (-.012,.548,.123,.151,dark),(-.016,.613,.108,.13,middle),
         (-.007,.694,.091,.108,middle),(.012,.769,.109,.131,middle),
         (.018,.842,.128,.169,dark),(.011,.917,.108,.152,middle),
         (.021,.959,.076,.098,pale),(.038,1.019,.051,.056,dark))],28,FUR,smooth=3)
    for s in SIDES:
        if fury:
            for i in range(2):
                trail(m,h,[(p+v(x-.004*i,y,(z+.004*i)*s),r,OCHRE) for x,y,z,r in (
                    (.094,-.009,.034,.0018),(.091,-.019,.041,.0021),
                    (.076,-.028,.044,.0014),(.068,-.035,.045,.0008))],FLESH,7)
        for i in range(6):
            a = p+v(.059-.019*i,.055,.039*s)
            q = a+v(-.269,.013-.047*i,.063*s)
            lock(m,h,a,q,.017,Y+s*Z,TAR,'654330',cos(i))
        for i in range(9):
            a = v(.09,.974-i*.035,.039*s)
            q = a+v(.045,-.092,.078*s)
            quill(m,neck,a,q,.035,X+.71*s*Z,middle,pale,dark,True)
    for i in range(16):
        t = i*tau/16
        d = X*cos(t)+Z*sin(t)
        p = v(.016,.984)+.073*d
        quill(m,neck,p,p+v(-.031,-.163)+.117*d,.041,d,
              middle,pale if i%2 else dark,dark,True)
        root = v(-.019,.601)+.121*d
        quill(m,0,root,root-(.261+.047*cos(i*4))*Y+.119*d,
              .054,d,middle,pale,dark,True)


def raptor(m, neck, h, jaw, storm, dark, middle, pale):
    m.loft(h,pale,[(v(x,y),d,r,col) for x,y,d,r,col in (
        (.245,.811,.081,.074,middle),(.268,.848,.144,.123,pale),
        (.294,.906,.184,.146,pale),(.292,.962,.186,.154,pale),
        (.28,1.015,.169,.138,pale),(.258,1.051,.109,.09,pale),
        (.256,1.071,.048,.044,middle))],32,FUR,smooth=3)
    horn = 'b6a48c' if storm else 'bf9156'
    m.loft(h,horn,[(v(x,y),z,d,col) for x,y,z,d,col in (
        (.394,.92,.097,.073,'79522c'),(.46,.933,.084,.062,horn),
        (.524,.933,.068,.054,horn),(.569,.922,.062,.047,'c5a270'),
        (.603,.893,.047,.044,'8a684d'),(.621,.846,.031,.034,'6b5140'),
        (.616,.814,.018,.019,'594739'),(.601,.789,.003,.003,COAL))],
        22,LEATHER,X-.61*Y,Z,smooth=3)
    m.loft(jaw,'71503c',[(v(.414,.849),.077,.042),(v(.481,.823),.064,.027),
               (v(.537,.817),.041,.014),(v(.579,.818),.008,.009,TAR)],18,LEATHER,X,Z,smooth=3)
    lump(m,jaw,v(.454,.843),(.081,.031,.048),'673430')
    for s in SIDES:
        # Plumed cheek coverts sweep back under the crown. The storm
        # bird's pale hackles stand erect, the roc's lie along the neck.
        for j in range(3):
            for i in range(12):
                t = i/11
                q = v(.41-.09*t-.024*j,.943+.018*j-.081*t,(.107+.025*t)*s)
                rise = .032*j if storm else .015*j
                end = q+v(-.129+.03*sin(i*7),-.104+rise+.042*cos(5*i),(.062+.019*cos(i))*s)
                lock(m,h,q,end,.015,s*Z,pale if j else middle,middle,sin(i))
                sculpt.fibres(m,h,[q,q+.49*(end-q)+v(0,.029,.021*s),end],
                              s*Z,.014,9,pale,middle)
        eye(m,h,v(.431,.966,.118*s),.73*X+s*Z,.036,middle,PALE if storm else GOLD,.17*s,storm)
        # A soft cere meets the hard edge of the hooked bill. Its two nares
        # sit in raised, rear-facing shells just ahead of the orbital ridge.
        lump(m,h,v(.482,.949,.074*s),(.049,.031,.018),'a78151',LEATHER,20)
        lump(m,h,v(.493,.954,.09*s),(.017,.009,.005),'2c201a',FLESH,18)
        trail(m,h,[(v(x,y,z*s),r,c) for x,y,z,r,c in (
              (.474,.949,.088,.004,'bb965a'),(.478,.961,.09,.007,'d7b97e'),
              (.496,.964,.089,.005,'977554'),(.51,.959,.083,.002,'755436'))],
              LEATHER,12,3,Y)
        for i in range(13):
            root = v(.418-.008*i,.946+.009*sin(i*2),(.119+.003*i)*s)
            strands(m,h,[root,root+v(-.026,-.009,.013*s),
                    root+v(-.057,-.021,.029*s),root+v(-.121,-.061+.026*cos(i),.046*s)],
                    .008,s*Z,middle,pale,cos(i))
        trail(m,jaw,[(v(.393,.864,.078*s),.012,'6b3325'),
                     (v(.468,.856,.057*s),.012,'b07153'),
                     (v(.549,.834,.036*s),.005,'86513b')],FLESH,14,4)
        trail(m,h,[(v(.466,.991,.094*s),.016,pale),(v(.409,1.005,.136*s),.025,pale),
                   (v(.36,1.019,.133*s),.026,middle),(v(.244,1.042,.114*s),.008,dark)],FUR)
        trail(m,h,[(v(.421,.891,.097*s),.008,TAR),(v(.508,.894,.068*s),.009,'60452d'),
                   (v(.589,.889,.039*s),.005,TAR)],LEATHER)
        for i in range(16):
            p = v(.409-.018*i,.992+.035*sin(i*.27),.074*s)
            q = p+v(-.241+.054*cos(i*3),(.266 if storm else .113)-.013*i,.059*s)
            quill(m,h,p,q,.034,Y+.8*s*Z,pale,PALE if storm else middle,dark,True)
        for j in range(3):
            for i in range(8):
                p = v(.417-.033*i,.919-.082*j,.113*s)
                q = p+v(-.214,-.141+.028*sin(3*i),.087*s)
                quill(m,h if not j else neck,p,q,.046,s*Z,pale,middle,pale,True)
    for j in range(3):
        for i in range(14):
            t = tau*(i+.33*j)/14
            d = X*cos(t)+Z*sin(t)
            p = v(.203-.051*j,.858-.091*j)+(.135+.034*j)*d
            q = p+v(-.106,-.241+.041*cos(i*3))+.118*d
            quill(m,neck,p,q,.067,d,pale if not j else middle,
                  middle if i%3 else pale,dark,True)


def talons(m, leg, toe, root, ankle, palm, s, middle, harpy, fury):
    skin = '715136' if harpy else 'ae8346'
    m.loft(leg,middle,[(ankle+t*(root-ankle)+x*X,r,w,col) for t,x,r,w,col in (
        (-.05,0,.033,.039,BOOT),(.11,.013,.046,.048,middle),
        (.31,.065,.067,.067,middle),(.46,.081,.083,.086,middle),
        (.63,.056,.091,.084,middle),(.84,.018,.113,.096,middle),
        (1.11,0,.11,.089,middle),(1.2,0,.064,.054,middle))],20,FUR,smooth=3)
    pelt(m,leg,.47*root+.53*ankle+.049*X,.081,.074,.137,8,middle,TAR,.018)
    trail(m,toe,[(ankle+.032*Y,.041,skin),(ankle,.042,skin),
                 (.58*ankle+.42*palm,.029,skin),(palm,.042,skin)],LEATHER,16)
    band(m,toe,ankle*.8+palm*.2,palm-ankle,.049,.043,
         STEEL if fury else BLUE,IRON if fury else BLUE,METAL if fury else TEAM)
    for i in range(8):
        t = .36+.081*i
        p = (1-t)*ankle+t*palm+.029*X
        lump(m,toe,p,(.011,.013,.018),tint(skin,.77 if i%2 else 1.11),LEATHER,9)
    for i in (-1,0,1,2):
        direction = unit(v(1,0,.637*i)) if i<2 else unit(v(-1,0,-.17*s))
        extent = .126 if i==0 else .103 if i<2 else .072
        end = palm+extent*direction
        sculpt.scutes(m,toe,palm,extent,direction,skin)
        trail(m,toe,[(palm+extent*t*direction+y*Y,r,col) for t,y,r,col in (
            (0,0,.029,skin),(.239,.004,.028,skin),(.42,-.01,.023,BOOT),
            (.59,-.009,.026,skin),(.79,-.014,.021,BOOT),(1,-.002,.022,skin))],LEATHER,12)
        for j in range(5):
            p = palm+direction*extent*(.19+j*.164)+(.017-.002*j)*Y
            lump(m,toe,p,(.015,.013,.017),tint(skin,1.26),LEATHER,8)
        # Lift the claw clear of its fleshy pad before hooking it into the
        # ground. The hallux curves back towards the other toes.
        span = 1.17 if i==2 else 1.11 if i==0 else .97
        trail(m,toe,[(end+x*direction*span+y*Y,r,col) for x,y,r,col in (
               (-.011,.002,.023,BOOT),(.003,.005,.024,IRON if fury else TAR),
               (.023,.014,.021,STEEL if fury else SHADOW),
               (.048,.012,.017,'737476' if fury else '584e45'),
               (.069,-.008,.012,TAR),(.072,-.033,.007,COAL),
               (.056,-.052,.0011,COAL))],METAL if fury else LEATHER,16,3)
        trail(m,toe,[(end+.003*direction+.025*Y,.003,LINEN if fury else BOOT),
               (end+.026*direction*span+.034*Y,.0026,STEEL if fury else '6b5746'),
               (end+.054*direction*span+.024*Y,.0018,IRON if fury else TAR),
               (end+.074*direction*span-.001*Y,.001,SHADOW)],METAL if fury else LEATHER,7,2)


def beast(m, back, neck, h, jaw, ancient, hide, fur, tuft):
    high,low = tint(hide,1.26),tint(hide,.56)
    # The hide forms a high thoracic hump above a narrow, ribbed waist.
    m.loft(back,hide,[(v(x,y),d,r,col) for x,y,d,r,col in (
       (-.07,.407,.196,.231,low),(-.116,.513,.205,.251,hide),
       (-.121,.693,.239,.278,hide),(-.125,.841,.307,.378,high),
       (-.137,.955,.294,.376,hide),(-.121,1.049,.267,.324,fur),
       (-.107,1.15,.193,.199,fur),(-.092,1.197,.081,.099,tuft))],
       32,FLESH,smooth=3)
    for s in SIDES:
        lump(m,back,v(-.023,.829,.214*s),(.211,.19,.181),hide,FLESH,18)
        for j in range(4):
            p = v(.135-.019*j,.763-.069*j,.087*s)
            lump(m,back,p,(.071,.063,.098),hide)
            trail(m,back,[(p+v(.029,.011,.078*s),.026,low),
                 (p+v(-.101,.054,.213*s),.059,hide),
                 (p+v(-.21,.097,.227*s),.026,high)],FLESH,12)
        for j in range(4):
            for i in range(16):
                t = i/15
                root = v(.245-.127*j,1.119-.201*t+.025*sin(i*7),(.054+.211*t)*s)
                tip = root+v(-.301+.057*sin(i*7+j),.102-.089*j-.211*t,
                             (.089+.037*cos(i*4))*s)
                lock(m,h if j==0 else neck if j==1 else back,root,tip,
                     .042+.011*sin(i*3),Y+.78*s*Z,tuft if i%2 else fur,fur,.81*cos(i*3))
        for i in range(21):
            p = v(.354-.037*sin(i*4),1.019-.013*i,.173*s)
            lock(m,h,p,p+v(-.163,-.136+.072*sin(i),.124*s),
                 .037,s*Z,tuft if i%3 else fur,fur,sin(4*i))
        for i in range(18):
            p = v(.454-.048*(i/18),.601,.007*i*s)
            lock(m,jaw,p,p+v(-.093+.027*sin(i),-.263+.041*sin(i*4),.034*s),
                 .021,X+.48*s*Z,fur,tuft,.76*sin(i*3))
        # Folded orbital ridge flowing back towards the ear.
        eye(m,h,v(.445,.943,.104*s),X+.51*s*Z,.039,hide,'b1391e',.19*s)
        trail(m,h,[(v(.447,.965,.024*s),.019,low),
             (v(.441,.971,.076*s),.033,hide),(v(.406,.997,.138*s),.043,high),
             (v(.352,1.009,.181*s),.029,hide),(v(.308,.981,.198*s),.012,low)],FLESH,14,3)
        trail(m,h,[(v(.453,.931,.076*s),.009,low),
              (v(.424,.917,.123*s),.016,high),(v(.381,.93,.165*s),.017,hide),
              (v(.32,.954,.194*s),.009,low)],FLESH,12)
        for i in range(4):
            y = .984+.014*i
            trail(m,h,[(v(.444-.007*i,y,0),.006,hide),
                  (v(.432-.008*i,y+.007,.041*s),.009,high),
                  (v(.404-.009*i,y+.013,.084*s),.003,low)],FLESH,8,2,X)
        # Heavy lip and raised gums frame the moving teeth.
        trail(m,h,[(v(.481,.843,.014*s),.024,'783c34'),
              (v(.463,.833,.094*s),.031,'864439'),(v(.419,.814,.142*s),.027,hide),
              (v(.364,.774,.168*s),.019,low)],FLESH,14,3,X)
        trail(m,jaw,[(v(.487,.613,.015*s),.023,'88534a'),
              (v(.468,.611,.098*s),.022,'9a6155'),(v(.422,.633,.131*s),.029,hide),
              (v(.369,.687,.151*s),.026,'783933')],FLESH,14,3,X)
        horn(m,jaw,v(.466,.591,.093*s),v(.506,.649,.107*s),
             v(.497,.723,.112*s),.024,BONE,IVORY)
        for i in range(4):
            a = v(.397-.013*i,.816,.137*s)
            horn(m,h,a,a-.021*Y,a+v(.004,-.046),.014,'bd9771',BONE)
        loop(m,h,v(.521,.898,.047*s),Y,Z,.021,.027,.008,'6a4536',FLESH)
        for i in range(3):
            p = v(.493-.015*i,.873,.054*s)
            trail(m,h,[(p,.005,high),(p+v(-.014,.016,.047*s),.007,hide),
                      (p+v(-.039,.014,.078*s),.003,low)],FLESH,8)
        for i in range(26):
            root = v(.329-.021*sin(i*3),1.031-.012*i,.184*s)
            strands(m,h,[root,root+v(-.051,-.017,.041*s),
                    root+v(-.09,-.073,.099*s),root+v(-.177,-.154+.066*cos(i*3),.149*s)],
                    .016,s*Z,fur,tuft,1.8*cos(i*4))
        # A scalloped gum line follows the roots of the incisors.
        for bone,y,sign in ((h,.824,-1),(jaw,.637,1)):
            path = []
            for i in range(23):
                t = i/22
                q = v(.49-.079*t*t,y+sign*(.014*t+.005*cos(t*18)),s*.143*t)
                path.append((q,.019-.006*t,'984d46' if i%5 else '7e382e'))
            trail(m,bone,path,FLESH,12,2,Y)
        for i in range(12):
            p = v(.452-.081*(i/12)**2,.611,.011*i*s)
            strands(m,jaw,[p,p+v(.029,-.081,.018*s),p+v(.018,-.133,.027*s),
                     p+v(-.064,-.238+.05*sin(i*3),.039*s)],.012,X+s*Z,fur,tuft,1.3*sin(i*4))
    for i in range(-4,5):
        x,z = .492-.032*(i/4)**2,i*.026
        # Blunt, irregular crowns distinguish the incisors from the canines.
        for joint,y,sign in ((h,.833,-1),(jaw,.626,1)):
            trail(m,joint,[(v(x+.001,y,z),.015,'986b46'),
                  (v(x+.008,y+sign*.019,z),.014,'d7bc8c'),
                  (v(x+.014,y+sign*.031,z-.001*i),.011,BONE),
                  (v(x+.013,y+sign*(.043+.006*sin(i*3)),z-.001*i),.006,IVORY)],
                  CLOTH,14,4)
    lump(m,jaw,v(.406,.636),(.119,.041,.093),'994335')
    for s in SIDES:
        trail(m,jaw,[(v(.348,.659,.037*s),.023,'753438'),
             (v(.447,.668,.031*s),.021,'b86456'),(v(.49,.654,.024*s),.017,'aa493d')],FLESH)


def claws(m, back, lower, wrist, shoulder, elbow, palm, s, ancient, hide, fur, tuft):
    # A long ruff breaks over the shoulder and a shorter layer follows
    # pronation. Preserve the patch of army colour on the outer deltoid.
    for j in range(3):
        for i in range(16):
            p = shoulder+v(.109-.019*i,.174-.064*j,(.041+.043*j)*s)
            end = p+v(-.115,-.178+.047*cos(i*3+j),(.124+.051*sin(i*3))*s)
            lock(m,back,p,end,.04,s*Z,fur if i%2 else tuft,fur,.84*sin(i))
    m.vane(back,shoulder+v(.04,.137,.129*s),shoulder+v(-.119,-.161,.271*s),
           .048,s*Z,tuft,BLUE,TEAM,.59)
    for i in range(-1,3):
        u = i-.5
        a = palm+v(.051,.034-.016*i,.069*u)
        spread = .031*u
        reach = (.452 if ancient else .39)-.05*abs(u)
        trail(m,wrist,[(a+v(x,y,z*spread),r,col) for x,y,z,r,col in (
            (-.157,.01,-.33,.034,hide),(-.097,.052,-.15,.047,tint(hide,1.18)),
            (-.02,.054,.07,.049,hide),(.033,.031,.41,.057,tint(hide,.74)),
            (.076,.031,.88,.059,hide),(.112,.021,1.31,.048,tint(hide,1.23)),
            (.138,.016,1.55,.046,'694535'))],FLESH,14,3)
        claw = [(a+v(x,y,z*spread),r,col) for x,y,z,r,col in (
            (.119,.016,1.48,.039,'704931'),(.146,.016,1.57,.045,'96714f'),
            (.162,.009,1.72,.048,'cba576'),(.19,.004,1.82,.044,BONE),
            (.76*reach,-.028,1.94,.038,IVORY),(.883*reach,-.072,2,.032,BONE),
            (.984*reach,-.136,2.1,.022,'926a44'),(reach,-.19,2.07,.014,'63402d'),
            (.936*reach,-.247+.011*i,2,.002,SHADOW))]
        trail(m,wrist,claw,CLOTH,28,5)
        for j in range(5):
            # Shallow parallel flutes follow the tangent around the hooked tip.
            path = []
            for k,(q,r,col) in enumerate(claw):
                d = unit(claw[min(k+1,len(claw)-1)][0]-claw[max(k-1,0)][0])
                outward = unit(np.cross(Z,d))*cos((j-2)*.72)+Z*sin((j-2)*.72)
                path.append((q+.974*r*outward,max(.00034,r*.074),tint(col,.71 if j%2 else 1.12)))
            trail(m,wrist,path,CLOTH,6,3)
        trail(m,wrist,[(a+v(-.142,.087,-.31*spread),.008,hide),
              (a+v(-.093,.103,-.17*spread),.013,tint(hide,1.27)),
              (a+v(-.031,.109,.04*spread),.012,hide),
              (a+v(.037,.089,.51*spread),.007,hide)],FLESH,12,4)
        for j in range(3):
            p = a+v(.064+.014*j,.083,.814*spread)
            trail(m,wrist,[(p-.034*Z,.003,'795340'),(p+.008*Y,.004,hide),
                  (p+.034*Z,.002,hide)],FLESH,7,2,X)
    # Opposed thumb tucked back towards the heel of the hand.
    p = palm-.127*s*Z
    trail(m,wrist,[(p-.061*X,.057,hide),(p+v(.047,.006,-.077*s),.056,hide),
               (p+v(.127,-.026,-.099*s),.043,'885a42')],FLESH,14)
    horn(m,wrist,p+v(.105,-.017,-.103*s),p+v(.189,-.062,-.134*s),
         p+v(.213,-.179,-.109*s),.039,BONE,SHADOW)


def proboscis(m, h, trunk, tip, path, wool, mane, ash):
    """Folded trunk. Weight each interpolated ring across the curling tip."""
    start = len(m.xyz)
    n,steps = 48,11
    trail(m,trunk,path,LEATHER,n,steps)
    sculpt.wrinkles(m,start,n,False)
    for i in range(start,len(m.xyz)):
        ring = ((i-start)//n)/steps
        t = min(1.,max(0.,(ring-9)/5))
        m.bones[i] = (trunk,tip,0,0)
        m.weights[i] = (1-t,t,0,0)
    for j in range(25):
        t = j/25
        p = v(.728+.102*t+.018*sin(3*t),.702-.353*t)
        r = (.119-.039*t)*(.963+.028*cos(t*34))
        joint = blend(trunk,tip,min(1.,max(0.,(11*t-8)/5)))
        trail(m,joint,[(p+r*v(cos(a),.22*cos(a),sin(a)),.004,'856653')
                       for a in np.linspace(-1.61,1.61,15)],LEATHER,7,1,Y)
    loop(m,tip,v(1.071,.332),X,Z,.048,.045,.009,'896451',LEATHER,28)
    for s in SIDES:
        # Paired spiracles remain attached to the curling terminal segment.
        m.loft(tip,BOOT,[(v(1.071+t*.37,.332+t,.019*s),r*.69,r,c) for t,r,c in (
            (-.009,.024,'896451'),(.005,.024,'694837'),(.009,.021,'885a48'),
            (.01,.017,'382117'),(.008,.015,COAL))],18,LEATHER,Y+.37*X,Z,smooth=2)
        eye(m,h,v(.716,.867,.201*s),X+.741*s*Z,.032,mane,'9b6331',.09*s)
        for j in range(4):
            trail(m,h,[(v(.731-.016*i-.004*j,.852-.009*j-.011*sin(i*.88),
                (.18+.016*i)*s),.0038+.001*cos(i),mane if j%2 else wool)
                for i in range(7)],FLESH,9,3,X)
        for i in range(34):
            a = v(.635-.011*i,1.008+.039*cos(i*.44),.229*s)
            strands(m,h,[a,a+v(-.007,-.082,.027*s),a+v(-.031,-.142,.079*s),
                a+v(-.062,-.216,.094*s),a+v(-.119,-.323+.064*cos(i*4),.112*s)],
                .013,s*Z,wool,ash if i%5==1 else mane,1.4*cos(i*3))
        for i in range(4):
            p = v(.711-.008*i,.902+.011*i,.163*s)
            trail(m,h,[(p,.009,wool),(p+v(-.029,.017,.041*s),.017,ash),
                      (p+v(-.112,.031,.089*s),.012,mane)],FLESH)
        for i in range(31):
            a = v(.626-.012*i,.972+.048*cos(i*.47),.209*s)
            b = a+v(-.137,-.277+.079*sin(i*3),.119*s)
            lock(m,h,a,b,.032,s*Z,ash if i%4==0 else mane,wool,sin(i*3))
        for i in range(27):
            t = i/26
            p = v(.413-.089*t,1.004-.328*t,(.318+.017*t)*s)
            lock(m,h,p,p+v(-.154+.024*cos(i),-.191+.032*sin(3*i),.071*s),
                 .029,s*Z,mane,wool,.93*cos(i))
        for j in range(3):
            for i in range(30):
                x = -.532+.031*i
                p = v(x,.897+.197*x-.144*j,(.318-.312*x*x+.014*j)*s)
                end = p+v(-.154+.042*cos(i*3+j),-.371+.092*sin(i*4+j),
                          (.115-.028*j+.016*cos(i))*s)
                lock(m,0,p,end,.034,s*Z,ash if i%5==1 else mane,wool,1.23*sin(i*3))
    for j in range(3):
        for i in range(-16,17):
            t = i/16
            p = v(.271-.236*j,1.129-.084*j-.216*t*t,.263*t)
            q = p+v(-.336+.041*sin(i*7),-.241-.219*t*t+.06*cos(i),.149*t)
            lock(m,0,p,q,.041,Y+t*Z,ash if i%3 else mane,wool,sin(i*3))
    for i in range(-24,25):
        t = i/24
        p = v(.394,1.158-.133*t*t,.182*t)
        q = p+v(.375-.116*t*t,-.234+.044*cos(i*4),.081*t)
        lock(m,h,p,q,.035,X+Y,mane if i%3 else ash,mane,cos(i*4))
        strands(m,h,[p,p+v(.118,-.011,.033*t),p+v(.228-.032*t*t,-.061,.059*t),
            .9*q+.1*p+.067*Y,q+v(.019,-.063+.053*sin(i*3),.014*t)],
            .012,X+Y,mane,ash,1.7*cos(i*3))


def column(m, leg, foot, root, ankle, wool, mane):
    m.loft(leg,wool,[(ankle+(root-ankle)*t,r,w,col) for t,r,w,col in (
        (-.099,.103,.096,wool),(.02,.113,.108,mane),(.19,.121,.113,wool),
        (.43,.136,.123,mane),(.63,.142,.137,wool),(.83,.156,.143,mane),
        (1.01,.167,.153,wool),(1.24,.121,.114,wool))],24,FUR,smooth=3)
    m.loft(foot,'614e42',[(ankle+y*Y,r,w,col) for y,r,w,col in (
         (-.109,.141,.129,TAR),(-.104,.151,.133,'725949'),(-.089,.153,.127,'654f45'),
         (-.056,.144,.123,'58483f'),(-.048,.137,.116,'423531'),(-.038,.139,.118,'6b5548'),
         (-.029,.131,.112,'584842'),(.027,.109,.098,wool))],28,LEATHER,smooth=3)
    for i in range(-2,3):
        t = i*.51
        a = ankle+v(.133*cos(t),-.073,.114*sin(t))
        lump(m,foot,a,(.032,.036,.034),'998572',CLOTH,14)
    pelt(m,leg,ankle+.309*Y,.135,.126,.226,12,mane,wool,.031)
    pelt(m,leg,ankle+.153*Y,.128,.116,.173,14,wool,mane,.023)


def proportions(m):
    """Fit the flesh and clothing together, leaving bind pivots and sockets intact."""
    m.angle_normals = True
    name = m.name
    points = np.array(m.xyz)
    bones = np.array(m.bones)[:,0]

    def group(*parts):
        ids = [i for i,(bone,_,_) in enumerate(m.joints) if bone.split('_')[0] in parts]
        return np.isin(bones,ids)

    def shape(mask, centre, scale, offset=(0,0,0)):
        points[mask] = centre + (points[mask]-centre)*scale + offset

    skull = group('Skull','Jaw')
    y = points[:,1].copy()
    if name in ('harpy','fury'):
        # Long shin and a lean abdomen under the breast feathers. Let the
        # facial plane clear the mantle on both sides.
        shape(skull,v(.049,1.095),(.903,.96,.902),(.028,.014,0))
        shape(group('Body','Spine'),v(0,.84),(.89,.97,.902))
        shape(group('Talon','Toe'),v(0,.1),(.93,1,.914))
    elif name in ('roc','thunderbird'):
        shape(skull,v(.25,.898),(.863,.84,.83),(.023,.037,0))
        shape(group('Train'),v(-.323,.483),(1.2,1.1,1.18))
        shape(group('Wing','Forewing','Fan','Primary'),v(.10,.65),(1.09,1.135,1.11))
        shape(group('Talon','Toe'),v(0,.15),(1.18,1,1.17))
    elif name == 'mammoth':
        # Tall shoulder hump, rising forehead, and a slight forward sweep
        # below the tusk sockets.
        points[:,1] += .102*np.clip((y-.42)/.76,0,1)**2
        points[:,2] *= .936
        points[group('Tusk'),0] += .085*np.clip((points[group('Tusk'),0]-.75)/.48,0,1)
    elif name.endswith('behemoth'):
        shape(skull,v(.162,.868),(.863,.817,.843),(-.003,.049,0))
        # Uncover the weight-bearing thighs and taper the ribcage below
        # the shoulder blades. The giant claws keep their span.
        torso = group('Spine','Body','Neck')
        points[torso,1] += .102*np.clip((1.05-y[torso])/.48,0,1)
        shape(torso,v(-.1,.89),(.931,1.03,.928))
        shape(group('Thigh','Shin','Hoof'),v(-.022,.08),(1.15,1.12,1.22))
        shape(group('UpperArm','Elbow','Grip'),v(0,.89),(1.017,1.081,1.079))
    elif name.startswith(('wolf','centaur')):
        wolf = name.startswith('wolf')
        if wolf:
            mount = group('Bite') | np.isin(bones,[i for i,(key,_,_) in enumerate(m.joints)
                                                    if key=='Jaw_C_canine'])
            shape(mount,v(.481,.717),(1.04,.91,.86),(.02,.014,0))
            shape(skull & ~mount,v(.002,1.089),(.845,.926,.849),(.046,-.016,0))
            shape(group('Rider'),v(-.072,.627),(.945,1,.954))
        else:
            shape(skull,v(.283,1.089),(.893,.914,.88),(.002,.013,0))
            shape(group('Rider'),v(.209,.74),(.916,1.02,.867))
        # Tuck the belly and expose the cannon bones above the hoof.
        base = group('Body','Tail','Hock','Haunch','Hoof','Foreleg')
        points[base,1] += (.033 if wolf else .065)*np.interp(y[base],[.03,.34,.69],[0,1,0])
        shape(base,v(0,.54),(1.071,1,.95))
    else:
        # The underbite varies with ancestry. Taper the jaw behind the
        # tusks, shorten the snout of the giants, preserve the troll's hook.
        x0,y0,depth,height,breadth,lift = {
            'goblin':(.127,1.044,.819,.922,.831,.012),
            'hobgoblin':(.127,1.044,.804,.872,.823,.009),
            'orc':(.085,1.081,.881,.959,.892,.023),
            'orc-berserker':(.085,1.081,.906,.965,.92,.026),
            'ogre':(.085,1.081,.891,.947,.976,.014),
            'ogre-mage':(.085,1.081,.872,.944,.926,.031),
            'gnoll':(.166,1.044,.87,.866,.823,-.026),
            'troll':(.166,1.044,1.026,1.053,.917,.009),
            'cyclops':(.085,1.081,.827,.941,.88,.033),
            'cyclops-king':(.085,1.081,.807,.918,.871,.021)
        }[name]
        shape(skull,v(x0,y0),(depth,height,breadth),(.009,lift,0))
        points[skull,2] *= 1-.12*np.clip((y0-y[skull])/.123,0,1)
        # Raise belt and hem together for longer legs. Taper to zero at the
        # ankles and chest so armour, grips and the throwing stone stay seated.
        body = group('Body','Spine','Thigh','Shin','Hoof')
        rise = .061 if name.startswith('ogre') else .087
        points[body,1] += rise*np.interp(y[body],[.09,.315,.562,.926],[0,.66,1,0])
        waist = group('Body','Spine')
        taper = np.interp(y[waist],[.3,.57,.72,.92],[.9,1,.84,.21])
        points[waist,0] *= 1-(.2 if name=='troll' else .121)*taper
        points[waist,2] *= 1-(.183 if name.startswith('cyclops') else .113)*taper
        stance = 1.18 if name.startswith(('orc','cyclops')) else 1.109
        legs = group('Thigh','Shin','Hoof')
        points[legs,2] *= 1+(stance-1)*np.clip((.552-y[legs])/.253,0,1)
    m.xyz = list(points)
