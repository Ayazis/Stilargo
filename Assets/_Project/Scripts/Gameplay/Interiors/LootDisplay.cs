using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Puts the found loot in its place in a piece of furniture, or on top of a pack, and takes it away again.</summary>
    public sealed class LootDisplay
    {
        private const float KeyLiftMetres = 0.04f;
        private const float KeyAsideMetres = 0.1f;
        private const float LyingDegrees = 90f;

        private readonly FurnitureModels _models;
        private readonly Transform _owner;
        private readonly FurnitureRig _rig;
        private readonly float _restHeightMetres;
        private readonly List<GameObject> _shown = new List<GameObject>();

        /// <param name="restHeightMetres">Where loot lies when there is no socket for it: on top of the owner.</param>
        public LootDisplay(FurnitureModels models, Transform owner, FurnitureRig rig, float restHeightMetres)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _owner = owner != null ? owner : throw new ArgumentNullException(nameof(owner));
            _rig = rig;
            _restHeightMetres = restHeightMetres;
        }

        private bool HasLootSocket => _rig != null && _rig.LootSocket != null;

        private Vector3 Top => _owner.position + (Vector3.up * _restHeightMetres);

        private Transform LootParent => HasLootSocket ? _rig.LootSocket : _owner;

        private Vector3 LootPoint => HasLootSocket ? _rig.LootSocket.position : Top;

        public void Show(Findings findings)
        {
            Hide();
            if (findings.HasCash)
            {
                Place(_models.Cash, LootPoint, _owner.rotation).SetParent(LootParent, true);
            }

            if (findings.HasKey)
            {
                Vector3 aside = (Vector3.up * KeyLiftMetres) + (_owner.right * KeyAsideMetres);
                Place(_models.Key, LootPoint + aside, _owner.rotation).SetParent(LootParent, true);
            }

            if (findings.HasRifle)
            {
                ShowRifle();
            }
        }

        public void Hide()
        {
            foreach (GameObject item in _shown)
            {
                UnityEngine.Object.Destroy(item);
            }

            _shown.Clear();
        }

        // The cupboard's socket holds the rifle as modelled; without one it lies on top, placed by its bounds.
        private void ShowRifle()
        {
            if (_rig != null && _rig.RifleSocket != null)
            {
                Place(_models.Rifle, _rig.RifleSocket.position, _rig.RifleSocket.rotation).SetParent(_owner, true);
                return;
            }

            Transform rifle = Place(_models.Rifle, Top, _owner.rotation * Quaternion.Euler(0f, LyingDegrees, 0f));
            Bounds bounds = BoundsOf(rifle);
            var foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            rifle.position += Top - foot;
            rifle.SetParent(_owner, true);
        }

        private Transform Place(GameObject prefab, Vector3 point, Quaternion rotation)
        {
            if (prefab == null)
            {
                throw new InvalidOperationException("A loot model is missing. Run Stilargo → Build World Prefab.");
            }

            GameObject item = UnityEngine.Object.Instantiate(prefab, point, rotation);
            _shown.Add(item);
            return item.transform;
        }

        private static Bounds BoundsOf(Transform item)
        {
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers)
            {
                bounds.Encapsulate(part.bounds);
            }

            return bounds;
        }
    }
}
