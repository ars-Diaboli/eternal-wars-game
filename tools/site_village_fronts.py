"""Occupied forecourts. Keep the point of service facing the south edge."""

from math import cos, sin, tau

from site_art import (
    arch, bark, barrel, beam, box, brass, coal, face, finish, iron, m, oak, pick,
    post, rand, rod, roof, stone, strip, table, timber, wood,
)


def landing(x, width=.78, depth=.87):
    """Splayed steps with individual worn nosings and tiny gaps between slabs."""
    for i in range(3):
        box(x, .05*i, (depth-.104*i)/2, width-.056*i, .055, depth-.104*i, pick(m.granite), .018)


def boards(x, width=.72, depth=.81):
    for side in (-1, 1):
        box(x+side*width*.38, .013, depth*.45, .087, .13, depth, bark)
    for i in range(8):
        box(x, .114, depth*(i+.33)/8, width+rand(-.03,.026), rand(.046,.06), depth*.119,
            pick((wood, timber, post)))


def lantern(x, y, z):
    """Wrought lantern with protected horn panes."""
    with finish("Glow"):
        rod((x,y-.08,z), (x,y+.08,z), .066, "ffb755", 6)
    for s in (-1,1):
        rod((x+s*.059,y-.088,z), (x+s*.059,y+.088,z), .011, iron, 5)
    rod((x,y-.094,z), (x,y-.076,z), .077, iron, 6)
    strip((x,y+.074,z), (x,y+.165,z), iron, [(0,.083),(.28,.088),(1,.018)], 6)


def exchange():
    # A repaired linen sunshade, furled further on the right so the
    # exchange counter peeks through the gap between the two vaults.
    landing(0,.91)
    for s in (-1,1):
        x = .405*s
        strip((x,.066,.551), (x,.941,.551), "817064",
              [(0,.093),(.22,.085),(.27,.05),(.88,.057),(1,.101)], 7)
        beam((x,.679,.554),(x,.938,.313),.047,timber)
        beam((x,.964,-.018),(x,.897,.578),.039,post)
    def awning(x, t, lift=0):
        edge=.478-.086*x
        return (x, 1.141-.121*t-(.065+.017*sin(24*x))*sin(t*tau/2)
                -.044*t*(1-(x/.474)**2)+lift, -.023+edge*t)
    # The roller spans two wall brackets beyond the round clerestory.
    for s in (-1, 1):
        beam((s*.401, .875, -.121), (s*.401, 1.137, -.023), .049, post)
    rod((-.489, 1.128, -.023), (.489, 1.128, -.023), .028, oak, 7)
    with finish("Timber"):
        for i in range(12):
            x = (i-6)*.079
            dye = ("7f4e3a","b59966","d1b27a","c4a570","b7915f","714633")[i%6]
            for j in range(5):
                t,u = j/5,(j+1)/5
                face([awning(x,t),awning(x,u),awning(x+.079,u),awning(x+.079,t)],dye,
                     .96-.045*j)
            p,q = awning(x,1),awning(x+.079,1)
            face([p,(x+.031,.793+.024*sin(i*3),p[2]+.021),q],dye,.73)
        # Diagonal patch with overcast stitches.
        for j in range(4):
            t=.27+.107*j
            x=-.277+.108*t
            face([awning(x,t,.012),awning(x+.012,t+.107,.012),
                  awning(x+.19,t+.107,.012),awning(x+.178,t,.012)],"775648")
            for edge in (x,x+.178):
                beam(awning(edge-.015,t,.021),awning(edge+.02,t+.057,.021),.012,oak)
        beam(awning(-.47,1),awning(.47,1),.033,post)
        for s in (-1,1):
            beam(awning(.456*s,1),(.41*s,.949,.588),.024,timber)
    box(0,.138,.511,.665,.281,.279,post)
    box(0,.411,.531,.735,.057,.342,oak)
    box(0,.467,.54,.69,.018,.261,"35282b")
    for i in range(3):
        x = .221*(i-1)
        box(x,.483,.54,.186,.035,.186,brass)
        box(x,.518,.54,.162,.015,.154,"592437")
        strip((x,.53,.54),(x,.62,.54),pick(("b4a880","54877d","914442")),[(0,.054),(.5,.074),(1,.031)],6)


