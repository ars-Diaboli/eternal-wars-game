extends RefCounted
# 45 cells, ~6.99 x 6.34 x 5.85 with standards. ~400 px at 1440p/15 m.
# Reserve 320 triangles for all five flags and fittings within the tier limit in bake.gd.
# Anchor coordinates in the fitted hall's unrotated XZ plane, before placement.
const ROOFS=[
    [[.36,-.25],[-.25,.375],[.616,.255],[.645,.267]],
    [[.23,-.21],[-.664,-.147],[-.714,-.157],[0.,-.34]],
    [[-.082,-.087],[-.063,-.067],[-.067,-.071],[-.071,-.082]],
    [[.51,.31],[-.52,-.28],[0.,-.09],[0.,-.09]],
    [[.2,-.18],[-.2,-.23],[-.09,-.23],[.49,.30]],
    [[-.829,.441],[0.,-.13],[0.,-.137],[0.,-.138]],
    [[.095,.39],[.11,.29],[.83,.40],[0.,-.32]],
    [[1.07,.03],[.90,.025],[.96,.026],[1.01,.009]]]
var cloth=SurfaceTool.new()
var raw_cost=0
var bounds=[]
func build(b,hall,i,t):
    var roof=ROOFS[i][t]
    var box=hall.mesh.get_aabb()
    var u=roof[0]/[2.32,1.98,2.13,2.23][t]
    var v=roof[1]/[1.54,1.18,1.25,1.31][t]
    var anchor=hall.transform*(box.get_center()+box.size*Vector3(u,.5,v))
    var seat=roof_height(hall,anchor)
    if not is_finite(seat):
        b.issues.append(["missing mast seat",anchor])
        seat=anchor.y
    var mast=anchor.y-seat+.94+.036*t
    anchor.y=seat
    var prev=b.indices.size()
    b.pivot=Transform3D.IDENTITY
    cloth.begin(Mesh.PRIMITIVE_TRIANGLES)
    fly(b,anchor,.94+t*.083,.48+.024*t,mast,.6,.055)
    for side in [-1,1]:
        var peak=b.turrets[side]
        fly(b,peak,.543,.299+.022*t,[1.04,.93,.825,.774][t]+(.12 if side==1 and i==1 else 0.),side*1.1)
        hang(b,b.flanks[side],t)
    raw_cost=(b.indices.size()-prev)/3
    var mesh=cloth.commit()
    raw_cost+=mesh.surface_get_array_len(0)/3
    return mesh

# Fit the staff to solid roof geometry, even when a horn, flame or finial
# stands higher than its mounting point. Only runs during the offline bake.
func roof_height(hall,anchor):
    var ray=hall.transform.affine_inverse()*(anchor+Vector3.UP*.1)
    var seat=-INF
    for s in hall.mesh.get_surface_count():
        if hall.mesh.surface_get_material(s).resource_name in ["Ember","Glow"]:continue
        var arrays=hall.mesh.surface_get_arrays(s)
        var points=arrays[Mesh.ARRAY_VERTEX]
        var faces=arrays[Mesh.ARRAY_INDEX]
        for j in range(0,faces.size(),3):
            var hit=Geometry3D.ray_intersects_triangle(ray,Vector3.DOWN,points[faces[j]],points[faces[j+1]],points[faces[j+2]])
            if hit!=null:seat=maxf(seat,(hall.transform*hit).y)
    return seat

func fly(b,base,w,h,rise,phase,buried=.23):
    var top=base+Vector3.UP*rise
    b.column(top.x,top.y-(rise+buried)*.5,top.z,.018,.012,rise+buried,"755026",5)
    b.column(top.x,top.y+.042,top.z,.035,.002,.102,"f6cf73",5)
    var grid=[]
    for v in [0.,.5,1.]:
        var row=[]
        for j in 9:
            var u=j/8.
            var x=u*(1.-.27*(1.-abs(2.*v-1.)))
            var tilt=smoothstep(0.,.26,x)*.64
            var wave=sin(9.*x+phase)*.07+sin(16.*x+phase)*.018
            var pt=top+Vector3(-x*w, -h*.5+h*(.5-v)*cos(tilt)-.043*x*x+.031*sin(x*7.+phase)*x, h*(v-.5)*sin(tilt)+wave*smoothstep(0.,.32,x)+.09*x)
            row.append([pt,Vector2(1.-x,v)])
        grid.append(row)
    emit(b,grid,false)
func hang(b,socket,t):
    socket.origin.y+=.05
    b.pivot=socket
    var w=[.422,.47,.51,.54][t]
    var h=[.36,.48,.605,.71][t]
    b.box(0,0,0,w+.123,.035,.034,"c59b4e")
    b.box(0,-.014,-.079,.035,.048,.172,"806034")
    b.pivot=Transform3D.IDENTITY
    var grid=[]
    for v in [0.,.64,1.]:
        var row=[]
        for j in 7:
            var u=j/6.
            var y=v*(1.-.235*(1.-abs(2.*u-1.)))
            var pt=socket*Vector3((u-.5)*w,-h*y,.018+.022*sin(13.*u)+y*.124)
            row.append([pt,Vector2(u,y)])
        grid.append(row)
    emit(b,grid,true)
func emit(b,grid,drape):
    var bb=AABB(grid[0][0][0],Vector3.ZERO)
    for y in 2:
        for x in grid[0].size()-1:
            var a=grid[y][x]
            var c=grid[y+1][x+1]
            for p in [a,grid[y][x+1],c,c,grid[y+1][x],a]:
                cloth.set_normal(Vector3.BACK if drape else Vector3(0,.58,.815))
                cloth.set_uv(p[1])
                cloth.set_uv2(Vector2(1. if drape else 0.,0.))
                cloth.add_vertex(p[0])
                bb=bb.expand(p[0])
    bounds.append(bb)
    b.check(bb,"standard")
    assert(bb.position.x>=-3.5 and bb.end.x<=3.5)
