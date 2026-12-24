import {homeZ,distance,stair,roomAt} from './plan.js';

const size = .5;
const width = 129;
const depth = 137;
const key = (x,z) => (Math.round(z/size)+90)*width+Math.round(x/size)+64;
const point = (index,floor) => ({x:((index%width)-64)*size,z:(Math.floor(index/width)-90)*size,floor});
const diagonals = [-width-1,-width+1,width-1,width+1];
const adjacent = [-1,1,-width,width,...diagonals];

function box(p,w,d) {
    return {x:p.x,z:p.z,w:w/2,d:d/2};
}

function wallBounds(w) {
    return w.axis==='x' ? box(w,w.length??1.5,.2) : box(w,.2,w.length??1.5);
}

function contains(p,b,r) {
    return Math.abs(p.x-b.x)<b.w+r && Math.abs(p.z-b.z)<b.d+r;
}

function intersects(a,b,block) {
    let lo = 0,hi = 1;
    for (const axis of ['x','z']) {
        const extent = axis==='x' ? block.w : block.d;
        const delta = b[axis]-a[axis];
        const offset = block[axis]-a[axis];
        if (Math.abs(delta)<.00001) {
            if (Math.abs(offset)>extent) return false;
        } else {
            const l = (offset-extent)/delta, r = (offset+extent)/delta;
            lo = Math.max(lo,Math.min(l,r));
            hi = Math.min(hi,Math.max(l,r));
        }
    }
    return hi>=lo;
}

function streets() {
    const obstacles = [box({x:0,z:-14},4,4)];
    for (const side of [-1,1]) {
        for (const dir of [-1,1]) {
            obstacles.push(box({x:16*dir,z:side*20},24.2,9.3));
        }
        for (const x of [-8,8]) {
            const treeX = x+side*(x<0?.7:1.8);
            obstacles.push(box({x:treeX,z:12*side},1.3,1.7));
            if (x*side!==8) obstacles.push(box({x:treeX+1.4,z:side*10.4},1.9,.65));
        }
        obstacles.push(box({x:3.47*side,z:9.5*side},1.62,.9));
    }
    obstacles.push(box({x:-4.8,z:-10.8},2,1.45),box({x:11,z:13.7},2,1.5));
    return obstacles;
}

export function navigation(layout) {
    const levels = [0,1].map(floor => {
        const walls = layout.walls.filter(w=>w.floor===floor);
        const props = layout.props.filter(p=>p.floor===floor);
        const doors = layout.doors.filter(d=>d.floor===floor).map(d=>({door:d,bounds:wallBounds(d)}));
        const city = floor===0 ? streets() : [];
        const sight = [...walls.filter(w=>!w.opening).map(wallBounds),
            ...props.filter(p=>p.tall).map(p=>({...box(p,p.w,p.d),prop:p})),...city.filter(b=>b.w>6)];
        const windows = walls.filter(w=>w.opening==='window').map(wallBounds);
        const solids = [...walls.filter(w=>w.opening!=='door').map(wallBounds),...props.map(p=>box(p,p.w,p.d)),...city,
            box(stair,2,5)];
        const open = new Uint8Array(width*depth);
        for (let i=0;i<open.length;i++) {
            const p = point(i,floor);
            if (floor && (Math.abs(p.x)>8.5 || Math.abs(p.z-homeZ)>6.5)) continue;
            if (Math.abs(p.x)>23 || p.z>15 || p.z<homeZ-6.5) continue;
            if (Math.abs(p.z)<7.5 && Math.abs(p.x)>1.65) continue;
            if (p.z<-24.5 && Math.abs(p.x)>8.5) continue;
            if (solids.some(b=>contains(p,b,.27))) continue;
            open[i] = 1;
        }
        const masonry = [...walls.filter(w=>!w.opening).map(wallBounds),...city.filter(b=>b.w>6)];
        return {doors,sight,windows,masonry,open};
    });
    function visible(a,b) {
        if (a.floor!==b.floor) return false;
        const {doors,sight} = levels[a.floor];
        return !doors.some(d=>!d.door.open && intersects(a,b,d.bounds)) &&
            !sight.some(w=>w.prop!==b && intersects(a,b,w));
    }
    function clearWay(a,b) {
        return visible(a,b) && !levels[a.floor].windows.some(w=>intersects(a,b,w));
    }
    // What a sound meets on its way. Only walls near the source are tested, to keep spreading cheap.
    function soundBarriers(source,radius) {
        const {masonry,windows,doors} = levels[source.floor];
        const near = b=>Math.abs(b.x-source.x)<b.w+radius && Math.abs(b.z-source.z)<b.d+radius;
        const walls = masonry.filter(near);
        const panes = [...windows.filter(near),...doors.filter(d=>!d.door.open && near(d.bounds)).map(d=>d.bounds)];
        return (a,b)=>walls.some(w=>intersects(a,b,w))?'wall':panes.some(w=>intersects(a,b,w))?'muffled':null;
    }
    function route(a,target,range=.36) {
        if (a.floor!==target.floor) return null;
        const {doors,open} = levels[a.floor];
        const free = i => open[i] && !doors.some(d=>!d.door.open && contains(point(i,a.floor),d.bounds,.27));
        const start = key(a.x,a.z);
        const parent = new Int32Array(open.length).fill(-1);
        const queue = [start];
        parent[start] = start;
        for (let cursor=0;cursor<queue.length;cursor++) {
            const index = queue[cursor];
            const current = point(index,a.floor);
            if (distance(current,target)<=range && (target.kind==='door' || !target.kind || (target.kind==='chest' ? roomAt(current)===roomAt(target) : visible(current,target)))) {
                const path = [];
                for (let i=index;i!==start;i=parent[i]) path.push(point(i,a.floor));
                return path.reverse();
            }
            for (const delta of adjacent) {
                const next = index+delta;
                if (parent[next]!==-1 || !free(next)) continue;
                if (Math.abs(delta)!==1 && Math.abs(delta)!==width) {
                    const row = Math.sign(delta)*width;
                    if (!free(index+row) || !free(next-row)) continue;
                }
                parent[next] = index;
                queue.push(next);
            }
        }
        return null;
    }
    return {visible,clearWay,soundBarriers,route};
}
