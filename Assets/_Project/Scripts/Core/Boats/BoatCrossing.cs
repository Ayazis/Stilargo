using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Boats
{
    /// <summary>
    /// Soldiers taking the boat. Sent to it, they walk to the landing on their own bank and get in once everyone sent from
    /// there has arrived. Any other order before that leaves a soldier behind.
    /// </summary>
    public sealed class BoatCrossing
    {
        private const float NearPlaceMetres = 1.5f;

        // Someone in the way can keep a soldier from the exact spot for good; this close is close enough to get in.
        private const float AtPlaceMetres = 0.6f;

        private readonly IBoat _boat;
        private readonly Dictionary<ISelectable, (CanalBank Bank, int Place, int OrdersGiven)> _onTheirWay = new Dictionary<ISelectable, (CanalBank, int, int)>();
        private readonly Dictionary<ISelectable, (CanalBank From, int Place, int OrdersGiven)> _crossing = new Dictionary<ISelectable, (CanalBank, int, int)>();

        public BoatCrossing(IBoat boat)
        {
            _boat = boat ?? throw new ArgumentNullException(nameof(boat));
        }

        public IBoat Boat => _boat;

        public void Board(IEnumerable<ISelectable> units)
        {
            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            foreach (ISelectable unit in units.Where(unit => !IsCrossing(unit)).ToList())
            {
                bool isHurrying = unit.Orders.IsJogging;
                CanalBank bank = _boat.BankOf(unit.Position);
                _onTheirWay.Remove(unit);
                int place = FreePlaceOn(bank);
                unit.Orders.MoveTo(_boat.WaitingPlace(bank, place));
                if (isHurrying)
                {
                    unit.Orders.Jog();
                }

                _onTheirWay[unit] = (bank, place, unit.Orders.OrdersGiven);
            }
        }

        /// <summary>True from getting in, or waiting for the boat to come over, until the soldier is past the middle.</summary>
        public bool IsCrossing(ISelectable unit)
        {
            return _crossing.TryGetValue(unit, out (CanalBank From, int Place, int OrdersGiven) trip)
                && unit.Orders.OrdersGiven == trip.OrdersGiven && !unit.Orders.IsIdle
                && _boat.BankOf(unit.Position) == trip.From;
        }

        /// <summary>Lets those who reached the landing get in; call every frame.</summary>
        public void Tick()
        {
            foreach (ISelectable unit in _onTheirWay.Keys.Where(unit => unit.Orders.OrdersGiven != _onTheirWay[unit].OrdersGiven).ToList())
            {
                _onTheirWay.Remove(unit);
            }

            foreach (IGrouping<CanalBank, ISelectable> party in _onTheirWay.Keys.GroupBy(unit => _onTheirWay[unit].Bank).ToList())
            {
                if (party.All(unit => unit.Orders.IsIdle || IsWithin(AtPlaceMetres, unit, _boat.WaitingPlace(party.Key, _onTheirWay[unit].Place))))
                {
                    SetOut(party.ToList(), party.Key);
                }
            }
        }

        private void SetOut(IReadOnlyList<ISelectable> party, CanalBank from)
        {
            CanalBank across = from == CanalBank.North ? CanalBank.South : CanalBank.North;
            foreach (ISelectable unit in party)
            {
                int place = _onTheirWay[unit].Place;
                _onTheirWay.Remove(unit);
                if (!IsWithin(NearPlaceMetres, unit, _boat.WaitingPlace(from, place)))
                {
                    continue;
                }

                // The way has to be open before the order, or there is no path over the water.
                _crossing[unit] = (from, place, unit.Orders.OrdersGiven + 1);
                _boat.OpenFor(() => IsCrossing(unit));
                unit.Orders.MoveTo(_boat.WaitingPlace(across, place));
            }
        }

        // Soldiers sent one by one gather at the same landing too.
        private int FreePlaceOn(CanalBank bank)
        {
            var taken = new HashSet<int>(_onTheirWay.Where(sent => sent.Value.Bank == bank).Select(sent => sent.Value.Place)
                .Concat(_crossing.Where(trip => trip.Value.From == bank && IsCrossing(trip.Key)).Select(trip => trip.Value.Place)));
            return Enumerable.Range(0, taken.Count + 1).First(place => !taken.Contains(place));
        }

        private static bool IsWithin(float metres, ISelectable unit, Vector3 place)
        {
            return new Vector2(unit.Position.X - place.X, unit.Position.Z - place.Z).Length() <= metres;
        }
    }
}
