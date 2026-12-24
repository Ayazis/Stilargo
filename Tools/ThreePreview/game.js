import * as T from 'three';
import {match} from './match.js';
import {roomAt,names,landings,elevation,roomsByDoor,distance,homeZ,floorHeight} from './plan.js';
import {house} from './house.js';
import {characters} from './actors.js';
import {fogView} from './fog.js';
import {gameAudio} from './audio.js';
import {soundField} from './soundfield.js';
import {soundWaves} from './soundwaves.js';

const byId = id => document.getElementById(id);
const text = (id,value) => {
    const node = byId(id);
    if (node.textContent!==value) node.textContent=value;
};
const shortcuts = {KeyC:'pace',ShiftLeft:'run',ShiftRight:'run',ControlLeft:'crouch',ControlRight:'crouch',KeyF:'fire',KeyR:'reload',KeyB:'heal',KeyT:'throw',KeyX:'stop',KeyN:'recruit',KeyM:'buy'};

// Louder noises carry further than the camera shows.
const longestDrawnMetres = 24;
const doubleClickSeconds = .35;
const doubleClickPixels = 14;

function ring(scene,color) {
    const mesh = new T.Mesh(new T.RingGeometry(.515,.545,64),new T.MeshBasicMaterial({
        color,transparent:true,opacity:.93,depthTest:false,depthWrite:false,side:T.DoubleSide
    }));
    mesh.rotation.x = -Math.PI/2;
    mesh.renderOrder = 8;
    scene.add(mesh);
    return mesh;
}

function markers(game,camera,activate) {
    // As in Unity, a double click runs.
    const run = ()=>game.jog();
    const buttons = new Map(),v = new T.Vector3();
    function draw(key,caption,style,height) {
        v.set(key.x,elevation(key)+height,key.z).project(camera);
        if (v.z>1 || v.z< -1) return;
        const x = (1+v.x)*innerWidth/2;
        let y = (1-v.y)*innerHeight/2;
        const u = game.selectedUnit();
        if (key.kind==='stairs' && distance(u,key)<1.6) {
            v.set(u.x,elevation(u)+1.85,u.z).project(camera);
            y = (1-v.y)*innerHeight/2-26;
        }
        if (x<0 || y<0 || x>innerWidth || y>innerHeight) return;
        let button = buttons.get(key);
        if (!button) {
            button = document.createElement('button');
            button.onclick = ()=>activate(key);
            button.ondblclick = run;
            byId('markers').append(button);
            buttons.set(key,button);
        }
        button.hidden = false;
        button.className = style;
        if (button.textContent!==caption) button.textContent = caption;
        button.style.transform = 'translate(-50%,-50%) translate('+Math.round(x)+'px,'+Math.round(y)+'px)';
    }
    const ends = landings.map(p=>({...p,kind:'stairs'}));
    const peeks = new Map(game.layout.doors.map(door=>[door,{...door,kind:'peek',door}]));
    return () => {
        for (const b of buttons.values()) b.hidden = true;
        const u = game.selectedUnit();
        const inside = roomAt(u)>=0;
        for (const d of game.layout.doors) {
            if (u.floor!==d.floor || (!inside && !d.outer)) continue;
            const adjacent = roomsByDoor(d);
            if (!adjacent.some(n=>game.known.has(n))) continue;
            const nearby = distance(u,d)<8;
            const next = adjacent.find(n=>!game.known.has(n)) ?? adjacent.find(n=>n!==roomAt(u));
            if (!nearby && !d.outer && !adjacent.includes(roomAt(u))) continue;
            if (!d.open && (adjacent.includes(roomAt(u)) || d===game.peek?.door)) {
                draw(peeks.get(d),d===game.peek?.door?'End peek':'Peek','door peek',2.52);
            }
            if (d.outer && d.open) draw(d,inside?'Exit house':'Enter house','door exit',1.45);
            else {
                const label = d.open?'Close':d.outer?'Front door':'Open · '+names[next];
                draw(d,label,'door'+(d.open?' open':''),d.open?.38:1.75);
            }
        }
        if (inside) {
            for (const p of game.layout.crates) {
                if (p.floor===u.floor && !p.searched && game.sees(p)) draw(p,'◇ Search','loot',p.tall?2.16:1.18);
            }
            if (game.known.has(u.floor*6+1)) draw(ends[u.floor],u.floor?'↓ Downstairs':'↑ Upstairs','stairs',.4);
        }
        if (game.secured && !inside) {
            for (const site of game.layout.sites) {
                draw(site,(site.held?'✓ ':'⚑ ')+site.name,site.held?'owned':'site',1.45);
            }
        }
        for (const friend of game.units) {
            if (friend!==u && friend.hp>0 && friend.floor===u.floor)
                draw(friend,friend.name,'friendly',2.1);
        }
        for (const e of game.enemies) {
            if (e.hp<=0 || !e.seen || e.floor!==u.floor) continue;
            const label = e.kind==='rival'?'Rival':'Mutant';
            draw(e,(e.suspicion>=1?'! ':'')+label+' · '+Math.ceil(e.hp),'enemy',2.15);
        }
    };
}

