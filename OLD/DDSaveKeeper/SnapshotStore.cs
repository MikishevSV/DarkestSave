namespace DDSaveKeeper;

public sealed class SnapshotStore(string root)
{
    private const string AutoSuffix = "_auto";

    // Отдельная папка на каждый профиль, чтобы не восстановить чужой слот
    private string DirFor(string profile)
    {
        var id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(profile).ToLowerInvariant())))[..8];
        return Path.Combine(root, $"{Path.GetFileName(profile)}_{id}");
    }

    public List<string> List(string profile)
    {
        var dir = DirFor(profile);
        if (!Directory.Exists(dir)) return [];
        return Directory.GetDirectories(dir)
                        .Where(d => !d.EndsWith(".tmp"))
                        .OrderByDescending(Path.GetFileName)
                        .ToList();
    }

    public string Save(string profile, bool auto = false)
    {
        var name = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + (auto ? AutoSuffix : "");
        var target = Path.Combine(DirFor(profile), name);
        var tmp = target + ".tmp";
        Copy(profile, tmp);
        Directory.Move(tmp, target);   // недокопированный снимок не попадёт в список
        return target;
    }

    public void Restore(string snapshot, string profile)
    {
        if (!Directory.Exists(snapshot))
            throw new DirectoryNotFoundException(snapshot);

        Save(profile, auto: true);     // страховка от ошибочного нажатия

        var incoming = profile + ".incoming";
        var old = profile + ".old";
        if (Directory.Exists(incoming)) Directory.Delete(incoming, true);
        if (Directory.Exists(old)) Directory.Delete(old, true);

        Copy(snapshot, incoming);
        Directory.Move(profile, old);
        try
        {
            Directory.Move(incoming, profile);
        }
        catch
        {
            Directory.Move(old, profile);
            throw;
        }
        Directory.Delete(old, true);
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from))
        {
            var dest = Path.Combine(to, Path.GetFileName(file));
            File.Copy(file, dest);
            // Свежая дата изменения: файл считается новой версией
            File.SetLastWriteTime(dest, DateTime.Now);
        }
        foreach (var dir in Directory.GetDirectories(from))
            Copy(dir, Path.Combine(to, Path.GetFileName(dir)));
    }
}
