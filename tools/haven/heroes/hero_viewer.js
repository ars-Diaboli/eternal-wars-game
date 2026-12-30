// The workshop GLBs use a single indexed mesh in bind space. Read its packed
// accessors directly so both the gallery and the viewer work without a CDN.
const $ = id => document.getElementById(id);
const canvas = $('model'), dialog = $('inspect');

// Workshop clips have a common, evenly sampled timeline per action. Evaluate
// the parent-first hierarchy once, then blend adjacent skin palettes at draw time.
const jointLimit = 48, vertexLimit = 200000, fileLimit = 32*1024*1024, samples = 33;
function workshop(ok) {
    if (!ok) throw Error('Unsupported workshop model. Choose this rider’s matching GLB.');
}
const indexIn = (i,list)=>Number.isInteger(i) && i>=0 && i<list.length;
const vector = (v,n)=>Array.isArray(v) && v.length===n && v.every(Number.isFinite);
const components = {SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16};
function sampledClips(doc, read) {
    const skin = doc.skins[0], parent = [], clips = {};
    const joints = skin.joints;
    workshop(Array.isArray(joints) && joints.length>0 && joints.length<=jointLimit &&
        Array.isArray(doc.nodes) && doc.nodes.length===joints.length+1 &&
        Array.isArray(doc.animations) && doc.animations.length===3);
    joints.forEach((id,j)=>{
        const node = doc.nodes[id];
        workshop(id===j+1 && vector(node.translation,3) && (!node.rotation || vector(node.rotation,4)));
        for (const child of node.children || []) {
            workshop(indexIn(child,doc.nodes) && child>id && !parent[child]);
            parent[child] = id;
        }
    });
    const binds = read(skin.inverseBindMatrices,'MAT4',joints.length);
    // Validate all clips before allocating frame palettes. A GLB selected via the
    // file picker may share large buffer views or use a different sampling layout.
    const names = new Set(['Idle','Move','Cast']);
    const actions = doc.animations.map(clip=>{
        workshop(names.delete(clip.name) && Array.isArray(clip.channels) && Array.isArray(clip.samplers) &&
            clip.channels.length>0 && clip.channels.length<=2*joints.length &&
            clip.samplers.length===clip.channels.length);
        const input = clip.samplers[0].input, times = read(input,'SCALAR',samples), tracks = [];
        const duration = times[samples-1];
        workshop(duration>0 && times.every((t,k)=>Math.abs(t-duration*k/(samples-1))<1e-5));
        for (const {target, sampler} of clip.channels) {
            const {node,path} = target;
            workshop(indexIn(sampler,clip.samplers) && indexIn(node,doc.nodes) && node>0 &&
                (path==='rotation' || path==='translation') && !tracks[node]?.[path]);
            const s = clip.samplers[sampler];
            workshop(s.input===input && s.interpolation==='LINEAR');
            (tracks[node] ??= {})[path] = read(s.output,path==='rotation' ? 'VEC4' : 'VEC3',samples);
        }
        return {name:clip.name, duration, tracks};
    });
    function product(a,b) {
        const out = new Float32Array(16);
        for (let c=0;c<16;c+=4) for (let r=0;r<4;r++)
            out[c+r] = a[r]*b[c] + a[4+r]*b[c+1] + a[8+r]*b[c+2] + a[12+r]*b[c+3];
        return out;
    }
    for (const {name,duration,tracks} of actions) {
        const frames = Array.from({length:samples},(_,k)=>{
            const pose = new Float32Array(16*skin.joints.length), world = [];
            skin.joints.forEach((id,j)=>{
                const track = tracks[id], node = doc.nodes[id];
                const [x,y,z,w] = track?.rotation?.subarray(4*k,4*k+4) || node.rotation || [0,0,0,1];
                const p = track?.translation?.subarray(3*k,3*k+3) || node.translation || [0,0,0];
                const local = [
                    1-2*(y*y+z*z), 2*(x*y+w*z), 2*(x*z-w*y), 0,
                    2*(x*y-w*z), 1-2*(x*x+z*z), 2*(y*z+w*x), 0,
                    2*(x*z+w*y), 2*(y*z-w*x), 1-2*(x*x+y*y), 0, ...p, 1
                ];
                const base = world[parent[id]];
                world[id] = base ? product(base,local) : local;
                pose.set(product(world[id],binds.subarray(j*16,j*16+16)),j*16);
            });
            return pose;
        });
        clips[name] = {frames, duration};
    }
    return clips;
}

