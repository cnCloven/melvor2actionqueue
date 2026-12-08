namespace MelvorLauncher;

internal static class RunLog
{
    const int LauncherLimit = 2 * 1024 * 1024;
    const int ModTailBytes = 400 * 1024;

    static readonly object Gate = new();
    static string? _last;

    public static string DirectoryPath => Path.Combine(AppContext.BaseDirectory, "logs");

    public static string LauncherPath => Path.Combine(DirectoryPath, "launcher.log");

    public static void Line(string text)
    {
        var clean = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
        if (clean.Length == 0 || clean == _last)
            return;
        _last = clean;
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ") + clean + Environment.NewLine;
            lock (Gate)
            {
                Trim(LauncherPath);
                File.AppendAllText(LauncherPath, line);
            }
        }
        catch (Exception)
        {
        }
    }

    public static void MirrorMod(string? gameDir)
    {
        if (string.IsNullOrEmpty(gameDir))
            return;
        var modDir = Path.Combine(gameDir, "mods", "ActiveActionQueue");
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            CopyTail(Path.Combine(modDir, "ActiveActionQueue.log"), Path.Combine(DirectoryPath, "mod.log"));
            CopySmall(Path.Combine(modDir, "status.txt"), Path.Combine(DirectoryPath, "mod-status.txt"));
            CopySmall(Path.Combine(modDir, "plans.json"), Path.Combine(DirectoryPath, "plans.json"));
        }
        catch (Exception ex)
        {
            Line("复制模组日志失败 " + ex.GetType().Name);
        }
    }

    static void CopySmall(string source, string target)
    {
        if (!File.Exists(source))
            return;
        var info = new FileInfo(source);
        if (info.Length > 1024 * 1024)
            return;
        File.Copy(source, target, overwrite: true);
    }

    static void CopyTail(string source, string target)
    {
        if (!File.Exists(source))
            return;
        using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var length = input.Length;
        var take = length > ModTailBytes ? ModTailBytes : length;
        if (take < length)
            input.Seek(length - take, SeekOrigin.Begin);
        using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.Read);
        var header = "摘自 " + source + " 共 " + length + " 字节" + (take < length ? "，下面是末尾" : "") + Environment.NewLine;
        var bytes = System.Text.Encoding.UTF8.GetBytes(header);
        output.Write(bytes);
        input.CopyTo(output);
    }

    static void Trim(string path)
    {
        if (!File.Exists(path))
            return;
        if (new FileInfo(path).Length < LauncherLimit)
            return;
        var older = path + ".1";
        File.Copy(path, older, overwrite: true);
        File.WriteAllText(path, "");
    }
}
