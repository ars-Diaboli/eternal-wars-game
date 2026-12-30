"""Transfer facial detail from the project's portrait textures to the bind mesh."""
from pathlib import Path

import numpy as np

from compare_renders import read_rgb


ICONS = Path(__file__).resolve().parents[3] / 'src/Godot/EternalWars.Godot.Assets/textures/ui/heroes'

# The centreline, projected pupil line and outer cheek on a 256-unit square.
# Stations descend through the forehead, arch, eye, cheekbone, nose, lip, chin.
# Coordinates are for the unoccluded half of each portrait, measured separately
# to account for the original yaw and pitch. The head itself remains sculpted.
STUDIES = {
    'academy.nadia': (
        (94,116,132,44),(90,114,133,56),(87,114,139,73),(84,114,142,85),
        (78,110,144,97),(88,110,142,117),(90,107,129,140)),
    'academy.raziya': (
        (69,91,105,46),(65,90,110,59),(63,93,123,74),(60,94,128,84),
        (55,90,127,97),(65,89,125,117),(69,87,111,141)),
    'haven.maren': (
        (89,105,117,49),(84,105,123,67),(82,105,128,81),(80,105,132,94),
        (74,104,137,107),(86,104,139,127),(92,106,129,148)),
    'haven.rowena': (
        (99,118,129,36),(96,117,135,56),(94,118,140,71),(92,123,144,84),
        (86,118,147,98),(98,117,146,118),(104,119,135,143)),
    'sylvan.sylvara': (
        (173,158,150,41),(181,162,143,54),(183,163,138,68),(189,162,133,80),
        (198,163,127,93),(186,161,124,114),(181,162,144,141)),
    'sylvan.calen': (
        (177,157,150,43),(179,158,141,60),(182,156,133,72),(184,153,129,86),
        (188,157,124,98),(177,152,119,119),(170,151,134,141)),
    'dungeon.shyrran': (
        (185,168,155,41),(184,166,146,56),(187,166,140,69),(194,165,134,82),
        (204,166,127,96),(189,163,125,116),(181,160,139,141)),
    'stronghold.borka': (
        (98,118,140,38),(91,116,146,57),(87,115,157,71),(85,118,163,82),
        (78,117,162,93),(94,119,154,111),(102,120,143,139)),
    'academy.magnus': (
        (165,144,129,38),(164,144,124,56),(165,145,115,69),(171,144,110,80),
        (180,145,111,90),(171,141,116,115),(168,145,130,141)),
    'stronghold.mazga': (
        (155,142,132,61),(161,142,131,75),(163,140,125,87),(165,140,121,94),
        (169,140,119,102),(169,141,117,118),(168,146,130,135)),
    'stronghold.shara': (
        (90,109,122,56),(86,112,129,70),(83,114,137,84),(82,115,142,97),
        (80,113,143,109),(89,114,141,127),(97,114,128,149)),
    'academy.seraphine': (
        (95,111,119,39),(92,113,128,59),(89,115,134,78),(86,116,141,91),
        (79,112,143,104),(93,114,139,126),(96,115,126,150)),
}

PAINT = {
    'haven': (None,'haven.maren',None,'haven.rowena'),
    'sylvan': ('sylvan.calen','academy.seraphine','academy.magnus','sylvan.sylvara'),
    'academy': ('sylvan.calen','academy.raziya','academy.magnus','academy.seraphine'),
    'dungeon': ('dungeon.shyrran','haven.rowena','sylvan.calen','sylvan.sylvara'),
    'stronghold': ('stronghold.borka','stronghold.mazga','academy.magnus','stronghold.shara'),
    'inferno': (None,'stronghold.shara',None,'stronghold.mazga'),
    'dragon-utopia': ('academy.magnus','haven.rowena'),
    'swamp-bestiary': (None,None,None,'stronghold.shara'),
    'necropolis': (None,'academy.seraphine',None,'haven.rowena'),
    'conflux': (None,None,None,'academy.nadia'),
}


