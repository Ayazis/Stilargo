using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// The mesh renderers that make up an object's look, looked up once per object. For a unit that is its avatar
    /// (the model under its Animator, weapon included), so the selection and path rings on the unit root stay unlit.
    /// </summary>
    public sealed class HighlightRenderers
    {
        private readonly Dictionary<GameObject, Renderer[]> _byObject = new Dictionary<GameObject, Renderer[]>();
        private readonly List<Renderer> _found = new List<Renderer>();

        public Renderer[] Of(GameObject target)
        {
            if (_byObject.TryGetValue(target, out Renderer[] cached))
            {
                return cached;
            }

            Renderer[] renderers = Collect(LookRoot(target));
            _byObject[target] = renderers;
            return renderers;
        }

        private static Transform LookRoot(GameObject target)
        {
            Animator avatar = target.GetComponentInChildren<Animator>(true);
            return avatar != null ? avatar.transform : target.transform;
        }

        private Renderer[] Collect(Transform root)
        {
            _found.Clear();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                {
                    _found.Add(renderer);
                }
            }

            return _found.ToArray();
        }
    }
}
