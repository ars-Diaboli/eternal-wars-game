"""The silver-bound hexagonal coffer, its star chart and the mage's effects."""
from math import cos, pi, sin, tau

import numpy as np

from pickup_parts import bark, blue, bone, box, bronze, color, faces, navy, rand, rod, rotate, sides, silver


def mage():
    first = len(faces)
    tarnish, steel, edge = "4e4b54", "96a1b3", "e0e6ea"
    gilt, brass = "ebc372", "986231"

    def panel(pts, dye, finish=silver):
        faces.append((pts, color(dye), finish))

    def band(a, b, dye, finish=silver):
        for i in range(len(a)):
            panel([a[i-1], a[i], b[i], b[i-1]], dye, finish)

    def ring(x, y, z, r, n=6):
        return [(x+r*cos(tau*i/n), y, z-r*sin(tau*i/n)) for i in range(n)]

    # Each course shares its edge with the one above, including the bevel
    # turned back inside the opening to frame the contents.
    def shell(y, r, sections):
        row = ring(0,y,0,r)
        for h, width, dye, finish in sections:
            rim = ring(0,h,0,width)
            band(row,rim,dye,finish)
            row = rim
        return row

    row = shell(0,.387, [
        (.015,.414,steel,silver), (.035,.417,tarnish,silver), (.046,.401,edge,silver),
        (.061,.392,"263a59",navy), (.217,.392,"1c3159",navy), (.232,.401,"314a72",navy),
        (.242,.415,tarnish,silver), (.256,.419,steel,silver), (.268,.405,edge,silver),
        (.268,.373,steel,silver), (.231,.37,"171927",navy)])
    # Folded wine-coloured velvet supports the parchment and the grimoire.
    for h,r,dye in ((.274,.339,"57253c"),(.304,.268,"6b3449"),(.264,.167,"452038")):
        rim = [(x,y+rand(-.031,.02)-(.056 if x>0 else 0),z) for x,y,z in ring(0,h,0,r)]
        band(row,rim,dye,navy)
        row = rim
    panel(row,"271728",navy)

    # Six flared corner braces. The broad leaves at the feet return into
    # the plinth. Recessed pointed arches sit between the braces.
    for j in range(6):
        start = len(faces)
        for i,(y,w,x) in enumerate(((0,.053,.426),(.058,.041,.438),(.098,.021,.419),
                                    (.198,.021,.419),(.239,.044,.433),(.267,.043,.423))):
            rim = [(.36,y,w), (x-.019,y,.69*w), (x,y,0), (x-.019,y,-.69*w), (.36,y,-w)]
            if i:
                for k, dye in enumerate((tarnish,steel,edge,steel)):
                    panel([row[k],row[k+1],rim[k+1],rim[k]],dye)
            row = rim
        panel(row,brass)
        for h in (.057,.237):
            rim = [(.424,h+.022*cos(t),.022*sin(t)) for t in np.arange(6)*pi/3]
            for i in range(6):
                panel([rim[i-1],rim[i],(.446,h,0)],gilt if i%2 else brass)
        rotate(start,j*pi/3)

        start = len(faces)
        for s in sides:
            for i,(x,y) in enumerate(((.153,.062),(.151,.128),(.127,.164),(.079,.179),(0,.224))):
                rim = [(s*(x+w),y+dy,z) for w,dy,z in
                       ((.012,.011,.339),(0,0,.353),(-.012,-.011,.339))]
                if i:
                    for k, dye in enumerate((edge,steel)):
                        panel([row[k],rim[k],rim[k+1],row[k+1]][::s],dye)
                row = rim
        rotate(start,j*pi/3)

    # Two halves to each ray, cut along a raised ridge.
    def star(x,y,z,r,points):
        for i in range(points):
            t = i*tau/points
            length = r if not i%2 else .67*r
            tip = (x+cos(t)*length,y,z-sin(t)*length)
            ridge = (x+cos(t)*.24*r,y+.14*r,z-sin(t)*.24*r)
            for s in sides:
                a = t+s*pi/points
                foot = (x+cos(a)*r*.32,y,z-sin(a)*r*.32)
                dye = (gilt,brass) if i%2 else (edge,steel)
                panel([(x,y+.14*r,z),ridge,foot][::s],dye[s>0])
                panel([ridge,tip,foot][::s],dye[s>0])

    for j in range(6):
        start = len(faces)
        star(0,.118,.342,.078,8)
        rotate(start,pi/2,0,(0,.118,.342))
        rotate(start,j*pi/3)

    # Raised lid and hinge pins. Lay the chart out flat, then tip the
    # complete assembly around the back edge of the hexagon.
    for s in sides:
        x = s*.124
        rod((x-.057,.265,-.35),(x+.057,.265,-.35),.034,silver,8)
        rod((x-.019,.265,-.35),(x+.019,.265,-.35),.038,bronze,8)
    lid = len(faces)
    panel(ring(0,.27,0,.402)[::-1],"202139",navy)
    row = shell(.27,.402, [
        (.283,.418,steel,silver), (.294,.418,tarnish,silver), (.301,.41,edge,silver),
        (.33,.41,"243767",navy), (.336,.419,steel,silver), (.349,.419,tarnish,silver),
        (.363,.404,edge,silver), (.363,.372,steel,silver), (.357,.364,"152139",navy),
        (.37,.339,"375980",navy)])
    panel(row,"192e54",navy)
    for i in range(6):
        start = len(faces)
        row = ring(.39,.274,0,.042)
        for y,r,tint in ((.316,.052,steel),(.364,.045,tarnish),(.379,.03,edge)):
            rim = ring(.39,y,0,r)
            band(row,rim,tint)
            row = rim
        for j in range(6):
            panel([row[j-1],row[j],(.39,.398,0)],gilt)
        for s in sides:
            for j,(x,z) in enumerate(((.384,0),(.342,.02),(.31,.052),(.277,.094),(.14*3**.5,.14))):
                rim = [(x-.017,.36,s*z), (x,.386,s*z), (x+.014,.36,s*z)]
                if j:
                    panel([row[0],rim[0],rim[1],row[1]][::s],brass)
                    panel([row[1],rim[1],rim[2],row[2]][::s],gilt)
                row = rim
        rotate(start,i*pi/3)

    # Silver astrolabe encircling the blue sapphire.
    row = ring(0,.369,0,.285,24)
    for y,r,tint in ((.381,.27,edge),(.38,.255,tarnish),(.369,.247,gilt)):
        rim = ring(0,y,0,r,24)
        band(row,rim,tint)
        row = rim
    for i in range(8):
        start = len(faces)
        panel([(.235,.372,.012),(.235,.372,-.012),(.193,.372,0)],gilt)
        rotate(start,(i+.5)*pi/4)
    star(0,.371,0,.292,8)
    row = ring(0,.37,0,.11,8)
    for y,r,tint in ((.414,.122,steel),(.432,.108,edge),(.432,.088,brass)):
        rim = ring(0,y,0,r,8)
        band(row,rim,tint)
        row = rim

    def crystal(x,y,z,r,h):
        outer = ring(x,y+h*.38,z,r,8)
        table = ring(x,y+h,z,r*.49,8)
        band(ring(x,y,z,r*.74,8),outer,"193c84",blue)
        for i in range(8):
            panel([outer[i-1],outer[i],table[i]],"2467b5" if i%3 else "1a448f",blue)
            panel([outer[i-1],table[i],table[i-1]],"559ee5" if i%2 else "3272de",blue)
        panel(table,"579cdb",blue)

    crystal(0,.417,0,.096,.117)
    for i in range(4):
        t = pi/4+i*pi/2
        rod((.097*cos(t),.404,.097*sin(t)),(.078*cos(t),.486,.078*sin(t)),.016,bronze,5)
    rotate(lid,-.627,0,(0,.27,-.354))

    # Weathered parchment with rolled lips, a dark hollow and wax seals.
    def scroll(x,z,r,tilt):
        start = len(faces)

        def end(depth,radius):
            return [(x+radius*cos(i*tau/10),.35+radius*sin(i*tau/10),depth) for i in range(10)]

        paper = end(z,r)
        for i in range(10):
            px,py,pz = paper[i]
            paper[i] = (px,py,pz+rand(-.007,.007))
        band(end(-.066,r*.86),paper,"e6ce9e",bone)
        lip = end(z-.002,r*.49)
        ringlet = end(z-.004,r*.7)
        band(paper,ringlet,"d8b27f",bone)
        band(ringlet,lip,"ffe7ad",bone)
        band(lip,end(z-.023,r*.47),"996137",bone)
        panel(end(z-.023,r*.47),"402229",bone)
        row = end(z-.128,r*.91)
        for depth,scale,dye in ((-.122,1.08,brass),(-.092,1.08,gilt),(-.087,.93,brass)):
            rim = end(z+depth,r*scale)
            band(row,rim,dye)
            row = rim
        rod((x,.35+r*.96,z-.109),(x,.35+r+.016,z-.109),.027,"8f2635",7)
        rotate(start,tilt,0,(x,.35,z))

    scroll(-.242,.214,.048,-.32)
    scroll(-.14,.287,.055,-.25)
    scroll(-.055,.255,.039,-.37)

    crystal(.022,.235,.225,.054,.168)
    crystal(-.025,.241,.297,.044,.106)

    # Leather-bound grimoire with gilded corners, spine ribs and page edges.
    start = len(faces)
    box(.177,.299,.093,.192,.086,.284,bone)
    for y in (.248,.35):
        box(.174,y,.093,.218,.019,.31,bark)
    box(.075,.299,.093,.035,.109,.307,bark)
    for z in (-.014,.056,.146,.21):
        box(.074,.301,z,.041,.124,.019,bronze)
    for z in (-.033,.22):
        box(.253,.365,z,.055,.013,.046,bronze)
    for y in (.281,.301,.323):
        box(.178,y,.235,.182,.005,.004,bronze)
    box(.268,.366,.09,.052,.022,.04,bronze)
    box(.283,.318,.09,.011,.084,.032,bark)
    band(ring(.175,.364,.105,.071,12),ring(.175,.364,.105,.059,12),gilt)
    star(.175,.365,.105,.049,8)
    rotate(start,-.21,0,(.174,.298,.093))
    rotate(start,-.19,1,(.174,.298,.093))

    # Preserve the fitted proportions after yaw.
    for i in range(first,len(faces)):
        pts, tint, finish = faces[i]
        faces[i] = (np.asarray(pts)*(1.012,1,1),tint,finish)
