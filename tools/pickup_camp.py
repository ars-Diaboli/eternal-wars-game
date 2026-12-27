"""Loot found beside the road. Axes and palette follow pickup_parts."""
from math import cos, pi, sin, tau

import numpy as np

from pickup_parts import (bark, beam, box, color, faces, flame, honey, iron, oak,
                          rand, rng, rod, rotate, ruby, stone, strip)


def campfire():
    # Cold outer ash, then darker charcoal and live coals under the billets.
    strip((0, 0, 0), (0, .051, 0), "51443e",
          [(0, .343), (.45, .322), (.74, .294), (1, .201)], 19, rough=.042)
    for i in range(13):
        t = i*tau/13 + rand(-.079, .079)
        r = rand(.318, .348)
        start = len(faces)
        wide = rand(.066, .098)
        stone(r*cos(t), 0, r*sin(t), wide, rand(.073, .141),
              rng.choice(("968478", "736962", "aea18b", "766961", "675d5f")), rand(.66, 1.1), n=7)
        rotate(start, -t, pivot=(r*cos(t), 0, r*sin(t)))
    for i in range(12):
        t = i*2.4
        r = rand(.298, .391)
        stone(r*cos(t), 0, r*sin(t), rand(.014, .038), rand(.016, .05), "81766e", n=4)

    # Split logs overlap in a loose crib. The char broadens from the ends to
    # the centre, where embers show through cracks between the bark plates.
    def log(a, b, radius):
        start = len(faces)
        strip(a, b, bark, [(0, radius*.86), (.11, radius), (.48, .89*radius),
                            (.86, radius*.96), (1, radius*.91)], 8, rand(0, 1), .085)
        for j in range(start, len(faces)):
            pts, _, _ = faces[j]
            row, sector = divmod(j-start, 8)
            shade = ("633824", "2e201c", "211c1c", "492d23", "988273")[row]
            if row in (1, 2) and sector in (1, 5):
                shade = "76301b"
            faces[j] = (pts, color(shade)*rand(.60, 1.19), bark)
        # A hairline of exposed coal follows a split between two bark plates.
        for i in (0, 2, 4):
            for j in (1, 2):
                p,q,r,s = np.array(faces[start+j*8+i][0])
                direction = np.cross(q-p,r-p)
                offset = direction*.001/np.linalg.norm(direction)
                tri = ([p, q, r] if j==1 else [p, r, s])
                a,b,c = tri
                hot = np.array([a,.12*b+.88*a,c] if j==1 else [a,.13*b+.87*c,c])
                faces.append((hot+offset, color("fb782a"), "e64108"))

    log((-.23,.095,-.177), (.23,.108,-.076), .058)
    log((-.19,.092,.183), (.226,.094,.102), .054)
    log((-.11,.166,-.247), (-.164,.164,.215), .047)
    log((.097,.178,-.192), (.164,.119,.242), .052)
    log((-.243,.132,.075), (.168,.263,-.12), .055)
    log((-.135,.236,-.141), (.139,.261,.134), .043)
    for i in range(22):
        t = 2.4*i
        r = .257*((i+1)/22)**.5
        stone(r*cos(t), .033, r*sin(t), rand(.021, .049), rand(.031, .085),
              "e64108" if i % 4 else "522d23", n=5)

    # Four depth-tested layers. Keep the original bounds used by campfire.gdshader.
    for z in (-.15, -.05, .05, .15):
        faces.append(([(-.35,.028,z),(.35,.028,z),(.35,.90,z),(-.35,.90,z)], color(flame), flame))


