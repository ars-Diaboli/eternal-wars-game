"""Seated, fitted hero costumes. World axes follow the combat workshop."""
from math import cos, exp, pi, sin, tau

import numpy as np

from menagerie import boss
import rider_armour
import rider_robes
import succubus
from skin import (BELT, BOOT, CLOTH, DARK, FUR, GOLD, IVORY, LIGHT, MAIL, METAL,
                  SIDES, X, Y, Z, colour, unit, v)

LEATHER, FLESH = 7, 10
EBONY, BONE, FIRE = '292636', 'dfcca0', 'ff350d'

# Cuirass, cloth, edge, mantle and shoulder cut. Might pair then Magic pair.
DESIGNS = {
    'haven': (
        ('565962','254577','a4a5ab','315689','sun'),
        ('5d6068','335388','adaeb6','315689','sun'),
        ('f7ead1','efe1c7','e6ab41','fff3d8','priest'),
        ('fdf2d7','f5e6cf','e6ab41','fff2d6','priest')),
    'sylvan': (
        ('58462f','493c35','957949','313d31','leaf'),
        ('655438','564538','a88952','404c3b','leaf'),
        ('604737','4f3930','cdac69','294c53','druid'),
        ('76684b','e9d7bb','bda16a','596449','druid')),
    'academy': (
        ('b7ae9e','1e3275','eba83e','1d347f','titan'),
        ('183aa6','152783','f0bb42','152783','djinn'),
        ('1b2b70','1d3384','e7b549','223d92','royal'),
        ('1e3274','faf1df','e3b959','193c93','frost')),
    'necropolis': (
        ('38373b','211f25','928877','222229','wraith'),
        ('3a3740','302937','9e9390','591e20','queen'),
        ('382527','4c2b29','b38a4a','671e23','lich'),
        ('36303a','292733','988c77','99959d','veil')),
    'inferno': (
        ('252333','8d1d1d','635d69','951f19','ebony'),
        ('332c39','951e1b','817682','972322','ebony'),
        ('383235','782419','c17a31','872c19','gog'),
        ('493231','922b1e','b16b43','6e181b','wing')),
    'dungeon': (
        ('373340','462442','ad9581','512664','blade'),
        ('463947','502754','b59d89','5b2b75','blade'),
        ('302734','302635','b69b74','4f275c','warlock'),
        ('453247','522963','c7a687','57206c','warlock')),
    'stronghold': (
        ('594431','563a2d','986f44','894322','raider'),
        ('6a4930','5d3628','c5a173','ae4c20','tusk'),
        ('76513c','735039','cf9950','843e1c','shaman'),
        ('955437','715039','d19849','a65220','shaman')),
    'swamp-bestiary': (
        ('c6ad7e','43432d','b38b51','363629','shell'),
        ('99642b','364239','d5974f','234338','shell'),
        ('673735','633a33','ce975f','5f2d2c','witch'),
        ('49452b','424531','c79956','605f32','reed')),
    'conflux': (
        ('403d3b','3c3838','bb914a','993e27','steel'),
        ('895684','e9dbcc','e4ad55','eadacf','spirit')),
    'dragon-utopia': (
        ('626769','155566','bd944e','195d63','wyrm'),
        ('a97b40','f1dfbd','c69a55','f7e9ca','ivory')),
}


def band(m, j, a, b, profile, finish, n=20, folds=0):
    """Turn a series of edge rolls about a limb axis."""
    axis = unit(b-a)
    m.loft(j, DARK, [(a+(b-a)*t, r, r, c) for t,r,c in profile],
           n, finish, axis, Z if abs(axis[2]) < .9 else X, folds)


def limb(m, j, a, b, r, tint, finish):
    band(m,j,a,b,[(-.07,.6*r,tint),(0,.93*r,tint),(.26,1.08*r,tint),
                  (.52,r,tint),(.76,.83*r,tint),(1,.73*r,tint),
                  (1.09,.42*r,tint)],finish,24)


def binding(m,j,a,b,r,c,trim,kind=METAL):
    band(m,j,a,b,[(0,r*.95,BOOT),(.04,r,trim),(.12,r,c),
                  (.86,.91*r,c),(.94,.94*r,trim),(1,.89*r,c)],kind)


def line(m,j,path,tint,r=.002,kind=METAL):
    for a,b in zip(path,path[1:]):
        m.tube(j,tint,a,b,r,n=7,finish=kind)


def panel(m,j,rows,n,point,shade,finish=CLOTH,reverse=False):
    """An open drape or membrane. Edges share vertices along the creases."""
    start = len(m.xyz)
    for y in range(rows):
        t = y/(rows-1)
        for i in range(n):
            u = i/(n-1)
            m.point(j,point(t,u),shade(t,u),finish)
            if y and i:
                p = start+y*n+i
                faces = [(p-n-1,p-n,p),(p-n-1,p,p-1)]
                m.tris.extend([face[::-1] for face in faces] if reverse else faces)


