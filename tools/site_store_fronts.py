"""South-facing working fronts and sheltered deliveries. Units are map cells."""

from math import cos, sin, tau

import numpy as np

from site_art import (
    bark, barrel, beam, box, brass, coal, finish, iron, m, oak, pick, post, rand,
    rod, roof, rubble, strip, timber, wood,
)


def worn_steps(x, z, width, count):
    for i in range(count):
        y = .053*(count-i)
        joint = rand(-.16, .16)*width
        for side in (-1, 1):
            w = width/2 - joint*side
            box(x+joint+side*w/2, 0, z+.109*i, w-.004, y, .115, pick(m.granite), .046)
        for side in (-1, 1):
            with finish("Earth"):
                rubble(x+side*(width/2+.033), 0, z+.109*i, .048, rand(.044,.094), pick(m.moss))


def lifting_tackle(x, y, z, bottom):
    # Sheave below the projecting cathead. Return the line to the winch.
    for s in (-1, 1):
        beam((x+s*.061,y,-.106),(x+s*.061,y,z+.077),.054,wood)
        box(x+s*.061, y-.048, z+.031, .067, .092, .041, iron)
    rod((x-.043,y,z),(x+.043,y,z), .078, bark, 10)
    rod((x-.1,y,z),(x+.1,y,z), .024, brass)
    m.cords((x,y+.071,z),(x,y+.071,-.178),.014)
    for s in (-1, 1):
        m.cords((x,y,z+s*.068),(x,bottom+.056,z+s*.016),.012)
    rod((x-.047,bottom+.021,z),(x+.047,bottom+.021,z),.053,iron)


def grain_stage(eave, water):
    # The grain platform rises on low piers, with the old door now opening
    # onto a timber landing. Leave the sail disc and the race unobstructed.
    for x in (.12,.837):
        for z in (.055,.539):
            box(x,0,z,.167,.15,.142,pick(m.granite),.059)
        box(x,.071,.285,.097,.081,.692,bark)
    for j in range(7):
        box(.473,.149,.007+j*.098,.856,.043,.095,pick((timber,wood,post)),.013)
    worn_steps(.373,.672,.466,3)
    box(.777,.322,-.093,.134,.21,.066,post)
    box(.777,.35,-.054,.083,.157,.021,"d6974e")
    box(.777,.41,-.042,.118,.023,.021,timber)
    if water:
        # A grain hopper under the hoist. The miller can tip the open sack
        # from the landing straight into its splayed, iron-edged mouth.
        for s in (-1,1):
            for t in (-1,1):
                box(.618+s*.191,.19,.317+t*.17,.043,.366,.048,post)
            beam((.618+s*.191,.225,.153),(.618+s*.191,.51,.493),.036,wood)
        for j in range(4):
            u,v = cos(j*tau/4),sin(j*tau/4)
            def at(r, across, y):
                return .618+u*r-v*across,y,.317+v*r+u*across
            for i in range(3):
                a,b = .102+.041*i,.145+.041*i
                y=.31+i*.092
                quad=[at(a,-a,y),at(b,-b,y+.091),at(b,b,y+.091),at(a,a,y)]
                m.face(quad,pick((timber,wood,oak)))
                m.face(quad[::-1],post)
            beam(at(.225,-.234,.593),at(.225,.234,.593),.027,"50494a")
        box(.618,.449,.317,.35,.052,.35,"bb925b")
        for i in range(12):
            rubble(.618+rand(-.122,.122),.493,.317+rand(-.123,.123),.055,rand(.033,.087),
                   pick(("e2bf7e","d4ad63","c6995a")))
        with finish("Timber"):
            barrel(.17,.327,.115,.196)
        with finish("Weathered"):
            lifting_tackle(.621,eave+.027,.303,.671)
        beam((.708,.578,-.106),(.708,.88,.184),.048,wood)
    else:
        # Paired knees brace the hoist. The sack is gathered and slung
        # under the pulley, with a second smaller sack awaiting its turn.
        for x in (.292,.851):
            box(x,.186,.399,.064,.665,.069,bark)
            box(x,.214,.399,.078,.073,.082,iron)
            beam((x,.419,.38),(x,.788,.056),.06,wood)
            beam((x,.835,.48),(x,.835,-.131),.071,timber)
        box(.57,.806,.399,.693,.077,.081,post)
        lifting_tackle(.571,eave+.196,.545,.591)
        for x,y,z,r in ((.568,.292,.543,.124),(.151,.181,.264,.117),(.743,.193,.198,.145)):
            strip((x,y,z),(x+.018,y+.298,z),"bfa777",
                  [(0,r*.78),(.23,r),(.63,r*.9),(.866,r*.39),(1,r*.48)],10,rough=.068)
            rod((x+.018,y+.244,z),(x+.018,y+.277,z),r*.48,bark)
        for s in (-1,1):
            m.cords((.577,.598,.545),(.566+.11*s,.369,.545))
        barrel(.769,.79,.135)
        # Spare runner stone, with an iron eye and dressed radial grooves.
        rod((.076,.234,.529),(.076,.234,.604),.202,"908881",16)
        rod((.076,.234,.603),(.076,.234,.617),.046,coal)
        for t in range(9):
            a=t*tau/9
            beam((.076+.059*cos(a),.234+.059*sin(a),.604),
                 (.076+.193*cos(a+.2),.234+.193*sin(a+.2),.604),.014,"675e55")


