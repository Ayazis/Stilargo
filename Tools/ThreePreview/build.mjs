import { copyFileSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { BufferAttribute, Vector3, Texture, TextureLoader } from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
import { scans, surfaces, cards } from './surfaces.js';
import {audioAsset,cues} from './audio.js';

import {exportActors} from './actors.mjs';
const output = '../../Builds/Web';
const art = '../../Assets/_Project/Art';
mkdirSync(output, {recursive: true});
function copy(source, name) {
    copyFileSync(source, output + '/' + name);
}

for (const name of ['index.html','source.js','town.js','look.js','surfaces.js','materials.js',
    'district.js','canal.js','finish.js','greenery.js','actors.js','house.js','plan.js','game.js','match.js','navigation.js',
    'visibility.js','fog.js','audio.js','soundfield.js','soundwaves.js','knife.js','game.css']) copy(name, name);

for (const name of ['three.module.js','three.core.js']) copy('node_modules/three/build/' + name,name);
copy('node_modules/three/LICENSE','three-license.txt');
for (const path of ['controls/OrbitControls','objects/Reflector','loaders/HDRLoader']) {
    copy('node_modules/three/examples/jsm/' + path + '.js',path.split('/')[1] + '.js');
}
copy(art + '/Skies/overcast_soil_puresky/overcast_soil_puresky.hdr','sky.hdr');

// The FBX files reference Blender paths. Resolve maps by Stilargo material name instead.
TextureLoader.prototype.load = () => new Texture();
const models = {};
const chunks = [];
let offset = 0;
function attribute(array) {
    chunks.push(Buffer.from(array.buffer, array.byteOffset, array.byteLength));
    const start = offset;
    offset += array.byteLength;
    return [start, array.length];
}

function copySheet(name, directory, extension) {
    for (const kind of ['albedo','normal','mask']) {
        const file = name + '_' + kind + '.' + (kind === 'mask' ? 'png' : extension);
        copy(directory + '/' + name + '/' + file, file);
    }
}

// Most masonry has no UVs. Keep each triangle on one plane, even at bevels.
function project(geometry, group, metres) {
    const {position, normal, uv} = geometry.attributes;
    const n = new Vector3();
    for (let i=group.start; i<group.start+group.count; i+=3) {
        n.fromBufferAttribute(normal,i);
        const top = Math.abs(n.y) > Math.max(Math.abs(n.x),Math.abs(n.z));
        const side = Math.abs(n.x) > Math.abs(n.z);
        for (let j=i; j<i+3; j++) {
            const u = !top && side ? position.getZ(j) : position.getX(j);
            const v = top ? position.getZ(j) : position.getY(j);
            uv.setXY(j,u/metres,v/metres);
        }
    }
}

// FBX splits the bridge alone into over a thousand interleaved draw ranges.
// Reorder triangles once, retaining the original UVs and hard edges.
function pack(geo, slots) {
    const groups = [];
    let start = 0;
    for (const slot of slots.values()) {
        const count = slot.ranges.reduce((total,g) => total+g.count,0);
        groups.push({start,count,name:slot.name,color:slot.color});
        start += count;
    }
    const result = {groups};
    const keys = ['position','normal','uv'];
    if (slots.has('PlaneLeafCard')) keys.push('color');
    for (const key of keys) {
        const {array,itemSize} = geo.attributes[key];
        const sorted = new Float32Array(start*itemSize);
        let cursor = 0;
        for (const slot of slots.values()) {
            for (const range of slot.ranges) {
                const end = range.start + range.count;
                sorted.set(array.subarray(range.start*itemSize,end*itemSize),cursor);
                cursor += range.count*itemSize;
            }
        }
        if (cursor !== sorted.length) throw Error('Incomplete FBX attribute ' + key);
        result[key] = attribute(sorted);
    }
    return result;
}

// The blue vertex channel distinguishes fine twigs from the overlapping distant canopy.
// Preserve red and green for the wind weight and phase authored by foliage_cards.py.
function nearCards(range, colors) {
    const ranges = [];
    let start = range.start;
    const end = start+range.count;
    for (let i=start;i<end;i+=3) {
        if (colors.getZ(i)<.5) continue;
        if (i>start) ranges.push({start,count:i-start});
        start = i+3;
    }
    if (start<end) ranges.push({start,count:end-start});
    return ranges;
}

// A few branch tips in the original meshes have zero-length normals.
// A missing direction turns the lighting calculation and its reflections black.
function repairNormals({position,normal}) {
    const n = new Vector3(), a = new Vector3(), b = new Vector3(), c = new Vector3();
    for (let i=0;i<normal.count;i++) {
        if (n.fromBufferAttribute(normal,i).lengthSq()>.01) continue;
        const first = i-i%3;
        a.fromBufferAttribute(position,first);
        b.fromBufferAttribute(position,first+1);
        c.fromBufferAttribute(position,first+2);
        n.crossVectors(b.sub(a),c.sub(a)).normalize();
        if (!n.lengthSq()) n.set(0,1,0);
        normal.setXYZ(i,n.x,n.y,n.z);
    }
}

function exportMesh(mesh, name) {
    const geo = mesh.geometry.clone().applyMatrix4(mesh.matrixWorld);
    if (geo.index) throw Error('Unexpected indexed mesh in ' + name);
    repairNormals(geo.attributes);
    const count = geo.attributes.position.count;
    if (!geo.attributes.uv) geo.setAttribute('uv',new BufferAttribute(new Float32Array(count*2),2));
    if (!geo.groups.length) geo.addGroup(0,count,0);
    const slots = new Map();
    for (const group of geo.groups) {
        const mat = Array.isArray(mesh.material) ? mesh.material[group.materialIndex] : mesh.material;
        const key = scans.includes(name) ? name : mat.name;
        const tile = surfaces[key]?.metres;
        if (tile) project(geo,group,tile);
        if (key==='Ashlar') {
            const uv = geo.attributes.uv;
            for (let i=group.start;i<group.start+group.count;i++) uv.setXY(i,uv.getY(i),-uv.getX(i));
        }
        if (!slots.has(key)) {
            if (key.endsWith('Baked')) copySheet(key,art+'/Textures','jpg');
            slots.set(key,{name:key,color:mat.color.getHex(),ranges:[]});
        }
        const ranges = key==='PlaneLeafCard' ? nearCards(group,geo.attributes.color) : [group];
        slots.get(key).ranges.push(...ranges);
    }
    return pack(geo,slots);
}

function exportModel(name,category='') {
    const scanned = scans.includes(name);
    const dir = art + (scanned ? '/Models/Scanned' : '/Models/'+category);
    const bytes = readFileSync(dir + '/' + (category ? '' : name+'/') + name + '.fbx');
    const root = new FBXLoader().parse(bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset+bytes.length),'');
    if (scanned) {
        root.scale.setScalar(0.01);
        copySheet(name,dir,'png');
    }
    root.updateMatrixWorld();
    models[name] = [];
    root.traverse(mesh => {
        if (!mesh.isMesh || /Damaged|Broken|Floor_Boards/.test(mesh.name)) return;
        const part = exportMesh(mesh,name);
        part.name = mesh.name;
        models[name].push(part);
    });
}

