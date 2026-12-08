using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using ActiveActionQueue;

namespace MelvorLauncher;

internal sealed class MainForm : Form
{
    private static readonly TimeSpan SteamHandoffGrace = TimeSpan.FromSeconds(15);

    private readonly QueueForm _queue;
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 500 };
    private Process? _game;
    private string? _processName;
    private string? _gameDir;
    private DateTime? _goneSinceUtc;
    private bool _adoptedSteamProcess;
    private int _mirrorTick;

    internal MainForm()
    {
        Text = "Melvor 任务队列";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(760, 560);
        Font = new Font("Microsoft YaHei UI", 11F);

        var located = ActiveActionQueue.GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables());
        _queue = new QueueForm(located) { Dock = DockStyle.Fill };
        _queue.StatusText = "启动器已运行";
        _queue.GameRunningProvider = () => FindRunningGame() != null;
        Controls.Add(_queue);
        _watch.Tick += WatchGame;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var on = 1;
        if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        BeginInvoke(PrepareAndOpenGame);
    }

    private void PrepareAndOpenGame()
    {
        var executables = SteamLibraries.FindMelvorExecutables();
        RunLog.Line("找到 Melvor2.exe " + executables.Count + " 份" + (executables.Count > 0 ? " 第一份 " + executables[0] : ""));
        if (executables.Count == 0)
        {
            _queue.StatusText = "找不到 Melvor2.exe";
            return;
        }

        _processName = Path.GetFileNameWithoutExtension(executables[0]);
        _gameDir = Path.GetDirectoryName(executables[0]);
        var stuckShell = DropStaleShells();
        var hadLoader = LoaderInstall.IsReady(_gameDir!);
        if (FindRunningGame() != null)
        {
            if (!InstallMod(_gameDir!))
                _queue.StatusText = LoaderInstall.IsReady(_gameDir!) ? "安装队列 mod 失败" : LoaderInstall.MissingReason;
            else if (!hadLoader)
                _queue.StatusText = "加载器刚装上，关掉游戏再从启动器打开";
            else
                _queue.StatusText = "游戏已在运行";
            RunLog.MirrorMod(_gameDir);
            _watch.Start();
            return;
        }

        if (stuckShell)
        {
            _queue.StatusText = "有卡住的 Melvor2 进程，结束不了";
            RunLog.Line("空壳进程结束不了，没有启动游戏");
            return;
        }

        if (!InstallMod(_gameDir!))
        {
            _queue.StatusText = LoaderInstall.IsReady(_gameDir!)
                ? "安装队列 mod 失败，仍尝试启动游戏…"
                : LoaderInstall.MissingReason;
            if (!LoaderInstall.IsReady(_gameDir!))
                return;
        }

        OpenGame(executables[0], SteamLibraries.AppIdForExecutable(executables[0]));
    }

    private static bool DropStaleShells()
    {
        var stuck = false;
        foreach (var process in Process.GetProcessesByName("Melvor2"))
        {
            try
            {
                if (IsStaleShell(process))
                    process.Kill();
            }
            catch (Exception ex)
            {
                stuck = true;
                RunLog.Line("结束空壳进程失败 " + ex.GetType().Name);
            }
            finally
            {
                process.Dispose();
            }
        }

        return stuck;
    }

    private static bool InstallMod(string gameDir)
    {
        if (!EnsureLoader(gameDir))
            return false;

        var target = Path.Combine(gameDir, "mods", "ActiveActionQueue");
        try
        {
            Directory.CreateDirectory(target);
            var wroteDll = false;
            foreach (var suffix in new[] { ".dll", ".pdb", ".deps.json" })
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ActiveActionQueue" + suffix);
                if (stream == null)
                {
                    RunLog.Line("内嵌资源缺失 ActiveActionQueue" + suffix);
                    continue;
                }

                var path = Path.Combine(target, "ActiveActionQueue" + suffix);
                using (var output = File.Create(path))
                    stream.CopyTo(output);
                if (suffix == ".dll")
                    wroteDll = true;
                RunLog.Line("写入 " + path + " " + new FileInfo(path).Length + " 字节");
            }

            return wroteDll;
        }
        catch (Exception ex)
        {
            RunLog.Line("安装模组失败 " + ex.GetType().Name + " " + ex.Message);
            return false;
        }
    }

    private static bool EnsureLoader(string gameDir)
    {
        if (LoaderInstall.IsReady(gameDir))
        {
            RunLog.Line("游戏目录 " + gameDir + " 加载器 在");
            return true;
        }

        var temp = Path.Combine(Path.GetTempPath(), "MelvorQueueLauncher-loader");
        try
        {
            if (Directory.Exists(temp))
                Directory.Delete(temp, true);
            if (!LoaderInstall.Extract(Assembly.GetExecutingAssembly(), temp))
            {
                RunLog.Line("启动器里没有加载器");
                return false;
            }

            var result = LoaderInstall.CopyFrom(gameDir, temp);
            if (!result.Ok)
            {
                RunLog.Line("安装加载器失败 " + result.Error);
                return false;
            }

            RunLog.Line("游戏目录 " + gameDir + " 加载器 已装上");
            return true;
        }
        catch (Exception ex)
        {
            RunLog.Line("安装加载器失败 " + ex.GetType().Name + " " + ex.Message);
            return false;
        }
    }

    private void OpenGame(string game, string? appId)
    {
        _queue.StatusText = "启动器已运行，正在打开游戏…";
        _processName = Path.GetFileNameWithoutExtension(game);
        if (string.IsNullOrEmpty(appId))
        {
            _queue.StatusText = "读不出 Steam appid，无法经 Steam 启动";
            RunLog.Line("读不出 appid " + game);
            return;
        }

        try
        {
            RunLog.Line("经 Steam 打开 appid=" + appId);
            Process.Start(new ProcessStartInfo
            {
                FileName = "steam://rungameid/" + appId,
                UseShellExecute = true,
            });
            _queue.StatusText = "游戏已打开";
            _watch.Start();
        }
        catch (Exception ex)
        {
            _queue.StatusText = "打开游戏失败：" + ex.Message;
            RunLog.Line("打开游戏失败 " + ex.GetType().Name + " " + ex.Message);
        }
    }

    private void WatchGame(object? sender, EventArgs e)
    {
        Process? running = FindRunningGame();
        if (running != null)
        {
            _goneSinceUtc = null;
            if (!ReferenceEquals(running, _game))
            {
                _game?.Dispose();
                _game = running;
                _adoptedSteamProcess = true;
                RunLog.Line("游戏进程出现 pid=" + TryGetId(running) + " 内存MB=" + running.WorkingSet64 / (1024 * 1024));
                RunLog.MirrorMod(_gameDir);
            }

            if (++_mirrorTick >= 30)
            {
                _mirrorTick = 0;
                RunLog.MirrorMod(_gameDir);
            }

            return;
        }

        // Steam 先退出本次拉起的进程，再另起一个同名进程。这段空窗不要当成游戏已退出。
        if (!_adoptedSteamProcess)
        {
            _goneSinceUtc ??= DateTime.UtcNow;
            if (DateTime.UtcNow - _goneSinceUtc < SteamHandoffGrace)
            {
                return;
            }
        }

        _watch.Stop();
        var code = FormatExitCode(_game);
        RunLog.Line("游戏已退出 退出码 " + code);
        RunLog.MirrorMod(_gameDir);
        _queue.StatusText = "游戏已退出，退出码 " + code;
    }

    private Process? FindRunningGame()
    {
        if (IsAlive(_game))
        {
            return _game;
        }

        if (string.IsNullOrEmpty(_processName))
        {
            return null;
        }

        int previousId = TryGetId(_game);
        Process? found = null;
        foreach (Process process in Process.GetProcessesByName(_processName))
        {
            if (found == null && process.Id != previousId && IsAlive(process))
            {
                found = process;
                continue;
            }

            process.Dispose();
        }

        return found;
    }

    private static bool IsAlive(Process? process)
    {
        if (process == null)
        {
            return false;
        }

        try
        {
            if (process.HasExited)
                return false;
            // 刚拉起的进程工作集还很小，也算活着；挂了一分钟以上仍只有空壳大小的，不当成游戏。
            if (process.WorkingSet64 >= 1024 * 1024)
                return true;
            return DateTime.Now - process.StartTime < TimeSpan.FromMinutes(1);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool IsStaleShell(Process process)
    {
        try
        {
            return !process.HasExited
                && process.WorkingSet64 < 1024 * 1024
                && DateTime.Now - process.StartTime >= TimeSpan.FromMinutes(1);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static int TryGetId(Process? process)
    {
        if (process == null)
        {
            return -1;
        }

        try
        {
            return process.Id;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    private static string FormatExitCode(Process? process)
    {
        if (process == null)
        {
            return "未知";
        }

        try
        {
            return process.HasExited ? process.ExitCode.ToString() : "未知";
        }
        catch (Exception)
        {
            return "未知";
        }
    }
}
