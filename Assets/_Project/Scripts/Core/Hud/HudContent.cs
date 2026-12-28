using System;
using System.Collections.Generic;
using Stilargo.Core.Economy;

namespace Stilargo.Core.Hud
{
    /// <summary>Everything the HUD shows. The hill is optional until step 10 adds one.</summary>
    public sealed class HudContent
    {
        public HudContent(Wallet wallet, StanceMenu stanceMenu, FortifyMenu fortifyMenu)
        {
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            StanceMenu = stanceMenu ?? throw new ArgumentNullException(nameof(stanceMenu));
            FortifyMenu = fortifyMenu ?? throw new ArgumentNullException(nameof(fortifyMenu));
            HillStatus = new NoHillStatus();
        }

        public Wallet Wallet { get; }

        public StanceMenu StanceMenu { get; }

        public FortifyMenu FortifyMenu { get; }

        public IHillStatus HillStatus { get; private set; }

        /// <summary>The settings page's play options; null until <see cref="WithOptions"/> is called.</summary>
        public GameOptions Options { get; private set; }

        /// <summary>The recruit button; null until <see cref="WithRecruitMenu"/> is called, and then not shown.</summary>
        public RecruitMenu RecruitMenu { get; private set; }

        /// <summary>The training toggle for the selected house; null until <see cref="WithTrainingMenu"/> is called, and then not shown.</summary>
        public TrainingMenu TrainingMenu { get; private set; }

        /// <summary>The selected soldier's name and skills; null until <see cref="WithSoldierCard"/> is called, and then not shown.</summary>
        public SoldierCard SoldierCard { get; private set; }

        /// <summary>The player's level-up lines; null until <see cref="WithLevelUpNotices"/> is called, and then not shown.</summary>
        public LevelUpNotices LevelUpNotices { get; private set; }

        /// <summary>The carry button; null until <see cref="WithCarryMenu"/> is called, and then not shown.</summary>
        public CarryMenu CarryMenu { get; private set; }

        /// <summary>Layout, fonts and colours from <c>Hud.json</c>; defaults until <see cref="WithSettings"/> is called.</summary>
        public HudSettings Settings { get; private set; } = new HudSettings();

        /// <summary>The top bar's territory, hill and plan lines and the result; hidden until <see cref="WithMatchReport"/>.</summary>
        public IMatchReport MatchReport { get; private set; } = new NoMatchReport();

        /// <summary>Status, rooms and territory of the focused building; null until <see cref="WithBuildingReport"/>, and then not shown.</summary>
        public BuildingReport BuildingReport { get; private set; }

        public RoomSearchMenu RoomSearchMenu { get; private set; }

        /// <summary>The small popups for what searches find; null until <see cref="WithFindNotices"/> is called.</summary>
        public FindNotices FindNotices { get; private set; }

        /// <summary>The popups for finds nobody may miss; empty until <see cref="WithImportantFinds"/> is called.</summary>
        public IReadOnlyList<ImportantFindNotice> ImportantFinds { get; private set; } = Array.Empty<ImportantFindNotice>();

        /// <summary>While it is active only what matters inside the first house is shown.</summary>
        public FirstHousePhase FirstHouse { get; private set; } = FirstHousePhase.Over();

        /// <summary>The scenario's goal at the top of the screen; null in a normal match.</summary>
        public IGoalLine GoalLine { get; private set; }

        /// <summary>The talk with the scenario's scavenger; null in a normal match.</summary>
        public ScavengerTalk ScavengerTalk { get; private set; }

        public HudContent WithScavengerTalk(ScavengerTalk talk)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.ScavengerTalk = talk ?? throw new ArgumentNullException(nameof(talk));
            return copy;
        }

        public HudContent WithGoalLine(IGoalLine goalLine)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.GoalLine = goalLine ?? throw new ArgumentNullException(nameof(goalLine));
            return copy;
        }

        public HudContent WithFirstHouse(FirstHousePhase phase)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.FirstHouse = phase ?? throw new ArgumentNullException(nameof(phase));
            return copy;
        }

        public HudContent WithRoomSearch(RoomSearchMenu menu)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.RoomSearchMenu = menu ?? throw new ArgumentNullException(nameof(menu));
            return copy;
        }

        public HudContent WithFindNotices(FindNotices notices)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.FindNotices = notices ?? throw new ArgumentNullException(nameof(notices));
            return copy;
        }

        public HudContent WithImportantFinds(IReadOnlyList<ImportantFindNotice> notices)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.ImportantFinds = notices ?? throw new ArgumentNullException(nameof(notices));
            return copy;
        }

        /// <summary>The notes found in the houses; null without the opening.</summary>
        public NoteReader Notes { get; private set; }

        public HudContent WithNotes(NoteReader notes)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.Notes = notes ?? throw new ArgumentNullException(nameof(notes));
            return copy;
        }

        public HudContent WithSettings(HudSettings settings)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            return copy;
        }

        public HudContent WithMatchReport(IMatchReport matchReport)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.MatchReport = matchReport ?? throw new ArgumentNullException(nameof(matchReport));
            return copy;
        }

        public HudContent WithBuildingReport(BuildingReport buildingReport)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.BuildingReport = buildingReport ?? throw new ArgumentNullException(nameof(buildingReport));
            return copy;
        }

        public HudContent WithCarryMenu(CarryMenu carryMenu)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.CarryMenu = carryMenu ?? throw new ArgumentNullException(nameof(carryMenu));
            return copy;
        }

        public HudContent WithLevelUpNotices(LevelUpNotices notices)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.LevelUpNotices = notices ?? throw new ArgumentNullException(nameof(notices));
            return copy;
        }

        public HudContent WithSoldierCard(SoldierCard soldierCard)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.SoldierCard = soldierCard ?? throw new ArgumentNullException(nameof(soldierCard));
            return copy;
        }

        public HudContent WithRecruitMenu(RecruitMenu recruitMenu)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.RecruitMenu = recruitMenu ?? throw new ArgumentNullException(nameof(recruitMenu));
            return copy;
        }

        public HudContent WithTrainingMenu(TrainingMenu trainingMenu)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.TrainingMenu = trainingMenu ?? throw new ArgumentNullException(nameof(trainingMenu));
            return copy;
        }

        public HudContent WithOptions(GameOptions options)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.Options = options ?? throw new ArgumentNullException(nameof(options));
            return copy;
        }

        public HudContent WithHillStatus(IHillStatus hillStatus)
        {
            HudContent copy = (HudContent)MemberwiseClone();
            copy.HillStatus = hillStatus ?? throw new ArgumentNullException(nameof(hillStatus));
            return copy;
        }
    }
}
