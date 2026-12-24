using System.IO;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Scenarios.Playtest
{
    /// <summary>What a playtest writes down: each step with its time, each hint once, each hit, and pictures.</summary>
    internal sealed class PlaytestLog
    {
        private readonly string _folder;
        private readonly PharmacyScenario _scenario;
        private string _lastHint = string.Empty;
        private string _lastOrder = string.Empty;
        private bool _wasHunted;
        private int _pictures;
        private CombatUnit _soldier;
        private float _lastHealth;
        private int _frames;
        private float _frameSeconds;
        private int _hitsBefore;

        public PlaytestLog(string folder, PharmacyScenario scenario)
        {
            _folder = folder;
            _scenario = scenario;
            Directory.CreateDirectory(folder);
        }

        public int Failures { get; private set; }

        public int Hits { get; private set; }

        public void Watch(CombatUnit soldier)
        {
            _soldier = soldier;
            _lastHealth = soldier.Vitals.Current;
        }

        public void Step(string name, bool isDone, float seconds)
        {
            Failures += isDone ? 0 : 1;
            float frame = _frames == 0 ? 0f : 1000f * _frameSeconds / _frames;
            Write($"{(isDone ? "ok" : "FAILED")} {name} ({seconds:0.0} s, {frame:0} ms a frame, {Hits - _hitsBefore} hits)");
            _frames = 0;
            _frameSeconds = 0f;
            _hitsBefore = Hits;
        }

        public void Look()
        {
            _frames++;
            _frameSeconds += Time.unscaledDeltaTime;
            float health = _soldier.Vitals.Current;
            if (health < _lastHealth)
            {
                Hits++;
            }

            _lastHealth = health;
            string hint = _scenario.Report.HintText;
            if (hint != _lastHint)
            {
                _lastHint = hint;
                Write($"HINT [{_scenario.Report.GoalText}] {hint}");
            }
        }

        /// <param name="order">What the game reports about a throw or a takedown; empty for nothing.</param>
        /// <param name="isHunted">Whether a mutant nearby is after the soldier.</param>
        public void Follow(string order, bool isHunted)
        {
            if (order != _lastOrder && order.Length > 0)
            {
                Write($"ORDER {order}");
            }

            if (isHunted != _wasHunted)
            {
                Write($"{(isHunted ? "NOTICED" : "lost sight")} at {_soldier.transform.position}");
            }

            _lastOrder = order;
            _wasHunted = isHunted;
        }

        public void Picture(string name)
        {
            _pictures++;
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_pictures:00}_{name}.png"));
        }

        public void Write(string line)
        {
            Debug.Log($"[Playtest] {Time.timeSinceLevelLoad:0.0} {line}");
        }
    }
}