def eastern_wing(resource, eave, tiles):
    """A full eastern bay at the rear. End every corbel and shingle north of z=0."""
    from site_village import lamp
    from site_gothic import creeper

    high = resource in ("gold","ore","mercury")
    y = eave+(.204 if high else -.122)
    # Stagger the roofs and use real end walls under their returns.
    roof(.891,-.511,1.072,.768,y,.324 if high else .221,tiles)
    for x in (.457,1.328):
        m.face([(x,y,-.838),(x,y+.314 if high else y+.219,-.51),(x,y,-.184)],"947e63")
        for s in (-1,1):
            beam((x,y,-.51+s*.351),(x,y+(.301 if high else .209),-.51),.054,post)
    for x in (.466,.924,1.304):
        box(x,0,-.498,.119,y,.627,bark)
        for z in (-.79,-.205):
            box(x,0,z,.15,.169,.142,pick(m.granite),.048)
            beam((x,y-.224,z),(x,y-.045,-.468),.056,timber)
    box(.871,y-.079,-.181,1.076,.089,.092,wood)
    if resource in ("lumber","sulfur"):
        # Slatted airing shed with bundled planks or sealed yellow kegs.
        box(.881,0,-.803,.906,y,.064,post)
        for j in range(5):
            box(1.354,.146+.082*j,-.512,.041,.061,.673,pick((wood,bark,timber)))
        if resource == "lumber":
            for j in range(6):
                box(.863,.075+.077*j,-.507,.767,.067,rand(.523,.668),pick((timber,oak,wood)))
        else:
            for x in (.664,1.102):
                barrel(x,-.391,.158)
    else:
        box(.876,0,-.518,.883,y,.614,"877970" if high else "a59081")
        for i in range(6):
            for j in range(2):
                box(.501+.151*i,.115*j,-.199,.153,.115,.112,pick(m.granite),.039)
        for x in (.679,1.109):
            box(x,.275,-.198,.214,y-.439,.051,coal)
            for i in (-1,0,1):
                box(x+.067*i,.257,-.157,.033,y-.412,.034,iron if high else timber)
            box(x,.236,-.177,.299,.058,.123,pick(m.limestone))
        for s in (-1,1):
            beam((1.352,.158,-.498+.273*s),(1.352,y-.053,-.498-.273*s),.051,timber)
    lamp(.775,.356,-.158,.089,.131)
    creeper(1.324,y-.042,-.157,.412)


