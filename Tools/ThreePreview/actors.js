import * as T from 'three';
import {image} from './materials.js';
import {elevation,landings,stair} from './plan.js';

async function asset(pack,data) {
    const geometry = new T.BufferGeometry();
    for (const [key,range] of Object.entries(pack.attributes)) {
        const size = key==='uv'?2:key.startsWith('skin')?4:3;
        geometry.setAttribute(key,new T.BufferAttribute(new Float32Array(data,...range),size));
    }
    for (const g of pack.groups) geometry.addGroup(g.start,g.count,g.materialIndex);
    const materials = await Promise.all(pack.names.map(async name=>{
        const map = await image(name+'_albedo.png',1024);
        const normalMap = await image(name+'_normal.png',1024);
        return new T.MeshStandardMaterial({map,normalMap,roughness:.72});
    }));
    for (const clip of Object.values(pack.clips)) clip.frames = new Float32Array(data,...clip.data);
    return {...pack,materials,geometry};
}

function person(pack,rifle,rival) {
    const group = new T.Group();
    const bones = Array.from({length:pack.bones},()=>new T.Bone());
    const body = new T.SkinnedMesh(pack.geometry,rival ? pack.materials.map(m=>{
        const dye = m.clone();
        dye.color.set(0xed8463);
        return dye;
    }) : pack.materials);
    body.bindMode = T.DetachedBindMode;
    body.bind(new T.Skeleton(bones),new T.Matrix4());
    body.scale.setScalar(.01);
    body.frustumCulled = false;
    body.receiveShadow = true;
    const gun = rifle.clone();
    const forward = new T.Vector3(0,0,1);
    gun.traverse(item=>item.castShadow=false);
    gun.rotation.y = Math.PI;
    const grip = new T.Group();
    grip.add(gun);
    const shadow = new T.Mesh(new T.CircleGeometry(.38,32),new T.MeshBasicMaterial({
        color:0x100b06,transparent:true,opacity:.32,depthWrite:false
    }));
    shadow.rotation.x = -Math.PI/2;
    shadow.position.y = .047;
    group.add(body,grip,shadow);
    const right = new T.Vector3(),left = new T.Vector3();
    let elapsed = 0,previous;
    function animate(unit,dt) {
        const walking = unit.path.length>0;
        const mutant = unit.kind==='mutant';
        let motion = walking?'move':'idle';
        if (unit.mode===2 && !walking) motion = 'crouch';
        if (unit.reloading>0 && !walking) motion = 'reload';
        if (unit.action?.kind==='Stairs') motion = 'move';
        if (unit.attack>0) motion = mutant?'attack':unit.armed?'aim':'strike';
        if (unit.hp<=0 && mutant) motion = 'fall';
        if (motion!==previous) elapsed = 0;
        previous = motion;
        const clip = pack.clips[motion];
        const speed = walking && !mutant ? [.55,1,.41][unit.mode] : 1;
        elapsed += dt*speed;
        const frame = motion==='fall' ? Math.min(clip.count-1,elapsed/clip.duration*clip.count) :
            elapsed/clip.duration*clip.count%clip.count;
        const stride = 16*bones.length+6;
        const start = Math.floor(frame)*stride;
        const end = (Math.floor(frame)+1)%clip.count*stride;
        const t = frame%1;
        for (let i=0;i<bones.length;i++) {
            const elements = bones[i].matrixWorld.elements;
            for (let j=0;j<16;j++) {
                const k = i*16+j;
                elements[j] = clip.frames[start+k]*(1-t)+clip.frames[end+k]*t;
            }
        }
        grip.visible = !!unit.armed;
        if (grip.visible) {
            right.fromArray(clip.frames,start+stride-6);
            left.fromArray(clip.frames,start+stride-3);
            grip.position.copy(right);
            grip.quaternion.setFromUnitVectors(forward,left.sub(right).normalize());
            gun.position.set(0,.075,.09);
        }
        group.position.set(unit.x,elevation(unit)+.04,unit.z);
        group.rotation.y = unit.yaw;
        if (unit.action?.kind==='Stairs' && !walking) {
            const progress = 1-unit.action.left/unit.action.seconds;
            const a = landings[unit.floor],b = landings[1-unit.floor];
            group.position.set(stair.x,T.MathUtils.lerp(elevation(a),elevation(b),progress),T.MathUtils.lerp(a.z,b.z,progress));
            group.rotation.y = unit.floor?0:Math.PI;
        }
        if (unit.hp<=0 && !mutant) group.rotation.x = -Math.PI/2;
    }
    return {group,body,animate};
}

export async function characters(world,config,data) {
    const soldier = await asset(config.soldier,data);
    const mutant = await asset(config.mutant,data);
    const figures = new Map();
    return (unit,dt,visible) => {
        if (!figures.has(unit)) {
            const view = person(unit.kind==='mutant'?mutant:soldier,world.models.Rifle,unit.kind==='rival');
            world.scene.add(view.group);
            figures.set(unit,view);
        }
        const figure = figures.get(unit);
        figure.group.visible = visible && unit.dead<5;
        figure.body.castShadow = world.inside;
        if (figure.group.visible) figure.animate(unit,dt);
        return figure.group.position;
    };
}
