extends RefCounted

# Settler plots at travel zoom. 0.94–1.27 m wide, 1.02–1.37 m high, about
# 60–80 px at 1440p. Maximum 1,900 triangles per house (including satellite domes).
# Stone or bark, walls, edging, roof, second roof colour, lit glass.
const FABRIC = [
    ["604334","d5c6a8","deb667","364865","546681","+ffc478"],
    ["453423","795339","d8b27a","37614e","528465","+ffdc86"],
    ["748396","d7d4cb","d9b469","387975","4d978c","+ffe3a1"],
    ["30303e","615f6c","908e9b","282733","414052","+83e0f6"],
    ["241b23","613e37","a85a37","38242b","6d3931","+ff6422"],
    ["261f38","514768","a285b5","382756","584279","+d693ff"],
    ["4b2e1f","90603e","e3c697","9b5736","bf8856","+ffb551"],
    ["3a4936","75805e","c6b880","966e37","cfaa62","+ffc779"],
]

func house(b, i:int, j:int, w:float, h:float, d:float):
    var pivot:Transform3D = b.pivot
    b.pivot = pivot.scaled_local(Vector3(w,h,d))
    # Neighbours have different rooflines. The rear pair reverses the outer wings.
    var k:int = [0,1,2,1,0,2][j]
    var hand:int = 1 if j in [0,2,3] else -1
    var p:Array = FABRIC[i].duplicate()
    # Local clay, aged copper, lichen or worn thatch on the second roof family.
    # This is the largest visible surface at travel zoom.
    if k==1:
        p[3]=["8a4431","537849","647f99","474257","7a382d","503563","834627","b38b52"][i]
        p[4]=["b85e40","85a663","94adbc","625c71","a34f36","775488","bc8a50","dfb873"][i]
    elif k==2:
        p[3]=["596373","2b605d","396a88","3d4355","42303a","38354e","6c4537","786144"][i]
    if i == 0:
        _cottage(b,p,k,hand)
    elif i == 1:
        _grove(b,p,k,hand)
    elif i == 2:
        _court(b,p,k,hand)
    elif i == 3:
        _chapel(b,p,k,hand)
    elif i == 4:
        _kiln(b,p,k,hand)
    elif i == 5:
        _crystal(b,p,k,hand)
    elif i == 6:
        _hide(b,p,k,hand)
    else:
        _reeds(b,p,k,hand)
    b.pivot = pivot

func _entry(b,p,y,z):
    b.box(0,y+.142,z,.213,.284,.058,p[0])
    b.box(0,y+.111,z+.032,.139,.217,.024,"482b22")
    b.box(0,y+.239,z+.034,.113,.044,.031,p[5])
    b.box(0,y+.291,z+.031,.259,.041,.093,p[2])
    b.box(0,y+.027,z+.055,.274,.054,.15,p[0])
    for s in [-1,1]:
        b.box(.095*s,y+.144,z+.041,.029,.272,.052,p[2])
    for y0 in [.092,.187]:
        b.box(0,y+y0,z+.045,.142,.019,.011,p[0])
    b.box(.042,y+.143,z+.047,.021,.027,.019,p[2])

func _hall(b,p,e):
    b.box(0,e*.5,-.025,.714,e,.686,p[1])
    b.box(0,.069,-.025,.763,.138,.723,p[0])
    b.box(0,e-.039,-.025,.767,.078,.737,p[0])
    _entry(b,p,.061,.329)
    for s in [-1,1]:
        b.box(s*.232,.277,.323,.126,.184,.037,p[0])
        b.box(s*.232,.285,.341,.074,.124,.029,p[5])
        b.box(s*.232,.193,.349,.161,.032,.069,p[2])
        for z in [-.201,.092]:
            b.box(s*.359,.271,z,.037,.171,.098,p[0])
            b.box(s*.378,.276,z,.031,.119,.057,p[5])

