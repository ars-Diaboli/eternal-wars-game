"""Broken stone faces, mineral staining and slope deposits for scenery only."""
import numpy as np

from landscape_finish import sky_access


def weather(p, volcanic=False):
    points, normals, uv, tint = map(np.array, zip(*p.vertices))
    x, y, z = points.T.copy()
    # Correlated displacement keeps the two sides of each material seam together.
    bedding = y+.163*x-.087*z+.031*np.sin(8*x+3*z)
    fault = np.sin(7*x+5*z+.84*np.sin(y*4))
    split = np.sin(14*x-19*z+6*y)
    wave = np.sin(bedding*17+fault)
    wear = np.clip(y*7, 0, 1)
    amount = .012 if volcanic else .033
    points[:, 0] += amount*(fault+wave+.37*split)
    points[:, 2] += amount*(np.sin(8*y+11*x)+.53*split)
    points[:, 1] += amount*wear*(np.sin(7*z+5*x)+.51*split)
    sky = sky_access(points, p.faces)
    slope = np.clip(normals[:, 1], 0, 1)
    # Thin sheltered joints, windward streaks and a splash line.
    luma = (tint @ [.2126, .7152, .0722])[:, None]
    tint = .65*tint+.35*luma
    tint *= (.94+.093*split+.086*wave+.105*fault)[:, None]
    tint *= (.56+.44*sky)[:, None]
    if volcanic or p.kind == "caldera":
        # Grey ash settles on horizontal surfaces. Recesses keep a red iron stain.
        ash = slope**2*(.64+.24*fault+.12*split)
        tint = tint*(1-.59*ash[:, None])+ash[:, None]*[.226, .213, .194]
        tint += (np.maximum(0, -wave-.45)*(1-sky))[:, None]*[.276, .041, .009]
    elif p.kind in ("arete", "frost", "serac"):
        # Mask snow off sheer faces even on the summit.
        cover = np.clip((slope-.41)*2+.29*wave+.22*wear, 0, 1)
        tint *= (.39+.34*slope[:, None])
        tint += cover[:, None]*[.251, .286, .314]
    elif p.kind in ("pasture", "roots", "fen", "reef"):
        moss = np.clip(.62*slope+.29*fault+.27*split-.13, 0, .8)
        tint = tint*(1-moss[:, None])+moss[:, None]*[.119, .153, .043]
    else:
        tint *= (.87+.18*np.sin(bedding*23)+.09*slope)[:, None]
    tint *= (.54+.46*wear)[:, None]
    p.vertices = list(zip(points, normals, uv, tint))
