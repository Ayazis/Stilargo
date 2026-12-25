using System;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>
    /// The things soldiers hold besides their rifle: models of <c>Tools/Art/build_held_items.py</c> with their grip at the
    /// origin, pointing along +Z. Their prefabs sit in a Resources folder because no scene refers to them; <c>Stilargo → Build
    /// Held Items</c> puts them there.
    /// </summary>
    public static class HeldItems
    {
        public const string ResourceFolder = "Held";
        public const string Pistol = "HeldPistol";
        public const string Knife = "HeldKnife";
        public const string Bandage = "HeldBandage";

        /// <summary>A hidden copy of the item below <paramref name="holder"/>, on its layer.</summary>
        public static GameObject Create(string item, Transform holder)
        {
            var prefab = Resources.Load<GameObject>($"{ResourceFolder}/{item}");
            if (prefab == null)
            {
                throw new InvalidOperationException($"There is no held item '{item}'. Run Stilargo → Build Held Items.");
            }

            GameObject model = UnityEngine.Object.Instantiate(prefab, holder, false);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = holder.gameObject.layer;
            }

            model.SetActive(false);
            return model;
        }
    }
}
