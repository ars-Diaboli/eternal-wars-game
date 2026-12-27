"""Exposed gold coin stacks and the open oak treasure chest."""
from math import cos, pi, sin, tau

import numpy as np

from pickup_parts import box, bronze, color, dark, faces, gold, oak, rand, rng, rod, rotate, sides


def coins():
    # Share the narrow contact ring between coins. On tall stacks only the
    # uppermost pieces need a second bevel underneath the overhanging lip.
    def stack(x, z, r, count=1, base=0, lean=0, turn=0):
        start = len(faces)
        phase = rand(0, tau)
        angles = [phase+i*tau/12 for i in range(12)]
        y = base

        def ring(radius, height):
            return [(cx+r*radius*k*cos(t), height, cz+r*radius*k*sin(t))
                    for t, k in zip(angles, wear)]

        def band(a, b, dye):
            for i in range(len(a)):
                faces.append(([a[i-1], b[i-1], b[i], a[i]], color(dye)*rand(.84,1.08), gold))

        for i in range(count):
            cx, cz = x+rand(-.006,.006), z+rand(-.006,.006)
            wear = [rand(.962,1.025) for _ in angles]
            wear[rng.randrange(12)] = .925
            thick = r*rand(.258,.28)
            if not i:
                contact = ring(.88, y)
                faces.append((contact, color("7b4316"), gold))
            shoulder = ring(1, y+thick*.72)
            if i < count-1:
                band(contact, shoulder, rng.choice(("a66825","b17a2f","945a22")))
            else:
                foot = ring(1, y+thick*.22)
                band(contact, foot, "8c4817")
                band(foot, shoulder, rng.choice(("d08a31","ecac45","c58230")))
            y += thick
            lip = ring(.88, y)
            band(shoulder, lip, "ffda76")
            contact = lip

        # Leave a dark dished field around an eight-ray sun struck off centre.
        field = ring(.77, y-.032*r)
        band(lip, field, "9e5419")
        faces.append((field[::-1], color("c37b2a"), gold))
        angle = rand(0,tau)
        ray = [.69, .34, .55, .34] * 4

        def sun(radius, height):
            return [(cx+r*(.03+radius*k*cos(angle+i*tau/16)), y+height*r,
                     cz+r*radius*k*sin(angle+i*tau/16)) for i,k in enumerate(ray)]

        stamp = sun(.82,.011)
        band(sun(1,-.032), stamp, "e6a141")
        for i in range(len(stamp)):
            faces.append(([stamp[i],stamp[i-1],(cx,y+.041*r,cz)],color("ffdb75"),gold))
        if lean:
            rotate(start, lean, axis=0, pivot=(x,base,z))
            rotate(start, turn, pivot=(x,base,z))

    stack( .041,-.122,.116,10)
    stack(-.194,-.022,.112,5)
    stack( .192, .061,.111,3)
    stack(-.024, .100,.088,2)
    stack(-.136,-.257,.106,2)
    stack( .237,-.233,.103,2)
    stack(-.244, .196,.103,2)
    stack( .203, .273,.098,2)
    stack(-.051, .265,.100,base=.023,lean=.28,turn=.59)
    stack( .073, .175,.112,base=.091,lean=.72,turn=.31)
    stack( .248,-.068,.097,base=.061,lean=.454,turn=3.0)
    stack(-.200, .128,.113,base=.108,lean=.94,turn=-.14)


