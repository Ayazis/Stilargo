using System;
using System.Collections.Generic;

namespace Stilargo.Core.Audio
{
    /// <summary>The synthesised recipe behind every <see cref="SoundCue"/>, used when no recording is configured or found. Add a cue by adding its recipe here.</summary>
    public sealed class SoundLibrary
    {
        private const float PlayerRiflePitch = 1f;
        private const float EnemyRiflePitch = 0.9f;
        private const float TurretPitch = 0.7f;
        private const float PistolPitch = 1.3f;
        private const int PistolSeed = 101;
        private const int KnifeSeed = 103;
        private const int PunchSeed = 107;
        private const int HurtSeed = 109;
        private const int BandageSeed = 113;
        private const int BottleSeed = 127;
        private const int PebbleSeed = 131;
        private const int OutdoorStepSeed = 137;
        private const int IndoorStepSeed = 139;
        private const int SneakStepSeed = 149;
        private const int MutantStepSeed = 151;
        private const int AlertSeed = 157;
        private const int MutantHurtSeed = 163;
        private const int MutantDeathSeed = 167;
        private const int CrowSeed = 173;
        private const int DistantSeed = 179;
        private const int DoorCloseSeed = 181;
        private const int DoorBashSeed = 191;
        private const int DoorBreakSeed = 193;
        private const int BoardPrySeed = 197;
        private const int BoardDropSeed = 199;
        private const int DoorCreakSeed = 211;
        private const int DoorSlamSeed = 223;
        private const float NoteGapSeconds = 0.11f;
        private const float StingerGapSeconds = 0.18f;
        private const float C4 = 261.63f;
        private const float EFlat4 = 311.13f;
        private const float G4 = 392f;
        private const float C5 = 523.25f;
        private const float E5 = 659.25f;
        private const float G5 = 783.99f;
        private const float C6 = 1046.5f;
        private const float GrowlHertz = 70f;
        private const float GrowlSeconds = 1.1f;
        private const float SnarlHertz = 110f;
        private const float SnarlSeconds = 0.6f;

        // Fixed seeds keep every noise-based sound identical from run to run.
        private const int PlayerRifleSeed = 11;
        private const int EnemyRifleSeed = 23;
        private const int TurretSeed = 37;
        private const int ImpactSeed = 41;
        private const int DeathSeed = 53;
        private const int HammerSeed = 67;
        private const int MissSeed = 71;
        private const int GrowlSeed = 79;
        private const int SnarlSeed = 83;
        private const int DrawerSeed = 89;
        private const int KeySeed = 97;
        private const int CreakSeed = 101;
        private const int LatchSeed = 103;
        private const int WaterPlopSeed = 109;
        private const int WaterSplashSeed = 107;
        private const float CreakHertz = 240f;
        private const float CreakSeconds = 0.7f;

        private readonly Dictionary<SoundCue, ISoundRecipe> _recipes;

