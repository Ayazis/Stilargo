import * as T from 'three';
import { Reflector } from './Reflector.js';

const riverShader = {
    name:'Canal',
    uniforms:{
        tDiffuse:{value:null},textureMatrix:{value:null},color:{value:null},
        lampLight:{value:0}, time:{value:0},sun:{value:new T.Vector3()},radiance:{value:new T.Color()},
        haze:{value:new T.Color()},density:{value:0}
    },
    vertexShader:`
        uniform mat4 textureMatrix;
        varying vec4 reflection;
        varying vec3 world;
        void main() {
            reflection = textureMatrix*vec4(position,1.);
            world = (modelMatrix*vec4(position,1.)).xyz;
            gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.);
        }`,
    fragmentShader:`
        uniform sampler2D tDiffuse;
        uniform vec3 color,sun,radiance,haze;
        uniform float time,density,lampLight;
        varying vec4 reflection;
        varying vec3 world;

        // Directional wave slopes live in metres so they stay fixed as the camera moves.
        vec2 slope(vec2 pos, vec2 dir, float k, float t) {
            float phase = k*dot(pos,dir) + t*sqrt(k*9.81);
            float filterWidth = fwidth(phase);
            return dir*(cos(phase)+.19*cos(2.*phase))*(1.-smoothstep(1.6,6.2,filterWidth));
        }
        void main() {
            vec3 eye = normalize(cameraPosition-world);
            float distanceToEye = length(cameraPosition-world);
            vec2 p = world.xz;
            float t = time*.34;
            vec2 swell = slope(p,vec2(.89,.46),4.3,t)*.016
                       + slope(p,vec2(.65,-.76),6.2,t)*.013;
            p += 2.8*swell;
            vec2 ripples = slope(p,vec2(.31,.95),13.1,t)*.021
                         + slope(p,vec2(-.61,.79),17.3,t)*.017
                         + slope(p,vec2(.87,.49),28.9,t)*.015
                         + slope(p,vec2(.27,-.96),43.4,t)*.013
                         + slope(p,vec2(.86,-.51),64.6,t)*.011;
            vec3 n = normalize(vec3(swell.x+.78*ripples.x,1.,swell.y+.78*ripples.y));
            vec2 uv = reflection.xy/reflection.w;
            vec3 viewNormal = mat3(viewMatrix)*vec3(n.x,0.,n.z);
            vec2 offset = vec2(viewNormal.x,viewNormal.y+n.z*.45+n.x*.3);
            offset *= .24*min(1.,18./distanceToEye);
            vec2 sampleAt = clamp(uv+offset,.001,.999);
            vec2 blur = vec2(.0006,.0012);
            vec3 mirror = texture2D(tDiffuse,sampleAt).rgb*.4;
            mirror += texture2D(tDiffuse,sampleAt+blur).rgb*.15;
            mirror += texture2D(tDiffuse,sampleAt-blur).rgb*.15;
            mirror += texture2D(tDiffuse,sampleAt+vec2(-blur.x,blur.y)).rgb*.15;
            mirror += texture2D(tDiffuse,sampleAt+vec2(blur.x,-blur.y)).rgb*.15;
            mirror = clamp(mirror,0.,10.);
            float facing = clamp(dot(eye,n),0.,1.);
            float fresnel = .17+.79*pow(1.-facing,2.7);
            float shore = smoothstep(0.,2.8,7.-abs(world.z));
            float underBridge = smoothstep(1.7,4.6,abs(mod(world.x+16.,32.)-16.));
            float shade = mix(.29,1.,shore)*mix(.19,1.,underBridge);
            vec3 water = color*shade*(.9+1.6*n.x);
            vec3 result = mix(water,mirror*vec3(.78,.93,.97),fresnel);
            if (lampLight>0.) {
                vec3 r = reflect(-eye,n);
                for (int i=0;i<4;i++) {
                    vec3 bulb = vec3(i<2 ? -2.17 : 2.17,2.7,i%2==0 ? -6.55 : 6.55);
                    vec3 incident = normalize(bulb-world);
                    float alignment = max(dot(incident,r),0.);
                    result += vec3(1.,.43,.12)*lampLight*(.036*pow(alignment,34.)+.81*pow(alignment,460.));
                }
            }
            float glint = max(0.,dot(reflect(-eye,n),sun));
            result += radiance*shade*(pow(glint,620.)*2.7+pow(glint,48.)*.06);
            float fog = density*distanceToEye;
            gl_FragColor = vec4(mix(result,haze,1.-exp(-fog*fog*.74)),1.);
        }`
};

export function canal() {
    const water = new Reflector(new T.PlaneGeometry(200,14.2),{
        shader:riverShader, textureWidth:1536, textureHeight:960, multisample:0, clipBias:.001
    });
    water.rotation.x = -Math.PI/2;
    water.position.y = -1.15;
    // The projected reflection stays constant until the camera or lighting changes.
    const reflect = water.onBeforeRender;
    const last = new T.Matrix4();
    water.onBeforeRender = function(renderer,scene,camera) {
        if (!this.forceUpdate && last.equals(camera.matrixWorld)) return;
        last.copy(camera.matrixWorld);
        reflect.call(this,renderer,scene,camera);
    };
    return water;
}
