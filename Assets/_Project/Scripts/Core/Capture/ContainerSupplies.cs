using Stilargo.Core.Combat;

namespace Stilargo.Core.Capture
{
    /// <summary>Overflow stays here for another survivor. A second visit never repeats opening rewards.</summary>
    public sealed class ContainerSupplies
    {
        public int Rounds { get; internal set; }
        public PackItem? Pocket { get; internal set; }
        public bool Knife { get; internal set; }
        public bool Pistol { get; internal set; }

        /// <summary>A scenario's medicine; it takes no space in the pack.</summary>
        public bool Medicine { get; internal set; }

        /// <summary>A note to read; it takes no space in the pack.</summary>
        public string Note { get; internal set; }

        /// <summary>Planks lying loose, e.g. in a wood pile; each takes a pack slot, so a full pack leaves some behind.</summary>
        public int Planks { get; internal set; }

        public bool HasRemaining => Rounds > 0 || Pocket.HasValue || Knife || Pistol || Medicine || Note != null || Planks > 0;
        public bool WasRevisited { get; private set; }
        public bool TookKnife { get; private set; }
        public bool TookPistol { get; private set; }
        public bool TookMedicine { get; private set; }
        public string TookNote { get; private set; }
        public int TookRounds { get; private set; }
        public int TookPlanks { get; private set; }
        public PackItem? TookPocket { get; private set; }
        private bool _wasVisited;

        internal void Collect(SurvivorGear gear)
        {
            if (gear == null)
            {
                return;
            }

            WasRevisited = _wasVisited;
            _wasVisited = true;
            TookKnife = Knife && !gear.HasKnife;
            if (TookKnife)
            {
                gear.TakeKnife();
                Knife = false;
            }

            TookPistol = Pistol && !gear.HasPistol;
            if (TookPistol)
            {
                gear.TakePistol();
                Pistol = false;
            }

            TookMedicine = Medicine;
            Medicine = false;
            TookNote = Note;
            Note = null;
            TookRounds = gear.StoreRounds(Rounds);
            Rounds -= TookRounds;
            TookPlanks = 0;
            while (Planks > 0 && gear.TryPack(PackItem.Plank))
            {
                Planks--;
                TookPlanks++;
            }

            TookPocket = null;
            if (Pocket.HasValue && gear.TryPack(Pocket.Value))
            {
                TookPocket = Pocket;
                Pocket = null;
            }
        }
    }
}
