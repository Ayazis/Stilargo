using System;
using System.Collections;
using Stilargo.Core.Audio;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Match;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Hill;
using Stilargo.Gameplay.Sound;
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

        // Water lies below the streets, where the way a sound travels is not worked out.
        private const float StreetLevelMetres = 0f;

        private OpeningTiming _openingTiming;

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
            FollowSoundsThroughTheWorld(context.Config);
            gameObject.AddComponent<RecordingLoader>().Load(settings.Recordings, bank);

            VoiceSoldiers(context, settings.Soundscape);
            VoiceMutants(settings.Soundscape);
            ListenToStealth();
            gameObject.AddComponent<AmbiencePlayer>().Construct(_player, settings.Soundscape);
            ListenToFortifications();
            ListenToSearching(new OpeningTiming(context.Config.StartHouse));
            ListenToDoors();
            _hill.Decision.Decided += OnMatchDecided;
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
            listener.AddComponent<FocusListener>().Construct(_combat.CameraRig, _combat.EarPoint);
        }

        // Sounds come from the doorway they reach the player through, and the waves on the floor last as long as they do.
        private void FollowSoundsThroughTheWorld(GameConfig config)
        {
            _player.HearThrough(_combat.CreateEars(config.Audio.SilentDistanceMetres), config.SoundTravel);
            _player.Played += _combat.SoundWaves.Follow;
            if (config.PhotoTour.IsSoundShowcase)
            {
                gameObject.AddComponent<SoundShowcase>().Construct(_combat.Sounds, _player, _combat.PlayerUnits[0]);
            }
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
            _combat.StealthOrders.Thrown += OnThrown;
            _combat.Water.Splashed += OnSplashed;
            _combat.StealthOrders.KnockedOut += point => _player.PlayAt(SoundCue.PunchStrike, point);
        }

        private void OnThrown(System.Numerics.Vector3 point, bool isBottle)
        {
            // The splash is heard instead.
            if (!_combat.Water.IsWaterAt(point))
            {
                _player.PlayAt(isBottle ? SoundCue.BottleShatter : SoundCue.PebbleLand, point);
            }
        }

        private void OnSplashed(System.Numerics.Vector3 point, SplashKind kind)
        {
            SoundCue cue = kind == SplashKind.Bottle ? SoundCue.WaterSplash : SoundCue.WaterPlop;
            _player.PlayAt(cue, new System.Numerics.Vector3(point.X, Math.Max(StreetLevelMetres, point.Y), point.Z));
        }

        private void ListenToFortifications()
        {
            _fortification.Turrets.Fired += (muzzle, target) => _player.PlayAt(SoundCue.TurretShot, muzzle.ToNumerics());
            _fortification.Claim.Claimed += house => _player.Play(SoundCue.Claim);
            _fortification.Ledger.HouseCreated += house => house.FortificationBuilt += slot => _player.PlayAt(SoundCue.Build, slot.Position);
        }

        private void ListenToSearching(OpeningTiming timing)
        {
            _openingTiming = timing;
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
            if (_combat.Windows != null)
            {
                _combat.Windows.Happened += (window, happening) => _player.PlayAt(DoorSoundOf(happening), window.Spot.Centre);
            }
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
                case DoorHappening.Slammed:
                    return SoundCue.DoorSlam;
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

        private void OnContainerOpened(SearchContainer item, OpeningKind opening)
        {
            StartCoroutine(PlayOpening(item.Centre, opening));
        }

        // Silent until the hand arrives, so the sound goes with what is seen. A lock is heard first, then the doors
        // creak open. A pack makes no sound of its own.
        private IEnumerator PlayOpening(System.Numerics.Vector3 position, OpeningKind opening)
        {
            yield return new WaitForSeconds(_openingTiming.HandReachSeconds);
            switch (opening)
            {
                case OpeningKind.Drawer:
                    _player.PlayAt(SoundCue.DrawerSlide, position);
                    break;
                case OpeningKind.Cupboard:
                    _player.PlayAt(SoundCue.CupboardCreak, position);
                    break;
                case OpeningKind.KeyUnlock:
                    _player.PlayAt(SoundCue.KeyTurn, position);
                    break;
                case OpeningKind.Forced:
                    _player.PlayAt(SoundCue.LatchForced, position);
                    break;
            }

            if (opening == OpeningKind.KeyUnlock || opening == OpeningKind.Forced)
            {
                yield return new WaitForSeconds(_openingTiming.PartsStartSeconds(opening) - _openingTiming.HandReachSeconds);
                _player.PlayAt(SoundCue.CupboardCreak, position);
            }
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

            if (_combat.PlayerUnits.Count == 0 || _fortification.Claim == null || _hill.Decision == null)
            {
                throw new InvalidOperationException(
                    $"List {nameof(CombatInstaller)}, {nameof(FortificationInstaller)} and {nameof(HillRivalInstaller)} before {nameof(AudioInstaller)}.");
            }
        }
    }
}
