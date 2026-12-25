using System.Linq;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.Fog;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>The fog drawn on the graphics card: it may never show more than the cells say.</summary>
    public sealed class SoftFogMapTests
    {
        private const int Cells = 32;
        private const float CellMetres = 0.5f;
        private const float EdgeSoftnessMetres = 1.5f;
        private const float Tolerance = 0.01f;

        private static readonly Color32 Unseen = new Color32(5, 5, 6, 255);
        private static readonly Color32 Visible = new Color32(8, 8, 12, 0);

        private Material _screen;
        private SoftFogMap _map;

        [SetUp]
        public void CreateMap()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics card.");
            }

            _screen = HdrpMaterials.CreateFogOfWarScreen();
            _screen.SetFloat("_EdgeSoftnessMetres", EdgeSoftnessMetres);
            _screen.SetVector("_FogMapWorldSize", new Vector4(Cells * CellMetres, Cells * CellMetres, 0f, 0f));
            _map = new SoftFogMap(_screen, new Vector2Int(Cells, Cells));
        }

        [TearDown]
        public void DestroyMap()
        {
            if (_map != null)
            {
                _map.Dispose();
                Object.DestroyImmediate(_screen);
            }
        }

        [Test]
        public void UnseenMap_IsFullyDark()
        {
            _map.Show(Enumerable.Repeat(Unseen, Cells * Cells).ToArray());

            Assert.That(DarknessAlongRow("_FogMap"), Is.All.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void EdgeBetweenSeenAndUnseen_IsSoftInTheMiddleAndCleanBeyondTheSoftness()
        {
            _map.Show(WestHalfVisible());

            float[] darkness = DarknessAlongRow("_FogMap");
            int middle = darkness.Length / 2;
            int softTexels = Mathf.CeilToInt((EdgeSoftnessMetres + CellMetres) / CellMetres * (darkness.Length / (float)Cells));
            Assert.AreEqual(0f, darkness[middle - softTexels], Tolerance);
            Assert.AreEqual(1f, darkness[middle + softTexels], Tolerance);
            Assert.AreEqual(0.5f, (darkness[middle - 1] + darkness[middle]) * 0.5f, 0.05f);
            Assert.That(darkness, Is.Ordered);
        }

        [Test]
        public void NewState_KeepsTheOneBeforeToFadeFrom()
        {
            _map.Show(Enumerable.Repeat(Unseen, Cells * Cells).ToArray());
            _map.Show(Enumerable.Repeat(Visible, Cells * Cells).ToArray());

            Assert.That(DarknessAlongRow("_FogMap"), Is.All.EqualTo(0f).Within(Tolerance));
            Assert.That(DarknessAlongRow("_PreviousFogMap"), Is.All.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void SouthRow_StaysSouth()
        {
            Color32[] cells = Enumerable.Repeat(Unseen, Cells * Cells).ToArray();
            for (int i = 0; i < Cells * (Cells / 2); i++)
            {
                cells[i] = Visible;
            }

            _map.Show(cells);

            Assert.AreEqual(0f, DarknessAlongRow("_FogMap", 0.1f)[0], Tolerance);
            Assert.AreEqual(1f, DarknessAlongRow("_FogMap", 0.9f)[0], Tolerance);
        }

        private static Color32[] WestHalfVisible()
        {
            return Enumerable.Range(0, Cells * Cells).Select(cell => cell % Cells < Cells / 2 ? Visible : Unseen).ToArray();
        }

        private float[] DarknessAlongRow(string map, float northShare = 0.5f)
        {
            var target = (RenderTexture)_screen.GetTexture(map);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGBAFloat, false, true);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            float[] row = picture.GetPixels(0, Mathf.FloorToInt(northShare * target.height), target.width, 1).Select(pixel => pixel.a).ToArray();
            Object.DestroyImmediate(picture);
            return row;
        }
    }
}