def mantle(m,parent,seat,cut,cloth,trim,skirt_width=None):
    """The centre rides the saddle. The two sides fall under their own weight."""
    length = {'sun':.213,'ebony':.353,'royal':.363,'frost':.385,'blade':.494,
              'wraith':.57,'queen':.49,'veil':.484,'priest':.28,'leaf':.365,
              'raider':.21,'shaman':.248,'tusk':.202,
              'druid':.377,'warlock':.507,'steel':.435}.get(cut,.446)
    joint = m.bone('Mantle',parent,seat+.31*Y,label='hero')
    width = .144 if cut in ('royal','frost','sun') else .186
    rough = cut in ('wraith','shaman','lich','witch','raider','tusk')
    def form(t,u):
        z = 2*u-1
        edge = z*z
        fall = sin(t*1.57)
        # Pinned at both shoulders, slack at the centre back. The two
        # cascades open out across the saddle as the cloth loses tension.
        # Bias the cloth into two different breaks where the arms pull on
        # the mantle. Broad folds at the cantle close into narrow valleys.
        a = 39*u+1.56*sin(11*u+2*t)+2.8*t*z+.77*sin(7*t+8*u)
        pleat = (.76+.23*sin(21*u-3*t))*sin(a)+.24*cos(2*a+.29)
        pleat += .18*cos(62*u-4*t)+.34*sin(29*t+13*z*z)*exp(-((t-.47)/.21)**2)
        # Cling at the spine and break over the cantle before falling in folds.
        # A heavy cloak bends down past the cantle instead of flaring horizontally.
        x = -.068-length*(.69*t+.172*t*t)+edge*(.104+.011*t)
        y = .344-(.31+.2*length)*t-.036*sin(3.21*t)
        y -= edge*(.043+t*(.158+.14*length))
        y -= t**3*(.021*sin(19*u+2)+.028*cos(13*u)+.033*z)
        x += .013*sin(9*t+3*u)*fall+.022*t**4*(sin(17*u)+.43*sin(35*u))
        if cut in ('ebony','sun'):
            y += (.11 if cut=='ebony' else .065+.123*edge)*t
        if cut in ('raider','tusk','shaman'):
            y += (.129+.173*edge)*t
            x -= .11*edge*(.35+.65*fall)
        if cut=='leaf':
            # The rangers wear a split, short riding cloak over the saddle cloth.
            y += (.081+.121*edge)*t**1.65
            x -= .064*fall*edge
        if cut in ('steel','druid','warlock'):
            y -= .072*t*t*(1.-edge)
        if rough:
            tears = 104*u+2.6*sin(13*u)+.62*cos(49*u)
            y -= (.055+.03*sin(tears)+.024*cos(31*u)+.011*sin(213*u))*edge*t**5
            x += (.016*sin(tears)+.008*sin(43*u))*t**5
        elif cut not in ('sun','ebony'):
            y -= .076*edge*t*t
        width_at = .122+width*fall+.01*sin(t*7)+.027*t*edge
        if cut in ('raider','tusk','shaman'):
            width_at -= .079*fall
        if cut=='queen':
            width_at += .098*fall**2
        if cut in ('frost','royal','priest','djinn','spirit'):
            # Keep the train behind the side panels of the gown.
            width_at -= .067*fall*fall
            x -= .074*edge*fall
            y += .094*edge*fall*t
        if cut=='veil':
            x += .061*edge*fall
            y += .046*edge*t
        if skirt_width is not None:
            # Carry the train over the back of the gown. Ease the corner
            # down, so the open edge falls alongside the thigh.
            contact = min(1.,t/.71)
            contact = contact*contact*(3-2*contact)
            width_at += max(0.,skirt_width+.178-width_at)*contact
            x += .061*contact*edge
            y -= .056*t*t*edge
        drape = (.007+.014*t)*pleat
        # A closer cascade near the open edge under the arm.
        binding = max(0.,edge-.65)
        x += binding*(.037*sin(24*u+5*t)+.026*sin(14*t+8*u))
        y -= binding*.075*t*t
        return seat+v(x-drape*(1-.65*edge),y+drape*fall*(1-.44*edge),
                      z*(width_at+drape+.019*t*cos(11*u))),pleat
    def pos(t,u):
        return form(t,u)[0]
    def shade(t,u):
        if not rough and (u < .006 or u > .994 or t > .994):
            return trim
        return colour(cloth)*(.81+.222*form(t,u)[1]+.069*cos(8*t+15*u))
    panel(m,joint,49,121,pos,shade,reverse=True)
    from roster.sylvan_detail import cord
    if not rough:
        for t in (.929,.98):
            cord(m,joint,trim,[pos(t,i/80) for i in range(81)],.0024,METAL,6,1)
    for u in (0,1):
        cord(m,joint,cloth if rough else trim,[pos(i/48,u) for i in range(49)],.0024,CLOTH,7,1)
        if not rough:
            cord(m,joint,trim,[pos(i/48,.04+.92*u) for i in range(49)],.0018,METAL,6,1)
        if cut in ('priest','leaf','druid','warlock','frost','royal','steel','spirit','ivory'):
            # Winding gilt vine between the two edge cords.
            side = (2*u-1)*Z
            def thread(t,dist):
                return pos(t, u+(1-2*u)*dist)+side*.0025
            vine=[thread(t,.022+.009*sin(18*tau*t)) for t in np.linspace(.21,.98,140)]
            cord(m,joint,trim,vine,.0013,METAL,6,1)
            for t in np.linspace(.285,.946,13):
                p=thread(t,.022+.009*sin(18*tau*t))
                q=thread(t+.024,.035 if sin(18*tau*t)<0 else .009)
                m.tube(joint,trim,p,q,.0027,.00045,7,METAL)


