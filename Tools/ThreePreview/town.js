import {loadAsset} from './source.js';
import * as T from 'three';
import {OrbitControls} from './OrbitControls.js';
import {canal} from './canal.js';
import {lighting} from './look.js';
import {district} from './district.js';
import {makeMaterials,breeze} from './materials.js';
import {play} from './game.js';
import {finish} from './finish.js';

const settings = new URLSearchParams(location.hash.slice(1));
const output = document.querySelector('output');
const views = [
    [[17.4,8.2,4.7],[.3,2.7,-6.6]],
    [[.6,1.96,-8.2],[11.3,2.96,-13.6]],
    [[18,35,20],[0,0,-2]],
    [[-1.8,2.1,-16.3],[.4,5.6,-28]],
    [[-15.7,.74,1.3],[-1.4,1.9,-4.7]]
];

function buttons(id, select, fallback) {
    const group = document.querySelectorAll('#'+id+' button');
    group.forEach((button,i) => button.onclick = () => {
        group.forEach(b => b.setAttribute('aria-pressed',String(b===button)));
        select(i);
    });
    (group[Number(settings.get(id) ?? fallback)] || group[fallback]).click();
}

function navigation(camera,element) {
    const controls = new OrbitControls(camera,element);
    controls.touches.ONE = T.TOUCH.ROTATE;
    controls.touches.TWO = T.TOUCH.DOLLY_PAN;
    controls.maxPolarAngle = Math.PI*.55;
    controls.minDistance = 1.4;
    controls.maxDistance = 58;
    controls.screenSpacePanning = false;
    buttons('view',i => {
        camera.position.set(...views[i][0]);
        controls.target.set(...views[i][1]);
        controls.update();
    },4);
    controls.addEventListener('change',() => {
        camera.position.y = Math.max(.5,camera.position.y);
    });
    const setClean = value => document.body.classList.toggle('clean',value);
    setClean(settings.has('clean'));
    document.querySelector('#hide').onclick = () => setClean(true);
    document.querySelector('#show').onclick = () => setClean(false);
    addEventListener('keydown',event => {
        if (event.code === 'KeyH' && !event.repeat && document.body.classList.contains('tour')) document.body.classList.toggle('clean');
    });
    return controls;
}

async function start() {
    const renderer = new T.WebGLRenderer({powerPreference:'high-performance'});
    if (!renderer.extensions.has('EXT_color_buffer_float')) throw Error('HDR rendering requires floating-point color buffers.');
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = T.PCFSoftShadowMap;
    renderer.shadowMap.autoUpdate = false;
    renderer.toneMapping = T.ACESFilmicToneMapping;
    renderer.setPixelRatio(Math.min(1.5,devicePixelRatio));
    document.body.append(renderer.domElement);
    const camera = new T.PerspectiveCamera(44,1,.12,210);
    const pipeline = finish(renderer,camera);
    const world = {scene:new T.Scene(),water:canal(),lamps:[]};
    function resize() {
        renderer.setSize(innerWidth,innerHeight);
        camera.aspect = innerWidth/innerHeight;
        camera.updateProjectionMatrix();
        pipeline.resize();
        world.water.forceUpdate = true;
    }
    addEventListener('resize',resize);
    resize();
    const [layout,data,rules,actors] = await Promise.all([
        loadAsset('town.json').then(r=>r.json()),loadAsset('town.bin').then(r=>r.arrayBuffer()),loadAsset('rules.json').then(r=>r.json()),loadAsset('actors.json').then(r=>r.json())
    ]);
    world.materials = await makeMaterials(layout,progress => {
        output.textContent = 'Loading materials  '+Math.round(progress*100)+'%';
    });
    output.textContent = 'Lighting the canal…';
    district(world,layout,data);
    world.scene.add(world.water);
    buttons('light',await lighting(world,renderer),0);
    world.controls = navigation(camera,renderer.domElement);
    const update = await play(world,{renderer,camera,rules},{actors,data});
    let last = 0;
    renderer.setAnimationLoop(time => {
        update(Math.min((time-last)/1000,.1));
        last = time;
        breeze.value = time*.001;
        world.water.material.uniforms.time.value = breeze.value;
        pipeline.render(world);
        if (!output.hidden) output.hidden = true;
    });
}
start().catch(error => {
    output.textContent = error.message;
    console.error(error);
});
