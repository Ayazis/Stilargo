using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class PhotoModeTests
    {
        private const float TabSeconds = 2f;

        private PhotoMode _photoMode;

        [SetUp]
        public void SetUp()
        {
            _photoMode = new PhotoMode(TabSeconds);
        }

        [Test]
        public void NewPhotoMode_IsOffWithTheMenuUnfolded()
        {
            Assert.IsFalse(_photoMode.IsActive);
            Assert.IsTrue(_photoMode.IsMenuUnfolded);
        }

        [Test]
        public void Toggle_EntersAndLeaves_AndSaysSoEachTime()
        {
            var reported = new List<bool>();
            _photoMode.ActiveChanged += reported.Add;

            _photoMode.Toggle();
            _photoMode.Toggle();

            CollectionAssert.AreEqual(new[] { true, false }, reported);
        }

        [Test]
        public void Leave_WhenOff_SaysNothing()
        {
            int reports = 0;
            _photoMode.ActiveChanged += isActive => reports++;

            _photoMode.Leave();

            Assert.AreEqual(0, reports);
        }

        [Test]
        public void FoldedMenu_StaysFoldedOnTheNextVisit()
        {
            _photoMode.Enter();
            _photoMode.ToggleMenu();
            _photoMode.Leave();
            _photoMode.Enter();

            Assert.IsFalse(_photoMode.IsMenuUnfolded);
        }

        [Test]
        public void UnfoldedMenu_ShowsNoTab()
        {
            _photoMode.Enter();

            Assert.IsFalse(_photoMode.IsTabShown);
        }

        [Test]
        public void Tab_LeavesOnceThePointerRests_AndComesBackWhenItMoves()
        {
            _photoMode.Enter();
            _photoMode.ToggleMenu();
            Assert.IsTrue(_photoMode.IsTabShown);

            _photoMode.Tick(TabSeconds);
            Assert.IsFalse(_photoMode.IsTabShown);

            _photoMode.WakeTab();
            Assert.IsTrue(_photoMode.IsTabShown);
        }

        [Test]
        public void Tab_WithNoIdleTime_Stays()
        {
            var photoMode = new PhotoMode(0f);
            photoMode.Enter();
            photoMode.ToggleMenu();

            photoMode.Tick(1000f);

            Assert.IsTrue(photoMode.IsTabShown);
        }

        [Test]
        public void NegativeIdleTime_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PhotoMode(-1f));
        }
    }
}