def crates():
    def strap():
        # A strip of iron wraps the post. Turn the lips back into the planks
        # instead of capping each corner with a separate solid block.
        path = [(-.174,.087),(-.174,.143),(-.174,.163),
                (-.171,.171),(-.163,.174),(-.143,.174),(-.087,.174)]
        for j,(y, offset, dye) in enumerate(((.264,-.01,"513832"),(.267,0,"776357"),
                                             (.274,.002,"655754"),(.297,.002,"575455"),
                                             (.303,0,"ac8b6a"),(.304,-.01,"624236"))):
            edge = [(x-(offset if i < 5 else 0), y, z+(offset if i > 1 else 0))
                    for i,(x,z) in enumerate(path)]
            if j:
                for i in range(1,len(path)):
                    faces.append(([last[i-1],last[i],edge[i],edge[i-1]], color(dye), iron))
            last = edge

    def board(x, y, z, width, height, dye, chipped):
        # Start the fan at the base of the split so the notch stays open.
        w, h = width/2, height/2
        outline = [(-w,-h), (w,-h), (w,.24*h)]
        if chipped:
            outline.extend([(w-rand(.036,.077),.29*h), (w,.63*h)])
        outline.extend([(w-.004, h), (-w, h-.003)])
        if not chipped:
            outline.pop(2)
        else:
            outline = outline[3:]+outline[:3]
        front, back = [[(x+u,y+v,z+d) for u,v in outline] for d in (.013,-.013)]
        faces.append((front, dye, bark))
        faces.append(([back[0], *back[:0:-1]], dye*.74, bark))
        for i in range(len(front)):
            faces.append(([front[i],front[i-1],back[i-1],back[i]], dye*1.14, bark))

    def shard(x, z, radius, height, lean):
        # Garnet crystal points rise out of a bed of smaller broken pieces.
        foot, ridge = [], []
        for i in range(6):
            t = i*tau/6
            dx, dz = radius*cos(t), radius*sin(t)
            foot.append((x+dx,.223,z+dz))
            ridge.append((x+dx*.87+lean,height-.061+rand(-.014,.016),z+dz*.83))
        apex = (x+lean*1.23,height,z-.013)
        for i in range(6):
            faces.append(([foot[i-1],ridge[i-1],ridge[i],foot[i]], color("ca2237")*rand(.58,1.1), ruby))
            faces.append(([ridge[i-1],apex,ridge[i]], color("ff5360")*rand(.68,1.15), ruby))

    for j,(cx,cz,turn) in enumerate(((0,-.196,.015),(-.197,.168,.058),(.197,.169,-.066))):
        first = len(faces)
        box(0,.026,0,.33,.041,.33,bark)
        box(0,.217,0,.289,.029,.283,bark)
        for face in range(4):
            start = len(faces)
            box(-.151,.159,.151,.039,.318,.04,honey)
            for i in range(3):
                dye = color(rng.choice(("bb804d","99633d","b37942","cf9759","a87349")))
                board(0,.068+i*.097,.152,.298,.092,dye, i==2 and (j+face)%2==0)
            beam((-.141,.029,.176),(.143,.283,.176),.039,oak,.49)
            strap()
            for x,y in ((-.139,.05),(.131,.268)):
                rod((x,y,.18),(x,y,.19),.011,iron,5)
            rotate(start, face*pi/2)
        for k in range(7):
            t = k*tau/7+.13
            x,z = .086*cos(t),.086*sin(t)
            if j == 0:
                shard(x,z,rand(.034,.051),rand(.335,.426),.018*cos(t))
            else:
                dye = rng.choice(("ffdf43","f5b62d","fff196") if j==1 else ("909299","667583","b6c1ca"))
                stone(x,.229,z,rand(.051,.072),rand(.093,.155),dye,n=6)
        rotate(first, turn)
        for i in range(first,len(faces)):
            pts, tint, finish = faces[i]
            faces[i] = (np.asarray(pts)+(cx,0,cz), tint, finish)

    # The unfastened lid is cocked across the three inner rims.
    first = len(faces)
    for i in range(4):
        a = len(faces)
        board(0,0,0,.318,.076,color(("bc8750","d0965c","a66a42","c18e57")[i]),i==3)
        rotate(a,-pi/2,0)
        shift = (rand(-.006,.006),.352,(i-1.5)*.08)
        for k in range(a,len(faces)):
            pts, tint, finish = faces[k]
            faces[k] = (pts+shift, tint, finish)
    for x in (-.103,.104):
        box(x,.375,0,.031,.023,.313,honey)
        for z in (-.122,.12):
            rod((x,.385,z),(x,.393,z),.01,iron,6)
    rotate(first,-.29)
    rotate(first,.09,0,(0,.352,0))
