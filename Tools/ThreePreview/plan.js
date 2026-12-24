export const homeZ = -34;
export const floorHeight = 3.5;
export const stair = {x:1,z:homeZ-3.5};
export const landings = [{x:stair.x,z:homeZ-.5,floor:0},{x:stair.x,z:homeZ-6.5,floor:1}];
export const names = ['Study','Stairwell','Kitchen','Bedroom','Entrance hall','Dining room',
    'Guest room','Landing','Office','Nursery','Lounge','Storeroom'];

export function roomAt({x,z,floor}) {
    if (Math.abs(x)>=9 || Math.abs(z-homeZ)>=7) return -1;
    return floor*6+Math.floor((x+9)/6)+(z>=homeZ ? 3 : 0);
}

export function roomsByDoor(d) {
    return [-.45,.45].map(k=>roomAt({
        x:d.x+(d.axis==='z'?k:0),z:d.z+(d.axis==='x'?k:0),floor:d.floor
    }));
}

export const distance = (a,b) => Math.hypot(a.x-b.x,a.z-b.z);
export const elevation = p => p.floor*floorHeight+(Math.abs(p.x)<2 && Math.abs(p.z)<7 ? .8*(1-p.z*p.z/49) : 0);

export function plan() {
    const walls = [],doors = [],props = [],crates = [];
    function partition(pos,axis,half) {
        const {x,z,floor,outer,opening} = pos;
        const span = opening ? .75 : 0;
        const run = (half-span)/(span ? 2 : 1);
        const point = delta => ({x:x+(axis==='x'?delta:0),z:z+(axis==='z'?delta:0),floor});
        if (opening==='door') {
            doors.push({x,z,floor,axis,outer,open:false,kind:'door',id:doors.length});
        }
        for (const sign of span ? [-1,1] : [0]) {
            walls.push({...point((span+run)*sign),outer,axis,length:run*2});
        }
        if (opening) walls.push({x,z,axis,floor,opening,outer,length:1.5});
    }
    function prop(floor,model,box) {
        const [x,offset,w,d,turn=0] = box;
        props.push({x,z:homeZ+offset,floor,model,w,d,turn});
    }
    function chest(floor,at,loot) {
        const [x,z,turn=0] = at;
        const tall = loot==='rifle' || loot==='deed' || loot==='ammo';
        prop(floor,tall?'TallCupboard_W3':'LowChest_W3',[x,z,1.5,.5,turn]);
        const obj = props.at(-1);
        Object.assign(obj,{kind:'chest',id:crates.length,loot,tall,searched:false});
        crates.push(obj);
    }
    for (const floor of [0,1]) {
        for (const x of [-6,0,6]) {
            for (const side of [-1,1]) {
                const entry = side===1 && x===0 && floor===0;
                partition({x,z:homeZ+7*side,floor,outer:side,opening:entry?'door':'window'},'x',3);
            }
            partition({x,z:homeZ,floor,opening:'door'},'x',3);
        }
        for (const z of [homeZ-3.5,homeZ+3.5]) {
            for (const side of [-1,1]) {
                partition({x:9*side,z,floor,outer:side,opening:'window'},'z',3.5);
                partition({x:3*side,z,floor,opening:'door'},'z',3.5);
            }
        }
        prop(floor,'BedSingle',[-8,2,1,2]);
        prop(floor,'BedsideTable',[-7.16,1.25,.44,.44]);
        prop(floor,'TableSet',[5,4.95,1.45,1.34]);
        prop(floor,'ChairFallen',[7.6,4.55,.93,.55]);
        prop(floor,'TableSet',[-7.25,-4.55,1.45,1.34]);
        prop(floor,'LoosePlanks',[-1.4,-5.7,1.64,.3]);
        prop(floor,'Fridge',[8.42,-6.15,.72,1.1]);
        prop(floor,'Toolbox',[1.9,1.05,.44,.22]);
        prop(floor,'Cooker',[7.48,-6.48,.6,.7]);
    }
    chest(0,[-4.45, .55],'supplies');
    chest(0,[-4.55,-6.55],'rifle');
    chest(0,[-1.68,6.45,Math.PI],'ammo');
    chest(0,[4.27,-6.55],'medical');
    chest(0,[7.28,6.55,Math.PI],'supplies');
    chest(1,[-4.4,-6.55],'deed');
    chest(1,[-4.4,.55],'ammo');
    chest(1,[4.4,-6.55],'medical');
    chest(1,[7.28,6.55,Math.PI],'supplies');
    const sites = [
        {x:8,z:-14,name:'Grocer'}, {x:-8,z:-14,name:'Workshop'}, {x:8,z:14,name:'South quay'}
    ].map((site,id)=>({...site,id,floor:0,kind:'site',held:false}));
    return {walls,doors,props,crates,sites};
}
