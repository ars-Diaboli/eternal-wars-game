"""Generate the 16 one-tile pickups. Python 3.11+, NumPy, glTF Y up, +Z front.

Run python tools/pickup-models.py .shots/pickups/objects. The models share the
quarry textures from mine-models.py. Each item is one mesh, grouped by finish.
"""
import argparse
import json
import struct
from math import cos, sin, tau, pi
from pathlib import Path

import numpy as np

import pickup_surfaces

from pickup_camp import campfire, crates
from pickup_cart import wagon
from pickup_coffer import mage
from pickup_mantle import remains
from pickup_seal import pandora
from pickup_parts import (bark, blue, bronze, color, dark, faces, flame, gold,
                          honey, iron, lib, oak, rand, rng, rod, rotate, ruby, sides,
                          silver, stone, strip)
from pickup_treasure import chest, coins


def ball(x, y, z, r, c, aspect=1, n=12, h=1):
    strip((x, y-r*h, z), (x, y+r*h, z), c,
          [((1-cos(t))/2, r*sin(t)) for t in np.linspace(.08, pi-.08, 9)], n, aspect=aspect)


def spike(a, b, r, c, n=6):
    strip(a, b, c, [(0, r*.8), (.62, r), (.8, r*.72), (1, .001)], n, rand(0, 1))


def lumber():
    pickup_surfaces.lumber(faces, rng, color, bark, dark)


def ore():
    # Cut across the lode. Each section runs from the foot over the broken
    # crown and down the other side, so the vein continues across the skyline.
    host = ("41414a", "53515a", "675e5a", "4d4a4b", "5a6370")
    oxide = ("824028", "a65330", "7c3d2c", "bf7e46")
    steel = ("8997a2", "acbbc9", "9eaebc", "ccdae3")
    profile = [(.0,-.66),(.14,-.96),(.62,-1),(.95,-.72),(.91,-.31),
               (1,.19),(.89,.71),(.58,.90),(.31,1),(.0,.48)]

    def split(x, z, width, depth, height, turn, dip, seam):
        start = len(faces)
        edge = [(h*rand(.84,1.08), d*rand(.8,1.11), rand(-.19,.17), rand(.33,1.48))
                for h, d in profile]
        tilt, rake = rand(-.31,.27), rand(-.34,.32)
        # A recessed dark fracture divides the fresh metal from a weathered rind.
        rows = [(-.98,.61),(-.78,.93),(-.39,1),(-.25,.79),(-.18,1.02),
                (.13,1.04),(.24,.96),(.71,.91),(.94,.57)]
        for j, (u, radius) in enumerate(rows):
            row = []
            for h, d, offset, thickness in edge:
                w = u*thickness+offset if 2 <= j <= 6 else u+rand(-.08,.08)
                k = radius*rand(.83,1.12)
                row.append((x+width*(w+tilt*h+rake*d),
                            height*h*(.5+.5*k+dip*w), z+depth*d*k))
            if j:
                for i in range(len(row)):
                    a,b,c,d = prev[i-1],prev[i],row[i],row[i-1]
                    for tri in ((a,b,c),(a,c,d)):
                        # The vein pinches out, splits and rusts through on each break.
                        fresh = abs(i-seam) + abs(j-5)*.84 < rand(2.1,4.2)
                        if j == 3:
                            palette = ("282027", "393134")
                        elif fresh:
                            palette = steel
                        elif j in (2,6,7) and rand(0,1)<.47:
                            palette = oxide
                        else:
                            palette = host
                        tint = rng.choice(palette)
                        finish = iron if palette is steel else tint
                        faces.append((tri, color(tint)*rand(.81,1.19), finish))
            if j == 0 or j == len(rows)-1:
                cap = row if j else row[::-1]
                mid = np.mean(cap, axis=0)
                for i in range(len(cap)):
                    faces.append(([cap[i-1],cap[i],mid],color(rng.choice(host)),host[0]))
            prev = row
        rotate(start, turn, pivot=(x,0,z))

    split(-.065,-.041,.191,.209,.46,.39,-.19,5)
    split( .168,-.094,.143,.181,.35,-.67,.24,7)
    split( .089, .158,.158,.182,.276,1.2,-.28,3)
    split(-.214, .102,.134,.161,.215,-.77,.16,2)
    split(-.132,-.237,.153,.104,.244,1.77,-.27,8)
    split( .274, .086,.115,.118,.165,.22,-.16,4)
    split(-.081, .243,.125,.095,.132,2.1,.14,9)
    for i in range(9):
        t = i*2.4
        r, w = rand(.314,.361), rand(.024,.068)
        stone(r*cos(t),0,r*sin(t),w,w*rand(.74,1.6),rng.choice(host+oxide+(iron,)),n=4)