function glb(bytes) {
    const header = new DataView(bytes);
    workshop(bytes.byteLength>=28 && bytes.byteLength<=fileLimit &&
        header.getUint32(0,true)===0x46546c67 && header.getUint32(4,true)===2 &&
        header.getUint32(8,true)===bytes.byteLength && header.getUint32(16,true)===0x4e4f534a);
    const length = header.getUint32(12,true), start = 28+length;
    workshop(length<=1024*1024 && start<=bytes.byteLength &&
        header.getUint32(start-4,true)===0x004e4942 && header.getUint32(start-8,true)===bytes.byteLength-start);
    const doc = JSON.parse(new TextDecoder().decode(new Uint8Array(bytes,20,length)));
    workshop(Array.isArray(doc.accessors) && Array.isArray(doc.bufferViews));
    const p = doc.meshes[0].primitives[0], attr = p.attributes;
    const pos = doc.accessors[attr.POSITION];
    workshop(Number.isInteger(pos.count) && pos.count>0 && pos.count<=vertexLimit &&
        vector(pos.min,3) && vector(pos.max,3));
    function read(i,type,count,component=5126) {
        workshop(indexIn(i,doc.accessors));
        const a = doc.accessors[i], v = doc.bufferViews[a.bufferView];
        const Type = {5121:Uint8Array,5123:Uint16Array,5125:Uint32Array,5126:Float32Array}[component];
        const offset = v.byteOffset ?? 0, size = count*components[type];
        workshop(indexIn(a.bufferView,doc.bufferViews) && a.type===type && a.componentType===component &&
            a.count===count && !a.sparse && !a.byteOffset && !v.byteStride && v.buffer===0 &&
            Number.isInteger(offset) && offset>=0 && v.byteLength===size*Type.BYTES_PER_ELEMENT &&
            offset+v.byteLength<=bytes.byteLength-start);
        return new Type(bytes,start+offset,size);
    }
    const faces = doc.accessors[p.indices];
    workshop(Number.isInteger(faces.count) && faces.count>0 && faces.count<=900000 && faces.count%3===0 &&
        (faces.componentType===5123 || faces.componentType===5125));
    const indices = read(p.indices,'SCALAR',faces.count,faces.componentType);
    const xyz = read(attr.POSITION,'VEC3',pos.count), normals = read(attr.NORMAL,'VEC3',pos.count);
    const colors = read(attr.COLOR_0,'VEC3',pos.count);
    const palette = read(attr.TEXCOORD_1,'VEC2',pos.count), kind = read(attr.TEXCOORD_0,'VEC2',pos.count);
    let clips = {}, ids, weights;
    if (doc.animations?.length) {
        ids = read(attr.JOINTS_0,'VEC4',pos.count,5121);
        weights = read(attr.WEIGHTS_0,'VEC4',pos.count);
        const count = doc.skins[0].joints.length;
        for (let i=0;i<ids.length;i++) workshop(ids[i]<count);
        clips = sampledClips(doc,read);
    }
    const flow = new Float32Array(pos.count*3);
    for (let i=0;i<pos.count;++i) {
        const u=palette[2*i]*32;
        flow[3*i]=Math.floor(u)===26 ? 26 : kind[2*i];
        flow[3*i+1]=u-Math.floor(u);
        flow[3*i+2]=palette[2*i+1];
    }
    const joints = new Float32Array(pos.count*3);
    if (ids) {
        for (let i=0;i<pos.count;i++) {
            joints[3*i]=ids[4*i];
            joints[3*i+1]=ids[4*i+1];
            joints[3*i+2]=weights[4*i+1];
        }
    }
    return {
        attributes:[xyz,normals,colors,flow,joints], clips, indices, min:pos.min, max:pos.max
    };
}

