import * as T from 'three';
import {Reflector} from './Reflector.js';

const vertexShader = `
    varying vec2 coord;
    void main() {
        coord = uv;
        gl_Position = vec4(position.xy,0.,1.);
    }`;

const screen = `
    varying vec2 coord;
    uniform sampler2D frame, depth;
    uniform vec2 pixel;
    uniform mat4 inverseLens;
    vec3 pointAt(vec2 uv) {
        float z = texture2D(depth,uv).r;
        vec4 p = inverseLens*vec4(uv*2.-1.,z*2.-1.,1.);
        return p.xyz/p.w;
    }
`;

// Reconstruct contact shadows from the actual visible surfaces, including leaf cutouts.
// Use shorter derivatives near silhouettes to avoid shading the background as a wall.
const contacts = screen + `
    #include <packing>
    uniform mat4 sunlight;
    uniform sampler2D shadows;
    vec3 tangentAt(vec3 center, vec2 offset) {
        vec3 a = pointAt(coord+offset)-center;
        vec3 b = center-pointAt(coord-offset);
        return abs(a.z)<abs(b.z) ? a : b;
    }
    void main() {
        vec3 p = pointAt(coord);
        vec3 u = tangentAt(p,vec2(pixel.x,0.));
        vec3 v = tangentAt(p,vec2(0.,pixel.y));
        vec3 n = cross(u,v);
        n /= max(length(n),.0000001);
        float angle = 6.28318*fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.00584))));
        vec2 ray = vec2(cos(angle),sin(angle));
        vec2 radius = min(vec2(.11),vec2(.65)/(-p.z*vec2(inverseLens[0][0],inverseLens[1][1])));
        float occ = 0.;
        for (int i=0;i<20;i++) {
            float f = (float(i)+1.)*.05;
            vec3 d = pointAt(coord+ray*(pixel*1.35+radius*f*f))-p;
            float dist = length(d);
            float facing = dot(n,d)/max(.0001,dist);
            occ += max(0.,facing-.09)*(1.-smoothstep(.15,1.65,dist));
            ray = mat2(-.73737,.67549,-.67549,-.73737)*ray;
        }
        float shade = exp(-occ*.18);
        // Integrate light along the camera ray, testing against the sun's shadow map.
        vec3 start = sunlight[3].xyz;
        vec3 extent = mat3(sunlight)*p;
        float reach = min(1.,45./length(p));
        float haze = 0.;
        for (int i=0;i<24;i++) {
            vec3 q = start+extent*reach*((float(i)+angle/6.28318)/24.);
            if (max(abs(q.x-.5),abs(q.y-.5))>.5) continue;
            float hit = unpackRGBAToDepth(textureLod(shadows,q.xy,0.));
            haze += step(q.z,hit);
        }
        gl_FragColor = vec4(shade,-p.z,haze*(length(p)*reach/24.),1.);
    }`;

const highlights = `
    varying vec2 coord;
    uniform sampler2D frame;
    void main() {
        // Limit isolated HDR outliers before downsampling into large bloom tiles.
        vec3 rgb = clamp(texture2D(frame,coord).rgb,0.,12.);
        float brightness = max(max(rgb.r,rgb.g),rgb.b);
        gl_FragColor = vec4(rgb*smoothstep(.72,2.,brightness),1.);
    }`;

