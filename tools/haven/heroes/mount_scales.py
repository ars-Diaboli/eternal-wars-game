"""Mounted Dragonyte variations in the combat skeleton's original bind space."""
from math import cos, sin, tau

import numpy as np

from roster.drake import close, scute, spine_frame
from roster.dragons import BONE, SCALES
from skin import Z, blend, colour, curved_sections, v


def _tail(m, base, tip, glacier):
    """Transport a continuous scaled taper around the high return arc."""
    path = [(v(-.326,.49),.17), (v(-.524,.438,.013),.151),
            (v(-.724,.421,.047),.136), (v(-.88,.458,.089),.112),
            (v(-.989,.565,.117),.089), (v(-1.01,.71,.123),.071),
            (v(-.963,.836,.121),.056), (v(-.86,.909,.109),.041),
            (v(-.747,.928,.086),.027), (v(-.657,.889,.065),.003)]
    name,parent,_ = m.joints[tip]
    m.joints[tip] = name,parent,path[4][0]
    hide,edge = '56535a','a49584'
    rows = curved_sections([(p,r,r) for p,r in path],6,hide)
    frames = list(spine_frame(rows,Z))
    start = len(m.xyz)
    for i, ((p,r,_,tone), (axis,out,side)) in enumerate(zip(rows,frames)):
        bone = blend(base,tip,np.clip((i-17)/14,0,1))
        for j in range(24):
            a=tau*j/24
            m.point(bone,p+r*(cos(a)*out+sin(a)*side),tone,SCALES)
        if i:
            m.join(start+24*(i-1),24)
    close(m,start,24)
    # Stagger the rows and reduce their spacing along the taper. Scale tips
    # follow the next section of the curve, including on the inside bend.
    for i in [3,6,9,12,15,18,21,24,27,30,33,36,39,42,45,48,50,52]:
        p,r,_,_ = rows[i]
        k = min(i+3,len(rows)-1)
        q,h,_,_ = rows[k]
        bone = blend(base,tip,np.clip((i-17)/14,0,1))
        for j in range(10):
            a=tau*(j+.5*(i%2))/10
            def normal(index):
                _,u,w = frames[index]
                return cos(a)*u+sin(a)*w
            n = normal(i)
            root = p+.88*r*n-.022*frames[i][0]
            end = q+1.16*h*normal(k)
            first = len(m.xyz)
            scute(m,bone,root,end,n,.417*r,hide,edge if glacier else '977965')
            if glacier:
                _round_shield(np.asarray(m.xyz[first:]),m,first,16)


def _round_shield(points,m,first,sides):
    """Round the free end of the shield by broadening the penultimate rows."""
    grid = points.reshape(7,sides,3)
    centre = grid.mean(axis=1)
    width = grid[3]-centre[3]
    for row,gain in ((4,.14),(5,.33),(6,.095)):
        grid[row] += width*gain
        grid[row] -= (centre[row]-centre[3])*.20
    # Frost picks out the rounded rim, preserving the dark root.
    for j in range(5*sides,6*sides):
        m.colours[first+j] = .57*m.colours[first+j]+.43*colour('adafb3')
    m.xyz[first:first+len(points)] = list(points)


def refit_dragonyte(m,glacier,retain):
    base = next(i for i,(name,_,_) in enumerate(m.joints) if name.startswith('Tail'))
    tip = next(i for i,(name,_,_) in enumerate(m.joints) if name.startswith('Train'))
    names = np.array([n.split('_')[0] for n,_,_ in m.joints])[np.asarray(m.bones)[:,0]]
    finish = np.asarray(m.finish)[:,0]
    keep = ~np.isin(names,('Tail','Train'))
    # Combat sculpt uses independent closed pieces for the teeth, chin
    # spurs and each shield. Resize each one from its own attachment.
    tris = np.asarray(m.tris)
    counts = np.bincount(tris.min(1),minlength=len(keep))
    counts -= np.bincount(tris.max(1),minlength=len(keep))
    start = 0
    for end in np.flatnonzero(np.cumsum(counts)==0)+1:
        part = slice(start,end)
        bone = names[start]
        if keep[start] and finish[start]==BONE:
            points = np.asarray(m.xyz[part])
            if bone=='Jaw' or (bone=='Skull' and points[:,1].max()<1.026):
                points = points[0]+(points-points[0])*.39
            elif bone=='Body':
                points = points[0]+(points-points[0])*(.28 if glacier else .62)
            m.xyz[part] = list(points)
        elif (glacier and keep[start] and finish[start]==SCALES
              and end-start in (112,126) and bone not in ('Jaw','Skull')):
            _round_shield(np.asarray(m.xyz[part]),m,start,(end-start)//7)
        start = end
    retain(m,keep)
    _tail(m,base,tip,glacier)
