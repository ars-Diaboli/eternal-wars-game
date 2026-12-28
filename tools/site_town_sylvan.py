"""Sylvan town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bridge, drum, lancet, lantern, taper
from site_art import finish, m


def sylvan_town():
    """The last Elder Grove rises above root ramparts and the archers' galleries."""
    import numpy as np
    from site_groves import limb

    pick, rand = m.pick, m.rand
    bark = ("55473b", "675644", "625347", "4f4438", "705f4b")
    hewn = ("957857", "816344", "775d49", "ae936d")
    leaf = ("3e5a36", "4c673f", "627640", "778648", "41593e", "92884d")
    shrub = ("364a33", "556238", "3e5336", "5a633a")
    tiles = ("486365", "537074", "476769", "4b6560", "5a7470", "5a6967")
    amber = "bc7c3d"

    def wood(nodes, n=5, tint=None):
        with finish("Timber"):
            limb(nodes, tint or pick(bark), n)

    def foliage(x, y, z, radius, count, palette=leaf):
        """Broken, overlapping lobes. Keep the undersides shaded and the fringe ragged."""
        with finish("Earth"):
            phase = rand(0, tau)
            for i in range(count):
                t = phase+i*2.4
                a = radius*rand(.38, 1.11)
                u, v = cos(t), sin(t)
                centre = np.array([x+.56*a*u, y+.19*radius-.24*a+.098*radius*sin(6.7*i), z+.56*a*v])
                along = np.array([u, rand(-.67, .39), v])*a
                across = np.array([-v, 0, u])*radius*rand(.14, .29)
                tip = centre+along*.782
                base = centre-along*.68
                mid = centre+[0, a*.21, 0]
                tint = pick(palette)
                for side in (-1, 1):
                    edge = centre+across*side+along*.21*sin(i*7.42)*side
                    spur = edge+along*rand(.23, .79)-[0, a*.143, 0]
                    for p, q in ((base, edge), (edge, spur), (spur, tip)):
                        m.face([p, q, mid][::side], tint, rand(.77, 1.13))

    def banner(x, y, z, length):
        m.beam((x-.133, y, z), (x+.133, y, z), .025, m.oak)
        with finish("Timber"):
            def cloth(u, t):
                return x+u*.098+.032*t, y-length*t, z+.032*sin(7*t+u)
            for i in range(4):
                t, v = i/4, (i+1)/4
                for u in (-1, 1):
                    m.face([cloth(0,t), cloth(0,v), cloth(u,v), cloth(u,t)][::u], "c2b386")
            m.face([cloth(-1,1), cloth(0,1.19), cloth(1,1)], "c2b386")
            m.face([(x-.064, y-length*.435, z+.05), (x+.016, y-length*.831, z+.05),
                    (x+.074, y-length*.414, z+.05), (x, y-length*.142, z+.05)], "476046")

    # Cut the gorge terrace to the corners, keeping a notch below the gate.
    bank = [(.69, 1.94), (.81, 3.142), (1.846, 3.09), (3.09, 1.846),
            (3.144, -.782), (3.048, -1.856), (1.863, -3.109), (0, -3.144)]
    rim = bank+[(-x,z) for x,z in reversed(bank[:-1])]
    with finish("Earth"):
        for (x,z), (u,v) in zip(rim, rim[1:]+rim[:1]):
            a, b = (x,.147,z), (u,.147,v)
            if min(abs(x),abs(u)) == .69 and max(z,v) > 3:
                # The two forward banks skirt the cutaway for mounted visitors.
                m.face([a, b, (1.846 if x>0 else -1.846,.147,3.09)], "504933")
            else:
                if x == .81:
                    a = (.69,.147,1.94)
                elif u == -.81:
                    b = (-.69,.147,1.94)
                m.face([(0,.147,0), a, b], "504933")
                a, b = (x,.147,z), (u,.147,v)
            m.face([a, (x,-.52,z), (u,-.52,v), b], "4b4433")
    curtain_path = [(1.116,2.844), (1.854,2.551), (2.751,1.588),
                    (2.907,.482), (2.816,-.691), (2.726,-1.681),
                    (1.715,-2.712), (.65,-2.865)]
    curtain_path += [(-x,z) for x,z in reversed(curtain_path)]
    for i, (x,z) in enumerate(curtain_path):
        h = rand(.74, 1.127)-z*.104
        u, v = rand(-.144,.144), rand(-.132,.132)
        wood([(x,.034,z,.314), (x-u,.39,z-v,.159), (x+u,h,z+v,.111),
              (x+u*.5,h+.138,z+v,.045)], 7)
        for side in (-1, 1):
            wood([(x,.52,z,.144), (x+side*.153,.222,z,.103), (x+side*.326,.105,z+.115,.049)])
        if i:
            a,b,k = prev
            for sign in (-1,1):
                wood([(a,k*(.58+.21*sign),b,.069), ((a+x)*.5,(k+h)*.312,(b+z)*.5,.088),
                      (x,h*(.58-.21*sign),z,.084)])
            m.stone((x+a)*.5,.029,(z+b)*.5,.365,rand(.298,.557),pick(m.granite),n=5)
        prev = x,z,h
        foliage(x+u*.5,h+.084,z+v,.284 if z>2 else .371,9,shrub)
        foliage(x,.296,z,.323,6,shrub)

    # The living arch and its two flanking lanterns frame the approach from the south.
    for s in (-1, 1):
        wood([(1.142*s,.06,2.92,.293), (.889*s,.57,2.354,.163),
              (.788*s,.88,1.7,.155)], 7)
        wood([(.841*s,.056,1.672,.343), (.678*s,.706,1.644,.181),
              (.563*s,1.088,1.681,.183), (.267*s,1.337,1.674,.119),
              (-.098*s,1.458,1.701,.042)], 9)
        wood([(.831*s,.263,1.716,.108), (.865*s,.883,1.737,.084),
              (.612*s,1.29,1.721,.087), (.144*s,1.347,1.698,.049)])
        foliage(.622*s,1.338,1.641,.201,12,shrub)
        m.box(.568*s,.132,1.803,.061,.936,.076,m.post)
        lantern(.568*s,1.062,1.803,.082,"a3dba7")
        banner(.871*s, .906, 1.986, .472)
        for i in range(4):
            x = s*(.091+.125*i)
            m.box(x,.123,1.616,.088,1.017-.679*abs(x),.086,m.post)
            m.beam((x,.36,1.677),(x-s*.112,.609,1.677),.03,m.iron)
    for j in range(8):
        for s in (-1,1):
            m.box(s*.186+rand(-.048,.048),.086,1.805-j*.247,.347,
                  .103+.016*j,.231,pick(m.granite),.037)

    # A ribbed hollow trunk, buttress roots with pale rot and a canopy thriving only to the west.
    x,z = -.536,-1.347
    with finish("Earth"):
        m.strip((x,.062,z),(x,.73,z),"596047",[(0,1.389),(.332,1.214),(1,.793)],13,.124,.091)
    trunk = [(x,.152,z,.881), (x-.084,.792,z+.069,.65), (x+.141,1.521,z,.447),
             (x+.084,2.121,z-.182,.37), (x-.177,2.683,z-.037,.272),
             (x-.332,3.187,z+.081,.193), (x-.272,3.712,z,.11), (x-.613,4.075,z,.019)]
    wood(trunk, 13)
    for i in range(10):
        t = i*tau/10
        a, b = cos(t), sin(t)
        wood([(x+1.499*a,.134,z+1.397*b,.054), (x+1.122*a,.304,z+1.146*b,.153),
              (x+.722*a,.771,z+.747*b,.196), (x+.167+.354*a,1.607,z+.381*b,.144),
              (x+.084+.31*cos(t+.43),2.079,z-.185+.309*sin(t+.43),.093),
              (x-.176+.221*cos(t+.64),2.691,z+.213*sin(t+.64),.046)], 6,
             "857b68" if i%4==0 else pick(bark))
        foliage(x+.926*a,.573,z+.913*b,.253,5,shrub)
    for i in range(11):
        t = .16+i*tau/11
        a, b = cos(t), sin(t)
        dead = a>.139
        reach = rand(1.37,1.822)
        y = rand(2.518,3.211)+(.186 if dead else 0)
        start = trunk[3+i%2][:3]
        joint = x+.614*a, y-.261, z+.547*b
        elbow = x+1.141*a-.144*b, y+.082, z+.889*b+.144*a
        tip = x+reach*a, y+.127, z+reach*.778*b
        wood([(*start,.204), (*joint,.151), (*elbow,.089), (*tip,.045)], 6)
        for s in (-1,1):
            end = (tip[0]-.287*b*s, tip[1]+rand(.114,.351), tip[2]+.279*a*s)
            wood([(*elbow,.072), (*tip,.049), (*end,.029),
                  (end[0]+a*.172,end[1]+.183,end[2]+b*.184,.005)], 4)
            if dead:
                for j in (-1,1):
                    wood([(*end,.021), (end[0]+.109*j,end[1]+.094,end[2]-.137*j,.012),
                          (end[0]+.226*j,end[1]+rand(.141,.316),end[2]-.124*j,.004)],4)
            else:
                # Back-light the branch forks. Edge clusters are small
                # where the crown crosses the western watch roof.
                radius = .437 if end[2] < -2.35 else .246 if end[2] > -.71 else .359
                foliage(*end, radius, 15)
        if not dead:
            foliage(*elbow, .453 if b < 0 else .293, 18)
    for i in range(9):
        t = 2.4*i
        # Tall leaf fans alternate with compact sprays to let the
        # pale trunk show through a gap towards the southeast.
        r = (.43, .29, .492, .253, .337, .461, .401, .259, .376)[i]
        foliage(x-.354+.679*cos(t), rand(3.41,3.841), z+.566*sin(t), r, 18)
    # Paired timber props shore up the dying east limb.
    for s in (-1,1):
        m.beam((x+1.302,.526,z+s*.436),(x+.813,2.89,z+.137),.102,m.post)
        m.beam((x+.984,2.314,z+s*.12),(x+1.422,2.914,z+.217),.072,m.wood)
    for i in range(3):
        banner(x+.387*(i-1),2.069-abs(i-1)*.177,z+.507,.482)
    planks = len(m.faces)
    bridge((-2.125,1.344,-.048), (-.812,1.39,-.947))
    bridge((-.311,1.382,-.906), (1.517,1.345,-.937))

    # Soak the shared bridge timbers to the same cool brown as the platforms.
    for _, pigment, _ in m.faces[planks:]:
        pigment[:] = .42*pigment+.118*m.color("807262")

    def lookout(x, z, r, base, levels, rise):
        """Treetop platforms, flared struts, alternating light and dark lancets."""
        wood([(x,.124,z,r*.927), (x+.076,.53,z,r*.54), (x,base+.24,z,r*.44)], 8)
        with finish("Timber"):
            for j in range(levels):
                h = base+j*.637
                m.strip((x,h-.18,z), (x,h+.044,z), pick(hewn),
                        [(0,r*.526),(.797,r),(1,r)], 8, tau/16)
                m.rod((x,h+.03,z), (x,h+.624,z), r*.56, "544234",8)
                for i in range(8):
                    t = i*tau/8
                    a,b = sin(t),cos(t)
                    u,v = x+r*.846*a,z+r*.846*b
                    if i%2 == 0:
                        m.beam((x+r*.419*a,h-.33,z+r*.419*b), (u,h,z+.845*r*b),
                               .059, m.post)
                    m.box(u,h+.024,v,.047,.651,.047,m.timber)
                    lancet(x+r*.564*a,h+.084,z+r*.564*b,r*.292,.413,amber if i%3 else "87532e",t)
                    m.beam((u,h+.202,v),(x+r*.846*sin(t+tau/8),h+.202,z+r*.846*cos(t+tau/8)),
                           .031,m.post)
        y = base+levels*.637
        for j in range(4):
            t,v = j/4,(j+1)/4
            m.strip((x,y+t*rise,z),(x,y+v*rise,z),tiles[j],
                    [(0,r*(.11+1.104*(1-t)**1.965)),(1,r*(.063+1.07*(1-v)**1.965))],8,tau/16)
        m.strip((x,y-.024,z),(x,y+.015,z),m.char,[(0,r*1.163),(1,r*1.16)],8,tau/16)
        taper((x,y+rise-.062,z),(x,y+rise+.211,z),.059,.009,m.brass,5)

    def gabled_hall(x, z, length, base, high):
        """Canted verge boards over bowed slate courses and carved window braces."""
        w = length*.5
        h = base+(.923 if high else .727)
        rise = .642 if high else .426
        with finish("Timber"):
            m.box(x,base-.092,z,length+.086,.132,1.139,m.post)
            m.box(x,base,z,length,h-base,.794,"715645")
            for j in range(6):
                a = x-w+j*length/5
                m.box(a,base,z+.419,.06,h-base,.076,m.post)
                for s in (-1,1):
                    if j == 0 and s<0 or j == 5 and s>0:
                        continue
                    m.beam((a,h-.236,z+.418),(a+s*.156,h-.03,z+.418),.037,m.timber)
                if j<5:
                    lancet(a+length*.1,base+.156,z+.398,length*.123,h-base-.244,amber)
                    m.box(a+length*.1,base+.156,z+.414,.026,h-base-.312,.026,m.char)
            for s in (-1,1):
                a = x+s*w
                m.face([(a,h,z+.387*s), (a,h+rise+.049,z), (a,h,z-.387*s)], "6d5645")
                m.box(a,base,z,.086,h-base+rise+.09,.069,m.post)
                for k in (-1,1):
                    m.beam((a,base,z+k*.339),(a,h,z),.066,m.post)
                    lancet(a,base+.148,z+.173*k,.149,h-base-.261,amber,s*tau/4)
        width = w+.105
        for s in (-1,1):
            def slope(u,t,lift=0):
                return x+u*width, h+rise*(1-t)**1.48+.134*u**4+lift, z+s*.565*t
            for i in range(12):
                a,b = i/6-1,(i+1)/6-1
                for j in range(5):
                    t,v = j/5,(j+1)/5
                    p,q = slope(a,t),slope(a,v,.023)
                    u,k = slope(b,t),slope(b,v,.023)
                    tint = pick(tiles)
                    m.face([p,q,k,u][::s],tint)
                    m.face([q,slope(a,v),slope(b,v),k][::s],tint,.518)
                if s>0:
                    m.beam(slope(a,0),slope(b,0),.059,m.post)
            for d in (-1,1):
                for i in range(4):
                    m.beam(slope(d,i/4),slope(d,(i+1)/4),.058,m.timber)
                if s>0:
                    u,y,v = slope(d,0)
                    taper((u,y-.027,v),(u,y+.198,v),.036,.003,m.brass,5)

    # Wardens' watch and the high court on its eastern crag.
    lookout(-2.324,.286,.563,.699,3,.678)
    for i in range(11):
        t = i*tau/11
        m.stone(1.592+.919*cos(t),.037,-1.549+.524*sin(t),.429,rand(.998,1.472),
                pick(("666158","777063","615f54")),n=6)
    gabled_hall(1.589,-1.6,1.802,1.351,True)
    for x,z,h in ((.943,-.929,1.413),(2.435,-1.174,1.616)):
        lookout(x,z,.358,h,2,.579)
        banner(x,h+.126,z+.386,.482)
    for i in range(6):
        m.box(1.667,.126+i*.182,-.159-i*.146,.642,.268,.163,pick(m.granite))
    # The archers' long hall above its targets and the memory stones in the glade opposite.
    for i in range(6):
        x = .964+i*.31
        wood([(x,.023,1.236,.151), (x,.621,1.251,.09)],6)
        wood([(x,.107,.416,.176), (x,.587,.442,.127)],6)
    gabled_hall(1.739,.837,1.543,.603,False)
    for i in range(3):
        x = 1.318+i*.367
        for j,r in enumerate((.162,.134,.09,.04)):
            m.rod((x,.485,1.417+j*.018),(x,.485,1.439+j*.018),r,
                  (m.post,m.timber,m.bark,m.plank)[j],10)
    for i in range(7):
        a = i*tau/7
        x,z = -1.618+.561*cos(a),1.228+.556*sin(a)
        h = rand(.483,.779)
        m.strip((x,.071,z),(x-.079,h,z),"8c8a7b",[(0,.163),(.764,.128),(1,.073)],6,a,.113)
        m.rod((x-.017,.267,z+.112),(x-.064,h-.094,z+.109),.016,m.char,4)
    drum(-1.618,1.228,.149,.153,.245,"817867",9)
    lantern(-1.618,.277,1.228,.107,"8bbf92")

    # A trail of lichen and split gravel marks the edges of the root terrace.
    for i in range(21):
        t = i*2.4
        x,z = -.536+1.379*cos(t),-1.347+1.413*sin(t)
        m.rubble(x,.137,z,rand(.067,.193),rand(.095,.244),pick(("5b554d","6e6a56","888563")))
    for i in range(11):
        x,z = ((1.674+.763*cos(i),1.698+.282*sin(i)) if i<6
               else (-1.747+.743*cos(i),1.35+.767*sin(i)))
        foliage(x,.263,z,.252,7,shrub)

    # A fork of sun-bleached bark catches the light over the exposed wood.
    for a in (2.18, 3.04, 4.19):
        u, v = cos(a), sin(a)
        elbow = (-.752+.554*u, 3.32, -1.347+.433*v)
        end = (-.872+.839*u, 3.696, -1.347+.643*v)
        wood([(-.868, 3.187, -1.266, .097), (*elbow, .08), (*end, .016)], 5, "998464")
        wood([(*elbow, .053), (end[0]+.117*v, 3.613, end[2]-.176*u, .011)], 4, "8c7757")
