using Godot;

namespace KingdomGeneral.Mechanics;

// Approved full illustrations, unchanged; the native event layout owns their display.
public static class GeneralEventArt
{
    public const string Prefix = "res://KingdomGeneral/events/";
    private static readonly Dictionary<string, string> Files = new()
    {
        ["GENERAL_EVENT_UMBRA_SEAL"] = "umbra-seal.png",
        ["GENERAL_EVENT_OVERSEER_BATTLE"] = "overseer-battle.png"
    };
    private static readonly Dictionary<string, Texture2D> Textures = [];
    public static string PathFor(string designId) => Prefix + Files[designId];
    public static bool Owns(string path) => Files.Values.Any(file => path == Prefix + file);
    public static byte[] Read(string file)
    {
        using var stream = typeof(GeneralEventArt).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.EventArt." + file)
            ?? throw new InvalidDataException("Missing General event art: " + file);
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
    public static void Register()
    {
        foreach (var file in Files.Values) Texture(Prefix + file);
    }
}
