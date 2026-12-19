using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using ActiveActionQueue;

namespace MelvorLauncher;

internal sealed class MainForm : Form
{
    // 见过 Steam 先丢掉一个很小的 Melvor2，大约 20 秒后才出现真正的游戏进程。
    private static readonly TimeSpan SteamHandoffGrace = TimeSpan.FromSeconds(30);

    private readonly QueueForm _queue;
    private readonly FarmPage _farm;
    private readonly CombatPage _combat;
    private static readonly Color Ink = Color.FromArgb(22, 24, 29);
    private static readonly Color Line = Color.FromArgb(42, 46, 55);
    private static readonly Color InkText = Color.FromArgb(230, 232, 238);
    private static readonly Color Ash = Color.FromArgb(139, 145, 157);
    private static readonly Color GreenLine = Color.FromArgb(62, 207, 142);

    private readonly Button _queueTab = new() { Text = "队列" };
    private readonly Button _farmTab = new() { Text = "农务" };
    private readonly Button _combatTab = new() { Text = CombatConfig.Title };
    private readonly Button _about = new()
    {
        Text = "关于",
        FlatStyle = FlatStyle.Flat,
        UseVisualStyleBackColor = false,
        BackColor = Color.FromArgb(230, 232, 238),
        ForeColor = Color.FromArgb(22, 24, 29),
        Width = 64,
        Height = 28,
        Anchor = AnchorStyles.Top | AnchorStyles.Right,
    };
    private const string GuideUrl = "https://bili2233.cn/MT6lryV";
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 500 };
    private Process? _game;
    private string? _processName;
    private string? _gameDir;
    private DateTime? _goneSinceUtc;
    private bool _notedGone;
    private int _mirrorTick;
    private bool _modReady;
    private int _modRetryIn;
    private const string ModHeld = "关掉游戏再从启动器打开，队列模组才能换上";

    internal MainForm()
    {
        Text = "Melvor 任务队列";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        ClientSize = new Size(760, 560);
        // 不能缩得比默认更小，否则右边的选项又会挤成截图里那样。
        MinimumSize = SizeFromClientSize(new Size(760, 560));
        Font = new Font("Microsoft YaHei UI", 11F);
        BackColor = Ink;

        var located = ActiveActionQueue.GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables());
        _queue = new QueueForm(located) { Dock = DockStyle.Fill };
        _queue.StatusText = "启动器已运行";
        _queue.GameRunningProvider = GameIsRunning;
        _queue.OpenConfig = () => ShowPage(ShellPage.Combat);
        _farm = new FarmPage(located) { Dock = DockStyle.Fill, Visible = false };
        _combat = new CombatPage(located) { Dock = DockStyle.Fill, Visible = false };
        var tabs = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Ink,
            Padding = new Padding(8, 6, 80, 0),
            Margin = new Padding(0),
        };
        foreach (var tab in new[] { _queueTab, _farmTab, _combatTab })
        {
            tab.FlatStyle = FlatStyle.Flat;
            tab.UseVisualStyleBackColor = false;
            tab.Font = Font;
            tab.Height = 32;
            tab.Width = TextRenderer.MeasureText(tab.Text, tab.Font).Width + 28;
            tab.Margin = new Padding(0);
            tab.FlatAppearance.BorderSize = 0;
            tab.Controls.Add(new Panel { Height = 2, Dock = DockStyle.Bottom });
            tabs.Controls.Add(tab);
        }
        var tabBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Ink };
        _about.Font = Font;
        _about.FlatAppearance.BorderSize = 0;
        _about.Location = new Point(tabBar.Width - _about.Width - 10, 6);
        _about.Click += (_, _) => ShowAbout();
        tabBar.Resize += (_, _) => _about.Left = tabBar.ClientSize.Width - _about.Width - 10;
        tabBar.Controls.Add(tabs);
        tabBar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Line });
        tabBar.Controls.Add(_about);
        _queueTab.Click += (_, _) => ShowPage(ShellPage.Queue);
        _farmTab.Click += (_, _) => ShowPage(ShellPage.Farm);
        _combatTab.Click += (_, _) => ShowPage(ShellPage.Combat);
        Controls.Add(_queue);
        Controls.Add(_farm);
        Controls.Add(_combat);
        Controls.Add(tabBar);
        MarkTabs(ShellPage.Queue);
        _watch.Tick += WatchGame;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        MinimumSize = SizeFromClientSize(new Size(760, 560));
        var on = 1;
        if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    internal void ShowPage(ShellPage page)
    {
        _queue.Visible = ShellPages.Visible(page, ShellPage.Queue);
        _farm.Visible = ShellPages.Visible(page, ShellPage.Farm);
        _combat.Visible = ShellPages.Visible(page, ShellPage.Combat);
        if (page == ShellPage.Farm)
        {
            _farm.BringToFront();
            _farm.RefreshPlots();
        }
        else if (page == ShellPage.Combat)
        {
            _combat.BringToFront();
            _combat.RefreshFight();
        }
        else
            _queue.BringToFront();
        MarkTabs(page);
    }

    private void ShowAbout()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";
        using var dialog = new Form
        {
            Text = "关于",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(520, 150),
            Font = Font,
            BackColor = Ink,
            ForeColor = InkText,
        };
        dialog.Controls.Add(new Label
        {
            AutoSize = false,
            Location = new Point(20, 16),
            Size = new Size(480, 52),
            ForeColor = InkText,
            BackColor = Ink,
            Text = "作者：只有超解才能击倒大树\n版本号：" + version,
        });
        const string prefix = "指引链接：";
        const string title = "【melvor idle2(梅尔沃放置2)任务队列-哔哩哔哩】";
        var link = new LinkLabel
        {
            AutoSize = false,
            Location = new Point(20, 74),
            Size = new Size(480, 56),
            LinkColor = GreenLine,
            ActiveLinkColor = Color.White,
            VisitedLinkColor = GreenLine,
            BackColor = Ink,
            Text = prefix + title + "\n" + GuideUrl,
        };
        link.Links.Add(prefix.Length, title.Length, GuideUrl);
        link.Links.Add(prefix.Length + title.Length + 1, GuideUrl.Length, GuideUrl);
        link.LinkClicked += (_, e) => OpenGuide(e.Link?.LinkData as string ?? GuideUrl);
        dialog.Controls.Add(link);
        dialog.ShowDialog(this);
    }

    private static void OpenGuide(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            RunLog.Line("打不开指引链接 " + ex.Message);
        }
    }

    private void MarkTabs(ShellPage page)
    {
        PaintTab(_queueTab, page == ShellPage.Queue);
        PaintTab(_farmTab, page == ShellPage.Farm);
        PaintTab(_combatTab, page == ShellPage.Combat);
    }

    private static void PaintTab(Button tab, bool on)
    {
        tab.BackColor = Ink;
        tab.ForeColor = on ? InkText : Ash;
        var bar = tab.Controls.OfType<Panel>().First();
        bar.BackColor = on ? GreenLine : Ink;
    }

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
            _modReady = InstallMod(_gameDir!);
            if (!_modReady)
                ModNotReady(LoaderInstall.IsReady(_gameDir!) ? ModHeld : LoaderInstall.MissingReason);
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

        _modReady = InstallMod(_gameDir!);
        if (!_modReady)
        {
            ModNotReady(LoaderInstall.IsReady(_gameDir!) ? ModHeld : LoaderInstall.MissingReason);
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

    private void ModNotReady(string reason)
    {
        _modReady = false;
        _queue.StatusText = reason;
        _farm.Blocked(reason);
        _combat.Blocked(reason);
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

    private bool GameIsRunning()
    {
        var running = FindRunningGame();
        if (running == null)
            return false;
        if (!ReferenceEquals(running, _game))
            running.Dispose();
        return true;
    }

    private void WatchGame(object? sender, EventArgs e)
    {
        Process? running = FindRunningGame();
        if (running != null)
        {
            _goneSinceUtc = null;
            _notedGone = false;
            if (!ReferenceEquals(running, _game))
            {
                _game?.Dispose();
                _game = running;
                RunLog.Line("游戏进程出现 pid=" + TryGetId(running) + " 内存MB=" + WorkingMegabytes(running));
                RunLog.MirrorMod(_gameDir);
                _queue.StatusText = _modReady ? "游戏运行中" : ModHeld;
            }

            if (_combat.Visible)
                _combat.RefreshFight();
            if (++_mirrorTick >= 30)
            {
                _mirrorTick = 0;
                RunLog.MirrorMod(_gameDir);
            }

            return;
        }

        if (!_modReady && _gameDir != null && _modRetryIn-- <= 0)
        {
            _modRetryIn = 20;
            if (_modReady = InstallMod(_gameDir))
            {
                _farm.Blocked(null);
                _combat.Blocked(null);
                _queue.StatusText = "队列模组已换上，从启动器打开游戏";
            }
        }

        // 换进程的空窗不要写成已退出，监视也不要停，晚出现的进程还得接上。
        _goneSinceUtc ??= DateTime.UtcNow;
        if (DateTime.UtcNow - _goneSinceUtc < SteamHandoffGrace)
            return;

        if (_notedGone)
            return;

        _notedGone = true;
        if (_game == null)
        {
            RunLog.Line("Steam 还没把游戏拉起来");
            _queue.StatusText = "Steam 还没把游戏拉起来";
        }
        else
        {
            RunLog.Line("游戏已退出 退出码 " + FormatExitCode(_game));
            RunLog.MirrorMod(_gameDir);
            _queue.StatusText = "游戏未在运行";
        }
    }

    private Process? FindRunningGame()
    {
        if (string.IsNullOrEmpty(_processName))
            return IsAlive(_game) ? _game : null;

        Process? best = null;
        long bestSet = -1;
        foreach (Process process in Process.GetProcessesByName(_processName))
        {
            if (!IsAlive(process))
            {
                process.Dispose();
                continue;
            }

            var set = TryWorkingSet(process);
            if (best != null && set <= bestSet)
            {
                process.Dispose();
                continue;
            }

            best?.Dispose();
            best = process;
            bestSet = set;
        }

        if (best == null)
            return null;

        // 同一个进程沿用原来的句柄，避免每半秒都换一个新对象。
        var bestId = TryGetId(best);
        if (bestId >= 0 && _game != null && TryGetId(_game) == bestId && IsAlive(_game))
        {
            best.Dispose();
            return _game;
        }

        return best;
    }

    private static bool IsAlive(Process? process)
    {
        if (process == null)
            return false;

        try
        {
            process.Refresh();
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

    private static long TryWorkingSet(Process process)
    {
        try
        {
            return process.WorkingSet64;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static long WorkingMegabytes(Process process)
    {
        var set = TryWorkingSet(process);
        return set <= 0 ? 0 : set / (1024 * 1024);
    }

    private static bool IsStaleShell(Process process)
    {
        try
        {
            process.Refresh();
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
