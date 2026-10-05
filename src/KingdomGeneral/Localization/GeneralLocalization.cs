using System.Reflection;
using System.Text.Json;

namespace KingdomGeneral.Localization;

internal static class GeneralLocalization
{
    public static List<(string, string)> Load(string resource = "characters", string? section = null)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            $"KingdomGeneral.Localization.zhs.{resource}.json")
            ?? throw new InvalidOperationException("将军中文资源未嵌入程序集。");
        using var document = JsonDocument.Parse(stream);
        var content = section is null ? document.RootElement : document.RootElement.GetProperty(section);
        var entries = content.Deserialize<Dictionary<string, string>>()
            ?? throw new InvalidOperationException("将军中文资源为空。");
        return entries.Select(entry => (entry.Key, entry.Value)).ToList();
    }
}
