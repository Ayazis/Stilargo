using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Hud;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>How the start house's rooms are dressed, per kind of room, from <c>RoomDressing.json</c>.</summary>
    public sealed class RoomDressingSettings
    {
        public const float DefaultPassageMetres = 1.5f;
        public const float DefaultLitterPerWallMetre = 0.25f;
        public const string DefaultPaintColor = "#9A978C";

        private readonly Dictionary<string, RoomDressing> _byKind;
        private readonly RoomDressing _plain;

        public RoomDressingSettings(HudColor plainPaint, IEnumerable<RoomDressing> rooms)
        {
            List<RoomDressing> list = (rooms ?? throw new ArgumentNullException(nameof(rooms))).ToList();
            string repeated = list.GroupBy(room => room.RoomKind).FirstOrDefault(group => group.Count() > 1)?.Key;
            if (repeated != null)
            {
                throw new ArgumentException($"Room kind '{repeated}' is dressed twice.", nameof(rooms));
            }

            _byKind = list.ToDictionary(room => room.RoomKind);
            _plain = new RoomDressing(RoomKind.DefaultId, plainPaint);
        }

        /// <summary>Bare rooms with plain paint.</summary>
        public static RoomDressingSettings Bare { get; } =
            new RoomDressingSettings(HudColor.Parse(DefaultPaintColor), Array.Empty<RoomDressing>());

        /// <summary>Free floor kept between solid props, furniture and doorways, so people fit between them.</summary>
        public float PassageMetres { get; private set; } = DefaultPassageMetres;

        public float LitterPerWallMetre { get; private set; } = DefaultLitterPerWallMetre;

        public WindowGlow WindowGlow { get; private set; } = WindowGlow.Default;

        public IEnumerable<RoomDressing> Rooms => _byKind.Values;

        /// <summary>The dressing for a kind of room; a kind that has none stays bare with plain paint.</summary>
        public RoomDressing For(RoomKind kind)
        {
            string id = (kind ?? throw new ArgumentNullException(nameof(kind))).Id;
            return _byKind.TryGetValue(id, out RoomDressing dressing) ? dressing : _plain;
        }

        public RoomDressingSettings WithDensity(float passageMetres, float litterPerWallMetre)
        {
            if (!(passageMetres > 0f) || float.IsInfinity(passageMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(passageMetres), passageMetres, "Must be a positive number.");
            }

            if (!(litterPerWallMetre >= 0f) || float.IsInfinity(litterPerWallMetre))
            {
                throw new ArgumentOutOfRangeException(nameof(litterPerWallMetre), litterPerWallMetre, "Must be zero or more.");
            }

            PassageMetres = passageMetres;
            LitterPerWallMetre = litterPerWallMetre;
            return this;
        }

        public RoomDressingSettings WithWindowGlow(WindowGlow glow)
        {
            WindowGlow = glow ?? throw new ArgumentNullException(nameof(glow));
            return this;
        }
    }
}
