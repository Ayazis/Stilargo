using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Interiors;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class HouseInteractionsTests
    {
        private static readonly Ray Ahead = new Ray(Vector3.zero, Vector3.forward);

        private FakeInteraction _near;
        private FakeInteraction _far;
        private HouseInteractions _interactions;

        [SetUp]
        public void SetUp()
        {
            _near = new FakeInteraction();
            _far = new FakeInteraction();
            _interactions = new HouseInteractions(new[] { SpotAt(_far, 10f), SpotAt(_near, 5f) }, 0.1f);
        }

        [Test]
        public void TheNearestAvailableThingIsHoveredAndClicked()
        {
            Assert.IsTrue(_interactions.Hover(Ahead));
            Assert.AreSame(_near, _interactions.Hovered.Interaction);
            Assert.IsTrue(_interactions.TryHandleClick(Ahead));
            Assert.AreEqual(1, _near.Clicks);

            _near.IsAvailable = false;
            _interactions.TryHandleClick(Ahead);
            Assert.AreEqual(1, _far.Clicks);
        }

        [Test]
        public void AClickOnSomethingUnusableIsStillUsedUp()
        {
            _near.CanClick = false;
            Assert.IsTrue(_interactions.TryHandleClick(Ahead));
            Assert.AreEqual(0, _near.Clicks);
        }

        [Test]
        public void ClicksBesideEverythingAreLeftAlone()
        {
            var aside = new Ray(Vector3.zero, Vector3.right);
            Assert.IsFalse(_interactions.Hover(aside));
            Assert.IsFalse(_interactions.TryHandleClick(aside));
            Assert.IsFalse(_interactions.TryHandle(Ahead, Enumerable.Empty<ISelectable>().ToList()));
        }

        private static InteractionSpot SpotAt(IHouseInteraction interaction, float distance)
        {
            return InteractionSpot.InBox(interaction, new Bounds(Vector3.forward * distance, Vector3.one));
        }

        private sealed class FakeInteraction : IHouseInteraction
        {
            public int Clicks { get; private set; }

            public bool IsAvailable { get; set; } = true;

            public bool CanClick { get; set; } = true;

            public string ClickText => string.Empty;

            public bool CanRightClick => false;

            public string DetailText => string.Empty;

            public System.Numerics.Vector3 NoiseOrigin => default;

            public float NoiseMetres => 0f;

            public void Click()
            {
                Clicks++;
            }

            public bool TryRightClick()
            {
                return false;
            }
        }
    }
}
