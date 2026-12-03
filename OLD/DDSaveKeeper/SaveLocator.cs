using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DDSaveKeeper;

public static class SaveLocator
{
    private const string AppId = "262060";

    public static bool IsProfileDir(string path) =>
        Regex.IsMatch(Path.GetFileName(path), @"^profile_\d+$", RegexOptions.IgnoreCase);

    public static List<string> FindProfiles() =>
        Roots().Where(Directory.Exists)
               .SelectMany(Directory.GetDirectories)
               .Where(d => IsProfileDir(d) && Directory.EnumerateFiles(d, "persist.*.json").Any())
               .ToList();

    private static IEnumerable<string> Roots()
    {
        // Версии без Steam Cloud
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Darkest");

        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is not string steam)
            yield break;

        var userdata = Path.Combine(Path.GetFullPath(steam), "userdata");
        if (!Directory.Exists(userdata)) yield break;

        foreach (var user in Directory.GetDirectories(userdata))
            yield return Path.Combine(user, AppId, "remote");
    }
}
