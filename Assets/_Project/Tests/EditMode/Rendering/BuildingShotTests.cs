using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class BuildingShotTests
    {
        private const float CellSize = 4f;

        // A 6 x 3 grid: road along the bottom row, one house above it facing south onto the road.
        private static CityLayout Street()
        {
            var grid = new CityGrid(6, 3, CellSize);
            for (int x = 0; x < 6; x++)
            {
                grid.MarkRoad(new GridPosition(x, 0));
            }

            var house = new Plot(new GridRect(new GridPosition(1, 1), 3, 2), 2).Styled(HouseStyle.Row, Facing.South);
            return new CityLayout(grid, new List<GridRect>(), new List<Plot> { house });
        }

        [Test]
        public void Front_LooksNorthAtTheMiddleOfTheSouthFront()
        {
            PhotoPose pose = new BuildingShot("front", 0, PhotoSubject.Front).WithCamera(10f, 30f).PoseIn(Street());

            Assert.AreEqual(2.5f * CellSize, pose.FocusEastMetres, 0.001f);
            Assert.AreEqual(CellSize, pose.FocusNorthMetres, 0.001f);
            Assert.AreEqual(0f, pose.YawDegrees, 0.001f);
            Assert.AreEqual(10f, pose.HeightMetres);
            Assert.AreEqual(30f, pose.PitchDegrees);
        }

        [Test]
        public void Roof_FocusesOnThePlotCentre()
        {
            PhotoPose pose = new BuildingShot("roof", 0, PhotoSubject.Roof).PoseIn(Street());

            Assert.AreEqual(2.5f * CellSize, pose.FocusEastMetres, 0.001f);
            Assert.AreEqual(2f * CellSize, pose.FocusNorthMetres, 0.001f);
        }

        [Test]
        public void Front_AimsHalfwayUpTheWallAndRoof_AtItsTop()
        {
            PhotoPose front = new BuildingShot("front", 0, PhotoSubject.Front).PoseIn(Street());
            PhotoPose roof = new BuildingShot("roof", 0, PhotoSubject.Roof).PoseIn(Street());

            Assert.Greater(front.FocusHeightMetres, 0f);
            Assert.AreEqual(2f * front.FocusHeightMetres, roof.FocusHeightMetres, 0.001f);
        }

        [Test]
        public void YawOffset_SwingsTheCameraAroundTheFront()
        {
            PhotoPose pose = new BuildingShot("angled", 0, PhotoSubject.Front).WithYawOffset(-60f).PoseIn(Street());

            Assert.AreEqual(300f, pose.YawDegrees, 0.001f);
        }

        [Test]
        public void IndexPastTheLastBuilding_FailsWithTheCount()
        {
            var shot = new BuildingShot("missing", 3, PhotoSubject.Front);

            var error = Assert.Throws<InvalidOperationException>(() => shot.PoseIn(Street()));
            StringAssert.Contains("has 1", error.Message);
        }

        [Test]
        public void TourEntryWithBuildingIndex_BecomesABuildingShot()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>(
                "{ \"isHudHidden\": true, \"poses\": [ { \"name\": \"a\", \"buildingIndex\": 0, \"subject\": \"roof\", \"heightMetres\": 12, \"pitchDegrees\": 60 } ] }");

            PhotoTourSettings settings = config.ToSettings("Shots");

            Assert.IsTrue(settings.IsHudHidden);
            PhotoPose pose = settings.Shots[0].PoseIn(Street());
            Assert.AreEqual(2f * CellSize, pose.FocusNorthMetres, 0.001f);
            Assert.AreEqual(12f, pose.HeightMetres);
        }

        [Test]
        public void TourEntryWithUnknownSubject_IsRejected()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>("{ \"poses\": [ { \"name\": \"a\", \"buildingIndex\": 0, \"subject\": \"chimney\" } ] }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings("Shots"));
        }
    }
}