# Overlapping bands on pitched roofs. Build the closed gable ends from the
# underside so daylight cannot leak through the loft between the rafters.
func _pitch(b,p,x,z,e,peak,r,depth):
    var rise:float = peak-e
    var pitch:float = rad_to_deg(atan2(rise,r))
    var span:float = sqrt(rise*rise+r*r)
    for j in 4:
        var t:float = (j+.5)/4.
        b.box(x,e+t*rise-.019,z,2*r*(1.-t),.257*rise,depth*.863,p[1])
        for s in [-1,1]:
            b.box(x+s*r*(1.-t),e+t*rise,z,span*.274,.051,depth,p[3+j%2],0,-s*pitch)
    b.box(x,peak+.006,z,.075,.058,depth+.025,p[0])
    for s in [-1,1]:
        b.beam(Vector3(x+s*r,e,z+depth*.5),Vector3(x,peak,z+depth*.5),.041,p[0])
        b.box(x+s*r*.914,e-.031,z,.048,.048,depth+.029,p[0])
        if r>.25:
            # Raised seams stagger across adjacent courses.
            for j in 4:
                for t in 3:
                    var f:float = (j+.5)/4.
                    var dx:float = r*(1.-f)+.023*sin(deg_to_rad(pitch))
                    var dy:float = f*rise+.023*cos(deg_to_rad(pitch))
                    var dz:float = ((t-1)*.27+.105*(j%2)-.051)*depth
                    b.box(x+s*dx,e+dy,z+dz,span*.217,.023,.024,p[4-j%2],0,-s*pitch)

func _chimney(b,p,x,z,top):
    b.box(x,(top+.336)*.5,z,.128,top-.336,.136,p[0])
    b.box(x,top-.081,z,.149,.052,.154,p[1])
    b.box(x,top-.032,z,.169,.05,.172,p[0])
    b.box(x,top-.005,z,.083,.01,.091,"181721")

func _cottage(b,p,k,hand):
    var e:float = [.476,.559,.449][k]
    var top:float = [.912,.96,.754][k]
    _hall(b,p,e)
    _pitch(b,p,0,-.038,e,top,.454,.816)
    for x in [-.335,-.108,.108,.335]:
        b.box(x,e*.478,.327,.039,e*.892,.055,p[0])
    for s in [-1,1]:
        b.beam(Vector3(.362*s,.135,-.307),Vector3(.362*s,e-.032,.27),.042,p[0])
        b.beam(Vector3(.308*s,e,.334),Vector3(0,top-.045,.334),.043,p[0])
    b.box(0,e+.072,.333,.141,.129,.054,p[0])
    b.box(0,e+.072,.364,.088,.078,.027,p[5])
    for s in [-1,1]:
        b.box(.353*s,.147,-.023,.056,.045,.749,p[0])
        for z in [-.309,-.058,.214]:
            b.box(.358*s,e*.486,z,.048,e*.847,.044,p[0])
    if k == 0:
        _chimney(b,p,.22*hand,-.213,1.)
    elif k == 1:
        # Projecting upper cupboard with a smaller street gable.
        b.box(.197*hand,.517,.352,.24,.211,.174,p[1])
        _pitch(b,p,.197*hand,.301,.596,.765,.178,.317)
        b.box(.197*hand,.52,.444,.12,.099,.022,p[0])
        b.box(.197*hand,.52,.458,.084,.063,.021,p[5])
    else:
        for s in [-1,1]:
            _chimney(b,p,s*.274,-.173,1. if s==hand else .831)

func _round(b,p,y,e):
    b.column(0,(e+y)*.5,0,.353,.36,e-y,p[1],10)
    b.column(0,y+.036,0,.381,.369,.072,p[0],10)
    b.column(0,e-.033,0,.392,.401,.066,p[0],10)
    _entry(b,p,y+.029,.355)
    for s in [-1,1]:
        for a in [.698,1.67,2.567]:
            var x:float = s*sin(a)
            var z:float = cos(a)
            b.box(.343*x,(e+y)*.5,.343*z,.129,.192,.053,p[0],s*rad_to_deg(a))
            b.box(.365*x,(e+y)*.5,.365*z,.079,.13,.033,p[5],s*rad_to_deg(a))

