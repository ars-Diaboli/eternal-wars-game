extends RefCounted

# Per corner and gate module. Radius includes all feet, supports, finials and roof overhangs.
# Fit inside the map model's 45 occupied cells, ~400 px at 1440p. Target 300–520
# triangles per large tower within 20k full / 10k travel for the complete map model.
const WALL = ["bfb59f","654329","d7d4cb","4d4d60","462a29","322946","72472e","748361"]
const FOOT = ["847965","48311e","90959b","323140","271f26","211e37","4c2b1d","425949"]
const TRIM = ["decfae","c7985d","d7ad60","777887","a55337","796095","b18350","cbb078"]
const ROOF = ["414c66","3f6956","387975","262534","391e25","3a2c57","b78954","c69b58"]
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
        b.column(0,.69*h,0,r*.59,r*.59,h*.1,trim,6)
        if gate:
            b.column(0,.795*h,0,r*.37,r*.38,h*.14,light,6)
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
        for k in 5:
            var a=TAU*k/5.
            b.column(sin(a)*.69*r,(e+.112)*h,cos(a)*.69*r,.23*r,.07*r if i in [1,4,5,6,7] else .23*r,.16*h,wall,5)
        return
    if square:
        b.box(0,.86*h,0,1.34*r,.056*h,1.34*r,trim)
        b.box(0,.892*h,0,1.18*r,.025*h,1.18*r,foot)
        for side in [-1,1]:
            for z in [-1,1]:
                b.box(side*.51*r,.943*h,z*.51*r,.32*r,.114*h,.32*r,wall)
        if gate or t==3:
            b.column(0,.95*h,0,.22*r,.02*r,.096*h,light,4)
        return
    b.column(0,(e-.014)*h,0,.91*r,.92*r,.032*h,trim,n)
    var rise:float = (1.-e)*h
    var y:float = e*h
    match i:
        0: # Flared slate eaves with a gilt finial
            b.column(0,y+.105*rise,0,r,.68*r,.21*rise,roof,n)
            b.column(0,y+.532*rise,0,.69*r,.047*r,.65*rise,roof,n)
            b.column(0,y+.925*rise,0,.098*r,.003,.15*rise,"dbb364",6)
        1: # Nested leaf canopies
            b.column(0,y+.18*rise,0,r,.39*r,.36*rise,roof,n)
            b.column(0,y+.49*rise,0,.73*r,.23*r,.39*rise,"507e64",n)
            b.column(0,y+.79*rise,0,.39*r,.006,.42*rise,roof,n)
        2: # Patinated copper dome
            b.column(0,y+.185*rise,0,.90*r,.80*r,.37*rise,roof,n)
            b.column(0,y+.588*rise,0,.80*r,.16*r,.44*rise,"438d84",n)
            b.column(0,y+.9*rise,0,.13*r,.006,.20*rise,trim,6)
        4: # Braziers between raised horns
            b.column(0,y+.04*rise,0,.79*r,.71*r,.08*rise,foot,n)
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
        5: # Faceted needle with smaller side spires
            b.column(0,y+.39*rise,0,.75*r,.05*r,.78*rise,roof,n)
            b.column(0,y+.89*rise,0,.125*r,.003,.22*rise,light,5)
            if t>=2:
                for k in 4:
                    var a = TAU*k/4.
                    b.column(sin(a)*.67*r,y+.223*rise,cos(a)*.67*r,.257*r,.002,.446*rise,"55426e",5)
        6: # Hide roof, bone ridge poles
            b.column(0,y+.36*rise,0,r,.23*r,.72*rise,roof,n)
            for s in [-1,1]:
                b.beam(Vector3(s*.61*r,y+.27*rise,0),Vector3(-s*.2*r,y+.94*rise,0),r*.085,"dcc49d")
        7: # Bell-shaped reed roofs on carved stone
            b.column(0,y+.10*rise,0,r,.67*r,.2*rise,"a88144",n)
            b.column(0,y+.45*rise,0,.69*r,.38*r,.50*rise,roof,n)
            b.column(0,y+.84*rise,0,.42*r,.009,.32*rise,roof,n)
