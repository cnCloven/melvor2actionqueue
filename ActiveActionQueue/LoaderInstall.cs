using System.IO.Compression;
using System.Reflection;

namespace ActiveActionQueue;

public sealed record LoaderInstallResult(bool Ok, string? Error)
{
    public static LoaderInstallResult Done() => new(true, null);

    public static LoaderInstallResult Fail(string error) => new(false, error);
}

public static class LoaderInstall
{
    public const string FolderName = "data_MelvorLoader_windows_x86_64";
    public const string DllName = "MelvorLoader.dll";
    public const string OverrideName = "override.cfg";
    public const string ResourceName = "loaderpayload.zip";
    public const string MissingReason = "没有装上加载器，队列模组进不了游戏";

    public static bool IsReady(string gameDir)
        => File.Exists(Path.Combine(gameDir, OverrideName))
           && File.Exists(Path.Combine(gameDir, FolderName, DllName));

    public static LoaderInstallResult CopyFrom(string gameDir, string payloadRoot)
    {
        var sourceDll = Path.Combine(payloadRoot, FolderName, DllName);
        var sourceCfg = Path.Combine(payloadRoot, OverrideName);
        if (!File.Exists(sourceDll) || !File.Exists(sourceCfg))
            return LoaderInstallResult.Fail("加载器产物不完整");

        var sourceDir = Path.Combine(payloadRoot, FolderName);
        foreach (var file in Directory.EnumerateFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceDir, file);
            if (relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || relative == "..")
                continue;
            var dest = Path.Combine(gameDir, FolderName, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
        }

        File.Copy(sourceCfg, Path.Combine(gameDir, OverrideName), overwrite: true);
        return IsReady(gameDir) ? LoaderInstallResult.Done() : LoaderInstallResult.Fail("加载器没写全");
    }

    public static bool Extract(Assembly assembly, string destRoot)
    {
        using var packed = assembly.GetManifestResourceStream(ResourceName);
        if (packed == null)
            return false;
        using var buffer = new MemoryStream();
        packed.CopyTo(buffer);
        buffer.Position = 0;
        return ExtractZip(buffer, destRoot);
    }

    public static bool ExtractZip(Stream zip, string destRoot)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue;
            var relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            if (relative.Split(Path.DirectorySeparatorChar).Contains(".."))
                continue;
            var dest = Path.Combine(destRoot, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);
        }

        return File.Exists(Path.Combine(destRoot, OverrideName))
            && File.Exists(Path.Combine(destRoot, FolderName, DllName));
    }
}
