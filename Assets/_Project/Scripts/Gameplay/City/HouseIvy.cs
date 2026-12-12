using System;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Sets up the ivy of one spawned house: its body (shell and trunks) and one leaf variant. A house without ivy
    /// objects is left alone.
    /// </summary>
    public sealed class HouseIvy
    {
        public const string NamePrefix = "Ivy";
        public const string BodyName = "IvyBody";
        public const string LeavesPrefix = "IvyLeaves";

        private const int BoxCorners = 8;

        private readonly IvySettings _settings;

        public HouseIvy(IvySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Shows the ivy of <paramref name="house"/> as configured, picking its variant from <paramref name="seed"/>.</summary>
        public void Dress(GameObject house, int seed)
        {
            Renderer[] renderers = house.GetComponentsInChildren<Renderer>(true);
            Renderer body = renderers.FirstOrDefault(renderer => renderer.name == BodyName);
            Renderer[] leaves = renderers.Where(renderer => renderer.name.StartsWith(LeavesPrefix, StringComparison.Ordinal))
                .OrderBy(renderer => renderer.name, StringComparer.Ordinal)
                .ToArray();
            if (body == null && leaves.Length == 0)
            {
                return;
            }

            if (body == null || leaves.Length < _settings.VariantsInUse)
            {
                throw new InvalidOperationException(
                    $"'{house.name}' needs {BodyName} and {_settings.VariantsInUse} {LeavesPrefix} objects. Run Stilargo → Rebuild House 1 Ruin.");
            }

            ShareBounds(house.transform, renderers);
            ShowVariant(body, leaves, _settings.VariantFor(seed));
        }

        private void ShowVariant(Renderer body, Renderer[] leaves, int variant)
        {
            body.gameObject.SetActive(_settings.IsShown);
            for (int index = 0; index < leaves.Length; index++)
            {
                leaves[index].gameObject.SetActive(_settings.IsShown && index == variant);
                leaves[index].shadowCastingMode = _settings.DoLeavesCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        // House and ivy must switch Mesh LOD together, so each gets the box round all of them.
        private static void ShareBounds(Transform house, Renderer[] renderers)
        {
            Bounds shared = InSpaceOf(house, renderers[0].transform, renderers[0].localBounds);
            for (int index = 1; index < renderers.Length; index++)
            {
                shared.Encapsulate(InSpaceOf(house, renderers[index].transform, renderers[index].localBounds));
            }

            foreach (Renderer renderer in renderers)
            {
                renderer.localBounds = InSpaceOf(renderer.transform, house, shared);
            }
        }

        private static Bounds InSpaceOf(Transform target, Transform source, Bounds bounds)
        {
            Matrix4x4 toTarget = target.worldToLocalMatrix * source.localToWorldMatrix;
            var result = new Bounds(toTarget.MultiplyPoint3x4(bounds.min), Vector3.zero);
            for (int corner = 1; corner < BoxCorners; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                result.Encapsulate(toTarget.MultiplyPoint3x4(point));
            }

            return result;
        }
    }
}
