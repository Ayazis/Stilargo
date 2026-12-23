using System;
using Stilargo.Core.Capture;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// What one container looks like: its drawer or doors, its lock and the loot. Loot is only created when the
    /// container is opened, so nothing shows through before then.
    /// </summary>
    public sealed class SearchView : MonoBehaviour
    {
        private FurnitureRig _rig;
        private LootDisplay _loot;
        private OpeningMotion _motion;
        private float _elapsed;
        private bool _isForced;

        public void Construct(FurnitureRig rig, LootDisplay loot)
        {
            _rig = rig;
            _loot = loot ?? throw new ArgumentNullException(nameof(loot));
            enabled = false;
        }

        public void ShowClosed(bool isLocked)
        {
            if (_rig != null)
            {
                _rig.SetOpen(0f);
                _rig.ShowLock(isLocked, false);
            }
        }

        public void Open(Findings findings, OpeningKind opening, OpeningMotion motion)
        {
            _isForced = opening == OpeningKind.Forced;
            _motion = motion;
            _elapsed = 0f;
            _loot.Show(findings);
            enabled = true;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_rig != null)
            {
                // The lock stays on until the hand has arrived and dealt with it.
                if (_elapsed >= _motion.DelaySeconds)
                {
                    _rig.ShowLock(false, _isForced);
                }

                _rig.SetOpen(PartMotion.Progress(_elapsed, _motion.DelaySeconds, _motion.OpenSeconds));
            }

            if (_elapsed >= _motion.DelaySeconds + _motion.OpenSeconds + _motion.LootShowSeconds)
            {
                _loot.Hide();
                enabled = false;
            }
        }
    }
}
