// Reduce one rig exported by glb.py. Reuse complete source vertices so joint
// indices, blend weights, seam normals, colour and both UV sets stay together.
import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { MeshoptSimplifier as meshopt } from 'meshoptimizer/simplifier';

const source = process.argv[2];
const tier = process.argv[3];
assert(['draft', 'combat', 'map'].includes(tier));
const bytes = readFileSync(source);
const end = 20 + bytes.readUInt32LE(12);
const scene = JSON.parse(bytes.subarray(20, end));
const { attributes, indices } = scene.meshes[0].primitives[0];
const binary = bytes.subarray(end + 8);
assert.equal(scene.buffers[0].byteLength, binary.length);
assert.equal(scene.meshes.length, 1);
assert.equal(scene.meshes[0].primitives.length, 1);

function read(id) {
    const item = scene.accessors[id];
    const { byteLength, byteOffset } = scene.bufferViews[item.bufferView];
    const Type = {5121: Uint8Array, 5123: Uint16Array, 5125: Uint32Array, 5126: Float32Array}[item.componentType];
    return new Type(binary.buffer, binary.byteOffset + byteOffset, byteLength / Type.BYTES_PER_ELEMENT);
}

const xyz = read(attributes.POSITION), normal = read(attributes.NORMAL), color = read(attributes.COLOR_0);
const joint = read(attributes.JOINTS_0), weights = read(attributes.WEIGHTS_0);
const uv = read(attributes.TEXCOORD_1), field = read(attributes.TEXCOORD_0);
const faces = read(indices);
const count = xyz.length / 3;
const style = i => Math.abs(field[2*i]) % 32;
const skeletalDragon = tier === 'map' && ['bone-dragon', 'ghost-dragon'].includes(scene.meshes[0].name);

// A small absolute error can erase the entire connection between two larger
// shapes. Increase its local scale in both guard passes, before it vanishes.
function attachmentScale(name, kind, paint, span) {
    switch (name) {
        case 'scout': case 'stalker':
            // The quiver shafts support the separate vanes above the rim.
            if (kind === 'Body' && paint === 6) return 9;
            if (kind === 'Body' && paint === 4) return 3;
            break;
        case 'psychic-elemental':
            // Preserve the cowl opening and its recessed lining without
            // losing the small amethyst clasp below the hood.
            if (kind === 'Skull' && paint === 0) return 12;
            if (kind === 'Spine' && paint === 2) return 7;
            break;
        case 'priest':
            if (kind === 'Censer') return span < .032 ? 6 : 1.6;
            break;
        case 'efreet': case 'gnoll':
            if (kind === 'Censer') return 3.5;
            break;
        case 'naga': case 'naga-queen':
            if (kind === 'Sword') return 2;
            break;
        case 'bone-dragon': case 'lich-dragon': case 'ghost-dragon':
            if (kind === 'Primary' && paint === 8 && span > .55) return 2.45;
            if (kind === 'Hoof' || kind === 'Toe') return 2;
            break;
        case 'cerberus': case 'devil':
            if (kind === 'Tail') return 3;
            break;
        case 'medusa': case 'putrid-medusa':
        case 'hunter': case 'arcane-archer':
            if (kind === 'Body' && paint === 6) return 4;
            if (kind === 'Nock') return 1.8;
            break;
        case 'manticore': case 'scorpicore':
            if (kind === 'Tail' || kind === 'Sting') return 3;
            if (kind === 'Fan' && paint === 9) return 1.35;
            break;
        case 'haspid': case 'royal-haspid':
            if (kind === 'Pennon') return 6; // forked tongue
            if (kind === 'Neck' || kind === 'Spine') return paint === 16 ? 1.65 : 1.25;
            break;
        case 'fury':
            if (kind === 'Primary' || kind === 'Fan') return span > .24 ? 1.7 : 1.1;
            break;
        case 'mammoth':
            if (paint === 0) return 4;
            if (kind === 'Body' && paint === 4 && span > .35) return 1.4;
            break;
        case 'jungle-terror':
            if (kind === 'Tail') return 2.4;
            if (kind === 'Body' && span > .28) return 1.25;
            break;
        case 'dark-raider': case 'grim-raider':
            if (kind === 'Lance') return 2.4;
            break;
        case 'shaman': case 'witch-doctor':
            if (kind === 'Relic' && paint === 7) return 9;
            if (kind === 'Relic') return 2.2;
            break;
        case 'jungle-horror':
            if (kind === 'Body' && span > .12) return 1.35;
            if (kind === 'Tail' && span > .4) return 2;
            break;
    }
    return 1;
}

