"""Folded wool, a frayed selvedge and the pose of the fallen adventurer."""
from math import cos, sin

from pickup_parts import color, faces


def mantle():
    # Pin a short edge under the collar, then fan the cloth out past one arm.
    # Each course is (progress, half width, sideways drift, height, fold depth).
    course = [(0, .099, -.012, .008, .015), (.106, .178, -.012, .016, .023),
              (.245, .219, -.044, .014, .022), (.382, .278, -.058, .009, .021),
              (.54, .298, -.081, .006, .016), (.72, .306, -.096, .004, .011),
              (.86, .310, -.111, .003, .010), (.915, .305, -.118, .004, .009),
              (.94, .307, -.121, .003, .009), (1, .308, -.124, .002, .005)]
    # A doubled fold inside the binding leaves narrow piping at either edge.
    extra = [(.052, .149, -.016, .009, .027), (.19, .207, -.026, .012, .028),
             (.32, .257, -.044, .008, .022), (.46, .291, -.067, .007, .019),
             (.62, .306, -.087, .006, .013), (.805, .304, -.105, .004, .01),
             (.90, .306, -.115, .002, .009), (.95, .306, -.121, .002, .006)]
    course = sorted(course+extra)
    segments = 22
    strips = []
    for i in range(segments+1):
        u = 2*i/segments-1
        # The train is dragged towards the left foot. The cut edge is torn
        # between seams. Keep the hanging ends attached to the edging.
        start = -.277 + .045*abs(u)
        stop = .256-.105*u+.040*cos(u*6.2) + .019*sin(u*11)
        tear = -.014+.023*sin(i*7.14)+.006*sin(i*5.2)
        if i in (3, segments-5):
            tear -= .041
        strip = []
        for t, w, drift, y, fold in course:
            ripple = sin(17*u+3*t)*.38+sin(25*u-2*t)*.62
            x = drift+w*u + .012*sin(t*8+u*5)*t
            z = start+(stop-start)*t+.012*sin(8*u-6*t)*t
            z += tear if t == 1 else min(0,tear)*t**9
            h = y + fold*(.52+.48*ripple) + .002*cos(11*u+7*t)
            strip.append((x, max(.0001,h), z))
        strips.append(strip)
    for i,(a,b) in enumerate(zip(strips,strips[1:])):
        for j,(t,*_) in enumerate(course[:-1]):
            hem = t == .915
            wear = .82+.13*cos(i*2.7+j*.38)+.08*sin(i*3.1)
            hue = "b47d48" if hem else "53192a" if t in (.90,.94) else "85263c"
            if hem and i in (2,6,segments-4):
                hue = "702232"
            faces.append(([a[j],a[j+1],b[j+1],b[j]],color(hue)*wear,"cloth"))


def remains(detailed=True):
    from pickup_remains import armour_and_limbs
    from pickup_skull import fallen_head

    mantle()
    armour_and_limbs(detailed)
    fallen_head(detailed)