def siege_bench():
    # A scorpion under assembly, with forged pivots, a ratchet and sinew bundles.
    boards(0,.948)
    for s in (-1,1):
        box(s*.317,.151,.407,.084,.359,.73,bark)
        beam((s*.277,.174,.67),(-s*.244,.512,.67),.069,timber)
        box(0,.508,.419+s*.184,.853,.093,.092,timber)
        x = .337*s
        rod((x,.514,.603),(x,.878,.603),.08,"ad9264",9)
        for y in (.525,.769):
            rod((x,y,.603),(x,y+.055,.603),.103,iron,9)
        beam((x,.711,.603),(.475*s,.69,.122),.066,oak)
        rod((.475*s,.69,.122),(0,.642,.026),.019,"a08b71",5)
        box(s*.09,.604,.396,.061,.092,.872,wood)
        beam((s*.153,.761,.612),(x,.762,.611),.059,iron)
    rod((0,.681,.083),(0,.685,.796),.021,oak)
    strip((0,.686,.739),(0,.688,.928),iron,[(0,.045),(.22,.065),(1,.002)],4)
    rod((-.182,.643,.044),(.182,.643,.044),.064,iron,9)
    for i in range(4):
        z=.121+.082*i
        rod((-.441,.159,z),(-.21,.159,z+.106),.023,wood,5)


def barbican():
    """Forward gatehouse and lifted oak grille between the drums."""
    from site_village import door
    for s in (-1,1):
        x=.431*s
        box(x,.03,.254,.198,1.008,.819,"655f56")
        for i in range(7):
            box(x,.145*i,.676,.246 if i%2 else .209,.147,.179,pick(m.granite),.049)
        beam((x,.04,.816),(x,.671,.735),.156,pick(m.granite),1.6)
        for z in (.068,.383,.63):
            box(x,1.104,z,.184,.213,.184,pick(m.granite),.03)
    door(0,.574,.315,.501)
    box(0,.832,.242,1.023,.211,.926,"786f63")
    # The low court drains through stone-lined gutters on each side.
    box(0,1.016,.26,1.094,.101,.97,"514a42")
    for j in range(5):
        for i in range(3):
            box((i-1)*.201,1.109,.007+j*.139,.198,.033,.135,
                pick(("69665f","655f58","827c70")), .032)
    for s in (-1,1):
        box(.369*s,1.117,.343,.084,.013,.789,"374038")
        for j in range(5):
            box(.437*s,1.114,.062+j*.144,.072,.054,.139,pick(m.granite))
        box(.369*s,.941,.814,.116,.092,.211,"756f60")
        box(.369*s,.987,.851,.065,.051,.157,"39362c")
        box(.373*s,.657,.819,.103,.293,.051,"555447")
    for j in range(6):
        box((j-2.5)*.167,1.114,.683,.161,.048,.174,pick(m.granite),.037)
    for j in range(4):
        x = (j-1.5)*.291
        box(x,1.115,.681,.157,.186,.149,pick(m.granite),.041)
        beam((x,.798,.638),(x,1.044,.762),.086,pick(m.granite))
    arch(0,.516,.704,.342,12,m.granite,.088)
    for i in range(-3,4):
        x=i*.083
        strip((x,.361,.668),(x,.524+(.31**2-x*x)**.5,.668),iron,
              [(0,.003),(.145,.033),(1,.033)],4)
    box(0,.531,.679,.622,.045,.045,iron)
    for i in range(6):
        box(.076*(i-2.5),.041,.786,.074,.071,.296,pick((post,timber,wood)))


def farrier():
    """A working shoeing bay. Anvil and tongs under a red-tiled lean-to."""
    x=.433
    boards(x,.842)
    roof(x,.275,.903,.865,.813,.235,("7a4734","844932","995038","6e3d30"),lean=True)
    for s in (-1,1):
        u=x+s*.358
        box(u,.05,.591,.073,.761,.074,post)
        beam((u,.506,.59),(u,.953,.218),.058,wood)
        beam((u,.621,.597),(u-s*.197,.815,.597),.055,timber)
        for y in (.399,.532):
            box(u,y,.248,.055,.063,.732,wood)
    beam((x-.437,.789,.595),(x+.437,.789,.595),.086,timber)
    rod((x,.141,.466),(x,.438,.466),.158,bark,10)
    rod((x,.339,.466),(x,.384,.466),.17,iron,10)
    strip((x,.414,.466),(x,.599,.466),iron,
          [(0,.192),(.15,.168),(.41,.107),(.78,.204),(1,.209)],4,tau/8,aspect=.67)
    strip((x+.087,.555,.466),(x+.281,.559,.466),iron,[(0,.055),(.65,.038),(1,.013)],7)
    for i in range(3):
        u=.15+i*.104
        beam((u,.181,.318),(u+.037,.677,.046),.028,wood)
        box(u+.037,.636,.046,.09,.055,.049,iron)
    barrel(.673,.159,.119,.162)


