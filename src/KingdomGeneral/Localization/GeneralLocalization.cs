using System.Reflection;
using System.Text.Json;

namespace KingdomGeneral.Localization;

internal static class GeneralLocalization
{
    public static List<(string, string)> Load(string resource = "characters")
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            $"KingdomGeneral.Localization.zhs.{resource}.json")
            ?? throw new InvalidOperationException("将军中文资源未嵌入程序集。");
        var entries = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidOperationException("将军中文资源为空。");
        return entries.Select(entry => (entry.Key, entry.Value)).ToList();
    }
}