def skirt(m,j,seat,width,s,cut,cloth,trim):
    """Gather the pleats at the waist, then spread them over the near and far knees."""
    from roster.sylvan_detail import cord
    length = {'djinn':.493,'priest':.615,'veil':.552,'frost':.571,'spirit':.529,
              'druid':.551,'steel':.441,'witch':.448,'reed':.423,'ivory':.473,
              'royal':.495,'lich':.441,'warlock':.469,'wyrm':.43,'wing':.387}.get(cut,.421)
    loose = .141 if cut in ('djinn','royal','priest') else .199
    edge = {'priest':'457ca2','spirit':'795a8b','royal':'161f49','frost':'254589',
            'ivory':'bc915c','druid':'44716c'}.get(cut,cloth)
    tattered = cut in ('shaman','reed','witch','lich','veil')
    train = cut in ('frost','djinn','spirit','veil','warlock','ivory')
    def folds(t,u):
        # From the high knee, bias the grain backwards into the train. Leave
        # broader panels between the narrow, deeply shaded fold returns.
        draw = exp(-((u-.49)/.26)**2)
        warp = u+(.154 if train else .094)*draw*t*t+.06*t
        a = 36*warp+1.34*sin(10*warp+2*t)+.42*cos(21*warp-3*t)+.23*s
        roll = sin(a)+.33*cos(2*a-.52)
        flute = sin(73*warp-4*t+.97*sin(8*warp))
        tension = exp(-((t-.29)/.19)**2-((u-.55)/.27)**2)
        # Compression at the top of the thigh gives way to a diagonal
        # pull towards the stirrup, then to longer folds below the knee.
        pull = exp(-((u-.62)/.192)**2-((t-.57)/.25)**2)
        return (roll*(.72+.23*sin(19*warp+t))+.19*flute+
                .52*tension*sin(34*t+18*u+1.2*sin(12*u))+
                .45*pull*cos(18*t-36*u+3.1*sin(6*t)))
    def pos(t,u):
        side = max(0.,sin(tau*u*.5))**.61
        wave = folds(t,u)
        spread = 1-(1-t)**4
        front = .082+.173*spread+.012*sin(t*4)-.024*t*t
        back = -.078-loose*spread-(.112 if train else .044)*t*t
        x = back+(front-back)*(.5-.5*cos(tau*u*.5))
        knee = exp(-((u-.738)/.133)**2)
        y = .087-.134*t-(length-.134)*t**1.27*side**.54
        y += (.032*sin(t*3.14)+.026*t*knee+.014*t*t*cos(11*u))*side
        # The knee supports the lap but there is no support behind it.
        # The back hem lifts over the rump, the front hangs by the stirrup.
        y += .068*t*t*exp(-((u-.281)/.164)**2)*side
        y -= .031*t**3*exp(-((u-.629)/.14)**2)*side
        if cut=='wing':
            # The split overskirt rides up behind the knee and fans over the rump.
            y += .098*t**2*exp(-((u-.38)/.217)**2)
            y -= .042*t**2*exp(-((u-.749)/.099)**2)
            x -= .061*spread*exp(-((u-.307)/.175)**2)
        x += (.042*knee*spread-.038*t*t)*side
        if cut in ('druid','ivory','warlock','steel','wyrm'):
            y += .055*t*t*max(0.,1-abs(u-.79)*5)
        if tattered:
            y -= t**5*(.024*sin(61*u+2.9*sin(11*u))+.016*cos(27*u)+.009*cos(107*u))*side
        radius = .091+(width-.012)*spread+.023*t+.039*knee*spread
        z = radius*side
        # Hold a continuous drape over the shin, then break at the instep.
        z += (.047+.066*t)*spread*max(0.,1-((u-.794)/.193)**2)**2
        z -= .021*exp(-((u-.57)/.112)**2)*sin(t*3.14)
        # Keep the trailing folds outside the saddle cloth as the rider turns.
        z += .041*spread*exp(-((u-.425)/.195)**2)*side
        # Roll the cloth from horizontal across the lap to nearly vertical
        # down the shin. The bell opens at the bottom of each long fold.
        depth = (.004+.014*spread+.014*t**3)*wave*side
        z += depth*(.45+.55*spread)+(.004 if cut=='wing' else .017)*t**6*side
        if cut=='wing':
            z -= .034*t*t*side
        y += depth*(1-spread+.18*t**4)+.011*t**5*side*sin(52*u+3*t)
        return seat+v(x+.37*depth*(2*u-1),y,s*z)
    def shade(t,u):
        pigment = cloth
        if cut in ('reed','witch','shaman'):
            dye = {'reed':('47432f','282619','ad9060'),
                   'witch':('722f32','492828','c68b60'),
                   'shaman':('a65132','7f412a','cda471')}[cut]
            angle = 44*u+2.3*t
            border = .706+.023*sin(angle)+.006*cos(140*u)
            if cut=='shaman':
                pigment = ('ad6e35' if t<.51 else '693c2d') if t<border else dye[0]
            else:
                pigment = dye[0]
            if abs(t-border)<.045:
                pigment = dye[2] if abs(t-border)>.025 else dye[1]
            if t>.83:
                pigment = dye[1] if cos(77*u-t*3)>.32 else dye[0]
        if cut=='spirit' and .24<u<.57:
            pigment = '705083'
        if cut=='wing':
            pigment = 'bc3e27' if u>.71 else '861d18'
        if not tattered and t>.91:
            pigment = edge
        shade = .93+.148*folds(t,u)+.031*cos(27*t+10*u)
        shade *= .86+.14*sin(2.4*t)+.061*cos(11*u+4*t)
        return colour(pigment)*max(.31,shade)
    panel(m,j,61,153,pos,shade,reverse=s==1)
    if cut=='veil':
        rider_robes.lace(m,j,pos,s)
    if cut=='lich':
        # Hang three swags from the belt, following the spread of the robe.
        for u0,span,dip in ((.33,.36,.19),(.51,.42,.24),(.64,.32,.13)):
            path = []
            for f in np.linspace(0,1,37):
                p = pos(.018+dip*sin(3.14*f),u0+f*span)+v(.003,.008,.009*s)
                path.append(p)
            cord(m,j,'9a7335',path,.0021,METAL,6,1)
            for i,p in enumerate(path[::2]):
                size = .008 if i==9 else .0042
                m.oval(j,'d6ae6a',p,(size,size*1.17,size),8,METAL)
    if cut in ('reed','witch','shaman'):
        # Hand-turned trim on the wrap follows the pleats through the knee.
        def winding(path,r,paint):
            cord(m,j,paint,[pos(t,u)+v(0,0,s*.0032) for t,u in path],r,CLOTH,6,1)
        for i in range(8):
            mid = .188+.081*i
            if cut=='witch':
                winding([(.518+.119*(1-.91*f)*sin(8*f),mid+.036*(1-.91*f)*cos(8*f))
                         for f in np.linspace(0,1,39)],.0026,'d29672')
            elif cut=='reed':
                for d in (-1,1):
                    winding([(.62-.181*f,mid+d*.034*sin(3.14*f))
                             for f in np.linspace(0,1,15)],.0019,'bba070')
        for u in np.linspace(.22,.793,58):
            p=pos(1,u)
            fringe=.037+.014*sin(147*u)
            tint = 'bb9762' if cut=='reed' else 'af7855' if cut=='shaman' else '925640'
            cord(m,j,tint,[p,p+.006*s*Z-.017*Y,p-fringe*Y-.008*X],
                 [.0024,.003,.0004],FUR,6,2)
    if tattered:
        return
    def stitch(path,r=.002):
        cord(m,j,trim,[p+.002*s*Z for p in path],r,METAL,6,1)
    for t in (.906,.985):
        stitch([pos(t,i/152) for i in range(153)],.0022)
    if cut in ('priest','royal','spirit','djinn','ivory','steel','frost','druid'):
        for offset in (-1,1):
            stitch([pos(.945+offset*.019*sin(tau*i/14),i/280) for i in range(281)],.0012)
    if cut in ('priest','royal','steel','druid','warlock','wyrm','gog','wing'):
        # Raised overgown with a pointed end, embroidered rails and a central motif.
        pigment = {'priest':'f8eaca','druid':'244f50','royal':'254692','steel':'443c3a',
                   'gog':'752810','wing':'771b17'}.get(cut,cloth)
        def flap(t,u):
            # The lined stole bridges the hollows of the thinner fabric.
            # Its pointed end hangs slightly forward of the pleated hem.
            across = 2*u-1
            drop = t*((.925 if cut in ('priest','royal') else .843)-.073*abs(across)*t)
            a = .615+.065*sin(2.42*t)+(.044+.021*t)*across
            if cut in ('priest','royal'):
                a += .034+.019*across
            if cut=='wing':
                a -= .028
                drop = t*(1.0-.062*abs(across)*t)
            p = pos(drop,a)
            lift = .005+.024*(1-(1-t)**4)
            return p+v(.009*t,.006*sin(t*3.14),s*(lift+.003*cos(5*u)))
        def dye(t,u):
            paint = '3b709f' if cut=='priest' and abs(u-.5)>.391 else pigment
            return colour(paint)*(.87+.14*cos(8*u+t))
        panel(m,j,49,21,flap,dye,reverse=s==1)
        for u in (0,.091,.909,1):
            stitch([flap(i/48,u) for i in range(49)],.0022)
        stitch([flap(1,i/20) for i in range(21)])
        if cut=='wing':
            for d in (-1,1):
                stitch([flap(.11+.83*t,.5+d*(.086+.265*sin(14*t)**2))
                        for t in np.linspace(0,1,71)],.0024)
            return
        if cut=='priest':
            for u in np.linspace(.035,.965,17):
                p = flap(1,u)
                cord(m,j,trim,[p,p-.012*Y+.002*s*Z,p-(.031+.004*cos(19*u))*Y],
                     [.002,.0031,.0013],CLOTH,6,2)
        if cut=='royal':
            for t,r in ((.46,.036),(.73,.071),(.926,.041)):
                for a in range(8):
                    d = a*tau/8
                    stitch([flap(t+h*r*cos(d),.5+h*.29*sin(d))
                            for h in np.linspace(0,1,7)],.0021)
            return
        stitch([flap(.13+.77*i/40,.5) for i in range(41)],.0015)
        for k in range(7):
            t=.205+.099*k
            for d in (-1,1):
                stitch([flap(t+.037*cos(tau*i/12),.5+d*(.139+.125*cos(tau*i/12)
                        +.067*sin(tau*i/12))) for i in range(13)],.0013)


