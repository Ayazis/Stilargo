using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Hides every marker display while photo mode is on. Added at runtime and set up through <see cref="Construct"/>.</summary>
    public sealed class PhotoModeMarkers : MonoBehaviour
    {
        private PhotoMode _photoMode;
        private IReadOnlyList<IMarkerDisplay> _displays;

        public void Construct(PhotoMode photoMode, IReadOnlyList<IMarkerDisplay> displays)
        {
            if (_photoMode != null)
            {
                throw new InvalidOperationException($"{nameof(PhotoModeMarkers)} is already constructed.");
            }

            _displays = displays ?? throw new ArgumentNullException(nameof(displays));
            _photoMode = photoMode ?? throw new ArgumentNullException(nameof(photoMode));
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_photoMode != null)
            {
                _photoMode.ActiveChanged -= Apply;
            }
        }

        // Construct runs after OnEnable when the component is added at runtime, so both subscribe; the removal first
        // keeps it to one subscription.
        private void Subscribe()
        {
            if (_photoMode == null)
            {
                return;
            }

            _photoMode.ActiveChanged -= Apply;
            _photoMode.ActiveChanged += Apply;
        }

        private void Apply(bool isPhotoModeOn)
        {
            foreach (IMarkerDisplay display in _displays)
            {
                if (isPhotoModeOn)
                {
                    display.HideMarkers();
                }
                else
                {
                    display.ShowMarkers();
                }
            }
        }
    }
}
