// Reduce one rig exported by glb.py. Reuse complete source vertices so joint
// indices, blend weights, seam normals, colour and both UV sets stay together.
import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { MeshoptSimplifier as meshopt } from 'meshoptimizer/simplifier';

const source = process.argv[2];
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

// Score each connected piece in its own scale. Emphasise eyes, fangs,
// hands, weapons and heraldry without changing the exported positions.
function metricPositions() {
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
        size[j] = Math.max(size[j], scale);
    }
    const metric = xyz.slice();
    for (let i = 0; i < count; i++) {
        const j = root(i);
        for (let k = 0; k < 3; k++) metric[3*i+k] += (size[j]-1) * (xyz[3*i+k] - xyz[3*j+k]);
    }
    return metric;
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
    const [result] = meshopt.simplifyWithAttributes(faces, metricPositions(), 3, data, penalty.length, penalty,
        lock, Math.min(3*9950, faces.length), 1, ['RegularizeLight']);
    return new Uint32Array(result);
}

await meshopt.ready;
writeFileSync(1, reduce());
