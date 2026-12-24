import * as T from 'three';
import {elevation} from './plan.js';
import {cellMetres} from './soundfield.js';

const floorLiftMetres = .1;
const soundSeconds = .25;
const mostWaves = 32;
const quietMetres = 3;
// The overlay has no exposure or bloom to lift the faint configured opacity.
const screenGain = 2.4;
const colors = [new T.Color(0xd1e6f2),new T.Color(0xf2e0c2),new T.Color(0xf2bda3)];

const vertexShader = `
    attribute vec4 spread;
    varying vec4 from;
    varying vec2 site;
    void main() {
        from = spread;
        site = position.xz;
        gl_Position = projectionMatrix*viewMatrix*vec4(position,1.);
    }`;

const fragmentShader = `
    uniform sampler2D depth;
    uniform vec2 pixel;
    uniform vec3 color;
    uniform float age, speed, spacing, radius, opacity, emitted;
    varying vec4 from;
    varying vec2 site;
    void main() {
        if (gl_FragCoord.z > texture2D(depth,gl_FragCoord.xy*pixel).r) discard;
        float leg = distance(site,from.xy);
        float behind = speed*age-from.z-leg;
        if (behind<0. || behind>speed*emitted) discard;
        float arc = 1.-smoothstep(.04,.14,abs(fract(behind/spacing)-.5));
        float fade = clamp((from.w-leg)/radius*1.5,0.,1.);
        gl_FragColor = vec4(color,opacity*arc*fade);
    }`;

function mesh(cells,floor) {
    const half = cellMetres/2;
    const corners = [[-1,-1],[-1,1],[1,1],[-1,-1],[1,1],[1,-1]];
    const position = new Float32Array(cells.length*18);
    const spread = new Float32Array(cells.length*24);
    cells.forEach(({x,z,origin},i) => corners.forEach(([sx,sz],j) => {
        const at = {x:x+sx*half,z:z+sz*half,floor};
        position.set([at.x,elevation(at)+floorLiftMetres,at.z],i*18+j*3);
        spread.set([origin.x,origin.z,origin.travelled,origin.range],i*24+j*4);
    }));
    const geometry = new T.BufferGeometry();
    geometry.setAttribute('position',new T.BufferAttribute(position,3));
    geometry.setAttribute('spread',new T.BufferAttribute(spread,4));
    return geometry;
}

export function soundWaves(settings) {
    const scene = new T.Scene();
    const uniforms = {depth:{value:null},pixel:{value:new T.Vector2()}};
    const running = [];
    function remove(wave) {
        running.splice(running.indexOf(wave),1);
        scene.remove(wave.object);
        wave.object.geometry.dispose();
        wave.object.material.dispose();
    }
    function add({cells,radius},floor) {
        if (running.length>=mostWaves) remove(running[0]);
        const speed = Math.max(settings.waveSpeedMetresPerSecond,radius/settings.longestWaveTravelSeconds);
        const loudness = T.MathUtils.clamp((radius-quietMetres)/(settings.loudNoiseMetres-quietMetres),0,1)*2;
        const low = Math.min(1,Math.floor(loudness));
        const material = new T.ShaderMaterial({
            vertexShader,fragmentShader,transparent:true,depthTest:false,depthWrite:false,side:T.DoubleSide,
            uniforms:{...uniforms,color:{value:colors[low].clone().lerp(colors[low+1],loudness-low)},
                age:{value:0},speed:{value:speed},spacing:{value:speed/settings.wavesPerSecond},
                radius:{value:radius},emitted:{value:soundSeconds},
                opacity:{value:Math.min(1,settings.waveOpacity*screenGain)}}
        });
        const object = new T.Mesh(mesh(cells,floor),material);
        object.frustumCulled = false;
        scene.add(object);
        running.push({object,floor,life:soundSeconds+radius/speed});
    }
    function update(dt,viewedFloor) {
        for (const wave of [...running]) {
            const age = wave.object.material.uniforms.age;
            age.value += dt;
            wave.object.visible = wave.floor===viewedFloor;
            if (age.value>=wave.life) remove(wave);
        }
    }
    return {scene,uniforms,add,update};
}
