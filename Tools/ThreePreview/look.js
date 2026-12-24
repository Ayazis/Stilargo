import {loadSky} from './source.js';
import * as T from 'three';
import { HDRLoader } from './HDRLoader.js';

const presets = [
    {
        sun:[-44,24,28],direct:0xffdebc,power:6.1,sky:0x9fcbff,fill:.46,
        horizon:0xffefdc,zenith:0x7bb1df,glow:1.15,haze:0xb9c6ce,density:.009,
        river:0x164143,lamp:0,bulb:.03,exposure:1.01
    },
    {
        sun:[-27,50,-12],direct:0xe8effa,power:.91,sky:0xe0ecfc,fill:.55,
        horizon:0xd9d8c8,zenith:0xa8bdd2,glow:.26,haze:0xc2cacc,density:.015,
        river:0x21484b,lamp:5,bulb:.76,exposure:1.06
    },
    {
        sun:[-40,20,-28],direct:0xacc7ff,power:.46,sky:0x84a8f3,fill:.2,
        horizon:0x6a6779,zenith:0x193864,glow:.21,haze:0x455475,density:.0095,
        river:0x0f2429,lamp:48,bulb:7.8,exposure:1.24
    },
    {
        sun:[52,12,-4],direct:0xffae6c,power:4.7,sky:0x859bde,fill:.34,
        horizon:0xc28b6b,zenith:0x4c6588,glow:1.36,haze:0xd9a17c,density:.0105,
        river:0x19373c,lamp:17,bulb:3.3,exposure:1.08
    }
];

function atmosphere(hdr) {
    const material = new T.ShaderMaterial({
        side:T.BackSide,depthWrite:false,
        uniforms:{
            sky:{value:hdr},direction:{value:new T.Vector3()},zenith:{value:new T.Color()},
            horizon:{value:new T.Color()},glow:{value:0}
        },
        vertexShader:`
            varying vec3 ray;
            void main() {
                ray = position;
                gl_Position = (projectionMatrix*vec4(mat3(viewMatrix)*ray,1.)).xyww;
            }`,
        fragmentShader:`
            uniform sampler2D sky;
            uniform vec3 horizon,zenith,direction;
            uniform float glow;
            varying vec3 ray;
            void main() {
                vec3 r = normalize(ray);
                vec2 uv = vec2(atan(r.z,r.x)*.15915494+.5,asin(clamp(r.y,-1.,1.))*.31830989+.5);
                vec3 cloud = texture2D(sky,uv).rgb;
                float high = smoothstep(-.05,.7,r.y);
                vec3 diffuse = mix(horizon,zenith,high);
                float disc = max(dot(direction,r),0.);
                float scattering = pow(disc,9.)*.28+pow(disc,180.)*.87+pow(disc,22000.)*22.;
                vec3 air = diffuse*mix(vec3(1.),cloud,smoothstep(-.04,.18,r.y));
                gl_FragColor = vec4(air + glow*scattering*vec3(1.,.56,.26),1.);
            }`
    });
    const dome = new T.Mesh(new T.SphereGeometry(160,48,24),material);
    dome.frustumCulled = false;
    dome.renderOrder = 20;
    return dome;
}

export async function lighting(world,renderer) {
    const {scene,water,lamps,materials} = world;
    const hdr = await loadSky(new HDRLoader());
    hdr.mapping = T.EquirectangularReflectionMapping;
    scene.environment = hdr;
    const dome = atmosphere(hdr);
    world.dome = dome;
    const sun = new T.DirectionalLight();
    world.sun = sun;
    sun.castShadow = true;
    Object.assign(sun.shadow.camera,{left:-42,right:42,top:34,bottom:-34,near:1,far:120});
    sun.shadow.mapSize.set(4096,4096);
    sun.shadow.normalBias = .012;
    sun.shadow.bias = -.00004;
    const bounce = new T.HemisphereLight(0xfffaf0,0x92755b);
    scene.add(sun,bounce,dome);
    const sky = dome.material.uniforms;
    const river = water.material.uniforms;
    return index => {
        const p = presets[index];
        sun.position.fromArray(p.sun);
        sun.color.set(p.direct);
        sun.intensity = p.power;
        bounce.color.set(p.sky);
        bounce.intensity = p.fill*.79;
        scene.environmentIntensity = p.fill*.53;
        sky.zenith.value.set(p.zenith);
        sky.horizon.value.set(p.horizon);
        sky.direction.value.copy(sun.position).normalize();
        sky.glow.value = p.glow;
        scene.fog = new T.FogExp2(p.haze,p.density);
        river.color.value.set(p.river);
        river.lampLight.value = p.lamp/55;
        materials.get('Glass').emissiveIntensity = Math.max(0,p.lamp-6)*.02;
        river.haze.value.copy(scene.fog.color);
        river.density.value = p.density;
        river.sun.value.copy(sky.direction.value);
        river.radiance.value.copy(sun.color).multiplyScalar(p.power);
        water.forceUpdate = true;
        materials.get('LampGlow').emissiveIntensity = p.bulb;
        lamps.forEach(light => light.intensity = p.lamp);
        renderer.toneMappingExposure = p.exposure;
        renderer.shadowMap.needsUpdate = true;
    };
}
