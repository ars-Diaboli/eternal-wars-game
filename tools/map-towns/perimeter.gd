extends RefCounted
# Map unit 1 m. All geometry must stay outside the riding lane and the four unset corner cells.
var pivot=Transform3D.IDENTITY
var vertices=PackedVector3Array()
var normals=PackedVector3Array()
var colors=PackedColorArray()
var indices=PackedInt32Array()
var shapes={}
var clearance=9.0
var issues=[]
var corners=[-1,1]
func check(bb:AABB,label,max_diagonal=100.):
    var end=bb.end
    if end.z>2.42:
        var room=maxf(bb.position.x,-end.x)
        clearance=minf(clearance,room)
        if room<.51:
            issues.append([label,bb])
    if max_diagonal>4.999 and maxf(absf(end.z),absf(bb.position.z))>2.5 and maxf(absf(end.x),absf(bb.position.x))>2.5:
        issues.append([label,bb])
func add(shape,tx,c):
    var a=shapes[shape]
    var basis=tx.basis.inverse().transposed()
    var start=vertices.size()
    var glow=c.begins_with("+")
    var tint=Color(c.trim_prefix("+")).srgb_to_linear()
    tint.a=.25 if glow else 1.
    var diag=0.
    var bb=AABB(tx*a[0][0],Vector3.ZERO)
    for k in a[0].size():
        var pt=tx*a[0][k]
        if painting and pt.y>.01:
            pt.y+=ledge(pt.z)
        diag=maxf(diag,absf(pt.x)+absf(pt.z))
        bb=bb.expand(pt)
        vertices.append(pt)
        normals.append((basis*a[1][k]).normalized())
        colors.append(tint)
    for index in a[Mesh.ARRAY_INDEX]:
        indices.append(start+index)
    check(bb,"wall",diag)
func box(x,y,z,w,h,d,c,ry=0.,rz=0.):
    if not shapes.has("box"):
        shapes["box"]=BoxMesh.new().get_mesh_arrays()
    var rot=Basis(Vector3.UP,deg_to_rad(ry))*Basis(Vector3.BACK,deg_to_rad(rz))
    add("box",pivot*Transform3D(rot*Basis.from_scale(Vector3(w,h,d)),Vector3(x,y,z)),c)
func beam(a:Vector3,b:Vector3,w,c):
    if not shapes.has("box"):
        shapes["box"]=BoxMesh.new().get_mesh_arrays()
    var dir=(b-a).normalized()
    var up=Vector3.RIGHT if absf(dir.y)>.93 else Vector3.UP
    var rot=Basis.looking_at(dir,up)
    add("box",pivot*Transform3D(rot*Basis.from_scale(Vector3(w,w,a.distance_to(b))),(a+b)*.5),c)
func column(x,y,z,rb,rt,h,c,sides=8):
    var key=Vector3(rb,rt,sides)
    if not shapes.has(key):
        var m=CylinderMesh.new()
        m.rings=0
        m.radial_segments=sides
        m.bottom_radius=rb
        m.top_radius=rt
        m.height=1.
        shapes[key]=m.get_mesh_arrays()
    add(key,pivot*Transform3D(Basis.from_scale(Vector3(1.,h,1.)),Vector3(x,y,z)),c)
var turrets={}
var flanks={}
var painting=false
var ridge=0.0
func ledge(z):
    return clampf((1.38-z)*.32,0.,1.)*ridge
