// Map distance. Reserve a small independent budget for the banner so that
// pruning buried fittings never removes the white charge or cuts through it.
import {readFileSync, writeFileSync} from 'node:fs';
import {MeshoptSimplifier as simplify} from 'meshoptimizer/simplifier';

await simplify.ready;
const bytes = readFileSync(0);
const offset = bytes.byteOffset;
const [vertices, count, cloth, cap, hero] = new Uint32Array(bytes.buffer, offset, 5);
const xyz = new Float32Array(bytes.buffer, offset + 20, vertices * 3);
const attrs = new Float32Array(bytes.buffer, xyz.byteOffset + xyz.byteLength, vertices * 6);
const faces = new Uint32Array(bytes.buffer, attrs.byteOffset + attrs.byteLength, count);
const locks = new Uint8Array(bytes.buffer, faces.byteOffset + faces.byteLength, vertices);
// Both map tiers come directly from LOD0. Preserve more of the banner contours
// at mid range and leave room for the larger moving limbs of the mount.
const middle = cap > 10000;
const flag = simplify.simplifyWithAttributes(faces.subarray(0,cloth),xyz,3,attrs,6,
    [.002,.002,.002,.005,.005,.005],locks,Math.min(cloth,3*(middle ? 1800 : 800)),1,['Sparse'])[0];
const rider = simplify.simplifyWithAttributes(faces.subarray(cloth,hero),xyz,3,attrs,6,
    [.025,.025,.025,.085,.085,.085],locks,3*(middle ? 14500 : 3700),1,['RegularizeLight','Sparse'])[0];
const mount = simplify.simplifyWithAttributes(faces.subarray(hero),xyz,3,attrs,6,
    [.025,.025,.025,.085,.085,.085],locks,3*(cap-150)-flag.length-rider.length,1,['RegularizeLight','Sparse'])[0];
writeFileSync(1,Buffer.concat([flag,rider,mount].map(a=>Buffer.from(a.buffer,a.byteOffset,a.byteLength))));
