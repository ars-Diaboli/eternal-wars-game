"""The traveller's wagon. The pickup exporter supplies its final yaw and fit."""
from math import cos, pi, sin, tau

import numpy as np

from pickup_parts import (bark, beam, bone, box, bronze, color, faces, honey, iron,
                          oak, rand, rod, sides, strip)


def _wheel(x, z, r):
    # As on the rural hoop wagon, the felloes sit under a continuous iron tyre.
    # Sweep both in one closed section, with a bright chamfer on the outside.
    def point(a, width, radius):
        return (x+width, r+radius*sin(a), z+radius*cos(a))

    section = [(-.022, r-.023, bark), (-.022, r-.006, oak), (-.017, r, iron),
               (.017, r, "665755"), (.022, r-.006, iron), (.022, r-.023, oak)]
    for i in range(16):
        a, b = i*tau/16, (i+1)*tau/16
        for j, (u, radius, finish) in enumerate(section):
            v, inner, _ = section[j-1]
            pts = [point(a,v,inner), point(a,u,radius), point(b,u,radius), point(b,v,inner)]
            faces.append((pts, color(finish)*rand(.72,1.14), finish))
    for i in range(8):
        a = i*tau/8+.15
        beam(point(a,0,.022), point(a,0,r-.018), .016, oak)
    rod((x-.032,r,z), (x+.032,r,z), .033, bark)
    sign = 1 if x > 0 else -1
    rod((x+sign*.026,r,z), (x+sign*.042,r,z), .024, iron, 6)


def _chassis():
    for z, r in ((-.205,.151), (.186,.124)):
        box(0,r,z,.574,.039,.045,bark)
        for s in sides:
            _wheel(s*.285,z,r)
            box(s*.151,.5*(.176+r),z,.049,.204-r,.074,bark)
    for i in range(6):
        box((i-2.5)*.074,.190,0,.072,.036,.604,oak if i%2 else bark)
    for s in sides:
        for i in range(3):
            box(s*.220,.230+i*.048,0,.024,.045,.610,oak if i%2 else "854122")
        for z in (-.287,-.109,.061,.274):
            box(s*.237,.275,z,.021,.203,.029,bark)
            box(s*.238,.348,z,.027,.039,.032,iron)
        # Shafts fall away from the axle to iron shoes at rest on the ground.
        a = np.array([s*.141,.153,.187])
        b = np.array([s*.167,.020,.602])
        beam(a,b,.034,oak)
        for t in (.33,.96):
            p = a+t*(b-a)
            beam(p-.041*(b-a),p+.041*(b-a),.044,"665755")
    for i in range(3):
        box(0,.230+i*.048,-.294,.420,.044,.024,oak)
    box(0,.228,.296,.448,.048,.027,bark)
    box(0,.098,.373,.325,.031,.029,"854122")


def _cargo():
    # The torn side opens onto a small hooped cask and two strapped bedrolls.
    def cask(y):
        return (.096,y,.179)

    strip(cask(.207),cask(.398),oak,[(0,.079),(.44,.094),(.64,.093),(1,.079)],12)
    for y, r in ((.233,.086),(.355,.091),(.388,.084)):
        # Open bands sit flush against the staves.
        def edge(i, dy):
            return (.096+r*cos(i*tau/12),y+dy,.179+r*sin(i*tau/12))
        for i in range(12):
            pts = [edge(i,-.009),edge(i,.009),edge(i+1,.009),edge(i+1,-.009)]
            faces.append((pts,color("665755"),iron))
    for i in range(-2,3):
        reach = (.074**2-(.027*i)**2)**.5
        box(.096,.399,.179+i*.027,2*reach,.008,.025,"854122" if i%2 else oak)
    rod((.121,.4,.182),(.121,.414,.182),.013,bark,6)
    for x, y, dye in ((-.109,.269,"374559"),(-.091,.372,"792e2a")):
        def end(z):
            return (x,y,z)
        strip(end(-.133),end(.277),dye,[(0,.061),(.78,.059),(.95,.066),(1,.054)],10)
        for z in (.051,.192):
            rod(end(z-.012),end(z+.012),.064,"63341e")
            box(x,y+.064,z,.033,.009,.024,bronze)
        rod(end(.275),end(.281),.042,"492321",8)
        rod(end(.280),end(.284),.025,dye,8)