func build(wall,guard,i,t,altitude,middle,gate_x):
    ridge=altitude*.58
    painting=true
    var wide=[2.92,2.88,2.93,2.94,2.95,2.92,2.93,2.93][i]
    var shoulder=[1.71,1.49,1.63,1.74,1.56,1.45,1.82,1.68][i]
    var bend=[2.65,2.56,2.61,2.73,2.52,2.52,2.57,2.57][i]
    var rear=[1.69,1.59,1.71,1.72,1.68,1.73,1.51,1.69][i]
    var pts=[Vector3(-.995,0,2.84),Vector3(-1.98,0,bend),Vector3(-wide,0,shoulder),Vector3(-wide,0,-rear),Vector3(-1.74,0,-2.83),Vector3(1.74,0,-2.83),Vector3(wide,0,-rear),Vector3(wide,0,shoulder),Vector3(1.98,0,bend),Vector3(.995,0,2.84)]
    var wh=[.34,.56,.77,.99][t]
    var p=wall.PALETTE[i]
    var jewel=guard.LIGHT[i]
    for j in range(9):
        var a=pts[j]
        var b=pts[j+1]
        var v=a-b
        pivot=Transform3D(Basis(Vector3.UP,atan2(-v.z,v.x)),(a+b)*.5)
        wall.panel(self,i,t,v.length()+.018,wh*(1.08 if j in [3,4,5] else .92 if j in [0,8] else 1.))
        if j in [0,8]:
            flanks[-1 if j==0 else 1]=pivot*Transform3D(Basis.IDENTITY, Vector3(0,.946*wh+.062,.171))
        var len=v.length()
        var count=maxi(2,roundi(len/.33))
        var rib=len/count
        if t>=1:
            for k in count:
                var x=-len*.5+(k+.5)*rib
                var shade=p[0] if k%4 else p[1]
                box(x,.02,.088,rib-.009,.20+.052*sin(k*8.),.14,shade)
                if i not in [1,6,7] and t>1:
                    box(x,.51*wh,.099,.042,.20*wh,.023,"1b1b1e")
                    box(x,.4*wh,.119,.10,.045,.059,p[0])
                    box(x,.645*wh,.111,.084,.04,.062,p[2])
                if i in [1,6,7]:
                    beam(Vector3(x-rib*.38,.10,.12),Vector3(x+rib*.34,wh*.6,.13),.04,p[0])
        else:
            for k in count:
                var x=-len*.5+(k+.5)*rib
                box(x,-.01,0,rib-.009,.113+.052*sin(k*8.),.155,p[0])
    for j in [0,2,3,6,7,9]:
        var gate=j in [0,9]
        var high=j in [3,6]
        var yaw=[0.,0.,-23.,-10.,0.,0.,10.,23.,0.,0.][j]
        pivot=Transform3D(Basis(Vector3.UP,deg_to_rad(yaw)),pts[j])
        var h=[.55,1.05,1.43,1.96][t]*((1.06 if j==3 else 1.24) if high else (.82 if j==0 else .76) if gate else (.98 if j==2 else .91))
        guard.tower(self,i,t,gate,h)
        if high:
            turrets[-1 if j==3 else 1]=pts[j]+Vector3.UP*(h+ledge(pts[j].z))
        if t>=1:
            var r=([.174,.235,.284,.325] if gate else [.18,.27,.354,.428])[t]
            var stone=i not in [1,6,7]
            var count=4 if i==3 else 8
            for k in count:
                var rot=TAU*k/count
                var pos=Vector3(sin(rot),.0,cos(rot))*r*(.55 if i==3 else .725 if stone else .6)
                var angle=rad_to_deg(rot)
                if k%2==0:
                    box(pos.x,.16*h,pos.z,r*.28,h*.33,.092,p[0],angle)
                    box(pos.x,.331*h,pos.z,r*.34,.037,.111,p[2],angle)
                elif stone and t>=2:
                    box(pos.x,.397*h,pos.z,.034,h*.105,.074,"211d23",angle)
                    box(pos.x,.337*h,pos.z,.071,.032,.089,p[2],angle)
                if t==3:
                    var out=pos*1.1
                    box(out.x,.56*h,out.z,.059,.11,.061,p[0],angle)
            if t==3 and i!=3:
                var sides=[10,7,10,4,8,6,6,8][i]
                var y=[.73,.72,.76,.87,.74,.62,.72,.69][i]
                column(0,h*(y-.016),0,.951*r,.98*r,.045,p[0],sides)
                if i in [0,1,6,7]:
                    for k in 3:
                        var band=[.211,.44,.65][k]
                        var ratio=(1.-band)*.879
                        column(0,h*(y+(1.-y)*band),0,ratio*r,ratio*r-.024,.032,p[3],sides)
                if i in [0,2,5]:
                    for k in count:
                        var rot=TAU*(k+.5)/count
                        var u=sin(rot)*r*.77
                        var v=cos(rot)*r*.77
                        box(u,.15*h,v,r*.19,.28*h,.069,p[0],rad_to_deg(rot))
                    column(0,h*.197,0,.84*r,.805*r,.033,p[2],sides)
                    column(0,h*.18,0,.86*r,.857*r,.029,p[0],sides)
    # Close the mitres on the four shoulders. Add a public well and lamps on the trade street.
    for j in [1,4,5,8]:
        pivot=Transform3D(Basis.IDENTITY,pts[j])
        var rad=[.075,.114,.14,.164][t]
        var height=wh*(1.105 if j==4 or j==5 else 1.0)
        column(0,height*.48,0,rad,rad*.86,height*.96,p[1],6)
        column(0,height*.95,0,rad*1.11,rad*1.11,.062,p[2],6)
        if t==3:
            column(0,height+.083,0,rad,.031,.17,p[3],6)
    painting=false
    terrace(i,t,altitude,middle,gate_x,p)
    ascent(i,t,altitude,gate_x,p,jewel)
    court(i,t,p,jewel)
    # These are landmarks on the approach. Keep their centres fixed across tiers.
    for s in [-1,1]:
        pivot=Transform3D(Basis.IDENTITY,Vector3(.75*s,0,2.15))
        column(0,.092,0,.097,.083,.18,p[0],6)
        box(0,.28,0,.054,.4,.054,p[1])
        box(0,.47,0,.127,.056,.127,p[2])
        box(0,.56,0,.096,.138,.096,jewel)
        column(0,.66,0,.115,.008,.088,p[3],4)