func _leaves(b,p,x,z,r,y,peak):
    var h:float = peak-y
    b.column(x,y+.168*h,z,r,r*.537,.336*h,p[3],8)
    b.column(x,y+.462*h,z,.776*r,.272*r,.352*h,p[4],8)
    b.column(x,y+.788*h,z,.491*r,.009,.424*h,p[3],8)
    for t in 8:
        var a:float = t*TAU/8.
        b.beam(Vector3(x+.922*r*sin(a),y+.034*h,z+.922*r*cos(a)),
               Vector3(x+.471*r*sin(a),y+.464*h,z+.471*r*cos(a)),.021,p[4])
        b.beam(Vector3(x+.491*r*sin(a),y+.602*h,z+.491*r*cos(a)),
               Vector3(x+.054*r*sin(a),y+.933*h,z+.054*r*cos(a)),.018,p[2])

func _grove(b,p,k,hand):
    var e:float = [.487,.587,.472][k]
    _round(b,p,0.,e)
    for s in [-1,1]:
        for z in [-.176,.176]:
            b.beam(Vector3(s*.416,.033,z),Vector3(s*.266,e*.74,z),.081,p[0])
            b.beam(Vector3(s*.266,e*.68,z),Vector3(s*.387,e+.051,z),.061,p[2])
        # A pod lantern between the forks of the porch.
        b.beam(Vector3(.207*s,.062,.238),Vector3(.229*s,e-.017,.342),.047,p[0])
        b.beam(Vector3(.222*s,e-.154,.337),Vector3(.117*s,e-.069,.387),.033,p[2])
        b.column(.225*s,e-.107,.382,.036,.048,.076,p[5],6)
        b.column(.225*s,e-.055,.382,.059,.006,.049,p[3],6)
        b.beam(Vector3(.219*s,e-.055,.371),Vector3(.204*s,e+.014,.239),.037,p[0])
    if k == 0:
        _leaves(b,p,0,0,.47,e,.966)
        b.column(0,.941,0,.044,.009,.118,p[2],6)
    elif k == 1:
        _leaves(b,p,.104*hand,0,.383,e,1.)
        _leaves(b,p,-.245*hand,.041,.243,e-.021,.854)
    else:
        _leaves(b,p,0,0,.462,e,.784)
        for t in [-1,1]:
            var x:float = t*.252
            b.column(x,.615,-.105,.099,.084,.32,p[1],7)
            _leaves(b,p,x,-.105,.174,.716,1. if t==hand else .874)

func _cupola(b,p,x,z,y,r,peak):
    var rise:float = peak-y
    b.column(x,y+.122*rise,z,r*.825,r*.843,rise*.244,p[0],10)
    b.column(x,y+.241*rise,z,r,r,.093*rise,p[2],10)
    b.column(x,y+.414*rise,z,r*.962,r*.879,.275*rise,p[3],10)
    b.column(x,y+.662*rise,z,r*.879,r*.511,.221*rise,p[4],10)
    b.column(x,y+.813*rise,z,r*.513,r*.161,.085*rise,p[3],10)
    b.column(x,y+.918*rise,z,r*.137,.005,.164*rise,p[2],6)
    var count:int = 8 if r>.23 else 5
    for j in count:
        var a:float = j*TAU/count
        b.box(x+.818*r*sin(a),y+.123*rise,z+.818*r*cos(a),.069,.128*rise,.032,p[5],rad_to_deg(a))
        b.beam(Vector3(x+.888*r*sin(a),y+.526*rise,z+.888*r*cos(a)),
               Vector3(x+.48*r*sin(a),y+.777*rise,z+.48*r*cos(a)),.021,p[2])

