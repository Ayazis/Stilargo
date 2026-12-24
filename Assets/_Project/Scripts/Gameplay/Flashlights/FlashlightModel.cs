using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>One flashlight as it is seen: the beam leaves along its +Z, the grip is at its pivot and the glass can glow.</summary>
    public sealed class FlashlightModel
    {
        /// <summary>The material slot of the glass; the Blender model and the stand-in both name it like this.</summary>
        public const string LensMaterialName = "FlashlightLens";

        /// <summary>How far the barrel's axis is above the floor when it lies down.</summary>
        public const float RadiusMetres = 0.0275f;

        // Just past the glass, so the head throws no shadow into the beam.
        private const float BeamStartMetres = 0.132f;

        private static readonly Color LensColour = new Color(1f, 0.78f, 0.5f);
        private static readonly int Emission = Shader.PropertyToID("_EmissiveColor");

        private readonly List<(Renderer Part, int Slot)> _lenses = new List<(Renderer, int)>();
        private readonly MaterialPropertyBlock _glow = new MaterialPropertyBlock();
        private float _shownNits = -1f;

        internal FlashlightModel(GameObject look)
        {
            Look = look != null ? look : throw new ArgumentNullException(nameof(look));
            foreach (Renderer part in look.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
                Material[] slots = part.sharedMaterials;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    if (slots[slot] != null && slots[slot].name.StartsWith(LensMaterialName, StringComparison.Ordinal))
                    {
                        _lenses.Add((part, slot));
                    }
                }
            }
        }

        public GameObject Look { get; }

        /// <summary>Where the light leaves the glass.</summary>
        public Vector3 BeamStart => Look.transform.position + (Look.transform.forward * BeamStartMetres);

        public void Place(Vector3 grip, Quaternion rotation)
        {
            Look.transform.SetPositionAndRotation(grip, rotation);
        }

        /// <param name="nits">Brightness of the glass; 0 when the flashlight is off.</param>
        public void LightLens(float nits)
        {
            if (Mathf.Approximately(nits, _shownNits))
            {
                return;
            }

            _shownNits = nits;
            _glow.SetColor(Emission, LensColour * nits);
            foreach ((Renderer part, int slot) in _lenses)
            {
                part.SetPropertyBlock(_glow, slot);
            }
        }
    }
}
