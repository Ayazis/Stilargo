using System;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Lays HDRP's local fog where <see cref="MistSettings"/> wants air that light shows up in.</summary>
    public sealed class MistVolumes
    {
        private const int MaskTexels = 32;
        private const int MaskCells = 4;
        private const int MaskSeed = 211;

        // Below this the noise leaves clear air, so the mist lies in banks.
        private const float ClearBelow = 0.36f;
        private const float ThickAbove = 0.64f;

        private const float ForwardScatter = 0.35f;
        private const float EndFadeShare = 0.04f;
        private const float SideFadeShare = 0.3f;
        private const float TopFadeShare = 0.75f;
        private const float RoomFadeShare = 0.03f;

        private readonly MistSettings _settings;
        private readonly Transform _parent;
        private readonly Color _colour;

        public MistVolumes(MistSettings settings, Transform parent)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _parent = parent != null ? parent : throw new ArgumentNullException(nameof(parent));
            _colour = new Color(settings.Color.R, settings.Color.G, settings.Color.B).gamma;
        }

        /// <param name="water">The canal from bank to bank.</param>
        public void LayOverCanal(GroundRect water, float waterLevelMetres)
        {
            var size = new Vector3(water.Width, _settings.CanalHeightMetres, water.Depth + (2f * _settings.CanalBankReachMetres));
            var centre = new Vector3(water.CentreX, waterLevelMetres + (size.y * 0.5f), water.CentreZ);
            var mist = new LocalVolumetricFogArtistParameters(_colour, _settings.CanalMeanFreePathMetres, ForwardScatter)
            {
                volumeMask = CreateMask(),
                textureTiling = new Vector3(size.x, _settings.PatchMetres, size.z) / _settings.PatchMetres,
                textureScrollingSpeed = new Vector3(_settings.DriftMetresPerSecond / _settings.PatchMetres, 0f, 0f),
                positiveFade = new Vector3(EndFadeShare, TopFadeShare, SideFadeShare),
                negativeFade = new Vector3(EndFadeShare, 0f, SideFadeShare),
                falloffMode = LocalVolumetricFogFalloffMode.Exponential
            };
            Lay("Canal Mist", mist, centre, size);
        }

        /// <summary>Even dust in the whole box, for beams of light through windows, holes and from a flashlight.</summary>
        public void LayInRoom(Vector3 centre, Vector3 size)
        {
            var dust = new LocalVolumetricFogArtistParameters(_colour, _settings.RoomMeanFreePathMetres, ForwardScatter)
            {
                positiveFade = Vector3.one * RoomFadeShare,
                negativeFade = Vector3.one * RoomFadeShare
            };
            Lay("Room Dust", dust, centre, size);
        }

        private void Lay(string volumeName, LocalVolumetricFogArtistParameters fog, Vector3 centre, Vector3 size)
        {
            fog.size = size;
            var holder = new GameObject(volumeName);
            holder.transform.SetParent(_parent, false);
            holder.transform.position = centre;
            holder.AddComponent<LocalVolumetricFog>().parameters = fog;
        }

        private static Texture3D CreateMask()
        {
            var noise = new TileableNoise(MaskCells, MaskSeed);
            var texels = new Color[MaskTexels * MaskTexels * MaskTexels];
            for (int index = 0; index < texels.Length; index++)
            {
                var point = new Vector3(index % MaskTexels, (index / MaskTexels) % MaskTexels, index / (MaskTexels * MaskTexels));
                float density = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClearBelow, ThickAbove, noise.At(point / MaskTexels)));
                texels[index] = new Color(1f, 1f, 1f, density);
            }

            var mask = new Texture3D(MaskTexels, MaskTexels, MaskTexels, TextureFormat.RGBA32, false) { name = "Mist Mask", wrapMode = TextureWrapMode.Repeat };
            mask.SetPixels(texels);
            mask.Apply(false, true);
            return mask;
        }
    }
}
