import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,statSync} from 'node:fs';
import {once} from 'node:events';
import {surfaces,cards,scans} from './surfaces.js';
import {seededRandom} from './greenery.js';
import {createPreviewServer} from './serve.mjs';

const site = '../../Builds/Web/';
const models = JSON.parse(readFileSync(site+'town.json'));
const parts = Object.values(models).flat();
const data = readFileSync(site+'town.bin');

test('the preview server serves the HUD stylesheet and audio with browser-readable types',async t=>{
    const server = createPreviewServer(new URL(site,import.meta.url));
    t.after(()=>server.close());
    server.listen(0,'127.0.0.1');
    await once(server,'listening');
    const origin = 'http://127.0.0.1:'+server.address().port;
    const page = await fetch(origin);
    assert.match(await page.text(),/<link rel="stylesheet" href="game.css">/);
    const css = await fetch(origin+'/game.css?v=1');
    assert.equal(css.status,200);
    assert.match(css.headers.get('content-type'),/^text\/css\b/);
    assert.match(await css.text(),/#hud\{position:fixed/);
    const audio = await fetch(origin+'/audio-Doors-door_creak_open_1.ogg');
    assert.equal(audio.status,200);
    assert.equal(audio.headers.get('content-type'),'audio/ogg');
    assert.equal(Buffer.from(await audio.arrayBuffer()).subarray(0,4).toString(),'OggS');
});

function values([offset,length]) {
    assert.equal(offset%4,0);
    assert.ok(offset+length*4 <= data.byteLength);
    return new Float32Array(data.buffer,data.byteOffset+offset,length);
}

test('packed ranges cover every triangle exactly once, with one range per material', () => {
    for (const name of ['Bridge','RowHouseMidA','QuayWall','House1Ruin',...scans]) {
        assert.ok(models[name]?.length,name);
    }
    for (const part of parts) {
        const vertices = values(part.position).length/3;
        assert.equal(vertices%3,0);
        assert.equal(values(part.normal).length,vertices*3);
        assert.equal(values(part.uv).length,vertices*2);
        let cursor = 0;
        const names = new Set();
        for (const group of part.groups) {
            assert.equal(group.start,cursor);
            assert.equal(group.count%3,0);
            assert.ok(group.count>0);
            assert.ok(!names.has(group.name));
            names.add(group.name);
            cursor += group.count;
        }
        assert.equal(cursor,vertices);
    }
});

test('lighting never receives zero-length normals', () => {
    for (const part of parts) {
        const n = values(part.normal);
        for (let i=0;i<n.length;i+=3) {
            const lengthSq = n[i]**2+n[i+1]**2+n[i+2]**2;
            if (!(lengthSq>.98 && lengthSq<1.02)) assert.fail('Invalid normal at vertex '+i/3);
        }
    }
});

test('plane tree preserves wind weights without rendering the distant canopy on top', () => {
    const part = models.PlaneTree[0];
    const colors = values(part.color);
    assert.equal(colors.length,part.position[1]);
    const leaves = part.groups.find(group => group.name==='PlaneLeafCard');
    let moving = 0;
    for (let i=leaves.start;i<leaves.start+leaves.count;i++) {
        assert.equal(colors[i*3+2],0);
        if (colors[i*3]>.5) moving++;
    }
    assert.ok(moving>0 && moving<leaves.count);
});

test('the web build includes the sky and all referenced PBR and foliage maps', () => {
    const sheets = new Set(Object.values(surfaces).map(s=>s.sheet));
    for (const {groups} of parts) {
        for (const {name} of groups) if (name.endsWith('Baked')) sheets.add(name);
    }
    function available(file) {
        assert.ok(statSync(site+file).size>0,file);
    }
    available('sky.hdr');
    for (const sheet of [...sheets,...scans]) {
        const extension = scans.includes(sheet) ? '.png' : '.jpg';
        available(sheet+'_albedo'+extension);
        available(sheet+'_normal'+extension);
        available(sheet+'_mask.png');
    }
    for (const card of Object.values(cards)) available(card.sheet+'_albedo.png');
});

test('street dressing can be reproduced for camera comparisons', () => {
    const a = seededRandom(8419), b = seededRandom(8419);
    for (let i=0;i<1000;i++) {
        const value = a();
        assert.equal(value,b());
        assert.ok(value>=0 && value<1);
    }
});

test('house meshes and actor clips are playable from the web bundle',()=>{
    for (const model of ['Stairs','GroundWindow','DoorInside_W3','StartHouseRoof','Rifle','TallCupboard_W3','LowChest_W3']) {
        assert.ok(models[model]?.length,model);
    }
    const actors = JSON.parse(readFileSync(site+'actors.json'));
    for (const actor of [actors.soldier,actors.mutant]) {
        for (const name of actor.names) {
            for (const kind of ['albedo','normal']) assert.ok(statSync(site+name+'_'+kind+'.png').size);
        }
        const vertices = values(actor.attributes.position).length/3;
        assert.equal(values(actor.attributes.skinIndex).length,vertices*4);
        assert.equal(values(actor.attributes.skinWeight).length,vertices*4);
        for (const clip of Object.values(actor.clips)) {
            const frames = values(clip.data);
            assert.equal(frames.length,clip.count*(16*actor.bones+6));
            assert.ok(clip.duration>0 && clip.count>1);
            assert.ok(frames.every(Number.isFinite));
        }
    }
});
