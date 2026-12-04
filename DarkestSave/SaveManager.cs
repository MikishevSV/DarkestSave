using System.IO;

namespace DarkestSave;

public static class SaveManager
{
    private const string LastSaveName = "LastSave";

    public static void Save(string gamePath, string storagePath)
    {
        var source = Normalize(gamePath, "Сохранения игры");
        var storage = Normalize(storagePath, "Хранилище");

        if (!Directory.Exists(source) || !Directory.EnumerateFiles(source).Any())
            throw new InvalidOperationException("Папка сохранений игры не найдена или пуста.");

        if (IsSameOrInside(storage, source) || IsSameOrInside(source, storage))
            throw new InvalidOperationException("Папки не должны совпадать или лежать друг в друге.");

        Directory.CreateDirectory(storage);

        var lastSave = Path.Combine(storage, LastSaveName);
        var temp = lastSave + ".tmp";

        if (Directory.Exists(temp))
            Directory.Delete(temp, recursive: true);   // остаток прошлой неудачи

        CopyDirectory(source, temp);

        if (Directory.Exists(lastSave))
        {
            // в имени архива — время, когда эта копия была сделана
            var created = Directory.GetCreationTime(lastSave);
            var archive = Path.Combine(storage, $"Save_{created:yyyyMMddHHmmssfff}");

            Directory.Move(lastSave, archive);
        }

        Directory.Move(temp, lastSave);

        // явно фиксируем время этой копии (иначе может унаследоваться старое)
        Directory.SetCreationTime(lastSave, DateTime.Now);
    }

    private static string Normalize(string path, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException($"Не заполнено поле «{fieldName}».");

        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Trim()));
    }

    private static bool IsSameOrInside(string path, string parent) =>
        (path + Path.DirectorySeparatorChar).StartsWith(
            Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);

        foreach (var file in Directory.GetFiles(from))
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));

        foreach (var dir in Directory.GetDirectories(from))
            CopyDirectory(dir, Path.Combine(to, Path.GetFileName(dir)));
    }

    public static string LastSavePath(string storagePath) =>
    Path.Combine(Normalize(storagePath, "Хранилище"), LastSaveName);

    public static void Load(string sourcePath, string gamePath, string storagePath)
    {
        var source = Normalize(sourcePath, "Копия");
        var game = Normalize(gamePath, "Сохранения игры");
        var storage = Normalize(storagePath, "Хранилище");

        if (!Directory.Exists(source) || !Directory.EnumerateFiles(source, "persist.*.json").Any())
            throw new InvalidOperationException("В выбранной папке нет сохранения игры.");

        // защита от случайной замены посторонней папки
        if (!Directory.Exists(game) ||
            !Path.GetFileName(game).StartsWith("profile_", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Папка сохранений игры должна быть вида profile_N.");

        if (IsSameOrInside(source, game) || IsSameOrInside(game, source) || IsSameOrInside(storage, game))
            throw new InvalidOperationException("Папки не должны совпадать или лежать друг в друге.");

        if (System.Diagnostics.Process.GetProcessesByName("Darkest").Length > 0)
            throw new InvalidOperationException("Сначала закройте игру.");

        // страховочная копия текущего состояния
        CopyDirectory(game, Path.Combine(storage, $"BeforeLoad_{DateTime.Now:yyyyMMddHHmmssfff}"));

        var incoming = game + ".incoming";
        var old = game + ".old";
        if (Directory.Exists(incoming)) Directory.Delete(incoming, true);
        if (Directory.Exists(old)) Directory.Delete(old, true);

        CopyDirectory(source, incoming);
        Directory.Move(game, old);
        try
        {
            Directory.Move(incoming, game);
        }
        catch
        {
            Directory.Move(old, game);   // откат
            throw;
        }
        Directory.Delete(old, true);
    }

}