def thighs(m,root,seat,width,s,plate,cloth,trim,cut,skin,armoured,robed):
    from rider_limbs import legs
    return legs(m,root,seat,width,s,plate,cloth,trim,cut,skin,armoured,robed,skirt)


def bone_pauldron(m,j,p,s):
    """A domed scapula, tanned leather edging and hooked ivory claws."""
    from roster.dungeon_fine import cord
    z = s*Z
    if s<0:
        # The spear shoulder has a bound leather cap. Keep the heavy trophy
        # on the resting arm, as in the mounted painting.
        m.loft(j,'542c22',[(p+h*Y,r,r*.94,c) for h,r,c in [
            (-.042,.057,'37221c'),(-.035,.069,'ad6c42'),(-.031,.07,'563224'),
            (.006,.067,'74412c'),(.028,.052,'523229'),(.042,.023,'432b22')]],32,LEATHER,smooth=3)
        return
    first = len(m.xyz)
    m.loft(j,BONE,[(p+x*X+y*Y+w*z,r,d,col) for x,y,w,r,d,col in [
        (-.003,-.016,.005,.071,.074,'573021'),(-.005,-.009,.008,.088,.081,'864d2e'),
        (-.002,-.004,.012,.09,.081,'563527'),(0,.003,.012,.089,.082,'aa784a'),
        (0,.012,.011,.09,.083,'d3ac75'),(.002,.021,.011,.085,.081,'ecd1a3'),
        (.001,.039,.005,.07,.07,'d1ac7d'),(.006,.051,-.002,.054,.058,'ecd4ac'),
        (.009,.061,-.009,.032,.041,'ecd5ad'),(.016,.065,-.018,.012,.019,'ae885a')]],
        72,8,smooth=4)
    # A scalloped piece of bone, weathered on the raised lip and recessed
    # along the channels between the roots of the claws.
    points = np.asarray(m.xyz[first:])-p
    x,y,w = points.T
    a = np.arctan2(x,w-.009)
    ripple = np.cos(a*11+.45*np.sin(a*4)+19*y)
    y += .012*np.sin(a*3.1)*np.exp(-(y/.049)**2)+.014*x/.09+.003*ripple
    w += .005*ripple
    m.xyz[first:] = list(points+p)
    m.colours[first:] = list(np.asarray(m.colours[first:])*(.78+.21*ripple+.068*np.cos(31*a))[:,None])
    for i in range(5):
        a = (i-2)*.581
        out = cos(a)*z+sin(a)*X
        root = p+.078*out+.01*z+(.013+.014*sin(a))*Y
        length = .053+.016*cos(a*2)+.009*sin(i*3.82)
        cord(m,j,[root-.047*out+.031*Y,root-.024*out+.024*Y,root,
             root+.016*out-.017*Y,root+.019*out-.61*length*Y,
             root+.013*out-.86*length*Y,root+.003*out-length*Y+.008*X],
             [.003,.017,.02,.014,.009,.005,.0005],
             'ac754f',8,15,'ffebc1',steps=5)
        # The tusk grows out of a wide socket. Keep the centre uninterrupted
        # and pick out the rounded rim at either side of the enamel.
        tangent = cos(a)*X-sin(a)*z
        for side in SIDES:
            edge = side*tangent
            cord(m,j,[root-.014*out+.023*Y+.012*edge,
                      root+.006*out+.009*Y+.019*edge,
                      root+.011*out-.006*Y+.017*edge],
                 [.002,.0034,.001],'d6af7f',8,8,'f7e6bd')
        # A raised ridge continues from the socket towards the spine.
        cord(m,j,[p+.064*Y-.017*z,root-.043*out+.042*Y,root-.011*out+.021*Y],
             [.002,.005,.002],'f3d9ac',CLOTH,9,'b78762')


