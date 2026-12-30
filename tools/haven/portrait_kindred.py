"""Portrait planes in fitted skull space. Keep the two mesh tiers on the same field."""
import numpy as np


# Millimetres at unit workshop scale. Locate the cornea (or the corresponding
# plane on a blind mask), then the malar span and vertical scale of the face.
# The skull joint often sits at the upper neck, well behind the eyes.
_LANDMARKS = {}


def _register(names, kind, front, level, eye, breadth, height, temple):
    for name in names.split():
        _LANDMARKS[name] = (kind, front, level, eye, breadth, height, temple)


_register('satyr satyr-warrior', 'rugged', 75, 58, 21, 55, 66, .96)
_register('gremlin gremlin-master', 'gaunt', 128, 95, 43, 82, 64, .94)
_register('gargoyle obsidian-gargoyle', 'beast', 188, 3, 54, 105, 94, .94)
_register('iron-golem animated-armor', 'visor', 92, 63, 0, 94, 93, .93)
_register('golden-golem', 'visor', 99, 137, 0, 95, 96, .91)
_register('djinn', 'rugged', 84, 132, 25, 68, 87, .92)
_register('djinn-sultan', 'fine', 64, 117, 21, 57, 72, .95)
_register('naga naga-queen', 'fine', 54, 90, 17, 47, 60, .98)
_register('skeleton skeleton-warrior', 'bone', 119, 47, 27, 63, 71, .90)
_register('lich arch-lich', 'bone', 114, 47, 27, 63, 71, .93)
_register('zombie', 'gaunt', 121, 75, 20, 57, 70, .92)
_register('flesh-golem', 'rugged', 183, 105, 30, 83, 106, .95)
_register('mummy', 'gaunt', 101, 66, 25, 59, 77, .92)
_register('wight', 'bone', 120, 62, 24, 60, 67, .97)
_register('wraith', 'bone', 101, 60, 24, 60, 67, .97)
_register('imp familiar', 'gaunt', 54, 70, 21, 57, 68, .94)
_register('devil arch-devil', 'rugged', 54, 70, 21, 57, 68, .98)
_register('horned-demon horned-overseer', 'beast', 193, 10, 71, 108, 108, .98)
_register('tormentor lacerator', 'blind', 157, 30, 54, 100, 91, .94)
_register('succubus succubus-mistress', 'fine', 47, 66, 18, 48, 65, .96)
_register('pit-fiend pit-lord', 'beast', 183, 0, 69, 101, 88, .94)
_register('juggernaut ravager', 'beast', 171, 25, 76, 115, 116, .96)
_register('troglodyte deep-troglodyte', 'blind', 191, -22, 50, 81, 76, .93)
_register('medusa putrid-medusa', 'fine', 56, 132, 21, 55, 73, .95)
_register('minotaur minotaur-guard', 'beast', 131, 39, 107, 146, 132, .95)
_register('shadow-horror shadow-reaper', 'blind', 110, 30, 46, 79, 84, .93)
_register('goblin hobgoblin', 'gaunt', 129, 66, 42, 91, 80, .93)
_register('harpy fury', 'fine', 102, 81, 21, 54, 72, .94)
_register('orc orc-berserker', 'rugged', 120, 72, 41, 90, 84, .94)
_register('wolf-rider wolf-raider', 'gaunt', 126, 27, 30, 65, 64, .94)
_register('ogre', 'rugged', 133, 67, 49, 109, 86, .94)
_register('ogre-mage', 'rugged', 132, 83, 45, 105, 88, .95)
_register('centaur centaur-warchief', 'rugged', 72, 72, 22, 54, 70, .95)
_register('cyclops', 'rugged', 144, 92, 0, 105, 88, .92)
_register('cyclops-king', 'rugged', 142, 80, 0, 104, 87, .94)
_register('lizardman lizard-warrior', 'beast', 48, 93, 67, 83, 63, .93)
_register('shaman', 'hood', 138, 72, 46, 132, 135, .94)
_register('witch-doctor', 'visor', 191, 92, 57, 120, 128, .95)
_register('air-spirit', 'veil', 66, 65, 0, 73, 78, .96)
_register('storm-elemental', 'veil', 72, 71, 0, 99, 86, .94)
_register('water-spirit', 'veil', 96, 65, 0, 110, 90, .95)
_register('ice-elemental', 'blind', 109, 64, 44, 104, 100, .95)
_register('earth-spirit earth-elemental', 'beast', 111, 55, 35, 101, 94, .94)
_register('fire-spirit fire-elemental', 'veil', 53, 65, 0, 58, 82, .91)
_register('psychic-elemental specter', 'hood', 118, 104, 23, 96, 92, .95)
_register('magic-elemental', 'visor', 117, 91, 0, 92, 88, .96)
_register('void-elemental energy-elemental', 'veil', 60, 64, 0, 61, 85, .96)
_register('troll', 'gaunt', 146, 65, 47, 118, 92, .93)
_register('banshee', 'gaunt', 118, 113, 24, 63, 77, .94)
_register('gog magog', 'beast', 102, 71, 47, 91, 74, .94)
_register('gnoll', 'beast', 184, 7, 82, 117, 103, .91)
_register('breeder fel-breeder', 'fine', 65, 64, 23, 60, 76, .94)
_register('efreet', 'rugged', 61, 76, 21, 63, 76, .95)

