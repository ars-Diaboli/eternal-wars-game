"""Fitted vests, shoulder drapes and jewellery in the mounted bind pose."""
from math import cos, exp, pi, sin, tau

import numpy as np

from menagerie import boss, sunburst
from roster.sylvan_detail import cord
from roster.workshop import compass
from skin import CLOTH, IVORY, METAL, SIDES, X, Y, Z, colour, v
from wings import sample


GOWNS = ('priest','royal','frost','spirit','steel','druid','warlock','veil','djinn')
SILVER = 'd1e4f4'


def settle_folds(m,points,start,cut,side,shape):
    """Turn the shoulder into a set of hanging folds once the cloth is fitted.

    The roll of each fold is deeper than the narrow valley on its upper
    side. Let the folds fan out away from the pin, then turn down the back.
    The turned edge and contrasting band stay flat for the embroidery.
    """
    rows,cols = shape
    t,u = np.mgrid[0:1:rows*1j,0:1:cols*1j]
    along = np.sin(np.pi*u)
    span = .74 if cut in ('priest','leaf','druid','steel','warlock') else .86
    fullness = {'leaf':.020,'steel':.018,'priest':.016,'druid':.017,
                'veil':.015,'spirit':.008,'warlock':.011,'frost':.009}[cut]
    cloth = points.reshape(rows,cols,3)
    normal = side*np.cross(np.gradient(cloth,axis=1),np.gradient(cloth,axis=0))
    normal /= np.maximum(1e-8,np.linalg.norm(normal,axis=2,keepdims=True))
    # Carry the folds across the curve of the arm without pinching the
    # valleys into the cloth where it touches the sleeve.
    outward = np.stack((.71*np.cos(np.pi*u),.88*(1-t*t),side*along),axis=2)
    outward /= np.maximum(.25,np.linalg.norm(outward,axis=2,keepdims=True))
    direction = .68*outward+.32*normal
    ease = np.sin(np.pi*np.minimum(1,t/span))**.73
    fan = .83*along+.17*np.sin(np.pi*u)**.35
    # Cloth fans from the brooch towards the supporting shoulder. The
    # raised arm on the far side draws its ridge higher and tighter.
    tension = np.exp(-((u-.28)/.23)**2)
    run = (t/span+.059*np.sin(8*u+.3*side)+.031*np.cos(13*u+side*t)
           -.124*tension*(1+.29*side))
    roll = np.zeros_like(u)
    shadow = np.zeros_like(u)
    for location,spread,weight in ((.22,.13,.68),(.55,.141,1.),(.805,.129,1.04)):
        ridge = (run-location-.052*np.sin(12*u+location*10+side*.37))/spread
        top = np.exp(-ridge**2)
        trough = np.exp(-((ridge+.93)*1.75)**2)
        roll += weight*(top-.22*trough)
        shadow += weight*(.32*top-.61*trough)
    # The tucked fabric makes short, fine folds which disappear before
    # the centre of the shoulder. Keep the gold edging on the base curve.
    pinch = np.exp(-((u-.137)/.117)**2)
    pleat = np.sin(33*run+4*u+.7*side)
    roll += .43*pinch*pleat
    shadow += .19*pinch*pleat
    depth = fullness*fan*ease*roll
    cloth += direction*depth[:,:,None]
    cloth[:,:,1] -= .37*depth*along
    washed = np.clip(1+ease*shadow*(.42+.58*along),.47,1.3)
    end = start+rows*cols
    m.colours[start:end] = list(np.asarray(m.colours[start:end])*washed.reshape(-1,1))