function feedback(world,game,{audio,waves,settings}) {
    const selection = ring(world.scene,0x92efe1);
    const effects = [];
    function add(event) {
        const {from,to,kind} = event;
        const shot = kind==='shot';
        const color = shot ? 0xffc15c : 0xb6fff2;
        const point = p=>new T.Vector3(p.x,elevation(p)+1.2,p.z);
        const object = shot ? new T.Line(new T.BufferGeometry().setFromPoints([point(from),point(to)]),
            new T.LineBasicMaterial({color,transparent:true})) : ring(world.scene,color);
        if (shot) world.scene.add(object);
        else object.position.set(from.x,elevation(from)+.14,from.z);
        effects.push({object,event,age:0,life:shot?.14:.74});
    }
    function ripple({from,radius}) {
        const listener = game.selectedUnit();
        if (from.floor!==listener.floor) return;
        const drawn = Math.min(radius,longestDrawnMetres);
        const field = soundField(game.nav.soundBarriers(from,drawn),{...from,radius:drawn},settings);
        if (field.reaches(listener)) waves.add(field,from.floor);
    }
    return (dt,tour) => {
        for (const {object} of effects) object.visible = !tour;
        waves.scene.visible = !tour;
        selection.visible = false;
        if (tour) return;
        const u = game.selectedUnit();
        waves.update(dt,u.floor);
        selection.position.set(u.x,elevation(u)+.095,u.z);
        selection.visible = u.hp>0 && u.action?.kind!=='Stairs';
        for (const event of game.events.splice(0)) {
            if (event.kind==='knife') byId('found').hidden = false;
            else if (event.kind==='sound') void audio.play(event,world.controls.getAzimuthalAngle());
            else if (event.kind==='noise') ripple(event);
            else if (event.from.floor===u.floor &&
                (event.kind==='order' || (game.sees(event.from) && game.sees(event.to)))) add(event);
        }
        for (let i=effects.length-1;i>=0;i--) {
            const effect = effects[i];
            const {object,life,event} = effect;
            effect.age += dt;
            const t = effect.age/life;
            object.material.opacity = 1-t;
            if (event.kind!=='shot') object.scale.setScalar(1.3-t);
            if (t>=1) {
                world.scene.remove(object);
                object.geometry.dispose();
                object.material.dispose();
                effects.splice(i,1);
            }
        }
    };
}

