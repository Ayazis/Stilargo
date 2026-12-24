import * as T from 'three';
import {fogField} from './visibility.js';

const bounds = {x:-32,z:-46,width:128,depth:144,cell:.5};

export function fogView(game) {
    const layers = [0,1].map(floor => {
        const field = fogField(bounds,floor);
        const texture = new T.DataTexture(field.values,bounds.width,bounds.depth,T.RedFormat);
        texture.minFilter = texture.magFilter = T.LinearFilter;
        return {field,texture};
    });
    const area = new T.Vector4(bounds.x,bounds.z,bounds.width*bounds.cell,bounds.depth*bounds.cell);
    let elapsed = Infinity,previousDoorState = '';
    return (dt,tour) => {
        if (tour) return null;
        elapsed += dt;
        const doors = game.layout.doors.map(door=>Number(door.open)).join('');
        if (elapsed>=.09 || previousDoorState!==doors) {
            elapsed = 0;
            previousDoorState = doors;
            const sources = game.visionSources();
            for (const {field,texture} of layers) {
                field.update(sources,game.nav.visible);
                texture.needsUpdate = true;
            }
        }
        return {ground:layers[0].texture,upper:layers[1].texture,area,floor:game.selectedUnit().floor};
    };
}
