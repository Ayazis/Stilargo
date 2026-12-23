using System;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Shows one door through its look (grey box or model): the leaves swing, a damaged or broken leaf shows as the
    /// door takes blows, and barricade boards come off as the barricade wears. While the door is shut, a carving
    /// obstacle cuts the doorway out of the NavMesh, so nobody paths through it; a mutant stopped there bashes it
    /// instead (see DoorBreaker). Until a door is bound it stands open.
    /// </summary>
    public sealed class DoorView : MonoBehaviour
    {
        private IDoorLook _look;
        private NavMeshObstacle _obstacle;
        private Door _door;
        private DoorSettings _settings;
        private float _openness = 1f;
        private float _targetOpenness = 1f;

        public Door Door => _door;

        /// <summary>Everything that is drawn; the cutaway squashes it for an outside door.</summary>
        public Transform Visual { get; private set; }

        public void Construct(IDoorLook look, Transform visual, NavMeshObstacle obstacle)
        {
            if (_look != null)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _look = look ?? throw new ArgumentNullException(nameof(look));
            Visual = visual != null ? visual : throw new ArgumentNullException(nameof(visual));
            _obstacle = obstacle != null ? obstacle : throw new ArgumentNullException(nameof(obstacle));
            _obstacle.enabled = false;
            _look.ShowBoards(0);
            _look.Show(DoorCondition.Whole);
            _look.SetOpen(_openness);
        }

        public void Bind(Door door, DoorSettings settings)
        {
            if (_door != null)
            {
                throw new InvalidOperationException($"{name} already shows a door.");
            }

            _door = door ?? throw new ArgumentNullException(nameof(door));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (isActiveAndEnabled)
            {
                _door.Changed += Show;
            }

            Show();
            _openness = _targetOpenness;
            _look.SetOpen(_openness);
        }

        private void OnEnable()
        {
            if (_door != null)
            {
                _door.Changed += Show;
                Show();
            }
        }

        private void OnDisable()
        {
            if (_door != null)
            {
                _door.Changed -= Show;
            }
        }

        private void Update()
        {
            if (_look == null || _settings == null || Mathf.Approximately(_openness, _targetOpenness))
            {
                return;
            }

            _openness = Mathf.MoveTowards(_openness, _targetOpenness, Time.deltaTime / SwingSeconds);
            _look.SetOpen(_openness);
        }

        private float SwingSeconds => _door.WasSlammed ? _settings.SlamSwingSeconds : _settings.SwingSeconds;

        private void Show()
        {
            _targetOpenness = _door.IsShut ? 0f : 1f;
            _look.Show(DoorAppearance.ConditionOf(_door, _settings));
            _look.ShowBoards(DoorAppearance.BoardsShown(_door, _look.BoardCount));
            _obstacle.enabled = _door.IsShut;
        }
    }
}