NAMES = frozenset(_LANDMARKS)


def _bell(t, radius):
    return np.exp(-np.square(t / radius))


def sculpt(name, xyz, bones, joints, weights, finish, color):
    kind, front, level, eye, breadth, height, temple = _LANDMARKS[name]
    skull = next(k for k in ('Skull_C_elf', 'Skull_C', 'Gaze_C') if k in bones)
    # A wolf rider has a second set of jaws on the mount.
    jaw = 'Jaw_C_canine' if name == 'gnoll' else 'Jaw_C'
    influence = (joints == list(bones).index(skull))
    if jaw in bones:
        influence |= joints == list(bones).index(jaw)
    blend = (weights * influence).sum(axis=1)
    mask = blend > 0
    p = (xyz[mask] - bones[skull]) * 1000
    x, y, z = p.T
    u, v, w = (x-front)/breadth, (y-level)/height, abs(z)/breadth
    # Leave plumes and long hair free and ease back to the neck attachment.
    falloff = _bell(np.maximum(abs(v)-.85, 0), .70) * _bell(np.maximum(w-1, 0), .74)
    falloff *= _bell(np.maximum(abs(u+.55)-1.2, 0), .95)
    face = _bell(u, .85)
    lower = _bell(v+.76, .43)
    dx = np.zeros_like(u)
    dy = np.zeros_like(u)
    width = np.full_like(u, temple-1.)
    shade = np.ones_like(u)
    if kind in ('visor', 'hood', 'veil', 'blind'):
        # The elemental paintings use a continuous swept crest. Keep the
        # effigies eyeless and set a sharper keel on the closed visors.
        brow = _bell(v-.2, .34)
        keel = _bell(w, .34)
        sweep = kind == 'veil'
        width -= lower * (.10 if sweep else .065)
        dx += face * (.075 * keel + .05 * brow - .055 * lower)
        dy -= face * (.09 * lower * keel + .04 * brow * w)
        if sweep:
            dx -= .15 * _bell(v-.98, .51)
        elif kind == 'hood':
            dx += .09 * brow
            shade -= .32 * face * _bell(v+.16, .43) * _bell(w, .75)
        elif kind == 'visor':
            shade -= .21 * face * _bell(v, .105)
    else:
        # Project the orbital rim over a narrower palpebral opening. Work
        # across the entire volume so lids, teeth and tusks move with the skin.
        fine = kind == 'fine'
        hollow = kind in ('gaunt', 'bone')
        beast = kind == 'beast'
        lateral = w-eye/breadth
        orbital = v - (.14 if eye else .025) * lateral
        socket = _bell(lateral, .32 if eye else .40) * _bell(orbital, .185)
        rim = _bell(lateral, .51) * _bell(orbital-.215, .15)
        cheek = _bell(w-.63, .34) * _bell(v+.23, .19)
        hollow_plane = _bell(w-.70, .34) * _bell(v+.51, .22)
        bridge = _bell(w, .18) * _bell(v+.11, .33) if eye else 0
        dx += face * ((.037 if fine else .061)*rim - (.066 if hollow else .043)*socket
                      + .027*cheek - (.072 if hollow else .043)*hollow_plane + .033*bridge)
        dy -= face * ((.11 if eye else -.10)*orbital*socket + .045*lower*_bell(w, .56))
        width += face * (.027*cheek - .055*hollow_plane - (.087 if fine else .04)*lower)
        if beast:
            # Turn a short, rounded muzzle into the tapered wedge of the
            # hyena, bulls and predators. Tilt the chin along with the bite.
            reach = np.clip(u, 0., 1.3)
            dx += .108 * reach
            dy -= .060 * reach
            width -= .075 * reach
        elif kind == 'bone':
            width -= .09 * lower
            dx -= .065 * _bell(v+.56, .28) * face
        else:
            dx += .035 * lower * face
            dy += .026 * face * _bell(w-.3, .25) * _bell(v+.52, .16)
        # Recesses need a local value change for the distant painted mesh.
        # Preserve the intensity of inset light sources.
        shade += face * (.078*cheek + .065*rim - .22*socket - .21*hollow_plane)
        if name in ('orc', 'orc-berserker', 'ogre', 'ogre-mage', 'troll', 'goblin',
                    'hobgoblin', 'wolf-rider', 'wolf-raider', 'cyclops', 'cyclops-king'):
            # These broad faces share a shelf-like brow and a bulbous mandible.
            # Recede the forehead, pull in the lip corners and break the block
            # of the lower jaw with a narrower chin under the tusks.
            dx -= face * (.063 * _bell(v-.59, .47) + .084 * lower * _bell(w-.35, .39))
            width -= face * .079 * lower
            shade -= face * .15 * _bell(v+.62, .15)
        shade[np.abs(finish[mask]) % 32 == 2] = 1.
    amount = blend[mask] * falloff
    change = np.column_stack((dx*breadth, dy*height, width*z))
    xyz[mask] += (.001*amount)[:, None] * change
    color[mask] = np.clip(color[mask] * (1 + amount*(shade-1))[:, None], 0, 1)
