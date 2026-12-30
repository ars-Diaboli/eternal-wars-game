"""Fit the mounted reference roster in the combat workshop's bind space."""
import argparse
from concurrent.futures import ProcessPoolExecutor, as_completed
import csv
from pathlib import Path
import sys
import traceback

import numpy as np

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(HERE.parent))

from skin import BELT, CLOTH, GOLD, METAL, SIDES, TEAM, X, Y, Z, v
from hero_export import write_pair


def roster():
    # Both campaign classes in these factions share one mounted costume.
    single = {'conflux':'magic', 'dragon-utopia':'might'}
    roles = {'Warrior':'might', 'Mage':'magic'}
    with (ROOT / 'src/Core/data/heroes.csv').open(encoding='utf-8-sig', newline='') as fp:
        rows = {(r['town'], single.get(r['town'], roles[r['class']]), r['figure'].lower())
                for r in csv.DictReader(fp)}
    if len(rows) != 36:
        raise ValueError(f'Expected the 36 reference designs, found {len(rows)}')
    return sorted(rows)


def saddle(m, seat, width, town):
    """Leather seat and paired rolled edges fitted to the mount's actual breadth."""
    leather, edge, trim = {
        'inferno': ('291f25','52404a','978593'), 'necropolis': ('242027','464047','b4aa99'),
        'dungeon': ('312532','564155','ae98b6'), 'sylvan': ('4b3924','305147','c59b57'),
        'academy': ('493121','182e76','deb456'), 'haven': ('694128','284269','cfaa64'),
    }.get(town, (BELT, '634127', GOLD))
    m.loft(0, leather, [(seat+v(x,y), h, width*w, paint) for x,y,h,w,paint in
           [(-.205,-.015,.026,.55,edge),(-.176,-.02,.054,.89,edge),
            (-.106,-.047,.048,1,leather),(0,-.055,.046,1.05,leather),
            (.101,-.047,.042,.92,leather),(.134,-.008,.053,.68,edge),
            (.151,-.009,.028,.53,edge)]], 32, 7, X, Y, smooth=4)
    for s in SIDES:
        for x in [-.165,.115]:
            p = seat + v(x,-.018,.55*s*width)
            q = seat + v(x-.028,-.135,s*width)
            m.tube(0,edge,p,q,.024,.016,14,7)
            m.oval(0,trim,q,(.018,.021,.013),14,METAL)


def mount(town, role, sex):
    if (town in ('haven','sylvan','necropolis') or (town=='inferno' and role=='might')
            or (town=='conflux' and sex=='female')):
        import equines as workshop
    elif ((town in ('stronghold','academy','dungeon','inferno') and role=='magic')
          or town=='conflux'):
        import exotics as workshop
    else:
        import wild as workshop
    return workshop.build(town, role, sex)


def fitted_mount(m, seat, town, role, sex):
    """Keep saddle height and pivots registered when fitting the whole mount."""
    if town in ('haven','sylvan') or (town=='conflux' and sex=='female'):
        scale = v(1.09,1.154,1.)
    elif town in ('inferno','necropolis') and role=='might':
        scale = v(1.05,1.085,1.)
    elif town=='stronghold' and role=='might':
        scale = v(1.157,1.217,1.)
    elif town=='dungeon' and role=='might':
        scale = v(1.12,1.186,1.)
    elif town=='stronghold' or (town=='inferno' and role=='magic'):
        scale = v(1.097,1.154,1.)
    else:
        scale = v(1.04,1.045,1.)
    m.xyz = list(np.asarray(m.xyz)*scale)
    m.joints = [(n,parent,p if parent is None else p*scale) for n,parent,p in m.joints]
    return seat*scale