def chest():
    # Build exposed courses only. Rings wind toward the last (visible) cap.
    first = len(faces)
    patina, brass, burnish = "78472f", "be8447", "f7cc80"

    def panel(pts, tint, finish=bronze):
        faces.append((pts, color(tint), finish))

    def band(a, b, tint, finish=bronze):
        for i in range(len(a)):
            panel([a[i-1], a[i], b[i], b[i-1]], tint, finish)

    def course(w, d, y):
        return [(s*x, y, s*z) for s in sides
                for x, z in ((w,d-.028), (w,.028-d), (w-.028,-d), (.028-w,-d))]

    # Recessed oak boards between the flared foot and the lip of the coffer.
    row = course(.388, .241, .045)
    for i, tint in enumerate(("734128", "955534", "80412b")):
        y = .045 + i*.073
        for dy, inset, shade in ((.063,0,tint), (.068,.009,"452427"), (.073,0,"a46639")):
            edge = course(.388-inset, .241-inset, y+dy)
            band(row, edge, shade, oak)
            row = edge
    for sections in [
        [(0,.006,patina), (.016,.021,brass), (.037,.021,patina), (.045,0,burnish)],
        [(.264,0,patina), (.271,.021,patina), (.291,.021,brass),
         (.303,.010,burnish), (.303,-.021,brass), (.269,-.021,patina)]]:
        y, extra, _ = sections[0]
        row = course(.388+extra, .241+extra, y)
        for y, extra, tint in sections[1:]:
            edge = course(.388+extra, .241+extra, y)
            band(row, edge, tint)
            row = edge

    # Strap irons, punched brass studs and hinge knuckles.
    for s in sides:
        for x in (-.338,-.235,.235,.338):
            for i, (y, w) in enumerate(((.034,.035), (.092,.021), (.213,.021), (.28,.035))):
                edge = [(x+s*u,y,s*z) for u, z in ((-w,.236),(-.74*w,.256),(.74*w,.256),(w,.236))]
                if i:
                    for k, tint in enumerate((brass,patina,burnish)):
                        panel([row[k], row[k+1], edge[k+1], edge[k]], tint)
                row = edge
            for y in (.072,.235):
                rim = [(x+.015*cos(i*tau/6), y+s*.015*sin(i*tau/6), s*.255) for i in range(6)]
                for i in range(6):
                    panel([rim[i-1],rim[i],(x,y,s*.269)],burnish)
        x = s*.235
        rod((x-.067,.299,-.251), (x+.067,.299,-.251), .032, bronze, 8)
        rod((x-.026,.299,-.251), (x+.026,.299,-.251), .036, gold, 8)

        # Drop handles seated on the short sides.
        for z in (-.089,.089):
            rod((s*.378,.208,z), (s*.438,.208,z), .029, bronze, 7)
        for i, t in enumerate(np.linspace(.5*pi,1.5*pi,9)):
            edge = [(s*(.418+.015*cos(a)), .208+(.118+.015*sin(a))*cos(t),
                     (.089+.015*sin(a))*sin(t)) for a in np.arange(5)*tau/5][::s]
            if i:
                band(row,edge,brass)
            row = edge

    # A ridged strip winds back on itself at the tip of each scroll.
    def scroll(s, path, surface):
        path = np.array(path)
        for i, (p, tangent) in enumerate(zip(path, np.gradient(path, axis=0))):
            u, v = tangent * (.014-.009*i/len(path)) / np.linalg.norm(tangent)
            edge = [surface(*(p+(-v,u)), -.003), surface(*p, .014), surface(*(p+(v,-u)), -.003)]
            if i:
                for k, tint in enumerate((burnish,brass)):
                    panel([row[k],row[k+1],edge[k+1],edge[k]][::s], tint)
            row = edge

    for s in sides:
        scroll(s, [(.046,.22),(.113,.24),(.166,.226),(.198,.19),(.201,.145),(.179,.101),
                (.14,.082),(.098,.096),(.089,.136),(.115,.161),(.148,.149),(.144,.126)],
               lambda u,v,h: (s*u,v,.241+h))

    # Shield-shaped escutcheon with a keyhole in the recessed face.
    shield = [(0,.069),(.066,.123),(.083,.222),(.067,.281), (0,.311),
              (-.067,.281),(-.083,.222),(-.066,.123)]
    row = [(x,y,.236) for x,y in shield]
    for z, scale, tint in ((.278,1,patina),(.293,.83,burnish),(.29,.7,patina)):
        edge = [(x*scale,.2+(y-.2)*scale,z) for x,y in shield]
        band(row, edge, tint)
        row = edge
    panel(row, brass)
    panel([(.028*cos(i*tau/8),.221+.028*sin(i*tau/8),.292) for i in range(8)],"1b1018",dark)
    panel([(-.019,.15,.293),(.019,.15,.293),(.007,.212,.293),(-.007,.212,.293)],"1b1018",dark)

    # A single arched skin. The hoops share their edges with the staves.
    def arch(x, t, h):
        return x, .298+(.154+h)*sin(t), (.25+h)*cos(t)

    lid = len(faces)
    shoulder = [(.204,0),(.213,.018),(.257,.018),(.266,0),
                (.349,0),(.358,.015),(.395,.015),(.404,.004)]
    rails = [(-x,h) for x,h in reversed(shoulder)] + shoulder
    inlay = [burnish,patina,brass,None,burnish,patina,brass]
    arc = np.linspace(0,pi,11)
    for j,t in enumerate(arc):
        edge = [arch(x,t,h) for x,h in rails]
        if j:
            for i,tint in enumerate(inlay + [None] + inlay[::-1]):
                board = ("87452a","613226","7c4027")[j%3]
                panel([row[i], row[i+1], edge[i+1], edge[i]], tint or board, bronze if tint else oak)
        row = edge
    for s in sides:
        row = [arch(.404*s,t,.004) for t in arc[::-s]]
        edge = [arch(.412*s,t,-.022) for t in arc[::-s]]
        band(row,edge,brass)
        panel(edge,"663629",oak)
        scroll(s, [(.07,-.14),(.116,-.094),(.161,-.064),(.191,-.012),(.191,.052),(.168,.103),
                (.12,.131),(.077,.116),(.057,.07),(.074,.029),(.113,.018),(.136,.04),(.122,.07)],
               lambda u,v,h: arch(s*u,1.31+v/.216,h))
        for t in arc[1:9:3]:
            rod(arch(s*.235,t,.015), arch(s*.235,t,.031), .012, bronze, 5)
    panel([(-.404,.298,-.254),(.404,.298,-.254),(.404,.298,.254),(-.404,.298,.254)],"481a23",dark)
    box(0,.302,.25,.811,.045,.038,bronze)
    box(0,.283,.257,.809,.014,.026,gold)
    box(0,.302,-.25,.811,.02,.036,bronze)
    rotate(lid,-.98,0,(0,.298,-.25))

    # Swept wings on the clasp.
    for s in sides:
        for i, (x, y, z, w) in enumerate(((.068,.712,-.141,.053), (.148,.73,-.113,.049),
                                           (.236,.742,-.089,.029), (.317,.716,-.061,.001))):
            edge = [(s*x,y-.026,z+w), (s*x,y+.009,z), (s*x,y-.026,z-w)]
            if i:
                for k, tint in enumerate((brass,burnish)):
                    panel([row[k],edge[k],edge[k+1],row[k+1]][::s],tint)
            row = edge

    # Cut the crown into alternating pale and dark facets. Keep the teal crest static.
    def ring(x,y,z,w,d):
        return [(x+w*cos(i*pi/4),y,z-d*sin(i*pi/4)) for i in range(8)]

    def jewel(x,y,z,w,d,tint,finish):
        edge = ring(x,y,z,w,d)
        table = ring(x,y+.419*w,z,w*.41,d*.41)
        band(ring(x,y-.68*w,z,w*.57,d*.57),edge,tint,finish)
        for i in range(8):
            faces.append(([edge[i-1],edge[i],table[i]],color(tint)*rand(.36,1.35),finish))
            faces.append(([edge[i-1],table[i],table[i-1]],color(tint)*rand(1.1,2.1),finish))
        panel(table,tint,finish)

    row = ring(0,.607,-.145,.108,.085)
    for y,r,tint in ((.712,.144,brass),(.738,.118,burnish),(.74,.092,patina)):
        edge = ring(0,y,-.145,r,r*.79)
        band(row,edge,tint)
        row = edge
    panel(row,brass)
    jewel(0,.751,-.145,.096,.076,"23958b",dark)

    # A low mound supports the loose coins, with only their faces and
    # turned edges visible. Spills on the ground use the static fittings.
    edge = course(.369,.222,.27)
    row = course(.337,.187,.307)
    band(edge,row,"9c5824","coins")
    panel(row,"bb7629","coins")

    def sovereign(x,y,z,r,finish,raised=True):
        rim = ring(x,y,z,r,r)
        foot = y - (.016 if finish == bronze else .036)
        band(ring(x,foot,z,r,r), rim, "ab6524", finish)
        if raised:
            field = ring(x,y-.005,z,r*.77,r*.77)
            band(rim,field,"ffdc7f",finish)
            rim = field
        panel(rim,rng.choice(("db9a38","f1bb48","ffe28c","e9ac4b")),finish)

    for j in range(4):
        for i in range(7):
            x = (i-3)*.095+rand(-.009,.009)+(.01 if j%2 else -.01)
            z = (j-1.5)*.103+rand(-.011,.011)
            y = .324+.019*((i+j)%2)+rand(-.004,.004)
            start = len(faces)
            sovereign(x,y,z,rand(.052,.062),"coins",(i+2*j)%5 < 2)
            rotate(start,rand(-.22,.22),0,(x,y,z))
            rotate(start,rand(-.15,.15),2,(x,y,z))
    for x,z,w,d,tint in [(-.265,.042,.044,.058,"235497"),(-.157,.112,.049,.048,"a31b37"),
                         (.038,.067,.059,.071,"128163"),(.213,.129,.054,.04,"9d1634")]:
        start = len(faces)
        jewel(x,.365,z,w,d,tint,"jewels")
        rotate(start,rand(-.45,.45),2,(x,.365,z))
    for x,z,y in [(-.264,.323,.016),(-.171,.403,.016),(-.121,.328,.016),
                  (-.162,.354,.032),(-.041,.362,.016),(.134,.314,.016)]:
        sovereign(x,y,z,.048,bronze)

    # Match the one-tile proportions after the standard .41 radian turn.
    for i in range(first,len(faces)):
        pts, tint, finish = faces[i]
        faces[i] = (np.asarray(pts)*(1.06,1,1), tint, finish)
