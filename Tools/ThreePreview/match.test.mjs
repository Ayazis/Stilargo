import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {match} from './match.js';
import {landings,roomAt,roomsByDoor} from './plan.js';
import {fogField} from './visibility.js';

const rules = JSON.parse(readFileSync('../../Builds/Web/rules.json'));

function scenario() {
    const game = match(rules);
    const {crates,doors,sites} = game.layout;
    const player = game.selectedUnit();
    function advance(seconds) {
        for (let i=0;i<Math.round(seconds*20);i++) game.tick(.05);
    }
    function visit(target) {
        assert.ok(game.order(target),[target.kind,target.id,game.notice].join(' '));
        for (let i=0;i<900 && !game.end && (player.path.length || player.action);i++) game.tick(.05);
        assert.ok(game.end || (!player.action && !player.path.length),'Unfinished '+target.kind);
        advance(3.5);
    }
    const stairs = ()=>visit({...landings[player.floor],kind:'stairs'});
    const door = i=>visit(doors[i]);
    const search = i=>visit(crates[i]);
    return {game,player,advance,visit,stairs,door,search,sites};
}

test('bedroom occludes the study until a soldier opens the door',()=>{
    const {game,player,door,search} = scenario();
    const {crates,doors} = game.layout;
    assert.equal(player.armed,false);
    assert.deepEqual([...game.known],[3]);
    assert.equal(game.order(crates[1]),false);
    assert.equal(game.order(crates[5]),false);
    assert.equal(game.nav.visible(player,{x:-6,z:-37,floor:0}),false);
    search(0);
    assert.equal(game.meds,1);
    assert.equal(game.order(crates[0]),false);
    door(0);
    assert.equal(doors[0].open,true);
    assert.equal(game.known.has(0),true);
    assert.ok(game.nav.visible(player,{x:-6,z:-37,floor:0}));
    search(1);
    assert.ok(player.armed);
    assert.equal(player.ammo,rules.Combat.rifleMagazine);
    door(0);
    assert.equal(doors[0].open,false);
});

test('both sides of every doorway, both stairs and all containers are reachable',()=>{
    const {game} = scenario();
    const {doors,crates} = game.layout;
    for (const d of doors) d.open = true;
    for (const d of doors) {
        const points = [-.5,.5].map(k=>({
            floor:d.floor,x:d.x+(d.axis==='z'?k:0),z:d.z+(d.axis==='x'?k:0)
        }));
        assert.deepEqual(points.map(roomAt),roomsByDoor(d));
        for (const p of points) assert.ok(game.nav.route(landings[d.floor],p),'Door '+d.id);
    }
    for (const item of crates) assert.ok(game.nav.route(landings[item.floor],item,1.25),'Chest '+item.id);
    assert.equal(game.nav.route(landings[0],landings[1]),null);
});

test('peeking opens a steerable line of sight without opening the door or moving through it',()=>{
    const {game,player,advance} = scenario();
    const door = game.layout.doors[0];
    const farSide = {x:-6,z:-36,floor:0};
    assert.equal(game.sees(farSide),false);
    game.togglePeek(door);
    advance(2);
    assert.ok(game.peek?.active,game.notice);
    assert.equal(game.pace(),'Crouch');
    assert.equal(roomAt(player),3);
    assert.equal(door.open,false);
    assert.equal(game.nav.clearWay(player,farSide),false);
    assert.equal(game.sees(farSide),true);
    game.lookPeek({turn:200,tilt:200,swivel:0});
    assert.equal(game.peek.turn,rules.Doors.peekMaxTurnDegrees);
    assert.equal(game.peek.pitch,rules.Doors.peekCameraMaxPitchDegrees);
    game.command('stop');
    assert.equal(game.peek,null);
    assert.equal(game.pace(),'Walk');
    assert.equal(game.sees(farSide),false);
    assert.ok(game.known.has(0));
});

test('fog keeps explored cells and separates storeys',()=>{
    const bounds = {x:0,z:0,width:4,depth:1,cell:1};
    const ground = fogField(bounds,0),upper = fogField(bounds,1);
    const source = {x:.5,z:.5,floor:0,range:4};
    const beforeWall = (_,point)=>point.x<2;
    assert.deepEqual([...ground.update([source],beforeWall)],[255,255,0,0]);
    assert.deepEqual([...upper.update([source],beforeWall)],[0,0,0,0]);
    assert.deepEqual([...ground.update([],beforeWall)],[108,108,0,0]);
});

