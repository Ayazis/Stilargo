using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Makes the walkable houses dark in the evening while the view is inside one: their shade keeps the moon out, the
    /// sky's own light is turned down for the whole picture and less light falls through the windows. By day it does nothing.
    /// </summary>
    public sealed class DarkHouses : MonoBehaviour
    {
        // Above EveningVolume's, below the view-fitted shadows' and the graphics menu's.
        private const float OverridePriority = 960f;
        private const float FadesPerSecond = 2f;
        private const float FullLight = 1f;

        private readonly List<(StartHouse House, HouseShade Shade)> _houses = new List<(StartHouse, HouseShade)>();
        private LightingOptions _lighting;
        private Volume _volume;
        private VolumeProfile _profile;
        private IndirectLightingController _skyLight;

        public void Construct(LightingOptions lighting)
        {
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _skyLight = _profile.Add<IndirectLightingController>();
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = OverridePriority;
            _volume.sharedProfile = _profile;
        }

        internal void Add(StartHouse house, HouseShade shade)
        {
            _houses.Add((house ?? throw new ArgumentNullException(nameof(house)), shade ?? throw new ArgumentNullException(nameof(shade))));
        }

        private void LateUpdate()
        {
            if (_lighting == null)
            {
                return;
            }

            EveningLight evening = _lighting.Current.Evening;
            bool isViewInside = false;
            foreach ((StartHouse house, HouseShade shade) in _houses)
            {
                int viewed = evening == null ? -1 : house.ViewedFloor;
                shade.Show(viewed);
                house.Parts.DimLights(evening == null ? FullLight : evening.Darkness.WindowLightShare);
                isViewInside |= viewed >= 0;
            }

            _volume.enabled = evening != null;
            if (evening == null)
            {
                return;
            }

            _volume.weight = Mathf.MoveTowards(_volume.weight, isViewInside ? 1f : 0f, FadesPerSecond * Time.deltaTime);
            float share = evening.AmbientShare * evening.Darkness.AmbientShare;
            _skyLight.indirectDiffuseLightingMultiplier.Override(share);
            _skyLight.reflectionLightingMultiplier.Override(share);
        }

        private void OnDestroy()
        {
            Destroy(_profile);
        }
    }
}
