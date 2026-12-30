# Bake only fortifications, cloth and reduced props. Existing game meshes
# stay shared across tiers and their finishes follow the active texture tier.
extends SceneTree

const OUT="res://shared/models/map-towns/"
const BASELINE=[
    [498515,585244,639651,658168],
    [402373,498825,538215,547292],
    [382526,473781,525672,543643],
    [483057,571823,620478,635169],
    [458020,560936,618568,644636],
    [415226,511065,567930,589195],
    [645478,743761,789419,791084],
    [667809,761736,807908,819115],
]
# Per-model production ceilings include the terrain-following courtyard.
const LIMITS=[
    [260469,347198,401605,420122],
    [256881,353333,392723,401800],
    [222072,313327,365218,383189],
    [298829,387595,436250,450941],
    [272550,371397,429029,455097],
    [253237,351695,408560,429825],
    [400288,498571,544229,545894],
    [446901,540828,587000,598207],
]
const COURT=50
var homes
var builder
var perimeter
var panels
var bastions
var flags
var trim
var i=0
var town=""
var cache={}
var layout={}
var edges=PackedStringArray()
var border=false
var cost=0
var failed=false
var check_only=false
var factions=["haven","sylvan","academy","necropolis","inferno","dungeon","stronghold","swamp-bestiary"]

var marker=["mage-guild_4","elder-grove_1","observatory_1","necromancy-amplifier_1","altar-of-brimstone_1","mana-spring_1","proving-ring_1","grail_1"]
var aux=["dwelling-haven.monk_2","dwelling-sylvan.hunter_2","mage-guild_4","dwelling-necropolis.lich_2","mage-guild_4","mage-guild_4","war-lodge_3","war-lodge_3"]

func _initialize():
    check_only="--check" in OS.get_cmdline_user_args()
    var folder=get_script().resource_path.get_base_dir()+"/"
    homes=load(folder+"homes.gd").new()
    perimeter=load(folder+"perimeter.gd")
    panels=load(folder+"panels.gd").new()
    bastions=load(folder+"bastions.gd").new()
    flags=load(folder+"flags.gd")
    trim=load(folder+"trim.gd")
    if not check_only: DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT+"detail"))
    print("town,tier,baseline,triangles,flags,opening")
    for idx in factions.size():
        i=idx
        town=factions[i]
        for t in 4:
            bake(t)
    quit(1 if failed else 0)

func bake(t):
    layout={}
    edges=PackedStringArray()
    border=false
    cost=COURT
    var hall=arrangement(t)
    var standards=flags.new()
    var cloth=standards.build(builder,hall,i,t)
    hall.free()
    var walls=builder.finish()
    cost+=triangles(walls)+triangles(cloth)
    var limit=BASELINE[i][t]
    print("%s,%d,%d,%d,%d,%.3f"%[town,t,limit,cost,standards.raw_cost,2.*builder.clearance])
    if cost>LIMITS[i][t] or cost*4>limit*3 or not builder.issues.is_empty() or standards.bounds.size()!=5 or standards.raw_cost>320:
        failed=true
        push_error("Check %s %d cost or placement %s"%[town,t,builder.issues])
        return
    walls.set_meta("placements",layout)
    walls.set_meta("border",edges)
    walls.set_meta("flags",cloth)
    walls.set_meta("triangles",cost)
    save(walls,OUT+town+"_"+str(t)+".res")

func save(mesh,path):
    if check_only:
        var stored=load(path) if ResourceLoader.exists(path) else null
        if not stored or not matches(stored,mesh):
            failed=true
            push_error("Rebake "+path)
        return
    if ResourceSaver.save(mesh,path,ResourceSaver.FLAG_COMPRESS)!=OK:
        failed=true
        push_error("Failed to save "+path)