def trophy(m,j,p,forward,r):
    """Turn a sun-bleached trophy to face away from the shoulder."""
    from roster.stronghold_detail import skull
    index = len(m.xyz)
    skull(m,j,v(0,0),r,horns=False)
    for sign in SIDES:
        m.oval(j,'c6a579',r*v(.058,-.03,.057*sign),v(.028,.016,.024)*r,10)
        m.oval(j,'b69874',r*v(.079,-.067,.032*sign),v(.018,.021,.014)*r,10)
        m.oval(j,BONE,r*v(.078,.013,.044*sign),v(.021,.012,.03)*r,10)
        # Keep the zygoma bright and recess the nasal opening below it.
        m.oval(j,'32231c',r*v(.105,-.054,.009*sign),v(.007,.018,.009)*r,10,CLOTH)
    m.oval(j,'79543e',r*v(.086,-.089),v(.016,.01,.042)*r,12,CLOTH)
    for i in range(-3,4):
        a = v(.101-.0015*i*i,-.078,.0118*i)*r
        tooth = .016-.003*abs(i)+.004*(abs(i)==2)
        m.oval(j,IVORY,a-tooth*.44*r*Y,v(.0065,.76*tooth,.0054)*r,9,CLOTH)
    out = unit(forward)
    axes = np.array([out,Y,np.cross(out,Y)])
    for i in range(index,len(m.xyz)):
        # Broader jaw than the animal skulls hanging at a Stronghold belt.
        x,y,w = m.xyz[i]
        m.xyz[i] = p+v(x,y*1.08,w*(.9+.43*max(0.,-y/r*10)))@axes


