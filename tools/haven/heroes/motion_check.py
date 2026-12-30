"""Measure contact on exported skin vertices, including both joint influences."""
import numpy as np


def _skin(pivots, parent, tracks):
    # Bind axes are aligned. Compose rotation about each bind pivot, then
    # propagate the body's translation through the whole chain.
    rotations, offsets = {}, {}
    for node, pivot in pivots.items():
        ancestor = parent.get(node)
        above = rotations.get(ancestor, np.eye(3))
        if (node,'rotation') in tracks:
            x,y,z,w = tracks[node,'rotation'].T
            zero = np.zeros_like(x)
            cross = np.array([[zero,-z,y],[z,zero,-x],[-y,x,zero]]).transpose(2,0,1)
            rotation = above @ (np.eye(3)+2*(w[:,None,None]*cross+cross@cross))
        else:
            rotation = above
        rotations[node] = rotation
        offsets[node] = offsets.get(ancestor,0)+(above-rotation)@pivot
        if (node,'translation') in tracks:
            offsets[node] = offsets[node] + tracks[node,'translation']-pivot
    return list(rotations.values()), list(offsets.values())


def measure(pivots, parent, names, poses, xyz, joints, weights):
    move = _skin(pivots,parent,poses['Move'])
    cast = _skin(pivots,parent,poses['Cast'])

    def skin(selection, transforms):
        rotations, offsets = transforms
        points = xyz[selection]
        result = np.zeros((len(offsets[0]),len(points),3))
        for channel in (0,1):
            ids = joints[selection,channel]
            weight = weights[selection,channel]
            for joint in np.unique(ids[weight>0]):
                mask = (ids==joint)&(weight>0)
                posed = points[mask] @ rotations[joint].swapaxes(-1,-2) + offsets[joint][:,None,:]
                result[:,mask] += posed*weight[mask,None]
        return result

    lowest, slip, shifted = [], [], []
    nodes = list(pivots)
    for index,name in enumerate(names):
        if name.endswith('_hero') or not name.startswith(('Haunch_', 'Foreleg_', 'Thigh_')):
            continue
        # Walk parent links instead of relying on left/right suffixes. Some
        # mirrored mounts have reversed labels below the hip.
        chain = [nodes[index]]
        for child,up in parent.items():
            if up in chain:
                chain.append(child)
        foot = nodes.index(chain[-1])
        selected = np.flatnonzero(joints[:,0]==foot)
        selected = selected[xyz[selected,1] < xyz[selected,1].min()+.095]
        positions = skin(selected,move)
        heights = positions[:,:,1]
        lowest.append(heights.min())
        # Follow the same vertex through each grounded interval. Using two
        # different minima would count a rolling contact patch as foot slip.
        vertex = (heights[1:]+heights[:-1]).argmin(axis=1)
        frame = np.arange(len(vertex))
        contact = np.maximum(heights[frame,vertex],heights[frame+1,vertex]) < .01
        if not contact.any():
            raise ValueError(f'{name} never plants during movement')
        dx = np.diff(positions[:,:,0],axis=0)[frame,vertex] + 2/len(vertex)
        slip.extend(abs(dx[contact]))
        shifted.append(np.abs(skin(selected,cast)-xyz[selected]).max())
    hand = skin(joints[:,0]==names.index('Wrist_R_hero'),cast)
    head = names.index('Skull_C_hero')
    pivot = list(pivots.values())[head]
    skull = cast[0][head]@pivot+cast[1][head]
    reach = (hand[:,:,0].max(axis=1)-skull[:,0]).max()
    if max(shifted) > .0001:
        raise ValueError('Mount changes its footing while casting')
    return np.round(np.array([min(lowest),np.mean(slip),max(slip),reach,max(shifted)])*1000,3)
