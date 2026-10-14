namespace KingdomGeneral.Mechanics;

// A node-owned presentation state, never combat logic or saved gameplay state.
public sealed class GeneralCharacterAnimationState
{
    public string Clip { get; private set; } = "idle_loop";
    public bool Dead => Clip == "die";
    public static string Idle(int hp, int maxHp) => hp <= maxHp * 0.25 ? "low_health_loop" : "idle_loop";

    public bool Trigger(string trigger, int hp, int maxHp)
    {
        if (Dead && trigger is not ("Idle" or "Revive" or "Dead")) return false;
        if (hp <= 0 && trigger != "Dead") return false;
        var clip = trigger switch
        {
            "Idle" or "Revive" => Idle(hp, maxHp),
            "Attack" => "attack",
            "Cast" or "PowerUp" => "cast",
            "Hit" => "hurt",
            "Dead" => "die",
            "Relaxed" => "relaxed_loop",
            _ => null
        };
        if (clip is null) return false;
        Clip = clip;
        return true;
    }

    public bool RefreshHealth(int hp, int maxHp)
    {
        if (hp <= 0 || Clip is not ("idle_loop" or "low_health_loop")) return false;
        var next = Idle(hp, maxHp);
        if (next == Clip) return false;
        Clip = next;
        return true;
    }

    public bool Finish(int hp, int maxHp)
    {
        if (hp <= 0 || Clip is not ("attack" or "cast" or "hurt")) return false;
        Clip = Idle(hp, maxHp);
        return true;
    }
}
