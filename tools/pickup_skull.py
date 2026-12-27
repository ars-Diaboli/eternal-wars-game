"""Weathered skull beneath the fallen knight's open-faced helm."""
from math import cos, pi, sin

import numpy as np

from pickup_parts import bone, color, faces, iron, rotate, sides


def fallen_head(detailed):
    # Work in thousandths of a tile. The crown points down -Z, the face up +Y.
    start = len(faces)
    ivory, worn, ochre, stain = "e4d3b2", "c8b18a", "a78965", "644c3a"

    def panel(pts, dye, slot=bone):
        faces.append((np.asarray(pts)*.001, color(dye), slot))

    def band(a, b, dye, slot=bone, closed=False):
        for i in range(0 if closed else 1, len(a)):
            panel([a[i-1],a[i],b[i],b[i-1]],dye,slot)

    # Model each orbit from the brow and malar arch down into the socket.
    # The upper lip overhangs its much thinner lower edge.
    for s in sides:
        half = len(faces)
        outer = [(0,132,-338),(0,135,-325),(8,130,-313),(14,123,-302),
                 (24,120,-300),(36,119,-302),(48,108,-307),(50,99,-320),
                 (49,96,-336),(42,105,-348),(28,120,-357),(11,124,-360)]
        orbit = [(13,132,-332),(10,130,-325),(12,128,-319),(16,126,-316),
                 (22,125,-314),(29,124,-314),(35,120,-317),(37,116,-324),
                 (36,117,-330),(32,123,-332),(25,128,-334),(17,131,-334)]
        if detailed:
            ridge = .71*np.array(orbit) + .29*np.array(outer)
            ridge[:,1] += [4,1,1,2,2,2,3,3,3,5,5,5]
            band(outer,ridge,worn,closed=True)
            band(ridge,orbit,ivory,closed=True)
        else:
            band(outer,orbit,ivory,closed=True)
        pit = .78*np.array(orbit) + .22*np.array((22,40,-323))
        band(orbit,pit,"644c38",closed=True)
        for i,p in enumerate(pit):
            panel([pit[i-1],p,(21,97,-324)],"291e1a" if i<6 else "170f13")

        # Bridge, pear-shaped nasal aperture and the recessed septum.
        nasal = [outer[1],(3,137,-317),(8,132,-305),(7,131,-301),(0,133,-302)]
        panel([outer[1],nasal[1],outer[2]],ivory)
        panel([nasal[1],nasal[2],outer[3],outer[2]],worn)
        panel([nasal[2],nasal[3],outer[3]],ivory)
        for i in range(1,len(nasal)):
            panel([nasal[i-1],(0,111,-308),nasal[i]],"32231f")

        # A narrow zygomatic arch returns to the temple above the jaw hinge.
        side = outer[5:]+[outer[0]]
        temple = [(34,109,-310),(49,84,-309),(48,79,-320),(53,76,-338),
                  (52,86,-357),(30,111,-375),(12,114,-378),(0,123,-363)]
        band(temple,side,worn)
        if detailed:
            band([(x*.78,y-22,z-6) for x,y,z in temple],temple,stain)
        gum = [(0,132,-292),(7,131,-292),(13,128,-292),(18,124,-293),
               (21,117,-294),(23,106,-298)]
        roots = [nasal[4],nasal[3],outer[3],outer[4],outer[5],temple[0]]
        if detailed:
            flare = .58*np.array(gum) + .42*np.array(roots)
            flare[:,1] += [-1,1,3,-2,-2,0]
            band(flare,roots,worn)
            band(gum,flare,ivory)
        else:
            band(gum,roots,worn)
        band([(x,y-6,z+3) for x,y,z in gum],gum,ochre)

        # A broken arcade of short incisors and premolars.
        for i,(p,q) in enumerate(zip(gum,gum[1:])):
            if i==3 and s<0:
                continue
            p,q = np.array(p),np.array(q)
            a,b = p*.92+q*.08,q*.92+p*.08
            h = (7,6,8,6,6)[i]
            c,d = b+(0,0,h),a+(0,0,h-1)
            panel([a,d,c,b],ivory)
            if detailed:
                panel([d,d-(1,4,0),c-(1,4,0),c],worn)
                panel([b,c,c-(1,4,0),b-(1,4,0)],ochre)

        panel([(25,102,-305),(32,97,-299),(39,90,-307),(38,89,-319)],stain)
        if detailed:
            band([(24,98,-299),(38,84,-309),(47,75,-310)],
                 [(24,114,-293),temple[0],temple[1]],ochre)

        # Jaw hinges behind the cheek. The chin drops away from the maxilla.
        for j,(x,y,z,w,h) in enumerate(((39,81,-316,6,8),(36,79,-293,7,11),
                         (31,88,-276,6,10),(24,107,-273,5,7),(15,118,-272,5,7),(0,122,-271,5,7))):
            a = j*pi/10
            rim = [(x+cos(a)*w*u,y+sin(a)*w*u,z+h*v)
                   for u,v in ((-1,-1),(.67,-1),(1,.18),(.4,1),(-1,.74))]
            if j:
                band(rim,prev,worn,closed=True)
            prev = rim
        for k in range(4 if detailed else 2):
            x = (k+.5)*5.5
            y = 126-.028*x*x
            panel([(x-2,y,-282),(x-2,y,-276),(x+2,y-1,-276),(x+2,y-1,-281)],worn)
            if detailed:
                panel([(x-2,y,-282),(x+2,y-1,-281),(x+2,y-5,-281),(x-2,y-4,-282)],ivory)
                panel([(x+2,y-1,-281),(x+2,y-1,-276),(x+2,y-5,-275),(x+2,y-5,-281)],ochre)

        if s<0:
            for i in range(half,len(faces)):
                pts,dye,slot = faces[i]
                faces[i] = (pts[::-1]*(-1,1,1),dye,slot)

    # The rounded occiput and temporal hollows behind the openings.
    def arch(z,y,w,h,n):
        return [(w*sin(t),y+h*cos(t),z) for t in np.linspace(-1.91,1.91,n+1)]

    for j,(z,y,w,h,dye) in enumerate([(-388,60,30,42,ochre),(-356,58,51,60,worn),
                        (-334,54,48,36,ochre),(-310,54,40,33,stain),(-299,58,32,28,ochre)]):
        rim = arch(z,y,w,h,12 if detailed else 7)
        if j:
            band(rim,prev,dye)
        prev = rim
    panel([(-25,103,-295),(-20,112,-272),(20,112,-272),(25,103,-295)],"2d201d")

    # The rolled iron brim rides high over the brow, falling away at the ears.
    n = 20 if detailed else 12
    profile = [(-410,13,16,"504846"),(-406,30,41,"645653"),(-394,48,61,"777273"),
               (-378,58,72,"65666a"),(-361,61,75,"494851"),(-356,64,78,"986639"),
               (-349,65,79,"76513b"),(-347,67,81,"c99e63"),(-344,65,79,"735544"),
               (-344,55,65,"322923")]
    for j,(z,w,h,dye) in enumerate(profile):
        rim = []
        for i,t in enumerate(np.linspace(-2.44,2.44,n+1)):
            dent = .93 if i==n//3 and j in (2,3,4) else 1
            if detailed and i==14 and j in (1,2):
                dent = .87
            chip = 3 if detailed and i in (4,15) and j>=7 else 0
            rim.append((w*dent*sin(t),65+h*dent*cos(t),z-h*.14*cos(t)+w*.07*sin(t)-chip))
        if j:
            band(rim,prev,dye,iron)
            panel([rim[0],prev[0],prev[-1],rim[-1]],"464143",iron)
        else:
            panel(rim,"585056",iron)
        prev = rim

    if detailed:
        # Return the brim into the shadow above the temples.
        band([(x*.92,y-7,z-12) for x,y,z in prev],prev,"30282a",iron)
        # Rivets sunk into the circlet and a beaten central arris.
        for t in (-1.38,-.88,-.43,0,.43,.88,1.38):
            normal = np.array([sin(t),cos(t),0])
            centre = np.array([64*sin(t),65+78*cos(t),-353-11*cos(t)+4*sin(t)])
            rim = [centre + np.array([4*cos(a)*cos(t),-4*cos(a)*sin(t),4*sin(a)])
                   for a in np.arange(6)*pi/3]
            for i in range(6):
                panel([rim[i],rim[i-1],centre+4*normal],"d5a467",iron)
        for j,(z,w,h,dye) in enumerate(profile[:6]):
            rim = [(x,65+h+rise,z-h*.14-.08*x) for x,rise in
                   ((-7,-3),(-4,3),(0,5),(4,3),(7,-3))]
            if j:
                band(rim,prev,"918173",iron)
            prev = rim

        # The seams over the temples have worn down to bright iron.
        for t in (-1.13,.91):
            for j,(z,w,h,dye) in enumerate(profile[2:6]):
                rim = [((w+u)*sin(t+a),(65+(h+u)*cos(t+a)),z-h*.14*cos(t)+w*.07*sin(t))
                       for a,u in ((-.09,-4),(0,3),(.09,-4))]
                if j:
                    band(rim,prev,"747074",iron)
                prev = rim

    pivot = (0,.081,-.331)
    rotate(start,-.39,2,pivot)
    rotate(start,.105,1,pivot)

    # The low edge is flattened where the helm rests on the ground.
    for i in range(start,len(faces)):
        pts = faces[i][0]
        pts[:,1] = np.maximum(pts[:,1], .005 + .62*pts[:,1])

    # Neck below the jaw.
    for j,(z,r,dye) in enumerate(((-316,17,ochre),(-288,20,worn),(-280,14,stain),
                                  (-274,18,worn),(-265,13,stain),(-247,18,ochre))):
        rim = arch(z,75,r,r*.75,6 if detailed else 4)
        if j:
            band(rim,prev,dye)
        prev = rim