def stole(m,j,p,s,plate,cloth,trim,cut):
    """Lay overlapping locks down the shoulder, swept back over the cloak."""
    from roster.dungeon_fine import cord
    z = s*Z
    if cut=='raider':
        rider_armour.lames(m,j,p,s,plate,trim,cut)
        p = p+.009*Y-.014*z
    red = cut=='shaman' and plate=='955437'
    # Underwool, tips and guard hairs. The denser collar of the wolf rider
    # stops short of the rolled edge of his leather shoulder plates.
    palette = {
        'raider': ('543727','b18b67','edc699'),
        'royal': ('494047','a59894','eee3d7'),
        'witch': ('2d201e','683933','b08254'),
        'wraith': ('12111a','2d2b37','484555'),
        'reed': ('614423','c5954a','f1cf82'),
        'shaman': ('552416','a8441d','e49536') if red else ('462f26','8c6b51','deb88e')}
    dark,mid,tip = map(colour,palette[cut])
    straw = cut=='reed'
    lengths = {'raider':.87,'royal':.69,'wraith':1.04,
               'reed':1.11,'shaman':.92,'witch':1.09}
    length = lengths[cut]
    def sweep(a,t):
        back = .5-.5*cos(a)
        fan = sin(1.46*t)
        side = .072 if cut=='raider' else .102
        x = cos(a)*(.038+.065*fan)-(.008+.036*back)*t
        y = .068-.025*t-.105*length*t*t
        y += .006*sin(6*a+4*t)-.002*cos(11*a+2*t)
        w = -.042+.045*t+sin(a)*(.016+side*fan)
        if cut in ('shaman','witch','reed'):
            y += .035*(1-t*t)-.038*t*t+.008*sin(3*a+9*t)
            w -= .031*(1-t)
            x += .015*cos(a)*fan
        if cut=='royal':
            # A rounded roll of pale underfur supports the shorter guard hairs.
            y += .022*sin(2.9*t)-.018*t*t
            w -= .013*t
        if cut=='raider':
            # Thicker underwool rolls up alongside the beard at the neckline.
            y += .019*(1-t*t)+.012*cos(4*a+5*t)*t
            w -= .019*(1-t)
            x += .017*cos(a)*fan
        if cut in ('witch','reed','wraith','shaman'):
            x -= .059*back**2*t*t
            y -= .048*back**2*t*t
        return p+v(x,y,s*w)
    def point(t,u):
        return sweep(-.6+4.4*u,.89*t)-.007*Y
    panel(m,j,12,43,point,lambda t,u: dark*(.86+.25*sin(23*u+t)),
          finish=FUR,reverse=s<0)
    # Flatten the locks across their growth direction. Dark roots are
    # visible between successive layers, with a bright rim over the crest.
    wool = cut in ('royal','shaman','raider')
    for layer,count in enumerate((61,67,58,132) if wool else (42,39,33,78)):
        fine = layer==3
        for i in range(count):
            phase = i*6.497+layer*3.41+s*1.72
            a = -.58+4.3*(i+.33+.266*sin(phase*4))/count
            d = cos(a)*X+sin(a)*z
            across = -sin(a)*X+cos(a)*z
            base = (.43,.19,-.02,.16)[layer]+.045*cos(phase*7)
            end = (1.01,.795,.59,.79)[layer]+.062*sin(phase*3.671)
            if fine:
                base += .179*cos(phase*4.285)
                end += .204*sin(phase*1.2)
            if straw:
                end += .19*sin(phase*6)
            width = (.012,.011,.009,.0029)[layer]*(.87+.22*sin(phase*12))
            if straw:
                width *= .53
            elif wool:
                width *= .68
                end -= .09+.098*sin(7*phase)
            crest = (.008,.02,.025,.026)[layer]+.005*sin(phase*9)
            tints = (mid,tip,mid,tip) if red else (mid,mid,tip,tip)
            tint = tints[layer]
            if i%7==2 or i%13==3:
                tint = dark if cut in ('wraith','royal','witch') else tip
            dye = tint*(.78+.22*sin(phase*8))
            twist = .01*sin(phase*2)
            rings = []
            for t,r in [(0,.18),(.18,.86),(.38,1.),(.6,.81),(.77,.54),(.92,.24),(1,.038)]:
                travel = base+(end-base)*t
                lift = crest*sin(t*2.52)-.008*(1-t)**3
                n = (1-.81*travel)*Y+travel*d
                angle = a+.072*sin(phase+4*t)
                if not straw:
                    angle += .34*t*cos(a*.72)
                q = sweep(angle,travel)+lift*n
                if wool:
                    q += .007*sin(phase+9*t)*across+.004*cos(phase*3+12*t)*Y
                q += twist*across*sin(t*5)+.003*cos(phase+4*t)*Y
                if straw:
                    q -= .052*t*t*(1-cos(a))*X
                else:
                    q -= (.027+.012*sin(phase))*t**2*X
                    q += (.009+.014*sin(phase*4.8))*t**3*Y
                    q += .004*sin(8*t+phase)*n
                paint = dark*(1-t)**3+dye*(.34+.67*sin(t*2.56))
                if cut in ('royal','shaman') and not red:
                    # Pale tufts show above and below the recessed dark band.
                    paint *= .89+.29*sin(16*travel+.8*cos(a*7))
                    paint += .18*tip*t*t
                rings.append((q,r*width,r*width*.44,paint))
            m.loft(j,palette[cut][0],rings,5 if fine else 7,FUR,rings[-1][0]-rings[0][0],across)
    if cut=='wraith':
        trophy(m,j,p+v(.018,.009,.115*s),z+.34*X,.535)
    elif cut=='witch':
        for i in range(4):
            a = -.27+.593*i
            q = p+.111*(cos(a)*X+.98*sin(a)*z)+(.023+.027*sin(a)+.008*sin(i*5))*Y
            trophy(m,j,q,cos(a+.11)*X+sin(a+.11)*z,.245+.04*cos(i*4))
            for dx in (-.009,.008):
                cord(m,j,[q+dx*X-.014*Y,q+dx*X+.006*z-.04*Y,
                          q+.018*z-.078*Y+dx*X],[.002,.003,.0008],'b79566',CLOTH,7)
    elif cut in ('shaman','royal','reed'):
        q = p+v(.109,.015,-.042*s)
        out = unit(X+.42*z)
        cord(m,j,[q-.05*X+.009*Y,q-.029*X+.016*Y,q],
             [.007,.008,.006],'593d2e',LEATHER,10,trim)
        if cut=='royal':
            boss(m,j,q,out,.025,trim)
            for i in range(8):
                a = tau*i/8
                d = Y*cos(a)+unit(z-.42*X)*sin(a)
                m.spike(j,IVORY,q+.01*out,q+.021*d+.007*out,.0038,METAL,8)
        else:
            boss(m,j,q,out,.011,trim)
            cord(m,j,[q,q+.012*X-.014*Y,q+.017*X-.042*Y,q+.019*X-.069*Y],
                 [.004,.01,.007,.0008],'bc8556',CLOTH,12,IVORY)


def shoulder(m,j,p,s,plate,cloth,trim,cut):
    z = s*Z
    if cut=='wing':
        succubus.pauldron(m,j,p,s)
        return
    if cut=='tusk':
        bone_pauldron(m,j,p,s)
        return
    if cut in ('royal','raider','shaman','reed','witch','wraith'):
        stole(m,j,p,s,plate,cloth,trim,cut)
        return
    if cut in ('djinn','frost','priest','veil','steel','spirit','warlock','druid'):
        # The sleeve already rounds over the arm under the mantle.
        return
    bone = cut in ('lich','shell')
    shell = BONE if bone else plate
    rider_armour.lames(m,j,p,s,shell,trim,cut)
    if cut=='lich':
        # Sweep each spur from inside the shoulder dome. Their shared
        # root follows the curved lip of the cap over the deltoid.
        from roster.sylvan_detail import cord
        roots = []
        for i in range(4):
            a = .71+i*.568
            d = cos(a)*X+sin(a)*z
            q = p+.044*d+.012*Y
            roots.append(q+.021*Y+.016*d)
            height = (.071,.096,.115,.101)[i]
            m.loft(j,shell,[(q,.014,.013,'92704a'),
                   (q+.013*Y+.009*d,.022,.021,'bc9e73'),
                   (q+.024*Y+.019*d,.019,.018,'ecd1a3'),
                   (q+.039*Y+.028*d-.006*X,.014,.014,'ad8458'),
                   (q+height*.68*Y+.042*d-.014*X,.010,.009,'d6b588'),
                   (q+height*.85*Y+.046*d-.018*X,.005,.006,'f5ddaf'),
                   (q+height*Y+.044*d-.012*X,.0005,.0005,IVORY)],14,8,smooth=3)
        cord(m,j,'c3a071',roots,.009,8,10,5,'ecd3ae')


def hands(m,j,q,held,skin,finish,trim):
    from rider_limbs import palm
    return palm(m,j,q,held,skin,finish,trim)


def arm(m,root,seat,width,s,grip,design,skin,female,armoured,robed):
    from rider_limbs import arms
    return arms(m,root,seat,width,s,grip,design,skin,female,armoured,robed,shoulder,hands)


