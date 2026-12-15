"""Additional large landscape variants. Stage with python tools/landmarks.py .shots/landmarks."""
import argparse
import csv
from concurrent.futures import ProcessPoolExecutor
from math import cos, sin, tau, pi, hypot
from pathlib import Path

from landscapes import ROOT, BIOMES, Land, export, mix, rgb, shade, textures

# Each line describes a composition, from the dominant silhouette to the surrounding features.
# Numeric suffixes control cluster sizes and the silhouettes of individual elements.
SETS = {
'ice': ('cold', """
Calving cathedral|spire5 ice8
Shattered shelf|slab7 spire2
Blue pressure wall|ridge8 ice4
Driftwood prison|snag3 ice6
Glass tide|wave5 ice3
Frost gate|arch1 spire3
Hollow berg|arch2 slab3
Icebound willow|willow1 ice5
Rime needles|fan9 spire2
Winter jaws|circle8 ice6
Polar crown|circle5 fan6
Floes at anchor|slab5 log3
Frozen cascade|terrace5 ice8
Brash ice field|ice14 slab2
Whitewater breach|split2 wave3
Glacier teeth|ridge5 fan4
Sealed spring|pool1 ice6
Hoarfrost thicket|bush7 ice3
Sunken copse|snag5 slab3
Frozen rookery|stack5 ice4
Blue archipelago|stack3 spire4
Glacial saddle|split4 slab4
Wind-cut obelisk|pillar1 fan5
Stranded firs|fir3 ice4
Rimefall hollow|pool1 willow2 ice3"""),
'lava': ('fire', """
Black organ|pipes15
Ember chapel|arch1 pipes7
Sulphur throat|vent1 sulfur9
Blister field|vent4 clinker6
Burnt orchard|snag5 embers4
Cinderwood stump|stump1 emberbush4
Molten riverbed|wave4 embers7
Basalt causeway|terrace6 pipes5
Obsidian bloom|fan11 clinker4
Ashen chimneys|chimney5 sulfur5
Brimstone spring|pool1 sulfur9
Broken caldera|circle7 vent1
Scoria fins|ridge6 embers4
Furnace crown|spire4 chimney3
Petrified grove|snag3 pipes5
Charcoal windfall|log5 stump2
Glass jaws|split2 fan7
Sootthorn brake|emberbush8 clinker5
Cooled lava tongues|wave7 clinker4
Black slag heap|heap1 embers4
Basalt bridge|arch2 vent2
Riven forge|split5 chimney2
Sulphur staircase|terrace4 sulfur11
Pyre of roots|stump3 log3 embers5
Vitrified pinnacle|pillar1 spire4"""),
'subterranean': ('deep', """
Amethyst grotto|arch1 fan7
Lantern caps|bell5 moss4
Violet parasols|cap4 bell3
Sulphur shelves|pillar1 shelf9
Hanging roots|arch2 roots7
Giant puffballs|puff8 moss6
Blue crystal spray|fan12 moss3
Dripstone organ|pipes9 needle7
Opal well|pool1 fan5
Cave pearls|pool1 puff6
Stone forest|needle13
Veiled columns|pillar3 roots5
Glowcap court|bell8 puff3
Mycelium throne|stump1 shelf7 cap2
Deepwater lip|terrace4 pool1
Glass fault|split3 fan6
Blind grove|cap7 moss3
Fungal nursery|puff4 bell4 cap2
Quartz sanctuary|circle6 spire3
Flowstone cataract|wave5 needle5
Toadstool bridge|arch1 cap4
Spore chimney|chimney3 puff6
Chalice colony|bell3 shelf6 pillar1
Geode cluster|split2 spire7
Rootbound cairn|stack5 roots8"""),
'coal-mine': ('fire', """
Abandoned drift|portal1 rails1
Broken winch|frame1 heap1
Lost ore tram|rails1 cart1 heap2
Black seam|split3 coal6
Pithead gallows|frame2 rails1
Slack mountain|heap3 coal7
Timber crib|crib1 heap1
Buried rails|rails2 coal8
Braced tunnel|portal2 props3
Collapse at the adit|portal1 log5
Coalwood skeletons|snag4 coal6
Charred coppice|stump3 bush4
Broken incline|rails3 props2
Ore loading dock|crib2 cart1
Derelict trestle|props5 rails1
Flooded pit|pool1 props3
Mine tailings|terrace4 coal12
Smothered hearth|chimney2 heap2
Anthracite fins|ridge6 coal5
Pit pond|pool1 cart1
Sootbriar|bush7 coal9
Twin wagons|cart2 rails1
Blackstone span|arch1 props3
Pit props stockpile|log7 crib1
Ruined hoist|frame3 log4 coal3"""),
'stone-circles': ('moor', """
Old council|circle9 pillar1
Willow ring|circle6 willow1
Runestone twins|pillar2 moss6
Cairn of the north|stack7 heather4
Heather court|heather9 stone3
Dwarf birch grove|birch5 moss5
Windbent willows|willow3 stone4
Lichen teeth|ridge5 moss9
Tumbled henge|circle5 slab5
Burial gate|arch1 heather6
Crows nest|stump1 bush5
Crown of stones|circle11 stack4
First dolmen|dolmen1 moss7
Three sisters|pillar3 heather5
Broken causeway|terrace4 birch2
Bearberry bank|bush6 slab3
Rime shrine|dolmen2 birch1
Frost heave|split3 moss6
Tall watch|pillar1 circle4
Windthrow hollow|log4 willow1
Cold spring|pool1 heather5
Lichen arch|arch2 moss8
Fallen giants|slab6 birch3
Crowberry verge|willow2 bush4
Moorland steps|stack3 heather7"""),
'snow': ('cold', """
Snowbound fir|fir1 bush5
Whitewood stand|fir5 ice3
Avalanche scar|log5 ice4
Red winterberries|berry6 stone4
Rime birches|birch4 bush3
Frost hollow|pool1 berry4
Pinecone field|cone7 fir2
Snowshoe thicket|bush8 log2
Pale sentinels|pillar2 fir2
Frozen rootball|stump1 log2 ice4
Powder drifts|wave5 bush4
Sheltered copse|fir3 berry4
Glittering escarpment|terrace5 fir1
White antlers|snag4 berry3
Snow bridge|arch1 fir2
Pine nursery|fir7 cone4
Buried dolmen|dolmen1 ice5
Winter nest|stump2 cone6
Frosted spruce ridge|ridge4 fir3
Snowbank willows|willow3 ice3
Hoary cairn|stack6 bush3
Snow squall|split3 log3
Evergreen circle|circle6 fir1
Scarlet hollow|birch2 berry6
Winter chasm|split4 ice7""")
}