for (const sheet of new Set(Object.values(surfaces).map(s => s.sheet))) {
    copySheet(sheet,art+'/Textures','jpg');
}
for (const sheet of new Set(Object.values(cards).map(c => c.sheet))) {
    const file = sheet + '_albedo.png';
    copy(art+'/Textures/'+sheet+'/'+file,file);
}
for (const name of ['RowHouseMidA','RowHouseMidB','RowHouseMidShop','House1Ruin','Tavern',
    'Bridge','QuayWall','QuaySteps','PlaneTree','Willow','RowingBoat','StreetLamp','ParkBench',
    'Shrub','Fountain','Handcart','Reeds','LilyPads',...scans]) {
    exportModel(name);
}
const kit = {
    StartHouse:['GroundHeld_200A','InnerHeld_200A','Cut_200','Stairs','FloorSingleA','GroundWindow',
        'GroundLintel_150','GroundSill_150','InnerHeader_150','GroundDoorLintel_150','StartHouseRoof'],
    RoomProps:['BedSingle','TableSet','BedsideTable','ChairFallen','Fridge','Cooker','LoosePlanks','Toolbox'],
    Doors:['DoorInside_W3'],SearchFurniture:['TallCupboard_W3','LowChest_W3'],Rifle:['Rifle']
};
for (const [category,items] of Object.entries(kit)) {
    for (const name of items) exportModel(name,category);
}
exportActors(output,attribute);
const settings = {};
for (const key of ['StartHouse','Combat','Mutants','Doors','Match','Economy','Capture','Income','Recruit','Soldiers','Healing','Audio','SoundWaves']) {
    settings[key] = JSON.parse(readFileSync('../../Assets/StreamingAssets/Config/'+key+'.json','utf8').replace(/^\uFEFF/,''));
}
const audio = '../../Assets/StreamingAssets/Audio';
const recordings = settings.Audio.recordings.filter(recording=>cues.includes(recording.cue));
settings.Audio.recordings = recordings.map(recording=>({
    ...recording,closeFiles:recording.closeFiles.slice(0,2),distantFiles:recording.distantFiles?.slice(0,2)
}));
const soundFiles = new Set(settings.Audio.recordings.flatMap(({closeFiles,distantFiles=[]})=>[...closeFiles,...distantFiles]));
for (const file of soundFiles) copy(audio+'/'+file,audioAsset(file));
for (const category of new Set([...soundFiles].map(file=>file.split('/')[0]))) {
    for (const license of readdirSync(audio+'/'+category).filter(name=>/^LICENSE.*\.md$/.test(name))) {
        copy(audio+'/'+category+'/'+license,'audio-'+category+'-'+license);
    }
}
writeFileSync(output+'/rules.json',JSON.stringify(settings));
writeFileSync(output + '/town.bin',Buffer.concat(chunks));
writeFileSync(output + '/town.json',JSON.stringify(models));
