"""Regional needle atlases, retaining the selected conifer meshes' UVs and cutouts."""
from pathlib import Path
import numpy as np
from PIL import Image

SOURCES = {
    'tree_engelmann_spruce_needles': {
        'tree_blue_spruce': (.79,1.02,1.19),
        'tree_engelmann_spruce': (.91,1.02,.92),
    },
    'tree_mountain_hemlock_leaves': {
        'tree_black_spruce': (.97,.86,.54),
        'tree_subalpine_fir': (.98,1.01,.92),
        'tree_european_larch': (1.34,1.18,.71),
        'tree_western_redcedar': (1.11,1.02,.67),
        'tree_norway_spruce': (.73,.91,.72),
        'tree_silver_fir': (.91,1,1.04),
        'tree_eastern_hemlock': (1,1,.91),
    },
}


def needles(folder):
    root = Path(__file__).resolve().parents[1]/'src/Godot/EternalWars.Godot.Assets/models/nature/textures'
    for source,variants in SOURCES.items():
        with Image.open(root/f'{source}_albedo.png') as image:
            rgba = np.asarray(image.convert('RGBA').resize((1024,1024),Image.Resampling.LANCZOS))
        # Keep the transparent parts of each spray. Break up needle hue in the lit tips.
        light = rgba[:,:,1:2].astype(float)/255
        for name,tint in variants.items():
            rng = np.random.default_rng(sum((i+1)*ord(c) for i,c in enumerate(name)))
            patch = Image.fromarray(rng.normal(0,.086,(48,48)).astype('f'))
            variation = np.array(patch.resize((1024,1024)))+rng.normal(0,.044,light.shape[:2])
            colour = rgba[:,:,:3]*np.array(tint)*(1+variation[:,:,None]+.17*(light-.45))
            pixels = np.dstack((colour.clip(0,255).astype('u1'),rgba[:,:,3]))
            Image.fromarray(pixels).save(folder/f'{name}_albedo.png')
