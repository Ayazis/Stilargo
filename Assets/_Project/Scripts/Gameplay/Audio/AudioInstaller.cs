using System;
using System.Collections;
using Stilargo.Core.Audio;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Interiors.Doors;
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
    /// Gives the game its sound: soldiers, mutants, turret fire, searching, thrown lures, claims, new
    /// fortifications, the ambience and the end of the match. Volumes and the recorded takes per cue come from <c>Audio.json</c>; recordings load in the background
    /// and replace the synthesised sounds as they arrive. World sounds are heard from the ground point the camera looks
    /// at, not from the camera itself. List it after the combat, fortification and
    /// hill installers, and before the HUD, which plays button clicks through <see cref="Sounds"/>.
    /// </summary>
    public sealed class AudioInstaller : Installer
    {
        private const string ListenerName = "Focus Listener";

        private float _unlockSeconds;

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

            VoiceSoldiers(context, settings.Soundscape);
            VoiceMutants(settings.Soundscape);
            ListenToStealth();
            gameObject.AddComponent<AmbiencePlayer>().Construct(_player, settings.Soundscape);
            ListenToFortifications();
            ListenToSearching(context.Config.StartHouse.UnlockSeconds);
            ListenToDoors();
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

        private void VoiceSoldiers(GameContext context, SoundscapeSettings soundscape)
        {
            var players = new UnitSoundSetup(_player, soundscape, _combat.IsIndoors);
            UnitSoundSetup enemies = players.ForEnemy();
            foreach (CombatUnit unit in _combat.PlayerUnits)
            {
                Voice(unit, players);
            }

            foreach (CombatUnit unit in _combat.EnemyUnits)
            {
                Voice(unit, enemies);
            }

            context.Recruits.PlayerUnitJoined += unit => Voice(unit.GetComponent<CombatUnit>(), players);
            context.Recruits.EnemyUnitJoined += unit => Voice(unit, enemies);
        }

        private static void Voice(CombatUnit unit, UnitSoundSetup setup)
        {
            unit.gameObject.AddComponent<UnitSoundEmitter>().Construct(unit, setup);
        }

        // The house sentries are already there; street groups arrive during the match.
        private void VoiceMutants(SoundscapeSettings soundscape)
        {
            foreach (ICombatTarget target in _combat.LiveMutants)
            {
                VoiceMutant((CombatUnit)target, soundscape);
            }

            _combat.Mutants.Spawned += body => VoiceMutant(body, soundscape);
        }

        private void VoiceMutant(CombatUnit body, SoundscapeSettings soundscape)
        {
            body.gameObject.AddComponent<MutantSoundEmitter>().Construct(body, _player, soundscape);
        }

        private void ListenToStealth()
        {
            _combat.StealthOrders.Thrown += (point, isBottle) => _player.PlayAt(isBottle ? SoundCue.BottleShatter : SoundCue.PebbleLand, point);
            _combat.StealthOrders.KnockedOut += point => _player.PlayAt(SoundCue.PunchStrike, point);
        }

        private void ListenToFortifications()
        {
            _fortification.Turrets.Fired += (muzzle, target) => _player.PlayAt(SoundCue.TurretShot, muzzle.ToNumerics());
            _fortification.Claim.Claimed += house => _player.Play(SoundCue.Claim);
            _fortification.Ledger.HouseCreated += house => house.FortificationBuilt += slot => _player.PlayAt(SoundCue.Build, slot.Position);
        }

        private void ListenToSearching(float unlockSeconds)
        {
            _unlockSeconds = unlockSeconds;
            if (_combat.HouseSearch != null)
            {
                _combat.HouseSearch.ContainerOpened += OnContainerOpened;
            }
        }

        private void ListenToDoors()
        {
            if (_combat.Doors == null)
            {
                return;
            }

            _combat.Doors.Happened += OnDoorHappened;
            _combat.DoorBashed += point => _player.PlayAt(SoundCue.DoorBash, point);
        }

        private void OnDoorHappened(Door door, DoorHappening happening)
        {
            _player.PlayAt(DoorSoundOf(happening), door.Spot.Centre);
        }

        // Nailing the boards up sounds like any other building work.
        private static SoundCue DoorSoundOf(DoorHappening happening)
        {
            switch (happening)
            {
                case DoorHappening.Opened:
                    return SoundCue.DoorOpen;
                case DoorHappening.Closed:
                    return SoundCue.DoorClose;
                case DoorHappening.Barricaded:
                    return SoundCue.Build;
                case DoorHappening.BarricadeTornDown:
                    return SoundCue.BoardPry;
                case DoorHappening.BarricadeBattered:
                    return SoundCue.BoardDrop;
                case DoorHappening.Broke:
                    return SoundCue.DoorBreak;
                default:
                    throw new ArgumentOutOfRangeException(nameof(happening), happening, "No sound for this door happening.");
            }
        }

        // A lock is heard first, then the doors creak open. A pack makes no sound of its own.
        private void OnContainerOpened(SearchContainer item, OpeningKind opening)
        {
            switch (opening)
            {
                case OpeningKind.Drawer:
                    _player.PlayAt(SoundCue.DrawerSlide, item.Centre);
                    break;
                case OpeningKind.Cupboard:
                    _player.PlayAt(SoundCue.CupboardCreak, item.Centre);
                    break;
                case OpeningKind.KeyUnlock:
                    StartCoroutine(PlayLockThenCreak(SoundCue.KeyTurn, item.Centre));
                    break;
                case OpeningKind.Forced:
                    StartCoroutine(PlayLockThenCreak(SoundCue.LatchForced, item.Centre));
                    break;
            }
        }

        private IEnumerator PlayLockThenCreak(SoundCue lockSound, System.Numerics.Vector3 position)
        {
            _player.PlayAt(lockSound, position);
            yield return new WaitForSeconds(_unlockSeconds);
            _player.PlayAt(SoundCue.CupboardCreak, position);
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
