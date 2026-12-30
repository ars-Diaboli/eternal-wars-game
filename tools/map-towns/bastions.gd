extends RefCounted

# Per corner and gate module. Radius includes all feet, supports, finials and roof overhangs.
# The 45-cell town projects to ~400 px at 1440p. Reserve at most 340 extra
# triangles per crown for seams, dormers and lamps within bake.gd's tier limits.
const WALL = ["bfb59f","654329","d7d4cb","4d4d60","462a29","322946","72472e","748361"]
const FOOT = ["847965","48311e","90959b","323140","271f26","211e37","4c2b1d","425949"]
const TRIM = ["decfae","c7985d","d7ad60","777887","a55337","796095","b18350","cbb078"]
const ROOF = ["586276","497764","34716d","262534","391e25","483564","b78954","c69b58"]
const LIGHT = ["+ffbe62","+ffe5a0","+94dcff","+62e6ff","+ff5221","+d398ff","+ffaf51","+56ecdc"]

func tower(b, i:int, t:int, gate:bool, h:float):
    var r:float = ([.174,.235,.284,.325] if gate else [.18,.27,.354,.428])[t]
    var n:int = [10,7,10,4,8,6,6,8][i]
    var foot:String = FOOT[i]
    var wall:String = WALL[i]
    var trim:String = TRIM[i]
    var light:String = LIGHT[i]
    var roof:String = ROOF[i]
    if t == 0:
        # Fence posts carry just the seed of the later crown.
        b.column(0,.35*h,0,r*.52,r*.41,h*.70,wall,6)
        b.column(0,.105*h,0,r*.63,r*.56,h*.21,foot,6)
        b.column(0,.603*h,0,r*.52,r*.52,h*.08,foot,6)
        b.column(0,.69*h,0,r*.59,r*.59,h*.1,trim,6)
        if gate:
            b.column(0,.795*h,0,r*.37,r*.38,h*.14,light,6)
            for k in 4:
                var a = TAU*k/4.
                b.box(.39*r*sin(a),.8*h,.39*r*cos(a),.11*r,.18*h,.11*r,foot)
        b.column(0,(.925 if gate else .87)*h,0,r*.64,.003,(.15 if gate else .26)*h,roof,6)
        return
    var e:float = [.73,.72,.76,.87,.74,.62,.72,.69][i]
    if t == 1: e += .04
    var wood:bool = i in [1,6]
    var square:bool = i==3
    var core:float = [.0,.60,.69,.74][t]
    if wood: core -= .18
    var neck = h*(e-.21)
    # Splayed foundation, shaft and corbelled lookout.
    if square:
        b.box(0,neck*.5,0,1.10*r,neck,1.10*r,wall)
        b.box(0,.065*h,0,1.31*r,.13*h,1.31*r,foot)
        b.box(0,neck+.025*h,0,1.28*r,.05*h,1.28*r,trim)
        b.box(0,neck+.122*h,0,1.22*r,.15*h,1.22*r,foot)
    else:
        b.column(0,neck*.5,0,r*(core+.1),core*r,neck,wall,n)
        b.column(0,.065*h,0,r*(core+.20),r*(core+.11),.13*h,foot,n)
        b.column(0,neck+.032*h,0,r*core,.88*r,.064*h,trim,n)
        b.column(0,neck+.123*h,0,.84*r,.83*r,.12*h,foot,n)
    # Each lantern gallery is a deep, shaded strip between structural piers.
    var count = 4 if square else (6 if i!=6 else 5)
    for k in count:
        var a = TAU*k/count
        var span = (.62 if square else .794)*r
        var face = Vector3(sin(a),0,cos(a))
        var p = face*span
        var tint = light if (gate or k%2==0) and (i!=6 or gate) else wall
        b.box(p.x,(e-.089)*h,p.z,.17*r,.078*h,.068*r,tint,rad_to_deg(a))
        if t>=2 or wood:
            var u = a + PI/count
            var end = Vector3(sin(u),0,cos(u))
            var x = end*((.70 if square else core-.02)*r)
            var v = end*((.79 if square else .82)*r)
            b.beam(Vector3(x.x,.12*h,x.z),Vector3(v.x,(e-.15)*h,v.z),.14*r,foot if wood else wall)
            b.beam(Vector3(v.x,(e-.15)*h,v.z),Vector3(v.x,e*h,v.z),.13*r,trim if wood else wall)
    if gate:
        # A coloured arras on each jamb. The road stays open even above the rider.
        var out = r*(.57 if square else core+.06)
        b.box(0,.30*h,out,.50*r,.31*h,.04*r,["8b3424","d0d8ac","304680","686574","952d17","604174","9e3b24","325952"][i])
        b.box(0,.34*h,out+.037*r,.23*r,.23*r,.043*r,trim,0,45)
    if t>=2 and not wood:
        for s in [-1,1]:
            var a=.64*s
            var u=r*.75*sin(a)
            var v=r*.75*cos(a)
            b.box(u,.455*h,v,.097*r,.102*h,.04,foot,rad_to_deg(a))
            b.box(u,.41*h,v,.223*r,.024,.069,trim,rad_to_deg(a))
    if t==1 and not square:
        b.column(0,(e+.011)*h,0,.92*r,.90*r,.054*h,trim,n)
        b.column(0,(e+.049)*h,0,.76*r,.72*r,.037*h,foot,n)
        # A timber watch platform inside the crenels. Give the open fort a
        # visible floor and a hatch to distinguish it from the roofs above.
        for k in range(-2,3):
            var depth = [1.32,1.22,.84][absi(k)]
            b.box(k*.23*r,(e+.068)*h,0,.214*r,.022*h,depth*r,wall if k%2 else trim)
        b.box(0,(e+.079)*h,.11*r,.46*r,.013*h,.56*r,foot)
        for k in 5:
            var a=TAU*k/5.
            var spike = i in [1,4,5,6,7]
            var x = sin(a)*.69*r
            var z = cos(a)*.69*r
            b.column(x,(e+.112)*h,z,.23*r,.07*r if spike else .23*r,.16*h,wall,5)
            b.column(x,(e+.17)*h,z,(.13 if spike else .23)*r,(.071 if spike else .23)*r,.044*h,trim,5)
        return
    if square:
        b.box(0,.86*h,0,1.34*r,.056*h,1.34*r,trim)
        b.box(0,.892*h,0,1.18*r,.025*h,1.18*r,foot)
        for side in [-1,1]:
            for z in [-1,1]:
                b.box(side*.51*r,.943*h,z*.51*r,.32*r,.114*h,.32*r,wall)
                b.box(side*.50*r,.985*h,z*.50*r,.33*r,.027*h,.33*r,trim)
                if t>=2:
                    # Deep corbels below each corner merlon and a diagonal
                    # slate brace on the crown pointing into the lantern.
                    b.box(side*.512*r,.811*h,z*.512*r,.295*r,.084*h,.295*r,wall)
                    b.beam(Vector3(side*.39*r,.92*h,z*.39*r),Vector3(side*.105*r,.906*h,z*.105*r),.117*r,trim)
        if t==3:
            for k in 4:
                var a = TAU*k/4.
                b.box(sin(a)*.573*r,.929*h,cos(a)*.573*r,.23*r,.076*h,.19*r,wall,rad_to_deg(a))
                b.box(sin(a)*.56*r,.969*h,cos(a)*.56*r,.246*r,.021*h,.21*r,trim,rad_to_deg(a))
            b.column(0,.92*h,0,.32*r,.24*r,.043*h,foot,8)
        if gate or t==3:
            b.column(0,.95*h,0,.22*r,.02*r,.096*h,light,4)
        return
    b.column(0,(e-.014)*h,0,.91*r,.92*r,.032*h,trim,n)
    var rise:float = (1.-e)*h
    var y:float = e*h
    match i:
        0: # Flared slate eaves with a gilt finial
            b.column(0,y+.105*rise,0,r,.68*r,.21*rise,roof,n)
            # Overlapping courses expose a narrow shadow under each lip.
            for j in 4:
                var rb=.714-.163*j
                b.column(0,y+(.289+.162*j)*rise,0,r*rb,r*(rb-.186),rise*.169,["505969","626a79","576071","5c6879"][j],n)
            b.column(0,y+.925*rise,0,.098*r,.003,.15*rise,"dbb364",6)
            for k in (3 if t==2 else 4):
                var a=TAU*k/(3. if t==2 else 4.)
                var x=.646*r*sin(a)
                var z=.646*r*cos(a)
                b.box(x,y+.235*rise,z,.28*r,.234*rise,.27*r,trim,rad_to_deg(a))
                b.box(x*1.22,y+.245*rise,z*1.22,.127*r,.146*rise,.038*r,foot,rad_to_deg(a))
                b.column(x,y+.425*rise,z,.237*r,.005,.187*rise,"39475a",5)
        1: # Nested leaf canopies
            b.column(0,y+.18*rise,0,r,.39*r,.36*rise,roof,n)
            b.column(0,y+.49*rise,0,.73*r,.23*r,.39*rise,"507e64",n)
            b.column(0,y+.79*rise,0,.39*r,.006,.42*rise,roof,n)
            # Scalloped ribs on the two skirts. The upper ribs are shorter.
            ribs(b,7,r,y,rise,Vector2(.936,.033),Vector2(.495,.313),.061,"8e9b64")
            ribs(b,7,r,y,rise,Vector2(.70,.337),Vector2(.31,.648),.051,"acc18a")
            if t==3:
                b.column(0,y+.76*rise,0,.32*r,.265*r,.067*rise,trim,7)
                b.column(0,y+.932*rise,0,.116*r,.009,.136*rise,"e6ce81",6)
        2: # Patinated copper dome
            b.column(0,y+.185*rise,0,.90*r,.816*r,.37*rise,roof,n)
            b.column(0,y+.479*rise,0,.816*r,.637*r,.218*rise,"44857b",n)
            b.column(0,y+.698*rise,0,.637*r,.16*r,.22*rise,"528f84",n)
            b.column(0,y+.9*rise,0,.13*r,.006,.20*rise,trim,6)
            var count_ribs=5 if t==2 else 10
            ribs(b,count_ribs,r,y,rise,Vector2(.905,.018),Vector2(.82,.378),.053,trim)
            ribs(b,count_ribs,r,y,rise,Vector2(.82,.378),Vector2(.64,.595),.053,trim)
            ribs(b,5,r,y,rise,Vector2(.64,.595),Vector2(.156,.816),.053,trim)
        4: # Braziers between raised horns
            b.column(0,y+.04*rise,0,.79*r,.71*r,.08*rise,foot,n)
            b.column(0,y+.086*rise,0,.621*r,.555*r,.076*rise,"+c53213",n)
            b.column(0,y+.215*rise,0,.42*r,.05*r,.31*rise,light,7)
            for k in 6:
                var a=TAU*k/6.
                var x=sin(a)*.37*r
                var z=cos(a)*.37*r
                b.column(x,y+.21*rise,z,.135*r,.006,rise*(.21+.085*(k%3)),"+fb611b",5)
                b.beam(Vector3(1.9*x,y,1.9*z),Vector3(1.39*x,y+.23*rise,1.39*z),.036,foot)
            for s in [-1,1]:
                b.beam(Vector3(.56*s*r,y,0),Vector3(.80*s*r,y+.55*rise,0),r*.23,trim)
                b.beam(Vector3(.80*s*r,y+.55*rise,0),Vector3(.49*s*r,y+.95*rise,0),r*.145,"c47348")
                b.box(.70*s*r,y+.30*rise,0,.30*r,.076*rise,.30*r,foot)
                b.box(.79*s*r,y+.53*rise,0,.28*r,.082*rise,.26*r,foot)
                if t==3:
                    # A second pair of scythes encloses the flame.
                    b.beam(Vector3(0,y,s*.49*r),Vector3(0,y+.3*rise,s*.76*r),.227*r,foot)
                    b.beam(Vector3(0,y+.3*rise,s*.76*r),Vector3(0,y+.61*rise,s*.60*r),.143*r,trim)
                    b.column(0,y+.652*rise,s*.60*r,.112*r,.003,.17*rise,"d47436",5)
            for k in 4:
                var a=TAU*(k+.5)/4.
                b.column(sin(a)*r*.205,y+.32*rise,cos(a)*r*.205,.148*r,.004,.46*rise,"+ffaf34",5)
        5: # Faceted needle with smaller side spires
            b.column(0,y+.39*rise,0,.75*r,.05*r,.78*rise,roof,n)
            b.column(0,y+.89*rise,0,.125*r,.003,.22*rise,light,5)
            ribs(b,n,r,y,rise,Vector2(.76,.01),Vector2(.07,.782),.051,"9579ba")
            for k in 4:
                var a = TAU*k/4.
                var x = sin(a)*.67*r
                var z = cos(a)*.67*r
                var tip = .446 if t==2 else .50+.114*(k%2)
                b.column(x,y+.5*tip*rise,z,.257*r,.002,tip*rise,"55426e",5)
                b.column(x,y+.086*rise,z,.227*r,.20*r,.054*rise,trim,5)
                if t==3:
                    b.column(x,y+tip*rise,z,.066*r,.003,.113*rise,light,4)
            b.column(0,y+.72*rise,0,.203*r,.136*r,.09*rise,trim,6)
        6: # Hide roof, bone ridge poles
            b.column(0,y+.36*rise,0,r,.23*r,.72*rise,roof,n)
            ribs(b,n,r,y,rise,Vector2(.953,.045),Vector2(.239,.724),.074,"694029")
            b.column(0,y+.18*rise,0,.885*r,.789*r,.105*rise,"8c4426",n)
            b.column(0,y+.66*rise,0,.356*r,.267*r,.097*rise,foot,n)
            # Lashed shields hang below alternating eaves.
            for k in (3 if t==2 else 6):
                var a=TAU*k/(3. if t==2 else 6.)+PI/6.
                var x=sin(a)*.82*r
                var z=cos(a)*.82*r
                b.box(x,y-.07*h,z,.273*r,.27*r,.087*r,"9e4229",rad_to_deg(a),45.)
                b.box(x*1.073,y-.07*h,z*1.073,.143*r,.142*r,.04*r,"ecd5a0",rad_to_deg(a),45.)
            for s in [-1,1]:
                b.beam(Vector3(s*.61*r,y+.27*rise,0),Vector3(-s*.2*r,y+.94*rise,0),r*.085,"dcc49d")
        7: # Bell-shaped reed roofs on carved stone
            b.column(0,y+.10*rise,0,r,.67*r,.2*rise,"a88144",n)
            b.column(0,y+.45*rise,0,.69*r,.38*r,.50*rise,roof,n)
            b.column(0,y+.84*rise,0,.42*r,.009,.32*rise,roof,n)
            b.column(0,y+.33*rise,0,.654*r,.585*r,.082*rise,"836032",n)
            b.column(0,y+.672*rise,0,.493*r,.407*r,.115*rise,"917242",n)
            ribs(b,n,r,y,rise,Vector2(.68,.236),Vector2(.464,.656),.065,"ecd189")
            if t==3:
                for s in [-1,1]:
                    b.beam(Vector3(.63*s*r,y+.04*rise,0),Vector3(s*.87*r,y+.37*rise,0),.151*r,"dec799")
                    b.beam(Vector3(.87*s*r,y+.37*rise,0),Vector3(s*.79*r,y+.61*rise,0),.107*r,"fff0be")
                b.column(0,y+.837*rise,0,.266*r,.176*r,.072*rise,foot,n)

# Endpoints are fractions of radius and roof rise. Follow the ridges of the
# polygon rather than cutting across the roof's shaded faces.
func ribs(b, n:int, r:float, y:float, rise:float, start:Vector2, finish:Vector2, size:float, tint:String):
    for k in n:
        var a=TAU*k/n
        var dir=Vector3(sin(a)*r,0,cos(a)*r)
        b.beam(dir*start.x+Vector3.UP*(y+start.y*rise),dir*finish.x+Vector3.UP*(y+finish.y*rise),r*size,tint)
