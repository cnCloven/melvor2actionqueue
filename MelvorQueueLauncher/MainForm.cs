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
        ClientSize = new Size(460, 200);
        Font = new Font("Microsoft YaHei UI", 11F);

        _status = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "启动器已运行",
        };
        var queue = new Button
        {
            Text = "主动作队列",
            Dock = DockStyle.Bottom,
            Height = 36,
        };
        queue.Click += (_, _) => ShowQueue();
        Controls.Add(_status);
        Controls.Add(queue);
        _watch.Tick += WatchGame;
    }

    private QueueForm? _queue;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ShowQueue();
        BeginInvoke(PrepareAndOpenGame);
    }

    private void ShowQueue()
    {
        if (_queue is { IsDisposed: false })
        {
            _queue.Activate();
            return;
        }

        var located = ActiveActionQueue.GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables());
        _queue = new QueueForm(located);
        _queue.Show(this);
    }

    private void PrepareAndOpenGame()
    {
        var executables = SteamLibraries.FindMelvorExecutables();
        if (executables.Count == 0)
        {
            _status.Text = "找不到 Melvor2.exe";
            return;
        }

        if (Process.GetProcessesByName("Melvor2").Length > 0)
        {
            _status.Text = "游戏已在运行，跳过安装";
            return;
        }

        var gameDir = Path.GetDirectoryName(executables[0])!;
        if (!InstallMod(gameDir))
            _status.Text = "安装队列 mod 失败，仍尝试启动游戏…";
        OpenGame(executables[0]);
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

    private void OpenGame(string game)
    {
        _status.Text = "启动器已运行，正在打开游戏…";
        _processName = Path.GetFileNameWithoutExtension(game);
        try
        {
            _game = Process.Start(new ProcessStartInfo
            {
                FileName = game,
                WorkingDirectory = Path.GetDirectoryName(game)!,
                UseShellExecute = false,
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
            return !process.HasExited;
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