func _court(b,p,k,hand):
    _hall(b,p,.502)
    b.box(0,.509,-.024,.823,.055,.789,p[2])
    b.box(0,.553,-.024,.849,.049,.805,p[1])
    for s in [-1,1]:
        for z in [-.363,.319]:
            b.column(.345*s,.238,z,.052,.04,.428,p[1],6)
            b.box(.345*s,.423,z,.131,.071,.113,p[2])
        b.column(.128*s,.225,.408,.038,.036,.45,p[1],7)
        b.column(.128*s,.402,.408,.065,.055,.064,p[2],7)
    b.box(0,.447,.39,.404,.061,.161,p[1])
    if k==0:
        _cupola(b,p,0.,-.015,.565,.355,1.)
    elif k==1:
        _cupola(b,p,.143*hand,-.083,.565,.278,1.)
        _cupola(b,p,-.216*hand,.114,.565,.186,.868)
    else:
        _cupola(b,p,0.,-.16,.568,.215,1.)
        for s in [-1,1]:
            _cupola(b,p,s*.234,.138,.568,.141,.812)
            b.box(.38*s,.612,-.011,.052,.094,.711,p[1])

func _chapel(b,p,k,hand):
    _hall(b,p,.482)
    _pitch(b,p,0,-.029,.47,.943 if k==0 else .762,.403,.824)
    b.box(0,.548,.349,.188,.183,.068,p[0],0,45)
    b.box(0,.548,.387,.11,.11,.023,p[5],0,45)
    for s in [-1,1]:
        b.box(.344*s,.243,.339,.088,.486,.131,p[0])
        b.beam(Vector3(.449*s,.024,.274),Vector3(.34*s,.463,.274),.079,p[2])
        for z in [-.31,-.043,.184]:
            b.box(.358*s,.219,z,.071,.438,.043,p[2])
        b.beam(Vector3(.157*s,.37,.371),Vector3(0,.476,.371),.048,p[2])
    if k==0:
        _chimney(b,p,.266*hand,-.243,.742)
    for s in [-1,1]:
        var x:float = s*.34
        var y:float = .613 if k==0 or (k==1 and s!=hand) else 1.
        b.box(x,y*.523,.312,.143,.274*y,.149,p[1])
        b.box(x,y*.54,.393,.052,.154*y,.038,p[5])
        b.box(x,y*.671,.312,.181,.064,.186,p[2])
        b.box(x,y*.467,.391,.094,.035,.038,p[2])
        b.box(x,y*.651,.395,.078,.073,.035,p[0],0,45)
        b.box(x,y*.65,.413,.041,.039,.037,p[5],0,45)
        b.column(x,y*.843,.312,.137,.004,y*.314,p[3],4)

func _kiln(b,p,k,hand):
    _round(b,p,0.,.439)
    b.column(0,.466,0,.465,.396,.088,p[2],8)
    b.column(0,.561,0,.412,.322,.111,p[3],8)
    var count:int = k+1
    for j in count:
        var x:float = (j-.5*k)*.24*hand
        var z:float = -.076 if j%2==0 else .082
        var r:float = [.207,.134,.101][k]
        var y:float = [.993,.851,.792][j]
        b.column(x,(.502+y)*.5,z,r*1.12,r*.681,y-.502,p[0],8)
        b.column(x,y-.09,z,r*.751,r*1.053,.091,p[2],8)
        b.column(x,y-.029,z,.784*r,.607*r,.057,p[5],8)
        for t in 5:
            var a:float = t*TAU/5.
            b.box(x+.849*r*sin(a),y-.179,z+.849*r*cos(a),.039,.091,.028,p[5],72*t)
    for a0 in 8:
        var a:float = (a0+.5)*TAU/8.
        var u:float = sin(a)
        var v:float = cos(a)
        b.beam(Vector3(.409*u,.356,.409*v),Vector3(.348*u,.599,.348*v),.062,p[0])
        b.box(.405*u,.476,.405*v,.076,.058,.068,p[2],rad_to_deg(a))
        b.box(.429*u,.476,.429*v,.035,.032,.042,p[5],rad_to_deg(a))
    for s in [-1,1]:
        b.box(s*.131,.207,.357,.043,.343,.066,p[2])
        for z in [-.186,.186]:
            b.beam(Vector3(.26*s,.06,z),Vector3(.437*s,.481,z),.084,p[0])
            b.beam(Vector3(.437*s,.481,z),Vector3(.36*s,.713,z),.059,p[2])
            b.column(.361*s,.729,z,.037,.005,.105,"ba7655",5)

