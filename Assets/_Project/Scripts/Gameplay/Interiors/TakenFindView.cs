using System;
using Stilargo.Core.Capture;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Takes a find that lay in plain sight away once a hand has reached it. What didn't fit in the pack stays.</summary>
    public sealed class TakenFindView : MonoBehaviour
    {
        private SearchContainer _find;
        private float _secondsToTake;

        public void Construct(SearchContainer find, float handReachSeconds)
        {
            _find = find ?? throw new ArgumentNullException(nameof(find));
            _secondsToTake = handReachSeconds;
        }

        private void Update()
        {
            if (_find == null || !_find.IsEmpty)
            {
                return;
            }

            _secondsToTake -= Time.deltaTime;
            if (_secondsToTake <= 0f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