test('footsteps change surface after walking through the same door in both directions',()=>{
    const {game,player,door,visit} = scenario();
    const entry = game.layout.doors[1];
    visit({x:-4,z:-30.5,floor:0});
    door(6);
    door(1);
    assert.ok(game.events.some(event=>event.cue==='DoorOpen'));
    game.events.length = 0;
    door(1);
    assert.equal(roomAt(player),-1);
    visit({x:0,z:entry.z+4,floor:0});
    assert.ok(game.events.some(event=>event.cue==='FootstepOutdoor'));
    game.events.length = 0;
    door(1);
    assert.equal(roomAt(player),4);
    visit({x:0,z:entry.z-4,floor:0});
    assert.ok(game.events.some(event=>event.cue==='FootstepIndoor'));
});

test('lures spend inventory and draw nearby attention, crouching suppresses footsteps',()=>{
    const {game,player,advance,search} = scenario();
    search(0);
    game.command('pace');
    game.command('pace');
    assert.equal(game.pace(),'Crouch');
    game.events.length = 0;
    game.order({x:-6,z:-31,floor:0});
    advance(2);
    assert.ok(!game.events.some(e=>e.kind==='noise'));
    game.command('throw',{x:15,z:-14,floor:0});
    assert.equal(game.bottles,1);
    game.command('throw',{x:-3.5,z:-33,floor:0});
    assert.equal(game.bottles,0);
    assert.ok(game.enemies[0].alert>0);
    assert.equal(player.hp,player.max);
});

test('reload does not cancel a movement order and healing consumes one dressing',()=>{
    const {game,player,door,search,advance} = scenario();
    search(0);
    door(0);
    search(1);
    player.ammo -= 3;
    game.order({x:-6,z:-30,floor:0});
    game.command('reload');
    advance(8);
    assert.equal(roomAt(player),3);
    assert.equal(player.ammo,rules.Combat.rifleMagazine);
    assert.equal(player.reserve,13);
    player.hp -= 70;
    game.command('heal');
    advance(2);
    assert.equal(player.hp,player.max-70+rules.Combat.bandageHeal);
    assert.equal(game.meds,0);
});

test('paused matches freeze and both loss conditions end the round',()=>{
    const {game,advance,player} = scenario();
    game.paused = true;
    advance(1);
    assert.equal(game.time,0);
    game.paused = false;
    game.time = rules.Match.timeLimitSeconds-.5;
    advance(1);
    assert.equal(game.end,'Time expired');
    assert.equal(game.order(player),false);
    const other = scenario();
    other.game.command('fire');
    Object.assign(other.game.enemies[0],{x:-6,z:-30.5,suspicion:1});
    other.advance(5);
    assert.equal(other.game.end,'Squad lost');
});

test('a solo player can secure both floors, recruit and claim the entire district',()=>{
    const {game,door,search,stairs,visit,sites,player} = scenario();
    assert.equal(game.order(sites[0]),false);
    game.command('recruit');
    assert.equal(game.units.length,1);
    search(0);
    door(0);
    search(1);
    door(4);
    stairs();
    door(11);
    search(5);
    assert.ok(game.deed && !game.secured);
    door(9);
    door(14);
    visit({x:4,z:-30.5,floor:1});
    stairs();
    door(2);
    door(7);
    door(3);
    visit({x:6,z:-33,floor:0});
    assert.ok(game.secured);
    const cash = game.cash;
    game.command('recruit');
    game.command('recruit');
    assert.equal(game.units.length,2);
    assert.equal(game.cash,cash-rules.Recruit.trained.costMoney);
    door(1);
    door(1);
    assert.equal(roomAt(player),-1);
    for (const site of sites) visit(site);
    assert.equal(game.end,'Canal district secured');
    assert.ok(sites.every(site=>site.held));
});

test('clicking into a peeked room opens the door and runs in',()=>{
    const {game,player,advance} = scenario();
    const door = game.layout.doors[0];
    game.togglePeek(door);
    advance(2);
    assert.ok(game.peek?.active,game.notice);
    assert.ok(game.order({x:-6,z:-37,floor:0}));
    assert.equal(game.peek,null);
    assert.ok(door.open);
    assert.equal(game.pace(),'Run');
    advance(3);
    assert.equal(roomAt(player),0);
});

test('clicking your own room while peeking leaves the door shut',()=>{
    const {game,advance} = scenario();
    const door = game.layout.doors[0];
    game.togglePeek(door);
    advance(2);
    assert.ok(game.order({x:-6,z:-31,floor:0}));
    assert.equal(game.peek,null);
    assert.equal(door.open,false);
    assert.equal(game.pace(),'Walk');
});
