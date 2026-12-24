using NUnit.Framework;
using Stilargo.Gameplay.Interiors;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class StartHousePartsTests
    {
        private GameObject _root;
        private StartHouseParts _parts;

        [SetUp]
        public void BuildTwoFloors()
        {
            _root = new GameObject("Start house parts test");
            _parts = new StartHouseParts(2, _root.transform);
        }

        [TearDown]
        public void DestroyHouse()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void ShowUpTo_HiddenFloor_SwitchesOffItsStains()
        {
            DecalProjector lower = Stain(0);
            DecalProjector upper = Stain(1);

            _parts.ShowUpTo(0);
            Assert.IsTrue(lower.enabled);
            Assert.IsFalse(upper.enabled);

            _parts.ShowUpTo(_parts.FloorCount);
            Assert.IsTrue(upper.enabled);
        }

        [Test]
        public void ShowUpTo_LightsShineOnlyOnTheViewedFloor()
        {
            Light lower = WindowLight(0);
            Light upper = WindowLight(1);

            _parts.ShowUpTo(1);
            Assert.IsFalse(lower.enabled);
            Assert.IsTrue(upper.enabled);

            _parts.ShowUpTo(_parts.FloorCount);
            Assert.IsFalse(lower.enabled);
            Assert.IsFalse(upper.enabled);
        }

        [Test]
        public void DimLights_IsAShareOfTheFirstBrightness()
        {
            Light light = WindowLight(0);
            float full = light.intensity;

            _parts.DimLights(0.5f);
            _parts.DimLights(0.5f);
            Assert.AreEqual(full * 0.5f, light.intensity, 0.001f);

            _parts.DimLights(1f);
            Assert.AreEqual(full, light.intensity, 0.001f);
        }

        private DecalProjector Stain(int floor)
        {
            GameObject stain = Child("Stain");
            _parts.Add(floor, stain);
            return stain.AddComponent<DecalProjector>();
        }

        private Light WindowLight(int floor)
        {
            var light = Child("Light").AddComponent<Light>();
            _parts.AddLight(floor, light);
            return light;
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform);
            return child;
        }
    }
}
