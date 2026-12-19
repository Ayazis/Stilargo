using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Sets the doors into every look they have, for a photo tour: outside doors barricaded, half battered, damaged
    /// and broken in turn; inside doors open, shut, damaged and broken in turn.
    /// </summary>
    public static class DoorShowcase
    {
        private const float HalfShare = 0.5f;
        private const float DamagedHealthShare = 0.25f;

        private static readonly Action<Door>[] OutsideLooks = { Barricaded, HalfBarricaded, Damaged, Broken };
        private static readonly Action<Door>[] InsideLooks = { Open, Shut, Damaged, Broken };

        /// <summary>Applies the looks and returns one line per door naming it, so a tour can aim at it.</summary>
        public static IReadOnlyList<string> Apply(HouseDoors doors)
        {
            if (doors == null)
            {
                throw new ArgumentNullException(nameof(doors));
            }

            var lines = new List<string>();
            Show(doors.All.Where(door => door.IsOutside).ToList(), OutsideLooks, lines);
            Show(doors.All.Where(door => !door.IsOutside).ToList(), InsideLooks, lines);
            return lines;
        }

        private static void Show(IReadOnlyList<Door> doors, Action<Door>[] looks, List<string> lines)
        {
            for (int index = 0; index < doors.Count; index++)
            {
                Action<Door> look = looks[index % looks.Length];
                look(doors[index]);
                Door door = doors[index];
                lines.Add($"{(door.IsOutside ? "Outside" : "Inside")} door on floor {door.Floor} at x {door.Spot.Centre.X:0.00}, z {door.Spot.Centre.Z:0.00}: {look.Method.Name}");
            }
        }

        private static void Open(Door door)
        {
            door.TryOpen();
        }

        private static void Shut(Door door)
        {
            door.TryClose();
        }

        private static void Damaged(Door door)
        {
            door.TryClose();
            door.Bash(door.Health * (1f - DamagedHealthShare));
        }

        private static void Broken(Door door)
        {
            door.TryClose();
            door.Bash(door.Health);
        }

        private static void Barricaded(Door door)
        {
            door.TryClose();
            door.Barricade();
        }

        private static void HalfBarricaded(Door door)
        {
            Barricaded(door);
            door.Bash(door.BarricadeHealth * HalfShare);
        }
    }
}