def smuggler():
    """Asymmetric board-and-batten shelter built over a stolen consignment."""
    boards(.461)
    for s in (-1,1):
        x=.453+s*.346
        box(x,.078,.658,.073,.753,.077,post)
        beam((x,.503,.657),(x,.801,.367),.055,bark)
        beam((x,.815,.733),(x,.824,-.169),.064,wood)
    for i in range(8):
        x=.061+.112*i
        beam((x,.893,-.141),(x+.015,.758,.721+rand(-.089,.046)),
             .044,pick((timber,bark,wood,post)),2.49)
    for j in range(5):
        box(.816,.172+.112*j,.292,.039,.103,.779,pick((bark,timber,post)))
    beam((.84,.177,-.081),(.84,.715,.642),.046,wood)
    m.crate(.308,.507,.349,.314,"gold",y=.174)
    barrel(.623,.163,.164,.159)
    for s in (-1,1):
        box(.492+.163*s,.696,.689,.318,.053,.045,bark)
    lantern(.684,.578,.706)


def survey(deep):
    """A timber porch shading the chart desk, or a mine descent with a winch."""
    x=.454
    if not deep:
        boards(x,.849)
        for s in (-1,1):
            box(x+.327*s,.131,.323,.064,.412,.07,post)
            box(x+.327*s,.51,.166,.064,.062,.409,wood)
        # Leave the steps clear to the right. Cover only the desk's rear
        # rollers so that its compass rose is still readable from above.
        for side in (-1,1):
            u = -.492+side*.394
            box(u,0,.341,.109,.18,.117,pick(m.granite),.037)
            box(u,.162,.341,.071,.472,.073,post)
            beam((u,.407,.341),(u-side*.189,.636,.341),.041,wood)
            beam((u,.761,-.015),(u,.625,.368),.059,oak)
            box(u,.057,.534,.069,.205,.384,bark,.025)
        beam((-.932,.617,.342),(-.052,.617,.342),.063,wood)
        for i in range(9):
            u = -.883+.098*i
            beam((u,.788,-.018),(u,.654,.299+rand(-.021,.021)),.038,
                 pick(("494e57", "555b62", "5f5954")),2.56)
        for i in range(5):
            box(x+.035,.015,.79+.041*i,.44+.012*i,.138-.025*i,.049,pick(m.granite),.03)
        lantern(.761,.398,.389)
        return
    box(x,.045,.379,.735,.07,.852,coal)
    for s in (-1,1):
        u = x+.344*s
        for j in range(4):
            box(u,.111+.097*j,.347,.123,.096,.831,pick(m.granite),.033)
        box(u,.356,.418,.087,.676,.101,bark)
        beam((u,.352,.068),(u,.968,.42),.074,timber)
        beam((u,.387,.741),(u,.827,.42),.063,wood)
    for i in range(5):
        box(x,.113,.054+.143*i,.612,.358-.063*i,.147,pick(m.granite),.023)
    rod((.011,.955,.424),(.879,.955,.424),.043,iron)
    rod((.303,.955,.424),(.626,.955,.424),.097,wood,11)
    for j in range(7):
        a=.367+.028*j
        rod((a,.955,.424),(a+.024,.955,.424),.114,"9b8256",10)
    rod((.466,.963,.533),(.466,.417,.533),.018,"9b8256")
    lantern(.143,.647,.601)
    beam((.143,.813,.601),(.118,.819,.408),.028,iron)


def reading_porch():
    landing(0,.944)
    for s in (-1,1):
        for z in (.134,.532):
            x=.347*s
            strip((x,.128,z),(x,.771,z),"b7a792",[(0,.089),(.14,.081),(.19,.049),(.88,.054),(1,.104)],7)
        beam((x,.735,-.163),(x,.735,.68),.077,post)
        beam((x,.732,.559),(0,1.008,.559),.069,pick(m.granite))
        for j in range(4):
            mid=.614-.222*j
            # Interrupted courses stop the porch from reading as a flat slab.
            for k in range(3):
                def tile(t):
                    return (s*.481*t,1.031-.315*t+.013*k,mid+.019*s*(k%2))
                beam(tile(k/3),tile((k+1)/3+.034),.043,
                     pick(("3b4e63","596978","435969","485b6f")),5.24)
        beam((0,1.034,.747),(s*.487,.708,.747),.061,post)
    rod((0,1.037,-.183),(0,1.037,.734),.038,post,6)
    # The oak leaves sit inside this wall, at the outer end of the arcade.
    box(0,.14,.479,.717,.6,.073,"796d60")
    for s in (-1,1):
        beam((s*.312,.171,.421),(s*.312,.163,-.142),.063,post)
        lantern(s*.38,.445,.681)
    box(0,.771,.551,.242,.112,.156,"a39277",.022)
    rod((0,.859,.644),(0,.859,.688),.101,iron,10)
    rod((0,.859,.687),(0,.859,.697),.074,brass,10)