async function localMesh(h, tier) {
    // A script tag reads the bundled data in browsers that prohibit fetch on local files.
    const packet = await new Promise((resolve,reject)=>{
        const script = document.createElement('script');
        script.src = 'orbit/'+h.slug+'-'+tier+'.js';
        script.onload = ()=>{ resolve(script.packet); script.remove(); };
        script.onerror = ()=>{ reject(Error('Missing orbit preview file.')); script.remove(); };
        document.head.append(script);
    });
    const {vertices:n, min, max, width} = packet;
    workshop(Number.isInteger(n) && n>0 && n<=vertexLimit);
    const text = atob(packet.mesh);
    const data = new Uint8Array(text.length);
    for (let i=0; i<data.length; ++i) data[i] = text.charCodeAt(i);
    const stream = new Blob([data]).stream().pipeThrough(new DecompressionStream('deflate'));
    const raw = await new Response(stream).arrayBuffer();
    const end = n*17 + h[tier]*3*width, rig = packet.rig;
    if (raw.byteLength !== end + (rig ? n*3+rig.size : 0)) throw Error('Orbit preview size mismatch.');
    const q = new Uint16Array(raw,0,n*3), normal = new Int8Array(raw,n*6,n*3);
    const color = new Uint8Array(raw,n*9,n*3), kind = new Uint8Array(raw,n*16,n);
    const flow = new Uint16Array(raw,n*12,n*2);
    const indices = width===4 ? new Uint32Array(raw.slice(n*17,end)) : new Uint16Array(raw.slice(n*17,end));
    const xyz = new Float32Array(3*n), N = new Float32Array(3*n);
    const rgb = new Float32Array(3*n), uv = new Float32Array(3*n);
    const linear = Float32Array.from({length:256},(_,i)=>(i/255)**2.2);
    for (let i=0;i<3*n;i++) {
        const k = i%3;
        xyz[i] = min[k] + (max[k]-min[k]) * q[i]/65535;
        N[i] = normal[i]/127;
        rgb[i] = linear[color[i]];
    }
    for (let i=0;i<n;i++) {
        uv[3*i]=kind[i];
        uv[3*i+1]=flow[2*i]/65535;
        uv[3*i+2]=(flow[2*i+1]-32768)/4096;
    }
    for (let i=1;i<indices.length;i++) indices[i]+=indices[i-1];
    const joints = new Float32Array(n*3);
    let clips = {};
    if (rig) {
        joints.set(new Uint8Array(raw,end,n*3));
        for (let i=2;i<n*3;i+=3) joints[i]/=255;
        const blocks = raw.slice(end+n*3);
        clips = sampledClips(rig,(i,type,count)=>{
            const [offset,size] = rig.offsets[i];
            workshop(size===components[type]*count);
            return new Float32Array(blocks,offset,size);
        });
    }
    return {attributes:[xyz,N,rgb,uv,joints], indices, min, max, clips};
}

