import {loadAsset} from './source.js';
import * as T from 'three';
import {surfaces,cards,scans} from './surfaces.js';

// The HDRP mask packs metal, ambient occlusion and smoothness in R, G and A.
// Browser premultiplication would destroy the occlusion in matte areas.
export async function image(file, size) {
    const response = await loadAsset(file);
    const bitmap = await createImageBitmap(await response.blob(), {
        imageOrientation:'flipY',premultiplyAlpha:'none',colorSpaceConversion:'none',
        resizeWidth:size,resizeQuality:'high'
    });
    const map = new T.Texture(bitmap);
    map.wrapS = map.wrapT = T.RepeatWrapping;
    map.anisotropy = 8;
    if (file.includes('albedo')) map.colorSpace = T.SRGBColorSpace;
    map.needsUpdate = true;
    return map;
}

const weather = `
varying vec3 site;
float hashSite(vec2 p) {
    vec3 a = fract(p.xyx * vec3(0.1031,0.1030,0.0973));
    a += dot(a,a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noiseSite(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hashSite(i),hashSite(i+vec2(1,0)),f.x),
               mix(hashSite(i+vec2(0,1)),hashSite(i+1.),f.x),f.y);
}
`;

const wear = `
    vec2 patchUV = site.xz + site.y * vec2(.78,.97);
    float variation = noiseSite(patchUV*.35)*.52 + noiseSite(patchUV*1.6)*.32
                    + noiseSite(patchUV*6.6)*.16;
    float damp = 1.-smoothstep(-.2,1.12,site.y+variation*1.3-.76);
    float streak = noiseSite(patchUV*.22 + vec2(site.x+site.z,0.)*4.);
    diffuseColor.rgb *= mix(.74,1.21,variation);
    #ifdef FOOT
        diffuseColor.rgb *= mix(vec3(1.),vec3(.39,.42,.3),damp*(.6+.4*streak));
        diffuseColor.rgb *= .93+.12*streak;
    #endif
    #ifdef QUAY
        float waterline = 1.-smoothstep(-1.11,-.5,site.y + .54*variation-.32);
        diffuseColor.rgb *= mix(vec3(1.),vec3(.28,.39,.27),waterline);
        float lichen = smoothstep(.57,.74,variation*.57+streak*.32+.14*noiseSite(patchUV*30.));
        diffuseColor.rgb *= mix(vec3(1.),vec3(.44,.55,.31),lichen);
        diffuseColor.rgb *= .89+.18*noiseSite(patchUV*51.);
        roughnessFactor = mix(roughnessFactor,.24,waterline);
    #endif
    #ifdef STREET
        float pool = smoothstep(.565,.641,variation+(.92-texelMask.g)*.12);
        float margin = abs(abs(site.z)-15.6);
        float edge = 1.-smoothstep(0.,2.9,margin+variation*1.8-1.);
        diffuseColor.rgb *= mix(vec3(1.),vec3(.43,.48,.34),edge*.86);
        float grit = noiseSite(patchUV*33.);
        diffuseColor.rgb *= mix(.74,1.19,grit);
        diffuseColor.rgb *= mix(1.,.5,pool);
        roughnessFactor = mix(.74,.26,pool);
    #endif
`;

function applySheet(material, mask, tags) {
    material.defines = Object.fromEntries(tags.map(tag => [tag,1]));
    material.onBeforeCompile = shader => {
        shader.uniforms.surfaceMask = {value:mask};
        shader.vertexShader = 'varying vec3 site;\n' + shader.vertexShader.replace(
            '#include <begin_vertex>',
            '#include <begin_vertex>\n site = (modelMatrix * vec4(position,1.)).xyz;'
        );
        shader.fragmentShader = weather + 'uniform sampler2D surfaceMask;\n' + shader.fragmentShader
            .replace('#include <roughnessmap_fragment>',`
                vec4 texelMask = texture2D(surfaceMask,vMapUv);
                float roughnessFactor = clamp(1.-texelMask.a,.13,.95);
                ${wear}
            `)
            .replace('#include <metalnessmap_fragment>', 'float metalnessFactor = texelMask.r;')
            .replace('#include <normal_fragment_maps>',`
                vec3 plainNormal = normal;
                #include <normal_fragment_maps>
                #ifdef STREET
                    normal = normalize(mix(normal,plainNormal,pool*.83));
                #endif
            `)
            .replace('#include <aomap_fragment>',`
                float occlusion = mix(.15,1.,texelMask.g);
                reflectedLight.indirectDiffuse *= occlusion;
                reflectedLight.indirectSpecular *= occlusion;
            `)
            .replace('#include <opaque_fragment>',`
                #include <opaque_fragment>
                #ifdef STREET
                    // Reserve alpha on paving for the planar puddle pass.
                    gl_FragColor.a = 1.-pool;
                #endif
            `);
    };
}

