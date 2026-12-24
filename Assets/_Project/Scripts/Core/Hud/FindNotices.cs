using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// A small popup for each thing a search turns up. Each shows for a few seconds; when too many come at once, the
    /// oldest make way.
    /// </summary>
    public sealed class FindNotices
    {
        private readonly List<FindNotice> _notices = new List<FindNotice>();
        private readonly List<float> _remainingSeconds = new List<float>();
        private readonly HudSettings _settings;

        public FindNotices(HouseSearch search, HudSettings settings)
        {
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            search.ItemsFound += Announce;
        }

        /// <summary>The popups to show, oldest first.</summary>
        public IReadOnlyList<FindNotice> Notices => _notices;

        /// <summary>Goes up whenever <see cref="Notices"/> changes, so a view only redraws then.</summary>
        public int Revision { get; private set; }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            for (int index = _notices.Count - 1; index >= 0; index--)
            {
                _remainingSeconds[index] -= deltaSeconds;
                if (_remainingSeconds[index] <= 0f)
                {
                    RemoveAt(index);
                }
            }
        }

        public static string TextOf(FoundItem item)
        {
            switch (item.Kind)
            {
                case FoundKind.Key:
                    return "Key";
                case FoundKind.Cash:
                    return $"+${item.Amount}";
                case FoundKind.Rifle:
                    return "Rifle";
                case FoundKind.Pistol:
                    return "Pistol";
                case FoundKind.Rounds:
                    return $"+{item.Amount} rounds";
                case FoundKind.Planks:
                    return $"+{item.Amount} planks";
                case FoundKind.Medicine:
                    return "Medicine";
                case FoundKind.Flashlight:
                    return "Flashlight";
                case FoundKind.Note:
                    return "Note";
                case FoundKind.Bandage:
                    return "Bandage";
                case FoundKind.Bottle:
                    return "Bottle";
                default:
                    return "Empty";
            }
        }

        private void Announce(IReadOnlyList<FoundItem> items)
        {
            foreach (FoundItem item in items)
            {
                if (_notices.Count == _settings.MaxFindNotices)
                {
                    RemoveAt(0);
                }

                _notices.Add(new FindNotice(item.Kind, TextOf(item)));
                _remainingSeconds.Add(_settings.FindingsSeconds);
                Revision++;
            }
        }

        private void RemoveAt(int index)
        {
            _notices.RemoveAt(index);
            _remainingSeconds.RemoveAt(index);
            Revision++;
        }
    }
}