const composite = screen + `
    uniform sampler2D occlusion, bright;
    uniform sampler2D pavement;
    uniform mat4 roadProjection, cameraWorld;
    uniform vec3 sunlightColor, toSun;
    uniform float focus;
    uniform bool wet;
    uniform bool fogEnabled;
    uniform sampler2D groundFog, upperFog;
    uniform vec4 fogArea;
    uniform float fogFloor;
    // Focus at the orbit centre. Reject near samples on the far side of a silhouette.
    vec3 lensColor(vec3 center, float depthAtPixel) {
        float aperture = .014*min(1.,focus/5.);
        float radius = min(.0055,aperture*abs(1.-focus/depthAtPixel)/focus);
        if (radius<pixel.y*.46) return center;
        vec2 ring = vec2(1.,0.);
        float weight = 1.;
        vec3 sum = center;
        for (int i=0;i<12;i++) {
            vec2 uv = coord+ring*vec2(pixel.x/pixel.y,1.)*radius*sqrt((float(i)+1.)/12.);
            float z = textureLod(occlusion,uv,0.).g;
            float w = smoothstep(.5,.91,z/depthAtPixel);
            sum += clamp(textureLod(frame,uv,0.).rgb,0.,12.)*w;
            weight += w;
            ring = mat2(-.73737,.67549,-.67549,-.73737)*ring;
        }
        return sum/weight;
    }
    vec2 bilateralAO() {
        vec2 center = texture2D(occlusion,coord).rg;
        vec2 total = texture2D(occlusion,coord).rb*2.;
        float weight = 2.;
        for (int x=-1;x<=1;x++) {
            for (int y=-1;y<=1;y++) {
                vec3 tap = texture2D(occlusion,coord+vec2(float(x),float(y))*pixel*1.38).rgb;
                float w = 1.-smoothstep(.04,.11+.008*center.y,abs(tap.y-center.y));
                total += tap.rb*w;
                weight += w;
            }
        }
        return max(vec2(.29,0.),total/weight);
    }
    void main() {
        vec4 sampleColor = texture2D(frame,coord);
        vec3 base = clamp(sampleColor.rgb,0.,32.);
        vec3 eye = pointAt(coord);
        base = lensColor(base,-eye.z);
        vec3 site = (cameraWorld*vec4(eye,1.)).xyz;
        vec3 ray = normalize(mat3(cameraWorld)*eye);
        if (wet && sampleColor.a<.999 && abs(site.y)<.06 && abs(site.z)>7.) {
            vec4 r = roadProjection*vec4(site.x,-site.z,0.,1.);
            vec2 uv = r.xy/r.w;
            vec3 wet = textureLod(pavement,uv,0.).rgb;
            float fresnel = .06+.76*pow(1.-abs(ray.y),4.);
            base = mix(base,wet,(1.-sampleColor.a)*fresnel);
        }
        vec2 contact = bilateralAO();
        float scatter = .000115+.00125*pow(max(0.,dot(ray,toSun)),5.);
        vec3 air = sunlightColor*scatter*contact.y;
        vec3 halo = textureLod(bright,coord,1.5).rgb*.09
                  + textureLod(bright,coord,3.3).rgb*.12
                  + textureLod(bright,coord,5.1).rgb*.14;
        vec2 lens = coord-.5;
        vec3 rgb = (base*contact.x+halo+air)*(1.-.49*dot(lens,lens));
        gl_FragColor = vec4(rgb,1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
        float noise = fract(52.982*fract(dot(gl_FragCoord.xy,vec2(.06711,.00584))));
        float value = dot(gl_FragColor.rgb,vec3(.2126,.7152,.0722));
        vec3 grade = mix(vec3(-.007,.003,.014),vec3(.014,.006,-.012),smoothstep(.2,.8,value));
        gl_FragColor.rgb = (gl_FragColor.rgb-.41)*1.045+.41 + grade + (noise-.5)*.012;
        if (fogEnabled) {
            vec2 cell = (site.xz-fogArea.xy)/fogArea.zw;
            float visibility = 0.;
            if (texture2D(depth,coord).r<.99999 && all(greaterThan(cell,vec2(0.))) && all(lessThan(cell,vec2(1.)))) {
                bool upper = fogFloor>0. && site.y>=3.48 && abs(site.x)<9.2 && abs(site.z+34.)<7.2;
                visibility = upper?texture2D(upperFog,cell).r:texture2D(groundFog,cell).r;
            }
            float light = smoothstep(0.,1.,visibility);
            vec3 remembered = mix(vec3(value),gl_FragColor.rgb,smoothstep(.35,1.,visibility));
            gl_FragColor.rgb = mix(vec3(.012,.017,.019),remembered,light);
        }
    }`;

