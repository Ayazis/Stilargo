using System;
using UnityEngine;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>
    /// Words the current formation for the HUD, which shows it while a group is selected.
    /// </summary>
    public sealed class FormationLabelView : MonoBehaviour
    {
        private const string LabelFormat = "Formation: {0} (F to switch)";

        private MoveOrderController _controller;

        public string Text => _controller == null ? string.Empty : string.Format(LabelFormat, _controller.CurrentFormationName);

        public void Construct(MoveOrderController controller)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            _controller = controller;
        }
    }
}
