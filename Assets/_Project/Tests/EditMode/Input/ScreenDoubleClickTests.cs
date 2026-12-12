using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Input;

namespace Stilargo.Tests.EditMode.Input
{
    public sealed class ScreenDoubleClickTests
    {
        private static readonly Vector2 Spot = new Vector2(100f, 100f);

        private ScreenDoubleClick _doubleClick;

        [SetUp]
        public void SetUp()
        {
            _doubleClick = new ScreenDoubleClick(0.4f, 20f);
        }

        [Test]
        public void Register_SecondClickNearAndSoon_IsDouble()
        {
            Assert.IsFalse(_doubleClick.Register(Spot, 1f));

            Assert.IsTrue(_doubleClick.Register(Spot + new Vector2(10f, 0f), 1.3f));
        }

        [Test]
        public void Register_SecondClickTooLate_IsSingle()
        {
            _doubleClick.Register(Spot, 1f);

            Assert.IsFalse(_doubleClick.Register(Spot, 1.5f));
        }

        [Test]
        public void Register_SecondClickElsewhere_IsSingle()
        {
            _doubleClick.Register(Spot, 1f);

            Assert.IsFalse(_doubleClick.Register(Spot + new Vector2(30f, 0f), 1.1f));
        }

        [Test]
        public void Register_ThirdClick_StartsOver()
        {
            _doubleClick.Register(Spot, 1f);
            _doubleClick.Register(Spot, 1.1f);

            Assert.IsFalse(_doubleClick.Register(Spot, 1.2f));
        }
    }
}