function viewer() {
    const gl = canvas.getContext('webgl2', {alpha:true, antialias:true});
    if (!gl) throw Error('This browser does not support WebGL 2.');
    const program = gl.createProgram();
    function compile(type, source) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader, '#version 300 es\n' + source);
        gl.compileShader(shader);
        if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw Error(gl.getShaderInfoLog(shader));
        gl.attachShader(program, shader);
    }
    compile(gl.VERTEX_SHADER, `
        layout(location=0) in vec3 position;
        layout(location=1) in vec3 normal;
        layout(location=2) in vec3 color;
        layout(location=3) in vec3 uv;
        layout(location=4) in vec3 joints;
        uniform mat4 bones[${jointLimit}];
        uniform mat3 basis;
        uniform vec3 center;
        uniform vec2 pan;
        uniform float scale;
        out vec3 localPos;
        out vec3 viewPos;
        out vec3 n;
        out vec3 pigment;
        flat out int kind;
        out vec2 lockUV;
        void main() {
            mat4 skin = bones[int(joints.x)]*(1.-joints.z) + bones[int(joints.y)]*joints.z;
            vec3 p = basis * ((skin * vec4(position,1.)).xyz - center);
            viewPos = p;
            gl_Position = vec4(p.xy * scale + pan, -.16 * p.z, 1.);
            localPos = position;
            n = basis * mat3(skin) * normal;
            pigment = color;
            kind = int(round(abs(uv.x))) % 32;
            lockUV = uv.yz;
        }`);
    compile(gl.FRAGMENT_SHADER, `
        precision highp float;
        precision highp int;
        in vec3 localPos;
        in vec3 viewPos;
        in vec3 n;
        in vec3 pigment;
        uniform sampler2D finishMap;
        uniform sampler2D reliefMap;
        uniform mat3 basis;
        flat in int kind;
        in vec2 lockUV;
        out vec4 pixel;

        // Anchor the finish in bind space. Fade individual marks below pixel size.
        float grain(vec3 p) {
            vec3 cell = fract(floor(p) * vec3(.1031,.11369,.13787));
            cell += dot(cell,cell.yzx + 19.19);
            float visibility = 1. - smoothstep(.7,2.4,length(fwidth(p)));
            return (fract((cell.x + cell.y)*cell.z) - .5) * visibility;
        }
        float strip(float x) { return exp(-x*x); }

        void main() {
            vec3 N = normalize(gl_FrontFacing ? n : -n);
            // Reconstruct the UV frame from position derivatives in the orbit copy.
            vec3 dp = dFdx(viewPos), dq = dFdy(viewPos);
            vec2 dx = dFdx(lockUV), dy = dFdy(lockUV);
            vec3 tangent = (dp*dy.y-dq*dx.y)*sign(dx.x*dy.y-dy.x*dx.y);
            tangent -= dot(tangent,N)*N;
            tangent *= inversesqrt(max(1.e-24,dot(tangent,tangent)));
            vec3 bitangent = cross(N,tangent);
            bitangent *= sign(dot(bitangent,dq*dx.x-dp*dy.x)*(dx.x*dy.y-dy.x*dx.y));
            vec2 uv = vec2((float(kind)+lockUV.x)/32.,lockUV.y);
            vec2 slope = texture(reliefMap,uv).rg*2.-1.;
            N = normalize(N+tangent*slope.x+bitangent*slope.y);
            vec3 L = normalize(vec3(.92,1.44,1.26));
            vec3 R = reflect(vec3(0.,0.,-1.),N);
            vec3 warm = vec3(1.,.92,.82), cool = vec3(.79,.88,1.);
            float key = max(dot(N,L),0.);
            float edge = max(dot(N,normalize(vec3(-.72,.88,-.47))),0.);
            float rim = pow(1.-clamp(N.z,0.,1.),3.);
            float tooth = grain(localPos*410.) + .65*grain(localPos*835.) + .4*grain(localPos*142.);
            float brush = grain(vec3(localPos.x,localPos.y+.21*localPos.x,localPos.z)*vec3(95.,550.,95.));
            float value = dot(pigment,vec3(.213,.715,.072));
            bool metal = kind == 1 || kind == 5 || kind == 13;
            bool polished = kind == 7 || kind == 10 || kind == 16 || kind == 17;
            bool emblem = kind == 3 || kind == 2;
            vec3 paint = mix(pigment,vec3(value),emblem ? 0. : metal ? .14 : .055);
            float relief = texture(finishMap,uv).r;
            paint *= relief;

            // Cool skylight and a softer reflection off the warm studio floor.
            vec3 indirect = cool*(.21 + .12*N.y) + warm*(.06 + .15*max(-N.y,0.));
            indirect *= .64 + .36*smoothstep(0.,.16,localPos.y);
            vec3 c = paint * (indirect + warm*(1.12*key + .38*edge));
            float t=lockUV.y*256., u=lockUV.x*128.;
            float fiber=u+1.24*sin(t*.043+u*.11)+.66*cos(t*.064-u*.24);
            float acrossLock=grain(vec3(fiber,.1,.2));
            float comb=sin(fiber*.46)*.18*(1.-smoothstep(1.7,6.,fwidth(u)))
                      +sin(fiber*1.12+.7*cos(fiber*.54))*.26*(1.-smoothstep(.6,2.7,fwidth(u)));
            vec3 along=dFdy(localPos)*dFdx(u)-dFdx(localPos)*dFdy(u);
            float shimmer=along.y*inversesqrt(max(1.e-20,dot(along,along)));
            if (kind==26) {
                c *= .94+comb+.76*acrossLock*(1.-smoothstep(.3,2.,fwidth(u)));
                c += (.014+.18*paint)*strip(4.*(R.y+.28*shimmer))*max(N.z,0.);
            }
            if (metal) {
                // Broad reflected panels rather than a point highlight on every plate.
                float mail = kind == 5 ? 1. : 0.;
                float d = R.y + .16*R.x + .042*brush + .022*tooth + .16*(relief-.77);
                float band = strip((d-.41)*(6.6-2.8*mail));
                float across = strip((R.x-.36)*1.8);
                vec3 panels = cool*(.13 + .32*smoothstep(.05,.46,d));
                panels += warm*(.23*strip((d+.56)*4.) + band*(.37+1.6*across));
                panels += cool*.76*strip((R.x+.83)*7.)*smoothstep(-.4,.4,R.y);
                vec3 reflectance = mix(paint,vec3(1.),.04 + .36*rim);
                c = c*(.34+.25*mail) + reflectance*panels*(.85-.38*mail);
                c *= 1. + .17*brush + .17*tooth;
            } else {
                float sheen = pow(max(dot(R,L),0.),polished ? 12. : 5.);
                c += warm*((polished ? .038 : .011)*sheen + (.012+.11*edge)*rim);
                if (!emblem) c *= 1. + (kind == 4 ? .24 : kind == 10 ? .025 : .13)*tooth;
                if (kind == 10) c += paint*vec3(.082,.059,.053);
            }
            if (kind == 2) c += pigment;
            // Roll bright metal, ice and ivory into the page without clipping.
            vec3 excess = max(c-.68,vec3(0.));
            c = min(c,vec3(.68)) + excess/(1.+excess/.32);
            pixel = vec4(pow(c,vec3(1./2.2)),1.);
        }`);
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program,gl.LINK_STATUS)) throw Error(gl.getProgramInfoLog(program));
    gl.useProgram(program);
    gl.enable(gl.DEPTH_TEST);
    const vertices = Array.from({length:5},()=>gl.createBuffer()), elements = gl.createBuffer();
    const uniform = key => gl.getUniformLocation(program, key);
    let azimuth, elevation, zoom, radius, count, type, start, panX, panY;
    const palette = new Float32Array(jointLimit*16), bones = uniform('bones[0]');
    const choices = document.querySelectorAll('[data-clip]');
    let clips = {}, clip = 'Idle', phase = 0, last, frame, playing = false;
    function tick(now) {
        // The first RAF timestamp can precede the click within the same frame.
        phase = (phase + Math.max(0,now-last)/(1000*clips[clip].duration)) % 1;
        last = now;
        $('time').value = phase;
        draw();
        frame = requestAnimationFrame(tick);
    }
    function play(value) {
        cancelAnimationFrame(frame);
        playing = value;
        $('play').setAttribute('aria-label',playing ? 'Pause animation' : 'Play animation');
        $('play').textContent = playing ? 'Ⅱ' : '▶';
        if (playing) {
            last = performance.now();
            frame = requestAnimationFrame(tick);
        }
    }
    function controls() {
        $('motion').hidden = !clips[clip];
        $('time').value = phase;
        choices.forEach(button=>{
            button.hidden = !clips[button.dataset.clip];
            button.setAttribute('aria-pressed',button.dataset.clip===clip);
        });
    }
    choices.forEach(button=>button.onclick=()=>{
        clip = button.dataset.clip;
        phase = 0;
        controls();
        play(true);
    });
    $('play').onclick = ()=>play(!playing);
    $('time').oninput = e=>{play(false); phase = +e.target.value; draw();};
    for (const [unit,id,name,format] of [[0,'grain','finishMap',gl.SRGB8_ALPHA8],
                                        [1,'relief','reliefMap',gl.RGBA8]]) {
        const atlas = $(id), texture = gl.createTexture();
        gl.uniform1i(uniform(name),unit);
        function upload() {
            gl.activeTexture(gl.TEXTURE0+unit);
            gl.bindTexture(gl.TEXTURE_2D,texture);
            gl.texImage2D(gl.TEXTURE_2D,0,format,gl.RGBA,gl.UNSIGNED_BYTE,atlas);
            gl.generateMipmap(gl.TEXTURE_2D);
            draw();
        }
        if (atlas.complete) upload();
        else atlas.addEventListener('load',upload,{once:true});
    }
    function draw() {
        if (!count) return;
        if (clips[clip]) {
            const frames = clips[clip].frames, t = phase*(frames.length-1);
            const i = Math.floor(t), a = frames[i], b = frames[i+1] || a;
            for (let k=0;k<a.length;k++) palette[k]=a[k]+(b[k]-a[k])*(t-i);
        } else palette.set([1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]);
        gl.uniformMatrix4fv(bones,false,palette);
        const size = Math.min(1600, Math.round(canvas.clientWidth * devicePixelRatio));
        if (size && canvas.width !== size) canvas.width = canvas.height = size;
        gl.viewport(0,0,canvas.width,canvas.height);
        const s = Math.sin(azimuth), c = Math.cos(azimuth), t = Math.sin(elevation), u = Math.cos(elevation);
        gl.uniformMatrix3fv(uniform('basis'),false,[c,-s*t,s*u, 0,u,t, -s,-c*t,c*u]);
        gl.uniform1f(uniform('scale'), zoom * .945 / radius);
        gl.uniform2f(uniform('pan'),panX,panY);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        gl.drawElements(gl.TRIANGLES,count,type,start);
    }
    function reset() { azimuth = .405; elevation = .106; zoom = 1; panX = panY = 0; draw(); }
    canvas.onpointerdown = e => canvas.setPointerCapture(e.pointerId);
    canvas.onpointermove = e => {
        if (!canvas.hasPointerCapture(e.pointerId)) return;
        if (e.shiftKey) {
            panX += 2*e.movementX/canvas.clientWidth;
            panY -= 2*e.movementY/canvas.clientHeight;
        } else {
            azimuth -= e.movementX * .012;
            elevation = Math.max(-1.5,Math.min(1.5,elevation + e.movementY * .01));
        }
        draw();
    };
    canvas.onwheel = e => {
        e.preventDefault();
        const next = Math.min(9,Math.max(.55, zoom * Math.exp(-e.deltaY*.001)));
        panX += (2*e.offsetX/canvas.clientWidth-1-panX)*(1-next/zoom);
        panY += (1-2*e.offsetY/canvas.clientHeight-panY)*(1-next/zoom);
        zoom=next;
        draw();
    };
    canvas.ondblclick = reset;
    $('reset').onclick = reset;
    window.addEventListener('resize',draw);
    function show({attributes, indices, min, max, clips:actions}, expected, same) {
        if (indices.length !== expected * 3) throw Error('The triangle count does not match this tier.');
        clips = actions;
        if (!same || !clips[clip]) {
            clip = 'Idle';
            phase = 0;
            playing = !matchMedia('(prefers-reduced-motion: reduce)').matches;
        }
        controls();
        play(playing && !!clips[clip]);
        attributes.forEach((a,i) => {
            gl.bindBuffer(gl.ARRAY_BUFFER,vertices[i]);
            gl.bufferData(gl.ARRAY_BUFFER,a,gl.STATIC_DRAW);
            gl.enableVertexAttribArray(i);
            gl.vertexAttribPointer(i, 3, gl.FLOAT, false, 0, 0);
        });
        const center = min.map((x,i) => (x + max[i])/2);
        gl.uniform3fv(uniform('center'),center);
        radius = Math.max(...max.map((x,i) => x-center[i]));
        count = indices.length;
        type = indices.BYTES_PER_ELEMENT === 2 ? gl.UNSIGNED_SHORT : gl.UNSIGNED_INT;
        start = 0;
        gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,elements);
        gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,indices,gl.STATIC_DRAW);
        same && zoom ? draw() : reset();
    }
    show.stop = ()=>play(false);
    return show;
}

