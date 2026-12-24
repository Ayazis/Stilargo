import * as T from 'three';
import {roomAt,homeZ,floorHeight,stair} from './plan.js';

export function house(world,game) {
    const {scene,models} = world;
    const walls = [],doors = [],pieces = [];
    const upperMaterials = new Map(),roofMaterials = new Map();
    const entry = game.layout.doors.find(d=>d.outer);
    let cutaway = 1;
    function fadeMaterial(material,variants) {
        if (!variants.has(material)) {
            const copy = material.clone();
            copy.alphaHash = true;
            variants.set(material,copy);
        }
        return variants.get(material);
    }
    function part(name,at,{turn=0,width=1,depth=1,height=0}={}) {
        const item = models[name].clone();
        if (at.floor>0) item.traverse(mesh=>{
            if (!mesh.isMesh) return;
            const variants = at.floor===1?upperMaterials:roofMaterials;
            mesh.material = Array.isArray(mesh.material)
                ? mesh.material.map(m=>fadeMaterial(m,variants))
                : fadeMaterial(mesh.material,variants);
        });
        item.position.set(at.x,at.floor*floorHeight+height,at.z);
        item.rotation.y = turn;
        item.scale.set(width,1,depth);
        scene.add(item);
        return item;
    }
    const roof = part('StartHouseRoof',{x:0,z:homeZ,floor:2});
    const stairs = part('Stairs',{...stair,floor:0},{turn:Math.PI/2});
    for (let floor=0;floor<2;floor++) {
        for (let i=0;i<6;i++) {
            for (let j=0;j<8;j++) {
                const p = {x:i*3-7.5,z:homeZ+(j-3.5)*1.75,floor};
                if (floor && i===3 && (j===1 || j===2)) continue;
                const edge = floor && i===3 && (j===0 || j===3);
                if (edge) p.z += j===0 ? -.375 : .375;
                pieces.push({item:part('FloorSingleA',p,{depth:edge?.5:.875}),p});
            }
        }
    }
    const side = {x:2.5,z:stair.z,floor:1};
    pieces.push({item:part('FloorSingleA',side,{width:1/3,depth:2.5}),p:side});
    for (const p of game.layout.props) {
        const item = part(p.model,p,{turn:p.turn});
        pieces.push({item,p});
    }
    for (const w of game.layout.walls) {
        const turn = w.axis==='z' ? (w.outer??1)*Math.PI/2 : w.outer===-1?Math.PI:0;
        const full = [],cut = [];
        if (w.opening==='window') {
            cut.push(part('GroundSill_150',w,{turn}));
            full.push(part('GroundWindow',w,{turn,height:.9}),part('GroundLintel_150',w,{turn,height:2.8}));
        } else if (w.opening==='door') {
            full.push(part(w.outer?'GroundDoorLintel_150':'InnerHeader_150',w,{turn,height:2.3}));
        } else {
            const count = Math.ceil(w.length/2);
            const width = w.length/count;
            for (let i=0;i<count;i++) {
                const shift = (i+.5)*width-w.length/2;
                const at = {...w,x:w.x+(w.axis==='x'?shift:0),z:w.z+(w.axis==='z'?shift:0)};
                const transform = {turn,width:width/2};
                full.push(part(w.outer?'GroundHeld_200A':'InnerHeld_200A',at,transform));
                cut.push(part('Cut_200',at,transform));
            }
        }
        walls.push({w,full,cut});
    }
    for (const d of game.layout.doors) {
        const item = part('DoorInside_W3',d,{turn:d.axis==='z'?Math.PI/2:0});
        const pivots = [];
        for (const leaf of [...item.children]) {
            if (leaf.name==='Frame') continue;
            const sign = leaf.name==='Leaf_A' ? -1 : 1;
            const hinge = new T.Group();
            hinge.position.x = sign*.73;
            item.add(hinge);
            hinge.add(leaf);
            leaf.position.x = -hinge.position.x;
            pivots.push({hinge,sign});
        }
        doors.push({item,d,pivots});
    }

    function update(camera,view,dt) {
        const u = game.selectedUnit();
        const inside = roomAt(u)>=0;
        const approachesEntry = entry.open || (game.peek?.active && game.peek.door===entry);
        const byEntry = Math.hypot(u.x-entry.x,u.z-entry.z);
        const opening = view?0:inside?1:approachesEntry?1-T.MathUtils.smoothstep(byEntry,1,3.8):0;
        cutaway = view?0:T.MathUtils.damp(cutaway,opening,8,dt);
        const active = !view && (inside || cutaway>.25);
        const upstairs = u.floor===1;
        const ascending = u.action?.kind==='Stairs' && !u.path.length;
        const upperOpacity = upstairs?1:1-cutaway;
        const floorShown = floor => floor===0 || upperOpacity>.012;
        for (const material of roofMaterials.values()) material.opacity = 1-cutaway;
        for (const material of upperMaterials.values()) material.opacity = upperOpacity;
        roof.visible = cutaway<.988;
        stairs.visible = true;
        for (const {item,p} of pieces) {
            item.visible = floorShown(p.floor);
            if (p.searched) {
                for (const child of item.children) {
                    if (child.name==='Drawer_Open') child.position.z = .29;
                    if (child.name.startsWith('Door_') || child.name.startsWith('Lock_')) child.visible = false;
                }
            }
        }
        for (const {w,full,cut} of walls) {
            const shown = floorShown(w.floor);
            const axis = w.axis==='x'?'z':'x';
            const anchor = game.peek?.active?game.peek.eye:u;
            const low = active && w.floor===u.floor && ((camera.position[axis]-w[axis])*(anchor[axis]-w[axis])<0 ||
                Math.abs(anchor[axis]-w[axis])<.7 || (w.outer && !inside && w.axis==='x' && w.outer===1));
            for (const item of full) item.visible = shown && !low;
            for (const item of cut) item.visible = shown && (low || !!w.opening);
        }
        for (const {item,d,pivots} of doors) {
            item.visible = floorShown(d.floor);
            for (const {hinge,sign} of pivots) {
                hinge.rotation.y = T.MathUtils.damp(hinge.rotation.y,d.open?sign*1.52:0,10,dt);
            }
        }
        for (const item of world.obstructions) {
            const dx = item.position.x-u.x,dz = item.position.z-u.z;
            const cam = camera.position;
            const length = Math.max(.001,Math.hypot(cam.x-u.x,cam.z-u.z));
            const along = (dx*(cam.x-u.x)+dz*(cam.z-u.z))/length;
            const across = Math.abs(dx*(cam.z-u.z)-dz*(cam.x-u.x))/length;
            item.visible = view || !(along>0 && along<length+4 && across<6.2);
        }
        world.inside = active;
        world.cutaway = cutaway;
        world.movingCutaway = Math.abs(cutaway-opening)>.012 || ascending;
    }
    return update;
}
