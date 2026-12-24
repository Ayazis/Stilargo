import {plan,distance,landings,roomAt,roomsByDoor,homeZ} from './plan.js';
import {navigation} from './navigation.js';
import {inView,peekAcross,peekSource,steerPeek} from './visibility.js';

const gear = {kit:'Field knife, bandage + bottle',supplies:'Bandage + bottle',rifle:'Rifle + 24 rounds',ammo:'16 rounds',medical:'2 bandages',deed:'House deed'};
const speeds = ['Walk','Run','Crouch'];
const [walking,running,crouching] = [0,1,2];
// Unity's ContactTiming: the length of the stab and how far into it the blade lands.
const takedownSeconds = 2.15;
const takedownContact = .26;
const takedownArrivalSlackMetres = .35;
const repathSeconds = .3;
export const facing = (a,b) => Math.atan2(b.x-a.x,b.z-a.z);
const position = ({x,z,floor}) => ({x,z,floor});
const actor = (x,z,floor,hp) => ({
    x,z,floor,hp,max:hp,path:[],yaw:0,attack:0,reloading:0,hit:0,mode:0,action:null,dead:0
});
function travel(unit,speed,dt) {
    let remaining = speed*dt;
    while (unit.path.length && remaining>0) {
        const node = unit.path[0];
        const gap = distance(unit,node);
        const ratio = gap===0 ? 1 : Math.min(1,remaining/gap);
        unit.yaw = facing(unit,node);
        unit.x += (node.x-unit.x)*ratio;
        unit.z += (node.z-unit.z)*ratio;
        remaining -= gap;
        if (ratio===1) unit.path.shift();
    }
}

