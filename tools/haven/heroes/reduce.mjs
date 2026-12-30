// One reduction for a whole mounted hero. Preserve bind-space joints, colour,
// normals and the faction standard by selecting original vertices at both tiers.
import { readFileSync, writeFileSync } from 'node:fs';
import { MeshoptSimplifier as simplify } from 'meshoptimizer/simplifier';

await simplify.ready;
const bytes = readFileSync(0);
const offset = bytes.byteOffset;
const [vertices, count, combat, lod] = new Uint32Array(bytes.buffer, offset, 4);
const xyz = new Float32Array(bytes.buffer, offset + 16, vertices * 3);
const weights = [.19, .19, .19, .38, .38, .38, .85, .85, .85, .12, .074];
const data = new Float32Array(bytes.buffer, xyz.byteOffset + xyz.byteLength, vertices * weights.length);
const faces = new Uint32Array(bytes.buffer, data.byteOffset + data.byteLength, count);
const pins = new Uint8Array(bytes.buffer, faces.byteOffset + faces.byteLength, vertices);
if (process.argv.includes('--optimise')) {
    // Input faces already have their final paint, normals and skin. Spend the
    // first collapses on buried vertices without cutting holes in the mesh.
    const target = 3 * combat;
    const hiddenLocks = pins.map(v => Number(v !== 0));
    const buried = simplify.simplifyWithAttributes(faces, xyz, 3, data, weights.length,
        weights.map(w => w*.05), hiddenLocks, target, .003, ['RegularizeLight'])[0];
    const locks = pins.map(v => Number(v === 1));
    const result = buried.length <= target ? buried : simplify.simplifyWithAttributes(
        buried, xyz, 3, data, weights.length, weights, locks, target, 1, ['RegularizeLight'])[0];
    if (result.length > target) throw new Error('Exceeded optimised triangle cap');
    writeFileSync(1, Buffer.from(result.buffer,result.byteOffset,result.byteLength));
    process.exit(0);
}
const result = [];
for (const tier of [combat, lod]) {
    const target = 3 * (tier - 16);
    const locks = pins.map(v => v === 2 ? Number(tier === combat) : v);
    const indices = count <= 3 * tier ? faces : simplify.simplifyWithAttributes(
        faces, xyz, 3, data, weights.length, weights, locks, target, 1, ['RegularizeLight'])[0];
    if (indices.length > 3 * tier) throw new Error('Exceeded tier budget');
    result.push(Buffer.from(Uint32Array.of(indices.length).buffer),
        Buffer.from(indices.buffer, indices.byteOffset, indices.byteLength));
}
writeFileSync(1, Buffer.concat(result));
