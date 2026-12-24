import * as T from 'three';
import {seededRandom,verge} from './greenery.js';

function model(parts,data,materials) {
    const root = new T.Group();
    for (const part of parts) {
        const geo = new T.BufferGeometry();
        for (const key of ['position','normal','uv']) {
            const values = new Float32Array(data,...part[key]);
            geo.setAttribute(key,new T.BufferAttribute(values,key === 'uv' ? 2 : 3));
        }
        if (part.color) {
            geo.setAttribute('flutter',new T.BufferAttribute(new Float32Array(data,...part.color),3));
        }
        part.groups.forEach((g,i) => geo.addGroup(g.start,g.count,i));
        const mesh = new T.Mesh(geo,part.groups.map(g => materials.get(g.name)));
        mesh.name = part.name;
        mesh.castShadow = mesh.receiveShadow = true;
        root.add(mesh);
    }
    return root;
}

function paving(scene,materials) {
    const ground = new T.BoxGeometry(160,2,60);
    const {position,uv} = ground.attributes;
    for (let i=0;i<position.count;i++) {
        const row = Math.abs(ground.attributes.normal.getY(i))>.5;
        const u = row ? position.getX(i) : position.getX(i)+position.getZ(i);
        uv.setXY(i,u/3.6,(row ? position.getZ(i) : position.getY(i))/3.6);
    }
    for (const side of [-1,1]) {
        const bank = new T.Mesh(ground,materials.get('Paving'));
        bank.position.set(0,-1.02,side*37);
        bank.receiveShadow = true;
        scene.add(bank);
    }
}

function wires(scene) {
    const insulation = new T.MeshStandardMaterial({color:0x2a2923,roughness:.7});
    function line(a,b,sag) {
        const start = new T.Vector3(...a),end = new T.Vector3(...b);
        const low = start.clone().lerp(end,.5);
        low.y -= sag*2;
        const curve = new T.QuadraticBezierCurve3(start,low,end);
        scene.add(new T.Mesh(new T.TubeGeometry(curve,24,.015,5,false),insulation));
    }
    for (const z of [-18,18]) {
        line([-4.1,8.4,z],[4.1,7.7,z+.5],1.2);
        line([-4.1,8.5,z],[4.1,7.8,z+.5],.88);
    }
    line([-22,10,-16.2],[-25,9.5,16.2],3.1);
}

