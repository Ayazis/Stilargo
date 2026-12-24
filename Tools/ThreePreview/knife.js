import * as T from 'three';

// The field knife from Unity's SidearmMesh: convex outlines in the forward/up plane, in millimetres.
const outlines = [
    {width:28,steel:false,points:[[-75,-15],[53,-15],[53,15],[-75,15]]},
    {width:26,steel:true,points:[[51,-34],[61,-32],[61,27],[51,29]]},
    {width:7,steel:true,points:[[61,-19],[173,-19],[212,-9],[264,15],[61,15]]}
];

export function knifeMesh() {
    const leather = new T.MeshStandardMaterial({color:0x4a3524,roughness:.85});
    const steel = new T.MeshStandardMaterial({color:0xc4c8cc,roughness:.35,metalness:.8});
    const knife = new T.Group();
    for (const {width,points,steel:metal} of outlines) {
        const shape = new T.Shape(points.map(([forward,up])=>new T.Vector2(forward,up)));
        const geometry = new T.ExtrudeGeometry(shape,{depth:width,bevelEnabled:false});
        geometry.translate(0,0,-width/2).rotateY(-Math.PI/2).scale(.001,.001,.001);
        knife.add(new T.Mesh(geometry,metal?steel:leather));
    }
    return knife;
}