def cuirass(m,j,seat,s,k):
    """Embossed black iron with a low scallop above the copper waist stays."""
    def surface(t,u):
        a = u*1.67
        h = .099+.082*sin(a)**2+t*(.148+.034*sin(2*a)-.066*sin(a)**2)
        fullness = exp(-((h-.245)/.052)**2)
        flute = .005*cos(18*a+5*t)*max(0,1-t*1.42)
        x = .009+.011*t+(.088+.021*t+flute)*k*cos(a)
        x += .041*fullness*exp(-((a-.56)/.46)**2)
        return seat+v(x,h,s*(.119+.028*t+flute)*k*sin(a))
    panel(m,j,36,45,surface,lambda t,u:'59434a' if t>.5 else '35212a',METAL,s>0)
    for i in range(2):
        path=[surface(t,.075*i+.064*sin(4*t)) for t in np.linspace(0,.48,16)]
        line(m,j,path,'ad6845',.0021)
    line(m,j,[surface(0,u) for u in np.linspace(0,1,29)],'b88054',.003)
    for h in (1.,.959):
        line(m,j,[surface(h,u) for u in np.linspace(0,1,29)],'b88054',.003 if h==1 else .0012)
    for i in range(3):
        line(m,j,[surface(.12+.133*i+.31*u**.7,u) for u in np.linspace(0,.95,23)],
             'ba7950' if i==0 else '766063',.0033)
    for i in range(2):
        line(m,j,[surface(.826-.251*sin(pi*u)+.059*i,.89*u) for u in np.linspace(0,1,25)],
             'be895f' if i==0 else '765047',.002)
    if s==1:
        p=surface(.54,0)
        m.oval(j,'b0744e',p,(.009,.022,.012),16,METAL)
        m.oval(j,'df3d14',p+.007*X,(.006,.014,.006),16,LIGHT)