// Score each connected piece in its own scale. Emphasise eyes, fangs,
// hands, weapons and heraldry without changing the exported positions.
function metricPositions(lock) {
    const parent = meshopt.generatePositionRemap(xyz, 3);
    function root(i) {
        while (parent[i] !== i) {
            parent[i] = parent[parent[i]];
            i = parent[i];
        }
        return i;
    }
    for (let i = 0; i < faces.length; i += 3) {
        const a = root(faces[i]);
        parent[root(faces[i+1])] = a;
        parent[root(faces[i+2])] = a;
    }
    const names = scene.skins[0].joints.map(j => scene.nodes[j].name.split('_')[0]);
    const metre = scene.nodes[1].translation[1] / .39;
    const size = new Float32Array(count);
    const span = new Float32Array(count);
    for (let i = 0; i < count; i++) {
        const j = root(i);
        for (let k = 0; k < 3; k++) span[j] = Math.max(span[j], Math.abs(xyz[3*i+k] - xyz[3*j+k]));
    }
    const heads = new Set(['Skull', 'Jaw', 'Bite', 'Gaze', 'Ram']);
    const grips = new Set(['Wrist', 'Grip', 'Fist', 'Talon', 'Toe', 'Shield', 'Sword', 'Bow', 'Joust', 'Polearm']);
    for (let i = 0; i < count; i++) {
        const j = root(i);
        const kind = names[joint[4*i]], paint = style(i);
        const small = span[j] < .09 * metre;
        const head = heads.has(kind);
        let scale = grips.has(kind) ? 1.24 : 1;
        if (head) scale = small ? 1.65 : 1.44;
        if (head && paint === 8 && small) scale = 3.8;
        if (head && paint === 10) scale = small ? 7 : 2.45;
        if (head && paint === 0 && small) scale = 2.45;
        if (paint === 3) scale = small ? 6.8 : 1.55;
        if (paint === 2) scale = head && small ? 6 : 1.5;
        if (skeletalDragon) {
            // Sparse knuckles and vertebrae need their own error scale.
            if (kind === 'Primary') scale = small ? 5 : 2;
            if (head) scale *= .75;
        }
        if (tier !== 'combat')
            scale = Math.max(scale, attachmentScale(scene.meshes[0].name, kind, paint, span[j]/metre));
        size[j] = Math.max(size[j], scale);
    }
    // Keep an actual end ring where each thin finger meets its separate
    // claw. Weight alone can leave a short gap on the far side of the wing.
    if (tier === 'map' && ['bone-dragon', 'lich-dragon', 'ghost-dragon'].includes(scene.meshes[0].name)) {
        const distal = new Float32Array(count).fill(Infinity);
        for (let i = 0; i < count; ++i) {
            const j = root(i);
            if (names[joint[4*i]] === 'Primary' && style(i) === 8 && span[j] > .55*metre)
                distal[j] = Math.min(distal[j], xyz[3*i]);
        }
        for (let i = 0; i < count; ++i) {
            const x = distal[root(i)];
            if (Number.isFinite(x) && xyz[3*i] < x + .008*metre) lock[i] = 1;
        }
    }
    const metric = xyz.slice();
    for (let i = 0; i < count; i++) {
        const j = root(i);
        for (let k = 0; k < 3; k++) metric[3*i+k] += (size[j]-1) * (xyz[3*i+k] - xyz[3*j+k]);
    }
    return metric;
}

// Preserve the full contact patches measured by foot_contacts.py. A change to
// the median of a fused paw can move the ankle even if the bounds stay fixed.
function protectContacts(lock) {
    const metre = scene.nodes[1].translation[1] / .39;
    const soles = scene.skins[0].joints.map(j =>
        /^(Shin|Hoof|Hock|Toe|Talon)_/.test(scene.nodes[j].name) ? Infinity : -Infinity);
    const owner = i => joint[4*i + (weights[4*i+1] > weights[4*i] ? 1 : 0)];
    for (let i = 0; i < count; ++i) {
        const j = owner(i);
        soles[j] = Math.min(soles[j], xyz[3*i+1]);
    }
    for (let i = 0; i < count; ++i)
        if (xyz[3*i+1] <= soles[owner(i)] + .0131 * metre) lock[i] = 1;
}

