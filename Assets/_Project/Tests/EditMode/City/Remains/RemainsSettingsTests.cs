using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City.Remains;
using Stilargo.Gameplay.City.Remains;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.City.Remains
{
    public sealed class RemainsSettingsTests
    {
        [Test]
        public void ShippedFile_NamesOnlyModelsOfTheCatalogue()
        {
            RemainsCatalogue catalogue = RemainsCatalogue.Load();

            foreach (string model in RemainsConfig.Load().Groups.SelectMany(group => group.Models))
            {
                Assert.IsNotNull(catalogue.Find(model).Prefab, model);
            }
        }

        [Test]
        public void UnknownPlace_Throws()
        {
            var config = JsonUtility.FromJson<RemainsConfig>("{ \"groups\": [ { \"name\": \"a\", \"place\": \"Moon\", \"models\": [\"b\"] } ] }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }

        [Test]
        public void GroupWithoutModels_Throws()
        {
            Assert.Throws<ArgumentException>(() => new RemainsGroup("empty", RemainsPlace.OpenGround, Array.Empty<string>()));
        }

        [Test]
        public void SameNameTwice_Throws()
        {
            var group = new RemainsGroup("twice", RemainsPlace.OpenGround, new[] { "a" });

            Assert.Throws<ArgumentException>(() => new RemainsSettings().WithGroups(new[] { group, group }));
        }
    }
}