export function match(rules) {
    const {Combat:c,Mutants:m,Doors,StartHouse,Recruit} = rules;
    const layout = plan();
    const nav = navigation(layout);
    const game = {
        layout,nav,units:[],enemies:[],known:new Set([3]),selected:0,time:0,paused:false,end:'',
        cash:rules.Economy.startingMoney,deed:false,secured:false,meds:0,bottles:0,
        kills:0,notice:'Search the chest for supplies.',noticeTime:5,events:[],recruitDelay:0,peek:null
    };
    function enlist(x,z) {
        const backup = game.units.length>0;
        const name = rules.Soldiers.names[[11,4,0,6][game.units.length]];
        game.units.push({...actor(x,z,0,c.player.maxHealth),name,kind:'soldier',armed:backup,
            ammo:backup?c.rifleMagazine:0,reserve:backup?16:0,auto:true});
    }
    enlist(-5.5,homeZ+3.5);
    function spawn(x,z,floor=0,rival=false) {
        const foe = {...actor(x,z,floor,rival?c.enemy.maxHealth:m.maxHealth),kind:rival?'rival':'mutant',
            armed:rival,alert:0,suspicion:0,think:0,seen:false,yaw:Math.PI/2,origin:{x,z,floor}};
        game.enemies.push(foe);
        return foe;
    }
    spawn(6,homeZ-3.5);
    spawn(6,homeZ+3,1);
    spawn(-13,-12);
    spawn(15,-13);
    spawn(-6,13);
    spawn(13,11,0,true);
    const selected = () => game.units[game.selected];
    const living = () => game.units.filter(u=>u.hp>0);
    const near = (a,b,range) => a.floor===b.floor && distance(a,b)<=range;
    const canSee = (a,b,range) => near(a,b,range) && nav.clearWay(a,b);
    const nearbyThreat = p => game.enemies.some(e=>e.hp>0 && canSee(e,p,5));
    const atBase = unit => game.secured && roomAt(unit)>=0;
    function say(text) {
        game.notice = text;
        game.noticeTime = 3.5;
        return false;
    }
    function sound(cue,from) {
        game.events.push({kind:'sound',cue,from:position(from)});
    }
    function ripple(from,radius) {
        game.events.push({kind:'noise',from:position(from),radius});
    }
    function noise(unit,radius) {
        if (!radius) return;
        ripple(unit,radius);
        for (const e of game.enemies) {
            if (e.hp<=0 || !near(e,unit,radius)) continue;
            if (!nav.clearWay(e,unit) && distance(e,unit)>radius*m.obstructedNoiseFraction) continue;
            e.last = position(unit);
            e.suspicion = Math.min(1,e.suspicion+m.noiseSuspicion);
            e.alert = m.searchSeconds;
            e.think = 0;
        }
    }
    function stop(unit) {
        if (game.peek?.unit===unit) {
            if (game.peek.active) unit.mode = game.peek.previousMode;
            game.peek = null;
        }
        if (unit.action?.kind==='Takedown') unit.action.target.held = 0;
        unit.path = [];
        unit.action = null;
        unit.stalking = null;
    }
    function stopPeek() {
        if (game.peek) stop(game.peek.unit);
    }
    function togglePeek(door) {
        if (game.paused || game.end) return false;
        if (game.peek?.door===door) {
            stopPeek();
            return true;
        }
        const u = selected();
        if (!layout.doors.includes(door) || door.open || door.floor!==u.floor || u.hp<=0 || u.reloading) return false;
        const peek = peekAcross(door,u,Doors);
        const path = nav.route(u,peek.spot);
        if (!path) return say('Cannot reach this side of the door.');
        stop(u);
        u.focus = null;
        u.path = path;
        game.peek = peek;
        action(u,'Peek',door,0);
        return true;
    }
    function lookPeek(look) {
        if (game.peek?.active) steerPeek(game.peek,look,Doors);
    }
    function visionSources() {
        const sources = living().map(u=>({...position(u),range:c.player.sightRangeMetres}));
        if (game.peek?.active) sources.push(peekSource(game.peek,Doors));
        return sources;
    }
    function sees(point,sources=visionSources()) {
        return sources.some(source=>inView(source,point,nav.visible));
    }
    function action(unit,kind,target,seconds) {
        unit.action = {kind,target,seconds,left:seconds,walking:true};
    }
    function announce(door) {
        noise(door,Doors.doorNoiseMetres);
        sound(door.open?'DoorOpen':'DoorClose',door);
    }
    // The door being peeked through, when the order is for something in the room behind it.
    function doorInTheWay(target) {
        const peek = game.peek;
        if (!peek?.active || target.kind==='door' || target.floor!==peek.door.floor) return null;
        return roomAt(target)===roomAt(peek.eye) ? peek.door : null;
    }
    // A click into the peeked room throws the door open and rushes in.
    function order(target) {
        if (game.end || game.paused || selected().hp<=0) return false;
        const door = doorInTheWay(target);
        if (!door) return carryOut(target);
        door.open = true;
        if (!carryOut(target)) {
            door.open = false;
            return false;
        }
        announce(door);
        const hostile = target.kind==='mutant' || target.kind==='rival';
        if (!hostile) selected().mode = running;
        return true;
    }
    function carryOut(target) {
        const u = selected();
        if (target.floor!==u.floor) return say('Use the stairs to switch floors.');
        if (target.kind==='door' && target.outer && target.open) {
            return carryOut({x:target.x,z:target.z+(roomAt(u)>=0?1.5:-1.5),floor:target.floor});
        }
        if (target.kind==='site' && !game.secured) return say('Secure the house first.');
        if (target.kind==='chest' && target.searched) return say('Already searched.');
        if (target.kind==='site' && target.held) return say('Already under your control.');
        if (target.kind==='mutant' || target.kind==='rival') {
            if (target.hp<=0 || !target.seen) return false;
            if (u.armed && canSee(u,target,c.player.weaponRangeMetres) && u.mode!==2) {
                stop(u);
                u.focus = target;
                u.auto = true;
                return true;
            }
            return stalk(u,target);
        }
        const actions = {
            door:['Door',0,1.15],chest:['Search',openingSeconds(target),1.25],
            stairs:['Stairs',2.2,.26],site:['Claim',rules.Capture.searchSecondsPerRoom,1.12]
        };
        const spec = actions[target.kind];
        const path = nav.route(u,target,spec?.[2]??.69);
        if (!path) return say('Route blocked. Open the nearest door or pick clear ground.');
        stop(u);
        u.focus = null;
        u.path = path;
        if (spec) action(u,spec[0],target,spec[1]);
        game.events.push({kind:'order',from:target});
        return true;
    }
    const openingDelay = chest => StartHouse.handReachSeconds+(chest.tall?StartHouse.unlockSeconds:0);
    function openingSeconds(target) {
        return target.kind==='chest' ? openingDelay(target)+StartHouse.openSeconds : 0;
    }
    // How far the drawer or doors of a chest have moved: 0 shut, 1 open.
    function openness(chest) {
        if (chest.searched) return 1;
        const action = game.units.map(u=>u.action).find(a=>a?.kind==='Search' && a.target===chest && !a.walking);
        if (!action) return 0;
        const elapsed = action.seconds-action.left-openingDelay(chest);
        return Math.max(0,Math.min(1,elapsed/StartHouse.openSeconds));
    }
    function stalk(u,target) {
        if (!u.knife) return say('You need a knife for a silent takedown. Search the bedroom drawer.');
        if (target.suspicion>=1) return say('It has noticed you. No silent takedown now.');
        stop(u);
        u.focus = null;
        u.mode = crouching;
        u.stalking = target;
        u.repath = 0;
        u.stalled = 0;
        return true;
    }
    // Sneak to a point behind the victim and strike as soon as there is an opening.
    function pursue(u,dt) {
        const victim = u.stalking;
        if (victim.hp<=0) return stop(u);
        if (victim.suspicion>=1) {
            stop(u);
            return say('Opening lost. It became alert.');
        }
        const ahead = {x:Math.sin(victim.yaw),z:Math.cos(victim.yaw)};
        const behind = (u.x-victim.x)*ahead.x+(u.z-victim.z)*ahead.z<0;
        if (behind && near(u,victim,c.takedownStandOffMetres+takedownArrivalSlackMetres) && nav.clearWay(u,victim)) {
            stop(u);
            u.yaw = facing(u,victim);
            victim.held = takedownSeconds;
            victim.path = [];
            return action(u,'Takedown',victim,takedownSeconds);
        }
        u.repath -= dt;
        if (u.repath>0) return;
        u.repath = repathSeconds;
        const spot = {x:victim.x-ahead.x*c.takedownStandOffMetres,z:victim.z-ahead.z*c.takedownStandOffMetres,floor:victim.floor};
        u.path = nav.route(u,spot) ?? nav.route(u,{...position(victim),kind:victim.kind},1.2) ?? [];
        u.stalled = u.path.length?0:u.stalled+repathSeconds;
        if (u.stalled>c.takedownGiveUpSeconds) {
            stop(u);
            say('No way behind it.');
        }
    }
    function strike(a) {
        const elapsed = a.seconds-a.left;
        const victim = a.target;
        if (victim.hp<=0 || elapsed<a.seconds*takedownContact) return;
        victim.takenDown = true;
        sound('KnifeStrike',victim);
        hurt(victim,victim.hp);
    }
    function reload(u) {
        if (u.reloading>0) return false;
        if (!u.armed || !u.reserve || u.ammo===c.rifleMagazine) return say('No reload available.');
        if (game.peek?.unit===u) stopPeek();
        u.reloading = c.reloadSeconds;
        sound('RifleReload',u);
        return true;
    }
    function jog() {
        const u = selected();
        if (game.paused || game.end || u.stalking) return;
        stopPeek();
        u.mode = running;
    }
    function command(key,point) {
        const u = selected();
        if (game.paused || game.end) return;
        if (key==='stop') {stop(u);u.focus=null;}
        if (key==='pace' || key==='run' || key==='crouch') {
            if (game.peek?.unit===u) stopPeek();
            const toggled = key==='run'?running:crouching;
            u.mode = key==='pace' ? (u.mode+1)%speeds.length : u.mode===toggled?walking:toggled;
        }
        if (key==='fire') u.auto = !u.auto;
        if (key==='reload') reload(u);
        if (key==='heal') {
            if (!game.meds || u.hp===u.max) return say('You need a bandage and an injury.');
            stop(u);
            action(u,'Bandage',u,1.25);
        }
        if (key==='throw') {
            if (!game.bottles || !canSee(u,point,c.throwRangeMetres)) return say('Choose visible ground within 10 m.');
            game.bottles--;
            sound('BottleShatter',point);
            noise(point,c.bottleNoiseMetres);
            say('Bottle shattered. Watch the mutants.');
        }
        if (key==='recruit') {
            const price = Recruit.trained.costMoney;
            if (!game.secured || game.cash<price || game.recruitDelay>0 || game.units.length>=4) return say('Reinforcements unavailable.');
            game.cash -= price;
            game.recruitDelay = Recruit.cooldownSeconds;
            enlist(-1+game.units.length*.5,homeZ+5);
            say('Reinforcement ready in the entrance hall.');
        }
        if (key==='buy') {
            if (!atBase(u) || !u.armed || u.reserve>=c.reserveLimit || game.cash<c.ammoPrice) return say('Resupply an armed soldier at the secured house.');
            game.cash -= c.ammoPrice;
            u.reserve = Math.min(c.reserveLimit,u.reserve+c.rifleMagazine);
            say('Ammunition replenished.');
        }
    }
    function hurt(target,damage) {
        target.hp = Math.max(0,target.hp-damage);
        if (target.kind==='mutant' && !target.takenDown) sound(target.hp?'MutantHurt':'MutantDeath',target);
        target.hit = .25;
        if (target.hp) return;
        stop(target);
        if (target.kind==='soldier') {
            if (!living().length) game.end = 'Squad lost';
            else if (target===selected()) game.selected = game.units.indexOf(living()[0]);
        } else {
            game.kills++;
            say(target.kind==='rival'?'Rival eliminated':'Mutant eliminated');
        }
    }
    function finishAction(u) {
        const {target:t,kind} = u.action;
        u.action = null;

        if (kind==='Peek' && game.peek?.unit===u) {
            if (t.open || !near(u,t,Doors.useReachMetres)) return stopPeek();
            game.peek.previousMode = u.mode;
            game.peek.active = true;
            u.mode = 2;
        }
        if (kind==='Bandage' && game.meds) {
            game.meds--;
            u.hp = Math.min(u.max,u.hp+c.bandageHeal);
            sound('Bandage',u);
        }
        if (kind==='Stairs') {
            Object.assign(u,landings[1-u.floor]);
            say(u.floor?'Upper floor':'Ground floor');
        }
        if (kind==='Door') {
            if (t.open && [...living(),...game.enemies].some(e=>e.hp>0 && near(e,t,.48))) return say('Doorway occupied.');
            t.open = !t.open;
            if (game.peek?.door===t) stopPeek();
            if (!t.open) {
                for (const person of [...living(),...game.enemies]) {
                    if (person.path.some(p=>near(p,t,.42))) stop(person);
                }
            }
            announce(t);
        }
        if (kind==='Search' && !t.searched) {
            t.searched = true;
            if (t.loot==='rifle') {u.armed = true;u.ammo = c.rifleMagazine;u.reserve = Math.min(c.reserveLimit,u.reserve+16);}
            if (t.loot==='deed') game.deed = true;
            if (t.loot==='ammo') u.reserve = Math.min(c.reserveLimit,u.reserve+16);
            if (t.loot==='medical') game.meds += 2;
            if (t.loot==='supplies' || t.loot==='kit') {game.meds++;game.bottles++;}
            if (t.loot==='kit') {
                u.knife = true;
                game.events.push({kind:'knife'});
            }
            noise(u,t.tall?StartHouse.cupboardNoiseMetres:StartHouse.drawerNoiseMetres);
            sound(t.tall?'CupboardCreak':'DrawerSlide',u);
            say('Found '+gear[t.loot]);
        }
        if (kind==='Claim' && !t.held) {
            if (nearbyThreat(u)) return say('Clear nearby threats before claiming.');
            t.held = true;
            sound('Claim',t);
            game.cash += rules.Capture.lootMaxMoney;
            say(t.name+' secured');
        }
    }
    function shoot(shooter,target,stats) {
        shooter.yaw = facing(shooter,target);
        shooter.attack = stats.weaponCooldownSeconds;
        game.events.push({kind:'shot',from:position(shooter),to:position(target)});
        sound(shooter.kind==='rival'?'EnemyRifleShot':'RifleShot',shooter);
        if (shooter.kind==='rival') ripple(shooter,m.gunshotRadiusMetres);
        hurt(target,stats.weaponDamage);
    }
    function soldier(u,dt) {
        if (u.reloading>0) {
            u.reloading = Math.max(0,u.reloading-dt);
            if (!u.reloading) {
                const rounds = Math.min(u.reserve,c.rifleMagazine-u.ammo);
                u.ammo += rounds;
                u.reserve -= rounds;
            }
        }
        if (atBase(u) && !nearbyThreat(u)) u.hp = Math.min(u.max,u.hp+rules.Healing.houseHealFractionPerSecond*u.max*dt);
        if (u.stalking) pursue(u,dt);
        if (u.path.length) {
            const pace = [c.playerMoveSpeedMetresPerSecond,c.playerJogSpeedMetresPerSecond,c.playerMoveSpeedMetresPerSecond*c.crouchSpeedMultiplier];
            const before = position(u);
            travel(u,pace[u.mode],dt);
            u.stride = (u.stride??0)+distance(before,u);
            if (u.stride>=(rules.Audio?.soundscape.strideMetres??1.2)) {
                noise(u,[c.walkNoiseMetres,c.jogNoiseMetres,c.crouchNoiseMetres][u.mode]);
                if (u.mode!==2) sound(roomAt(u)>=0?'FootstepIndoor':'FootstepOutdoor',u);
                u.stride = 0;
            }
        } else if (u.action) {
            const a = u.action;
            if (a.target!==u) u.yaw = facing(u,a.target);
            a.walking = false;
            a.left -= dt;
            if (a.kind==='Takedown') strike(a);
            if (a.left<=0) finishAction(u);
            return;
        }
        if (u.attack>0 || u.reloading>0 || !u.auto || u.mode===2 || u.action?.kind==='Takedown') return;
        const targets = game.enemies.filter(e=>e.hp>0 && canSee(u,e,u.armed?c.player.weaponRangeMetres:c.meleeReachMetres));
        const foe = targets.includes(u.focus) ? u.focus : targets.sort((a,b)=>distance(a,u)-distance(b,u))[0];
        if (!foe) return;
        if (!u.armed || (!u.ammo && !u.reserve)) {
            if (near(u,foe,c.meleeReachMetres)) {
                u.yaw = facing(u,foe);
                sound('PunchStrike',foe);
                hurt(foe,12*c.punchDamage);
                u.attack = .7;
            }
            return;
        }
        if (!u.ammo) return reload(u);
        u.ammo--;
        shoot(u,foe,{...c.player,weaponDamage:c.player.weaponDamage*3,weaponCooldownSeconds:c.player.weaponCooldownSeconds*.54});
        noise(u,m.gunshotRadiusMetres);
    }
    function enemy(e,dt) {
        const rival = e.kind==='rival';
        if (e.held>0) {
            e.held -= dt;
            return;
        }
        const candidates = living().filter(u=>canSee(e,u,(rival?c.enemy.sightRangeMetres:m.sightRangeMetres)*(u.mode===2?c.crouchVisibilityMultiplier:1)));
        const target = candidates.filter(u=>rival || e.suspicion>=1 || distance(e,u)<m.closeAwarenessMetres ||
            Math.cos(facing(e,u)-e.yaw)>Math.cos(m.viewAngleDegrees*Math.PI/360)).sort((a,b)=>distance(a,e)-distance(b,e))[0];
        e.think -= dt;
        e.alert -= dt;
        if (target) {
            const wasAlert = e.suspicion>=1;
            e.suspicion = Math.min(1,e.suspicion+dt*(target.mode===2?.5:1)/m.detectionSeconds);
            if (!rival && !wasAlert && e.suspicion>=1) {
                sound('MutantAlert',e);
                ripple(e,c.jogNoiseMetres);
            }
            e.yaw = facing(e,target);
            e.last = {x:target.x,z:target.z,floor:target.floor};
            e.alert = m.loseTrackSeconds;
            if (e.suspicion<1) return;
            if (near(e,target,rival?c.enemy.weaponRangeMetres:m.attackRangeMetres)) {
                e.path = [];
                if (e.attack<=0) {
                    if (rival) shoot(e,target,c.enemy);
                    else {e.attack=m.secondsBetweenAttacks;sound('MutantAttack',e);hurt(target,m.damagePerHit);}
                }
                return;
            }
        } else if (e.alert<=0) {
            e.suspicion = Math.max(0,e.suspicion-dt);
            e.last = null;
        }
        if (e.think<=0) {
            e.think = .5;
            if (e.last) e.path = nav.route(e,e.last,.85)??[];
            else if (rival && game.secured) {
                const objective = layout.sites.find(s=>s.held);
                if (objective) {
                    if (near(e,objective,1.3)) {objective.held=false;say('Rival retook '+objective.name);}
                    else e.path = nav.route(e,objective,1)??[];
                }
            }
        }
        const before = position(e);
        travel(e,rival?1.4:m.moveSpeedMetresPerSecond,dt);
        footfall(e,distance(before,e));
    }
    // Heard, not seen: these only draw and play, so mutants are not drawn to each other's steps.
    function footfall(e,metres) {
        e.stride = (e.stride??0)+metres;
        if (e.stride<(rules.Audio?.soundscape.mutantStrideMetres??.9)) return;
        e.stride = 0;
        ripple(e,c.walkNoiseMetres);
        sound('MutantFootstep',e);
    }
    function reveal() {
        for (const u of living()) {
            const room = roomAt(u);
            game.known.add(room);
            for (const d of layout.doors) {
                if (!d.open || !canSee(u,d,9)) continue;
                for (const n of roomsByDoor(d)) game.known.add(n);
            }
        }
        if (game.peek?.active) game.known.add(roomAt(game.peek.eye));
        const sources = visionSources();
        for (const e of game.enemies) e.seen = sees(e,sources);
    }
    function tick(dt) {
        if (game.end || game.paused) return;
        if (game.peek && (game.peek.unit!==selected() || game.peek.door.open)) stopPeek();
        game.time += dt;
        game.noticeTime -= dt;
        game.recruitDelay = Math.max(0,game.recruitDelay-dt);
        for (const person of [...game.units,...game.enemies]) {
            person.attack -= dt;
            person.hit -= dt;
            if (person.hp<=0) person.dead += dt;
        }
        for (const u of living()) soldier(u,dt);
        for (const e of game.enemies) if (e.hp>0) enemy(e,dt);
        reveal();
        const inside = game.enemies.some(e=>e.hp>0 && roomAt(e)>=0);
        if (!game.secured && game.deed && !inside) {
            game.secured = true;
            say('House secured. Recruit in the hall and claim three sites.');
        }
        if (game.secured) {
            const count = layout.sites.filter(s=>s.held).length;
            game.cash += (1+count)*rules.Income.baseMoneyPerSecondPerHouse*dt;
            if (count===layout.sites.length && !game.end) game.end = 'Canal district secured';
        }
        if (game.time>=rules.Match.timeLimitSeconds && !game.end) game.end = 'Time expired';
    }
    function goal() {
        if (game.end) return layout.sites.filter(s=>s.held).length+'/3 canal sites held';
        if (roomAt(selected())<0 && !game.secured) return 'Return through the front door and secure the house';
        if (!game.units.some(u=>u.armed) && !game.secured) return 'Find the rifle in the study beyond the bedroom door';
        if (!game.deed) return selected().floor?'Search the guest room for the house deed':'Use the stairwell and search the upstairs guest room for the deed';
        if (!game.secured) {
            const remaining = game.enemies.filter(e=>e.hp>0 && roomAt(e)>=0);
            const floors = new Set(remaining.map(e=>e.floor));
            if (floors.size>1) return 'Clear the kitchen downstairs and the storeroom upstairs';
            return floors.has(1)?'Clear the upstairs storeroom beyond the lounge':'Clear the kitchen on the ground floor';
        }
        if (selected().floor) return 'Head downstairs to the entrance hall';
        if (roomAt(selected())>=0) return 'Leave through the front door in the entrance hall';
        return 'Claim the three canal sites · '+layout.sites.filter(s=>s.held).length+'/3';
    }
    reveal();
    return Object.assign(game,{tick,order,command,selectedUnit:selected,goal,say,togglePeek,stopPeek,lookPeek,
        visionSources,sees,jog,openness,pace:()=>speeds[selected().mode]});
}