def training_post():
    """Armoured practice target on a braced, raised fighting stage."""
    x,z = -.367,.497
    boards(x,.454,.788)
    box(x,.121,z,.122,.947,.113,post)
    for s in (-1,1):
        box(x,.145,z+s*.195,.614,.072,.089,timber)
        beam((x+s*.248,.177,z+s*.194),(x,.479,z),.061,wood)
    beam((x-.262,.716,z),(x+.256,.716,z),.082,wood)
    strip((x,.374,z),(x,.811,z),"846037",[(0,.111),(.31,.091),(.82,.173),(1,.125)],9)
    strip((x,.789,z),(x,1.089,z),iron,[(0,.126),(.43,.132),(.44,.16),(.61,.126),(.93,.068),(1,.026)],10)
    rod((x-.192,.683,z+.033),(x-.192,.683,z+.149),.175,wood,12)
    rod((x-.192,.683,z+.146),(x-.192,.683,z+.164),.152,"89352c",12)
    rod((x-.192,.683,z+.163),(x-.192,.683,z+.227),.064,brass,9)
    beam((x+.201,.522,z+.032),(x+.201,1.141,z+.032),.048,timber)
    box(x+.201,.839,z+.032,.206,.051,.056,oak)


def herb_shed(seer):
    """Drying loft with tied herb bunches or a slate porch with hanging lanterns."""
    boards(.442,.786)
    for s in (-1,1):
        x=.431+s*.329
        for z in (.059,.564):
            beam((x+.028*s,.066,z+.016),(x,.748,z),.06,post)
            beam((x,.479,z),(x-s*.194,.71,z),.043,timber)
        beam((x,.717,-.14),(x,.717,.731),.071,bark)
    beam((.034,.689,.583),(.833,.689,.583),.072,wood)
    if seer:
        roof(.437,.267,.858,.846,.737,.377,("4b4856","625964","565366"),lean=True)
        for s in (-1,1):
            x=.431+s*.223
            lantern(x,.546,.613)
            box(x,.189,.353,.054,.224,.438,timber)
            box(x,.414,.36,.158,.037,.458,wood)
        barrel(.468,.102,.127,.171)
    else:
        for i in range(11):
            a=.038+i*.078
            beam((a,.881,-.155),(a+.009,.716,.703+rand(-.039,.061)),.042,
                 pick((bark,post,timber)),1.78)
        for i in range(4):
            x=.214+.139*i
            rod((x,.697,.616),(x,.556,.616),.014,"c19662",5)
            with finish("Earth"):
                for j in range(6):
                    a=j*tau/6
                    strip((x,.593,.616),(x+.057*cos(a),rand(.354,.484),.616+.056*sin(a)),
                          pick(("716434","827849","5a5532","615239")),
                          [(0,.011),(.72,.04),(1,.028)],5)
            rod((x,.543,.616),(x,.559,.616),.047,timber,7)
        table(.465,.269,.572,.332,.31)
        barrel(.644,.509,.128,.145)


def makeshift_shelter():
    """A patched extension, low over salvaged bedding and a pair of trunks."""
    x=.432
    with finish("Earth"):
        strip((x,.002,.434),(x,.069,.434),"685748",[(0,.469),(1,.413)],13,rough=.052)
    for s in (-1,1):
        u=x+s*.363
        rod((u,.036,.68),(u,.656+s*.086,.671),.031,post,6)
        rod((u,.634+s*.086,.678),(u+s*.088,.057,.877),.012,"b59871",5)
        rod((u+s*.088,0,.877),(u+s*.104,.119,.893),.023,wood,6)
        # The edge ropes follow the sagging cloth to the ridge socket.
        rod((u,.626+s*.086,.671),(u,.682+s*.086,.671),.026,wood,6)
    def tarp(u,v):
        ripple=.021*cos(u*21+.7*v)*sin(tau*v*.5)
        return x+.364*u*(.053+v*.947), 1.051-.425*v-.114*sin(v*tau*.5)+.086*v*u+ripple-.112*(1-u*u)*v, v*.798-.127
    beam((x, .038, -.127), (x, 1.057, -.127), .046, post)
    for s in (-1, 1):
        for j in range(7):
            rod(tarp(s, j/7), tarp(s, (j+1)/7), .016, "74583d", 5)
    for i in range(10):
        for j in range(7):
            a,b,c,d=i/5-1,(i+1)/5-1,j/7,(j+1)/7
            piece=[tarp(a,c),tarp(a,d),tarp(b,d),tarp(b,c)]
            face(piece,"775345" if 2<i<6 and j>4 else "9e865d",rand(.91,1.073))
            face(piece[::-1],"544135")
    barrel(.695,.367,.145,.05)
    for i in range(2):
        a,b=.174+.131*i,.447-.122*i
        c=.077+.193*i
        box(a,c,b,.273,.186,.356,wood,.025)
        for s in (-1,1):
            box(a+.092*s,c,b,.038,.203,.379,iron)
    for j in range(2):
        x=.468+.112*j
        rod((x,.169,.747),(x+.022,.166,.389),.086,"8e7155",9)
        rod((x,.169,.659),(x,.169,.632),.094,post,9)
