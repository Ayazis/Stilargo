import {distance} from './plan.js';

const radians = Math.PI/180;
const eyeOffset = .16;
const clamp = (value,min,max) => Math.max(min,Math.min(max,value));

export function peekAcross(door,unit,settings) {
    const axis = door.axis==='x'?'z':'x';
    const direction = unit[axis]>door[axis]?-1:1;
    const point = offset => ({
        x:door.x+(axis==='x'?offset*direction:0),
        z:door.z+(axis==='z'?offset*direction:0),floor:door.floor
    });
    const straight = axis==='x'?direction*Math.PI/2:direction===1?0:Math.PI;
    return {
        door,unit,straight,spot:point(-settings.peekStandOffMetres),eye:point(eyeOffset),
        turn:0,pitch:settings.peekCameraPitchDegrees,swivel:0,active:false
    };
}

export function steerPeek(peek,{turn,tilt,swivel},settings) {
    peek.swivel += swivel;
    const screenSide = Math.cos(peek.swivel*radians)<0?-1:1;
    peek.turn = clamp(peek.turn+turn*screenSide,-settings.peekMaxTurnDegrees,settings.peekMaxTurnDegrees);
    peek.pitch = clamp(peek.pitch+tilt,settings.peekCameraMinPitchDegrees,settings.peekCameraMaxPitchDegrees);
}

export function inView(source,point,visible) {
    const gap = distance(source,point);
    if (source.floor!==point.floor || gap>source.range) return false;
    if (source.heading!==undefined) {
        const angle = Math.atan2(point.x-source.x,point.z-source.z);
        if (Math.cos(angle-source.heading)<source.halfAngleCosine) return false;
    }
    return visible(source,point);
}

export function peekSource(peek,settings) {
    return {...peek.eye,range:settings.peekRangeMetres,heading:peek.straight+peek.turn*radians,
        halfAngleCosine:Math.cos(settings.peekViewAngleDegrees*radians/2)};
}

// Each storey keeps its own explored cells. The renderer interpolates between cell centres.
export function fogField({x,z,width,depth,cell},floor) {
    const values = new Uint8Array(width*depth);
    const explored = new Uint8Array(values.length);
    function update(sources,visible) {
        values.set(explored);
        for (const source of sources) {
            if (source.floor!==floor) continue;
            const startX = Math.max(0,Math.floor((source.x-source.range-x)/cell));
            const endX = Math.min(width,Math.ceil((source.x+source.range-x)/cell));
            const startZ = Math.max(0,Math.floor((source.z-source.range-z)/cell));
            const endZ = Math.min(depth,Math.ceil((source.z+source.range-z)/cell));
            const point = {floor};
            for (let row=startZ;row<endZ;row++) {
                point.z = z+(row+.5)*cell;
                for (let col=startX;col<endX;col++) {
                    const index = row*width+col;
                    if (values[index]===255) continue;
                    point.x = x+(col+.5)*cell;
                    if (!inView(source,point,visible)) continue;
                    explored[index] = 108;
                    values[index] = 255;
                }
            }
        }
        return values;
    }
    return {update,values};
}