# Check the actual committed streams rather than trusting their saved counts.
func matches(stored,mesh):
    if stored.get("_surfaces")!=mesh.get("_surfaces"):
        return false
    if not mesh.has_meta("flags"):
        return true
    return (matches(stored.get_meta("flags"),mesh.get_meta("flags"))
        and stored.get_meta("placements")==mesh.get_meta("placements")
        and stored.get_meta("border")==mesh.get_meta("border")
        and stored.get_meta("triangles")==mesh.get_meta("triangles"))

func triangles(mesh):
    var n=0
    for surface in mesh.get_surface_count():
        var count=mesh.surface_get_array_index_len(surface)
        n+=(count if count>0 else mesh.surface_get_array_len(surface))/3
    return n

func source(key):
    if not cache.has(key):
        var scene=load("res://shared/models/"+key+".glb").instantiate()
        var mesh=(scene if scene is MeshInstance3D else scene.find_children("*","MeshInstance3D",true,false)[0]).mesh
        var reduced=trim.reduce(key,mesh)
        if reduced:
            save(reduced,OUT+"detail/"+key.get_file()+".res")
        cache[key]=reduced if reduced else mesh
        scene.free()
    return cache[key]

func place(key,x,z,w,h,d,angle=0.0,base=0.0):
    if "/" not in key:
        key="towns/"+town+"/"+key
    var mesh=source(key)
    var box=mesh.get_aabb()
    var fit=Vector3(w/box.size.x,h/box.size.y,d/box.size.z)
    var basis=Basis(Vector3.UP,deg_to_rad(angle))*Basis.from_scale(fit)
    var pos=Vector3(x,base,z)-basis*Vector3(box.get_center().x,box.position.y,box.get_center().z)
    var transform=Transform3D(basis,pos)
    if not layout.has(key):
        layout[key]=[]
        if border:edges.append(key)
    layout[key].append(transform)
    cost+=triangles(mesh)
    builder.check(transform*box,key)
    if key.get_file().begins_with("town-hall_"):
        var hall=MeshInstance3D.new()
        hall.mesh=mesh
        hall.transform=transform
        return hall

