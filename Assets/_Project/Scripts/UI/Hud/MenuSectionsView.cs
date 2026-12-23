using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Draws menu sections: a heading, then sliders and buttons. Every label is refreshed after any change, because a
    /// preset changes several values at once.
    /// </summary>
    internal sealed class MenuSectionsView : VisualElement
    {
        private readonly HudStyle _style;
        private readonly List<(Button Button, GraphicsMenuItem Item)> _buttons = new List<(Button Button, GraphicsMenuItem Item)>();
        private readonly List<(Slider Slider, Label Label, GraphicsMenuSlider Item)> _sliders = new List<(Slider Slider, Label Label, GraphicsMenuSlider Item)>();

        public MenuSectionsView(HudStyle style)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
        }

        /// <summary>Raised after the player clicked a button here.</summary>
        public event Action ItemActivated;

        public void Show(IReadOnlyList<GraphicsMenuSection> sections)
        {
            Clear();
            _buttons.Clear();
            _sliders.Clear();
            foreach (GraphicsMenuSection section in sections)
            {
                AddSection(section);
            }
        }

        public void RefreshLabels()
        {
            foreach ((Button button, GraphicsMenuItem item) in _buttons)
            {
                button.text = item.Label;
            }

            foreach ((Slider slider, Label label, GraphicsMenuSlider item) in _sliders)
            {
                slider.SetValueWithoutNotify(item.Step);
                label.text = item.Label;
            }
        }

        private void AddSection(GraphicsMenuSection section)
        {
            Add(_style.CreateSmallLabel(section.Title));
            foreach (GraphicsMenuSlider slider in section.Sliders)
            {
                AddSlider(slider);
            }

            var items = new VisualElement();
            if (section.AreItemsSideBySide)
            {
                items.style.flexDirection = FlexDirection.Row;
                items.style.flexWrap = Wrap.Wrap;
            }

            foreach (GraphicsMenuItem item in section.Items)
            {
                items.Add(CreateItemButton(item));
            }

            Add(items);
        }

        private Button CreateItemButton(GraphicsMenuItem item)
        {
            Button button = _style.CreateButton(item.Label, () =>
            {
                item.Activate();
                RefreshLabels();
                ItemActivated?.Invoke();
            });
            _buttons.Add((button, item));
            return button;
        }

        // The slider snaps to whole steps; its label sits above it, so the slider keeps the full width of the page.
        private void AddSlider(GraphicsMenuSlider item)
        {
            Label label = _style.CreateLabel(item.Label);
            var slider = new Slider(0, item.StepCount - 1) { value = item.Step };
            slider.RegisterValueChangedCallback(change =>
            {
                int step = Mathf.RoundToInt(change.newValue);
                if (step != item.Step)
                {
                    item.SetStep(step);
                }

                RefreshLabels();
            });
            _style.StyleField(slider);
            _sliders.Add((slider, label, item));
            Add(label);
            Add(slider);
        }
    }
}
