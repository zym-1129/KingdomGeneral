using System.Reflection;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

// v0.113 moved deterministic selectors from CardSelectCmd into RunManager.
// Use its native stack with the players created by this isolated fixture.
internal sealed class TestPlayerCollection : IPlayerCollection
{
    private static readonly TestPlayerCollection Instance = new();
    private readonly List<Player> _players = [];
    public IReadOnlyList<Player> Players => _players;
    public int GetPlayerSlotIndex(Player player) => _players.IndexOf(player);
    public Player? GetPlayer(ulong netId) => _players.LastOrDefault(p => p.NetId == netId);

    public static Player Register(Player player)
    {
        Instance._players.Add(player);
        if (RunManager.Instance.CardSelectorStack is null)
            typeof(RunManager).GetProperty(nameof(RunManager.CardSelectorStack))!
                .SetValue(RunManager.Instance, new CardSelectorStack(Instance));
        return player;
    }
}
