using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Intel
{
    /// <summary>Everything is visible except hidden positions, which can be shown again.</summary>
    public sealed class ToggleVisibility : IVisibilityQuery
    {
        private readonly HashSet<Vector3> _hidden = new HashSet<Vector3>();

        public void Hide(Vector3 position)
        {
            _hidden.Add(position);
        }

        public void Show(Vector3 position)
        {
            _hidden.Remove(position);
        }

        public bool IsVisible(Vector3 position)
        {
            return !_hidden.Contains(position);
        }
    }
}
