using System;
using Stilargo.Core.Audio;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Match;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Hill;
using Stilargo.Gameplay.Units;
using UnityEngine;
using GameAudioSettings = Stilargo.Core.Audio.AudioSettings;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>
    /// Gives the game its sound: every shot, hit and death, turret fire, claims, new fortifications, the end of the
    /// match. Volumes and the recorded takes per cue come from <c>Audio.json</c>; recordings load in the background
    /// and replace the synthesised sounds as they arrive. World sounds are heard from the ground point the camera looks
    /// at, not from the camera itself. List it after the combat, fortification and
    /// hill installers, and before the HUD, which plays button clicks through <see cref="Sounds"/>.
    /// </summary>
    public sealed class AudioInstaller : Installer
    {
        private const string ListenerName = "Focus Listener";

        [SerializeField] private CombatInstaller _combat;
        [SerializeField] private FortificationInstaller _fortification;
        [SerializeField] private HillRivalInstaller _hill;

        private SoundPlayer _player;

        /// <summary>Plays any sound; null until <see cref="Install"/> has run.</summary>
        public ISoundPlayer Sounds => _player;

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            HearFromCameraFocus();
            GameAudioSettings settings = context.Config.Audio;
            var random = new System.Random();
            var bank = new SoundBank(new SoundLibrary(), UnityEngine.AudioSettings.outputSampleRate, () => new VariationPicker(random, settings.PitchVariation));
            _player = gameObject.AddComponent<SoundPlayer>();
            _player.Construct(bank, settings, new VariationPicker(random, settings.PitchVariation));
            gameObject.AddComponent<RecordingLoader>().Load(settings.Recordings, bank);

            foreach (CombatUnit unit in _combat.PlayerUnits)
            {
                ListenToUnit(unit, SoundCue.RifleShot);
            }

            foreach (CombatUnit unit in _combat.EnemyUnits)
            {
                ListenToUnit(unit, SoundCue.EnemyRifleShot);
            }

            context.Recruits.PlayerUnitJoined += unit => ListenToUnit(unit.GetComponent<CombatUnit>(), SoundCue.RifleShot);
            context.Recruits.EnemyUnitJoined += unit => ListenToUnit(unit, SoundCue.EnemyRifleShot);
            ListenToFortifications();
            _hill.Referee.Decided += OnMatchDecided;
        }

        /// <summary>
        /// The scene's camera carries Unity's default listener, which hears from high above and behind the view, so a
        /// fight in the middle of the screen sounded far away and zooming changed what was heard.
        /// </summary>
        private void HearFromCameraFocus()
        {
            var cameraListener = _combat.Camera.GetComponent<AudioListener>();
            if (cameraListener != null)
            {
                cameraListener.enabled = false;
            }

            var listener = new GameObject(ListenerName);
            listener.transform.SetParent(transform, false);
            listener.AddComponent<AudioListener>();
            listener.AddComponent<FocusListener>().Construct(_combat.CameraRig);
        }

        private void ListenToUnit(CombatUnit unit, SoundCue shot)
        {
            UnitCombat combat = unit.Combat;
            combat.Fired += target => OnShotHit(unit, shot, target);
            combat.Missed += target => OnShotMissed(unit, shot, target);
            unit.Died += () => _player.PlayAt(SoundCue.Death, unit.Position);
        }

        private void OnShotHit(CombatUnit shooter, SoundCue shot, ICombatTarget target)
        {
            _player.PlayAt(shot, shooter.Position);
            _player.PlayAt(SoundCue.BulletHit, target.Position);
        }

        private void OnShotMissed(CombatUnit shooter, SoundCue shot, ICombatTarget target)
        {
            _player.PlayAt(shot, shooter.Position);
            _player.PlayAt(SoundCue.Ricochet, target.Position);
        }

        private void ListenToFortifications()
        {
            _fortification.Turrets.Fired += (muzzle, target) => _player.PlayAt(SoundCue.TurretShot, muzzle.ToNumerics());
            _fortification.Claim.Claimed += house => _player.Play(SoundCue.Claim);
            _fortification.Ledger.HouseCreated += house => house.FortificationBuilt += slot => _player.PlayAt(SoundCue.Build, slot.Position);
        }

        private void OnMatchDecided(MatchOutcome outcome)
        {
            _player.Play(outcome == MatchOutcome.Won ? SoundCue.Victory : SoundCue.Defeat);
        }

        private void ValidateReferences()
        {
            if (_combat == null || _fortification == null || _hill == null)
            {
                throw new InvalidOperationException($"{nameof(AudioInstaller)} on '{name}' needs the combat, fortification and hill installers.");
            }

            if (_combat.PlayerUnits.Count == 0 || _fortification.Claim == null || _hill.Referee == null)
            {
                throw new InvalidOperationException(
                    $"List {nameof(CombatInstaller)}, {nameof(FortificationInstaller)} and {nameof(HillRivalInstaller)} before {nameof(AudioInstaller)}.");
            }
        }
    }
}
