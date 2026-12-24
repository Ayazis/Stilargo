import * as T from 'three';
import {FBXLoader} from 'three/addons/loaders/FBXLoader.js';
import {copyFileSync,existsSync,readFileSync,writeFileSync} from 'node:fs';

const art = '../../Assets/_Project/Art/';
const joint = (root,name) => root.getObjectByName('mixamorig'+name);
const position = bone => bone.getWorldPosition(new T.Vector3());
const rotation = bone => bone.getWorldQuaternion(new T.Quaternion());
const mapped = {Pelvis:'Hips',Spine:'Spine',Spine1:'Spine1',Spine2:'Spine2',Neck:'Neck',Head:'Head'};
const limbs = {Clavicle:'Shoulder',UpperArm:'Arm',Forearm:'ForeArm',Hand:'Hand',
    Thigh:'UpLeg',Calf:'Leg',Foot:'Foot',Toe0:'ToeBase'};
for (const [part,target] of Object.entries(limbs)) {
    mapped['L_'+part] = 'Left'+target;
    mapped['R_'+part] = 'Right'+target;
}

function readRig(path) {
    const bytes = readFileSync(path+'.fbx');
    const rig = new FBXLoader().parse(bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.length),'');
    rig.updateMatrixWorld(true);
    return rig;
}

// Clips the Unity project doesn't import live next to the preview.
function clipPath(name) {
    return existsSync('animations/'+name+'.fbx') ? 'animations/'+name : art+'Animations/Mixamo/'+name;
}

function bindings(target,source) {
    const links = [];
    target.traverse(bone => {
        if (!bone.isBone) return;
        const key = bone.name.startsWith('Bip01_') ? mapped[bone.name.slice(6)] : bone.name.slice('mixamorig'.length);
        if (!key) return;
        const driver = joint(source,key);
        if (!driver) return;
        const offset = rotation(driver).invert().multiply(rotation(bone));
        // Rocketbox is authored in an A pose, Mixamo starts with arms horizontal.
        if (bone.name.startsWith('Bip01_') && key.endsWith('Arm')) {
            const next = key.replace(/ForeArm$|Arm$/,key.includes('Fore')?'Hand':'ForeArm');
            const rest = position(bone.children[0]).sub(position(bone)).normalize();
            const axis = position(joint(source,next)).sub(position(driver)).normalize();
            const align = new T.Quaternion().setFromUnitVectors(rest,axis);
            offset.copy(rotation(driver).invert().multiply(align).multiply(rotation(bone)));
        }
        links.push({bone,driver,offset,key,rest:bone.quaternion.clone()});
    });
    return links;
}

// How fast the clip carries its hips, in metres per second. Playback follows it so feet do not slide.
function groundSpeed(source,mixer,clip) {
    const hips = seconds => {
        mixer.setTime(seconds);
        source.updateMatrixWorld(true);
        return position(joint(source,'Hips'));
    };
    const start = hips(0);
    const travelled = hips(clip.duration*.999).sub(start).setY(0);
    return travelled.length()*.01/(clip.duration*.999);
}

function sampleClip(rig,clipName) {
    const {root,skin,mutant,attribute} = rig;
    const source = readRig(clipPath(clipName));
    const clip = source.animations[0];
    const mixer = new T.AnimationMixer(source);
    mixer.clipAction(clip).play();
    const links = bindings(root,source);
    const pelvis = links.find(l=>l.key==='Hips');
    const foot = links.filter(l=>l.key.endsWith('Foot'));
    const hands = ['RightHand','LeftHand'].map(key=>links.find(l=>l.key===key).bone);
    const count = Math.ceil(clip.duration*24);
    const stride = 16*skin.skeleton.bones.length+6;
    const frames = new Float32Array(count*stride);
    const matrix = new T.Matrix4();
    for (let frame=0;frame<count;frame++) {
        mixer.setTime(frame*clip.duration/count);
        source.updateMatrixWorld(true);
        for (const {bone,driver,offset} of links) {
            bone.quaternion.copy(rotation(bone.parent).invert().multiply(rotation(driver)).multiply(offset));
        }
        root.updateMatrixWorld(true);
        const center = position(pelvis.bone);
        const sole = Math.min(...foot.map(l=>position(l.bone).y));
        const shift = new T.Vector3(-center.x,(mutant?12:9)-sole,-center.z);
        const start = frame*stride;
        skin.skeleton.bones.forEach((bone,i) => {
            matrix.multiplyMatrices(bone.matrixWorld,skin.skeleton.boneInverses[i]);
            matrix.elements[12] += shift.x;
            matrix.elements[13] += shift.y;
            matrix.elements[14] += shift.z;
            matrix.toArray(frames,start+i*16);
        });
        hands.forEach((hand,i)=>position(hand).add(shift).multiplyScalar(.01).toArray(frames,start+stride-6+i*3));
    }
    for (const {bone,rest} of links) bone.quaternion.copy(rest);
    root.updateMatrixWorld(true);
    return {duration:clip.duration,count,speed:groundSpeed(source,mixer,clip),data:attribute(frames)};
}

