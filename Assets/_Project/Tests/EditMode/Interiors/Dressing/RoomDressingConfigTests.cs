using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Interiors.Dressing
{
    public sealed class RoomDressingConfigTests
    {
        private static RoomDressingSettings Parse(string json)
        {
            return JsonUtility.FromJson<RoomDressingConfig>(json).ToSettings();
        }

        [Test]
        public void ShippedFile_DressesOnlyRoomKindsThatExist()
        {
            InteriorSettings interiors = InteriorsConfig.Load().ToSettings();

            foreach (RoomDressing room in RoomDressingConfig.Load().Rooms)
            {
                Assert.AreEqual(room.RoomKind, interiors.KindOf(room.RoomKind).Id);
            }
        }

        [Test]
        public void ShippedFile_LivingRoomHasAStove()
        {
            RoomDressing living = RoomDressingConfig.Load().For(new RoomKind("LivingRoom", "Living room"));

            Assert.IsTrue(living.Props.Any(prop => prop.Id == "Stove" && prop.IsSolid));
        }

        [Test]
        public void For_KindWithoutDressing_IsBare()
        {
            RoomDressing room = Parse("{}").For(new RoomKind("Attic", "Attic"));

            Assert.IsEmpty(room.Props);
            Assert.IsEmpty(room.Litter);
        }

        [TestCase("{ \"rooms\": [ { \"kind\": \"Hall\", \"props\": [\"Nothing\"] } ] }")]
        [TestCase("{ \"litter\": [\"Nothing\"] }")]
        [TestCase("{ \"rooms\": [ { \"kind\": \"Hall\" }, { \"kind\": \"Hall\" } ] }")]
        [TestCase("{ \"props\": [ { \"id\": \"Stove\", \"widthMetres\": 0, \"depthMetres\": 1, \"heightMetres\": 1 } ] }")]
        [TestCase("{ \"props\": [ { \"id\": \"Stove\", \"widthMetres\": 1, \"depthMetres\": 1, \"heightMetres\": 1, \"place\": \"Ceiling\" } ] }")]
        [TestCase("{ \"passageMetres\": 0 }")]
        [TestCase("{ \"litterPerWallMetre\": -1 }")]
        [TestCase("{ \"windowGlowNits\": -1 }")]
        public void ToSettings_InvalidValue_NamesTheFile(string json)
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Parse(json));

            StringAssert.Contains(RoomDressingConfig.FileName, exception.Message);
        }
    }
}
