using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Interiors;
using UnityEngine;
using MaskColor = System.Numerics.Vector4;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Paints the current storey of one house's cutaway from its indoor visibility samples. The fog shader has a slot for
    /// each of two houses, because both can be open at once.
    /// </summary>
    internal sealed class InteriorFogMap : IDisposable
    {
        /// <summary>The number of houses FogOfWar.shader can show from the inside.</summary>
        public const int SlotCount = 2;

        // The first slot has the plain names; the second has its number behind them.
        private static readonly string[] SlotSuffixes = { string.Empty, "2" };

        private readonly int _boundsId;
        private readonly int _textureId;
        private readonly int _previousTextureId;
        private readonly InteriorFog _fog;
        private readonly StartHouse _house;
        private Texture2D _texture;
        private Texture2D _previousTexture;
        private readonly VisibilityState[] _states;
        private readonly Color32[] _pixels;
        private readonly MaskColor[] _palette;
        private readonly MaskColor[] _mask;
        private readonly FogMaskFeather _feather;
        private int _floor = -1;

        public InteriorFogMap(InteriorFog fog, StartHouse house, (Color32[] Palette, int Slot) paint)
        {
            string suffix = SlotSuffixes[paint.Slot];
            _boundsId = Shader.PropertyToID("_InteriorBounds" + suffix);
            _textureId = Shader.PropertyToID("_InteriorFog" + suffix);
            _previousTextureId = Shader.PropertyToID("_PreviousInteriorFog" + suffix);
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _palette = Array.ConvertAll(paint.Palette, color => new MaskColor(color.r, color.g, color.b, color.a));
            _texture = CreateTexture();
            _previousTexture = CreateTexture();
            _states = new VisibilityState[fog.Width * fog.Depth];
            _pixels = new Color32[_states.Length];
            _mask = new MaskColor[_states.Length];
            _feather = new FogMaskFeather(fog.Width, fog.Depth);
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
            material.SetVector(_boundsId, _floor < 0 ? Vector4.zero : bounds);
            if (_floor < 0)
            {
                return;
            }

            // Both inputs show the new floor immediately. The next refresh can fade within that floor.
            Paint();
            material.SetTexture(_textureId, _texture);
            material.SetTexture(_previousTextureId, _texture);
        }

        public void Repaint(Material material)
        {
            if (_floor < 0)
            {
                return;
            }

            (_texture, _previousTexture) = (_previousTexture, _texture);
            Paint();
            material.SetTexture(_textureId, _texture);
            material.SetTexture(_previousTextureId, _previousTexture);
        }

        /// <summary>What the fog pass is given for a point in the house, to compare with what the soldiers see there.</summary>
        public string DescribeAt(WorldPoint point, Material material)
        {
            InteriorSight sight = _fog.Sight;
            if (!sight.Contains(point))
            {
                return "soldier outside the house";
            }

            float u = (point.X - sight.Origin.X) / sight.Width;
            float v = (point.Z - sight.Origin.Z) / sight.Depth;
            Texture bound = material.GetTexture(_textureId);
            return $"soldier floor {sight.FloorAt(point)}, viewed floor {_house.ViewedFloor}, painted floor {_floor}, "
                + $"seen state {_fog.StateAt(point)}, painted colour {_texture.GetPixelBilinear(u, v)}, "
                + $"newest texture bound {bound == _texture}, bounds {material.GetVector(_boundsId)}";
        }

        private void Paint()
        {
            _fog.CopyFloorTo(_floor, _states);
            for (int i = 0; i < _states.Length; i++)
            {
                _mask[i] = _palette[(int)_states[i]];
            }

            _feather.Apply(_mask);
            for (int i = 0; i < _mask.Length; i++)
            {
                MaskColor color = _mask[i];
                _pixels[i] = new Color32((byte)Mathf.RoundToInt(color.X), (byte)Mathf.RoundToInt(color.Y),
                    (byte)Mathf.RoundToInt(color.Z), (byte)Mathf.RoundToInt(color.W));
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply();
        }

        private Texture2D CreateTexture()
        {
            return new Texture2D(_fog.Width, _fog.Depth, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_texture);
            UnityEngine.Object.Destroy(_previousTexture);
        }
    }
}
