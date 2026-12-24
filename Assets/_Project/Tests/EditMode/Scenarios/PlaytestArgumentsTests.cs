using System;
using NUnit.Framework;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class PlaytestArgumentsTests
    {
        [Test]
        public void WithoutTheFlagTheGameIsThePlayers()
        {
            Assert.IsFalse(PlaytestArguments.Parse(new[] { "Stilargo.exe", "-photoTour", "out" }).IsRequested);
        }

        [Test]
        public void SpeedAndDamageAreOptional()
        {
            PlaytestSettings plain = PlaytestArguments.Parse(new[] { "Stilargo.exe", "-playtest", "out" });
            Assert.IsTrue(plain.IsRequested);
            Assert.AreEqual(PlaytestSettings.DefaultSpeed, plain.Speed);

            PlaytestSettings tuned = PlaytestArguments.Parse(new[] { "Stilargo.exe", "-playtest", "out", "-playtestSpeed", "2.5", "-playtestDamage", "1" });
            Assert.AreEqual((2.5f, 1f), (tuned.Speed, tuned.DamageShare));
        }

        [Test]
        public void AFlagWithoutItsValueIsRefused()
        {
            Assert.Throws<InvalidOperationException>(() => PlaytestArguments.Parse(new[] { "-playtest" }));
            Assert.Throws<InvalidOperationException>(() => PlaytestArguments.Parse(new[] { "-playtest", "out", "-playtestSpeed", "fast" }));
        }
    }
}
