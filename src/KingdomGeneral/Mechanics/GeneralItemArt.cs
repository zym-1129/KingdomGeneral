using Godot;

namespace KingdomGeneral.Mechanics;

// Immutable inventory resources only, shared by canonical/mutable models.
public static class GeneralItemArt
{
    public const string Prefix = "res://KingdomGeneral/items/";
    private static readonly Dictionary<string, string> ItemKeys = new()
    {
        ["GENERAL_RELIC_HAMMER_OF_AGES"] = "tear",
        ["GENERAL_RELIC_HAMMER_OF_AGES_AWAKENED"] = "corrupted-tear",
        ["GENERAL_RELIC_MJOLNIR"] = "elynie-sword",
        ["GENERAL_RELIC_TEAR_OF_ELYNIE"] = "ancient-hammer",
        ["GENERAL_RELIC_ANURIAN_CRYSTAL"] = "anurian-crystal",
        ["GENERAL_RELIC_SUN_GEM"] = "sun-gem",
        ["GENERAL_POTION_ELIXIR_OF_MIGHT"] = "magic-brew",
        ["GENERAL_POTION_FROZOTOV"] = "frozotov",
        ["GENERAL_POTION_CORRUPTED_POTION"] = "corrupted-potion"
    };
    private static readonly HashSet<string> Files = ItemKeys.Values
        .SelectMany(key => new[] { "small", "outline", "large" }.Select(v => key + "-" + v + ".png")).ToHashSet();
    private static readonly Dictionary<string, Texture2D> Textures = [];
    public static string PathFor(string designId, string variant)
    {
        var file = ItemKeys[designId] + "-" + variant + ".png";
        if (!Files.Contains(file)) throw new ArgumentOutOfRangeException(nameof(variant));
        return Prefix + file;
    }
    public static bool Owns(string path) => path.StartsWith(Prefix, StringComparison.Ordinal) && Files.Contains(path[Prefix.Length..]);
    public static byte[] Read(string file)
    {
        using var stream = typeof(GeneralItemArt).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.ItemArt." + file)
            ?? throw new InvalidDataException("Missing General item art: " + file);
        using var output = new MemoryStream(); stream.CopyTo(output); return output.ToArray();
    }
    public static Texture2D Texture(string path)
    {
        if (!Owns(path)) throw new ArgumentOutOfRangeException(nameof(path));
        if (Textures.TryGetValue(path, out var existing) && GodotObject.IsInstanceValid(existing)) return existing;
        using var image = new Image();
        if (image.LoadPngFromBuffer(Read(path[Prefix.Length..])) != Error.Ok) throw new InvalidDataException(path);
        var texture = ImageTexture.CreateFromImage(image);
        texture.TakeOverPath(path); Textures[path] = texture; return texture;
    }
    // Native inventory getters use ResourceLoader directly, including Exists() for
    // large art. Publish every texture before those getters can cache a fallback.
    public static void Register()
    {
        foreach (var file in Files) Texture(Prefix + file);
    }
}
