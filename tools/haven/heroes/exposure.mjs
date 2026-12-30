// Project every triangle into orthographic depth buffers in a Fibonacci
// sphere. This captures occlusion even under large, sparsely tessellated
// cloth panels. Return the visibility integral on the original vertices.
import {readFileSync, writeFileSync} from 'node:fs';

const bytes = readFileSync(0);
const offset = bytes.byteOffset;
const [n, count] = new Uint32Array(bytes.buffer,offset,2);
const pos = new Float32Array(bytes.buffer,offset+8,n*3);
const normal = new Float32Array(bytes.buffer,offset+8+n*12,n*3);
const indices = new Uint32Array(bytes.buffer,offset+8+n*24,count);
const coverage = process.argv.includes('--coverage');
const plumage = process.argv.includes('--plumage');
const size = coverage ? 1024 : 768, samples = plumage ? 96 : 48;
const depth = new Float32Array(size*size);
const owner = plumage && new Int32Array(depth.length);
const visible = plumage && new Uint8Array(count/3);
const array = () => new Float32Array(n);
const u = array(), v = array(), z = array(), visibility = array(), total = array();

function raster() {
    depth.fill(-Infinity);
    if (plumage) owner.fill(-1);
    for (let i=0;i<count;i+=3) {
        const a=indices[i], b=indices[i+1], c=indices[i+2];
        const x=u[a], y=v[a], bx=u[b], by=v[b], cx=u[c], cy=v[c];
        const x0=Math.ceil(Math.min(x,bx,cx)), x1=Math.floor(Math.max(x,bx,cx));
        if (x1<x0) continue;
        const y0=Math.ceil(Math.min(y,by,cy)), y1=Math.floor(Math.max(y,by,cy));
        if (y1<y0) continue;
        const dx=bx-x, dy=by-y, ex=cx-x, ey=cy-y;
        const det=dx*ey-dy*ex;
        if (Math.abs(det)<.00001) continue;
        const inv=1/det, base=z[a], dz=z[b]-base, ez=z[c]-base;
        for(let row=y0;row<=y1;++row) {
            const j=row*size, t=row-y;
            for(let col=x0;col<=x1;++col) {
                const s=col-x, f=(s*ey-t*ex)*inv, g=(t*dx-s*dy)*inv;
                if(f<0 || g<0 || f+g>1) continue;
                const d=base+f*dz+g*ez;
                if(d>depth[j+col]) {
                    depth[j+col]=d;
                    if (plumage) owner[j+col]=i/3;
                }
            }
        }
    }
}

let radius=0;
for (let i=0;i<pos.length;i+=3) {
    radius=Math.max(radius,pos[i]**2+(pos[i+1]-.89)**2+pos[i+2]**2);
}
const scale=(size*.5-2)/Math.sqrt(radius);
for(let k=0;k<samples;++k) {
    const y=2*(k+.5)/samples-1, r=Math.sqrt(1-y*y), angle=k*2.39996323;
    const ca=Math.cos(angle), sa=Math.sin(angle);
    for(let i=0;i<n;++i) {
        const x=pos[i*3], h=pos[i*3+1]-.89, d=pos[i*3+2], a=x*ca+d*sa;
        u[i]=size*.5+scale*(d*ca-x*sa);
        v[i]=size*.5+scale*(h*r-a*y);
        z[i]=a*r+h*y;
    }
    raster();
    if (plumage) {
        for (let i=0;i<owner.length;i++) if (owner[i]>=0) visible[owner[i]]=1;
    }
    for(let i=0;i<n;++i) {
        const facing=(normal[3*i]*ca+normal[3*i+2]*sa)*r+normal[3*i+1]*y;
        const weight=(.13+Math.max(facing,0))*(1+.43*y);
        const j=Math.round(v[i])*size+Math.round(u[i]);
        if (coverage) {
            // Count views in which the vertex is on or very near the surface.
            // Include grazing angles and the backs of open panels.
            if (depth[j]-z[i] < .0016) visibility[i]++;
            continue;
        }
        const gap=depth[j]-z[i]-(.0016+.0017/Math.max(.15,Math.abs(facing)));
        // Avoid losing broad forms in shade from distant cloth or the flag.
        const blocked=gap>0 ? Math.min(1,gap*270)*(.59+.41/(1+gap*8)) : 0;
        visibility[i]+=weight*(1-blocked);
        total[i]+=weight;
    }
}
if (!coverage) for(let i=0;i<n;++i) visibility[i]/=total[i];
writeFileSync(1,Buffer.from(visibility.buffer));
if (plumage) writeFileSync(1,Buffer.from(visible.buffer));