func terrace(i,t,deck,middle,gate_x,p):
    var width=[2.6,3.14,3.48,3.65][t]
    pivot=Transform3D(Basis.IDENTITY,Vector3(middle,0,-1.61))
    var dark=["685e55","402f23","63636b","363440","392525","342c47","543528","444436"][i]
    var top=["9a9080","785537","9ba2a9","545666","664540","544960","91633e","818465"][i]
    box(0,deck*.46,0,width-.14,.92*deck,1.88,dark)
    box(0,deck-.066,0,width,.132,2.,top)
    # Keep the bearing plane intact. Split the exposed apron into sawn planks,
    # glazed paving or broad coping stones, with a threshold under the door.
    var boards=i in [1,6,7]
    var cuts=roundi(width/(.153 if boards else .293))
    var size=width/cuts
    for j in cuts:
        var x=(j+.5)*size-width*.5
        var deep=.34+.031*sin(19.*j)
        var shade=p[1] if j%3 else top
        if boards:
            box(x,deck-.006,1.-deep*.47,size-.009,.048,deep,shade)
        else:
            box(x,deck-.006,.866,size-.01,.039,.30,shade)
            if absf(middle+x-gate_x)>.49:
                box(x,deck+.022,1.016,size-.008,.061,.088,p[3] if i in [3,5] else p[2])
    if boards:
        box(0,deck-.042,1.039,.98*width,.047,.048,p[0])
    box(gate_x-middle,deck+.01,.895,.531,.036,.235,p[2] if i in [0,2] else p[1])
    var n=[11,8,12,10,14,9,10,8][i]
    var bay=width/n
    for k in n:
        var x=(k+.5)*bay-width*.5
        if absf(middle+x-gate_x)<.38:continue
        var z=1.008+.025*sin(19*k)
        if i in [1,6,7]:
            # Forked boughs, trestle braces and the masonry piles of the stilt town.
            var spread=[.46,.21,.33][[1,6,7].find(i)]*bay
            column(x,deck*.46,z,.101,.072,.94*deck,p[0],6)
            for s in [-1,1]:
                beam(Vector3(x,.33*deck,z),Vector3(x+s*spread,deck-.06,z+.056),.067,p[1])
            box(x,deck-.078,z,bay-.006,.10,.245,p[1])
            box(x,deck-.153,z+.074,.163,.064,.148,p[2])
        else:
            var y=deck*([.87,.69,.97][k%3] if i in [4,5] else .9)
            box(x,y*.5,z,bay-.008,y,.124,dark if k%3==0 else p[0])
            var pier=i in [0,2,3]
            box(x,y*.5,z+.073,.072 if pier else .14,y,.105,p[1])
            box(x,y-.028,z+.071,bay*.7,.067,.145,p[2])
            if not pier:
                column(x,y+.059,z+.12,.105,.006,.145,p[3],5)
            elif i==2 or i==3:
                box(x,deck*.59,z+.126,.047,.237,.016,"232539")

