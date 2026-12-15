"""Compact terrain studies. Run through landmarks.py OUTPUT --shared with NumPy, SciPy and Pillow."""
from math import cos, sin, tau, pi
import random

import numpy as np

from landscapes import ROOT, export, rgb

# Ground, main structure, secondary material and exposed edges.
FAMILIES = {
    'knolls': ('BB/BB', {
        'cinderwood_stump': '392c28 55423a 56231d ea5929',
        'crows_nest': '524f42 837966 6e762c bdb65f',
        'cave_pearls': '39324c 716589 86c8dd f2d198',
        'blister_field': '30292b 5a4640 331e1c e78134',
        'frozen_rootball': '6c879f b0ccd7 92735c e3f6ff',
        'hoarfrost_thicket': '657f97 a8c0ce 7792a5 f0fcff',
        'red_winterberries': '8090a2 cedce3 456652 b71f17',
    }),
    'volcanic_cone': ('BBBB/BBBB/BBBB/BBBB', {
        'volcano_medium_fire': '302526 57403a 9a3016 ff962a',
        'volcano_medium_fire_caldera': '403539 816661 d14718 ffc437',
        'volcano_large_fire': '292429 493938 a3210f ff7320',
        'volcano_large_fire_caldera': '392e31 635251 bf4821 ffad27',
    }),
    'shingle': ('BBB/BBB', {
        'buried_rails': '29282e 524e51 694c36 9d8571',
        'clutter_clay_scales': '83593e c58959 d19b71 e0b38b',
        'clutter_split_shale': '494853 777785 616574 a7a2a3',
        'clutter_ochre_gravel': '915636 d38744 a75d36 f1bd71',
        'clutter_ash_gravel': '343139 685957 463837 a49a98',
        'clutter_flint_shingle': '514a44 92867c 655d54 e1d7c6',
        'clutter_halite_crust': '988369 d3bd9d a79983 eae4db',
    }),
    'brake': ('BB/BB', {
        'bearberry_bank': '635541 9a8868 57672f 9e2821',
        'sootthorn_brake': '32292c 604b46 723327 e6471b',
        'sootbriar': '3e3634 685049 433832 ad8c42',
        'charred_coppice': '302c29 524238 352824 967056',
    }),
    'cleft': ('BB/BB', {
        'windswept_cleft_boulders': '544943 91887c 87563c d7ae79',
        'blighted_cleft_boulders': '493e40 95817c 774039 b16a49',
        'ochre_cleft_boulders': '975831 d89554 af7039 f6be73',
        'smoky_cleft_boulders': '342b31 64534f 8d4127 ca7954',
        'glacial_cleft_boulders': '55738a 9cc2d7 6392aa ebfaff',
        'veined_cleft_boulders': '3e374b 797291 634887 d1b5ed',
        'reed_cleft_boulders': '434537 8c8b67 526533 afa66b',
    }),
    'moraine': ('BB/BB', {
        'brash_ice_field': '5d788e a5c9d8 719bb3 edffff',
        'ochre_river_stones': '8c5230 d6985a a46439 edbf84',
    }),
    'fossil': ('BBB/BBB', {
        'clutter_fossil_bed': '796044 b09b74 cdb289 f4e0b0',
        'clutter_sandstone_flakes': '7a432d b56546 d79264 e4b18a',
    }),
    'hummock': ('BB/BB', {
        'obstacle_cotton_hummock': '50482b 738032 787232 f5efd7',
        'obstacle_iron_nodules': '3f2520 8b452a 632c20 ce6b38',
    }),
    'erosion_arch': ('BBB/BBB', {
        'amethyst_grotto': '403948 796a85 804abc d0afef',
        'ember_chapel': '3b3031 654b42 b64219 f99942',
        'frost_gate': '668398 a1cde3 76b4cf eefcff',
        'burial_gate': '635846 a89679 78803d ccb373',
    }),
    'slab_cairn': ('BB/BB', {
        'cairn_of_the_north': '655846 a49a80 7d8738 dfbc87',
        'hoary_cairn': '59616a 84898d 657263 f1f5f6',
    }),
    'glacial_erratic': ('B', {
        'ochre_lone_boulder': '99623d d19861 935534 f3d295',
        'smoky_lone_boulder': '403839 514646 865142 b99d7e',
        'bramble_lone_boulder': '504932 948875 647336 9fad57',
        'blighted_lone_boulder': '534541 8b746e 734336 b69c75',
    }),
    'shelf_rock': ('BB/BB', {
        'blighted_stepped_ledges': '53433c 896f66 873f28 b9a687',
        'smoky_stepped_ledges': '342f34 544841 713e2e b68865',
        'glacial_stepped_ledges': '597587 89abbe 96cae1 edfaff',
    }),
    'ice_ravine': ('BB/BB', {
        'glacial_saddle': '425e73 779cb9 486a87 bce6ef',
        'winter_chasm': '67737c aecad6 5b7788 f3faff',
    }),
    'quartz_fan': ('BB/BB', {
        'blue_crystal_spray': '383647 625c75 335875 92bace',
        'obsidian_bloom': '37292a 50403b 402c29 995839',
    }),
    'fungus_ring': ('BBB/BBB/BBB', {
        'glowcap_court': '393538 dab287 336a65 7ca898',
        'lantern_caps': '433336 e4bb85 a8542c cd8a42',
        'violet_parasols': '342f3d cfb999 6e4959 976884',
    }),
    'stone_trio': ('BB/BB', {
        'three_sisters': '61563c a6997a 6d7a35 c2b485',
        'veiled_columns': '3e3746 726985 655191 a797c2',
    }),
    'spring_basin': ('BBB/BBB/BBB', {
        'flooded_pit': '3a3636 696165 68452c 376569',
        'opal_well': '40394a 786980 635145 559d99',
        'pit_pond': '4e433d 766455 90613b 467c74',
    }),
    'spire_grove': ('BB/BB', {
        'calving_cathedral': '567992 92bfd9 5e9bbb e3f7ff',
        'vitrified_pinnacle': '392f32 5e4640 933e24 e19758',
        'stone_forest': '36313e 726982 655784 b8accd',
    }),
}