def fit_drape(m,seat,cut):
    """Fit the embroidered cloth on the actual upper sleeves and pauldrons.

    The shoulder seam does not land at the same place on the raised arm.
    Find support planes of the dressed arm and push the cloth and its cords
    together along rays from the rib cage, leaving room for the turned hem.
    """
    panels = getattr(m,'_shoulder_cloth',())
    if not panels:
        return
    for s,start,stitch,end,shape in panels:
        arm = 'UpperArm_'+('R' if s>0 else 'L')+'_hero'
        bone = next(i for i,joint in enumerate(m.joints) if joint[0]==arm)
        pivot = m.joints[bone][2]
        # Ignore the cuff and elbow. Their hanging fabric is outside the
        # pattern and would pull the cape down the arm.
        upper = np.asarray([point for point,b in zip(m.xyz[end:],m.bones[end:])
                            if b[0]==bone and point[1]>seat[1]+.149])
        if not len(upper):
            continue
        upper -= pivot
        cloud = np.asarray(m.xyz[start:end])-pivot
        # Rays spread from the clavicle. The lower part of the mantle
        # travels out to the side, following the slope of the upper arm.
        rays = cloud.copy()
        rays[:,0] *= .83
        rays[:,1] = np.maximum(.003,rays[:,1]+.039)
        rays[:,2] = s*np.maximum(.024,.043+s*rays[:,2])
        rays /= np.linalg.norm(rays,axis=1)[:,None]
        i = np.arange(93)
        h = (2*i+1)/len(i)-1
        r = np.sqrt(1-h*h)
        planes = np.array([r*np.cos(i*2.39996),h,r*np.sin(i*2.39996)])
        support = np.max(upper@planes,axis=0)
        # Smooth the edge of contact over a few millimetres. Retain the
        # smaller folds on top of the eased fabric.
        margin = .009 if cut in ('leaf','veil') else .007
        for i in range(0,len(cloud),512):
            pts = cloud[i:i+512]
            ray = rays[i:i+512]
            dist = support+margin-pts@planes
            denom = ray@planes
            travel = np.min(dist/np.maximum(.15,denom),axis=1)
            weight = np.clip((s*pts[:,2]+.086)/.048,0,1)
            move = np.logaddexp(0.,travel/.004)*.004*weight
            pts += move[:,None]*ray
        settle_folds(m,cloud[:stitch-start],start,cut,s,shape)
        # Leave the embroidery just proud of the cloth, even where an
        # entire row of stitches crosses the tightest part of the fold.
        border = cloud[stitch-start:]
        border += .00135*rays[stitch-start:]
        m.xyz[start:end] = list(pivot+cloud)
    del m._shoulder_cloth


def embroidery(m,j,tint,path,r=.0015,steps=2):
    cord(m,j,tint,path,r,METAL,6,steps)