const filters = {role:'', sex:''};
let visible, current, generation = 0, show;
const tiers = {combat:'Combat', lod0:'LOD0', lod1:'LOD1', map:'LOD2'};
const link = (h,t) => t+'/'+h.slug+'.glb';
const preview = h => 'previews/'+h.slug+'.png';
const label = h => h.role+' · '+h.sex;
function downloads(h) {
    return '<div class="downloads">'+Object.entries(tiers).filter(([key])=>h[key]).map(([key,title]) =>
        '<a href="'+link(h,key)+'" download="'+h.slug+'-'+key+'.glb" title="Download '+title+' GLB">'+
        title+' ↓ <span>'+h[key].toLocaleString('en-US')+'</span></a>').join('')+'</div>';
}
const factions = [...new Set(heroes.map(h=>h.faction))];
let framing = 'studio';
$('framing').hidden = !heroes.every(h=>h.portrait);
const portraitPath = h => 'portraits/'+h.slug+'.png';
document.querySelectorAll('[data-frame]').forEach(button=>{
    button.onclick=()=>{ framing=button.dataset.frame; drawGallery(); };
});
factions.forEach(f=>$('where').add(new Option(f,f)));
function drawGallery() {
    document.querySelectorAll('[data-frame]').forEach(button=>
        button.setAttribute('aria-pressed',button.dataset.frame===framing));
    visible = heroes.filter(h=>(!$('where').value || $('where').value===h.faction)
        && Object.entries(filters).every(([k,v])=>!v || v===h[k]));
    for (const k in filters) document.querySelectorAll('[data-'+k+']').forEach(button=>{
        button.setAttribute('aria-pressed',filters[k]===button.dataset[k]);
        button.onclick = ()=>{ filters[k]=button.dataset[k]; drawGallery(); };
    });
    $('count').textContent = visible.length + (visible.length===1 ? ' rider' : ' riders');
    let html = '';
    const compact = !$('where').value && (filters.role || filters.sex);
    const groups = compact ? [''] : factions;
    for (const group of groups) {
        const subset = visible.filter(h=>!group || h.faction===group);
        if (!subset.length) continue;
        html += '<section>'+(group ? '<h2>'+group+'</h2>' : '')+'<div class="grid">';
        for (const h of subset) {
            const picture = framing==='portrait' ? portraitPath(h) : preview(h);
            html += '<article><button data-hero="'+h.slug+'"><img loading="lazy" src="'+picture+'" alt="">'+
                '<small>'+(compact ? h.faction+' / ' : '')+label(h)+'</small><h3>'+h.mount+'</h3></button>'+
                downloads(h)+'</article>';
        }
        html += '</div></section>';
    }
    $('gallery').innerHTML = html || '<p>No matching riders. Try the other hero class.</p>';
    window.scrollTo(0,0);
}
function selectMode(tier) {
    document.querySelectorAll('[data-view]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.view===tier));
}
async function load(tier, file) {
    const step = ++generation, h = current;
    const local = location.protocol==='file:';
    const bundled = local && offline && 'DecompressionStream' in window;
    const text = msg=>$('status').textContent=msg;
    const compare = tier==='compare';
    if (!tiers[tier]) {
        show?.stop();
        $('motion').hidden = true;
    }
    $('still').src=tier==='portrait' ? portraitPath(h) : preview(h);
    dialog.classList.toggle('compare',compare);
    $('reference').hidden = !compare;
    if (compare) {
        const x = h.sex==='Male' ? 'left' : 'right';
        const y = h.role==='Might' ? 'top' : 'bottom';
        $('reference').style.backgroundImage='url("'+h.reference+'")';
        $('reference').style.backgroundPosition=x+' '+y;
        canvas.hidden = $('reset').hidden = true;
        $('still').hidden = false;
        selectMode(tier);
        text('Original concept on the left. Godot render on the right.');
        return;
    }
    if (tier==='studio' || tier==='portrait') {
        canvas.hidden = $('reset').hidden = true;
        $('still').hidden = false;
        selectMode(tier);
        text(tier==='portrait' ? 'Combat model viewed from the shoulders up.' :
            local && !bundled ? 'To rotate, choose a tier and select its GLB from the matching folder.' :
            'Choose a 3D tier to rotate the model and preview animations.');
        return;
    }
    if (local && !bundled && !file) {
        $('upload').value = '';
        $('upload').onchange = e=>{if(step===generation && e.target.files[0])load(tier,e.target.files[0]);};
        $('upload').click();
        return;
    }
    text('Loading model…');
    try {
        if (file && file.name!==h.slug+'.glb' && file.name!==h.slug+'-'+tier+'.glb')
            throw Error('Choose '+link(h,tier)+' for this rider.');
        let geometry;
        if (bundled) geometry = await localMesh(h,tier);
        else {
            const source = file || await fetch(link(h,tier));
            if (!file && !source.ok) throw Error('Could not read '+link(h,tier));
            if (file) workshop(file.size<=fileLimit);
            geometry = glb(await source.arrayBuffer());
        }
        if (step!==generation || !dialog.open) return;
        show ||= viewer();
        const same = !canvas.hidden;
        $('still').hidden = true;
        canvas.hidden = $('reset').hidden = false;
        show(geometry,h[tier],same);
        selectMode(tier);
        text('Drag to rotate. Scroll over a detail to zoom. Shift-drag to pan.');
    } catch (e) {
        if (step!==generation) return;
        load('studio');
        text(e.message);
    }
}
function inspect(h) {
    current = h;
    $('name').textContent=h.mount;
    $('meta').textContent=h.faction+' / '+label(h);
    $('links').innerHTML=downloads(h);
    for (const [url, title] of [[h.reference,'Reference sheet'],
                                [h.motion && 'motion/'+h.slug+'.png','Stride and cast'],
                                [h.travel && 'travel/'+h.slug+'.png','Travel angles']]) {
        if (!url) continue;
        const button = document.createElement('a');
        button.href=url;
        button.textContent=title+' ↗';
        button.target='_blank';
        button.rel='noopener';
        $('links').firstElementChild.append(button);
    }
    $('prev').disabled=$('next').disabled=visible.length<2;
    for (const tier in tiers) document.querySelector('[data-view="'+tier+'"]').hidden=!h[tier];
    document.querySelector('[data-view="compare"]').hidden=!h.reference;
    const portrait = document.querySelector('[data-view="portrait"]');
    portrait.hidden=!h.portrait;
    const mode = dialog.classList.contains('compare') && h.reference ? 'compare' :
        h.portrait && portrait.getAttribute('aria-pressed')==='true' ? 'portrait' : 'studio';
    load(dialog.open ? mode : framing);
    if (!dialog.open) dialog.showModal();
}
function move(by) { inspect(visible[(visible.indexOf(current)+by+visible.length)%visible.length]); }
$('prev').onclick=()=>move(-1);
$('next').onclick=()=>move(1);
$('close').onclick=()=>dialog.close();
dialog.onclose = ()=>{ generation++; show?.stop(); };
dialog.onkeydown = e=>{
    if (e.target===$('time')) return;
    if (e.key==='ArrowRight') move(1);
    if (e.key==='ArrowLeft') move(-1);
};
dialog.onclick = e=>{if(e.target===dialog) {
    const r=dialog.getBoundingClientRect();
    if(e.clientX<r.left || e.clientX>r.right || e.clientY<r.top || e.clientY>r.bottom) dialog.close();
}};
$('gallery').onclick = e=>{
    const b=e.target.closest('[data-hero]');
    if (b) inspect(visible.find(h=>h.slug===b.dataset.hero));
};
$('where').onchange=drawGallery;
document.querySelectorAll('[data-view]').forEach(b=>b.onclick=()=>load(b.dataset.view));
drawGallery();
