"""Pandora's Box. A sealed octagonal reliquary, facing +Z."""
from math import cos, pi, sin, tau

from pickup_parts import bark, bronze, color, dark, faces, iron, rand, rotate, ruby, sides


def pandora():
    shadow, brass, gold, edge = "392923", "765741", "ae884b", "e1b572"

    def panel(points, tint, finish=bronze):
        faces.append((points, color(tint)*rand(.89, 1.07), finish))

    def band(lo, hi, tint, finish=bronze):
        for i in range(len(lo)):
            panel([lo[i-1], lo[i], hi[i], hi[i-1]], tint, finish)

    # Broad blued plates with a shallow fold down the middle. Pinch the
    # blackwood gasket between two bevelled hoops at the sealed joint.
    for j, (y, r, tint, finish) in enumerate([
        (0,.128,shadow,bronze), (.017,.145,brass,bronze), (.036,.145,gold,bronze),
        (.049,.137,shadow,bronze), (.256,.318,"373446",iron),
        (.268,.34,brass,bronze), (.289,.34,gold,bronze), (.296,.331,edge,bronze),
        (.316,.331,"372020",bark), (.32,.344,shadow,bronze),
        (.342,.344,brass,bronze), (.351,.327,gold,bronze),
        (.512,.17,"252534",dark), (.58,.107,"343347",iron)]):
        ring = []
        for i in range(16):
            radius = .905*r if i%2 and j else r
            ring.append((sin(i*pi/8)*radius, y, cos(i*pi/8)*radius))
        if j:
            band(row, ring, tint, finish)
        else:
            panel(ring[::-1], "332636", dark)
        row = ring
    panel(row, "181524", dark)

    # Hammered ribs and the paired lancets. Each section runs across a
    # raised arris from one recessed edge of the strap to the other.
    def rib(sections, dyes, raised=False):
        for j, (x, y, z, w, relief) in enumerate(sections):
            rim = [(x+u*w, y+lift*relief, z+lift*relief)
                   for u, lift in ((-1,-.28),(-.74,.61),(0,1),(.74,.61),(1,-.28))]
            if raised:
                # Fold the raised points back to give the blades solid backs.
                rim.extend((x+u*w, y-.54*w, z-d*w)
                           for u, d in ((.67,.67),(0,1),(-.67,.67)))
                if not j:
                    panel(rim[::-1], shadow)
                else:
                    for k in range(4,8):
                        panel([last[k], last[(k+1)%8], rim[(k+1)%8], rim[k]], brass)
            if j:
                for k, tint in enumerate(dyes):
                    panel([last[k], last[k+1], rim[k+1], rim[k]], tint)
            last = rim
        if raised:
            panel(rim, gold)

    for i in range(8):
        start = len(faces)
        rib([(0,.018,.137,.024,.009), (0,.062,.148,.014,.013),
             (0,.222,.29,.018,.014), (0,.266,.336,.039,.017),
             (0,.309,.338,.046,.017), (0,.347,.33,.041,.018),
             (0,.403,.277,.023,.023), (0,.499,.182,.014,.017),
             (0,.563,.121,.023,.019)], (shadow, gold, brass, shadow))
        if i and i != 5:
            for s in sides:
                rib([(s*.024,.339,.33,.016,.009), (s*.079,.37,.277,.012,.014),
                     (s*.056,.441,.214,.009,.012), (s*.016,.509,.166,.012,.01)],
                    (shadow, brass, gold, shadow))
            # A pointed finial rises from the shoulder of each clasp.
            rib([(0,.283,.347,.018,.011), (0,.351,.344,.037,.016),
                 (0,.415,.314,.023,.018), (.011*sin(i),.455+.035*cos(i*2),.276,.004,.003)],
                (brass, edge, gold, shadow), raised=True)
        rotate(start, i*pi/4)

    # A cabochon under heavy, pointed lids. Keep the pupil large enough
    # that the red remains visibly divided at normal travel zoom.
    for j, (y, w, d, tint, finish) in enumerate([
        (.49,.12,.089,"281922",dark), (.568,.186,.118,shadow,bronze),
        (.606,.202,.131,"353336",iron), (.628,.183,.121,"69625a",iron),
        (.636,.165,.108,"484142",iron), (.647,.151,.048,"30282b",iron),
        (.631,.143,.046,"301224",dark), (.644,.112,.035,"de0f30",ruby),
        (.652,.067,.029,"fb3235",ruby)]):
        rim = [(w*sin(a), y, d*cos(a)*(1-.37*sin(a)**2))
               for a in (i*tau/20 for i in range(20))]
        if j:
            band(row, rim, tint, finish)
        row = rim
    panel(row, "e92131", ruby)
    for j, (y, w, d) in enumerate([(.639,.019,.036),(.654,.014,.027),(.657,.008,.022)]):
        rim = [(w*sin(i*pi/4), y, d*cos(i*pi/4)) for i in range(8)]
        if j:
            band(row, rim, "100b18", dark)
        row = rim
    panel(row, "090812", dark)
    for s in sides:
        # Claws grip the two pointed ends of the bezel.
        start = len(faces)
        rib([(0,.518,.162,.026,.013), (0,.581,.178,.035,.02),
             (0,.616,.176,.027,.014), (0,.637,.142,.006,.003)],
            (shadow, gold, edge, brass), raised=True)
        rotate(start, s*pi/2)

    # Cast funerary mask. Tilt the brow and sockets towards the map camera.
    mask = len(faces)
    for j, (y, w, depth, tint) in enumerate([
        (-.124,.024,.035,shadow),(-.099,.054,.054,brass),(-.067,.073,.06,gold),
        (-.014,.093,.065,brass),(.016,.095,.052,gold),(.048,.091,.068,edge),
        (.091,.086,.055,gold),(.117,.052,.04,brass)]):
        rim = [(w*sin(i*tau/12), y, depth*cos(i*tau/12)) for i in range(12)]
        if j:
            band(row, rim, tint)
        else:
            panel(rim[::-1], shadow)
        row = rim
    panel(row, brass)
    for s in sides:
        socket = [(s*x,y,z) for x,y,z in [
            (.012,.026,.064),(.039,.042,.063),(.079,.029,.045),
            (.056,.007,.055),(.029,.006,.062)]]
        socket = socket[::-s]
        band([(x,y,z-.025) for x,y,z in socket], socket, shadow)
        panel(socket, "1e151b", dark)
        # The cheek and brow catch opposing planes of light.
        for cheek, crest in [
                ([(.022,.0,.057),(.043,-.043,.044),(.082,-.015,.026),(.084,.014,.026)],
                 (.056,-.005,.06)),
                ([(.004,.021,.065),(.042,.041,.067),(.085,.028,.046),(.051,.063,.042)],
                 (.037,.052,.075))]:
            outline = [(s*x,y,z) for x,y,z in cheek][::s]
            x, y, z = crest
            for i, tint in enumerate((brass, shadow, brass, gold)):
                panel([outline[i-1], outline[i], (s*x,y,z)], tint)
        rib([(s*.076,-.065,.024,.006,.01), (s*.092,.015,.013,.018,.022),
             (s*.106,.086,.013,.019,.016), (s*.127,.163,-.017,.002,.008)],
            (shadow, gold, edge, brass), raised=True)
    rib([(0,-.045,.06,.021,.014),(0,-.027,.058,.018,.038),
         (0,.024,.051,.011,.022),(0,.105,.032,.029,.013),(0,.171,-.002,.007,.01)],
        (shadow, edge, gold, brass))
    panel([(-.036,-.071,.053),(0,-.073,.064),(.036,-.071,.053),
           (0,-.062,.066)], "422119", bark)
    rotate(mask, -.89, 0)
    for pts, *_ in faces[mask:]:
        pts *= .75
        pts += (0,.385,.299)