def _hood():
    # Drape the cloth between the bows like the rural canvas wagon. Cut the
    # leading panel short in the middle and let its broken ends hang inward.
    rear, front = -.297, .055
    count = 20

    def arch(i, z, radius):
        a = i*pi/count
        return (-radius*cos(a), .349+radius*sin(a), z)

    # Upright bows only show where the cover ends. The forward bow has snapped
    # off above the right sideboard.
    for z, start, stop in ((rear,0,count), (front,0,count), (.236,0,5), (.236,17,count)):
        profile = [(-.011,.209),(-.011,.231),(.011,.231),(.011,.209)]
        for i in range(start,stop):
            for j, (dz,r) in enumerate(profile):
                last, inner = profile[j-1]
                pts = [arch(i,z+last,inner), arch(i,z+dz,r),
                       arch(i+1,z+dz,r), arch(i+1,z+last,inner)]
                faces.append((pts,color(oak if j==2 else bark),oak))
        if start or stop < count:
            tip = stop if stop < count else start
            cut = [arch(tip,z+d,r) for d,r in profile]
            faces.append((cut[::-1] if start else cut,color(honey),oak))

    # Each raised seam is bound with a narrow strip of faded oxblood cloth.
    rows = []
    for j in range(17):
        z = rear+j*(front-rear)/16
        sag = sin(pi*j/8)**2
        row = []
        for i in range(count+1):
            pleat = .008*sin(i*2.7+j*.37)+.005*sin(i*1.1-j*.43)
            radius = .241+sag*(pleat-.027)+rand(-.003,.003)
            row.append(arch(i,z+.003*sin(i*1.7+j),radius))
        rows.append(row)
    torn = [.159,.132,.179,.104,.129,.054,.096,.082,.046,.017,.041,
            .011,.027,.068,.084,.057,.127,.106,.161,.155,.190]
    for t in (.43,.84,1):
        row = []
        for i, length in enumerate(torn):
            p = np.array(rows[16][i])
            p += (t*.012*sin(2.1*i), -length*t*t*(.46+.33*sin(i*2.3)), t*length)
            row.append(p)
        rows.append(row)

    # A contrasting repair and a second split where the lining still holds.
    split = []
    for j, width in enumerate((0,.24,.63,.36,.19,0),10):
        p = np.array(rows[j][12])
        offset = width*np.array([.032,.009,.002])
        split.append((p-offset,p+offset))
        fold = p-(0,.034,0)
        if j > 10:
            for i, s in ((11,1),(13,-1)):
                pts = [rows[j-1][i],rows[j][i],fold,previous]
                faces.append((pts[::s],color("523320"),bone))
        previous = fold
    for j,(a,b) in enumerate(zip(rows,rows[1:])):
        for i in range(count):
            binding = j in (0,8,15)
            dye = "723633" if binding else "b3824e" if j in (1,7,18) else bone
            if 3 <= j <= 6 and 5 <= i <= 7:
                dye = "9c7854"
            shade = (.76+.15*cos(j*pi/4)+.09*sin(i+j*.51))*rand(.92,1.06)
            pts = [a[i],b[i],b[i+1],a[i+1]]
            if i in (11,12) and 10 <= j < 15:
                u, v = split[j-10][i-11], split[j-9][i-11]
                if i == 11:
                    pts[2:] = [v,u]
                else:
                    pts[:2] = [u,v]
                shade *= .68
            faces.append((pts,color(dye)*shade,bone))
            if j >= 16:
                faces.append((pts[::-1],color("855438")*.69,bone))
        for i,s in ((0,-1),(count,1)):
            a0 = (s*.229,.299+.018*cos(j*.79),a[i][2])
            b0 = (s*.229,.299+.018*cos((j+1)*.79),b[i][2])
            pts = [a[i],b[i],b0,a0]
            faces.append((pts[::s],color("af8158")*rand(.7,1.03),bone))

    for j in (3,7):
        for i in range(5,8):
            p = (np.array(rows[j][i])+rows[j][i+1])*.5
            beam(p+(-.006,.003,-.012), p+(.004,.003,.012),.006,"e6bf87")
    for s in sides:
        for j in (1,8,15):
            p = rows[j][0 if s < 0 else -1]
            rod(p,(s*.232,.269,p[2]+.024),.007,"915a32",5)


def wagon():
    _chassis()
    _cargo()
    _hood()