function windows() {
    const glass = new T.MeshStandardMaterial({
        color:0x202c33,roughness:.17,transparent:true,opacity:.61,depthWrite:false,
        emissive:0xff9f46,emissiveIntensity:0
    });
    glass.onBeforeCompile = shader => {
        shader.vertexShader = 'varying vec3 site;\n'+shader.vertexShader.replace(
            '#include <begin_vertex>',
            '#include <begin_vertex>\n site = (modelMatrix*vec4(position,1.)).xyz;'
        );
        shader.fragmentShader = weather+shader.fragmentShader.replace('#include <emissivemap_fragment>',`
            vec2 room = vec2(floor((site.x+1.)/2.),floor(site.y/3.)+sign(site.z)*12.);
            totalEmissiveRadiance *= smoothstep(.54,.77,hashSite(room))*(.4+.6*noiseSite(site.xy*6.));
        `);
    };
    return glass;
}

export const breeze = {value:0};

function foliage(map,color,name) {
    const material = new T.MeshStandardMaterial({
        map,color,side:T.DoubleSide,roughness:.88,alphaTest:.41
    });
    // Thin leaves pass some sunlight even when the light strikes their back.
    material.onBeforeCompile = shader => {
        if (name === 'PlaneLeafCard') {
            shader.uniforms.seconds = breeze;
            shader.vertexShader = 'attribute vec3 flutter; uniform float seconds;\n'+shader.vertexShader.replace(
                '#include <begin_vertex>',`
                #include <begin_vertex>
                float gust = sin(seconds*1.72+modelMatrix[3].x*.5+position.y);
                float phase = seconds*3.1+flutter.g*6.28;
                transformed += flutter.r*vec3(.047*gust,.025*sin(phase),.027*cos(phase));
                `);
        }
        shader.fragmentShader = shader.fragmentShader.replace('#include <opaque_fragment>',`
            #if NUM_DIR_LIGHTS > 0
                float backlit = max(0.,-dot(normal,directionalLights[0].direction));
                outgoingLight += diffuseColor.rgb*directionalLights[0].color*backlit*.072;
            #endif
            #include <opaque_fragment>
        `);
    };
    material.customProgramCacheKey = () => name==='PlaneLeafCard' ? 'wind' : 'leaves';
    return material;
}

function tagsFor(name) {
    if (['Paving','Cobble'].includes(name)) return ['STREET'];
    if (name.startsWith('Stone') || name === 'Ashlar') return ['QUAY'];
    if (name.endsWith('Baked') || name === 'Bark' || name === 'PartyWall') return ['FOOT'];
    return [];
}

function sheetSize(sheet) {
    if (sheet.endsWith('RoofBaked') || sheet.endsWith('InsideBaked')) return 1024;
    if (sheet.endsWith('Baked') || ['plane_leaf_cards','brick_moss_001','rock_pitted_mossy','bark_platanus'].includes(sheet)) return 2048;
    if (sheet.startsWith('periwinkle') || sheet === 'rusty_metal_04') return 512;
    return 1024;
}

export async function makeMaterials(layout, progress) {
    const library = new Map();
    const maps = new Map();
    function load(sheet,kind,ext) {
        const file = sheet+'_'+kind+'.'+ext;
        if (!maps.has(file)) maps.set(file,image(file,sheetSize(sheet)));
        return maps.get(file);
    }
    async function create(name,color) {
        if (cards[name]) {
            const {sheet,color:tint} = cards[name];
            return foliage(await load(sheet,'albedo','png'),tint,name);
        }
        const scanned = scans.includes(name);
        const source = surfaces[name];
        if (scanned || source || name.endsWith('Baked')) {
            const sheet = source?.sheet ?? name;
            const extension = scanned ? 'png' : 'jpg';
            const [map,normalMap,mask] = await Promise.all([
                load(sheet,'albedo',extension),load(sheet,'normal',extension),load(sheet,'mask','png')
            ]);
            const props = {map,normalMap,color:source?.color ?? 0xffffff};
            if (name.startsWith('Plant') || name === 'IvyMass') props.side = T.DoubleSide;
            if (['Stone','StoneDark','Moss','Ashlar'].includes(name)) props.normalScale = new T.Vector2(.56,.56);
            const material = new T.MeshStandardMaterial(props);
            applySheet(material,mask,tagsFor(name));
            return material;
        }
        if (name==='Glass') return windows();
        const extras = {
            MossClump:{color:0x555932,roughness:.97},
            LitterPlaster:{color:0x997e62,roughness:.91},
            BrickBroken:{color:0x964f37,roughness:.96},
            GunMetal:{color:0x343737,roughness:.43,metalness:.8},
            Polymer:{color:0x242623,roughness:.65},
            LampGlow:{color:0x9a8f74,emissive:0xffae51},
            Water:{color:0x1f3633,roughness:.13},
            Bronze:{color:0x9a6f42,metalness:.8,roughness:.52},
            RoofUnder:{color:0x422a1b}
        };
        return new T.MeshStandardMaterial(extras[name] ?? {color,roughness:.85});
    }

    const names = new Map([['Paving',0xffffff]]);
    for (const part of Object.values(layout).flat()) {
        for (const g of part.groups) names.set(g.name,g.color);
    }
    const queue = [...names];
    async function worker() {
        while (queue.length) {
            const [name,color] = queue.pop();
            library.set(name,await create(name,color));
            progress(library.size/names.size);
        }
    }
    await Promise.all([worker(),worker(),worker()]);
    return library;
}