def posture(points,seat,town,role,sex):
    """Pose the seat, lumbar curve and shoulder girdle in a common saddle frame."""
    local = np.atleast_2d(points)-seat
    x,y,z = local.T
    female = sex=='female'
    stocky = town in ('stronghold','swamp-bestiary')
    mounted_guard = role=='might' and town in ('haven','inferno','dungeon','necropolis','academy')
    ranger = role=='might' and town=='sylvan'
    rise = np.clip((y-.052)/.252,0.,1.)
    rise = rise*rise*(3.-2.*rise)
    ankle = np.clip((-y-.05)/.285,0.,1.)
    waist = np.exp(-((y-.117)/.079)**2)
    chest = np.exp(-((y-.256)/.094)**2)
    head = np.clip((y-.335)/.056,0,1)
    core = np.exp(-((x-.013)/.206)**4-(z/.226)**6)
    # Distinguish the natural waist from the armoured one. Leave space between
    # the deltoid plates and jaw, particularly above the narrower female chest.
    taper = .062 if female else .031 if ranger else .013
    depth = .064 if mounted_guard else .088 if stocky else .047
    trunk = core*(depth*chest-taper*waist)
    x *= 1.031+trunk+.04*head+.06*core*waist
    # Give weight to the upper body over the cantle. Blend to zero on the
    # throat, reaching hand and seat to keep the grips and saddle exact.
    breadth = .124 if stocky and not female else .087 if mounted_guard else .043
    girth = core*chest*(1-head)*breadth
    x *= 1.+girth
    z *= 1.+girth
    spread = .103 if stocky else .009 if mounted_guard else -.046
    z *= 1.+.41*trunk+spread*(rise-head)-(.097 if female else .052)*rise+.035*head
    # Bring the far shoulder around with the reaching arm. Taper the twist to
    # zero at the head so the gaze stays along the mount's direction of travel.
    # Lift the spear shoulder and let the free side settle over the saddle.
    # Adjust the hand socket and all pivots through this same transform.
    turn = .265 if ranger else .239 if mounted_guard else .147 if stocky else .193
    yaw = turn*rise*(1-head)
    y -= (.077 if stocky else .056)*z*rise*(1-head)
    a = x*np.cos(yaw)-z*np.sin(yaw)
    z[:] = x*np.sin(yaw)+z*np.cos(yaw)
    x[:] = a
    # Scouts balance forward into the stride, court mages sit farther back.
    lean = {
        'stronghold':.028 if role=='might' else .004,
        'swamp-bestiary':.011 if role=='might' else -.016,
        'dungeon':.014 if role=='might' else -.028,
        'inferno':-.009 if mounted_guard else -.016,
        'dragon-utopia':-.026 if female else -.012,
        'academy':-.043 if female else -.021,
        'sylvan':.023 if ranger else -.019,
    }.get(town,-.024 if mounted_guard else -.034)
    # The lumbar curve passes behind the weight of the rib cage. The upper
    # spine then comes forward to carry the head, especially on the scouts.
    x += lean*rise-.022*core*waist+.035*ankle+(.021 if ranger else .013)*head
    # Greater separation of waist and shoulders for the slender robed riders.
    y += (.062 if stocky else .068 if role=='magic' else .061)*rise-.016*head
    y -= (.003 if mounted_guard else .006)*ankle
    y *= 1.034+.029*rise
    return (seat+local).reshape(np.shape(points))


def assemble(town, role, sex):
    import heads
    import riders
    import standards
    m, seat, width = mount(town,role,sex)
    if town=='necropolis' or (town=='inferno' and role=='might'):
        import dark_mounts
        dark_mounts.refine(m,town,role,sex)
    seat = fitted_mount(m,seat,town,role,sex)
    m.name = '-'.join((town,role,sex))
    saddle(m,seat,width,town)
    pivot = m.bone('Rider',0,seat,label='hero')
    first = len(m.xyz)
    # Carry the shaft outside the neck on the far side. On mounts with
    # flared barding or horns keep a shorter return inboard of the ornament.
    reach = .195
    if role=='might' and town in ('necropolis','dungeon','stronghold'):
        reach = .214
    if (role=='magic' and town in ('necropolis','stronghold') or
            role=='might' and town in ('inferno','swamp-bestiary')):
        reach = .124
    grip = seat+v(.205 if sex=='female' else .216,.308 if role=='might' else .293,-reach)
    hand = riders.add(m,town,role,sex,pivot,seat,width,grip)
    skull = m.bone('Skull',pivot,seat+v(.04,.375),label='hero')
    heads.add(m,town,role,sex,skull,seat+v(.04,.45))
    def pose(p):
        return posture(p,seat,town,role,sex)
    m.xyz[first:] = list(pose(np.asarray(m.xyz[first:])))
    for i in range(pivot,len(m.joints)):
        name, parent, p = m.joints[i]
        m.joints[i] = name,parent,pose(p)
    grip = pose(grip)
    # Only the standard follows player colour. Preserve authored costume paint.
    m.finish = [(CLOTH,*f[1:]) if f[0]==TEAM else f for f in m.finish]
    standards.add(m,town,role,sex,hand,grip)
    return m


def build(key, root):
    m = assemble(*key)
    return write_pair(m,root)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--out',type=Path,default=ROOT/'artifacts/mounted-heroes')
    p.add_argument('--jobs',type=int,default=3)
    p.add_argument('--only',nargs='+',help='Faction or complete model IDs')
    args = p.parse_args()
    keys = roster()
    if args.only:
        names = {k[0] for k in keys} | {'-'.join(k) for k in keys}
        if not set(args.only) <= names:
            p.error(f'Unknown selection: {set(args.only)-names}')
        keys = [k for k in keys if k[0] in args.only or '-'.join(k) in args.only]
    for tier in ('combat','lod0'):
        (args.out/tier).mkdir(parents=True,exist_ok=True)
    failed = []
    with ProcessPoolExecutor(args.jobs) as pool:
        builds = {pool.submit(build,k,args.out):'-'.join(k) for k in keys}
        for job in as_completed(builds):
            name = builds[job]
            try:
                print(name,job.result(),flush=True)
            except Exception:
                traceback.print_exc()
                failed.append(name)
    if failed:
        raise SystemExit('Failed: '+' '.join(failed))


if __name__ == '__main__':
    main()