// A guard already contains tiny disconnected ornaments. Locking a single
// vertex still lets the last face using it collapse. Retain the actual face.
function protectFaces(lock) {
    const needed = lock.slice();
    const finishes = new Set(), bones = new Set();
    for (let i = 0; i < faces.length; i += 3) {
        let keep = false;
        for (let k = i; k < i+3; ++k) {
            const v = faces[k], finish = field[2*v];
            if (needed[v] || !finishes.has(finish)) keep = true;
            needed[v] = 0;
            finishes.add(finish);
            for (let n = 4*v; n < 4*v+2; ++n) {
                if (!weights[n]) continue;
                if (!bones.has(joint[n])) keep = true;
                bones.add(joint[n]);
            }
        }
        if (keep) lock[faces[i]] = lock[faces[i+1]] = lock[faces[i+2]] = 1;
    }
}

function reduce() {
    // Surface normals, linear colours, local grain coordinates, then a
    // weighted joint signature independent of the order of the influences.
    const penalty = [.17, .17, .17, .42, .42, .42, .12, .12, 1, 1, 1];
    const data = new Float32Array(count * penalty.length);
    const lock = new Uint8Array(count);
    const extent = scene.accessors[attributes.POSITION];
    const axis = scene.skins[0].joints.map((_, i) => [Math.sin(2.4*i), Math.cos(2.4*i), Math.sin(4.44*i)]);
    const emblem = new Int32Array(6).fill(-1);
    for (let i = 0; i < count; i++) {
        const dst = i * penalty.length;
        for (let k = 0; k < 3; k++) {
            const pos = xyz[3*i+k];
            if (pos === extent.min[k] || pos === extent.max[k]) lock[i] = 1;
            if (style(i) === 3) {
                if (emblem[k] < 0 || pos < xyz[3*emblem[k]+k]) emblem[k] = i;
                if (emblem[k+3] < 0 || pos > xyz[3*emblem[k+3]+k]) emblem[k+3] = i;
            }
            data[dst+k] = normal[3*i+k];
            data[dst+3+k] = color[3*i+k];
            data[dst+8+k] = axis[joint[4*i]][k]*weights[4*i] + axis[joint[4*i+1]][k]*weights[4*i+1];
        }
        data[dst+6] = uv[2*i];
        data[dst+7] = uv[2*i+1];
    }
    for (const i of emblem) {
        assert(i >= 0, 'Missing heraldry');
        lock[i] = 1;
    }
    if (tier === 'map') protectFaces(lock);
    if (skeletalDragon) {
        const claws = scene.skins[0].joints.map(j => /^(Hoof|Train|Tail)_/.test(scene.nodes[j].name));
        for (let i = 0; i < count; ++i)
            if (claws[joint[4*i]]) lock[i] = 1;
    }
    if (tier === 'combat') protectContacts(lock);
    const goal = tier === 'draft' ? Math.min(9950, faces.length / 3) : Math.floor(faces.length * 7 / 30);
    const metric = metricPositions(lock);
    if (tier !== 'combat' && ['medusa', 'putrid-medusa', 'hunter', 'arcane-archer'].includes(scene.meshes[0].name)) {
        const string = scene.skins[0].joints.map(j => /^(Nock|Bow)_/.test(scene.nodes[j].name));
        for (let i = 0; i < count; ++i)
            if (string[joint[4*i]] && style(i) === 0) lock[i] = 1;
    }
    const collapse = flags => meshopt.simplifyWithAttributes(faces, metric, 3, data, penalty.length,
        penalty, lock, goal * 3, 1, flags)[0];
    let result = collapse(['RegularizeLight']);
    // The translucent shroud has coincident seams across nearly every edge.
    // Permit seam collapses only where the ordinary pass cannot reach the cap.
    // The packer still checks material boundaries, bounds and skin coverage.
    if (tier === 'map' && result.length > goal * 3)
        result = collapse(['RegularizeLight', 'Permissive']);
    return new Uint32Array(result);
}

await meshopt.ready;
writeFileSync(1, reduce());