def paint(pigment,town,index,profile,y,z,front):
    """Bake surface colour into the vertices. Discard studio lighting and hair."""
    name = PAINT[town][index]
    rgb = read_rgb(ICONS/f'icon_hero_{name}.png').astype(float)/255
    src = np.array(STUDIES[name])[::-1]
    knots = [-61,-39.6-.61*profile.bridge_length,-23,-10,0,9,28]
    mid,pupil,edge,height = (np.interp(y,knots,line) for line in src.T)
    span = np.abs(z)
    # Stagger the fine detail on the far cheek. Do not duplicate a portrait scar.
    far = (z<0)*np.minimum(span/19,1)
    q = span/profile.spacing
    u = mid+(pupil-mid)*np.minimum(1,q)+(edge-pupil)*np.maximum(0,(span-profile.spacing)/(43-profile.spacing))
    v = height-profile.tilt*(q-1)*np.exp(-(y/10)**2)+1.85*far
    v += .71*np.sin(.29*z+.17*y)*far
    u,v = u*rgb.shape[1]/256,v*rgb.shape[0]/256
    a,b = u.astype(int),v.astype(int)
    fu,fv = (u-a)[...,None],(v-b)[...,None]
    def sample(i,j):
        x,y = a+i,b+j
        top = rgb[y,x]*(1-fu)+rgb[y,x+1]*fu
        low = rgb[y+1,x]*(1-fu)+rgb[y+1,x+1]*fu
        return top*(1-fv)+low*fv
    px = sample(0,0)
    # Extract the pigment at two frequencies to avoid imprinting the donor's
    # shadows or specular highlights on a moving head.
    local = sum(sample(i,j) for i in (-4,0,4) for j in (-4,0,4))/9
    broad = sum(sample(i,j) for i in (-12,0,12) for j in (-12,0,12))/9
    detail = np.log((.14+px)/(.14+local))
    tone = np.log((.21+local)/(.21+broad))
    mask = np.clip((44-span)/9,0,1)*np.clip(front*2,0,1)
    mask *= np.clip((30-y)/11,0,1)*np.clip((y+61)/10,0,1)
    # The lids, nostril cups and lips have their own geometry and paint.
    mask *= 1-np.exp(-((span-profile.spacing)/13)**4-(y/5.6)**4)
    mask *= 1-np.exp(-(span/16)**4-((y+26)/6.7)**4)
    mask *= 1-np.exp(-(span/20)**4-((y+40)/7.6)**4)
    if name in ('stronghold.borka','academy.magnus'):
        mask *= np.clip((y+33)/13,0,1)
    if name=='sylvan.calen':
        # His cheek markings belong to the individual, not every ranger.
        mask *= .32+.68*np.clip((y+6)/7,0,1)
    if name in ('stronghold.mazga','stronghold.shara'):
        mask *= 1-.86*np.exp(-((span-29)/13)**2-((y+24)/15)**2)
    density = np.clip(1.08*detail+.94*tone,-.35,.27)
    pigment *= np.exp(density*(mask*(1-.41*far))[...,None])
    if town=='stronghold' and index in (0,1,3):
        # A brushed ochre stroke across each cheekbone. Wind the pigment
        # around the cheek arch, letting the skin show through near the ear.
        height = y+12.6-.28*(span-26)-.023*z
        stroke = np.exp(-((span-29)/13.4)**4-(height/4.15)**4)
        stroke += .58*np.exp(-((span-33)/9)**4-((height+4.9)/1.77)**2)
        if index==1:
            # Two narrow stripes emerge below the braided hairline.
            for d in (-4.2,3.8):
                stripe=np.exp(-((z-d-.13*(y-23))/2.07)**2)
                stroke+=stripe*np.clip((y-12-.49*d)/11,0,1)*np.clip((46-y)/9,0,1)
        coverage=np.clip(stroke*front*(1+.11*np.sin(3.2*y+.28*z)),0,1)
        pigment *= 1+coverage[...,None]*np.array([-.235,-.762,-.712])
    if town=='swamp-bestiary':
        # Strengthen the planes of the weathered shaman's face under the fan.
        light=np.exp(-((y+14-.32*(span-26))/5.3)**2-((span-25)/13)**2)
        sun=np.exp(-((y+8)/29)**2-((span-21)/21)**2)
        pigment*=1+front[...,None]*(light[...,None]*.24+sun[...,None]*[.18,.086,.036])