def delivery_bay(resource, eave, tiles, fortified):
    from site_village import door

    # Extend a cross gable towards the street over the delivery doors.
    # Its ridge dies into the main roof rather than stopping at the eaves.
    front = .412 if fortified else .296
    h = max(.795,eave-.035)
    width = .721
    box(-.052,0,(front-.194)/2,width,h,front+.194,"948977" if fortified else "9e865f")
    for s in (-1,1):
        x = -.052+s*width/2
        for i in range(4):
            box(x,.077*i,front-.224,.091,.076,.534,pick(m.granite),.022)
        box(x,.203,front,.079,h-.195,.084,post)
        beam((x,.251,front),(x,h-.04,-.131),.054,wood)
        beam((x,h,front+.043),(-.052,h+.385,front+.043),.067,post)
    m.face([(-.41,h,front),(.309,h,front),(-.052,h+.389,front)],"a28d72")
    for i in range(-3,4):
        box(-.052+.083*i,h-.01,front+.013,.08,.374-.086*abs(i),.041,pick((timber,post,wood)))
    start = len(m.faces)
    roof(0,0,front+.605,.862,h,.395,tiles)
    for i in range(start,len(m.faces)):
        polygon,tint,pigment=m.faces[i]
        x,y,z=np.asarray(polygon).T
        m.faces[i]=(np.column_stack((z-.052,y,(front-.316)/2-x)),tint,pigment)
    door(-.052,front,.22,.441)
    box(-.052,h-.077,front+.033,.813,.086,.093,bark)
    for x in (-.339,.234):
        beam((x,h-.29,front+.049),(x,h-.034,front+.197),.045,wood)
    # Set the lintel back into a boarded canopy, mortised into the brackets.
    if fortified:
        # A fanlight in the gable catches the warm glow from the counting room.
        rod((-.052,h+.118,front),(-.052,h+.118,front+.049),.114,iron,10)
        with finish("Glow"):
            rod((-.052,h+.118,front+.043),(-.052,h+.118,front+.052),.084,"d99553",10)
        for i in range(4):
            u,v = .085*cos(i*tau/8),.085*sin(i*tau/8)
            beam((-.052-u,h+.118-v,front+.053),(-.052+u,h+.118+v,front+.053),.019,iron)
    for j in range(8):
        x = -.399+.1*j
        z = front+rand(.223,.247)
        m.shingle((x,h+.014,front),(x,h-.068,z),.099,pick(tiles))
    box(-.052,h-.132,front+.203,.826,.05,.058,post)
    worn_steps(-.052,.782,.595,2)
    box(-.052,0,.524,.787,.094,.418,"756555")
    for j in range(6):
        box(-.052,.091,.349+j*.072,.814,.037,.07,pick((wood,timber,post)))
    if resource == "lumber":
        # Lengthwise scuffing on the sill where heavy boards slide off the cart.
        for j in range(8):
            x = -.404+.101*j
            drop = .014 if j in (2,3,4) else .005
            box(x,.086,.748,.098,.047-drop,.041,"84654b",.065)
            if j in (2,3,4):
                beam((x,.119,.769),(x-.029,.129,.538),.012,"bc9363")
        for x in (-.41,.295):
            box(x,.066,.759,.044,.069,.038,iron)
    if resource in ("lumber","ore"):
        barrel(.264,.573,.105,.128)
        for x in (-.43,-.337):
            beam((x,.054,.814),(x,.442,.34),.049,oak)
    elif fortified:
        for s in (-1,1):
            x = -.052+s*.346
            box(x,.092,.691,.104,.487,.117,pick(m.granite),.049)
            rod((x,.544,.691),(x,.598,.691),.088,brass)
            strip((x,.592,.691),(x,.74,.691),iron,[(0,.062),(.35,.076),(1,.007)],6)
            m.cords((x,.478,.691),(x,.374,.563),.018)
            m.cords((x,.374,.563),(x,.478,front),.018)
    else:
        barrel(-.309,.563,.126,.128)
        barrel(.265,.594,.095,.128)