export function district(world,layout,data) {
    const {materials,lamps} = world;
    const scene = new T.Group();
    world.city = scene;
    world.scene.add(scene);
    world.obstructions = [];
    const models = {};
    world.models = models;
    for (const [name,parts] of Object.entries(layout)) models[name] = model(parts,data,materials);
    const plants = verge(scene,materials);
    const random = seededRandom(175);
    function place(name,[x,z],{turn=0,scale=1,y=0}={}) {
        if (z<-25 && Math.abs(x)<15 && z>-43) return;
        const item = models[name].clone();
        if (['PlaneTree','Willow','Tavern','House1Ruin'].includes(name) || name.startsWith('RowHouse')) world.obstructions.push(item);
        item.position.set(x,y,z);
        item.rotation.y = turn;
        item.scale.setScalar(scale);
        scene.add(item);
        return item;
    }
    function lamp(x,y,z) {
        const light = new T.PointLight(0xffae6c,0,9);
        light.position.set(x,y,z);
        scene.add(light);
        lamps.push(light);
    }
    function bank(side) {
        const turn = side<0 ? 0 : Math.PI;
        const houses = ['RowHouseMidA','RowHouseMidShop','RowHouseMidB'];
        for (let i=-8;i<=8;i++) {
            const x = i*8;
            const bridge = x%32 === 0;
            if (!bridge) {
                place(x*side===16 ? 'QuaySteps' : 'QuayWall',[x,side*7],{turn});
                const house = houses[(i+10+side)%3];
                place(house,[x,side*20],{turn});
            }
            if (Math.abs(i)>4) continue;
            if (x*side===-16 || x*side===8) {
                for (const dx of [-3.6,-3.3,-2.9,-2.5,-2.22,2.42,2.76]) {
                    plants.trail([x+dx,side*6.89],side);
                }
            }
            if (!bridge) {
                for (let j=0;j<5;j++) plants.patch(x+random()*7-3.5,side*15.65,.13+random()*.33);
                plants.patch(x-2.6,side*7.75,.22);
                plants.patch(x+2.6,side*7.7,.19);
            }
            if (Math.abs(i)%2 === 1) {
                const treeX = x+side*(i<0 ? .7 : 1.8);
                const treeZ = side*(11.35+random()*1.25);
                const willow = i*side===3;
                const scale = i*side===-1 ? .7 : .81+random()*.24;
                place(willow ? 'Willow' : 'PlaneTree',[treeX,treeZ],{turn:i,scale});
                if (i*side!==1) place('ParkBench',[treeX+1.4,side*10.4],{turn});
                for (let j=-1;j<=1;j++) {
                    if (random()<.86) place('Shrub',[treeX+j,treeZ+.62],{turn:j,scale:.42+random()*.71});
                    plants.patch(treeX+j,treeZ,.32);
                }
            } else if (!bridge) {
                place('StreetLamp',[x,side*8.4]);
                lamp(x,3.55,side*8.4);
            }
        }
        for (const x of [-4,4]) {
            for (let j=0;j<17;j++) {
                const span = 16.75+j*.24;
                const reach = 2.8+3.9*Math.sin(j*.24)+random()*1.9;
                plants.vine([x-Math.sign(x)*.06,.02,side*span],[0,-Math.sign(x)],reach);
            }
            plants.patch(x*.93,side*17,.57);
        }
        for (let i=-3;i<=3;i++) {
            if (i===0) continue;
            place(houses[(i+4)%3],[i*8+Math.sign(i)*3,side*34],{turn});
        }
        place('House1Ruin',[0,side*29],{turn:turn+.11});
        place('StreetLamp',[2.77,side*21.6]);
        lamp(2.77,3.55,side*21.6);
        for (const x of [-3.6,-2.8,1.9,3.4]) {
            plants.patch(x,side*22.8,.47);
            place('Shrub',[x,side*23.1],{turn:x,scale:.74});
        }
        place('Tavern',[-32,side*28],{turn});
        place('RowingBoat',[side*9,side*5.25],{turn:.14,y:-1.16});
        for (const x of [-14,-5,13,22]) {
            place('Reeds',[x,side*6.8],{turn:x,y:-1.55,scale:.62+random()*.35});
            place('LilyPads',[x+.5,side*6.1],{turn:x,y:-1.14,scale:.53});
        }
        for (const x of [-66,-62,-34,-30,-2,2,30,34,62,66]) {
            const block = new T.Mesh(new T.BoxGeometry(4,1.4,.15),materials.get('StoneDark'));
            block.position.set(x,-.71,side*7);
            block.receiveShadow = true;
            scene.add(block);
        }
    }
    // Stagger the skyline so side streets and the open doors in the ruin have a backdrop.
    for (const side of [-1,1]) {
        for (const x of [-18,-10,-2,6,14]) {
            place(x%3===0 ? 'RowHouseMidA' : 'RowHouseMidB',[x,side*46],{turn:side>0 ? Math.PI : 0});
        }
        for (const z of [-16,-8,0,8,16]) {
            place('RowHouseMidB',[side*80,z],{turn:-side*Math.PI/2});
            if (z!==0) place('PlaneTree',[side*70,z],{turn:z,scale:1.45});
        }
        for (const x of [-30,-24,-8,6,22,32]) {
            place('PlaneTree',[x,side*39],{scale:1.48,turn:x});
        }
        for (const x of [-37,-29,29,37]) {
            place('PlaneTree',[x,side*13.4],{scale:1.06,turn:side*x});
        }
        for (const x of [-63,-55,-47,-39,39,47,55,63]) {
            place('PlaneTree',[x,side*11],{turn:x,scale:1.2});
        }
    }
    paving(scene,materials);
    bank(-1);
    bank(1);
    for (const x of [-64,-32,0,32,64]) place('Bridge',[x,0]);
    for (const x of [-2.17,2.17]) {
        for (const z of [-6.55,6.55]) lamp(x,2.7,z);
    }
    for (const side of [-1,1]) {
        place('QuayWall',[side*72,-4],{turn:-side*Math.PI/2});
        place('QuayWall',[side*72,4],{turn:-side*Math.PI/2});
        place('wine_barrel_01',[3.8*side,side*9.5],{turn:.42});
        place('wooden_crate_01',[3*side,side*9.4],{turn:.25});
        place('wooden_crate_01',[3.1*side,side*9.4],{turn:.09,y:.34});
        plants.patch(3.55*side,side*9.12,.15);
        for (const x of [-12.4,5.2,13.3]) {
            place('planter_box_01',[x,side*15.1],{turn:.06});
            place('Shrub',[x,side*15.1],{y:.36,scale:.55,turn:x});
            place('planter_pot_clay',[x+.78,side*15],{scale:1.55});
            plants.patch(x+.7,side*14.75,.15);
        }
    }
    // Close the bevel seam between the deck and parapets.
    for (const side of [-1,1]) {
        const path = [];
        for (let i=-28;i<=28;i++) {
            const z = i/4;
            path.push(new T.Vector3(side*2.35,.8*(1-z*z/49),z));
        }
        const trim = new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(path),56,.035,6,false),
            materials.get('StoneDark'));
        trim.receiveShadow = true;
        scene.add(trim);
    }
    place('Fountain',[0,-14]);
    place('Handcart',[-4.8,-10.8],{turn:.47});
    place('Handcart',[11,13.7],{turn:-.5});
    plants.finish();
    wires(scene);
}
