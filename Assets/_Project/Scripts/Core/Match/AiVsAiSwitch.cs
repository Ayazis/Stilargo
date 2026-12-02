using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Rival;

namespace Stilargo.Core.Match
{
    /// <summary>
    /// Lets the AI command the player's side while it is on. The commander starts the first time the switch is
    /// turned on; turning it off stops its orders and gives control back to the player.
    /// </summary>
    public sealed class AiVsAiSwitch : IAiVsAiToggle
    {
        public AiVsAiSwitch(RivalBrain commander)
        {
            Commander = commander ?? throw new ArgumentNullException(nameof(commander));
        }

        /// <summary>Raised with the new state each time the switch flips.</summary>
        public event Action<bool> Changed;

        public RivalBrain Commander { get; }

        public bool IsOn { get; private set; }

        public void Toggle()
        {
            if (IsOn)
            {
                TurnOff();
                return;
            }

            TurnOn();
        }

        public void TurnOn()
        {
            if (IsOn)
            {
                return;
            }

            IsOn = true;
            if (Commander.Current == null)
            {
                Commander.Start();
            }

            Changed?.Invoke(true);
        }

        public void TurnOff()
        {
            if (!IsOn)
            {
                return;
            }

            IsOn = false;
            Changed?.Invoke(false);
        }

        public void Tick(float deltaSeconds)
        {
            if (!IsOn)
            {
                return;
            }

            Commander.Tick(deltaSeconds);
        }
    }
}
