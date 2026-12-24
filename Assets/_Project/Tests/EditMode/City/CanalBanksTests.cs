using System;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class CanalBanksTests
    {
        private static readonly Canal Canal = new Canal(Row(10, 4), 8, 16, Array.Empty<int>(), 1);

        [Test]
        public void AreOnSameBank_OnlyWhenBothLieWhollyOnOneSide()
        {
            Assert.IsTrue(Canal.AreOnSameBank(Row(16, 4), Row(30, 4)));
            Assert.IsTrue(Canal.AreOnSameBank(Row(0, 8), Row(2, 4)));
            Assert.IsFalse(Canal.AreOnSameBank(Row(0, 8), Row(16, 4)));
            Assert.IsFalse(Canal.AreOnSameBank(Row(14, 6), Row(16, 4)), "Partly on the quay.");
            Assert.IsFalse(Canal.AreOnSameBank(Row(10, 4), Row(10, 4)), "On the canal itself.");
        }

        private static GridRect Row(int y, int height)
        {
            return new GridRect(new GridPosition(0, y), 20, height);
        }
    }
}
