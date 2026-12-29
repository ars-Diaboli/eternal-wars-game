"""Layered hide, mail and forged equipment for the two neutral Thanes."""
from math import cos, sin, tau

import numpy as np

from roster.academy_sculpt import Forge
from skin import (BLUE, BRONZE, CLOTH, EDGE, FUR, GOLD, LIGHT, MAIL, METAL, PALE,
                  SIDES, STEEL, TEAM, X, Y, Z, blend, unit, v)

BRASS, HIDE = 13, 7
SLATE, RECESS, TRIM = '615557', '312829', 'c39b61'


def polearm(m, joint, p, axis, storm):
    """Turned socket and peened cap. The hammer cheeks and axe blades share
    the same local axes so the runes, chasing and the hands line up."""
    normal = unit(np.cross(axis,Y))
    edge = unit(np.cross(normal,axis))
    center = p+.485*axis
    m.loft(joint,'64422d',[(p+t*axis,r,r,col) for t,r,col in [
        (-.445,.019,SLATE),(-.442,.031,TRIM),(-.433,.034,EDGE),(-.417,.035,SLATE),
        (-.402,.032,TRIM),(-.39,.025,RECESS),(-.371,.024,'643c29'),(.38,.026,'563629'),
        (.397,.043,TRIM),(.408,.048,SLATE),(.424,.055,BRONZE),(.438,.056,EDGE),
        (.46,.058,SLATE),(.535,.061,SLATE),(.554,.061,TRIM),(.562,.056,EDGE),
        (.574,.045,SLATE),(.578,.022,TRIM)]],36,HIDE,axis,normal)
    for t in (-.39,-.263,-.112,.113,.276,.373):
        m.loft(joint,BRONZE,[(p+(t+d)*axis,r,r,col) for d,r,col in [
            (-.009,.026,RECESS),(-.006,.032,TRIM),(-.004,.033,EDGE),
            (.001,.032,SLATE),(.005,.033,TRIM),(.009,.027,RECESS)]],26,BRASS,axis,normal)
    if storm:
        # Chamfered square striking faces, recessed central die and a fitted
        # band on either end. Use flat faces between the narrow bevels.
        sections = [(-.175,.084,STEEL),(-.169,.092,PALE),(-.159,.094,SLATE),
                    (-.141,.095,SLATE),(-.139,.099,TRIM),(-.132,.099,EDGE),
                    (-.124,.097,BRONZE),(-.12,.091,RECESS),(-.107,.09,SLATE),
                    (-.099,.089,TRIM),(-.094,.088,RECESS),(-.082,.088,'554d50')]
        profile = [(t,r,r,col) for t,r,col in sections]
        profile += [(-t,r,r,col) for t,r,col in reversed(sections)]
        start = len(m.xyz)
        m.loft(joint,SLATE,[(center+t*edge,d,w,c) for t,d,w,c in profile],
               48,BRASS,edge,normal)
        for i in range(len(profile)*48):
            a = tau*(i%48)/48
            k = start+i
            scale = (abs(cos(a))**9+abs(sin(a))**9)**(-1/9)
            m.xyz[k] += profile[i//48][1]*(cos(a)*normal+sin(a)*axis)*(scale-1)
        for s in SIDES:
            c = center+.09*s*normal
            for f in (.055,.076):
                line = [c+(z*axis+y*edge)*f for z,y in ((1,0),(0,1),(-1,0),(0,-1),(1,0))]
                for a,b in zip(line,line[1:]):
                    m.tube(joint,TRIM,a,b,.004,n=12,finish=BRASS)
            m.sun(joint,c+.002*s*normal,s*normal,.051,rays=6)
            m.oval(joint,'8fcdfb',c+.012*s*normal,(.012,.013,.012),14,LIGHT)
    else:
        # A continuous hollow grind from the socket to the sharpened silver
        # edge, with the hooked lower beard drawn past the shaft.
        for s in SIDES:
            scale = 1 if s<0 else .69
            start = len(m.xyz)
            for t in np.linspace(-1,1,55):
                outer = .24-.055*t*t
                inner = .015+.169*(1-(1-t*t)**2.8)
                h = .187*t-.019*t*t
                thickness = min(.034,.32*(outer-inner))
                for d,z,col in [(0,-.8,TRIM),(.065,-1,SLATE),(.56,-.92,STEEL),
                                (.82,-.63,SLATE),(.836,-.62,PALE),(.976,-.14,STEEL),
                                (1,0,PALE),(.976,.14,STEEL),(.836,.62,PALE),
                                (.82,.63,SLATE),(.56,.92,STEEL),(.065,1,SLATE),(0,.8,TRIM)]:
                    m.point(joint,center+scale*(h*axis+s*(inner+d*(outer-inner))*edge)
                            +s*z*thickness*normal,col,BRASS)
            for i in range(54):
                m.join(start+13*i,13)
            for end in (0,54):
                k = start+end*13
                for i in range(1,12):
                    tri = (k,k+i,k+i+1)
                    m.tris.append(tri if end else tri[::-1])


def wrap(m, joint, storm):
    """Asymmetric fur mantle or a deep blue travelling cloak. Two faces
    meet on a folded hem and share the moving mantle's rotation."""
    n = 92
    rows = (0,.008,.016,.028,.063,.071,.085,*np.linspace(.1,1,28))
    first = len(m.xyz)
    for j,u in enumerate(rows):
        for i in range(n):
            a = tau*i/n
            wave = sin(11*a+2*u)+.56*cos(17*a-3*u)
            drop = .18+.052*sin(3*a)+.026*wave if storm else .68+.035*wave
            p = v(-.109*u-(.384 if storm else .222)*(1-u)
                  +(.067+.019*wave)*cos(a)-.065*sin(tau*u/2),
                  .988*u+drop*(1-u),-(.202*u+.319*(1-u))*sin(a))
            c = ('142350' if j in (0,3,6) else TRIM if j in (1,2,4,5) else '213673'
                 ) if storm else ('463c37' if j<3 else '786859')
            k = m.point(joint,p,c,CLOTH if storm else FUR)
            m.colours[k] *= .87+.15*wave
        if j:
            m.join(first+(j-1)*n,n)
    if not storm:
        for i in range(2*n):
            p = m.xyz[first+(i//n+2)*n+i%n]
            d = v(cos(i*tau/n),0,-sin(i*tau/n))
            tip = p+.031*d-.046*Y+.014*sin(21*i)*Y
            m.vane(joint,p+.023*Y,tip,.014,d,'90806e','54463f',FUR,.36)
    # A small heraldic ribbon on each outside seam.
    for s in SIDES:
        seam = n//4 if s<0 else 3*n//4
        for j in range(len(rows)):
            for side in SIDES:
                p = m.xyz[first+j*n+seam+side]
                k = m.point(joint,p+.005*s*Z,BLUE,TEAM)
            if j:
                m.tris.extend([(k-3,k-2,k),(k-3,k,k-1)])


def outfit(m, mantle, storm):
    wrap(m,mantle,storm)
    forge = Forge(m,True)
    forge.plate,forge.trim,forge.bright = SLATE,TRIM,'ead1a2'
    # Belt plates attached at the root and a flexible underlayer of rings.
    forge.shell(0,v(0,.587),[(-.052,.188,.223,RECESS),(-.047,.19,.228,TRIM),
                (-.041,.19,.227,EDGE),(-.037,.188,.226,SLATE),(.037,.175,.2,SLATE),
                (.042,.176,.201,TRIM),(.047,.172,.2,EDGE),(.05,.161,.193,RECESS)],n=64)
    forge.studs(0,v(0,.584),.184,.216,18)
    m.loft(0,'554d47',[(v(0,.357),.197,.285),(v(0,.38),.194,.281),
           (v(0,.462),.183,.239),(v(0,.541),.156,.21)],76,MAIL,folds=.045)
    for s in SIDES:
        # Scalloped plates descend independently on each thigh.
        thigh = next(i for i,(name,_,p) in enumerate(m.joints) if name.startswith('Thigh_') and p[2]*s>0)
        shin = thigh+1
        knee,ankle = m.joints[shin][2],m.joints[shin+1][2]
        for row in range(3):
            for j,(u,d,color) in enumerate([(0,-.004,RECESS),(.025,.003,TRIM),
                    (.069,.005,EDGE),(.1,.004,BRONZE),(.13,.003,RECESS),
                    (.23,.004,SLATE),(.66,0,'776a60'),(.97,-.003,SLATE),(1,-.005,RECESS)]):
                for i,a in enumerate(np.linspace(-1.39,1.39,51)):
                    h = .482-row*.062+.093*u-.036*cos(a)**6*(1-u)
                    r = .225+.023*row-.026*u+d
                    p = v((.188+.013*row-.019*u+d)*sin(a),h,s*(.064+r*cos(a)))
                    k = m.point(thigh,p,color,BRASS if storm else HIDE)
                    if j and i:
                        tris = [(k-52,k-51,k),(k-52,k,k-1)]
                        m.tris.extend(tris if s>0 else [t[::-1] for t in tris])
            for a in (-1.18,0,1.18):
                n = v(sin(a),0,s*cos(a))
                p = v((.19+.013*row)*sin(a),.502-row*.062-.029*cos(a)**6,
                      s*(.292+.023*row)*cos(a)+s*.064*(1-cos(a)))
                forge.boss(thigh,p,n,.008)
        for i in range(3):
            a = .12+i*.31
            c = ankle*(1-a)+knee*a
            r = (.081 if storm else .073)+.021*a
            m.loft(shin,SLATE,[(c+h*Y,r+d,r+d,col) for h,d,col in [
                (-.014,-.006,RECESS),(-.012,.002,TRIM),(-.009,.003,EDGE),
                (.009,.003,SLATE),(.012,.002,TRIM),(.014,-.006,RECESS)]],
                40,BRASS if storm else HIDE,unit(knee-ankle))
        fore = next(i for i,(name,_,p) in enumerate(m.joints) if name.startswith('Forearm_') and p[2]*s>0)
        elbow,hand = m.joints[fore][2],m.joints[fore+1][2]
        # Each row of the fluted vambrace follows the two existing arm bones.
        direction = unit(hand-elbow)
        for i in range(3):
            t = .28+.157*i
            r = .099-.009*i
            m.loft(fore,SLATE,[(elbow+t*(hand-elbow)+direction*h,r+d,r+d,col,
                blend(fore,fore+1,t+h/np.linalg.norm(hand-elbow))) for h,d,col in [
                (-.01,-.006,RECESS),(-.006,.001,TRIM),(-.003,.002,EDGE),
                (.003,.002,TRIM),(.007,0,RECESS),(.013,0,SLATE),
                (.046,-.004,'80756c'),(.06,-.008,SLATE)]],44,BRASS,direction,Z,folds=.022)
