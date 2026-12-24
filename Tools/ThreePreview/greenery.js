import * as T from 'three';

export function seededRandom(seed) {
    return () => {
        seed = (Math.imul(seed,1664525)+1013904223) >>> 0;
        return seed / 4294967296;
    };
}

function addMesh(scene,material,vertices) {
    const geometry = new T.BufferGeometry();
    geometry.setAttribute('position',new T.Float32BufferAttribute(vertices.xyz,3));
    if (vertices.uv.length) geometry.setAttribute('uv',new T.Float32BufferAttribute(vertices.uv,2));
    if (vertices.rgb) geometry.setAttribute('color',new T.Float32BufferAttribute(vertices.rgb,3));
    geometry.computeVertexNormals();
    const mesh = new T.Mesh(geometry,material);
    mesh.castShadow = mesh.receiveShadow = true;
    scene.add(mesh);
}

function quad(batch, points, region) {
    const [u,v,width,height] = region;
    const coordinates = [[u,v],[u+width,v],[u+width,v+height],[u,v+height]];
    for (const i of [0,1,2,0,2,3]) {
        batch.xyz.push(...points[i]);
        batch.uv.push(...coordinates[i]);
    }
}

export function verge(scene,materials) {
    const random = seededRandom(8419);
    const ivy = {xyz:[],uv:[]};
    const leaves = {xyz:[],uv:[]};
    const blades = {xyz:[],uv:[],rgb:[]};

    // The litter cell in Tools/Art/kit/ivy_atlas.py has three columns and five rows.
    function litter(x,z,radius) {
        const a = random()*Math.PI;
        const w = .045+.066*random();
        const c = Math.cos(a)*w;
        const s = Math.sin(a)*w;
        const x0 = x+(random()-random())*radius;
        const z0 = z+(random()-random())*radius;
        const h = Math.abs(z0)<11 ? -.003 : -.014;
        const col = 6+Math.floor(random()*3);
        const row = Math.floor(random()*5);
        quad(leaves,[
            [x0-c-s,h,z0-s+c],[x0+c-s,h+.003,z0+s+c],
            [x0+c+s,h+.009,z0+s-c],[x0-c+s,h+.004,z0-s-c]
        ],[col/9,row/10,1/9,.1]);
    }

    function tussock(x,z,size) {
        for (let i=0;i<32;i++) {
            const angle = random()*Math.PI*2;
            const c = Math.cos(angle),s = Math.sin(angle);
            const reach = random()*size;
            const w = .006+.012*random();
            const h = size*(.3+random()*.72);
            const a = x+c*reach*.52,b = z+s*reach*.52;
            const y = -.025;
            const mid = [a+c*reach*.36,y+h*.63,b+s*reach*.36];
            const tip = [a+c*reach,y+h,b+s*reach];
            const base1 = [a-s*w,y,b+c*w],base2 = [a+s*w,y,b-c*w];
            const mid1 = [mid[0]-s*w*.65,mid[1],mid[2]+c*w*.65];
            const mid2 = [mid[0]+s*w*.65,mid[1],mid[2]-c*w*.65];
            const tint = random()*.12;
            for (const p of [base1,base2,mid1,base2,mid2,mid1,mid1,mid2,tip]) {
                blades.xyz.push(...p);
                const f = .22+.8*(p[1]-y)/h;
                blades.rgb.push((.12+tint)*f,(.17+tint*.4)*f,.048*f);
            }
        }
    }

    function patch(x,z,size) {
        for (let j=0;j<6;j++) {
            tussock(x+(random()-.5)*size*3,z+(random()-.5)*size,size*(.36+random()));
        }
        for (let j=0;j<29;j++) litter(x,z,1.8);
    }

    // Strands climb exposed gable ends and spill over the canal coping.
    function vine(origin,axis,length) {
        const [x,y,z] = origin;
        let drift = 0;
        let angle = random()*6.28;
        for (let height=0;height<length;height+=.27) {
            angle += (random()-.47)*1.6;
            drift = T.MathUtils.clamp(drift+.18*Math.sin(angle),-.61,.61);
            const width = .77+random()*.39;
            const heightHere = width*1.5;
            const start = drift-width*.5;
            const depth = .035+random()*.1;
            const point = (u,v) => [
                x+axis[0]*u+axis[1]*depth,y+v,z+axis[1]*u-axis[0]*depth
            ];
            const column = Math.floor(random()*3);
            const lean = .26*Math.sin(angle);
            quad(ivy,[point(start,height),point(start+width,height),
                point(start+width+lean,height+heightHere),point(start+lean,height+heightHere)],
                [column/3,.5,1/3,.5]);
            if (random()<.18) {
                const d = random()<.5 ? -.48 : .48;
                quad(ivy,[point(start+d,height-.6),point(start+d+width,height-.6),
                    point(start+width,height+.7),point(start,height+.7)],[1/3,0,1/3,.5]);
            }
        }
    }

    function trail([x,z],side) {
        const height = .61+random()*.72;
        const top = .08+random()*.1;
        const front = z-side*.11;
        const w = height*.31;
        quad(ivy,[[x-w,top-height,front],[x+w,top-height,front],
            [x+w,top,z],[x-w,top,z]],[1/3,0,1/3,.5]);
    }

    function finish() {
        addMesh(scene,materials.get('IvyLeaf'),ivy);
        const fallen = materials.get('IvyLeaf').clone();
        fallen.color.set(0xd0a76e);
        addMesh(scene,fallen,leaves);
        addMesh(scene,new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,roughness:.96}),blades);
    }
    return {patch,vine,trail,finish};
}
