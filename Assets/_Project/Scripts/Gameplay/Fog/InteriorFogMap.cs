using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Interiors;
using UnityEngine;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>Paints the cutaway's current storey at layout resolution, independent of the city grid.</summary>
    internal sealed class InteriorFogMap : IDisposable
    {
        private static readonly int BoundsId = Shader.PropertyToID("_InteriorBounds");
        private static readonly int TextureId = Shader.PropertyToID("_InteriorFog");
        private readonly InteriorFog _fog;
        private readonly StartHouse _house;
        private readonly Texture2D _texture;
        private readonly VisibilityState[] _states;
        private readonly Color32[] _pixels;
        private readonly Color32[] _palette;
        private int _floor = -1;

        public InteriorFogMap(InteriorFog fog, StartHouse house, Color32[] palette)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _palette = palette ?? throw new ArgumentNullException(nameof(palette));
            _texture = new Texture2D(fog.Width, fog.Depth, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _states = new VisibilityState[fog.Width * fog.Depth];
            _pixels = new Color32[_states.Length];
        }

        public void UpdateFloor(Material material, IFogView view)
        {
            int floor = view.IsFogEnabled ? _house.ViewedFloor : -1;
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            InteriorSight sight = _fog.Sight;
            var bounds = new Vector4(sight.Origin.X, sight.Origin.Z, sight.Width, sight.Depth);
            material.SetVector(BoundsId, _floor < 0 ? Vector4.zero : bounds);
            material.SetTexture(TextureId, _texture);
            Repaint();
        }

        public void Repaint()
        {
            if (_floor < 0)
            {
                return;
            }

            _fog.CopyFloorTo(_floor, _states);
            for (int i = 0; i < _states.Length; i++)
            {
                _pixels[i] = _palette[(int)_states[i]];
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply();
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_texture);
        }
    }
}
