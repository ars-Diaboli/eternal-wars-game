extends RefCounted

# Frontal edge is +Z. End towers and the break for the visit tile belong to the layout.
# Existing town-screen palettes. Columns are footing, wall, coping, roof, accent.
const PALETTE = [
    ["847c70","c8c0b1","e9dbbd","526075","b28944"],
    ["453829","80694c","c69e68","48645e","d6b162"],
    ["778495","c4d2da","f7f2d9","488982","cda059"],
    ["38353f","62616d","908f9d","42434e","+67d6ed"],
    ["31262a","63433e","a05c42","3f2830","+ff6221"],
    ["2e2839","514967","857897","47315f","+ca92ff"],
    ["513429","956844","daa567","984e32","dfc083"],
    ["454938","838968","bebc89","8e7539","6c8758"],
]

func panel(b, i:int, t:int, length:float, h:float):
    var p=PALETTE[i]
    if t==0:
        fence(b,i,length,h,p)
    elif i==6:
        stakes(b,length,h,t,p)
    elif i==1 or i==7:
        gallery(b,i,length,h,t,p)
    else:
        curtain(b,i,length,h,t,p)
    if t>0:
        # A visible walkway on the sheltered side. A plain timber ledge
        # becomes a raised deck on corbels, then a capped stone walk.
        var wood=i in [1,6,7]
        var width=[0.,.057,.082,.107][t]
        var y=h*([0.,.52,.59,.65][t] if not wood else [.0,.25,.36,.48][t])
        var inner=-.133+width*.5
        b.box(0,y,inner,length,.056,width,p[1] if wood else p[0])
        if t>=2:
            var n=clampi(roundi(length/.94),1,4)
            for k in n:
                var span=length/n
                var x=(k+.5)*span-length*.5
                b.box(x,y+.041,-.109,span-.018,.033,.077,p[2] if not wood else "98754d")
        if t==3:
            b.box(0,y-.045,-.114,length,.047,.046,p[0])

func fence(b,i:int,l:float,h:float,p:Array):
    # Split rails, split boughs, bronze rods, grave iron, slag stakes, crystal teeth,
    # rawhide-bound poles and a marsh causeway on stone plinths.
    var n=maxi(2,roundi(l/[.45,.49,.42,.29,.30,.34,.31,.52][i]))
    var step=l/n
    var beam=["886444","65513b","aa8652","393640","543638","504461","593621","796547"][i]
    b.box(0,.27*h,0,l,.065,.09,beam)
    b.box(0,.69*h,0,l,.052,.09,beam)
    for k in n:
        var x=(k+.5)*step-.5*l
        if k%2==0:
            # The bindings face both sides on the low, open settlement rail.
            if i in [0,1,6]:
                b.box(x,.61*h,0,.139,.036,.14,p[0])
                b.box(x,.78*h,0,.144,.034,.14,p[2])
            elif i==7:
                b.box(x,.39*h,0,.17,.047,.17,p[0])
                b.box(x,.77*h,0,.18,.032,.18,p[4])
            else:
                b.box(x,.62*h,0,.100,.032,.124,p[2])
                b.box(x,.294*h,0,.137,.060,.14,p[1])
        match i:
            0:
                b.box(x,.45*h,0,.117,.9*h,.127,p[1])
                b.box(x,.96*h,0,.146,.06,.146,p[2])
            1:
                b.beam(Vector3(x-.13,0,0),Vector3(x+.13,h,0),.073,p[1])
                b.beam(Vector3(x+.13,0,.026),Vector3(x-.13,h,.026),.059,p[2])
                b.box(x,.92*h,0,.15,.051,.15,p[3],45.)
            2:
                b.column(x,h*.44,0,.071,.058,.88*h,p[1],5)
                b.column(x,h*.95,0,.080,.023,.20*h,p[3],5)
            3,4,5:
                var height=h*(1.0 if k%2==0 else .83)
                b.box(x,height*.40,0,.074,height*.80,.078,p[0])
                b.column(x,height*.88,0,.073,.001,height*.38,p[2] if i!=5 else "8667a4",4)
            6:
                b.box(x,h*.50,0,.138,h,.118,p[1],0,6 if k%2 else -6)
                b.box(x,h*.75,0,.156,.056,.134,p[3])
            7:
                b.column(x,h*.415,0,.097,.076,.83*h,p[1],5)
                b.box(x,h*.86,0,.18,.062,.18,p[2])
                b.box(x,h*.97,0,.13,.048,.14,p[4],18.)

