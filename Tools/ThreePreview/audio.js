import {distance} from './plan.js';
import {loadAsset} from './source.js';

export const cues = [
    'RifleShot','EnemyRifleShot','RifleReload','FootstepIndoor','FootstepOutdoor','PunchStrike','KnifeStrike',
    'MutantAlert','MutantAttack','MutantHurt','MutantDeath','MutantFootstep','Bandage','BottleShatter','Claim',
    'DrawerSlide','CupboardCreak','DoorOpen','DoorClose'
];

export const audioAsset = file => 'audio-'+file.replace('/','-');

export function gameAudio(settings,game) {
    const recordings = new Map((settings?.recordings??[]).map(recording=>[recording.cue,recording]));
    const clips = new Map();
    let context,bus,muted = false;
    function unlock() {
        if (!recordings.size || !globalThis.AudioContext) return;
        if (!context) {
            context = new AudioContext();
            bus = context.createGain();
            bus.gain.value = muted?0:settings.masterVolume*settings.effectsVolume;
            bus.connect(context.destination);
            for (const {closeFiles,distantFiles=[]} of recordings.values()) {
                for (const file of [...closeFiles,...distantFiles]) {
                    if (clips.has(file)) continue;
                    const clip = loadAsset(audioAsset(file)).then(response=>response.arrayBuffer())
                        .then(bytes=>context.decodeAudioData(bytes)).catch(error=>{
                            console.warn('Could not load gameplay sound',file,error);
                            return null;
                        });
                    clips.set(file,clip);
                }
            }
        }
        if (context.state!=='running') context.resume().catch(error=>console.warn('Could not enable game audio',error));
    }
    function toggle() {
        muted = !muted;
        if (bus) bus.gain.setTargetAtTime(muted?0:settings.masterVolume*settings.effectsVolume,context.currentTime,.03);
        return muted;
    }
    async function play(event,cameraYaw) {
        const recording = recordings.get(event.cue);
        if (!context || muted || !recording) return;
        const listener = game.selectedUnit();
        const from = event.from;
        const sameFloor = from.floor===listener.floor;
        const metres = Math.hypot(distance(listener,from),3.5*(listener.floor-from.floor));
        const range = recording.audibleMetres??settings.silentDistanceMetres;
        const attenuation = Math.max(0,1-Math.max(0,metres-settings.fullVolumeDistanceMetres)/
            Math.max(1,range-settings.fullVolumeDistanceMetres));
        if (!attenuation || metres>=range) return;
        const clear = sameFloor && game.nav.clearWay(listener,from);
        const files = metres>settings.distantBlendStartMetres && recording.distantFiles?.length
            ? recording.distantFiles : recording.closeFiles;
        const file = files[Math.floor(Math.random()*files.length)];
        const buffer = await clips.get(file);
        if (!buffer || context.state!=='running' || muted || game.paused) return;
        const source = context.createBufferSource();
        const gain = context.createGain();
        const filter = context.createBiquadFilter();
        const pan = context.createStereoPanner();
        const dx = from.x-listener.x,dz = from.z-listener.z;
        pan.pan.value = Math.max(-.8,Math.min(.8,(dx*Math.cos(cameraYaw)-dz*Math.sin(cameraYaw))/9));
        source.buffer = buffer;
        source.playbackRate.value = 1+(Math.random()*2-1)*settings.pitchVariation;
        gain.gain.value = recording.volume*attenuation*(clear || metres<1.6?1:sameFloor?.42:.18);
        filter.frequency.value = clear || metres<1.6?18000:1100;
        source.connect(filter).connect(gain).connect(pan).connect(bus);
        source.start();
    }
    return {unlock,toggle,play,available:recordings.size>0 && !!globalThis.AudioContext};
}