func _shard(b,p,x,z,y,r,peak):
    var span:float = peak-y
    b.column(x,y+.198*span,z,r,r*.653,span*.396,p[3],6)
    b.column(x,y+.411*span,z,r*.746,r*.638,.081*span,p[2],6)
    b.column(x,y+.684*span,z,r*.641,r*.09,.492*span,p[4],6)
    b.column(x,y+.936*span,z,.148*r,.004,.128*span,p[5],6)
    for j in 6:
        var a:float = j*TAU/6.
        b.beam(Vector3(x+r*.932*sin(a),y+.05*span,z+r*.932*cos(a)),
               Vector3(x+r*.156*sin(a),y+.847*span,z+r*.156*cos(a)),.026,p[0])

func _crystal(b,p,k,hand):
    _round(b,p,0.,.446)
    b.column(0,.46,0,.423,.389,.102,p[0],6)
    for s in [-1,1]:
        b.beam(Vector3(s*.163,.039,.334),Vector3(s*.096,.349,.393),.055,p[2])
        b.beam(Vector3(s*.096,.349,.393),Vector3(0,.506,.337),.048,p[2])
        for z in [-.122,.086]:
            b.beam(Vector3(.409*s,.041,z),Vector3(.312*s,.43,z+.091),.081,p[0])
    for t in 6:
        var a:float = t*TAU/6.
        b.box(.364*sin(a),.379,.364*cos(a),.136,.139,.054,p[0],rad_to_deg(a),45)
        b.box(.397*sin(a),.379,.397*cos(a),.061,.063,.029,p[5],rad_to_deg(a),45)
    if k==0:
        _shard(b,p,0.,0.,.493,.376,1.)
        for t in 5:
            var a:float = t*TAU/5.
            _shard(b,p,.307*sin(a),.307*cos(a),.396,.101,.658)
    elif k==1:
        _shard(b,p,.135*hand,-.021,.483,.292,1.)
        _shard(b,p,-.197*hand,-.007,.439,.219,.857)
    else:
        _shard(b,p,0.,-.183,.458,.253,1.)
        for s in [-1,1]:
            _shard(b,p,.188*s,.154,.47,.187,.812)

func _hide(b,p,k,hand):
    _hall(b,p,.424)
    for s in [-1,1]:
        for z in [-.324,.286]:
            b.beam(Vector3(s*.436,.029,z),Vector3(s*.264,.47,z),.073,p[0])
            b.box(.342*s,.265,z,.105,.065,.098,p[2],0,18*s)
        b.beam(Vector3(.178*s,.309,.402),Vector3(0,.469,.404),.052,p[2])
        b.beam(Vector3(.141*s,.083,.347),Vector3(.178*s,.332,.402),.053,p[0])
        # Painted rawhide shields hung from the side wall.
        for z in [-.207,.085]:
            b.box(s*.392,.232,z,.156,.163,.046,p[2],90,45)
            b.box(s*.417,.232,z,.112,.112,.034,"873321",90,45)
            b.box(s*.432,.232,z,.057,.058,.034,p[2],90)
            b.beam(Vector3(s*.36,.07,z-.112),Vector3(s*.362,.452,z+.104),.037,p[0])
            b.beam(Vector3(s*.36,.07,z+.112),Vector3(s*.362,.452,z-.104),.037,p[0])
    if k==0:
        _pitch(b,p,0.,-.049,.42,.778,.446,.849)
        for z in [-.361,.364]:
            for s in [-1,1]:
                b.beam(Vector3(.408*s,.426,z),Vector3(-.171*s,.937,z),.047,p[2])
    else:
        b.column(0,.513,0,.481,.372,.211,p[3],8)
        b.column(0,.669,0,.402,.223,.139,p[4],8)
        b.column(0,.783,0,.276,.074,.107,p[3],8)
        for j in 8:
            var a:float = j*TAU/8.
            b.beam(Vector3(.472*sin(a),.416,.472*cos(a)),
                   Vector3(.076*sin(a),.872,.076*cos(a)),.035,p[0])
        if k==1:
            for s in [-1,1]:
                b.beam(Vector3(.216*s,.719,0),Vector3(-.11*s,.971,0),.051,p[2])
        else:
            b.column(0,.886,0,.067,.054,.226,p[0],7)
            for s in [-1,1]:
                b.beam(Vector3(.311*s,.561,-.081),Vector3(.418*s,.893,-.081),.083,p[0])
                b.column(.419*s,.881,-.081,.051,.003,.172,p[2],6)
            b.box(.122*hand,.923,0,.231,.109,.029,"aa3822")