export function finish(renderer,camera) {
    const frame = new T.WebGLRenderTarget(1,1,{
        type:T.HalfFloatType,samples:4,depthTexture:new T.DepthTexture(1,1)
    });
    const occlusion = new T.WebGLRenderTarget(1,1,{
        type:T.HalfFloatType,format:T.RGBAFormat,depthBuffer:false
    });
    const bright = new T.WebGLRenderTarget(1,1,{
        type:T.HalfFloatType,depthBuffer:false,generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter
    });
    const road = new Reflector(new T.PlaneGeometry(1,1),{
        textureWidth:1024,textureHeight:640,multisample:0
    });
    road.rotation.x = -Math.PI/2;
    road.updateMatrixWorld();
    const uniforms = {
        pavement:{value:road.getRenderTarget().texture},
        roadProjection:road.material.uniforms.textureMatrix,
        cameraWorld:{value:camera.matrixWorld},
        sunlight:{value:new T.Matrix4()},shadows:{value:null},
        sunlightColor:{value:new T.Color()},toSun:{value:new T.Vector3()},
        wet:{value:false},focus:{value:0},pixel:{value:new T.Vector2()},inverseLens:{value:camera.projectionMatrixInverse},
        frame:{value:frame.texture},depth:{value:frame.depthTexture},
        fogEnabled:{value:false},groundFog:{value:null},upperFog:{value:null},fogArea:{value:new T.Vector4()},fogFloor:{value:0},
        occlusion:{value:occlusion.texture},bright:{value:bright.texture}
    };
    const screenCamera = new T.OrthographicCamera(-1,1,1,-1,0,1);
    const geometry = new T.PlaneGeometry(2,2);
    function pass(fragmentShader) {
        return new T.Mesh(geometry,new T.ShaderMaterial({
            uniforms,vertexShader,fragmentShader,depthTest:false,depthWrite:false
        }));
    }
    const contactPass = pass(contacts);
    const glowPass = pass(highlights);
    const finalPass = pass(composite);
    function resize() {
        const {x,y} = renderer.getDrawingBufferSize(new T.Vector2());
        frame.setSize(x,y);
        occlusion.setSize(x,y);
        bright.setSize(Math.ceil(x/2),Math.ceil(y/2));
        uniforms.pixel.value.set(1/x,1/y);
    }
    const previous = new T.Matrix4();
    function render({scene,sun,water,controls,inside,fog,waves}) {
        camera.updateMatrixWorld();
        uniforms.focus.value = camera.position.distanceTo(controls.target);
        const refresh = water.forceUpdate || !previous.equals(camera.matrixWorld);
        renderer.setRenderTarget(frame);
        renderer.render(scene,camera);
        if (refresh && !inside) {
            previous.copy(camera.matrixWorld);
            water.visible = false;
            road.onBeforeRender(renderer,scene,camera);
            water.visible = true;
        }
        uniforms.wet.value = !inside;
        uniforms.fogEnabled.value = !!fog;
        if (fog) {
            uniforms.groundFog.value = fog.ground;
            uniforms.upperFog.value = fog.upper;
            uniforms.fogArea.value.copy(fog.area);
            uniforms.fogFloor.value = fog.floor;
        }
        uniforms.shadows.value = sun.shadow.map.texture;
        uniforms.sunlight.value.multiplyMatrices(sun.shadow.matrix,camera.matrixWorld);
        uniforms.toSun.value.copy(sun.position).normalize();
        uniforms.sunlightColor.value.copy(sun.color).multiplyScalar(sun.intensity);
        renderer.setRenderTarget(occlusion);
        renderer.render(contactPass,screenCamera);
        renderer.setRenderTarget(bright);
        renderer.render(glowPass,screenCamera);
        renderer.setRenderTarget(null);
        renderer.render(finalPass,screenCamera);
        if (waves) overlay(waves);
    }
    // Drawn after the fog of war, so noises from unexplored rooms still show.
    function overlay(waves) {
        waves.uniforms.depth.value = frame.depthTexture;
        waves.uniforms.pixel.value.copy(uniforms.pixel.value);
        renderer.autoClear = false;
        renderer.render(waves.scene,camera);
        renderer.autoClear = true;
    }
    return {resize,render};
}
