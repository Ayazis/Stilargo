import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {soundField} from './soundfield.js';
import {match} from './match.js';

const rules = JSON.parse(readFileSync('../../Builds/Web/rules.json'));
const settings = rules.SoundWaves;
const source = {x:0,z:0,radius:6};
const behindWall = {x:3,z:0};
// A barrier along x=1.25, between two cells, that stops short at z=2, leaving a way round.
const barrier = kind=>(a,b)=>(a.x-1.25)*(b.x-1.25)<0 && a.z+(b.z-a.z)*(1.25-a.x)/(b.x-a.x)<2 ? kind : null;

test('noise bends round a wall and is weakened by the detour',()=>{
    const open = soundField(()=>null,source,settings);
    const walled = soundField(barrier('wall'),source,settings);
    assert.ok(open.reaches(behindWall));
    assert.ok(!walled.reaches(behindWall));
    assert.ok(walled.reaches({x:1.5,z:2.5}));
});

test('noise comes through a shut door only when loud enough',()=>{
    const near = {x:1.5,z:0};
    assert.ok(soundField(barrier('muffled'),source,settings).reaches(near));
    assert.ok(!soundField(barrier('muffled'),source,settings).reaches({x:4,z:-3}));
    assert.ok(!soundField(barrier('wall'),{...source,radius:2},settings).reaches(near));
});

test('a door opens as soon as the soldier stands at it',()=>{
    const game = match(rules);
    const door = game.layout.doors[0];
    const player = game.selectedUnit();
    assert.ok(game.order(door));
    while (player.path.length) game.tick(.05);
    game.tick(.05);
    assert.ok(door.open);
});

test('run and crouch toggle back to walking',()=>{
    const game = match(rules);
    for (const [key,pace] of [['run','Run'],['crouch','Crouch']]) {
        game.command(key);
        assert.equal(game.pace(),pace);
        game.command(key);
        assert.equal(game.pace(),'Walk');
    }
});

function step(game,until,seconds=20) {
    for (let i=0;i<seconds*20 && !until();i++) game.tick(.05);
}

test('the bedroom chest opens gradually and holds the knife',()=>{
    const game = match(rules);
    const chest = game.layout.crates[0];
    const player = game.selectedUnit();
    assert.ok(game.order(chest));
    step(game,()=>game.openness(chest)>0 && game.openness(chest)<1);
    assert.equal(chest.searched,false);
    step(game,()=>chest.searched);
    assert.ok(player.knife);
    assert.ok(game.events.some(e=>e.kind==='knife'));
});

test('a takedown needs the knife and kills an unaware mutant silently from behind',()=>{
    const game = match(rules);
    const player = game.selectedUnit();
    const victim = game.enemies[0];
    Object.assign(player,{x:-5,z:-37.5});
    Object.assign(victim,{x:-6,z:-31,seen:true,yaw:0});
    Object.assign(player,{x:-6,z:-33.5});
    assert.equal(game.order(victim),false);
    player.knife = true;
    assert.ok(game.order(victim));
    assert.equal(game.pace(),'Crouch');
    step(game,()=>victim.hp<=0);
    assert.ok(victim.takenDown);
    assert.equal(player.hp,player.max);
    assert.ok(!game.events.some(e=>e.cue==='MutantDeath'));
});