func stakes(b,l:float,h:float,t:int,p:Array):
    var n=maxi(3,roundi(l/.225))
    var step=l/n
    for k in n:
        var x=(k+.5)*step-l*.5
        var top=h*(.84+.045*sin(17.2*k+l*3.))
        b.box(x,top*.5,0,step*1.012,top,.157,["80523b","8f6347","754c33","a77149"][k%4])
        b.column(x,top+.087*h,0,step*.54,.004,.19*h,p[2] if t==3 else p[1],4)
    for y in [.18,.69]:
        b.box(0,y*h,.088,l,.063,.078,p[0])
    if t>=2:
        b.box(0,h*.37,-.090,l,.09,.080,p[2])
        b.box(0,h*.10,0,l,h*.20,.257,p[0])
    if t==3:
        b.box(0,h*.79,0,l,.075,.216,p[3])

func gallery(b,i:int,l:float,h:float,t:int,p:Array):
    var sylvan=i==1
    var n=maxi(2,roundi(l/.59))
    var step=l/n
    var base=[0.,.20,.36,.48][t] if sylvan else [0.,.27,.46,.58][t]
    b.box(0,base*h*.5,0,l,base*h,.18,p[0] if sylvan else p[1])
    b.box(0,.77*h,0,l,.069,.17,p[2])
    if t>=2:
        b.box(0,base*h,0,l,.063,.235,p[2])
        b.box(0,.856*h,0,l,.076,.204,p[3])
    if t==3:
        b.box(0,.92*h,0,l,.079,.26,p[3] if sylvan else p[4])
    for k in n:
        var x=(k+.5)*step-l*.5
        if sylvan:
            b.box(x,h*.46,0,.103,h*.94,.20,p[1],0,4 if k%2 else -4)
        else:
            b.column(x,h*.45,0,.126,.093,h*.9,p[1],6)
        for side in [-1,1]:
            b.beam(Vector3(x,h*(base-.08),.035),Vector3(x+side*step*.5,h*.76,.035),.064,p[1] if sylvan else p[0])
        b.box(x,.946*h,0,.16,.069,.21,p[2] if not sylvan else p[3])
        if t==3:
            b.column(x,h*1.046,0,.081,.013,h*.16,p[4],5)

func curtain(b,i:int,l:float,h:float,t:int,p:Array):
    var thick=[0.,.134,.171,.194][t]
    var tooth=i in [4,5]
    b.box(0,.402*h,0,l,.804*h,thick,p[1])
    b.box(0,.093*h,0,l,.186*h,thick+.064,p[0])
    b.box(0,.80*h,0,l,.078*h,thick+.043,p[2])
    if t>=2:
        b.box(0,.685*h,0,l,.092*h,thick+.046,p[3] if i==2 else p[0])
    if t==3:
        b.box(0,.605*h,0,l,.048*h,thick+.027,p[2])
    var n=maxi(3,roundi(l/(.36 if tooth else .31)))
    var step=l/n
    for k in n:
        var x=(k+.5)*step-l*.5
        if tooth:
            b.column(x,.941*h,0,.121,.009,h*(.31 if k%2==0 else .24),p[3] if i==4 else p[1],4)
        elif i==2:
            b.column(x,.908*h,0,.094,.069,.156*h,p[2],6)
        else:
            b.box(x,.909*h,0,step*.58,.164*h,thick,p[1])
        if t>=2 and k%3==1:
            b.box(x,.338*h,0,.115,.675*h,.276,p[1] if not tooth else p[0])
            b.box(x,.654*h,0,.154,.064,.292,p[2])
            if t==3:
                b.box(x,.455*h,.14,.061,.16*h,.018,p[4])
                b.box(x,.455*h,-.14,.061,.16*h,.018,p[4])
        if t==3 and i in [0,2,3]:
            b.box(x,.989*h,0,step*.61,.044,thick+.02,p[3] if i==2 else p[2])