def lace(m,j,skirt,s):
    """Draw the mourning veil over the back half of the gown.

    Open eyelets reveal the dark silk beneath without adding a sorted
    transparent material. The lighter doubled selvage follows the knee.
    """
    def at(t,u):
        drop = t*(.97-.16*u+.064*sin(13*u+.8)-.052*cos(17*u))
        along = .068+.535*u+.066*sin(3.2*t)-.18*t*t*u
        p = skirt(drop,along)
        edge = sin(tau*.5*u)
        flutter = (.011*sin(24*u+3*t)+.006*cos(43*u-7*t))*edge*t
        return p+v(-.015,.009+.003*cos(17*u+t),s*(.012+.023*t+flutter))
    n = 64
    vertices = {}
    def knot(row,col):
        if (row,col) in vertices:
            return vertices[row,col]
        t,u = row/80,col/n
        weave = sin(29*u+6*t)+.44*sin(47*u-2*t)
        border = min(u,1-u,1-t)
        tint = 'd4c7bd' if border<.018 else 'a7a1ad'
        dye = .59+.21*weave+.15*cos(9*u+3*t)
        # A pearl thread runs around the small eyelets in a diamond lattice.
        pitch = cos(tau*(col+.5)/8)*cos(tau*(row+.5)/16)
        dye += .39*exp(-((pitch+.27)/.19)**2)
        if border<.11:
            dye += .34*max(0.,cos(15*tau*u+18*t))**4
        i = m.point(j,at(t,u),colour(tint)*max(.31,dye),CLOTH)
        vertices[row,col] = i
        return i
    for row in range(1,81):
        for col in range(1,n+1):
            # Only emit knots used by the faces around each opening.
            a = (col+4*((row//8)%2))%8
            b = row%8
            if 3<col<n-3 and 9<row<77 and abs(a-4)+abs(b-4)<2:
                continue
            i,h,k,l = knot(row-1,col-1),knot(row-1,col),knot(row,col),knot(row,col-1)
            faces = [(i,h,k),(i,k,l)]
            m.tris.extend([face[::-1] for face in faces] if s>0 else faces)
    for u in (.045,.955):
        cord(m,j,'e0d1bf',[at(t,u+.019*cos(53*t))+.002*s*Z
                           for t in np.linspace(.035,.98,73)],.0016,CLOTH,6,1)
    cord(m,j,'e3d8d2',[at(1,u) for u in np.linspace(0,1,n+1)],.0021,CLOTH,6,1)


def setting(m,j,q,edge,stone,radius,pear=False):
    """Oval cabochon and embossed scalloped surround."""
    stretch = 1.26 if pear else 1
    for row,(t,r,tint,wave) in enumerate((
        (-.53,.81,'42251c',0),(-.21,.97,'79532f',.053),
        (.0,1.0,edge,.077),(.072,.935,edge,.044),(.124,.90,IVORY,.032),
        (.105,.79,'68472a',0),(.163,.714,edge,0),(.248,.66,IVORY,0),
        (.192,.613,'392321',0),(.263,.596,stone,0),(.391,.52,stone,0),
        (.483,.393,stone,0),(.532,.2,stone,0),(.54,.014,stone,0))):
        for i in range(32):
            a = i*tau/32
            relief = wave*cos(8*a)
            point = q+radius*(X*(t+relief*.72)+(r+relief)*(stretch*Y*cos(a)+Z*sin(a)))
            pigment = colour(tint)
            if row>=9:
                light = (.48+.39*sin(a+.6))*(.5+.54*r)
                pigment = pigment*(.56+light)+.43*exp(-((a-.59)/.32)**2)*exp(-((r-.4)/.15)**2)
            m.point(j,point,pigment,METAL)
        if row:
            m.join(len(m.xyz)-64,32)
    for i in range(8):
        a = i*tau/8
        point = q+radius*(.21*X+.839*(stretch*cos(a)*Y+sin(a)*Z))
        m.oval(j,edge,point,(.098*radius,)*3,6,METAL)


def bodice(m,j,p,k,design,skin):
    """Cut the neckline and matching seams on the same curved dress form."""
    plate,cloth,trim,cloak,cut = design
    female = k < 1.
    purple = cut=='warlock' and female
    palette = {'frost':'213975','warlock':'582b51' if female else '3b2641',
               'spirit':'83658a','veil':'423e43','royal':'182968'}
    dye = '948256' if cut=='druid' and female else palette.get(cut,plate)
    # Height, forward drift of the spine, half depth and half breadth.
    profile = np.array([
        [-.046,.000,.078,.099],[-.016,.002,.102,.127],[.057,.001,.091,.115],
        [.112,.004,.079,.095],[.158,.009,.085,.104],[.194,.012,.097,.118],
        [.231,.019,.109,.131],[.256,.021,.106,.141],[.285,.018,.094,.141],
        [.308,.016,.083,.125],[.325,.02,.073,.092],[.346,.026,.057,.058]])
    if female:
        profile[3:6,2:] *= .93
    def crease(a,h):
        # Pin the cut silk under the belt, and spread it into the armhole.
        height = (h-.098)/.213
        tension = exp(-((height-.26)/.31)**2)
        armhole = exp(-((abs(a)-1.12)/.55)**2-((height-.66)/.38)**2)
        fan = 19*a-(6 if a>0 else -5)*height+sin(7*a+2*height)
        cross = 24*height-5.8*abs(a)+1.4*cos(4*a+height*4)
        tuck = exp(-((height-.39+.086*sin(3*a+.37))/.17)**2)
        bias = 27*height+6.7*a+sin(4.5*a-3*height)
        return (.73 if cut=='priest' else 1.)*(tension*(sin(fan)+.32*sin(2*fan+.78))
                +armhole*(sin(cross)+.31*cos(2*cross))
                +.61*tuck*(sin(bias)-.31*cos(2*bias)))
    def at(a,h,lift=0):
        x,r,w = [np.interp(h,profile[:,0],col) for col in profile.T[1:]]
        front = max(0,cos(a))
        yoke = exp(-((h-.245)/.044)**2)
        crown = .016*yoke*front*exp(-((abs(a)-.44)/.41)**2) if female else 0
        ripple = .001*sin(14*a+h*18)+(.004 if female else .0057)*crease(a,h)
        if cut=='spirit':
            # The silk wraps into the broad girdle from both shoulders.
            fold = (abs(a)-.095-3.1*(h-.117))/.15
            ripple += .0057*exp(-fold**2)-.0031*exp(-((fold-.91)*1.7)**2)
        # Let the bodice narrow into the collarbone instead of ending in a
        # horizontal shelf around the throat.
        tuck = min(1.,max(0.,(h-.313)/.033))**1.5
        r -= .011*tuck
        w -= .012*tuck
        ripple *= 1-tuck
        return p+v(x+(k*r+ripple+lift)*cos(a)+crown,h,
                   (k*w+ripple+lift)*sin(a))
    def neck(a):
        if cut=='djinn':
            return .312-.057*max(0,cos(a))**2
        if cut=='spirit':
            return .343-.046*max(0,1-abs(a)/.81)**1.37
        return .345-(.113 if purple else .079)*max(0,1-abs(a)/1.13)**1.37
    # Different woven fields: snowflake diamonds, twill and crossed velvet.
    n = 92
    base = colour(dye)
    # Give the silk facing and the neckline separate boundary loops. This
    # keeps the top edge crisp, including at the point of a plunging V.
    facing = purple or cut in ('djinn','spirit')
    for row,t in enumerate(np.linspace(0,1,44 if facing else 54)):
        for i in range(n):
            a = tau*(.5-i/n)
            h = -.046+t*((neck(a) if facing else .346)+.046)
            shade = .94+.161*crease(a,h)+.035*cos(24*a+37*h)+.025*sin(15*a-18*h)
            if cut not in ('djinn','warlock'):
                shade *= 1-.22*exp(-((h-.309+.05*abs(a))/.032)**2)
            if cut in ('royal','spirit','warlock','veil','frost'):
                lines = max(abs(cos(12*a+87*h)),abs(cos(12*a-87*h)))
                shade += .16*lines**24
            tint = base
            if cut=='spirit':
                panel = abs(a)-.025-2.85*(h-.135)
                if panel < -.052:
                    tint = colour(cloth)
            m.point(j,at(a,h),tint*max(.3,shade),CLOTH)
        if row:
            m.join(len(m.xyz)-2*n,n)
    if facing:
        for row,t in enumerate(np.linspace(0,1,10)):
            for i in range(n):
                a = tau*(.5-i/n)
                h = (1-t)*neck(a)+t*.349
                m.point(j,at(a,h),skin,10)
            if row:
                m.join(len(m.xyz)-2*n,n)
    def stitch(path,tint=trim,r=.0016):
        embroidery(m,j,tint,[at(a,h,.002) for a,h in path],r,3)
    for s in SIDES:
        if purple or cut in ('spirit','djinn'):
            for f in (0,.006):
                stitch([(s*a,neck(a)-f) for a in np.linspace(0,1.38,21)],r=.0022)
            if cut=='djinn':
                for a in np.linspace(.114,1.45,7):
                    m.oval(j,trim,at(s*a,neck(a)+.002,.003),(.0045,)*3,8,METAL)
        if cut=='priest':
            for a,col,r in ((.42,trim,.002),(.51,'3467a1',.004),(.58,trim,.0016)):
                stitch([(s*a,h) for h in np.linspace(.102,.304,13)],col,r)
            for h in np.linspace(.13,.272,7):
                stitch([(s*.48,h-.007),(s*.39,h),(s*.48,h+.007)],trim,.0012)
        elif cut=='djinn':
            # Paired crescent-shaped gold reliefs curl around the breast.
            for layer in range(3):
                path = []
                for t in np.linspace(0,1,25):
                    a = .053+1.07*t-.13*sin(6*t)+.105*layer*sin(t*3.14)
                    h = .231-.042*sin(t*3.16)+.037*t+.009*layer*sin(t*3.14)
                    path.append(at(s*a,h,.006))
                embroidery(m,j,trim,path,[.001+.005*sin(t*pi)**.7 for t in np.linspace(0,1,25)])
            for i in range(3):
                stitch([(s*(.13+.311*i+.21*sin(4*t)),.116+(.067+.013*i)*t)
                        for t in np.linspace(0,1,14)],r=.002)
        elif cut=='spirit':
            for offset,r in ((-.26,.0014),(-.052,.0026),(.009,.0013)):
                stitch([(s*(.025+2.85*(h-.135)+offset),h)
                        for h in np.linspace(.135+max(0,-offset-.025)/2.85,.318,18)],r=r)
            for i in range(3):
                a = .16+i*.185
                h = .147+i*.011
                stitch([(s*(a+.115*sin(t*4.6)+.54*t),h+.125*t)
                        for t in np.linspace(0,1,18)],r=.0017)
                stitch([(s*(a+.12),h+.065),(s*(a+.14),h+.085),
                        (s*(a+.24),h+.091),(s*(a+.31),h+.106)],
                        trim,[.0004,.0025,.0018,.00038])
        elif cut=='frost':
            # A silver branch grows out from the centre of the vest. Each
            # pair of needles fans away from the stem on its own seam.
            stitch([(s*.018,h) for h in np.linspace(.105,.303,21)],SILVER,.0025)
            for h,length,rise in ((.156,.35,.043),(.195,.59,.071),(.225,.42,.065)):
                def branch(t):
                    return .031+length*t+.033*sin(t*4),h+rise*t+.008*sin(t*3)
                stitch([(s*branch(t)[0],branch(t)[1]) for t in np.linspace(0,1,10)],
                       SILVER,np.linspace(.0028,.00066,10))
                for t in (.26,.48,.71):
                    b,y = branch(t)
                    for direction in SIDES:
                        w = .014+direction*.014
                        stitch([(s*b,y),(s*(b+.062),y+.009+direction*.008),
                                (s*(b+.113),y+w)],'c8dff2',[.0017,.0013,.00038])
            stitch([(s*(.55+.53*t),.103+.193*t) for t in np.linspace(0,1,19)],r=.0018)
        elif cut=='veil':
            for i in range(4):
                stitch([(s*(.29*i+.32*t),.106+.169*t)
                        for t in np.linspace(0,1,11)],'615666',.0016)
            for i in range(3):
                path = [(s*.91*t,.192+i*.026+.077*t*t) for t in np.linspace(0,1,15)]
                stitch(path,'b5a48d',.0014)
                for a,h in path[1::2]:
                    m.oval(j,'d6c3a9',at(a,h,.004),(.0027,.0034,.0027),8,METAL)
        elif cut=='druid':
            for i in range(3):
                a = .258*i
                stitch([(s*(a+.69*t),.104+.18*t-.029*sin(t*3))
                        for t in np.linspace(0,1,12)],'b2905c',.0015)
                stitch([(s*(a+.69*t),.104+.18*t+.029*sin(t*3))
                        for t in np.linspace(0,1,12)],'98815c',.0011)
            for i in range(4):
                h = .114+.028*i
                stitch([(s*.025,h),(s*.148,h+.019),(s*.119,h+.036),(s*.02,h+.06)],
                       trim,[.0004,.0022,.0014,.00032])
        elif cut=='steel':
            for i in range(3):
                stitch([(s*(.07+.117*i+.72*t),.103+.19*t)
                        for t in np.linspace(0,1,15)],'b3904e',.0019 if i!=1 else .0009)
        elif cut=='royal':
            # Two chains between the gold clasps on the ermine.
            for i in range(2):
                path = [(s*.739*t,.204+.039*i+(.093-.038*i)*t**2)
                        for t in np.linspace(0,1,21)]
                stitch(path,'9e6326',.0023)
                for a,h in path:
                    m.oval(j,'f3c55f',at(a,h,.005),(.0032,.0038,.0034),8,METAL)
            for i in range(3):
                a = s*(.33+.31*i)
                compass(m,j,at(a,.151+.017*(i%2),.004),cos(a)*X+sin(a)*Z,.014)
        else:
            # The filigree follows the curved panels, narrowing at the waist.
            for i in range(3):
                path = [(s*(.118+.28*i+(.69-.08*i)*t+.11*sin(5*t+i)),
                        .113+.167*t) for t in np.linspace(0,1,16)]
                stitch(path,trim,.002 if i!=1 else .0012)
            for h in (.142,.181):
                stitch([(s*.34,h),(s*.22,h+.006),(s*.07,h+.022),(s*.05,h+.05)],
                       trim,[.00065,.0021,.0013,.00038])
    if cut=='priest':
        sunburst(m,j,at(0,.222,.006),X,.046)
    elif cut in ('frost','veil','steel'):
        # A turned stand collar closes the gap between the gown and the
        # throat. Gold binding lies just below the folded return.
        fabric = dye if cut!='steel' else '3e3430'
        edge = 'aca296' if cut=='veil' else trim
        high = .012 if cut=='frost' else 0
        m.loft(j,fabric,[(p+v(.025,h+high*max(0,(h-.342)/.021)),k*r,k*w,c) for h,r,w,c in [
               (.317,.069,.096,fabric),(.328,.067,.088,fabric),
               (.342,.059,.067,fabric),(.353,.053,.052,fabric),
               (.357,.052,.049,edge),(.359,.052,.049,fabric),
               (.362,.051,.048,fabric),(.363,.046,.043,fabric),
               (.358,.04,.038,fabric)]],36,CLOTH,smooth=2)
        if cut=='veil':
            setting(m,j,at(0,.19,.008),trim,'61808b',.014,True)
    elif purple or (cut=='druid' and female):
        gem = 'dca636' if cut=='druid' else 'a14bc8'
        setting(m,j,at(0,.225,.008),trim,gem,.014,True)
    elif cut=='djinn':
        setting(m,j,at(0,.221,.008),trim,'578fe0',.016,True)


def sash(m,j,p,k,cut,trim):
    """Replace the armoured belt with a braided cord or jewelled girdle."""
    if cut=='priest':
        for i in range(3):
            path = []
            for a in np.linspace(-tau*.5,tau*.5,181):
                phase = 23*a+tau*i/3
                path.append(p+v(.003+(.097*k+.004*cos(phase))*cos(a),
                                .099+.004*sin(phase),(.112*k+.004*cos(phase))*sin(a)))
            embroidery(m,j,('b07831','e5a331','eaca80')[i],path,.005,1)
        return
    shade = {'frost':'d09b42','spirit':'b97c34','royal':'25387c',
             'warlock':'463135','veil':'25232d','druid':'64462d'}.get(cut,'684526')
    wide = cut in ('warlock','druid','royal','spirit')
    buckle = .024 if wide else .017
    inset = .922 if k<1 else .955
    for row in range(2 if wide else 1):
        h = .092+.024*row
        m.loft(j,shade,[(p+v(.004,h+dh),inset*k*r,inset*k*r*1.155,col)
               for dh,r,col in [(-.014,.096,'402523'),(-.012,.099,trim),
                  (-.009,.098,shade),(.008,.099,shade),(.011,.1,trim),(.013,.096,shade)]],
               50,METAL if cut in ('frost','spirit','djinn') else 7)
    centre = p+v(.006+.099*inset*k,.102 if wide else .092)
    if cut=='spirit':
        boss(m,j,centre,X,.027,trim)
        boss(m,j,centre+.007*X,X,.016,'ffe096')
    elif cut in ('warlock','veil'):
        setting(m,j,centre,trim,'954bba' if cut!='veil' else '557480',buckle,True)
    else:
        boss(m,j,centre,X,buckle,trim)
        if cut in ('royal','djinn','frost'):
            compass(m,j,centre+.008*X,X,buckle*.89)


def cowl(m,j,p,k,cloak,trim,cut):
    """Pin each half of the drape at the sternum, fold it across the
    clavicle and fan out behind the arm. Keep the centre of the vest open.
    """
    female = k < 1.
    if cut in ('royal','djinn') or (cut=='warlock' and female):
        return
    # Control points on the outside seam, from the brooch to the spine.
    # A shoulder cape falls behind the arm, while a stole wraps it.
    patterns = {
        'frost': [(112,309,0),(93,312,77),(65,310,119),(9,286,155),
                  (-59,203,160),(-103,193,118),(-116,271,0)],
        'priest': [(122,301,0),(101,294,104),(65,267,159),(5,226,194),
                   (-72,163,188),(-118,183,124),(-131,229,0)],
        'leaf': [(141,295,0),(113,277,98),(88,244,179),(22,203,221),
                 (-76,163,204),(-135,186,128),(-145,219,0)],
        'druid': ([(114,292,0),(91,292,97),(68,255,162),(-7,213,181),
                   (-67,202,165),(-112,216,117),(-122,247,0)] if female else
                  [(131,296,0),(107,273,104),(75,226,194),(-7,155,242),
                   (-91,79,232),(-146,120,141),(-164,197,0)]),
        'warlock': [(134,274,0),(107,257,104),(69,251,173),(8,217,206),
                    (-74,204,182),(-125,228,121),(-138,238,0)],
        'steel': [(128,289,0),(105,273,102),(59,256,166),(-11,218,191),
                  (-75,152,196),(-123,167,136),(-148,215,0)],
        'spirit': [(84,317,63),(79,295,91),(56,283,137),(11,266,167),
                   (-35,267,159),(-83,261,117),(-103,273,0)],
        'veil': [(118,296,0),(96,285,96),(76,257,154),(8,217,198),
                 (-54,154,211),(-96,103,151),(-108,196,0)],
    }
    hem = np.array(patterns[cut])*.001
    neck = np.array([(99,331,0),(82,347,34),(56,358,59),(16,365,69),
                     (-17,365,56),(-39,355,34),(-46,356,0)])*.001
    if cut=='spirit':
        neck = np.array([(75,331,54),(61,338,67),(38,342,83),(8,348,97),
                         (-17,344,81),(-36,336,43),(-42,331,0)])*.001
    if cut=='warlock':
        # A stiff velvet collar with long swept peaks behind the ears.
        neck = np.array([(110,293,0),(83,324,54),(77,377,86),(46,408,125),
                         (-29,423,129),(-77,417,82),(-93,402,0)])*.001
    if cut in ('frost','veil') or (cut=='druid' and female):
        neck[:,1] -= .007
    centre = np.array([(113,313,0),(93,324,73),(58,334,116),
                       (3,333,154),(-51,317,143),(-88,312,86),(-104,312,0)])*.001
    if cut=='spirit':
        centre = np.array([(86,323,57),(78,326,76),(54,336,117),
                           (9,339,145),(-42,321,135),(-78,318,82),(-97,319,0)])*.001
        cloak = 'fff4dc'
    if cut=='frost':
        centre[0] = v(.108,.32)
    if cut=='veil':
        cloak = 'b7adb1'
    if cut in ('steel','leaf','druid','priest'):
        centre[:,1] += .006
    fold_count = {'steel':2.41,'leaf':2.06,'priest':1.77,
                  'druid':1.55 if female else 2.17,'veil':1.12}.get(cut,1.42)
    rise = .006 if cut in ('steel','leaf','druid') else .003
    rows,cols = 48,68
    m._shoulder_cloth = []
    for s in SIDES:
        start = len(m.xyz)
        def surface(t,u):
            x,h,w = sample((sample(neck,u),sample(centre,u),sample(hem,u)),t)
            arc = sin(t*tau*.5)
            sideways = sin(u*tau*.5)
            # Keep the seam at the brooch closed on both sides. Drapery is
            # gathered here, broadens over the shoulder and falls in flutes.
            rhythm = fold_count*tau*t+1.67*sin(7*u+.64*s*sideways)+.54*sin(13*u+2*t)
            swell = sin(rhythm)+.32*cos(2*rhythm+.86)
            flutes = .62*sin(41*u+2.7*t)+.36*cos(65*u-4*t)+.5*sin(25*u+6*t)
            wrinkle = arc*rise*swell*(.23+sideways)
            gather = exp(-((u-.162)/.148)**2)*(.005*sin(21*t+.92*sin(12*u))+
                                               .003*cos(33*t+.91*sin(18*u)))
            x += (wrinkle+arc*gather)*cos(u*tau*.5)
            h += wrinkle+.0042*flutes*sideways*arc+.72*gather*arc
            w += (wrinkle+.0041*flutes*t*t)*sideways
            # Bring the silk in under the round of the shoulder instead of
            # leaving a flat floating edge projecting beyond the sleeves.
            h -= .008*t**3*sideways**2
            w -= .004*t**3*sideways**3
            if cut=='warlock':
                w += .016*sideways**4*sin(t*tau*.5)
                h += .009*sin(18*u)*t**3
            if cut=='veil':
                w += .006*t*sin(42*u+4*t)*sideways
                h -= .025*t**3*sideways
            # Give the drape room over the deltoid and the leaf pauldrons.
            # Keep the seam at the collar and both brooches fixed.
            if cut in ('leaf','druid','priest','steel','spirit','frost','veil'):
                clearance = .026 if cut=='leaf' else .012
                h += clearance*sideways**4*arc
                w += .88*clearance*sideways*t
                x += .57*clearance*sin(u*tau)*t
            return p+v(x*(.32+.68*k),h,s*w),.82+.14*swell+.082*flutes
        def pos(t,u):
            return surface(t,u)[0]
        def sheet(start,end,dye):
            n = cols
            for row,t in enumerate(np.linspace(start,end,rows)):
                for col,u in enumerate(np.linspace(0,1,n)):
                    at,light = surface(t,u)
                    tint = dye
                    if cut=='priest' and t>.837:
                        tint = '4182af' if t<.974 else trim
                    elif cut=='warlock' and t<.357:
                        tint = '482643'
                    elif cut=='steel' and t>.87:
                        tint = '783722'
                    elif cut=='veil' and t>.953:
                        tint = 'bdb8ae'
                    i = m.point(j,at,colour(tint)*light,CLOTH)
                    if row and col:
                        faces = [(i-n-1,i-n,i),(i-n-1,i,i-1)]
                        m.tris.extend([face[::-1] for face in faces] if s<0 else faces)
        sheet(0,1,cloak)
        first_stitch = len(m.xyz)
        for t in ((.841,.973,1.) if cut=='priest' else (.945,1.)):
            embroidery(m,j,trim,[pos(t,u) for u in np.linspace(0,1,64)],
                       .0022 if t==1. else .0012,1)
        if cut in ('warlock','frost','spirit','veil'):
            embroidery(m,j,trim,[pos(0,u) for u in np.linspace(0,1,42)],.003)
        if cut in ('druid','leaf','steel','priest'):
            # Branching goldwork at the folded hem. Priest robes instead
            # carry a simple interlaced border in the blue woven strip.
            if cut=='priest':
                for phase in SIDES:
                    embroidery(m,j,'e7c479',[pos(.907+.053*phase*sin(22*tau*u),u)
                               for u in np.linspace(0,1,158)],.00125,1)
            else:
                for a in range(6):
                    u = .072+.132*a
                    # Leaves taper to a fine return along the wavy hem.
                    embroidery(m,j,trim,[pos(.896+.036*cos(t*tau),u+.132*t)
                               for t in np.linspace(0,1,13)],.00125,1)
                    for side in SIDES:
                        embroidery(m,j,trim,[pos(.889-.082*sin(t*1.89)+side*.023*sin(t*3.14),
                                   u+.024+.068*t) for t in np.linspace(0,1,9)],
                                   [.00085,.0014,.0018,.0022,.0023,.002,.0015,.0009,.00032],1)
        elif cut=='warlock':
            for a in range(5):
                u=.074+.148*a
                embroidery(m,j,trim,[pos(.943-.092*sin(4.5*t)-.19*t,u+.148*t)
                           for t in np.linspace(0,1,16)],.0015,1)
                embroidery(m,j,trim,[pos(.881-.054*cos(5.3*t),u+.084+.023*sin(5.3*t))
                           for t in np.linspace(0,1,12)],.00125,1)
        elif cut=='spirit':
            for i in range(6):
                u = .121+.094*i
                embroidery(m,j,trim,[pos(.902-.022*cos(t*tau),u+.094*t)
                            for t in np.linspace(0,1,12)],.00125,1)
                m.oval(j,trim,pos(.896,u),(.0028,)*3,8,METAL)
        if cut=='spirit':
            # A small pin secures each ivory shoulder panel.
            setting(m,j,pos(.84,.07)+.003*X,trim,'d8a35d',.008)
        m._shoulder_cloth.append((s,start,first_stitch,len(m.xyz),(rows,cols)))
    if cut!='spirit':
        pin = p+hem[0]*v(.32+.68*k,1,1)
        if cut in ('steel','warlock'):
            setting(m,j,pin+.002*X,trim,'96529c',.018,True)
        else:
            enamel = {'leaf':'826038','druid':'d69536','veil':'666674',
                      'frost':'78b8cf','priest':'d79633'}
            setting(m,j,pin+.002*X,trim,enamel[cut],.017 if female else .021)
