using System.Diagnostics;
using System.Reflection;
using ActiveActionQueue;
using MelvorLauncher;

namespace MelvorQueueInstall;

internal static class Program
{
    const long LogCleanupThresholdBytes = 5L * 1024 * 1024;

    static readonly string[] ModNames = { "ActiveActionQueue" };
    static readonly string[] ModFiles = { ".dll", ".pdb", ".deps.json" };

    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("Melvor Idle 2 任务队列安装程序");
        Console.WriteLine();

        var executables = SteamLibraries.FindMelvorExecutables();
        if (executables.Count == 0)
        {
            Console.WriteLine("错误：没找到 Melvor2.exe（未安装或 Steam 库不可读）");
            return 1;
        }

        var gameDir = Path.GetDirectoryName(executables[0])!;
        Console.WriteLine("游戏目录: " + gameDir);
        if (executables.Count > 1)
            Console.WriteLine("提示：找到多份安装，使用第一份");

        if (Process.GetProcessesByName("Melvor2").Length > 0)
        {
            Console.WriteLine("错误：游戏正在运行，请先关闭 Melvor2.exe 再安装");
            return 1;
        }

        var modsRoot = Path.Combine(gameDir, "mods");
        var installed = 0;
        foreach (var name in ModNames)
        {
            if (InstallMod(modsRoot, name))
                installed++;
        }

        var cleaned = CleanupLogs(modsRoot);
        var disabled = DisableBrokenArtifact(modsRoot);

        if (!EnsureLoader(gameDir))
            return 1;

        Console.WriteLine();
        Console.WriteLine($"完成：安装/更新 {installed}/{ModNames.Length} 个 mod，清理日志 {cleaned} 个，禁用坏文件 {disabled} 个");
        return 0;
    }

    static bool EnsureLoader(string gameDir)
    {
        if (LoaderInstall.IsReady(gameDir))
        {
            Console.WriteLine("加载器已在");
            return true;
        }

        var temp = Path.Combine(Path.GetTempPath(), "MelvorQueueInstall-loader");
        try
        {
            if (Directory.Exists(temp))
                Directory.Delete(temp, true);
            if (!LoaderInstall.Extract(Assembly.GetExecutingAssembly(), temp))
            {
                Console.WriteLine("错误：这个安装包里没有加载器");
                return false;
            }

            var result = LoaderInstall.CopyFrom(gameDir, temp);
            if (!result.Ok)
            {
                Console.WriteLine("错误：安装加载器失败 " + result.Error);
                return false;
            }

            Console.WriteLine("已安装加载器");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine("错误：安装加载器失败 " + ex.GetType().Name + " " + ex.Message);
            return false;
        }
    }

    static bool InstallMod(string modsRoot, string name)
    {
        var target = Path.Combine(modsRoot, name);
        try
        {
            Directory.CreateDirectory(target);
            foreach (var suffix in ModFiles)
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name + suffix);
                if (stream == null)
                {
                    Console.WriteLine($"错误：内嵌资源缺失 {name + suffix}");
                    return false;
                }

                using var output = File.Create(Path.Combine(target, name + suffix));
                stream.CopyTo(output);
            }

            Console.WriteLine($"已安装 {name}");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"错误：安装 {name} 失败 {ex.GetType().Name}");
            return false;
        }
    }

    static int CleanupLogs(string modsRoot)
    {
        var cleaned = 0;
        foreach (var name in ModNames)
        {
            var dir = Path.Combine(modsRoot, name);
            if (!Directory.Exists(dir))
                continue;
            foreach (var log in Directory.EnumerateFiles(dir, "*.log"))
            {
                try
                {
                    if (new FileInfo(log).Length < LogCleanupThresholdBytes)
                        continue;
                    var backup = log + ".bak-" + DateTime.Now.ToString("yyyyMMdd");
                    File.Move(log, backup, overwrite: true);
                    Console.WriteLine($"已清理超大日志 {Path.GetFileName(log)} -> {Path.GetFileName(backup)}");
                    cleaned++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"错误：清理日志失败 {Path.GetFileName(log)} {ex.GetType().Name}");
                }
            }
        }

        return cleaned;
    }

    static int DisableBrokenArtifact(string modsRoot)
    {
        var broken = Path.Combine(modsRoot, "broken", "not-an-assembly.dll");
        if (!File.Exists(broken))
            return 0;
        try
        {
            File.Move(broken, broken + ".disabled", overwrite: true);
            Console.WriteLine("已禁用 broken/not-an-assembly.dll（加载器报错来源）");
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"错误：禁用坏文件失败 {ex.GetType().Name}");
            return 0;
        }
    }
}
