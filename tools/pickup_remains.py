"""The fallen knight, modelled from the neck down, feet toward +Z."""
from math import cos, sin, pi

import numpy as np

from pickup_parts import bark, bone, color, faces, iron, rand, rod, rotate, sides


def armour_and_limbs(detailed):
    # All parts share a pose. The lighter cut skips narrow courses on the armour
    # and samples the same curved profiles at fewer points.
    steel, shadow, rust, edge = "77777b", "3e3739", "8c5032", "ac8257"
    hide, welt, sole = "683f2b", "865839", "332522"

    def panel(a, b, dye, slot):
        for i in range(1, len(a)):
            tint = color(dye)*rand(.89, 1.10)
            faces.append(([a[i-1], b[i-1], b[i], a[i]], tint, slot))

    def arch(rows, slot=iron, n=8, roll=0, fluted=False):
        # The raised keel and paired flutes converge at the narrow waist.
        # Tuck the sides against the mantle rather than closing the back.
        prev = None
        for x,y,z,w,h,point,dye in rows:
            row = []
            for j in range(n+1):
                a = (2*j/n-1)*1.71
                u, v = sin(a), cos(a)
                ridge = .0
                if fluted and detailed:
                    ridge = .007 if j == n//2 else .0035 if abs(j-n//2) == 2 else 0
                row.append((x+w*u, max(.0,y+h*v+roll*w*u+ridge), z+point*v**4))
            if prev:
                panel(prev, row, dye, slot)
            prev = row

    def boss(x,y,z,r):
        rim = [(x+r*cos(a*pi/3), y, z+r*sin(a*pi/3)) for a in range(6)]
        for i in range(6):
            faces.append(([rim[i],rim[i-1],(x,y+.79*r,z)],color(edge),iron))

    # Worn gorget, ridged cuirass and the pointed lower plate. The higher
    # shoulder pulls the line of the breast away from the hips.
    rod((0,.075,-.25),(-.007,.069,-.195),.022,"ad9371",6)
    arch([(-.002,.063,-.233,.039,.037,.006,shadow),
          (-.006,.058,-.226,.075,.059,.013,rust),
          (-.007,.058,-.218,.082,.062,.015,edge),
          (-.009,.055,-.208,.095,.075,.012,"44444c"),
          (-.012,.052,-.177,.105,.099,.009,steel),
          (-.012,.050,-.129,.102,.107,0,"575961"),
          (-.011,.053,-.080,.087,.081,-.009,"4e4b50"),
          (-.007,.050,-.061,.081,.075,-.011,shadow)],
         n=12 if detailed else 8, roll=-.21, fluted=True)
    arch([(-.010,.061,-.085,.087,.077,-.033,"493a31"),
          (-.008,.062,-.079,.089,.080,-.033,edge),
          (-.004,.055,-.054,.078,.073,-.015,"58535a"),
          (.000,.052,-.025,.073,.064,-.004,"4e4745"),
          (.003,.048,-.017,.076,.064,0,rust)],
         n=12 if detailed else 8, roll=-.12, fluted=True)

    # A scuffed leather baldric passes behind the buckle and under the hand.
    # Let the binding follow the convex front of the cuirass.
    prev = None
    for x,y,z in [(-.089,.096,-.218),(-.079,.138,-.194),(-.062,.159,-.168),
                  (-.040,.168,-.138),(-.012,.165,-.110),(.010,.146,-.082),
                  (.028,.128,-.052),(.043,.107,-.028)]:
        row = [(x+t,y+.003*(1-abs(t)/.012)-.30*t,z-.86*t)
               for t in ((-.012,-.009,.009,.012) if detailed else (-.012,0,.012))]
        if prev:
            for i in range(len(row)-1):
                panel(prev[i:i+2],row[i:i+2],welt if i==0 and detailed else hide,bark)
        if detailed:
            boss(x,y+.002,z,.0038)
        prev = row

    # Slung belt, oxidised D buckle and the tongue passing through its frame.
    arch([(.000,.050,-.039,.074,.068,0,hide),(.001,.049,-.035,.078,.071,0,welt),
          (.005,.046,-.004,.083,.069,0,hide),(.005,.046,.001,.083,.067,0,sole)],
         bark,10 if detailed else 6,roll=.087)
    buckle = [(-.041,.117,-.035),(-.009,.124,-.035),(.000,.125,-.021),
              (-.009,.123,-.007),(-.041,.117,-.007)]
    for i, p in enumerate(buckle):
        rod(buckle[i-1],p,.004,"b68950",4)
    if detailed:
        rod((-.032,.121,-.021),(.003,.128,-.021),.0025,"b68950",4)
        for x in (.021,.043):
            boss(x,.121-(x-.020)*.43,-.021,.0045)

    # Opposite roll at the hips. Overlapping tassets follow each thigh.
    arch([(.003,.039,-.009,.083,.058,.001,shadow),(.008,.038,.045,.099,.047,.015,"484041"),
          (.017,.025,.089,.096,.030,.018,"322b2a")],iron,8 if detailed else 5,.082)
    for s in sides:
        skirt = len(faces)
        x = .005+s*.047
        for k in range(3 if detailed else 2):
            z = -.003+k*(.029 if detailed else .041)
            h = .073-.30*z
            arch([(x,h,z,.039,.030,.004,shadow),
                  (x,h-.004,z+.008,.043,.033,.004,shadow),
                  (x,h-.011,z+(.032 if detailed else .044),.046,.028,.009,
                   "744539" if k == 1 and s < 0 else "565258"),
                  (x,h-.015,z+(.036 if detailed else .048),.046,.028,.009,"996244")],
                 iron,6 if detailed else 5,s*.096)
            if detailed:
                boss(x-s*.026,h+.013,z+.022,.0045)
        rotate(skirt,.44 if s>0 else -.10, 1, (x,0,.002))

    def limb(path, n, slot=bone):
        # Sweep a half-round cross section along each bend, including the
        # lateral bow of an ulna and the changing width at the joints.
        prev = None
        for i,(p,w,h,dye) in enumerate(path):
            a = path[max(i-1,0)][0]
            b = path[min(i+1,len(path)-1)][0]
            dx,dz = b[0]-a[0], b[2]-a[2]
            side = np.array([dz,0,-dx])/(dx*dx+dz*dz)**.5
            row = [np.asarray(p)+w*sin(t)*side+[0,h*cos(t),0]
                   for t in np.linspace(-1.77,1.77,n+1)]
            if prev:
                panel(prev,row,dye,slot)
            prev = row

    ivory, joint = "e0cba3","c3a778"

    def tatters(start, end, width, reach):
        # A sleeve or breech sags off the bone. Slits follow the folds and
        # only a few of the loose ends reach the joint.
        a = np.array(start)
        axis = np.subtract(end, a)
        side = np.array([axis[2], 0, -axis[0]])
        side /= np.linalg.norm(side)
        lengths = (.12, .02, .25, -.06, -.15, .16, .04, -.12, .22, .09, -.12, .18, .06)
        prev = None
        for u,w,tint in [(0, .92, "392827"),(.25, 1.07, "725046"),(.38, 1.03, "503632"),
                         (.59, 1.14, "8c5c43"),(.82, .93, "6c4a3f"),(1, .84, "8d6a52")]:
            row = []
            for j,tear in enumerate(lengths):
                angle = (j-6)*.334
                t = .19 + u*(reach-.19) + tear*u**4
                fold = width*w*(1+.13*sin(j*2.7-u*4))
                p = a + t*axis + side*fold*sin(angle)
                p[1] = max(.002,p[1]+fold*cos(angle)-width*(.12+max(0,tear)*u**2))
                row.append(p)
            if prev:
                panel(prev,row,tint,"cloth")
            prev = row

    def shaft(a,b,r,bow=0):
        a,b = np.array(a),np.array(b)
        path = []
        for t,w,dye in [(0,1.13,joint),(.065,1.45,joint),(.22,.85,"dac295"),
                        (.55,.70,ivory),(.84,.94,ivory),(.956,1.52,"cdaf84"),(1,1.3,joint)]:
            if not detailed and t in (.065,.55,.956):
                continue
            p = a*(1-t)+b*t+sin(pi*t)*np.array([bow,.002,bow*.23])
            path.append((p,w*r,.92*w*r,dye))
        limb(path,5 if detailed else 3)

    def hand(wrist, direction, s):
        # The palm is a fan of metacarpals. Fold the short thumb against
        # the index finger and curl the outer digits progressively inward.
        along = np.array(direction)
        across = np.array([along[2],0,-along[0]])
        across /= np.linalg.norm(across)
        palm = wrist+along*.18
        limb([(wrist,.014,.010,joint),(palm,.018,.011,ivory)],4)
        for i in range(5):
            thumb = i == 4
            d = s*(i-1.5)
            root = palm + across*d*.005
            knuckle = wrist + along*(.34 if thumb else .48) + across*d*.012
            length = (.39,.48,.54,.51,.28)[i]
            end = knuckle + along*length + across*d*.003
            # The outer fingers curl inwards first. Keep the thumb apart.
            if not thumb:
                end += across*s*(.009-.003*i)
                end[1] -= .004*(3-i)
            bend = (knuckle+end)*.5 + [0,.012-.001*i,0]
            path = [(root,.0048,.0048,joint),(knuckle,.0055,.006,ivory),
                    (bend,.0045,.0048,ivory),(end,.0035,.0035,joint)]
            if detailed:
                path.insert(1,((root+knuckle)*.5,.0035,.004,ivory))
                path.insert(-1,((bend+end)*.5+along*.048,.0032,.004,ivory))
            limb(path,3 if detailed else 2)

    # Layered spaulders sit at different pitches. On the lower side the
    # elbow has fallen outwards and the fingertips rest on the breastplate.
    for s,shoulder,elbow,wrist,reach in [
            (-1,(-.111,.079,-.181),(-.212,.046,-.046),(-.315,.035,.075),(-.017,-.004,.088)),
            ( 1,( .090,.056,-.179),( .218,.043,-.043),( .103,.124,-.122),(-.095,.045,-.032))]:
        x,y,z = shoulder
        shaft(shoulder,elbow,.012,s*.007)
        sleeve = len(faces)
        arch([(x,y-.012,z-.052,.019,.010,0,shadow),
              (x,y-.012,z-.041,.044,.058,.007,"624840"),
              (x,y-.013,z-.008,.056,.076,.001,"636268"),
              (x,y-.014,z+.017,.054,.070,.009,"45444b"),
              (x,y-.014,z+.022,.055,.069,.009,"a07048")],
             iron,10 if detailed else 8)
        # Upturned guards along the neck side. Their ridges echo the gorget.
        if detailed:
            lip = None
            for u in (-.039,-.021,.001,.025):
                h = y+.055-16*(u+.004)**2
                row = [(x-s*.040,h-.013,z+u),(x-s*.033,h+.018,z+u),
                       (x-s*.028,h+.019,z+u),(x-s*.020,h-.007,z+u)][::-s]
                if lip:
                    for j,tint in enumerate((rust,edge,steel)):
                        panel(lip[j:j+2],row[j:j+2],tint,iron)
                lip = row
        for k in range(2 if detailed else 1):
            t = z+.018+.023*k
            r = .049-.006*k
            h = y-.016-.005*k
            arch([(x,h,t,r,.055-.006*k,.006,shadow),
                  (x,h,t+.008,r,.059-.006*k,.006,shadow),
                  (x,h-.004,t+(.026 if detailed else .045),r-.003,.053-.006*k,.007,
                   "724234" if s < 0 and k else "535055"),
                  (x,h-.008,t+(.029 if detailed else .048),r-.003,.053-.006*k,.007,"986d49")],
                 iron,7 if detailed else 4)
        if detailed:
            for d in sides:
                boss(x+.025*d,y+.050,z+.013,.005)
        rotate(sleeve,.62*s,1,shoulder)
        if detailed and s < 0:
            tatters(shoulder,elbow,.039,.78)
        elbow,wrist = np.array(elbow),np.array(wrist)
        across = np.array([wrist[2]-elbow[2],0,elbow[0]-wrist[0]])
        across /= np.linalg.norm(across)
        for d in sides:
            shaft(elbow+d*.009*across,wrist+d*.007*across,.007,d*.004)
        x,y,z = elbow
        arch([(x,y,z-.016,.008,.007,0,joint),(x,y,z-.004,.016,.017,0,ivory),
              (x,y,z+.009,.016,.014,0,joint),(x,y,z+.015,.008,.006,0,"af906c")],
             bone,6 if detailed else 4)
        # A collapsed vambrace hugs the lower third of the exposed forearm.
        a = elbow*.40+wrist*.60
        b = elbow*.11+wrist*.89
        path = [(a,.023,.016,hide),(.93*a+.07*b,.024,.021,welt),
                (.80*a+.20*b,.021,.022,sole),(.12*a+.88*b,.020,.020,hide),
                (b,.021,.018,welt)]
        limb(path,7 if detailed else 4,bark)
        hand(wrist,reach,s)

    # The relaxed knee rolls out and the sole drops to one side. The other
    # leg remains almost straight. Keep a sliver of air between tibia and fibula.
    for s,hip,knee,ankle in [
            (-1,(-.044,.063,.048),(-.074,.042,.277),(-.080,.028,.491)),
            ( 1,( .059,.068,.043),( .205,.090,.202),( .166,.027,.406))]:
        shaft(hip,knee,.016,-s*.008)
        if detailed:
            tatters(hip,knee,.042,.86 if s < 0 else .60)
        knee,ankle = np.array(knee),np.array(ankle)
        shaft(knee,ankle,.012,-s*.004)
        lateral = np.array([s*.020,-.006,.003])
        shaft(knee+lateral,ankle+lateral*.71,.006,s*.003)
        # Condyles and patella cover the crossing of the long bones.
        x,y,z = knee
        arch([(x,y,z-.025,.014,.011,0,joint),(x,y,z-.008,.023,.024,0,"cab089"),
              (x,y,z+.007,.021,.022,0,ivory),(x,y,z+.024,.012,.009,0,joint)],
             bone,6 if detailed else 4)

        if detailed and s < 0:
            # One greave survives. Hammered poleyn, rolled lip, exposed
            # leather binding, then a tapering front ridge over the shin.
            x -= .007
            arch([(x,y,z-.039,.026,.026,0,shadow),(x,y,z-.029,.039,.037,0,edge),
                  (x,y,z-.022,.040,.038,0,rust),(x,y,z-.005,.043,.045,0,"8d8a82"),
                  (x,y,z+.016,.041,.039,.004,"666471"),(x,y,z+.026,.036,.034,.006,edge),
                  (x,y,z+.033,.036,.030,.005,shadow)],n=10,roll=.21,fluted=True)
            boss(x+.028,y+.035,z,.006)
            arch([(x,y,z+.021,.032,.029,0,sole),(x,y,z+.038,.035,.032,0,welt),
                  (x,y,z+.046,.036,.036,0,edge),(x,y,z+.052,.036,.037,0,steel),
                  (x,y-.008,z+.116,.028,.031,0,"676572"),
                  (x,y-.009,z+.126,.029,.031,0,hide),(x,y-.010,z+.133,.028,.030,0,welt),
                  (x,y-.011,z+.152,.026,.029,0,rust),(x,y-.012,z+.156,.024,.027,0,edge)],
                 n=8,roll=.19,fluted=True)

        # Collapsed leather upper, folded cuff, narrow instep and a sewn sole.
        boot = len(faces)
        x,y,z = ankle
        arch([(x,.013,z-.062,.026,.041,0,sole),(x,.010,z-.051,.033,.054,.003,welt),
              (x,.011,z-.035,.032,.046,.002,hide),(x,.009,z-.029,.029,.047,0,sole),
              (x,.006,z-.022,.026,.045,0,"824e32"),(x,.006,z-.015,.028,.041,0,"583429"),
              (x,.003,z,.026,.051,0,"744428"),(x,.003,z+.021,.025,.044,0,"492c21")],
             bark,7 if detailed else 4)
        toe = len(faces)
        arch([(x,.004,z-.017,.025,.045,0,hide),(x,.006,z+.013,.027,.056,0,"593624"),
              (x,.007,z+.038,.024,.042,0,"71412c"),(x,.006,z+.047,.028,.043,0,"49291d"),
              (x,.004,z+.066,.030,.038,0,"795038"),(x,.006,z+.082,.028,.034,0,"603821"),
              (x+.004*s,.010,z+.101,.018,.023,0,"61402c"),
              (x+.006*s,.019,z+.112,.009,.006,0,sole)],
             bark,8 if detailed else 5,.24*s)
        if detailed:
            for d in sides:
                rim = [(x+d*w,.001+lift,z+t) for t,w,lift in
                       [(-.014,.028,0),(.025,.027,0),(.060,.031,0),(.084,.029,.002),
                        (.102,.019,.008),(.112,.009,.014)]]
                panel(rim[::d],[(a,h+.011,b) for a,h,b in rim[::d]],welt,bark)
                panel([(x,h,b) for a,h,b in rim[::d]],rim[::d],sole,bark)
        rotate(toe,s*(.67 if s<0 else 1.05),1,ankle)
        rotate(boot,s*(.19 if s<0 else -.14),1,ankle)