export async function play(world,context,assets) {
    const {renderer,camera,rules} = context;
    const {controls} = world;
    const game = match(rules);
    const audio = gameAudio(rules.Audio,game);
    const fog = fogView(game);
    const drawHouse = house(world,game,rules.StartHouse.lootShowSeconds);
    const animate = await characters(world,assets.actors,assets.data);
    world.waves = soundWaves(rules.SoundWaves);
    const effects = feedback(world,game,{audio,waves:world.waves,settings:rules.SoundWaves});
    const keyStates = new Set();
    const canvas = renderer.domElement;
    const ray = new T.Raycaster();
    const plane = new T.Plane(new T.Vector3(0,1,0));
    const offset = new T.Vector3();
    const target = new T.Vector3(),desiredOffset = new T.Vector3(),desiredCamera = new T.Vector3();
    const lantern = new T.PointLight(0xffdfaf,14,9);
    world.scene.add(lantern);
    let tour = false,follow = true,aiming = false,lastView = '',press,transition = false,peekReturn;
    function center(reset) {
        const u = game.selectedUnit();
        target.set(u.x,elevation(u)+.4,u.z);
        offset.copy(camera.position).sub(controls.target);
        if (reset) {
            peekReturn = null;
            transition = false;
            if (game.known.size===1) offset.set(2.4,8.9,6.6);
            else if (roomAt(u)>=0) offset.set(2.8,14.4,9.5);
            else offset.set(3.2,15,10);
            if (innerWidth<700) offset.multiplyScalar(1.33);
        }
        if (game.known.size>1 && roomAt(u)>=0) {
            const roomCenter = T.MathUtils.clamp(u.z,homeZ-3.6,homeZ+3.6);
            target.z = T.MathUtils.lerp(u.z,roomCenter,T.MathUtils.smoothstep(offset.length(),7,15));
        }
        controls.target.copy(target);
        camera.position.copy(target).add(offset);
        controls.update();
        follow = true;
    }
    function followCamera(dt,modeChanged) {
        const u = game.selectedUnit(),peek = game.peek;
        if (peek?.active) {
            peekReturn ??= camera.position.clone().sub(controls.target);
            const heading = peek.straight+peek.swivel*T.MathUtils.DEG2RAD;
            const radius = rules.Doors.peekCameraHeightMetres/Math.tan(peek.pitch*T.MathUtils.DEG2RAD);
            const slide = rules.Doors.peekCameraSlideMetres*peek.turn/Math.max(1,rules.Doors.peekMaxTurnDegrees);
            target.set(peek.eye.x+Math.sin(peek.straight)*2+Math.cos(peek.straight)*slide,
                elevation(u)+.4,peek.eye.z+Math.cos(peek.straight)*2-Math.sin(peek.straight)*slide);
            desiredCamera.set(target.x-Math.sin(heading)*radius,
                target.y+rules.Doors.peekCameraHeightMetres,target.z-Math.cos(heading)*radius);
            const blend = 1-Math.exp(-4*dt/Math.max(.1,rules.Doors.peekCameraMoveSeconds));
            controls.target.lerp(target,blend);
            camera.position.lerp(desiredCamera,blend);
            controls.update();
            return;
        }
        if (modeChanged) transition = true;
        if (!transition) return center(false);
        const outside = roomAt(u)<0;
        const wide = outside || game.known.size>1;
        const length = (wide?(outside?18:17):11)*(innerWidth<700?1.33:1);
        if (peekReturn) desiredOffset.copy(peekReturn).setLength(length);
        else desiredOffset.copy(camera.position).sub(controls.target).setLength(length);
        target.set(u.x,elevation(u)+.4,u.z);
        if (!outside && wide) target.z = T.MathUtils.lerp(u.z,T.MathUtils.clamp(u.z,homeZ-3.6,homeZ+3.6),
            T.MathUtils.smoothstep(length,7,15));
        desiredCamera.copy(target).add(desiredOffset);
        const blend = 1-Math.exp(-7*dt);
        controls.target.lerp(target,blend);
        camera.position.lerp(desiredCamera,blend);
        controls.update();
        transition = controls.target.distanceTo(target)>.06 || camera.position.distanceTo(desiredCamera)>.06;
        if (!transition) peekReturn = null;
    }
    function select(index) {
        if (game.units[index]?.hp>0) {
            if (index!==game.selected) game.stopPeek();
            game.selected=index;
            center(true);
            aiming=false;
        }
    }
    function activate(obj) {
        if (game.paused || tour) return;
        if (obj.kind==='soldier') select(game.units.indexOf(obj));
        else if (aiming) {game.command('throw',obj);aiming=false;}
        else if (obj.kind==='peek') {if (game.togglePeek(obj.door)) follow=true;}
        else if (game.order(obj)) follow=true;
    }
    const drawMarkers = markers(game,camera,activate);
    function command(key) {
        if (key==='throw') {
            if (!game.bottles) return game.say('Find a bottle in a chest.');
            game.stopPeek();
            aiming = !aiming;
        } else if (key==='center') {game.stopPeek();center(true);}
        else if (key==='sound') actions.sound.textContent = audio.toggle()?'Sound off':'Sound on';
        else game.command(key);
    }
    const actions = {};
    for (const name of ['pace','fire','reload','heal','throw','stop','recruit','buy','center','sound']) {
        const b = document.createElement('button');
        b.onclick = ()=>command(name);
        actions[name] = b;
        byId('actions').append(b);
    }
    actions.sound.textContent = 'Sound on';
    actions.sound.hidden = !audio.available;
    const sites = game.layout.sites.map(site=>{
        const b = document.createElement('button');
        b.onclick = ()=>activate(site);
        byId('sites').append(b);
        return {site,b};
    });
    function panel() {
        const u = game.selectedUnit();
        const area = roomAt(u);
        text('area',area<0?'Canal district':names[area]+(u.floor?'  /  Upper':'  /  Ground'));
        text('objective',game.goal());
        byId('sites').hidden = !game.secured || area>=0;
        for (const {site,b} of sites) {
            b.disabled = site.held;
            const label = (site.held?'✓ ':'Claim ')+site.name;
            if (b.textContent!==label) b.textContent = label;
        }
        text('money','$'+Math.floor(game.cash));
        const remain = Math.max(0,Math.ceil(rules.Match.timeLimitSeconds-game.time));
        text('clock',Math.floor(remain/60)+':'+String(remain%60).padStart(2,'0'));
        const task = u.action;
        const status = game.peek?.active?'Peeking · A/D look · W/S tilt · Q/E swivel · Click inside to rush in · Esc exit':
            game.peek?'Approaching door to peek':u.stalking?'Closing in for a takedown':u.path.length?'Moving':task?task.kind+' · '+task.left.toFixed(1)+'s':'';
        text('message',game.end?'':aiming?'Select a distraction point within 10 m':status || (game.noticeTime>0?game.notice:''));
        text('stats',u.name+'   '+Math.ceil(u.hp)+' HP   /   '+(u.armed?'Rifle   '+u.ammo+' + '+u.reserve:'Unarmed')+(u.knife?'   /   Knife':''));
        const labels = {
            pace:'C  '+game.pace(),fire:'F  '+(u.mode===2?'Silent':u.auto?'Auto fire':'Hold fire'),reload:u.reloading?'Reload '+u.reloading.toFixed(1)+'s':'R  Reload',
            heal:'B  Heal '+game.meds,throw:'T  Lure '+game.bottles,stop:'X  Stop',
            recruit:game.recruitDelay>0?'Recruit '+Math.ceil(game.recruitDelay)+'s':'N  Recruit $'+rules.Recruit.trained.costMoney,
            buy:'M  Ammo $'+rules.Combat.ammoPrice,center:'Centre'
        };
        for (const [key,label] of Object.entries(labels)) {
            const b = actions[key];
            if (b.textContent!==label) b.textContent = label;
        }
        actions.recruit.hidden = !game.secured || game.units.length>=4;
        actions.buy.hidden = !game.secured || area<0;
        actions.reload.hidden = !u.armed;
        actions.fire.hidden = !u.armed;
        actions.throw.classList.toggle('on',aiming);
        actions.pace.classList.toggle('on',u.mode===2);
        game.units.forEach((unit,i)=>{
            let b = byId('team').children[i];
            if (!b) {
                b = document.createElement('button');
                b.onclick = ()=>select(i);
                byId('team').append(b);
            }
            b.hidden = game.units.length===1;
            b.classList.toggle('on',i===game.selected);
            b.disabled = unit.hp<=0;
            const label = (i+1)+'  '+unit.name+'  '+Math.ceil(unit.hp);
            if (b.textContent!==label) b.textContent = label;
        });
        drawMarkers();
    }
    function pause(value) {
        keyStates.clear();
        game.paused = value;
        controls.enabled = !value && !game.peek?.active;
        byId('menu').hidden = !value;
        text('headline',game.end||'Match paused');
        text('summary',game.end ? game.kills+' hostiles down  ·  '+game.layout.sites.filter(s=>s.held).length+' sites held' :
            'Select a door to open it or choose Peek to look through it silently. Search containers for equipment. Shift runs, Ctrl crouches to stay silent; with the knife, click an unaware enemy for a takedown. Use the stairs to switch floors. Claim all three sites before time runs out.');
        byId('resume').hidden = !!game.end;
    }
    function setTour(value) {
        tour = value;
        if (tour) game.stopPeek();
        document.body.classList.toggle('tour',tour);
        document.body.classList.remove('clean');
        controls.minDistance = tour?1.4:3;
        controls.maxDistance = tour?58:42;
        controls.maxPolarAngle = Math.PI*(tour?.55:.405);
        controls.mouseButtons.RIGHT = tour?T.MOUSE.PAN:null;
        controls.enabled = true;
        if (tour) document.querySelectorAll('#view button')[4].click();
        else {
            pause(!!game.end);
            center(true);
        }
        lastView = '';
    }
    byId('dismiss').onclick = ()=>{byId('found').hidden = true;};
    byId('restart').onclick = ()=>location.reload();
    byId('pause').onclick = ()=>pause(true);
    byId('resume').onclick = ()=>pause(false);
    byId('tour').onclick = ()=>setTour(true);
    byId('return').onclick = ()=>setTour(false);
    addEventListener('pointerdown',audio.unlock,{capture:true});
    addEventListener('keydown',audio.unlock,{capture:true});
    addEventListener('keydown',e=>{
        if (e.repeat || (e.code==='Space' && e.target.matches?.('button:focus-visible'))) return;
        if (e.code==='Escape') {
            if (tour) setTour(false);
            else if (!byId('found').hidden) byId('found').hidden = true;
            else if (aiming) aiming=false;
            else if (game.peek) game.stopPeek();
            else if (!game.end) pause(!game.paused);
            return;
        }
        if (tour || game.paused) return;
        if (e.code==='Space') {e.preventDefault();command('center');}
        else if (shortcuts[e.code]) command(shortcuts[e.code]);
        else if (/^Digit[1-4]$/.test(e.code)) select(Number(e.key)-1);
        else keyStates.add(e.code);
    });
    addEventListener('keyup',e=>keyStates.delete(e.code));
    addEventListener('blur',()=>keyStates.clear());
    document.addEventListener('visibilitychange',()=>{
        if (document.hidden && !tour && !game.end) pause(true);
    });
    canvas.addEventListener('contextmenu',e=>e.preventDefault());
    canvas.addEventListener('pointerdown',e=>{press = [e.clientX,e.clientY];});
    let lastClick = {time:-Infinity,x:0,y:0};
    function isDoubleClick({timeStamp,clientX,clientY}) {
        const double = timeStamp-lastClick.time<doubleClickSeconds*1000 &&
            Math.hypot(clientX-lastClick.x,clientY-lastClick.y)<=doubleClickPixels;
        lastClick = {time:double?-Infinity:timeStamp,x:clientX,y:clientY};
        return double;
    }
    canvas.addEventListener('pointerup',e=>{
        if (tour || game.paused || !press || Math.hypot(e.clientX-press[0],e.clientY-press[1])>5) return;
        press=null;
        const u = game.selectedUnit();
        ray.setFromCamera({x:e.clientX/innerWidth*2-1,y:1-e.clientY/innerHeight*2},camera);
        plane.constant = -u.floor*floorHeight;
        const p = ray.ray.intersectPlane(plane,new T.Vector3());
        if (!p) return;
        const point = {x:p.x,z:p.z,floor:u.floor};
        const obj = [...game.layout.crates,...game.layout.doors].find(item=>
            item.floor===u.floor && distance(item,point)<.78 && (item.kind==='door'?
                !item.open && roomsByDoor(item).some(n=>game.known.has(n)) : !item.searched && game.sees(item)));
        activate(aiming?point:e.button===2 && obj?.kind==='door'?{kind:'peek',door:obj}:obj??point);
        if (e.button===0 && isDoubleClick(e)) game.jog();
    });
    function pan(dt) {
        const x = Number(keyStates.has('KeyD'))-Number(keyStates.has('KeyA'));
        const z = Number(keyStates.has('KeyS'))-Number(keyStates.has('KeyW'));
        if (!x && !z) return;
        follow = false;
        const step = new T.Vector3(x,0,z).applyAxisAngle(new T.Vector3(0,1,0),controls.getAzimuthalAngle()).multiplyScalar(dt*12);
        camera.position.add(step);
        controls.target.add(step);
        controls.update();
    }
    let cameraMode;
    setTour(false);
    document.body.classList.remove('loading');
    return dt => {
        if (!tour && !game.paused) {
            game.tick(dt);
            if (game.end) pause(true);
            controls.enabled = !game.paused && !game.peek?.active;
            const axis = (positive,negative)=>Number(keyStates.has(positive))-Number(keyStates.has(negative));
            if (game.peek?.active) game.lookPeek({
                turn:axis('KeyD','KeyA')*dt*rules.Doors.peekTurnDegreesPerSecond,
                tilt:axis('KeyS','KeyW')*dt*rules.Doors.peekCameraTiltDegreesPerSecond,
                swivel:axis('KeyE','KeyQ')*dt*rules.Doors.peekTurnDegreesPerSecond
            });
            else pan(dt);
            const unit = game.selectedUnit();
            const mode = game.peek?.active?'peek':game.selected+'/'+unit.floor+'/'+(roomAt(unit)<0?'street':game.known.size>1?'house':'start');
            if (follow) followCamera(dt,cameraMode!==mode);
            cameraMode = mode;
        }
        const u = game.selectedUnit();
        drawHouse(camera,tour,dt);
        world.fog = fog(dt,tour);
        const stamp = [tour,world.inside,u.floor,...game.known,...game.layout.doors.map(d=>d.open)].join('/');
        if (lastView!==stamp) {
            renderer.shadowMap.needsUpdate = true;
            world.water.forceUpdate = true;
            lastView=stamp;
        }
        // Indoors the soldier and opening doors cast moving shadows on the exposed floor.
        if ((world.inside && !game.paused) || world.movingCutaway) renderer.shadowMap.needsUpdate = true;
        lantern.visible = !tour && world.cutaway>.01;
        lantern.intensity = 14*world.cutaway;
        lantern.position.set(u.x+.4,elevation(u)+3,u.z+1);
        for (const unit of [...game.units,...game.enemies]) {
            const present = !tour && unit.floor===u.floor && (unit.kind==='soldier'||unit.seen);
            animate(unit,game.paused?0:dt,present);
        }
        effects(game.paused?0:dt,tour);
        if (!tour && (!game.paused || game.end)) panel();
    };
}