// Where the right palm sits in the bind pose, so a held item can follow the hand bone.
function handSocket(skin) {
    const {bones,boneInverses} = skin.skeleton;
    const index = bones.findIndex(bone=>bone.name==='Bip01_R_Hand');
    const at = i => new T.Vector3().setFromMatrixPosition(boneInverses[i].clone().invert());
    const wrist = at(index);
    const palm = wrist.clone().sub(at(bones.indexOf(bones[index].parent))).setLength(8).add(wrist);
    return {bone:index,palm:palm.toArray()};
}

function character(folder,output,attribute) {
    const mutant = folder==='Warzombie';
    const dir = 'Models/Units/'+folder+'/';
    const root = readRig(art+dir+folder);
    let skin;
    root.traverse(o=>{if(o.isSkinnedMesh) skin=o;});
    const geo = skin.geometry.clone().applyMatrix4(skin.bindMatrix);
    const attributes = {};
    for (const key of ['position','normal','uv','skinIndex','skinWeight']) {
        attributes[key] = attribute(new Float32Array(geo.attributes[key].array));
    }
    const names = [skin.material].flat().map(m=>m.name);
    for (const name of names) {
        for (const kind of ['albedo','normal']) {
            const file = name+'_'+kind+'.png';
            copyFileSync(art+dir+'Textures/'+file,output+'/'+file);
        }
    }
    const groups = geo.groups.length ? geo.groups : [{start:0,count:geo.attributes.position.count,materialIndex:0}];
    const clips = {};
    const motions = mutant ? {idle:'Zombie/ZombieIdle',move:'Zombie/ZombieWalk',attack:'Zombie/ZombieAttack',fall:'Zombie/ZombieDeath',takedown:'Zombie/ZombieTakedown'} :
        {idle:'RifleIdle',walk:'RifleWalk',run:'RifleRun',crouchWalk:'RifleCrouchWalk',aim:'RifleAim',
            crouch:'RifleCrouch',reload:'RifleReload',strike:'TakedownStab',
            unarmedIdle:'UnarmedIdle',unarmedWalk:'UnarmedWalk',unarmedRun:'UnarmedRun'};
    for (const [key,name] of Object.entries(motions)) clips[key] = sampleClip({root,skin,attribute,mutant},name);
    return {names,groups,attributes,clips,bones:skin.skeleton.bones.length,hand:mutant?undefined:handSocket(skin)};
}

export function exportActors(output,attribute) {
    // Embedded FBX textures are replaced by the project's extracted colour and normal maps.
    globalThis.window = {URL:{createObjectURL:()=>''}};
    const actors = {soldier:character('Military_Male_01',output,attribute),mutant:character('Warzombie',output,attribute)};
    writeFileSync(output+'/actors.json',JSON.stringify(actors));
    copyFileSync(art+'Animations/Mixamo/SOURCE.md',output+'/Animations.md');
    copyFileSync(art+'Models/Units/LICENSE-Rocketbox.md',output+'/Rocketbox.md');
    copyFileSync(art+'Models/Units/Warzombie/SOURCE.md',output+'/Warzombie.md');
}
