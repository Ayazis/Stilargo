using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Boats;
using Stilargo.Core.City.CanalTown;

namespace Stilargo.Tests.EditMode.Boats
{
    /// <summary>A boat over a canal along the X axis, moored on the north bank.</summary>
    public sealed class FakeBoat : IBoat
    {
        public static readonly Vector3 NorthLanding = new Vector3(0f, 0f, 10f);
        public static readonly Vector3 SouthLanding = new Vector3(0f, 0f, -10f);

        private readonly List<Func<bool>> _expected = new List<Func<bool>>();

        public Vector3 Place => Landing(Mooring);

        public bool IsSailing { get; set; }

        public CanalBank Mooring { get; set; } = CanalBank.North;

        public int ExpectedCount => _expected.Count(isComing => isComing());

        public CanalBank BankOf(Vector3 point)
        {
            return point.Z > 0f ? CanalBank.North : CanalBank.South;
        }

        public Vector3 Landing(CanalBank bank)
        {
            return bank == CanalBank.North ? NorthLanding : SouthLanding;
        }

        public Vector3 WaitingPlace(CanalBank bank, int number)
        {
            return Landing(bank) + new Vector3(number, 0f, 0f);
        }

        public void OpenFor(Func<bool> isComing)
        {
            _expected.Add(isComing);
        }
    }
}
