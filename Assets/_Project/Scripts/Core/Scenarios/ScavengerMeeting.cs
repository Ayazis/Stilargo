using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The talk with the rival scavenger who wants the same medicine. It opens while a soldier stands close by and ends
    /// for good with one choice: trust them (they join), trade (supplies, and they leave) or take them down. Walking away
    /// leaves it open; taking the medicine without a word makes them shout.
    /// </summary>
    public sealed class ScavengerMeeting
    {
        private readonly ScavengerSettings _settings;
        private SurvivorGear _gear;
        private bool _hasShouted;

        public ScavengerMeeting(ScavengerSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Raised once, after the choice took effect on the soldier's gear.</summary>
        public event Action<ScavengerChoice> Decided;

        /// <summary>They shout, and how far it carries.</summary>
        public event Action<float> Shouted;

        public ScavengerChoice Choice { get; private set; } = ScavengerChoice.None;

        public bool IsDecided => Choice != ScavengerChoice.None;

        /// <summary>True while a soldier is near enough to talk.</summary>
        public bool IsTalking => !IsDecided && _gear != null;

        public int TradeSupplies => _settings.TradeSupplies;

        /// <summary>The soldier near enough to talk, by their gear; null when nobody is.</summary>
        public void Approach(SurvivorGear gear)
        {
            _gear = gear;
        }

        public bool CanChoose(ScavengerChoice choice)
        {
            if (!IsTalking)
            {
                return false;
            }

            switch (choice)
            {
                case ScavengerChoice.Trust:
                    return true;
                case ScavengerChoice.Trade:
                    return _gear.Packed >= _settings.TradeSupplies;
                case ScavengerChoice.TakeDown:
                    return _gear.HasKnife;
                default:
                    return false;
            }
        }

        public void Choose(ScavengerChoice choice)
        {
            if (!CanChoose(choice))
            {
                return;
            }

            if (choice == ScavengerChoice.Trade)
            {
                _gear.GiveAway(_settings.TradeSupplies);
            }

            Choice = choice;
            Decided?.Invoke(choice);
        }

        /// <summary>Tells them the medicine is gone; undecided, they shout about it once.</summary>
        public void MedicineTaken()
        {
            if (IsDecided || _hasShouted)
            {
                return;
            }

            _hasShouted = true;
            Shouted?.Invoke(_settings.AlarmNoiseMetres);
        }
    }
}
