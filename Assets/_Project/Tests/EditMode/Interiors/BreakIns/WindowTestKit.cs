using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    /// <summary>Windows in the south wall of the house of <see cref="Doors.DoorTestKit"/>, which lies north of z 0.</summary>
    public static class WindowTestKit
    {
        public static DoorSettings Doors()
        {
            return new DoorSettings().WithStrength(40f, 100f).WithBashing(10f, 1.6f).WithBashDelay(0f).WithBarricadesBreaking(true)
                .WithBarricading(2, 8f, 4f).WithUse(1.5f, 3f, 0.5f);
        }

        public static HouseWindow Window(float east, WindowSettings settings, DoorSettings doors)
        {
            var opening = new WallPiece(new WallLine(new GridPosition((int)east, 0), 1, WallAxis.AlongX), WallPieceKind.Window).Exterior(Facing.South);
            return new HouseWindow(opening, new DoorSpot(new Vector3(east + 0.5f, 0f, 0f), -Vector3.UnitZ), settings, doors);
        }

        public static HouseWindow Window(float east = 5f)
        {
            return Window(east, new WindowSettings().WithStrength(20f, 60f), Doors());
        }
    }
}