STONE = [('split','cleft boulders'),('stack','balancing tor'),('ridge','stone fins'),
         ('terrace','stepped ledges'),('stone','erratic field'),('arch','stone arch')]
PREFIX = 'Bramble Windswept Ochre Glacial Reed Blighted Smoky Veined'.split()
WOOD=rgb('825033')
IRON=rgb('554c45')


class Landmark(Land):
    def __init__(self,name,pattern,biome,ground):
        super().__init__(name,pattern,biome)
        self.ground=ground
        self.cx,self.cz=self.w/2,self.h/2
        if ground=='coal-mine':
            self.rim=rgb('437278')
            self.mid,self.top,self.growth=map(rgb,['46434a','827972','82714b'])
        if ground=='snow':
            self.mid,self.growth=rgb('b1c6d6'),rgb('295452')
        if ground=='stone-circles':
            self.growth=rgb('848844')
        self.wood=shade(WOOD,.48 if biome=='fire' else .88)

    def branch(self,a,b,r,end,col,material='stone',n=8):
        # Local ring axes orthogonal to the line from a to b (x, z, height).
        x,z,y=a
        dx,dz,dy=(q-p for p,q in zip(a,b))
        d=hypot(dx,dz) or 1e-8
        length=hypot(d,dy)
        c,s=(dx/d,dz/d) if dx or dz else (1,0)
        prev=[]
        for t,rad in ((0,r),(.78,end*.78+r*.22),(1,end)):
            ring=[]
            for j in range(n):
                u=rad*cos(j*tau/n)
                v=rad*sin(j*tau/n)
                ring.append(self.add(x+t*dx-s*u-c*v*dy/length,z+t*dz+c*u-s*v*dy/length,
                                      y+t*dy+v*d/length,shade(col,.71+.36*t+.09*sin(j*4))))
            if prev:
                self.strip(prev,ring,material)
            prev=ring
        for j in range(2,n):
            self.faces[material].append((prev[0],prev[j],prev[j-1]))

    def turned(self,x,z,y,r,h,profile,col,mat='stone',n=17):
        prev=[]
        for a,b,l in profile:
            ring=[]
            for j in range(n):
                t=tau*j/n
                k=r*a*(1+.073*sin(5*t)+.041*sin(3*t))
                ring.append(self.add(x+cos(t)*k,z+sin(t)*k,y+h*(b+.024*sin(3*t)),shade(col,l)))
            if prev:
                self.strip(prev,ring,mat)
            prev=ring

    def scatter(self,count,rad=.87):
        for i in range(count):
            a=self.u(0,tau)
            d=self.u(.12,rad)
            yield self.cx*(1+cos(a)*d),self.cz*(1+sin(a)*d)

    def bed(self):
        # A scalloped skirt sinks beneath the map at the margin.
        prev=[]
        for radius,y,light in [(1.02,-.096,.52),(.93,.021,.78),(.74,.053,.88),(.42,.063,.95),(.001,.08,.91)]:
            cur=[]
            for j in range(41):
                a=tau*j/41
                r=radius*(.951+.057*sin(7*a)+.034*sin(13*a))
                cur.append(self.add(self.cx*(1+r*cos(a)),self.cz*(1+r*sin(a)),y+self.u(-.014,.014),
                                    shade(self.mid,light*self.u(.68,.95))))
            if prev:
                self.strip(prev,cur)
            prev=cur
        for x,z in self.scatter(54 if self.h==1 else 99,.97):
            r=self.u(.026,.139)
            self.solid(x,z,-.038,r*1.35,r,r*.94+.063,mix(self.dark,self.mid,self.u(.3,1)),self.u(0,tau),'chip')
        for x,z in self.scatter(26):
            if self.biome not in ('fire','cold','deep'):
                self.sedge(x,z,.035,self.u(.08,.27))
            else:
                self.solid(x,z,.03,.044,.036,self.u(.07,.18),self.top,style='shard')
    def plant(self,k,x,z,s):
        u=self.u
        frost=self.biome=='cold'
        leaf=rgb('9e5576') if k=='heather' else self.growth
        if k=='emberbush':
            leaf=rgb('b53d11')
        if k in ('moss','heather','bush','berry','emberbush'):
            for j in range(7):
                a=tau*j/7
                d=s*u(.09,.24)
                p,q=x+cos(a)*d,z+sin(a)*d
                h=s*u(.16,.42)
                self.branch((x,z,.02),(p,q,h),s*.022,.006,self.wood,n=5)
                self.solid(p,q,h*.44,.114*s,.109*s,h*.72,shade(leaf,u(.7,1.3)),a,'chip')
                if frost:
                    self.solid(p,q,h,.105*s,.1*s,.071*s,self.top,a,'chip')
                if k in ('berry','emberbush','heather'):
                    for v in range(3):
                        self.solid(p+.077*cos(v*2),q+.077*sin(v*2),h+.026,.036,.034,.054,
                                   rgb('ea4b33') if k!='heather' else rgb('e297cd'),n=5)
            return
        if k=='cone':
            for j in range(5):
                self.solid(x,z,.04+s*j*.077,.147*s,.147*s,.13*s,WOOD,j,'shard')
            return
        h=s*u(1.09,1.65)
        if k=='stump':
            h*=.39
        wood=rgb('bbb198') if k=='birch' else self.wood
        lean=s*u(-.21,.21)
        base=(x,z,.02)
        for i in range(7):
            a=i*tau/7
            self.branch((x,z,h*.23),(x+s*.32*cos(a),z+s*.32*sin(a),.04),s*.083,.016,wood,n=6)
        for i in range(4):
            t=(i+1)/4
            p=x+lean*t+.051*s*sin(5*t)
            q=z+.06*s*sin(t*8)
            tip=(p,q,t*h)
            self.branch(base,tip,s*(.13-i*.019),s*(.12-i*.023),wood)
            base=tip
            if k=='stump':
                continue
            if k=='fir':
                r=(.57-.32*t)*s
                for v in range(9):
                    a=v*tau/9+i*1.77
                    length=r*u(.84,1.21)
                    dx,dz=cos(a)*length,sin(a)*length
                    y=h*t+.04
                    rise=u(.23,.41)*s
                    self.branch((p,q,y+rise),(p+dx,q+dz,y),r*.41,.016,leaf,'leaves',5)
                    self.branch((p,q,y+rise+.057),(p+dx*.94,q+dz*.94,y+.048),r*.33,.018,self.top,'leaves',5)
                continue
            for j in range(3):
                a=t*7+tau*j/3
                r=s*u(.18,.4)
                elbow=(p+cos(a)*r,q+sin(a)*r,t*h+.16*s)
                end=(p+cos(a)*r*1.3,q+sin(a)*r*1.3,t*h+.46*s)
                self.branch(tip,elbow,.046*s,.028*s,wood,n=6)
                self.branch(elbow,end,.031*s,.006,wood,n=6)
                self.branch(elbow,(elbow[0]-.13,elbow[1]+.081,elbow[2]+s*.23),.019,.005,wood,n=5)
                if k=='snag':
                    continue
                a,b,c=end
                self.solid(a,b,c-s*.18,s*.209,s*.201,s*.3,leaf,style='chip')
                if frost:
                    self.solid(a,b,c+.034,s*.18,s*.171,s*.115,self.top,style='chip')
                if k=='willow':
                    for v in range(5):
                        self.branch((a,b,c),(a+.144*cos(v),b+.144*sin(v),c-u(.34,.75)*s),
                                    .064*s,.009,leaf,'leaves',5)

    def fungus(self,k,x,z,s):
        r=s*self.u(.28,.435)
        h=s*self.u(.6,1.29)
        if k=='puff':
            h*=.44
        if k=='shelf':
            h=self.u(.34,1.13)
            r*=.7
        else:
            self.turned(x,z,.02,r,h,[(.59,0,.41),(.31,.28,.7),(.193,.83,1),(.36,1,1.1)],rgb('b9aba4'))
        color=rgb({'cap':'ac536e','bell':'38adc3','puff':'e39953','shelf':'db8250'}[k])
        peak={'cap':.64,'bell':1.68,'puff':1.16,'shelf':.29}[k]
        self.turned(x,z,h,r,r,[(.03,-.08,.7),(.87,-.17,.92),(1,0,1.22),
                    (.83,peak*.49,1),(.43,peak*.94,.8),(.002,peak,1.18)],color,n=23)
        for i in range(11):
            a=tau*i/11
            self.solid(x+r*.86*cos(a),z+r*.86*sin(a),h+r*peak*.26,.024,.021,.042,rgb('f6e5ad'),n=5)

    def mine(self,k,count):
        cx,cz=self.cx,self.cz
        timber=self.wood
        def beam(x,z,h,a,b,c,r=.065,col=timber):
            self.branch((cx+x,cz+z,h),(cx+a,cz+b,c),r,r,col,n=6)
        if k=='rails':
            for x in (-.29,.29):
                beam(x,-.95,.139,x,.95,.139+(.52 if count==3 else 0),.052,IRON)
            for i in range(9):
                z=-.87+.21*i
                if count==2 and i%3==0:
                    continue
                h=.088+(.26*(1+z) if count==3 else 0)
                beam(-.471,z,h,.471,z,h,.069)
        elif k=='cart':
            for i in range(count):
                z=(i-(count-1)*.5)*.88
                for j in range(4):
                    self.solid(cx,cz+z,.284+.107*j,.324+j*.03,.3+j*.024,.106,WOOD,style='block')
                for side in (-1,1):
                    for step in (-1,1):
                        b=z+.242*step
                        beam(.263*side,b,.246,.352*side,b,.246,.153,IRON)
                        beam(.243*side,z+.219*step,.297,.423*side,z+.321*step,.725,.033,IRON)
                for j in range(16):
                    self.solid(cx+self.u(-.24,.24),cz+z+self.u(-.22,.22),.651,.136,.11,self.u(.12,.29),self.dark)
        elif k=='crib':
            for i in range(8):
                r=.64-.017*i
                for s in (-1,1):
                    if i%2:
                        beam(s*r,-r-.1,.13+i*.096,s*r,r+.1,.13+i*.096)
                    else:
                        beam(-r-.1,s*r,.13+i*.096,r+.1,s*r,.13+i*.096)
            self.solid(cx,cz,.04,.68,.68,1.19,self.dark,n=13)
        elif k=='frame':
            h=1.98 if count!=3 else 1.16
            for s in (-1,1):
                for v in (-1,1):
                    beam(.66*s,.59*v,.02,.37*s,.25*v,h,.097)
                    beam(.62*s,.56*v,.14,-.38*s,.258*v,h-.28,.052)
                beam(-.56,.31*s,h,.56,.31*s,h,.079)
            beam(-.51,0,h,.51,0,h,.143,IRON)
            for j in range(12):
                a,b=tau*j/12,tau*(j+1)/12
                beam(.44,.413*cos(a),h+.413*sin(a),.44,.413*cos(b),h+.413*sin(b),.042,IRON)
                beam(.44,0,h,.44,.416*cos(a),h+.416*sin(a),.02,IRON)
        else:
            for i in range(count):
                z=-.51+i*.94/max(1,count-1)
                h=1.18-i*.094
                for s in (-1,1):
                    beam(.55*s,z,.018,.49*s,z,h,.091)
                    beam(.49*s,z,h-.44,.17*s,z,h,.056)
                beam(-.74,z,h,.74,z,h,.12)
            if k=='portal':
                self.solid(cx,cz-.66,.02,.548,.175,1.129,rgb('100f14'),style='block')
                for s in (-1,1):
                    self.solid(cx+.786*s,cz-.476,-.07,.426,.498,1.53,self.mid)
                self.solid(cx,cz-.486,1.176,1.04,.46,.54,self.mid)
    def compose(self,token):
        k=token.rstrip('0123456789')
        count=int(token[len(k):])
        cx,cz=self.cx,self.cz
        u=self.u
        gold=rgb('e5bc45')
        if k in ('pebble','boulder','scree','twins'):
            for j in range({'pebble':9,'boulder':1,'scree':14,'twins':2}[k]):
                x,z=next(self.scatter(1,.68))
                r=u(.124,.197)
                if k=='twins':
                    x,z,r=.5+j,.5,.456
                if k=='boulder':
                    x,z,r=.5,.5,.473
                self.solid(x,z,.012,r,r*.86,r*(1 if k=='pebble' else u(1.33,2.1)),
                           mix(self.mid,self.top,u(.04,.44)),j,'shard' if k=='scree' else 'rock',12)
            return
        if k in ('portal','frame','rails','props','cart','crib'):
            self.mine(k,count)
            return
        if k=='pool':
            self.turned(cx,cz,.067,.78,.22,[(1,0,.52),(.93,.73,1),(.72,.89,.98),(.64,.42,.66)],self.mid)
            self.turned(cx,cz,.153,.54,.016,[(1,0,.96),(.005,.2,.62)],self.rim,'water')
            return
        for i in range(count):
            angle=tau*i/count
            f=(i+.5)/count
            spread=.58 if count>2 else .42
            x=cx*(1+cos(angle)*spread) if count>1 else cx
            z=cz*(1+sin(angle)*spread) if count>1 else cz
            s=u(.73,1.08)*(1.12 if count<3 else .79)
            col=mix(self.mid,self.top,u(.04,.39))
            if k in ('birch','willow','snag','stump','fir','berry','bush','moss','heather','emberbush','cone'):
                self.plant(k,x,z,s)
            elif k in ('bell','cap','puff','shelf'):
                if k=='shelf':
                    x,z=cx+.29*cos(angle),cz+.29*sin(angle)
                self.fungus(k,x,z,s)
            elif k in ('arch','dolmen'):
                z=cz+(i-(count-1)*.5)*.8
                for d in (-1,1):
                    for j in range(4):
                        self.solid(cx+d*.624,z,.245*j-.03,.338,.37,.352,col,n=10)
                if k=='dolmen':
                    self.solid(cx,z,1,.985,.544,.36,self.top,n=11)
                else:
                    for j in range(9):
                        a=pi*(j+.5)/9
                        self.solid(cx+.61*cos(a),z,.891+.462*sin(a),.265,.323,.431,col)
            elif k in ('vent','chimney'):
                height=s*(1.68 if k=='chimney' else .58)
                r=.33*s if count>1 else .672
                self.turned(x,z,.021,r,height,[(1,0,.5),(.74,.32,.71),(.569,.94,.97),
                            (.441,1,1.3),(.313,.927,.77),(.218,.48,.28)],col)
                self.turned(x,z,height*.66,r*.34,.02,[(1,0,1),(.001,1,1)],self.dark,
                            'magma' if self.ground=='lava' else 'stone')
            elif k=='wave':
                prev=[]
                for j in range(19):
                    t=j/18
                    a=.16+t*(self.w-.32)
                    b=.224+f*(self.h-.461)+.163*sin(t*7+f)
                    high=.113+(.82+.26*cos(f*7))*(1-t)**2+.083*sin(t*12+f*7)
                    cur=[]
                    for v in range(11):
                        ang=v*pi/10
                        cur.append(self.add(a,b+.251*cos(ang),-.014+high*sin(ang)**.73,shade(col,.58+.49*sin(ang))))
                    if prev:
                        self.strip(prev,cur,loop=False)
                    else:
                        for v in range(2,len(cur)):
                            self.faces['stone'].append((cur[0],cur[v],cur[v-1]))
                    prev=cur
            elif k=='log':
                a=u(-.65,.65)
                z=.26+f*(self.h-.52)
                self.branch((u(.12,.49),z,.14), (self.w-u(.15,.55),z+a,.217+.051*i),.112,.065,self.wood)
                self.branch((cx,z+a*.5,.167+.025*i),(cx+.29,z+a*.5+.32,.53+.059*i),.061,.016,self.wood)
            elif k=='roots':
                self.branch((cx+.28*cos(angle),cz+.25*sin(angle),1.22),(x,z,.035),.083,.022,self.wood)
            elif k=='stack':
                for j in range(3):
                    a=tau*j/3
                    self.solid(cx+.28*cos(a),cz+.24*sin(a),i*.239,.46-i*.023,.36,.33,col,a+i,'chip',10)
            elif k=='terrace':
                for j in range(3):
                    self.solid(cx*(.38+.61*j)+u(-.13,.13),cz+.56-f*1.07+u(-.097,.097),-.046,
                               cx*u(.31,.52),u(.32,.54),.18+f*u(.82,1.32),col,u(-.31,.31),'chip',9)
            elif k=='split':
                side=1 if i%2 else -1
                self.solid(cx+side*.441,cz+(i//2)*.416-.231,-.053,.416,.546,s*1.57,col,style='shard',n=11)
            elif k=='heap':
                self.solid(x,z,-.052,.81,.76,s*1.26,self.dark,n=15)
                for j in range(43):
                    a=j*2.4
                    r=u(.04,.724)
                    self.solid(x+r*cos(a),z+r*sin(a),s*(1-r)*1.063,.16,.153,.225,col,a,'chip')
            elif k in ('pipes','circle','pillar'):
                if k=='pipes':
                    x=cx+.202*i**.5*cos(i*2.4)
                    z=cz+.202*i**.5*sin(i*2.4)
                r={'pipes':.191,'circle':.174,'pillar':.348}[k]
                h={'pipes':.422+1.23*(1-f),'circle':.93,'pillar':1.724}[k]*s
                self.turned(x,z,-.029,r,h,[(1.19,0,.47),(1,.124,.74),(.89,.921,1),
                            (.71,1,1.18),(.001,1,1.03)],col,n=6 if k=='pipes' else 10)
            elif k=='fan':
                self.branch((cx,cz,.064),(x,z,s*(.92+.84*sin(f*pi))),.164,.007,self.growth,n=7)
            elif k=='ridge':
                self.solid(.236+f*(self.w-.472),cz+.19*sin(f*6),-.062,.254,.529,
                           s*(.79+.992*sin(f*pi)),col,.294,'shard',9)
            else:
                x,z=next(self.scatter(1,.75))
                r,h,style={
                    'slab':(.562,.354,'block'),'clinker':(.339,.49,'rock'),'coal':(.271,.38,'chip'),
                    'ice':(.32,.68,'shard'),'stone':(.48,.75,'rock'),'needle':(.214,1.91,'needle'),
                    'sulfur':(.237,.36,'chip'),'embers':(.226,.23,'chip'),'spire':(.351,2.16,'needle')
                }[k]
                tint={'sulfur':gold,'embers':rgb('dc5524'),'coal':self.dark,'ice':rgb('90cfec')}.get(k,col)
                self.solid(x,z,-.038,r*s,r*.83,s*h,tint,angle,style,10)


def entries():
    for ground,(family,forms) in SETS.items():
        lines=forms.strip().splitlines()
        assert len(lines)==25
        for line in lines:
            label,recipe=line.split('|')
            primary=recipe.split()[0].rstrip('0123456789')
            if primary in ('frame','portal','cart','props','rails','log','arch','wave','terrace','ridge'):
                row='ruins.medium'
            elif primary in ('circle','fir','birch','snag','willow','pool','dolmen','heap','cap','bell','pipes'):
                row='ruins.large'
            elif primary in ('bush','heather','stump','cone','berry','puff','emberbush','crib','vent'):
                row='mound.large'
            else:
                row='rock.large'
            yield family,ground,label,recipe,row
    for (family,(grounds,_)),prefix in zip(BIOMES.items(),PREFIX):
        for kind,label in STONE:
            amount={'split':2,'stack':5,'ridge':5,'terrace':5,'stone':8,'arch':1}[kind]
            yield family,grounds,prefix+' '+label,kind+str(amount),'rock.large'
        for shape,label in [('pebble','river stones'),('boulder','lone boulder'),('scree','scree bank'),('twins','paired stones')]:
            row='rock.small' if shape in ('pebble','boulder') else 'rock.medium'
            yield family,grounds,prefix+' '+label,shape+'1',row


def build(job):
    folder,model,pattern,family,grounds,recipe=job
    scene=Landmark(model,pattern,family,grounds)
    scene.bed()
    for element in recipe.split():
        scene.compose(element)
    # Split sharp lithic facets while retaining the existing material and vertex paint.
    sharp=[]
    for face in scene.faces['stone']:
        ring=[]
        for vertex in face:
            ring.append(len(scene.pts))
            scene.pts.append(scene.pts[vertex])
        sharp.append(tuple(ring))
    scene.faces['stone']=sharp
    return export(folder/(model+'.glb'),scene.pts,scene.faces)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out',type=Path)
    folder=parser.parse_args().out
    folder.mkdir(exist_ok=True,parents=True)
    textures(folder/'textures')
    data=ROOT/'src/Core/data'
    with (data/'scenery.csv').open(encoding='utf-8-sig') as source:
        shapes={r['id']:r['footprint'] for r in csv.DictReader(source)}
    jobs=[]
    with (folder/'landmarks.csv').open('w',encoding='utf-8',newline='') as target:
        writer=csv.writer(target,lineterminator='\n')
        # Retain the original rock shapes in the variation pool for these footprints.
        for path in sorted((ROOT/'src/Godot/EternalWars.Godot.Assets/models/scenery').glob('scenery_rock_*.glb')):
            _,_,size,family=path.stem.split('_')
            if size=='huge':
                continue
            row='scenery.rock.'+size
            grounds=BIOMES[family][0] if family in BIOMES else 'rocky-ground highlands rough'
            writer.writerow([path.stem,row,'; '.join(grounds.split()),shapes[row],f'{family.title()} rock ({size})'])
        for family,grounds,label,recipe,row in entries():
            model='scenery_landmark_'+label.lower().replace(' ','_').replace('-','_')
            row='scenery.'+row
            pattern=shapes[row]
            label=label.replace('scree bank','talus').replace('Bearberry bank','Bearberry slope').replace('Snowbank','Snowdrift')
            writer.writerow([model,row,'; '.join(grounds.split()),pattern,label])
            jobs.append((folder,model,pattern,family,grounds,recipe))
    assert len(set(j[1] for j in jobs))==len(jobs)
    with ProcessPoolExecutor(max_workers=5) as pool:
        counts=list(pool.map(build,jobs))
    print(len(jobs),'models, triangle counts before degenerate removal:',min(counts),max(counts))


if __name__=='__main__':
    main()