def textures(folder, shape, finishes):
    """Related relief and roughness with individual mineral stains for each finish."""
    rng = np.random.default_rng(sum(ord(c)*(i+1) for i,c in enumerate(shape)))
    from PIL import Image

    size = 1024
    y,x = np.indices((size,size))/(size//2)

    def save(name,pixels):
        Image.fromarray(pixels.clip(0,255).astype('u1')).save(folder/f'{name}.png')

    slot = (x>=1).astype(int)+2*(y>=1)

    def noise(n, a=x, b=y):
        grid = rng.normal(size=(2*n,2*n))
        i,j = np.floor(a*n).astype(int),np.floor(b*n).astype(int)
        u,v = a*n-i,b*n-j
        u,v = u*u*(3-2*u),v*v*(3-2*v)
        return sum(grid[(j+t)%(2*n),(i+s)%(2*n)]*abs(1-s-u)*abs(1-t-v)
                   for t in range(2) for s in range(2))

    # Reuse the terrain grain so props and the ground share the same mineral detail.
    def surface(name):
        path = ROOT/'src/Godot/EternalWars.Godot.Assets/textures/terrain'/f'{name}.png'
        with Image.open(path) as source:
            sample = np.array(source.convert('L').resize((size,size),Image.Resampling.LANCZOS),float)
        return (sample-sample.mean())/max(1,sample.std())

    rock = surface('cliff' if shape in ('shelf_rock','erosion_arch','slab_cairn') else 'rock')
    ground = surface('rocky_ground')
    detail = np.where(slot==0,ground,rock)
    if shape=='ice_ravine':
        detail = surface('ice')
    if shape in ('quartz_fan','fungus_ring','spring_basin'):
        detail[slot>=2] = 0
    grain = rng.normal(size=x.shape)
    cloud = noise(4)*.64+noise(10)*.36+noise(25)*.21
    u,v = x+.034*cloud,y+.041*noise(6)+.012*noise(21)
    # Intersecting hairline fractures in the weathered stone.
    joint = noise(6,u,v)+.12*noise(17,u,v)+.024*noise(61)
    cracks = np.exp(-34*abs(joint))
    # Thin branching seams, worn mineral edges and pinholes break up the large planes.
    fleck = noise(94)+.5*grain
    pores = np.clip((-fleck-1.29)*1.32,0,1)
    seams = np.exp(-17*abs(noise(19,u,v)+.1*noise(47)))*np.clip(.48+.65*cloud,0,1)
    veins = np.exp(-62*abs(joint-.086))*.72+seams
    grit = noise(36)*.32+noise(72)*.23+grain*.21
    relief = cloud+.19*detail+.32*grit-.63*cracks-.32*pores+.18*veins
    pigment = .074*cloud+.143*grit-.27*cracks+.092*detail+.22*veins-.19*pores
    rough = 198+grit*27+pores*21-veins*32+cloud*11
    occlusion = 251-47*cracks-38*pores-12*seams
    if shape=='ice_ravine':
        relief *= .54
        rough = 123+cloud*24+grit*23
        pigment += .27*seams+.22*cracks
    if shape=='quartz_fan':
        # Cleavage planes and small trapped inclusions, with polished faces.
        crystal = slot>=2
        inclusions = np.clip((fleck-1.43)*1.52,0,1)
        relief[crystal] *= .23
        pigment[crystal] = (.07*cloud+.28*veins+.29*inclusions+.045*grit)[crystal]
        rough[crystal] = (96+21*cloud+42*veins)[crystal]
    if shape=='spring_basin':
        wood,water = slot==2,slot==3
        grain_lines = noise(12,x*.43,y*6+.092*cloud)+.57*noise(23,x*.81,y*7+.048*cloud)
        splits = np.clip((-grain_lines-1.24)*1.6,0,1)
        relief[wood] = (.23*grain_lines-.23*splits)[wood]
        pigment[wood] = (.12*cloud+.15*grain_lines-.22*splits+.041*grain)[wood]
        depth = np.hypot(x-1.5,y-1.5)
        ripples = .34*np.sin(104*depth+cloud*1.72)+noise(14,x,y*3)+.41*noise(41,x,y*2.7)
        relief[water] = .086*ripples[water]
        pigment[water] = (np.clip(depth*1.56-.55,-.56,.17)+.067*ripples)[water]
        rough[water] = 81
        occlusion[water] = 255
    if shape=='fungus_ring':
        cap = slot>=2
        radial = np.hypot(x%1-.5,y-1.5)
        angle = np.arctan2(y-1.5,x%1-.5)
        fibres = np.sin(102*angle+cloud*2)*np.clip(3*radial,0,1)
        spots = np.clip((noise(32)+.37*fleck-1.36)*2.6,0,1)*cap
        pigment[cap] = (.14*cloud+1.24*radial-.39+.089*fibres+.064*fleck)[cap]
        relief[cap] = (.08*fibres+.15*spots+.045*fleck)[cap]
        rough[cap] = (161+21*cloud+43*spots)[cap]
        pigment[slot==1] *= .32
    if shape in ('brake','knolls','hummock'):
        growth = slot>=2
        # Fine stippling and darker pockets under the clusters.
        pigment[growth] = (.16*cloud+.22*grit-.26*pores+.06*fleck)[growth]
        rough[growth] = (161+29*cloud)[growth]
        relief[growth] *= .61
    if shape=='volcanic_cone':
        crust = np.clip(2*abs(noise(6,u,v))-.29,0,1)
        pigment[slot==3] = (.19*cloud-.76*crust)[slot==3]
        rough[slot==3] = 123
    # Two finer octaves are resolved at 512 texels per material quadrant.
    dust = noise(187)+grain*.29
    grit_line = noise(67,u,v)+.31*dust
    inclusions = np.clip((dust-1.11)*1.6,0,1)
    micro = np.exp(-13*abs(grit_line))*np.clip(1.7*seams+1.3*cracks+.18,0,1)
    tooth = .083*dust+.071*inclusions-.19*micro
    if shape=='spring_basin':
        tooth[wood] += .11*noise(38,x*.65,y*5+.045*cloud)[wood]
        tooth[water] *= .035
    if shape=='fungus_ring':
        tooth[cap] *= .43
    if shape=='quartz_fan':
        tooth[crystal] *= .21
    relief = 1.33*relief+tooth
    rough += 86*tooth
    occlusion -= 32*micro
    pigment += .79*tooth
    dy,dx = np.gradient(relief)
    normal = unit(np.stack((-dx,dy,np.ones_like(x)),axis=2))
    save(shape+'_normal',127.5*(1+normal))
    save(shape+'_orm',np.stack((occlusion,rough,np.zeros_like(x)),axis=2))
    for label,colors in finishes.items():
        tones = np.array([rgb(c) for c in colors.split()],float)
        if "glacial" in label or "winter" in label or "frost" in label or "calving" in label:
            tones[1] = [.54*tones[1,0]+65,.58*tones[1,1]+72,.62*tones[1,2]+76]
        base = tones[slot]
        stain = noise(5,u,v)+.4*noise(17)+.21*grain
        deposit = np.clip((stain-.68)*.78,0,1)*(slot<=1)
        if shape in ('fungus_ring','spring_basin','quartz_fan'):
            deposit *= .19
        base += (tones[2]-base)*deposit[...,None]*.72
        variation = pigment+.041*stain
        if shape=='volcanic_cone':
            glow = np.clip(1-abs(joint)*11,0,1)*np.clip(.46+cloud,0,1)*(slot==1)
            base += (tones[2]-base)*glow[...,None]
        if shape=='fungus_ring':
            base += (tones[1]-base)*spots[...,None]*.79
        # Mineral specks vary in colour as well as value between regional finishes.
        speck = np.clip((noise(214)+grain*.41-1.31)*1.8,0,1)*(slot<=1)
        base += (tones[3]-base)*speck[...,None]*.31
        save(label+'_albedo',base*(1+variation[...,None]))


class Habitat:
    def __init__(self, shape, mask):
        self.rng = random.Random('split granite' if shape=='cleft' else shape)
        self.u = self.rng.uniform
        self.w,self.d = len(mask.split('/')[0]),len(mask.split('/'))
        self.caps = []
        self.points,self.faces,self.slots,self.soft = [],[],[],[]

    def shell(self, rings, slot, soft=.35, tint=1, *, top_cap=True, bottom_cap=True):
        """Join cross sections, keeping each piece's colour and edge hardness."""
        n = len(rings[0])
        base = len(self.points)
        for i,ring in enumerate(rings):
            self.points.extend(ring)
            if i:
                for j in range(n):
                    a = base+(i-1)*n+j
                    b = base+(i-1)*n+(j+1)%n
                    self.faces.extend(((a,a+n,b),(b,a+n,b+n)))
        if bottom_cap and len(rings)>1:
            self.faces.extend((base,base+j,base+j+1) for j in range(1,n-1))
        top = base+(len(rings)-1)*n
        if top_cap:
            self.faces.extend((top,top+j+1,top+j) for j in range(1,n-1))
        self.slots.extend([slot]*(len(self.points)-base))
        self.soft.extend([(soft,tint)]*(len(self.points)-base))

    def rock(self,x,z,y,w,d,h,slot=1,n=9,profile=None,lean=(0,0),angle=0,rough=.15,soft=.34):
        u = self.u
        profile = profile or [(0,.76),(.22,.99),(.7,.92),(.93,.72),(1,.42)]
        phase = u(0,tau)
        contour = [(a+u(-.6,.6)/n,u(1-rough,1+rough)) for a in (phase+tau*j/n for j in range(n))]
        tilt = u(-.17,.17)
        rings = []
        for f,r in profile:
            ring = []
            for a,k in contour:
                radius = r*k*u(1-rough*.47,1+rough*.47)
                dx,dz = w*cos(a)*radius,d*sin(a)*radius
                ring.append((x+dx*cos(angle)-dz*sin(angle)+f*lean[0],
                             y+h*(f+r*(tilt*cos(a)+u(-rough,rough)*.31)),
                             z+dx*sin(angle)+dz*cos(angle)+f*lean[1]))
            rings.append(ring)
        self.shell(rings,slot,soft,u(.86,1.08))

    def chip(self,x,z,w,d,h,slot,n,profile,angle=0):
        # Keep loose scree on the soil even at the narrowest parts of its rim.
        inset = max(1,np.hypot(x/self.w,z/self.d)/.373)
        x,z = x/inset,z/inset
        a,b,c = self.soil
        u,v = b-a,c-a
        det = u[:,0]*v[:,2]-u[:,2]*v[:,0]
        dx,dz = x-a[:,0],z-a[:,2]
        s = (dx*v[:,2]-dz*v[:,0])/det
        t = (dz*u[:,0]-dx*u[:,2])/det
        inside = (s>=0)&(t>=0)&(s+t<=1)
        height = (a[:,1]+s*u[:,1]+t*v[:,1])[inside].max()
        self.rock(x,z,height-min(.014,.24*h),w,d,h,slot,n,profile,angle=angle)

    def ground(self, basin=False):
        u = self.u
        n = 46
        edge = [u(.87,1.03) for _ in range(n)]
        rings = []
        for radius,height in [(1,-.078),(.94,.014),(.81,.057),(.67,.065),(.49,.069),(.31,.065),(.12,.06)]:
            rings.append([(.49*self.w*cos(tau*j/n)*radius*edge[j],height+u(-.023,.023),
                           .49*self.d*sin(tau*j/n)*radius*edge[j]) for j in range(n)])
        self.shell(rings,0,.79,bottom_cap=False)
        self.soil = np.asarray(self.points)[np.asarray(self.faces)].transpose(1,0,2)
        for i in range(33 if self.w>1 else 18):
            a = i*2.4
            r = u(.67 if basin else .43,.9)
            x,z = .46*self.w*r*cos(a),.46*self.d*r*sin(a)
            size = u(.041,.15)*min(1,self.w*.55)
            self.chip(x,z,size,size*u(.59,1.09),size*u(.79,1.54),int(i%4!=0 and self.shape!="fungus_ring"),5,
                      [(0,.83),(.51,1),(1,.48)],angle=a)
            if i%2==0:
                self.chip(x+size,z,size*.41,size*.36,size*.65,0,5,[(0,1),(.89,.6)])

    def build(self,shape):
        self.shape = shape
        if shape=='shingle':
            self.shingle()
            return
        self.ground(shape=='spring_basin')
        getattr(self,shape)()
        # Cluster chips along the apron instead of scattering isolated pebbles.
        for i in range(7 if shape in ("erosion_arch","ice_ravine") else 10):
            a = i*2.4
            x,z = .378*self.w*cos(a),.378*self.d*sin(a)
            if shape=='fungus_ring':
                for j in range(7):
                    t = j*2.4
                    h = self.u(.095,.26)
                    dx,dz = cos(t)*h*.64,sin(t)*h*.64
                    width = self.u(.012,.036)
                    base = len(self.points)
                    self.points.extend([(x,.039,z),(x+dx*.42-width*sin(t),h*.66,z+dz*.42+width*cos(t)),
                                        (x+dx,h,z+dz),(x+dx*.42+width*sin(t),h*.66,z+dz*.42-width*cos(t))])
                    self.slots.extend([0]*4)
                    self.soft.extend([(0,.67),(0,1.15),(0,1.65),(0,1.24)])
                    for tri in [(0,1,2),(2,3,0)]:
                        self.faces.append(tuple(base+k for k in tri))
                        self.faces.append(tuple(base+k for k in tri[::-1]))
            else:
                for j in range(3):
                    r = self.u(.026,.078)*min(1,self.w*.6)
                    self.chip(x+self.u(-.081,.081),z+self.u(-.081,.081),r,r*.75,r*1.1,
                              int(j!=1),4,[(0,1),(1,.42)],angle=a)

    def fracture(self,x,z,y,w,d,h,slot=1,angle=0,lean=0,tilt=0,wear=.16):
        """Intersect chipped planes in local space, then shear along the bedding plane."""
        from scipy.spatial import HalfspaceIntersection, ConvexHull
        u = self.u
        planes = []
        for i in range(3):
            for sign in (-1,1):
                normal = [u(-wear,wear) for _ in range(3)]
                normal[i] = sign
                planes.append([*normal,-1])
        for i in range(48):
            a = i*2.4
            b = u(-1,1)
            r = (1-b*b)**.5
            planes.append([r*cos(a),b,r*sin(a),-u(.93,1.16)])
        verts = HalfspaceIntersection(np.array(planes),np.zeros(3)).intersections
        hull = ConvexHull(verts)
        faces = hull.simplices.copy()
        a,b,c = verts[faces].transpose(1,0,2)
        reverse = (a*np.cross(b-a,c-a)).sum(axis=1)<0
        faces[reverse] = faces[reverse,::-1]
        xx,yy,zz = verts.T
        dx,dz = w*xx+lean*.5*(yy+1),d*zz
        self.faces.extend(faces+len(self.points))
        self.points.extend(zip(x+dx*cos(angle)-dz*sin(angle),
                               y+h*.5*(yy+1)+tilt*xx,
                               z+dx*sin(angle)+dz*cos(angle)))
        self.slots.extend([slot]*len(verts))
        tint = u(.83,1.07)
        self.soft.extend((.31,tint*(.89+.12*t)) for t in yy)

    def shards(self,count,radius,height):
        for i in range(count):
            a = i*2.4
            r = radius*((i+.2)/count)**.6
            h = height*self.u(.61,1.13)*(1-.67*r/radius)
            w = h*self.u(.082,.16)
            self.rock(r*cos(a),r*sin(a),.04,w,w,h,2+int(i%4==1),6,
                      [(0,.96),(.38,1),(.74,.97),(.81,.93),(.84,.84),(.965,.19),(1,.018)],
                      (r*cos(a)*.95,r*sin(a)*.95),rough=.044,soft=.015)

    def erosion_arch(self):
        # Two abutments and the weathered remains of a natural bridge.
        for side in (-1,1):
            for i in range(4):
                self.fracture((.93-.034*i*i)*side,.06,.015+i*.316,.37+.05*cos(i),.48-.04*i,
                              .45,angle=.12,lean=-side*.108,tilt=-side*.087)
            for i in range(4):
                a = 1.57*i
                self.fracture(.95*side+.27*cos(a),.36*sin(a),.018,.21,.23,
                              self.u(.3,.91),angle=a,lean=-.14)
        self.fracture(0,.01,1.31,.91,.41,.39,tilt=.084)
        self.fracture(.24,-.05,1.56,.69,.32,.21,tilt=.073)
        self.fracture(-.49,.08,1.48,.43,.42,.24,tilt=.041)
        self.shards(9,.265,.88)

    def slab_cairn(self):
        for x,z,count,size in [(-.09,-.08,8,.64),(.5,.46,4,.23)]:
            y = .034
            for i in range(count):
                w = size*(1-.109*i)
                h = w*self.u(.42,.67)
                self.rock(x,z,y,w,w*self.u(.59,.87),h,1,17,
                          [(0,.69),(.18,.93),(.51,1),(.83,.88),(1,.66)],
                          angle=i*1.67,rough=.12,soft=.51)
                x += self.u(-.18,.18)*w
                y += h*.889

    def glacial_erratic(self):
        self.fracture(-.105,-.05,.021,.256,.33,.79,lean=.07,tilt=.096)
        self.fracture(.215,.01,.01,.126,.286,.72,lean=.059,tilt=-.063)
        self.fracture(-.14,.258,.025,.212,.109,.42,lean=.06,tilt=.078)
        for i in range(8):
            self.fracture(.29*cos(i),.32*sin(i),.014,.074,.071,self.u(.12,.22),angle=i)

    def shelf_rock(self):
        for x,z,w,d,h,n in [(-.19,-.37,.57,.34,1.19,5),(.48,-.17,.29,.45,.81,4),
                            (-.44,.13,.37,.31,.69,3),(.11,.47,.54,.24,.42,2)]:
            for i in range(n):
                self.fracture(x+.034*i,z-.022*i,.01+i*h/n,w*self.u(.86,1.07),
                              d,h/n*1.13,angle=.18,tilt=w*.21,wear=.09)
        for i in range(6):
            self.fracture(self.u(-.5,.5),self.u(.52,.72),.04,.18,.1,.135,angle=i)

    def ice_ravine(self):
        for side in (-1,1):
            for i in range(5):
                x,z = side*self.u(.31,.47),.282*(i-2)
                h = self.u(.76,1.33)-.145*abs(i-2)
                self.fracture(x,z,.018,.225,.173,h,1 if i%3 else 3,
                              angle=.13,lean=.16*side,tilt=side*.16)
                self.fracture(x*.58,z,.016,.099,.149,h*.58,1,lean=.09*side,tilt=.068)
        self.shards(6,.11,.44)

    def quartz_fan(self):
        self.shards(46,.39,1.73)

    def fungus_ring(self):
        for i,(x,z,h,w) in enumerate([(-.27,-.23,1.17,.51),(.46,-.47,.89,.41),
                                      (-.79,.3,.64,.31),(.26,.39,.69,.36),
                                      (.87,.15,.37,.23),(-.39,.69,.31,.206),
                                      (-.63,.65,.24,.145),(.6,.58,.32,.16),
                                      (.07,-.83,.48,.244)]):
            dx,dz = .18*x,.15*z
            self.rock(x,z,.026,w*.29,w*.29,h,1,12,
                      [(0,1.14),(.19,.85),(.6,.52),(.9,.48),(1,.74)],
                      (dx,dz),rough=.08,soft=.96)
            # Pale undersides and a thin undulating rim, with a darker central umbo.
            rings = []
            n = 27
            for r,t in [(.09,-.11),(.65,-.08),(1,0),(.98,.063),(.82,.152),(.64,.22),(.46,.26),(.27,.29),(.072,.35)]:
                ring = []
                for j in range(n):
                    a = tau*j/n
                    radius = r*w*(1+.067*sin(4*a+i)+.048*sin(7*a))
                    lift = .12*sin(a+i)+.075*sin(3*a+i)+.033*cos(6*a)
                    ring.append((x+dx+radius*cos(a),h+w*t+radius*lift,z+dz+radius*sin(a)))
                rings.append(ring)
            self.shell(rings[:3],1,.72,top_cap=False)
            self.caps.append((len(self.points),n*(len(rings)-2),x+dx,z+dz,w))
            self.shell(rings[2:],2+int(i in (2,6,7)),.86,bottom_cap=False)

    def stone_trio(self):
        for x,z,h in [(-.46,.17,1.22),(.06,-.41,1.53),(.41,.32,.99)]:
            self.fracture(x,z,.02,.236,.253,h,lean=-.102,tilt=.084)
            self.fracture(x+.14,z+.11,.02,.138,.152,h*.74,lean=-.076,tilt=.05)
            for i in range(4):
                self.fracture(x+.24*cos(i*1.5),z+.25*sin(i*1.5),.016,.12,.13,
                              self.u(.16,.41),angle=i)
        self.shards(8,.19,.38)

    def spring_basin(self):
        self.shell([[(.79*cos(tau*i/40),.155,.79*sin(tau*i/40)) for i in range(40)]],3,1)
        for i in range(17):
            a = tau*i/17
            self.fracture(.81*cos(a),.81*sin(a),.02,.153,.149,self.u(.19,.27),angle=a)
        for side in (-1,1):
            self.rock(.79*side,-.2,.03,.151,.151,.98,2,4,[(0,1),(1,1)],rough=.018)
        self.shell([[(x,y,z) for x,z in [(1.07,-.31),(1.07,-.09),(-1.07,-.09),(-1.07,-.31)]]
                    for y in (.91,1.1)],2,.07)

        # Raised metal studs and a small stave bucket next to the stone lining.
        for i in range(12):
            a = tau*i/12
            self.rock(.56+.137*cos(a),.92+.137*sin(a),.084,.034,.052,.283,2,5,
                      [(0,.86),(.91,1),(1,.93)],angle=a,lean=(.018*cos(a),.018*sin(a)),rough=.03)
        for y,r in [(.114,.172),(.303,.188)]:
            self.shell([[(.56+r*cos(tau*i/18),h,.92+r*sin(tau*i/18)) for i in range(18)]
                        for h in (y,y+.032)],0,.17,.63,top_cap=False,bottom_cap=False)
        self.shell([[(.56+.117*cos(tau*i/16),.251,.92+.117*sin(tau*i/16))
                     for i in range(16)]],0,.3,.44)
        for side in (-1,1):
            self.rock(.79*side,-.07,.973,.033,.031,.072,0,7)
        # Diagonal braces, pegs and a projecting end to the winch.
        for side in (-1,1):
            self.shell([[(side*x+dx,y,z) for dx,z in [(-.066,-.27),(.066,-.27),(.066,-.13),(-.066,-.13)]]
                        for x,y in [(.79,.57),(.46,.93)]],2,.1,.76)
            self.shell([[(x,y,z) for x,z in [(side*.79-.107,-.317),(side*.79+.107,-.317),
                                               (side*.79+.107,-.084),(side*.79-.107,-.084)]]
                        for y in (.78,.836)],0,.1)
        self.shell([[(x,y,z) for x,z in [(.998,-.27),(1.085,-.27),(1.085,-.12),(.998,-.12)]]
                    for y in (.6,1.02)],2,.07)
        self.shell([[(x,y,z) for x,z in [(1,-.242),(1.31,-.242),(1.31,-.15),(1,-.15)]]
                    for y in (.6,.68)],2,.07)

        # A winding rope around the crossbeam and a line into the pool.
        for i in range(7):
            x = -.16+i*.044
            self.shell([[(x+dx,y,z) for dx in (-.02,.02) for z in
                         ((-.326,-.074) if dx>0 else (-.074,-.326))]
                        for y in (.89,1.12)],0,.4)
        self.rock(.11,-.08,.14,.014,.014,.81,0,6,[(0,1),(1,1)],rough=.01)

    def spire_grove(self):
        for i in range(13):
            a = i*2.4
            r = .69*(i/13)**.54
            w = .212-.103*r
            h = self.u(1.48,2.01)*(1-.91*r)
            x,z = r*cos(a),r*sin(a)
            self.fracture(x,z,.016,w,w,h*.77,angle=a,lean=.064,tilt=w*.6)
            self.rock(x+.053*cos(a),z+.053*sin(a),h*.46,w*1.12,w*.98,h*.53,1,7,
                      [(0,.87),(.45,.82),(.78,.47),(1,.041)],
                      (.12*cos(a),-.08),rough=.24,soft=.19)

    def knolls(self):
        for i in range(6):
            a = i*2.4
            r = self.u(.45,.69) if i else 0
            x,z = r*cos(a),r*sin(a)
            rise = self.u(.21,.32) if i else .66
            self.rock(x,z,.04,.32,.29,rise,1,11,lean=(.03,-.05))
            for j in range(6):
                b = j*2.4
                s = self.u(.095,.21) if j else 0
                w = self.u(.057,.12)
                self.rock(x+s*cos(b),z+s*sin(b),rise*.64,w,w,self.u(.18,.37) if i else .51,
                          3 if j%3 else 2,8,[(0,.64),(.59,1),(.92,.74),(1,.42)],
                          lean=(.05*cos(b),.05*sin(b)),soft=.64)

    def volcanic_cone(self):
        # Continuous radial folds cut from the rim down to the toe of the cone.
        n = 96
        rims = [self.u(-.13,.14) for _ in range(n)]
        rings = []
        for r,y in [(1.83,-.04),(1.71,.14),(1.37,.32),(1.12,.55),(1.05,.81),
                    (.99,1.08),(.89,1.36),(.81,1.47),(.68,1.38),(.59,1.09),(.445,.39)]:
            ring = []
            for j in range(n):
                a = tau*j/n
                fold = .087*sin(7*a)+.047*sin(12*a)+.42*rims[j]
                radius = r*(1+fold+self.u(-.032,.032))
                h = y*(1+.092*sin(4*a)+rims[j]+self.u(-.033,.033))
                # One flank has collapsed. The lower lip opens toward the lava channel.
                breach = max(0,cos(a-1.29))**10
                h *= 1-.52*breach+.18*cos(a+.64)
                ring.append((radius*cos(a)+.11*y,h,radius*sin(a)))
            rings.append(ring)
        self.shell(rings,1,.46,top_cap=False,bottom_cap=False)
        self.shell([[(.14+.575*cos(tau*j/48),.736,.575*sin(tau*j/48)) for j in range(48)]],3)
        for i in range(23):
            a = i*2.4
            r = self.u(1.02,1.67)
            self.fracture(r*cos(a),r*sin(a),.02,.18,.16,(1.98-r)*self.u(.52,.93),
                          angle=a,lean=-.18)

    def shingle(self):
        for i in range(72):
            a = i*2.4
            r = .93*(i/72)**.67
            w = self.u(.086,.355)*(1.16-.74*r)
            self.rock(1.41*r*cos(a),.95*r*sin(a),0,w,w*self.u(.48,.83),
                      w*self.u(.57,.98),i%4,7,[(0,.71),(.26,1),(.73,.88),(1,.58)],
                      angle=self.u(-.8,.8),rough=.23)
        # Long, partially buried splinters read as bedded shale or old sleepers.
        for i in range(4):
            self.rock(.47*i-.69,self.u(-.18,.18),.018,.113,self.u(.45,.75),.126,2,8,
                      [(0,.92),(.72,1),(1,.86)],angle=.16,rough=.176)

    def brake(self):
        for i in range(7):
            a = i*2.4
            x,z = (.57*cos(a),.57*sin(a)) if i else (0,0)
            for j in range(7):
                b = j*2.4
                h = self.u(.26,.55)
                dx,dz = .21*cos(b),.21*sin(b)
                self.rock(x,z,.035,.034,.033,h,1,5,[(0,1),(.61,.74),(1,.2)],(dx,dz))
                self.rock(x+dx,z+dz,h*.63,.123,.098,h*.57,2,6,
                          [(0,.48),(.56,1),(1,.21)],(.051*cos(b),.051*sin(b)))
                if j%2:
                    for side in (-1,1):
                        self.rock(x+dx+.046*side,z+dz,h*1.04,.054,.053,.106,3,6,
                                  [(0,.51),(.46,1),(1,.36)],soft=.84)

    def cleft(self):
        for side in (-1,1):
            x = side*.405
            self.fracture(x,0,.02,.254,.32,1.54,lean=side*.035,tilt=-side*.19)
            self.fracture(x+.08,.225,.02,.16,.18,1.14,lean=side*.065,tilt=-side*.123)
            for j in range(8):
                a = j*tau/8
                self.fracture(x+.26*cos(a),.34*sin(a),.037,.117,.11,self.u(.13,.41),angle=a)
        self.shards(10,.18,.39)

    def moraine(self):
        # A broken ridge of slanted blocks above a fan of fine moraine debris.
        for i in range(21):
            x = self.u(-.71,.71)
            z = self.u(-.49,.44)
            w = self.u(.086,.237)
            height = .19+.48*(1-abs(x))*(.66-z)
            self.fracture(x,z,.032,w,1.34*w,height,1 if i%4 else 3,-.38,.096,.065)
        self.fracture(-.28,-.38,.032,.24,.31,.89,angle=-.32,lean=.14,tilt=.081)
        self.fracture(.21,-.37,.032,.21,.23,.74,angle=-.52,lean=.14,tilt=.08)

    def fossil(self):
        for i in range(15):
            a = i*2.4
            r = .75*(i/15)**.6
            self.fracture(1.36*r*cos(a),r*sin(a),.01,.53,.34,.19,1,angle=a,tilt=.049)
        # Fluted, fan-shaped inclusions embedded in the bedding.
        for x,z,w in [(-.47,.16,.63),(.65,-.18,.44),(.35,.47,.29)]:
            for j in range(13):
                a = (j-6)*.131
                self.rock(x+.18*w*sin(a),z-.38*w,.12,.036,.051,.23,3 if j%3 else 2,6,
                          [(0,.35),(.72,1),(1,.71)],(w*.78*sin(a),w*.78*cos(a)),rough=.061)

    def hummock(self):
        for i in range(12):
            a = i*2.4
            r = .65*(i/12)**.6
            x,z = r*cos(a),r*sin(a)
            self.rock(x,z,.024,.31,.26,self.u(.31,.57),1,11,soft=.66)
            for j in range(4):
                b = j*2.4
                dx,dz = .17*cos(b),.17*sin(b)
                h = self.u(.39,.72)
                self.rock(x,z,.19,.031,.027,h-.14,2,5,[(0,1),(1,.46)],(dx,dz))
                self.rock(x+dx,z+dz,h,.082,.08,.173,3,6,[(0,.55),(.47,1),(1,.27)],soft=.81)

    def save(self,folder,shape,finish):
        p = np.array(self.points)
        for axis,size in [(0,self.w),(2,self.d)]:
            v = p[:,axis]
            v -= (v.max()+v.min())*.5
            v *= .98*size/np.ptp(v)
        f = np.array(self.faces)
        assert 0 <= BUDGET[shape]-len(f) <= 1, shape
        a,b,c = p[f].transpose(1,0,2)
        normals = np.cross(b-a,c-a)
        smooth = np.zeros_like(p)
        for j in range(3):
            np.add.at(smooth,f[:,j],normals)
        flat = unit(normals)
        softness,tint = np.array(self.soft).T
        weight = softness[f,None]
        nn = unit(flat[:,None,:]*(1-weight)+unit(smooth)[f]*weight)
        light = tint*ambient(p,a,b,c)*(.94+.06*unit(smooth)[:,1])
        if shape!='spring_basin':
            # Soil moisture at the foot of the stones, wind-bleached tips above.
            light *= .82+.26*np.clip(p[:,1]/.73,0,1)**.62
        # Each triangle gets an undistorted projection, even on near-vertical walls.
        axis = np.argmax(abs(flat),axis=1)[:,None]
        x,y,z = p[f].transpose(2,0,1)
        uv = np.stack((np.where(axis==0,z,x),np.where(axis==1,z,y)),axis=2)
        slot = np.array(self.slots)[f]
        scale = np.full(slot.shape,.218/np.max(abs(p)))
        if shape=='spring_basin':
            scale[slot==3] = .215/.79
        uv = .25+uv*scale[...,None]+.5*np.stack((slot%2,slot//2),axis=2)
        for start,count,cx,cz,width in self.caps:
            # Radial cap pattern stays centred on each mushroom.
            mask = (f>=start)&(f<start+count)
            plane = (np.stack((x,z),axis=2)-[cx,cz])*.202/width
            uv[mask] = (plane+.25+.5*np.stack((slot%2,slot//2),axis=2))[mask]
        colors = np.repeat(light[f,None]*255,3,axis=2)
        if shape=='fungus_ring':
            leaves = (slot==0)&(softness[f]==0)
            colors[leaves] *= [1.32,1.91,.73]
        corners = np.concatenate((p[f],colors,nn,uv),axis=2).reshape(-1,11)
        rows,indices = np.unique(corners,axis=0,return_inverse=True)
        maps = (finish+'_albedo',shape+'_normal',shape+'_orm')
        return export(folder/f'scenery_{shape}.glb',rows[:,:6],{'stone':indices.reshape(-1,3)},
                      detail=(rows[:,6:9],rows[:,9:],maps))


# Per-family budgets in triangles. Reserve the remainder after sculpting for edge wear.
BUDGET = {
    'knolls': 7440, 'volcanic_cone': 8680, 'shingle': 5660, 'brake': 7740,
    'cleft': 7990, 'moraine': 7280, 'fossil': 5850, 'hummock': 7200,
    'erosion_arch': 8710, 'slab_cairn': 6078, 'glacial_erratic': 5186,
    'shelf_rock': 8462, 'ice_ravine': 8574, 'quartz_fan': 6878,
    'fungus_ring': 8450, 'stone_trio': 8574, 'spring_basin': 8178, 'spire_grove': 8014,
}


def weather(scene):
    """Split long exposed rock edges once, sharing displacements across adjacent faces."""
    p = np.asarray(scene.points)
    f = np.asarray(scene.faces)
    a,b,c = p[f].transpose(1,0,2)
    normals = np.cross(b-a,c-a)
    area = np.linalg.norm(normals,axis=1)
    flat = unit(normals)
    sides = {}
    for i,face in enumerate(f):
        for j in range(3):
            u,v = sorted((face[j],face[(j+1)%3]))
            sides.setdefault((u,v),[]).append(i)

    # Skip open borders, hard crystal facets, mushroom caps, timber and water.
    edges = [(u,v,i,j) for (u,v),pair in sides.items() if len(pair)==2 for i,j in [pair]
             if scene.soft[u][0]>0 and (scene.slots[u]<2 or scene.shape=='ice_ravine')]
    u,v,i,j = np.array(edges).T
    length = np.linalg.norm(p[u]-p[v],axis=1)
    span = np.minimum(length,np.minimum(area[i],area[j])/np.maximum(length,1e-8))
    exposure = np.clip((p[u,1]+p[v,1])*2+.3,.1,1)
    score = np.sqrt(length*span)*exposure
    mid = {}
    needed = (BUDGET[scene.shape]-len(f))//2
    assert 0<needed<=len(edges)
    for k in np.argsort(-score,kind='stable')[:needed]:
        left,right,first,second = edges[k]
        direction = flat[first]+flat[second]
        amount = scene.u(-.093,.055)*min(span[k],.38)
        pos = (p[left]+p[right])*.5+amount*direction/max(np.linalg.norm(direction),1e-9)
        mid[left,right] = len(scene.points)
        scene.points.append(pos)
        scene.slots.append(scene.slots[left])
        soft,tint = scene.soft[left]
        scene.soft.append((max(.47,soft),tint*scene.u(.94,1.04)))

    # Split the longest edge first to keep the smaller triangles well proportioned.
    faces = []
    for face in f:
        pieces = [tuple(face)]
        for j in np.argsort(-np.linalg.norm(p[face]-p[np.roll(face,-1)],axis=1)):
            edge = tuple(sorted((face[j],face[(j+1)%3])))
            if edge not in mid:
                continue
            for index,tri in enumerate(pieces):
                if edge[0] in tri and edge[1] in tri:
                    tip = next(t for t in tri if t not in edge)
                    start = tri.index(tip)
                    pieces[index] = (tip,tri[(start+1)%3],mid[edge])
                    pieces.append((tip,mid[edge],tri[(start+2)%3]))
                    break
        faces.extend(pieces)
    scene.faces = faces


def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-12)


def ambient(p,a,b,c):
    """Approximate sky visibility with depth samples over a Fibonacci hemisphere."""
    samples = np.vstack((p,(a+b+c)/3,(a+b)/2,(b+c)/2,(c+a)/2))
    shade = np.zeros(len(p))
    for i in range(20):
        angle = i*2.399963
        y = (i+.5)/20
        r = (1-y*y)**.5
        view = np.array([r*cos(angle),y,r*sin(angle)])
        right = np.array([-sin(angle),0,cos(angle)])
        coords = samples@np.stack((right,np.cross(right,view)),axis=1)
        bins = np.floor((coords-coords.min(axis=0))/.072).astype(int)
        idx = bins[:,0]+(1+bins[:,0].max())*bins[:,1]
        sky = np.full(idx.max()+1,-np.inf)
        depth = samples@view
        np.maximum.at(sky,idx,depth)
        shade += sky[idx[:len(p)]]-depth[:len(p)]>.065
    return 1-.58*shade/20


def build(folder,shape):
    mask,finishes = FAMILIES[shape]
    scene = Habitat(shape,mask)
    scene.build(shape)
    weather(scene)
    textures(folder/'textures',shape,finishes)
    return scene.save(folder,shape,next(iter(finishes)))
