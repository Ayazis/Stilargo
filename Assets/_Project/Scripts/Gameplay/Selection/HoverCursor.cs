using System;
using Stilargo.Core.Selection;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>Swaps the mouse cursor for what the pointer is over; the system arrow comes back over nothing.</summary>
    public sealed class HoverCursor : IDisposable
    {
        private readonly Texture2D _select;
        private readonly Texture2D _attack;
        private HoverKind _shown = HoverKind.None;

        public HoverCursor()
        {
            _select = CursorArt.SelectCursor();
            _attack = CursorArt.AttackCursor();
        }

        public void Show(HoverKind kind)
        {
            if (kind == _shown)
            {
                return;
            }

            _shown = kind;
            Cursor.SetCursor(TextureFor(kind), CursorArt.Hotspot, CursorMode.Auto);
        }

        public void Dispose()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            UnityEngine.Object.Destroy(_select);
            UnityEngine.Object.Destroy(_attack);
        }

        private Texture2D TextureFor(HoverKind kind)
        {
            switch (kind)
            {
                case HoverKind.Enemy:
                    return _attack;
                case HoverKind.OwnUnit:
                case HoverKind.Building:
                case HoverKind.Interaction:
                    return _select;
                default:
                    return null;
            }
        }
    }
}
