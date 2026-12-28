using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// An important find in the middle of the screen: its picture, what it is and what to do with it.
    /// While open it stops game time and its backdrop swallows clicks, so the player can read in peace.
    /// </summary>
    internal sealed class ImportantFindPopup : VisualElement
    {
        private const float SectionGapPixels = 12f;
        private const float StepNumberWidthPixels = 24f;

        private readonly HudStyle _style;
        private readonly TimeFreeze _freeze = new TimeFreeze();

        public ImportantFindPopup(HudStyle style, ImportantFindNotice notice)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            if (notice == null)
            {
                throw new ArgumentNullException(nameof(notice));
            }

            StyleBackdrop();
            VisualElement panel = _style.CreatePanel();
            panel.style.width = _style.Settings.WeaponPopupWidthPixels;
            HudStyle.SetPadding(panel, SectionGapPixels);
            panel.Add(CreateIntroduction(notice));
            panel.Add(CreateSteps(notice));
            Button dismiss = _style.CreateButton(ImportantFindNotice.DismissLabel, notice.Dismiss);
            dismiss.style.marginTop = SectionGapPixels;
            dismiss.style.marginRight = 0f;
            panel.Add(dismiss);
            Add(panel);
            notice.OpenChanged += OnOpenChanged;
            HudStyle.SetVisible(this, notice.IsOpen);
        }

        private void StyleBackdrop()
        {
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = HudStyle.ToColor(_style.Settings.Palette.Backdrop);
        }

        private VisualElement CreateIntroduction(ImportantFindNotice notice)
        {
            VisualElement row = HudStyle.CreateRow();
            row.Add(CreatePicture(PictureOf(notice.Kind)));
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.style.flexGrow = 1f;
            text.style.flexBasis = 0f;
            text.style.marginLeft = SectionGapPixels;
            text.style.justifyContent = Justify.Center;
            text.Add(_style.CreateResultLabel(notice.Title));
            text.Add(_style.CreateLabel(notice.Description));
            row.Add(text);
            return row;
        }

        private static WeaponPicture PictureOf(ImportantFind kind)
        {
            return kind == ImportantFind.Medicine ? WeaponPicture.Medicine : WeaponPicture.Knife;
        }

        private VisualElement CreatePicture(WeaponPicture shown)
        {
            float size = _style.Settings.WeaponPopupPicturePixels;
            VisualElement well = _style.CreateWell();
            well.style.flexShrink = 0f;
            var picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.style.width = size;
            picture.style.height = size;
            picture.style.backgroundImage = _style.Art.LargeWeapon(shown);
            well.Add(picture);
            return well;
        }

        private VisualElement CreateSteps(ImportantFindNotice notice)
        {
            var section = new VisualElement { pickingMode = PickingMode.Ignore };
            section.style.marginTop = SectionGapPixels;
            Label title = _style.CreateLabel(notice.StepsTitle);
            title.style.color = HudStyle.ToColor(_style.Settings.Palette.Value);
            section.Add(title);
            for (int index = 0; index < notice.Steps.Count; index++)
            {
                section.Add(CreateStep(index + 1, notice.Steps[index]));
            }

            section.Add(_style.CreateSmallLabel(notice.Warning));
            return section;
        }

        private VisualElement CreateStep(int number, string text)
        {
            VisualElement row = HudStyle.CreateRow();
            Label marker = _style.CreateLabel($"{number}.");
            marker.style.width = StepNumberWidthPixels;
            marker.style.flexShrink = 0f;
            Label step = _style.CreateLabel(text);
            step.style.flexGrow = 1f;
            step.style.flexBasis = 0f;
            row.Add(marker);
            row.Add(step);
            return row;
        }

        private void OnOpenChanged(bool isOpen)
        {
            HudStyle.SetVisible(this, isOpen);
            _freeze.SetFrozen(isOpen);
        }
    }
}
