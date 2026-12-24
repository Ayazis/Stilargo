using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>The windows of the walkable houses that mutants can climb in through.</summary>
    public sealed class HouseWindows
    {
        private readonly Dictionary<InteriorLayout, List<HouseWindow>> _byHouse = new Dictionary<InteriorLayout, List<HouseWindow>>();

        /// <summary>Any window's happenings, for sounds that don't care which window it was.</summary>
        public event Action<HouseWindow, DoorHappening> Happened;

        public IEnumerable<HouseWindow> All => _byHouse.Values.SelectMany(windows => windows);

        public IReadOnlyList<HouseWindow> Of(InteriorLayout house)
        {
            return _byHouse.TryGetValue(house, out List<HouseWindow> windows) ? windows : (IReadOnlyList<HouseWindow>)Array.Empty<HouseWindow>();
        }

        public void Add(InteriorLayout house, HouseWindow window)
        {
            if (house == null || window == null)
            {
                throw new ArgumentNullException(house == null ? nameof(house) : nameof(window));
            }

            if (!_byHouse.TryGetValue(house, out List<HouseWindow> windows))
            {
                windows = new List<HouseWindow>();
                _byHouse.Add(house, windows);
            }

            windows.Add(window);
            window.Happened += (source, happening) => Happened?.Invoke(source, happening);
        }
    }
}