def add(m,town,role,sex,bone,seat,width,grip):
    from heads import complexion
    female = sex=='female'
    design = DESIGNS[town][int(female)+(2 if role=='magic' and town!='conflux' else 0)]
    plate,cloth,trim,cloak,cut = design
    skin = complexion(town,role,sex)
    armoured = cut in ('sun','ebony','queen','titan','blade','wraith','gog')
    robed = role=='magic' or cut in ('djinn','ivory','wyrm')
    k = .864 if female else 1.
    finish = METAL if armoured or cut in ('shell','leaf','wyrm','ivory','wing') else CLOTH
    neck = k*(.9 if female else 1.05)
    throat = len(m.xyz)
    m.loft(bone,skin,[(seat+v(x,y),r*neck,w*neck) for x,y,r,w in [
           (.012,.285,.069,.07),(.018,.314,.065,.067),(.025,.338,.05,.049),
           (.024,.358,.046,.042),(.024,.378,.043,.039),(.022,.401,.047,.042),
           (.025,.427,.044,.036),(.033,.449,.024,.021)]],
           52,METAL if cut in ('steel','titan') else FLESH,smooth=4)
    if cut not in ('steel','shell','lich','wraith','gog'):
        # Two shallow muscle bands run from behind the ears to the clavicles.
        # Blend their shadow into the recess beneath the jaw.
        points = np.asarray(m.xyz[throat:])-seat
        x,y,z = points.T
        angle = np.arctan2(np.abs(z),x-.027)
        band = angle-(.32+14.8*(y-.313))
        ridge = np.exp(-(band/.24)**2-((y-.371)/.054)**2)
        pit = np.exp(-((band+.31)/.3)**2-((y-.362)/.045)**2)
        x += .0031*ridge*np.cos(angle)
        z += .0031*ridge*np.sign(z)*np.sin(angle)
        m.xyz[throat:] = list(seat+points)
        shade = 1-.48*np.exp(-((y-.397)/.028)**2)-.24*pit+.13*ridge
        m.colours[throat:] = list(np.asarray(m.colours[throat:])*shade[:,None])
    # A continuous torso behind the relief keeps seams closed from above.
    fitted = cut in rider_robes.GOWNS
    if fitted:
        rider_robes.bodice(m,bone,seat,k,design,skin)
    elif cut=='wing':
        m.loft(bone,skin,[(seat+v(x,y),r,w) for x,y,r,w in [
               (0,-.045,.076,.087),(0,.064,.082,.103),(.004,.127,.063,.078),
               (.012,.185,.07,.092),(.019,.226,.083,.101),(.021,.263,.083,.109),
               (.014,.289,.076,.121),(.015,.31,.06,.098),(.019,.329,.046,.048)]],
               48,FLESH,smooth=4)
    else:
        fit = k*(.86 if armoured else 1.)
        m.loft(bone,plate,[(seat+v(x,y),r*fit,w*fit) for x,y,r,w in [
               (0,-.046,.078,.099),(0,-.012,.102,.127),(0,.057,.091,.115),
               (.003,.118,.08,.094),(.01,.17,.091,.109),(.021,.235,.109,.133),
               (.02,.265,.101,.144),(.016,.297,.09,.133),(.019,.326,.071,.089),
               (.026,.34,.058,.059)]],44,finish,smooth=3)
    if armoured:
        rider_armour.chest(m,bone,seat,k,plate,trim,cut)
    if cut in ('leaf','wyrm','ivory','shell','raider'):
        rider_armour.scales(m,bone,seat,k,plate,trim,cut)
    if fitted:
        rider_robes.sash(m,bone,seat,k,cut,trim)
    else:
        belt = plate if cut in ('sun','ebony','blade','queen') else '50392a'
        m.loft(bone,belt,[(seat+Y*h,k*r,k*r*1.136,c) for h,r,c in [
               (.07,.103,BOOT),(.073,.108,trim),(.077,.109,belt),(.082,.109,belt),
               (.103,.109,belt),(.109,.109,belt),(.113,.108,trim),(.116,.102,BOOT)]],
               42,METAL if armoured else LEATHER)
        for i in range(-5,6):
            a = i*.307
            p = seat+v(.11*k*cos(a),.093,.125*k*sin(a))
            if i%3==0:
                m.tube(bone,trim,p-.024*Y,p+.024*Y,.008,n=12,finish=METAL)
            else:
                m.oval(bone,trim,p,(.005,.007,.005),12,METAL)
        boss(m,bone,seat+v(.114*k,.094),X,.023,trim)
    hide = cut in ('tusk','witch','reed','shaman')
    if cut not in ('djinn','wing','gog'):
        if not armoured and not fitted and not hide and cut not in ('leaf','raider','ivory','shell','wyrm'):
            binding(m,bone,seat+v(.017,.298),seat+v(.024,.347),.093*k,cloak,trim,CLOTH)
        if cut in ('leaf','priest','druid','warlock','steel','frost','spirit','veil'):
            rider_robes.cowl(m,bone,seat,k,cloak,trim,cut)
        mantle(m,bone,seat,cut,cloak,trim,width if robed else None)
    if hide:
        from rider_hides import dress
        dress(m,bone,seat,k,design,female)
    if cut=='lich':
        # A cool recess between the ribs and a tapering breastbone.
        m.oval(bone,'164d56',seat+v(.077,.224),(.061,.08,.096),28,CLOTH)
        m.oval(bone,'247985',seat+v(.092,.239),(.043,.058,.075),24,CLOTH)
        m.loft(bone,BONE,[(seat+v(x,y),r,r*1.35) for x,y,r in
               [(.114,.162,.003),(.14,.211,.006),(.146,.26,.009),(.134,.298,.012)]],
               12,FLESH,smooth=3)
    for s in SIDES:
        if cut=='wing':
            succubus.wing(m,bone,seat,s)
            cuirass(m,bone,seat,s,k)
        elif cut in ('ebony','gog','queen','blade','wraith'):
            rider_armour.breast_ribs(m,bone,seat,k,plate,trim,cut,s)
        elif cut=='lich':
            for i,(y,x,w,thickness) in enumerate((
                    (.154,.117,.114,.73),(.171,.125,.129,.88),
                    (.194,.137,.139,.98),(.213,.142,.144,1.08),
                    (.232,.145,.145,1.15),(.253,.146,.137,1.21),
                    (.274,.142,.129,1.14),(.291,.134,.112,.94))):
                sections=[]
                # The last ribs taper away from the sternum, curving down
                # below the costal arch before turning back to the spine.
                for a in np.linspace(max(0,2-i)*.226,1.93,19):
                    h = y+(.036-.002*i)*(1-cos(a))-(.014+.025*exp(-i*.5))*sin(2*a)
                    h += .002*sin(a*3+i*1.6+s)
                    p = seat+v(.013+(x-.013)*cos(a),h,s*w*sin(a))
                    scale = thickness*(.79+.31*sin(1.7*a)+.12*cos(5*a+i))
                    if i<2:
                        scale *= min(1.,.31+4*(a-(2-i)*.226))
                    tint = 'd8c49b' if a<.29 else 'bca584' if a<1.24 else '866e51'
                    sections.append((p,.0062*scale,.00365*scale,tint))
                m.loft(bone,BONE,sections,12,FLESH,sections[-1][0]-sections[0][0],Y,smooth=2)
            for row in range(2):
                for link,a in enumerate(np.linspace(0,1.85,24)):
                    h = .096-.031*row-.034*sin(1.71*a)+.015*cos(a+row)
                    p = seat+v(.116*cos(a),h,.144*s*sin(a))
                    axis = v(-sin(a),0,s*cos(a))
                    up = Y if link%2 else .65*Y+.76*v(cos(a),0,s*sin(a))
                    line(m,bone,[p+.0072*cos(t)*axis+.0045*sin(t)*up
                         for t in np.linspace(0,tau,9)],'d2a460',.00145)
            # The wine-coloured collar rises behind the jaw.
            rim=[]
            for i in range(9):
                a=i*.306
                rim.append(seat+v(.009+.137*cos(a),.31+.108*sin(a*.86),s*.148*sin(a)))
            panel(m,bone,8,9,lambda t,u: (1-t)*(seat+v(.011+.107*cos(u*2.448),
                  .292,s*.123*sin(u*2.448)))+t*rim[round(u*8)],lambda t,u: cloak,reverse=s<0)
            line(m,bone,rim,trim,.004)
        elif not fitted and not hide and cut not in ('sun','leaf','raider','ivory','titan','wyrm'):
            line(m,bone,[seat+v(.028,.325,.104*k*s),seat+v(.109*k,.283,.064*k*s),
                         seat+v(.02+.109*k,.244)],trim,.005)
        thighs(m,bone,seat,width,s,plate,cloth,trim,cut,skin,armoured,robed)
        hand = arm(m,bone,seat,width,s,grip,design,skin,female,armoured,robed)
        if s==-1:
            socket = hand
    rider_robes.fit_drape(m,seat,cut)
    if fitted or hide:
        return socket
    relief = .01 if armoured else .008 if cut in ('shell','wyrm','ivory','raider') else 0
    brooch = seat+v(.021+(.122 if armoured else .109)*k+relief,.24)
    if cut=='sun':
        rider_armour.sun_badge(m,bone,seat,k)
    elif cut in ('wyrm','gog'):
        # A faceted stone set between the two edges of the collar.
        center = seat+v(.149,.278) if cut=='wyrm' else brooch
        m.loft(bone,trim,[(center+d*X,r,r*.68,tint) for d,r,tint in (
               (-.031,.016,'593424'),(-.006,.032,trim),(0,.032,'facd7a'),
               (.004,.025,'63371c'),(.005,.022,'ad4212'),(.011,.013,'ff9620'),
               (.012,.003,'ffe797'))],8,METAL,X,Y)
        m.oval(bone,'ffb630',center+.011*X,(.003,.009,.006),10,LIGHT)
    elif cut not in ('leaf','ebony','raider','ivory','blade','queen','wraith','wing','lich','titan'):
        boss(m,bone,brooch,X,.023,trim)
    return socket
