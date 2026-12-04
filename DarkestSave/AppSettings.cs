using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DarkestSave;

public class AppSettings
{
    public string GameSavePath { get; set; } = "";
    public string BackupPath { get; set; } = "";

    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DarkestSave", "settings.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // чтобы кириллица в путях не превращалась в \u0410...
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static AppSettings Load()
    {
        if (!File.Exists(FilePath)) return new AppSettings();

        return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options)
               ?? new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Options));
    }
}