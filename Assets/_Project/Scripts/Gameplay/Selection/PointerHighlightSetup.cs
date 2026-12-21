using System;
using Stilargo.Core.Input;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Interiors;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>Everything a <see cref="PointerHighlighter"/> needs from the composition root.</summary>
    public sealed class PointerHighlightSetup
    {
        public PointerHighlightSetup(IPlayerInput input, SelectionController controller, BuildingSelection buildings)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            Input = input ?? throw new ArgumentNullException(nameof(input));
            Controller = controller;
            Buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
        }

        public IPlayerInput Input { get; }

        public SelectionController Controller { get; }

        public BuildingSelection Buildings { get; }

        /// <summary>Finds what is under the pointer; null until <see cref="WithLook"/> is called.</summary>
        public HoverPicker Picker { get; private set; }

        /// <summary>Outline and flash numbers; null until <see cref="WithLook"/> is called.</summary>
        public HighlightSettings Settings { get; private set; }

        /// <summary>The highlight shader; null until <see cref="WithLook"/> is called.</summary>
        public Shader Shader { get; private set; }

        /// <summary>The start house's doors and containers; null in a match without the opening.</summary>
        public HouseInteractions Interactions { get; private set; }

        public bool IsComplete => Picker != null && Settings != null && Shader != null;

        public PointerHighlightSetup WithInteractions(HouseInteractions interactions)
        {
            Interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            return this;
        }

        public PointerHighlightSetup WithLook(HoverPicker picker, HighlightSettings settings, Shader shader)
        {
            if (shader == null)
            {
                throw new ArgumentNullException(nameof(shader));
            }

            Picker = picker ?? throw new ArgumentNullException(nameof(picker));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Shader = shader;
            return this;
        }
    }
}