# Cubic bends stay parallel to the street and keep door at the two landings.
# All flights meet the deck at (gate_x, deck, -.67). The two boardwalks and
# the timber ramp have an open underside and piers instead of stone risers.
func flight(i,deck,gate_x,u):
    var start=[.03,-.12,.08,-.06,.12,-.11,.1,-.11][i]
    var bend=[.0,-.214,.143,-.04,.158,-.17,.09,-.129][i]
    var foot=[.73,.69,.76,.62,.65,.74,.66,.72][i]
    var eased=u*u*(3.-2.*u)
    var x=lerpf(start,gate_x,eased)+bend*pow(sin(PI*u),2.)
    var lift=lerpf(u,eased,[.04,.45,.24,.0,.13,.28,.05,.53][i])
    return Vector3(x,deck*lift,lerpf(foot,-.67,u))

func ascent(i,t,deck,gate_x,p,jewel):
    var overpass=i in [1,6,7]
    var boards=["c0ae92","926c45","e1e4e6","646677","513733","625474","9b6537","817552"][i]
    var steps=roundi(deck/[.055,.065,.057,.060,.069,.061,.071,.064][i])
    var ends=[.94,.56,.83,.62,.72,.58,.75,.66][i]
    var start_w=ends*.5
    var end_w=[.294,.254,.315,.285,.28,.25,.298,.25][i]
    pivot=Transform3D.IDENTITY
    for k in steps:
        var u=float(k)/steps
        var a=flight(i,deck,gate_x,u)
        var v=flight(i,deck,gate_x,(k+1.)/steps)
        var half=lerpf(start_w,end_w,u)
        var x=(a.x+v.x)*.5
        var z=(a.z+v.z)*.5
        var d=a.z-v.z
        var thick=.068 if overpass else v.y
        box(x,v.y-.5*thick,z,2.*half,thick,d+.005,boards if k%4 else p[1])
        if i in [0,2,3,5]:
            box(x,v.y-.012,a.z,2.*half+.014,.025,.023,p[2])
        for s in [-1,1]:
            if not overpass:
                box(x+s*half,v.y*.5+.028,z,.061,v.y+.057,d+.005,p[0])
            if i==4:
                box(x+s*(half-.048),v.y+.005,z,.021,.014,d,jewel)
            if i==2:
                box(x+s*(half-.059),v.y+.006,z,.033,.015,d,p[3])
    for s in [-1,1]:
        var prev=Vector3.ZERO
        var bays=[4,6,5,4,4,6,4,5][i]
        var rail=[.14,.20,.16,.18,.132,.16,.205,.18][i]
        for j in range(bays+1):
            var u=float(j)/bays
            var point=flight(i,deck,gate_x,u)+Vector3(s*lerpf(start_w,end_w,u),rail,0)
            var high=point.y if overpass else rail+.06
            box(point.x,point.y-high*.5,point.z,.064,high,.064,p[0])
            if j:
                var colour=p[1] if overpass else p[2]
                beam(prev,point,.049,colour)
                if i in [1,7]:
                    var drop=Vector3.DOWN*.22
                    beam(prev+drop,point+drop,.067,p[0])
                if i==6:
                    beam(prev+Vector3.DOWN*.18,point,.035,p[2])
            prev=point
            box(point.x,point.y,point.z,.095,.054,.094,p[2])
            if (j==0 or j==bays or (j*2==bays and i in [1,3,5])) and (t>0 or j==0):
                column(point.x,point.y+.098,point.z,.046,.017,.14,jewel,5)
                if i in [0,1,2,7]:
                    column(point.x,point.y+.186,point.z,.067,.006,.076,p[3],5)
            elif i in [3,4,5,6]:
                column(point.x,point.y+.072,point.z,.041,.002,.125,p[2],4)

