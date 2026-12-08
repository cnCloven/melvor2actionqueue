using System.Diagnostics;
using System.Reflection;

namespace MelvorLauncher;

internal sealed class MainForm : Form
{
    private static readonly TimeSpan SteamHandoffGrace = TimeSpan.FromSeconds(15);

    private readonly Label _status;
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 500 };
    private Process? _game;
    private string? _processName;
    private DateTime? _goneSinceUtc;
    private bool _adoptedSteamProcess;

    internal MainForm()
    {
        Text = "Melvor 任务队列";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(760, 560);
        Font = new Font("Microsoft YaHei UI", 11F);

        _status = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "启动器已运行",
        };
        var located = ActiveActionQueue.GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables());
        var queue = new QueueForm(located) { Dock = DockStyle.Fill };
        queue.GameRunningProvider = () => FindRunningGame() != null;
        queue.HeightChanged += height => ClientSize = new Size(ClientSize.Width, Math.Max(560, height + _status.Height));
        Controls.Add(queue);
        Controls.Add(_status);
        ClientSize = new Size(760, Math.Max(560, queue.RequestedHeight + _status.Height));
        _watch.Tick += WatchGame;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        BeginInvoke(PrepareAndOpenGame);
    }

    private void PrepareAndOpenGame()
    {
        var executables = SteamLibraries.FindMelvorExecutables();
        if (executables.Count == 0)
        {
            _status.Text = "找不到 Melvor2.exe";
            return;
        }

        _processName = Path.GetFileNameWithoutExtension(executables[0]);
        var stuckShell = DropStaleShells();
        if (FindRunningGame() != null)
        {
            _status.Text = "游戏已在运行";
            InstallMod(Path.GetDirectoryName(executables[0])!);
            _watch.Start();
            return;
        }

        if (stuckShell)
        {
            _status.Text = "有卡住的 Melvor2 进程，结束不了";
            return;
        }

        var gameDir = Path.GetDirectoryName(executables[0])!;
        if (!InstallMod(gameDir))
            _status.Text = "安装队列 mod 失败，仍尝试启动游戏…";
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
            catch (Exception)
            {
                stuck = true;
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
        var target = Path.Combine(gameDir, "mods", "ActiveActionQueue");
        try
        {
            Directory.CreateDirectory(target);
            foreach (var suffix in new[] { ".dll", ".pdb", ".deps.json" })
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ActiveActionQueue" + suffix);
                if (stream == null)
                    continue;
                using var output = File.Create(Path.Combine(target, "ActiveActionQueue" + suffix));
                stream.CopyTo(output);
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void OpenGame(string game, string? appId)
    {
        _status.Text = "启动器已运行，正在打开游戏…";
        _processName = Path.GetFileNameWithoutExtension(game);
        if (string.IsNullOrEmpty(appId))
        {
            _status.Text = "读不出 Steam appid，无法经 Steam 启动";
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "steam://rungameid/" + appId,
                UseShellExecute = true,
            });
            _status.Text = "游戏已打开";
            _watch.Start();
        }
        catch (Exception ex)
        {
            _status.Text = "打开游戏失败：" + ex.Message;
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
        _status.Text = "游戏已退出，退出码 " + FormatExitCode(_game);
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
