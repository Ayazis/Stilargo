// How one noise spreads over a floor: straight from where it started, round corners and weaker through glass or
// shut doors. Each cell remembers the point it is heard from, so the waves can be drawn as true arcs.
export const cellMetres = .5;
const steps = [[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,1],[-1,-1]];

function queue() {
    const heap = [];
    function swap(a,b) {[heap[a],heap[b]] = [heap[b],heap[a]];}
    function push(item) {
        heap.push(item);
        for (let i=heap.length-1;i>0;) {
            const parent = (i-1)>>1;
            if (heap[parent].left>=heap[i].left) break;
            swap(i,parent);
            i = parent;
        }
    }
    function pop() {
        const top = heap[0],last = heap.pop();
        if (!heap.length) return top;
        heap[0] = last;
        for (let i=0;;) {
            let best = i;
            for (const child of [2*i+1,2*i+2]) {
                if (child<heap.length && heap[child].left>heap[best].left) best = child;
            }
            if (best===i) return top;
            swap(i,best);
            i = best;
        }
    }
    return {push,pop,get size() {return heap.length;}};
}

// The strongest way into the next cell: straight from the current origin, or bent or muffled at this cell.
function enter(barriers,cell,next,settings) {
    const {origin} = cell;
    const direct = barriers(origin,next);
    if (!direct) return {origin,left:origin.range-Math.hypot(next.x-origin.x,next.z-origin.z)};
    const barrier = barriers(cell,next);
    if (barrier==='wall') return null;
    const kept = barrier?settings.shutDoorKeptFraction:settings.cornerKeptFraction;
    const travelled = origin.travelled+Math.hypot(cell.x-origin.x,cell.z-origin.z);
    const bent = {x:cell.x,z:cell.z,travelled,range:cell.left*kept};
    return {origin:bent,left:bent.range-Math.hypot(next.x-cell.x,next.z-cell.z)};
}

export function soundField(barriers,source,settings) {
    const key = (column,row)=>column+':'+row;
    const best = new Map(),cells = new Map(),open = queue();
    const origin = {x:source.x,z:source.z,travelled:0,range:source.radius};
    open.push({column:0,row:0,x:source.x,z:source.z,origin,left:source.radius});
    best.set(key(0,0),source.radius);
    while (open.size) {
        const cell = open.pop();
        const id = key(cell.column,cell.row);
        if (cells.has(id)) continue;
        cells.set(id,cell);
        for (const [dx,dz] of steps) {
            const column = cell.column+dx,row = cell.row+dz;
            const nextId = key(column,row);
            if (cells.has(nextId)) continue;
            const next = {column,row,x:source.x+column*cellMetres,z:source.z+row*cellMetres};
            const way = enter(barriers,cell,next,settings);
            if (!way || way.left<=0 || way.left<=(best.get(nextId)??0)) continue;
            best.set(nextId,way.left);
            open.push({...next,...way});
        }
    }
    function reaches(listener) {
        return cells.has(key(Math.round((listener.x-source.x)/cellMetres),Math.round((listener.z-source.z)/cellMetres)));
    }
    return {cells:[...cells.values()],radius:source.radius,reaches};
}
