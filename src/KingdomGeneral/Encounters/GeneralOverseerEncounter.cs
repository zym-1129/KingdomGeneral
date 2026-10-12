using BaseLib.Abstracts;
using KingdomGeneral.Monsters;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Encounters;

public sealed class GeneralOverseerEncounter : CustomEncounterModel, ILocalizationProvider
{
    public bool WasDefeated { get; private set; }
    public void MarkDefeated() { AssertMutable(); WasDefeated = true; }
    public string LocTable => "encounters";
    public List<(string, string)> Localization => GeneralLocalization.Load("encounters", "Overseer");
    public GeneralOverseerEncounter() : base(RoomType.Monster) { }
    public override bool IsValidForAct(ActModel act) => false;
    public override bool ShouldGiveRewards => false;
    public override string CustomBgm => GeneralOverseerPresentation.MusicId;
    public override string CustomScenePath => "res://scenes/encounters/exoskeletons_weak.tscn";
    public override bool HasScene => true;
    public override IReadOnlyList<string> Slots => ["first", "second", "third"];
    public override string CustomRunHistoryIconPath => "res://images/powers/missing_power.png";
    public override string CustomRunHistoryIconOutlinePath => "res://images/powers/missing_power.png";
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<GeneralOverseer>(), ModelDb.Monster<GeneralAcolyte>(), ModelDb.Monster<GeneralAcolyteTentacle>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        return [(ModelDb.Monster<GeneralOverseer>().ToMutable(), "first"),
            (ModelDb.Monster<GeneralAcolyte>().ToMutable(), "second"),
            (ModelDb.Monster<GeneralAcolyte>().ToMutable(), "third")];
    }

    public override Dictionary<string, string> SaveCustomState() =>
        new() { ["WasDefeated"] = WasDefeated.ToString() };
    public override void LoadCustomState(Dictionary<string, string> state)
    {
        WasDefeated = state.TryGetValue("WasDefeated", out var defeated) && bool.Parse(defeated);
    }
}