func arrangement(t):
    builder=perimeter.new()
    var flip=[1,-1,-1,1,-1,1,-1,1][i]
    var middle=[.24,-.26,-.34,.08,-.26,.20,-.26,.23][i]
    var angle=[-7.,11.,8.,-3.,10.,-7.,8.,-8.][i]
    var rise=[.68,.78,.92,.79,.87,.96,.78,.72][i]+t*.055
    var gate_x=middle+sin(deg_to_rad(angle))*.8+(.027 if i==1 or t==0 else .27)
    builder.build(panels,bastions,i,t,rise,middle,gate_x)
    var zkeep=-1.67
    if t>0:
        place("fort_"+str(t),middle,zkeep,[0.,3.12,3.54,3.83][t],[0.,1.69,2.36,2.95][t]*(.89 if i==0 else 1.),[0.,1.94,2.08,2.17][t],angle,rise-.035)
    # Leave the clock and belfry visible between the forward towers.
    var offset=[.13,.05,-.10,.09,-.13,.14,-.12,-.17][i]
    var width=[1.70,1.87,2.06,2.23][t]
    var hall_height=[1.57,2.21,2.84,3.54][t]
    if i==3 and t==0:
        width=1.48
        hall_height=1.24
    if i==7:
        width=[1.48,1.74,2.03,2.28][t]
        hall_height=[1.34,2.07,2.92,3.43][t]
    var hall=place("town-hall_"+str(t+1),middle+offset,zkeep-.14,width,hall_height,[1.26,1.16,1.25,1.31][t],angle+(-13. if i==7 and t<2 else 0.),rise)
    # Lateral buttresses and steps in the natural ledge anchor the summit.
    var crag=["scenery/scenery_shelf_rock","nature/obstacle_fern_ledge","nature/wild_ice_serac","scenery/scenery_rock_large_rock","nature/obstacle_basalt_organ","nature/obstacle_basalt_fangs","scenery/scenery_rock_huge_rock","nature/obstacle_lichen_erratic"][i]
    for j in 17:
        var x=-2.21+j*.276
        var z=-.67-.14*abs(x)+.11*sin(j*4.)
        if abs(x-gate_x)<.38:continue
        var ht=rise*(.74+.28*sin(23.12*j))
        place(crag,x,z,.59+.14*sin(j*42.),ht+.16,.55+.23*abs(sin(j)),j*126,-.15)
    for side in [-1,1]:
        place(crag,side*2.08,-1.62,1.08,rise+.04,1.48,side*14.,-.12)
        place(crag,side*1.94,-2.16,.85,rise+.28,1.01,side*10.,-.15)
    var dwell=["stables_1","dwelling-sylvan.pixie_1","dwelling-academy.gremlin_1","dwelling-necropolis.skeleton_1","dwelling-inferno.imp_1","dwelling-dungeon.scout_1","dwelling-stronghold.goblin_1","dwelling-swamp-bestiary.kappa_1"]
    var extra=["dwelling-haven.archer_2","dwelling-sylvan.druid_2","dwelling-academy.naga_2","undead-transformer_1","dwelling-inferno.succubus_2","dwelling-dungeon.medusa_2","dwelling-stronghold.roc_2","dwelling-swamp-bestiary.wyvern_2"]
    # Street plans in local metres. Each row orders the same six uses:
    # inn, forge, guild, rear dwelling, landmark, second rear dwelling.
    # X, Z and yaw are independent of tier so upgrades inherit their plot.
    var plots=[
        [[-1.42,1.54,23],[1.46,1.39,-48],[1.62,-.09,-28],[-2.09,-1.51,22],[-1.59,.04,17],[2.09,-1.46,-24]],
        [[1.39,1.51,-28],[-1.69,.13,38],[-1.40,1.52,15],[2.04,-1.49,-22],[1.64,-.10,-14],[-2.04,-1.53,24]],
        [[-1.67,.04,14],[-1.37,1.51,27],[1.42,1.49,-9],[2.09,-1.51,-22],[1.61,.01,-34],[-2.09,-1.49,24]],
        [[1.68,.04,-33],[-1.39,1.48,11],[1.48,1.52,-25],[-2.11,-1.55,22],[-1.56,-.11,9],[2.11,-1.42,-24]],
        [[1.48,1.32,-12],[-1.43,1.49,24],[-1.55,.14,18],[2.10,-1.49,-22],[1.64,-.16,-29],[-2.10,-1.51,24]],
        [[-1.43,1.39,12],[1.69,.09,-16],[1.39,1.58,-27],[-2.08,-1.48,22],[-1.61,-.14,36],[2.08,-1.56,-24]],
        [[-1.66,.08,34],[1.48,1.51,-30],[-1.45,1.49,11],[2.04,-1.48,-22],[1.64,-.07,-17],[-2.04,-1.51,24]],
        [[1.45,1.41,-15],[1.59,-.04,-32],[-1.40,1.57,28],[-2.08,-1.52,22],[-1.65,.10,12],[2.08,-1.44,-24]]][i]
    var uses=["tavern_1" if t==1 else "tavern_2","blacksmith_1",aux[i],dwell[i],marker[i],extra[i]]
    var heights=[1.49,1.37,[2.14,1.79,1.96,2.12,2.13,2.03,1.89,1.94][i],1.28,[2.59,3.04,2.62,2.91,2.48,2.69,1.49,2.39][i],1.53]
    for j in 6:
        var x=plots[j][0]
        var z=plots[j][1]
        var yaw=plots[j][2]
        var front=z>1.
        var rear=z< -1.
        var base=.068 if front else rise*.77 if rear else .24
        builder.pivot=Transform3D(Basis(Vector3.UP,deg_to_rad(yaw)),Vector3(x,0,z))
        if front:
            var finish=panels.PALETTE[i]
            builder.box(0,.026,0,1.31,.082,1.11,finish[0])
            for k in 3:
                builder.box(-sign(x)*(.67+k*.076),.063-k*.022,.045,.089,.092,.60,finish[1])
        else:
            place("scenery/scenery_shelf_rock",x,z,1.10 if rear else 1.59,base+.123,1.14 if rear else 1.39,yaw,-.085)
        if j>=2*t:
            builder.pivot.origin.y=base-.025
            var sw=[1.17,1.26,1.20,.94,1.25,.98][j]
            homes.house(builder,i,j,sw,[1.06,1.17,1.22,1.03,1.31,1.14][j],.84*sw)
        else:
            var w=[1.41,1.39,1.34,.93,[1.25,1.86,1.51,1.21,1.49,1.27,1.54,1.22][i],1.02][j]
            place(uses[j],x,z,w,heights[j],[1.10,1.12,1.11,1.04,1.32,1.03][j],yaw,base)
    builder.pivot=Transform3D.IDENTITY
    var spire=["mage-guild_1","elder-grove_1","observatory_1","necromancy-amplifier_1","altar-of-brimstone_1","mana-spring_1","war-lodge_2","war-lodge_2"][i]
    if t<3:
        place(spire,-flip*1.39,-.81,1.13 if i==1 else .75,[1.43,1.86,1.62,1.58,1.41,1.35,1.44,1.39][i]+.28*t,.80,18*flip,rise*.74)
    border=true
    var tree=["tree_engelmann_spruce","tree_european_beech","tree_alpine_larch","deadtree_gnarled_oak","deadtree_burnt_cedar","deadtree_dry_thorn","deadtree_crooked_juniper","tree_bald_cypress"][i]
    for j in 8:
        var side=-1 if j<4 else 1
        var deep=[-2.21,-.57,.79,1.98,-2.24,-.68,.71,1.54][j]
        var height=[2.82,1.53,1.13,.97,2.54,1.70,.96,.96][j]*[.98,1.07,1.02,.92,.72,.69,.78,1.32][i]
        var x=[1.57,2.45,2.29,1.93,1.52,2.36,2.32,2.2][j]
        if i==1 and j==5:height*=.45 # Clear the rear pennant from the canopy.
        var w=minf(height*.78,1.37 if i==1 and j in [0,4] else 1.19 if j in [0,4] else .79)
        place("nature/"+tree,side*x,deep,w,height,w,49*j,-.06 if j not in [0,4] else -.49)
    for j in 34:
        if j%3==1:continue
        var a=.37+j*.167+.044*sin(j*2.7)
        var r=3.04+.08*sin(j*9.)
        var size=.25+.22*abs(sin(j*2.14))
        place("scenery/scenery_boulder",r*sin(a),r*cos(a),size,.21+.21*abs(sin(2.*j)),size*.86,23*j,-.14)
    furnishings()
    return hall


func furnishings():
    var shrub=["shrub_common_box","wild_under_fern","winter_brush","wild_curse_root","wild_lava_skylight","wild_fungi_trumpets","obstacle_dry_bunchgrass","obstacle_reed_crescent"][i]
    for j in 26:
        var angle=.44+j*.213
        var r=3.09+.056*sin(37*j)
        var x=r*sin(angle)
        var z=r*cos(angle)
        if abs(x)>2.17 and abs(z)>2.14:continue
        var w=.29+.18*abs(sin(62.*j))
        place("nature/"+shrub,x,z,w,.16+.15*abs(sin(j*3.)),w*.78,j*31,-.03)
    for j in 8:
        var x=[-2.14,-2.42,-2.23,-1.98,1.87,2.23,2.32,2.2][j]
        var z=[.32,1.19,-.7,1.83,1.95,1.56,-.63,.32][j]
        place("nature/"+shrub,x,z,.54,.35,.47,214*j,-.048)