        public SoundLibrary()
        {
            _recipes = new Dictionary<SoundCue, ISoundRecipe>
            {
                { SoundCue.RifleShot, new GunshotRecipe(PlayerRiflePitch, PlayerRifleSeed) },
                { SoundCue.EnemyRifleShot, new GunshotRecipe(EnemyRiflePitch, EnemyRifleSeed) },
                { SoundCue.TurretShot, new GunshotRecipe(TurretPitch, TurretSeed) },
                { SoundCue.BulletHit, new ImpactRecipe(ImpactSeed) },
                { SoundCue.Death, new DeathRecipe(DeathSeed) },
                { SoundCue.UiClick, new ClickRecipe() },
                { SoundCue.Claim, new ChimeRecipe(new[] { C5, E5, G5 }, NoteGapSeconds) },
                { SoundCue.Build, new HammerRecipe(HammerSeed) },
                { SoundCue.Victory, new ChimeRecipe(new[] { C5, E5, G5, C6 }, StingerGapSeconds) },
                { SoundCue.Defeat, new ChimeRecipe(new[] { G4, EFlat4, C4 }, StingerGapSeconds) },
                { SoundCue.BulletMiss, new ImpactRecipe(MissSeed) },
                { SoundCue.MutantGrowl, new GrowlRecipe(GrowlHertz, GrowlSeconds, GrowlSeed) },
                { SoundCue.MutantAttack, new GrowlRecipe(SnarlHertz, SnarlSeconds, SnarlSeed) },
                { SoundCue.DrawerSlide, new ImpactRecipe(DrawerSeed) },
                { SoundCue.KeyTurn, new HammerRecipe(KeySeed) },
                { SoundCue.CupboardCreak, new GrowlRecipe(CreakHertz, CreakSeconds, CreakSeed) },
                { SoundCue.LatchForced, new HammerRecipe(LatchSeed) },
                { SoundCue.PistolShot, new GunshotRecipe(PistolPitch, PistolSeed) },
                { SoundCue.RifleReload, new ClickRecipe() },
                { SoundCue.PistolReload, new ClickRecipe() },
                { SoundCue.KnifeStrike, new ImpactRecipe(KnifeSeed) },
                { SoundCue.PunchStrike, new ImpactRecipe(PunchSeed) },
                { SoundCue.SoldierHurt, new DeathRecipe(HurtSeed) },
                { SoundCue.Bandage, new ImpactRecipe(BandageSeed) },
                { SoundCue.BottleShatter, new HammerRecipe(BottleSeed) },
                { SoundCue.PebbleLand, new ImpactRecipe(PebbleSeed) },
                { SoundCue.FootstepOutdoor, new ImpactRecipe(OutdoorStepSeed) },
                { SoundCue.FootstepIndoor, new ImpactRecipe(IndoorStepSeed) },
                { SoundCue.FootstepSneak, new ImpactRecipe(SneakStepSeed) },
                { SoundCue.MutantFootstep, new ImpactRecipe(MutantStepSeed) },
                { SoundCue.MutantAlert, new GrowlRecipe(SnarlHertz, GrowlSeconds, AlertSeed) },
                { SoundCue.MutantHurt, new GrowlRecipe(SnarlHertz, SnarlSeconds, MutantHurtSeed) },
                { SoundCue.MutantDeath, new GrowlRecipe(GrowlHertz, GrowlSeconds, MutantDeathSeed) },
                { SoundCue.Crow, new GrowlRecipe(CreakHertz, SnarlSeconds, CrowSeed) },
                { SoundCue.DistantNoise, new GrowlRecipe(GrowlHertz, CreakSeconds, DistantSeed) },
                { SoundCue.DoorOpen, new GrowlRecipe(CreakHertz, CreakSeconds, DoorCreakSeed) },
                { SoundCue.DoorClose, new ImpactRecipe(DoorCloseSeed) },
                { SoundCue.DoorBash, new ImpactRecipe(DoorBashSeed) },
                { SoundCue.DoorBreak, new HammerRecipe(DoorBreakSeed) },
                { SoundCue.BoardPry, new GrowlRecipe(CreakHertz, CreakSeconds, BoardPrySeed) },
                { SoundCue.BoardDrop, new ImpactRecipe(BoardDropSeed) },
                { SoundCue.DoorSlam, new ImpactRecipe(DoorSlamSeed) },
                { SoundCue.WaterPlop, new SplashRecipe(WaterPlopSeed) },
                { SoundCue.WaterSplash, new SplashRecipe(WaterSplashSeed) },
            };
        }

        public ISoundRecipe RecipeFor(SoundCue cue)
        {
            if (!_recipes.TryGetValue(cue, out ISoundRecipe recipe))
            {
                throw new ArgumentOutOfRangeException(nameof(cue), cue, "No recipe for this sound.");
            }

            return recipe;
        }
    }
}
