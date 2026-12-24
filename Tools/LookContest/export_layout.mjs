// Exports the Three.js references of the look contest for Unity by running the web game's own code: where every model
// stands, which walls the start view cuts away, the fog map, the posed soldier, cameras, lamps, materials, and the
// meshes the web version makes in code (ivy, litter, grass, paving, trims, wires).
// Coordinates stay in Three.js space (right-handed); ContestSpace.cs mirrors them for Unity.
// Usage: node export_layout.mjs <Tools/ThreePreview folder> <output.json>
import {readFileSync, writeFileSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {pathToFileURL} from 'node:url';

const [source, output] = process.argv.slice(2);
if (!source || !output) throw Error('Usage: node export_layout.mjs <Tools/ThreePreview folder> <output.json>');

const root = resolve(source);
const web = join(root, '../../Builds/Web');
const load = file => import(pathToFileURL(join(root, file)).href);
const readJson = file => JSON.parse(readFileSync(join(web, file), 'utf8'));
const T = await load('node_modules/three/build/three.module.js');
const {district} = await load('district.js');
const {house} = await load('house.js');
const {match} = await load('match.js');
const {fogField} = await load('visibility.js');
const {surfaces, cards, scans} = await load('surfaces.js');

const round = value => Math.round(value * 1e5) / 1e5;
const hex = value => '#' + value.toString(16).padStart(6, '0');

// Every model as one named stub triangle: only its place matters here.
const stub = {position: [0, 9], normal: [0, 9], uv: [0, 6], groups: [{start: 0, count: 3, name: 'Stub'}]};
const layout = Object.fromEntries(Object.keys(readJson('town.json')).map(name => [name, [{...stub, name}]]));
const materials = {
    known: new Map(),
    get(name) {
        if (!this.known.has(name)) this.known.set(name, Object.assign(new T.MeshStandardMaterial(), {name}));
        return this.known.get(name);
    }
};
const world = {scene: new T.Scene(), lamps: [], materials};
district(world, layout, new ArrayBuffer(36));

const rules = readJson('rules.json');
const game = match(rules);
for (const crate of game.layout.crates) crate.loot = '';
const drawHouse = house(world, game, rules.StartHouse.lootShowSeconds);
const soldier = game.selectedUnit();

// The camera of game.js: center(true) places it, followCamera() then sets its distance.
const eyeOffset = new T.Vector3(2.4, 8.9, 6.6).setLength(11);
const startTarget = new T.Vector3(soldier.x, .4, soldier.z);
const startCamera = new T.PerspectiveCamera();
startCamera.position.copy(startTarget).add(eyeOffset);

const items = [...world.city.children, ...world.scene.children].filter(child => child !== world.city && !child.isLight);
function shown(view) {
    for (let i = 0; i < 20; i++) drawHouse(startCamera, view, 1);
    return new Map(items.map(item => [item, item.visible]));
}
const inHouse = shown(false);
const inTown = shown(true);
world.scene.updateMatrixWorld(true);

const placements = [];
const meshes = [];
function addMesh(material, geometry, flags) {
    const flat = geometry.index ? geometry.toNonIndexed() : geometry;
    const {position, normal, uv, color} = flat.attributes;
    meshes.push({
        material, ...flags, positions: [...position.array].map(round), normals: [...normal.array].map(round),
        uvs: uv ? [...uv.array].map(round) : [], colors: color ? [...color.array].map(round) : []
    });
}
for (const item of items) {
    const flags = {town: inTown.get(item), house: inHouse.get(item)};
    if (!flags.town && !flags.house) continue;
    if (item.isGroup) {
        let model;
        item.traverse(part => model ??= part.isMesh ? part.name : undefined);
        const {position: p, rotation, scale} = item;
        placements.push({
            model, ...flags, x: round(p.x), y: round(p.y), z: round(p.z), turnRadians: round(rotation.y),
            scaleX: round(scale.x), scaleY: round(scale.y), scaleZ: round(scale.z)
        });
        continue;
    }
    if (!item.isMesh) throw Error('Unexpected ' + item.type);
    const fallen = item.material.name === 'IvyLeaf' && item.material.color.getHex() === 0xd0a76e;
    const name = fallen ? 'FallenLeaves' : item.material.name || (item.material.vertexColors ? 'Grass' : 'Wire');
    addMesh(name, item.geometry.clone().applyMatrix4(item.matrixWorld), flags);
}

// The soldier in the first frame of the unarmed idle, skinned here so both versions show the same pose.
function poseSoldier() {
    const {soldier: pack} = readJson('actors.json');
    const file = readFileSync(join(web, 'town.bin'));
    const data = file.buffer.slice(file.byteOffset, file.byteOffset + file.byteLength);
    const read = ([start, length]) => new Float32Array(data, start, length);
    const {position, normal, uv, skinIndex, skinWeight} =
        Object.fromEntries(Object.entries(pack.attributes).map(([key, range]) => [key, read(range)]));
    const frames = read(pack.clips.unarmedIdle.data);
    const bones = Array.from({length: pack.bones}, (_, i) => new T.Matrix4().fromArray(frames, i * 16));
    const place = new T.Matrix4().makeRotationY(soldier.yaw).setPosition(soldier.x, 0, soldier.z);
    const posed = {position: new Float32Array(position.length), normal: new Float32Array(normal.length)};
    const v = new T.Vector3(), n = new T.Vector3(), part = new T.Vector3();
    for (let i = 0; i < position.length / 3; i++) {
        v.set(0, 0, 0);
        n.set(0, 0, 0);
        for (let k = 0; k < 4; k++) {
            const weight = skinWeight[i * 4 + k];
            if (!weight) continue;
            const bone = bones[skinIndex[i * 4 + k]];
            v.addScaledVector(part.fromArray(position, i * 3).applyMatrix4(bone), weight);
            n.addScaledVector(part.fromArray(normal, i * 3).transformDirection(bone), weight);
        }
        v.multiplyScalar(.01).applyMatrix4(place).toArray(posed.position, i * 3);
        n.transformDirection(place).toArray(posed.normal, i * 3);
    }
    for (const {start, count, materialIndex} of pack.groups) {
        const geometry = new T.BufferGeometry();
        const cut = (array, size) => new T.BufferAttribute(array.slice(start * size, (start + count) * size), size);
        geometry.setAttribute('position', cut(posed.position, 3));
        geometry.setAttribute('normal', cut(posed.normal, 3));
        geometry.setAttribute('uv', cut(uv, 2));
        addMesh('Soldier:' + pack.names[materialIndex], geometry, {town: false, house: true});
    }
}
poseSoldier();

const bounds = {x: -32, z: -46, width: 128, depth: 144, cell: .5};
const fog = {...bounds, values: [...fogField(bounds, 0).update(game.visionSources(), game.nav.visible)]};

// materials.js: tagsFor() and the plain materials of makeMaterials().
function wearOf(name) {
    if (['Paving', 'Cobble'].includes(name)) return 'Street';
    if (name.startsWith('Stone') || name === 'Ashlar') return 'Quay';
    if (name.endsWith('Baked') || name === 'Bark' || name === 'PartyWall') return 'Foot';
    return '';
}
const looks = [
    ...Object.entries(surfaces).map(([name, {sheet, metres = 0, color = 0xffffff}]) =>
        ({name, sheet, metres: name === 'Paving' ? 3.6 : metres, tint: hex(color), kind: 'Scan', wear: wearOf(name)})),
    ...Object.entries(cards).map(([name, {sheet, color}]) => ({name, sheet, metres: 0, tint: hex(color), kind: 'Card', wear: ''})),
    {name: 'FallenLeaves', sheet: cards.IvyLeaf.sheet, metres: 0, tint: hex(0xd0a76e), kind: 'Card', wear: ''},
    ...scans.map(name => ({name, sheet: name, metres: 0, tint: '#ffffff', kind: 'Prop', wear: ''}))
];

const views = {bridge: [[17.4, 8.2, 4.7], [.3, 2.7, -6.6]], overview: [[18, 35, 20], [0, 0, -2]],
    waterline: [[-15.7, .74, 1.3], [-1.4, 1.9, -4.7]]};
const point = (x, y, z) => ({x: round(x), y: round(y), z: round(z)});
const cameras = [
    ...Object.entries(views).map(([name, [eye, target]]) => ({name, house: false, eye: point(...eye), target: point(...target)})),
    {name: 'house_start', house: true, eye: point(...startCamera.position), target: point(...startTarget)}
];
const lamps = world.lamps.map(({position: p}) => point(p.x, p.y, p.z));
const lantern = point(soldier.x + .4, 3, soldier.z + 1);
const ring = point(soldier.x, 0, soldier.z);
writeFileSync(output, JSON.stringify({placements, meshes, surfaces: looks, cameras, lamps, lantern, ring, fog}));

const count = key => placements.filter(p => p[key]).length;
console.log({placements: placements.length, town: count('town'), house: count('house'), lamps: lamps.length,
    meshes: meshes.map(m => m.material + ' ' + m.positions.length / 9).filter((m, i, all) => all.indexOf(m) === i),
    fogSeen: fog.values.filter(v => v === 255).length, soldier: [soldier.x, soldier.z, soldier.yaw]});
