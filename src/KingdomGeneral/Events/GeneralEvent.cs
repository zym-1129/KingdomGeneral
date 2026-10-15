using BaseLib.Abstracts;
using KingdomGeneral.Characters;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace KingdomGeneral.Events;

public abstract class GeneralEvent : CustomEventModel
{
    public abstract string DesignId { get; }
    protected new Player Owner => base.Owner ?? throw new InvalidOperationException("事件尚未开始。");
    protected abstract bool AllowsAct(int index);
    public override List<(string, string)> Localization => GeneralLocalization.Load("events", DesignId);
    public override string CustomInitialPortraitPath => GeneralEventArt.PathFor(DesignId);
    public override bool IsAllowed(IRunState runState) => runState.Players.Count == 1
        && runState.Players[0].Character is General && AllowsAct(runState.CurrentActIndex)
        && !runState.MapPointHistory.SelectMany(act => act).SelectMany(point => point.Rooms)
            .Any(room => room.ModelId == Id);

    protected EventOption Choice(string key, Func<Task>? action, params IHoverTip[] tips) =>
        new(this, action, $"{Id.Entry}.pages.INITIAL.options.{key}", tips);
    protected void Finish(string page) => SetEventFinished(PageDescription(page));
}
