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
    # Fitted foundation, parapets, corbels and masonry stairs cut into the spur.
    var plinth_width=[2.6,3.14,3.48,3.65][t]
    var front=-.61
    var deck=altitude
    pivot=Transform3D(Basis.IDENTITY,Vector3(middle,0,front-1.0))
    var timber=i in [1,6,7]
    var dark=["685e55","402f23","63636b","363440","392525","342c47","543528","444436"][i]
    var top=["9a9080","785537","9ba2a9","545666","664540","544960","91633e","818465"][i]
    box(0,deck*.46,0,plinth_width-.14,.92*deck,1.88,dark)
    box(0,deck-.066,0,plinth_width,.132,2.,top)
    for k in range(13):
        var x=(k-6)*plinth_width/13.
        if absf(middle+x-gate_x)<.38:continue
        var deep=.985+.034*sin(19*k)
        box(x,deck*.415,deep,plinth_width/13.-.008,deck*.86,.096,dark if k%3==0 else p[0])
        box(x,deck*.85,deep,.14,.12,.19,p[0])
        if timber or k%2==0:
            box(x,deck*.43,deep+.044,.074,deck*.9,.135,p[1])
            box(x,deck*.92,deep+.044,.112,.049,.169,p[2])
    var steps=roundi(deck/.059)
    var run=1.38
    var start=.71
    var dx=gate_x*.75
    var frame=Basis(Vector3.UP,-atan2(dx,run))
    var length=sqrt(dx*dx+run*run)
    pivot=Transform3D(frame,Vector3(gate_x-dx,0,start))
    for k in steps:
        var y=deck*(k+1)/steps
        var z=-(k+.5)*length/steps
        var w=.63-.095*k/steps
        box(0,y*.5,z,w,y,length/steps+.003,top)
        box(0,y-.012,z+.43*length/steps,w+.016,.025,.02,p[1])
        for side in [-1,1]:
            box(side*w*.5,y*.5+.036,z,.062,y+.072,length/steps+.002,p[0])
    for side in [-1,1]:
        var a=Vector3(side*.315,.105,0)
        var b=Vector3(side*.267,deck+.10,-length)
        beam(a,b,.055,p[2])
        for k in 4:
            var v=a.lerp(b,k/3.)
            box(v.x,v.y-.01,v.z,.091,.22,.091,dark)
            box(v.x,v.y+.109,v.z,.106,.037,.106,p[2])
            if k%3==0:
                column(v.x,v.y+.19,v.z,.044,.026,.13,jewel,5)
    pivot=Transform3D(Basis.IDENTITY,Vector3(-.81 if gate_x>0 else .78,0,.74))
    pivot.basis=Basis.from_scale(Vector3(.63,.77,.63))
    var sides=[8,6,10,4,8,6,8,8][i]
    column(0,.027,0,.372,.34,.06,p[0],sides)
    column(0,.082,0,.29,.26,.055,p[2],sides)
    column(0,.158,0,.215,.212,.12,p[1],sides)
    column(0,.223,0,.252,.252,.038,p[2],sides)
    column(0,.248,0,.204,.204,.015,"32565c" if i!=4 else "+fb6423",sides)
    if t<2:
        for s in [-1,1]:
            box(.20*s,.33,0,.041,.43,.042,p[0])
        box(0,.52,0,.54,.044,.055,p[0])
        column(0,.585,0,.334,.04,.155,p[3],6)
    else:
        column(0,.34,0,.116,.08,.23,p[0],sides)
        column(0,.48,0,.105,.17,.086,p[2],sides)
        column(0,.562,0,.094,.145,.12,jewel,sides)
        column(0,.71,0,.145,.004,.19,jewel,sides)
    for s in [-1,1]:
        pivot=Transform3D(Basis.IDENTITY,Vector3(.75*s,0,2.15))
        column(0,.092,0,.097,.083,.18,p[0],6)
        box(0,.28,0,.054,.4,.054,p[1])
        box(0,.47,0,.127,.056,.127,p[2])
        box(0,.56,0,.096,.138,.096,jewel)
        column(0,.66,0,.115,.008,.088,p[3],4)
    for s in [-1,1]:
        pivot=Transform3D(Basis.IDENTITY,Vector3(s*1.55,0,1.50))
        box(0,.026,0,1.35,.082,1.27,p[0],s*(-8.))
        for k in 3:
            box(-s*(.65+k*.076),.063-k*.022,.045,.089,.092,.60,top)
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