func _thatch(b,p,x,z,y,r,peak):
    var rise:float = peak-y
    b.column(x,y+.086*rise,z,r,.744*r,.172*rise,p[3],10)
    b.column(x,y+.241*rise,z,.836*r,.576*r,.174*rise,p[4],10)
    b.column(x,y+.518*rise,z,.668*r,.376*r,.408*rise,p[3],10)
    b.column(x,y+.849*rise,z,.453*r,.013,.302*rise,p[4],10)
    for t in 10:
        var a:float = t*TAU/10.
        b.beam(Vector3(x+.337*r*sin(a),peak-.182*rise,z+.337*r*cos(a)),
               Vector3(x+.838*r*sin(a),y+.123*rise,z+.838*r*cos(a)),.021,p[2])

func _reeds(b,p,k,hand):
    # A raised granary, paired fishing huts and a reed pavilion share the same dock.
    var e:float = [.562,.536,.622][k]
    for s in [-1,1]:
        for z in [-.298,.28]:
            b.column(.311*s,.138,z,.047,.061,.276,p[0],6)
            b.column(.311*s,.169,z,.067,.067,.053,p[2],6)
        b.beam(Vector3(.316*s,.039,.267),Vector3(-.263*s,.216,.269),.044,p[0])
    b.box(0,.202,-.044,.819,.071,.723,p[0])
    for j in 3:
        b.box(0,.034+.061*j,.451-.053*j,.317,.065,.094,p[1])
    b.column(0,(e+.22)*.5,-.043,.338,.369,e-.22,p[1],8)
    _entry(b,p,.202,.297)
    for s in [-1,1]:
        for a in [.83,1.66,2.52]:
            b.box(.353*s*sin(a),.383,.353*cos(a)-.043,.119,.147,.053,p[0],s*rad_to_deg(a))
            b.box(.379*s*sin(a),.383,.379*cos(a)-.043,.064,.094,.035,p[5],s*rad_to_deg(a))
        b.column(.297*s,(e+.207)*.5,.257,.038,.031,e-.207,p[0],6)
        b.beam(Vector3(s*.295,.267,.257),Vector3(s*.401,e,.055),.044,p[2])
    if k==0:
        _thatch(b,p,0.,-.032,e,.448,1.)
    elif k==1:
        _thatch(b,p,-.158*hand,-.083,e,.332,1.)
        _thatch(b,p,.205*hand,.043,e,.267,.878)
    else:
        _pitch(b,p,0.,-.031,e,.887,.442,.86)
        for t in [-1,1]:
            b.beam(Vector3(0,.866,.288*t),Vector3(0,.962,.45*t),.072,p[0])
            b.column(0,.927,.42*t,.04,.027,.14,p[2],6)
        for j in 8:
            var x:float = (j-3.5)*.084
            b.column(x,e-.048,.373,.031,.036,.142,p[4],5)