func court(i,t,p,jewel):
    # Beside the low end of the stairs. The opposite bank has space for stores.
    var side=[-1,1,-1,1,-1,1,-1,1][i]
    var x=[.745,.714,.731,.707,.746,.748,.764,.734][i]
    var z=[.62,.55,.69,.58,.66,.61,.65,.62][i]
    var n=[8,6,10,4,8,6,8,8][i]
    pivot=Transform3D(Basis.IDENTITY,Vector3(x*side,0,z))
    column(0,.028,0,.197,.18,.064,p[0],n)
    column(0,.101,0,.144,.139,.111,p[1],n)
    column(0,.161,0,.165,.164,.035,p[2],n)
    column(0,.184,0,.139,.139,.013,"32565c" if i!=4 else "+fb6423",n)
    match i:
        0,6:
            # Parish well with windlass or a hide awning over the water trough.
            for s in [-1,1]:
                box(.131*s,.254,0,.027,.33,.041,p[0])
            box(0,.341,0,.355,.035,.038,p[1])
            box(.164,.307,0,.028,.092,.032,p[0])
            box(0,.273,0,.015,.142,.017,p[2])
            column(0,.226,0,.035,.048,.077,p[0],6)
            column(0,.476,0,.223,.022,.148,p[3],4 if i==0 else 7)
        1,7:
            # Bell flowers over a spring, or a marsh shrine with carved tusks.
            column(0,.275,0,.061,.035,.196,p[0],6)
            for j in 4:
                var a=TAU*j/4.
                var leaf=Vector3(.124*sin(a),.399,.124*cos(a))
                beam(Vector3(0,.225,0),leaf,.038,p[3] if i==1 else p[2])
                column(leaf.x,.443,leaf.z,.029,.008,.098,jewel if i==1 else p[4],5)
            column(0,.391,0,.081,.013,.162,p[2] if i==1 else jewel,6)
        2:
            column(0,.277,0,.095,.041,.186,p[3],8)
            for j in 10:
                var a=TAU*j/10.
                var b=a+TAU/10.
                beam(Vector3(.121*sin(a),.443+.129*cos(a),0),Vector3(.121*sin(b),.443+.129*cos(b),0),.021,p[4])
            column(0,.423,0,.036,.058,.081,jewel,6)
            column(0,.49,0,.058,.009,.061,jewel,6)
        3,5:
            column(0,.305,0,.092,.067,.244,p[0],n)
            column(0,.436,0,.075,.007,.19,jewel,n)
            for s in [-1,1]:
                column(s*.104,.246,0,.038,.018,.14,p[2],4)
        4:
            for j in 5:
                var a=TAU*j/5.
                column(.072*sin(a),.262,.072*cos(a),.055,.001,.171+.052*sin(2*a),jewel,5)
            column(0,.349,0,.062,.007,.334,"+ff993e",6)
    # A stack of supplies by the stair. Leave the street south of z=1 open.
    pivot=Transform3D(Basis(Vector3.UP,side*.19),Vector3(-.72*side,0,.68))
    for k in 2:
        var u=(k-.5)*.167
        var h=.167+.042*k
        box(u,.5*h,0,.158,h,.143,p[1])
        for y in [.2,.82]:
            box(u,y*h,0,.164,.022,.152,p[0])
        box(u,h+.015,0,.150,.026,.144,p[2])
    if t>=2:
        column(.035,.082,.135,.063,.071,.168,p[0],7)
        column(.035,.17,.135,.074,.074,.022,p[2],7)

func finish():
    var arrays=[]
    arrays.resize(Mesh.ARRAY_MAX)
    arrays[Mesh.ARRAY_VERTEX]=vertices
    arrays[Mesh.ARRAY_NORMAL]=normals
    arrays[Mesh.ARRAY_COLOR]=colors
    arrays[Mesh.ARRAY_INDEX]=indices
    var mesh=ArrayMesh.new()
    mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
    return mesh
