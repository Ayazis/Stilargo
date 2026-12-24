import * as T from 'three';
import {image} from './materials.js';
import {distance,elevation,landings,stair} from './plan.js';
import {knifeMesh} from './knife.js';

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

const blendSeconds = .18;
const paces = [['walk','unarmedWalk'],['run','unarmedRun'],['crouchWalk','crouchWalk']];

function mutantMotion(unit) {
    if (unit.hp<=0) return unit.takenDown?'takedown':'fall';
    if (unit.attack>0) return 'attack';
    return unit.path.length?'move':'idle';
}

function soldierMotion(unit) {
    const gear = unit.armed?0:1;
    if (unit.action?.kind==='Stairs' && !unit.path.length) return paces[0][gear];
    if (unit.path.length) return paces[unit.mode??0][gear];
    if (unit.action?.kind==='Takedown') return 'strike';
    if (unit.action?.kind==='Search') return unit.action.target.tall?(unit.armed?'idle':'unarmedIdle'):'crouch';
    if (unit.attack>0) return unit.armed?'aim':'strike';
    if (unit.reloading>0) return 'reload';
    if (unit.mode===2) return 'crouch';
    return unit.armed?'idle':'unarmedIdle';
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
    const hand = new T.Group();
    hand.scale.setScalar(.01);
    const socket = new T.Group();
    socket.matrixAutoUpdate = false;
    hand.add(socket);
    group.add(hand);
    const placement = new T.Matrix4();
    if (pack.hand) {
        socket.add(knifeMesh());
        placement.makeScale(100,100,100).setPosition(...pack.hand.palm);
    }
    const right = new T.Vector3(),left = new T.Vector3();
    const stride = 16*bones.length+6;
    const pose = new Float32Array(stride),from = new Float32Array(stride);
    let elapsed = 0,blended = blendSeconds,previous,last;
    function playbackRate(clip,unit,dt) {
        const moved = last ? distance(last,unit) : 0;
        last = {x:unit.x,z:unit.z};
        if (!clip.speed || !unit.path.length || !dt) return 1;
        return T.MathUtils.clamp(moved/dt/clip.speed,.4,2);
    }
    function sample(clip,once) {
        const progress = elapsed/clip.duration*clip.count;
        const frame = once ? Math.min(clip.count-1,progress) : progress%clip.count;
        const start = Math.floor(frame)*stride;
        const end = (Math.floor(frame)+1)%clip.count*stride;
        const t = frame%1;
        const weight = Math.min(1,blended/blendSeconds);
        for (let k=0;k<stride;k++) {
            const value = clip.frames[start+k]*(1-t)+clip.frames[end+k]*t;
            pose[k] = from[k]+(value-from[k])*weight;
        }
    }
    function animate(unit,dt) {
        const walking = unit.path.length>0;
        const mutant = unit.kind==='mutant';
        const motion = mutant ? mutantMotion(unit) : soldierMotion(unit);
        if (motion!==previous) {
            elapsed = 0;
            if (previous) {from.set(pose);blended = 0;}
            previous = motion;
        }
        const clip = pack.clips[motion];
        const stabbing = !mutant && unit.action?.kind==='Takedown';
        elapsed += dt*(mutant?1:stabbing?clip.duration/unit.action.seconds:playbackRate(clip,unit,dt));
        blended += dt;
        sample(clip,stabbing || motion==='fall' || motion==='takedown');
        for (let i=0;i<bones.length;i++) {
            const elements = bones[i].matrixWorld.elements;
            for (let j=0;j<16;j++) elements[j] = pose[i*16+j];
        }
        grip.visible = !!unit.armed && !stabbing;
        hand.visible = stabbing;
        if (stabbing) socket.matrix.multiplyMatrices(bones[pack.hand.bone].matrixWorld,placement);
        if (grip.visible) {
            right.fromArray(pose,stride-6);
            left.fromArray(pose,stride-3);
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
