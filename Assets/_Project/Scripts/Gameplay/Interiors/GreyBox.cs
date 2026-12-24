using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Plain boxes for doors and planks. They have no collider: they must not catch clicks meant for the floor, and the
    /// NavMesh is cut by obstacles instead.
    /// </summary>
    internal static class GreyBox
    {
        // The collider goes at once, since the editor's NavMesh check builds the house outside play mode.
        public static Transform Create(string name, Transform parent, Vector3 localCentre, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localCentre;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box.transform;
        }
    }
}