def sulfur():
    chalk = ("fff1a1", "ffe95e", "ffeb7b", "fff488")
    yellow = ("ffe443", "f3d53c", "ffef5c", "eec637")
    ochre = ("9c7026", "b78732", "dbac23", "ac8634")
    matrix = ("635240", "794e28", "977235", "5f5143")
    crumbs = []

    def crust(x, z, width, depth, height, lean, slope, n, pocket):
        # The friable yellow crust overhangs its matrix. Undercut the lip
        # between beds and turn the top inwards around an off-centre cavity.
        phase = rand(0,tau)
        angles = [phase+i*tau/n+rand(-.08,.08) for i in range(n)]
        rim = [(cos(a),sin(a),rand(.77,1.12),rand(-.09,.09)) for a in angles]
        rows = [(0,.83,matrix),(.29,1,matrix),(.43,.88,ochre),(.55,1.06,yellow),
                (.62,.84,ochre),(.72,.99,yellow),(.91,.83,yellow),(1,.63,chalk)]
        if pocket:
            rows += [(.96,.41,yellow),(.82,.27,ochre)]
        for j, (h, radius, palette) in enumerate(rows):
            row = []
            for u, v, rough, split in rim:
                r = radius*rough*rand(.89,1.11)
                lip = max(0,h-.68)*3 if pocket else 0
                erosion = (split+rand(-.055,.055))*(.36 if j == 7 and not pocket else 1)
                rise = h+(slope*u-.24*v+erosion)*min(h*2,r)
                rise -= lip*.2*max(0,v-u)
                row.append((x+width*(r*u+lean*h-.21*lip),
                            height*rise, z+depth*(r*v+.16*h+.17*lip)))
            if j:
                for i in range(n):
                    c = rng.choice(palette)
                    faces.append(([prev[i-1],row[i-1],row[i],prev[i]],color(c)*rand(.87,1.1),c))
            else:
                for i in range(n):
                    faces.append(([row[i-1], row[i], (x,0,z)], color(matrix[0]), matrix[0]))
            if j == 7 or (pocket and j in (6,8)):
                # Broken crust adheres to one side of a shelf in small patches.
                crumbs.extend(row[n//3:n//3+2])
            prev = row
        mid = np.mean(row,axis=0)
        mid[1] += height*(-.08 if pocket else -.018)
        for i in range(n):
            c = rng.choice(matrix if pocket else yellow)
            faces.append(([row[i],row[i-1],mid],color(c),c))

    crust(-.043,-.092,.208,.18,.49,-.33,.16,16,True)
    crust( .174, .014,.161,.177,.339,.28,-.29,13,False)
    crust(-.19, .086,.152,.145,.264,-.27,.28,13,False)
    crust( .015, .18,.149,.158,.215,.41,.13,12,False)
    for i in range(10):
        t = 2.4*i
        r, w = rand(.273,.351), rand(.03,.085)
        stone(r*cos(t),0,r*sin(t),w,w*rand(.64,1.68),rng.choice(yellow+ochre+chalk),n=5)
    for x,y,z in crumbs:
        w = rand(.019,.046)
        stone(x,y-.62*w,z,w,w*rand(1.16,1.52),rng.choice(yellow+chalk),n=4)


def crystal():
    # Unequal prism faces with two clipped edges. Vary where each face ends
    # so the crown breaks along oblique planes, with occasional snapped tips.
    def shard(foot, tip, radius, turn, broken=False):
        x, z = foot
        axis = np.array(tip) - (x, 0, z)
        outline = [(.97,-.12),(.91,.18),(.37,.84),(-.49,.72),
                   (-1,.08),(-.68,-.58),(-.44,-.81),(.57,-.73)]
        rim = np.array([(u*cos(turn)-v*sin(turn), 0, -u*sin(turn)-v*cos(turn))
                        for u, v in outline]) * radius
        base = (x, 0, z) + .67*rim
        root = (x, 0, z) + .29*axis + rim
        rise = np.array([rand(.61,.81) for _ in rim])[:, None]
        shoulder = (x, 0, z) + rise*axis + rim
        summit = tip + rim[1]*.19
        if broken:
            cap = tip + rim*.75 - np.array([rand(.01,.18) for _ in rim])[:, None]*axis
            faces.append((cap, color("ef4054"), ruby))
        faces.append((base[::-1], color("52132a"), ruby))
        for i in range(len(rim)):
            tint = color("f13742" if i in (1,6) else "c51532") * rand(.68,1.15)
            faces.append(([base[i-1], base[i], root[i], root[i-1]], tint*.41, ruby))
            faces.append(([root[i-1], root[i], shoulder[i], shoulder[i-1]], tint, ruby))
            crown = [cap[i], cap[i-1]] if broken else [summit]
            faces.append(([shoulder[i-1], shoulder[i], *crown], tint*rand(.66,1.36), ruby))

    # Lean away from a split shoulder, with a narrow twin on the lit flank.
    shard((-.052,.035), (.073,.735,-.168), .143, .46)
    shard((-.133,-.006), (-.302,.479,-.036), .108, .22)
    shard((.054,.061), (.242,.451,.122), .102, .85)
    shard((.126,.083), (.284,.329,.168), .052, .85, True)
    shard((.122,-.042), (.335,.272,-.084), .088, .51)
    shard((-.098,-.092), (-.207,.245,-.172), .081, .91, True)
    shard((.063,-.132), (.144,.277,-.297), .078, .37)
    shard((-.124,.062), (-.296,.219,.161), .079, .12)
    shard((-.062,.096), (-.073,.282,.312), .084, .72)
    shard((.018,.152), (.051,.181,.284), .058, .62, True)

    # Broken slate embedded in the roots. Keep the low edge discontinuous.
    for x, z, r, h in [(-.143,.127,.148,.156), (.118,.142,.137,.119),
                       (-.109,-.13,.157,.111), (.149,-.091,.139,.166),
                       (.018,.016,.195,.162)]:
        stone(x,0,z,r,h,"48313f",n=7)
    for x, z in [(-.24,.099), (-.209,-.126), (.252,.004), (.02,-.213),
                 (.112,.211), (-.136,.193)]:
        stone(x,0,z,.091,rand(.084,.143),"524553",n=6)
        stone(x*1.14,0,z*1.12,.052,rand(.053,.081),"78646a",n=5)
        spike((x,.039,z), (x*1.23,rand(.137,.202),z*1.23), .038, ruby, 5)


def mercury():
    def lathe(finish, profile, n=20, wear=0):
        # Height, radius and colour of each course. End on the axis for a solid cap.
        rings = []
        for y, r, _ in profile:
            rings.append([(r*cos(tau*i/n), y, r*sin(tau*i/n)) for i in range(n)])
        for lo, hi, (_, _, tint) in zip(rings, rings[1:], profile):
            for i in range(n):
                quad = [lo[i-1], hi[i-1], hi[i], lo[i]]
                if lo[i] == lo[i-1]:
                    quad.pop()
                if hi[i] == hi[i-1]:
                    quad.pop(2)
                faces.append((quad, color(tint) * rand(1-wear, 1+wear), finish))

    # Quicksilver beads up against glass. The blue-black turn below the mirror
    # surface distinguishes the liquid level even without moving reflections.
    lathe("a4b9d1", [
        (.024, 0, "49536c"), (.024, .142, "667996"), (.065, .203, "8396b1"),
        (.126, .242, "92aac9"), (.210, .261, "bdcee0"), (.280, .251, "c4d2e0"),
        (.332, .231, "52637a"), (.356, .217, "263046"), (.370, .206, "98b4ce"),
        (.378, .192, "dce6f6"), (.383, .133, "c5d3e2"), (.384, 0, silver)])

    # One clear skin, from the thick heel through the rolled rim. Leave the
    # mouth open and turn its edge down around the inserted stopper.
    lathe("cde9f4", [
        (.008, 0, "598188"), (.008, .152, "83a4ac"), (.046, .211, "9dbfc3"),
        (.121, .257, "afd1d4"), (.210, .275, "afd1d4"), (.283, .265, "afd1d4"),
        (.344, .243, "bcdcdf"), (.403, .205, "bcdcdf"), (.453, .147, "a9cacf"),
        (.478, .104, "7aabb1"), (.500, .089, "91bec5"), (.548, .086, "609398"),
        (.558, .107, "61959c"), (.572, .119, "9bc4cb"), (.595, .118, "cee8ec"),
        (.608, .106, "98c1c5"), (.609, .076, "50747e"), (.587, .068, "53727b")])

    # Turned copper shoe, thin hoop and crimped collar. Worn edges catch the light.
    lathe(bronze, [(0, .138, "472724"), (0, .167, "92502d"), (.011, .186, "cd8c46"),
                   (.034, .208, "7a4126"), (.043, .209, "d5a25c"), (.043, .194, bronze)], wear=.21)
    lathe(bronze, [(.187, .266, "542e21"), (.191, .282, "9c5833"), (.207, .285, "d99a54"),
                   (.211, .282, "572b20"), (.211, .266, bronze)], wear=.24)
    lathe(bronze, [(.478, .096, "582e1d"), (.482, .113, "d49342"), (.493, .105, "904921"),
                   (.515, .101, "e6b064"), (.522, .103, "67351c"), (.522, .083, bronze)], 16, .2)

    # Four hammered straps fitted to the bulb, flaring into pointed leaves at
    # the shoulder. Keep an uninterrupted window onto the silver between them.
    for i in range(4):
        t = i*pi/2 + .57
        edge = None
        for y, r, width in [(.030, .206, .017), (.052, .225, .014), (.121, .264, .010),
                            (.202, .291, .019), (.283, .273, .010), (.344, .251, .009),
                            (.403, .215, .011), (.434, .184, .024), (.453, .159, .016),
                            (.486, .108, .018)]:
            row = [((r+dr)*cos(t) - w*sin(t), y, (r+dr)*sin(t) + w*cos(t))
                   for dr, w in [(-.012, -width), (0, 0), (-.012, width)]]
            if edge:
                for j, tint in enumerate(("b37440", "744126")):
                    faces.append(([edge[j], row[j], row[j+1], edge[j+1]], color(tint)*rand(.8, 1.24), bronze))
            edge = row
        rod((.282*cos(t), .202, .282*sin(t)), (.299*cos(t), .202, .299*sin(t)), .014, gold, 7)

    # The compressed plug darkens inside the neck. A chipped bevel and a
    # slightly off-centre cut break the silhouette above it.
    cork = len(faces)
    strip((0,.542,0),(.004,.672,-.003), oak,
          [(0,.063),(.50,.072),(.88,.082),(1,.070)], 16, rough=.047)
    for i in range(cork, len(faces)):
        points, tint, _ = faces[i]
        p = np.array(points)
        chip = (p[:,1] > .64) & (p[:,0] > .025) & (p[:,2] > .048)
        p[chip] -= (.006, .010, .009)
        shade = .37 if p[:,1].mean() < .607 else rand(.54, 1.15)
        faces[i] = (p, tint*shade, oak)
    # Fan from the centre so the nick only affects the adjacent cut faces.
    rim, _, _ = faces.pop()
    for i, point in enumerate(rim):
        faces.append(([(.004,.671,-.003), rim[i-1], point], color("cf905d"), oak))


def band(x, y, z, profile, finish, count=20, vertical=False):
    """Sweep a closed metal section without internal caps at every segment."""
    rows = []
    for i in range(count):
        a = i*tau/count
        rows.append([(x+r*cos(a), y+r*sin(a), z+v) if vertical else
                     (x+r*cos(a), y+v, z+r*sin(a)) for r,v in profile])
    for i, row in enumerate(rows):
        prev = rows[i-1]
        for j in range(len(row)):
            quad = [prev[j-1],prev[j],row[j],row[j-1]]
            faces.append((quad[::-1] if vertical else quad,
                          color(finish)*rand(.84,1.10), finish))


def hoop(x, y, z, r, w, finish, n=20, vertical=False):
    band(x,y,z,[(r+w,0),(r,w),(r-w,0),(r,-w)],finish,n,vertical)


def medal():
    # A silver pilgrim badge with overlapping flight feathers and a raised compass.
    strip((0,.26,-.048),(0,.26,.049),iron,[(0,.172),(.4,.212),(1,.19)],24)
    hoop(0,.26,.041,.19,.021,silver,24,True)
    hoop(0,.51,0,.053,.019,bronze,12,True)
    for s in sides:
        for i in range(5):
            strip((s*.128,.16+.038*i,0),(s*(.298+.032*i),.204+.087*i,-.053),
                  silver,[(0,.018),(.42,.046),(.82,.026),(1,.003)],5,aspect=.51)
    for i in range(8):
        t = i*pi/4
        r = .167 if i%2 == 0 else .113
        strip((0,.26,.06),(r*cos(t),.26+r*sin(t),.06),gold,
              [(0,.037),(.4,.024),(1,.002)],4)
    strip((0,.26,.049),(0,.26,.132),silver,[(0,.066),(.53,.064),(1,.027)],10)
    spike((0,.108,0),(0,.004,0),.044,bronze)
    rotate(0,-.59,0,(0,.26,0))


def orb():
    # Armillary sphere with three continuous, differently inclined meridians.
    ball(0,.37,0,.253,blue,n=17)
    for i,angle in enumerate([.19,.93,-.78]):
        start = len(faces)
        hoop(0,.37,0,.284+.028*i,.021,gold if i != 1 else bronze,25)
        rotate(start,angle,2,(0,.37,0))
    rod((0,.035,0),(0,.705,0),.025,bronze)
    for s in sides:
        spike((0,.37+s*.256,0),(0,.37+s*.361,0),.054,gold)
        strip((s*.29,.37,0),(s*.38,.37,0),gold,[(0,.02),(.5,.046),(1,.014)],7)


def crown():
    # A hollow coronet, inset garnet and alternating lancets.
    band(0,0,0,[(.27,.022),(.293,.143),(.25,.143),(.233,.022)],bronze,36)
    for r,y in ((.27,.028),(.29,.144)):
        hoop(0,y,0,r,.019,gold,24)
    for i in range(12):
        t = i*tau/12
        x,z = cos(t),sin(t)
        strip((.263*x,.119,.263*z),(.321*x,.279+.149*(i%3==0),.321*z),
              gold,[(0,.056),(.46,.036),(.66,.043),(1,.002)],6)
        if i%3 == 1:
            strip((.266*x,.087,.266*z),(.314*x,.087,.314*z),ruby,
                  [(0,.029),(.58,.034),(1,.016)],5)
    for r,z,c in [(.098,.282,gold),(.077,.324,ruby)]:
        strip((0,.165,z),(0,.165,z+.067),c,[(0,r),(.5,r),(1,r*.56)],12,aspect=1.38)
    rotate(0,-.63,0,(0,.15,0))


def export(folder, name, width):
    """Split by material and planar projection. Batch all parts under one mesh."""
    groups = {}
    for pts,tint,c,*mapping in faces:
        if name == "object_pile_crystal" and c in ("b4123b", "ff4560"):
            c = ruby
        finish = ("timber" if c in {bark,oak,honey,"70331c","854122","64422a","47342b"} else
                  "metal" if c in {bronze,silver,gold,iron,"a4b9d1","665755","b68950"} else
                  "glass" if c=="cde9f4" else "fire" if c==flame else "coal" if c=="e64108" else
                  c if c in {blue,ruby,"coins","jewels"} else "matte")
        for i in range(1,len(pts)-1):
            uv = [mapping[0][j] for j in (0, i, i+1)] if mapping else None
            groups.setdefault(finish,[]).append(([pts[0],pts[i],pts[i+1]],tint,uv))
    points=np.vstack([f[0] for f in faces])
    span=np.ptp(points,axis=0)
    scale=width/max(span[0],span[2])
    mid=points.min(axis=0)+span*[.5,0,.5]
    faces.clear()
    doc=dict(asset=dict(version="2.0",generator="Eternal Wars pickups"),scene=0,
             scenes=[dict(nodes=[0])],nodes=[dict(mesh=0,name=name)],meshes=[dict(primitives=[])],
             images=[dict(uri=f"textures/object_quarry_{part}.png") for part in ("stone","normal","orm","grain")],
             textures=[dict(source=i) for i in range(4)],accessors=[],bufferViews=[],materials=[])
    buf=bytearray()

    def attr(values,typ,component=5126):
        buf.extend(bytes(-len(buf)%4))
        a=np.asarray(values,dtype={5126:"<f4",5123:"<u2",5121:"u1"}[component])
        idx=len(doc["accessors"])
        info=dict(bufferView=idx,componentType=component,type=typ,count=len(a))
        if typ=="VEC3":
            info.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        if component==5121:
            info["normalized"]=True
        doc["accessors"].append(info)
        doc["bufferViews"].append(dict(buffer=0,byteLength=a.nbytes,byteOffset=len(buf)))
        buf.extend(a.tobytes())
        return idx

    total=0
    shade = pickup_surfaces.crevices(groups, mid, scale) if (
        name.startswith("object_pile_") and name != "object_pile_mercury" or
        name in pickup_surfaces.LOOT_YAW) else None
    ore_data = pickup_surfaces.ore_corners(groups) if name == "object_pile_ore" else None
    for finish,tri in groups.items():
        points,tints,mapping=zip(*tri)
        p,tint=np.asarray(points),np.asarray(tints)
        p=(p-mid)*scale
        normal=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
        lengths=np.linalg.norm(normal,axis=1)
        valid=lengths>1e-9
        p,tint,normal=p[valid],tint[valid],normal[valid]/lengths[valid,None]
        if finish in (ruby,blue):
            tint *= np.clip(.55 + normal[:,:1]*.32 + normal[:,1:2]*.42, .16, 1.0)
        total+=len(p)
        uv = (np.asarray(mapping)[valid] if mapping[0] is not None else
              pickup_surfaces.coordinates(name, finish, p, normal))
        normals = normal.repeat(3, axis=0).reshape(-1, 3, 3)
        if name == "object_pile_mercury" and finish in ("glass", "metal"):
            pickup_surfaces.vessel_normals(p, normals, tint, finish)
        colours = tint[:, None, :]
        if ore_data is not None:
            colours, normals = (values[valid] for values in ore_data[finish])
        rgb=colours*np.clip(.48+p[:,:,1,None]*2.7,.48,1.05)
        if shade is not None:
            rgb *= shade(p.reshape(-1, 3), normals.reshape(-1, 3))
        rgba=np.column_stack([np.clip(rgb.reshape(-1,3)*255,0,255),np.full(len(p)*3,255)])
        values=np.column_stack([p.reshape(-1,3),normals.reshape(-1,3),uv.reshape(-1,2),rgba])
        v,ind=np.unique(values.round(6),axis=0,return_inverse=True)
        if len(v)>65535 or not np.isfinite(v).all():
            raise ValueError(name)
        attrs=dict(POSITION=attr(v[:,:3],"VEC3"),NORMAL=attr(v[:,3:6],"VEC3"),
                   TEXCOORD_0=attr(v[:,6:8],"VEC2"),COLOR_0=attr(v[:,8:],"VEC4",5121))
        doc["meshes"][0]["primitives"].append(dict(attributes=attrs,indices=attr(ind.ravel(),"SCALAR",5123),material=len(doc["materials"])))
        doc["materials"].append(lib["pickup_material"](name, finish))
    if not 200 <= total <= 16000 or max(span*scale)>1:
        raise ValueError((name,total,span*scale))
    if "timber" not in groups:
        doc["images"].pop()
        doc["textures"].pop()
    buf.extend(bytes(-len(buf)%4))
    doc["buffers"]=[dict(byteLength=len(buf))]
    js=json.dumps(doc,separators=(",",":")).encode()
    js+=b" "*(-len(js)%4)
    content=struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(buf),b"BIN\0")+buf
    (folder/(name+".glb")).write_bytes(struct.pack("<4sII",b"glTF",2,12+len(content))+content)
    print(name,total,(span*scale).round(2))


models=[
    ("pile_lumber",lumber,.81),("pile_ore",ore,.78),("pile_gold",coins,.72),
    ("pile_crystal",crystal,.69),("pile_sulfur",sulfur,.76),("pile_mercury",mercury,.57),
    ("loot_campfire",campfire,.8),("loot_supply-crates",crates,.79),
    ("chest",chest,.8),("loot_mages-chest",mage,.8),("pandoras-box",pandora,.72),
    ("loot_travelers-wagon",wagon,.89),("loot_corpse",remains,.85),
    ("artifact_minor",medal,.73),("artifact_major",orb,.66),("artifact_relic",crown,.8)]


def grain(folder):
    """Weathered fibres and narrow fissures, shared by every timber part."""
    noise = np.random.default_rng(42)
    y, x = np.indices((256,256))
    wave = y+3*np.sin(x*tau/128+y*.22)+2*np.sin(tau*x/256)
    value = 191+noise.normal(0,16,x.shape)+noise.normal(0,23,256)[wave.astype(int)%256]
    value += 21*np.sin(wave*1.03)+10*np.sin(wave*2.7)
    value -= 67*((wave%19<1.6) & (np.sin(x*.057+y*.024)>0))
    (folder/"textures").mkdir(exist_ok=True)
    lib["png"](folder/"textures/object_quarry_grain.png",np.stack([value+6,value,value-8],-1))


def generate(folder, capped_corpse=False):
    folder.mkdir(parents=True,exist_ok=True)
    grain(folder)
    for name,make,width in models:
        rng.seed(name)
        if capped_corpse and name == "loot_corpse":
            remains(detailed=False)
        else:
            make()
        yaw = pickup_surfaces.LOOT_YAW.get("object_"+name)
        if yaw:
            rotate(0,yaw)
        export(folder,"object_"+name,width)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--capped-corpse", action="store_true",
                        help="Stage the comparison with the regular 3,000-triangle cap (ADR-763).")
    args = parser.parse_args()
    generate(args.folder, args.capped_corpse)
