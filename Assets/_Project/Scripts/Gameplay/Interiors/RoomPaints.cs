using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Paints the room faces of wall models in each room's own colour. The models carry one grey paint material per
    /// side; a room's paint is that material tinted.
    /// </summary>
    public sealed class RoomPaints
    {
        public const string FrontSlot = "RoomPaintFront";
        public const string BackSlot = "RoomPaintBack";
        private const string BaseColorProperty = "_BaseColor";

        private readonly RoomDressingSettings _dressing;
        private readonly Dictionary<(Material Paint, HudColor Color), Material> _tinted = new Dictionary<(Material, HudColor), Material>();

        public RoomPaints(RoomDressingSettings dressing)
        {
            _dressing = dressing ?? throw new ArgumentNullException(nameof(dressing));
        }

        /// <summary>Paints a wall model's two sides for the rooms they face; a side without a room is outside and has no paint.</summary>
        public void Paint(GameObject wall, LayoutRoom front, LayoutRoom back)
        {
            foreach (Renderer renderer in wall.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                bool isPainted = false;
                for (int index = 0; index < slots.Length; index++)
                {
                    LayoutRoom room = RoomFor(slots[index], front, back);
                    if (room != null)
                    {
                        slots[index] = Tinted(slots[index], _dressing.For(room.Kind).Paint);
                        isPainted = true;
                    }
                }

                if (isPainted)
                {
                    renderer.sharedMaterials = slots;
                }
            }
        }

        private static LayoutRoom RoomFor(Material slot, LayoutRoom front, LayoutRoom back)
        {
            if (slot == null)
            {
                return null;
            }

            return slot.name == FrontSlot ? front : slot.name == BackSlot ? back : null;
        }

        private Material Tinted(Material paint, HudColor color)
        {
            if (!_tinted.TryGetValue((paint, color), out Material tinted))
            {
                tinted = new Material(paint) { name = $"{paint.name} (room)" };
                tinted.SetColor(BaseColorProperty, new Color(color.R, color.G, color.B, color.A));
                _tinted.Add((paint, color), tinted);
            }

            return tinted;
        }
    }
}
