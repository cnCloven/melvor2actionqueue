namespace MelvorLauncher;

using System.ComponentModel;
using System.Reflection;
using ActiveActionQueue;

internal sealed class QueueForm : UserControl
{
    private const int MaxLevels = 5;
    private const int RailWidth = 300;
    private const int PathColumn = 1;
    private const int UpColumn = 4;
    private const int DownColumn = 5;
    private const int DeleteColumn = 6;
    private const string BlueprintFilter = "任务蓝图 (*.json)|*.json";
    private static readonly Color Ink = Color.FromArgb(22, 24, 29);
    private static readonly Color Paper = Color.FromArgb(30, 33, 40);
    private static readonly Color Line = Color.FromArgb(42, 46, 55);
    private static readonly Color InkText = Color.FromArgb(230, 232, 238);
    private static readonly Color Ash = Color.FromArgb(139, 145, 157);
    private static readonly Color CurrentGreen = Color.FromArgb(26, 61, 46);
    private static readonly Font UiFont = new("Microsoft YaHei UI", 10F);
    private static readonly Font MonoFont = OpenMono();

    private static readonly HashSet<string> InfiniteSkills = new(StringComparer.Ordinal)
    {
        "MelvorBase:Woodcutting",
        "MelvorBase:Mining",
        "MelvorBase:Fishing",
        "MelvorBase:Agility",
    };

    private readonly GameLocation _location;
    private readonly DataGridView _grid = new();
    private readonly Label[] _levelLabels = new Label[MaxLevels];
    private readonly ComboBox[] _levels = new ComboBox[MaxLevels];
    private readonly RadioButton _levelRadio = new() { Text = "等级" };
    private readonly TextBox _levelInput = new();
    private readonly RadioButton _countRadio = new() { Text = "次数" };
    private readonly TextBox _countInput = new();
    private readonly RadioButton _consumeRadio = new() { Text = "消耗次数" };
    private readonly TextBox _consumeInput = new();
    private readonly RadioButton _reachRadio = new() { Text = "到达等级" };
    private readonly TextBox _reachInput = new();
    private readonly RadioButton _exhaustRadio = new() { Text = "耗尽" };
    private readonly RadioButton _thiefLevelRadio = new() { Text = "等级" };
    private readonly TextBox _thiefLevelInput = new();
    private readonly RadioButton _thiefCountRadio = new() { Text = "次数" };
    private readonly TextBox _thiefCountInput = new();
    private readonly RadioButton _thiefExhaustRadio = new() { Text = "耗尽" };
    private readonly RadioButton _combatRadio = new() { Text = "耗尽" };
    private readonly RadioButton _foreverRadio = new() { Text = "无限" };
    private readonly Button _addFront = new() { Text = "添加到队首" };
    private readonly Button _addBack = new() { Text = "添加到队尾" };
    private readonly Button _config = new() { Text = "战斗配置", AutoSize = true, Visible = false };
    private readonly Label _fightNote = new() { AutoSize = true, Visible = false, MaximumSize = new Size(260, 0) };
    private readonly FlowLayoutPanel _configBox = new();
    private readonly CheckBox _builtinToggle = new GatherSwitch();
    private readonly RadioButton _totalRadio = new() { Text = "总数量" };
    private readonly TextBox _totalInput = new();
    private readonly RadioButton _gradeRadio = new() { Text = "总等级" };
    private readonly TextBox _gradeInput = new();
    private readonly RadioButton _openRadio = new() { Text = "无限" };
    private readonly List<RecipeDef> _book;
    private bool _builtinMode;
    private readonly Button _start = new() { Text = "开始", AutoSize = true };
    private readonly Button _clear = new() { Text = "清除队列", AutoSize = true };
    private readonly Button _clearFinished = new() { Text = "清除已完成", AutoSize = true, Enabled = false };
    private readonly Button _saveBlueprint = new() { Text = "保存蓝图", AutoSize = true, Enabled = false };
    private readonly Button _loadBlueprint = new() { Text = "载入蓝图", AutoSize = true };
    private readonly Button _about = new() { Text = "关于", AutoSize = true };
    private readonly Label _dot = new() { Text = "●", AutoSize = false, Width = 22, Dock = DockStyle.Left, TextAlign = ContentAlignment.MiddleCenter };
    private readonly Label _statusLine = new() { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Panel _bottom = new() { Height = 22, Dock = DockStyle.Bottom };
    private readonly Panel _meter = new() { Height = 3, Visible = false };
    private readonly Label _meterText = new() { AutoSize = false, Height = 16, Visible = false, TextAlign = ContentAlignment.MiddleRight };
    private string _launcherStatus = "";
    private string _detail = "";
    private readonly TableLayoutPanel _editor;
    private readonly TableLayoutPanel _endBox;
    private readonly TableLayoutPanel _infiniteGroup;
    private readonly TableLayoutPanel _materialGroup;
    private readonly TableLayoutPanel _builtinGroup;
    private readonly TableLayoutPanel _combatGroup;
    private readonly TableLayoutPanel _thievingGroup;
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 1000 };
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<bool>? GameRunningProvider
    {
        get => _gameRunning;
        set
        {
            _gameRunning = value;
            ApplyRunningMark();
        }
    }

    private Func<bool>? _gameRunning;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Action? OpenConfig { get; set; }
    private IReadOnlyList<CatalogNode>? _catalog;
    private string? _catalogStamp;
    private string? _planStamp;
    private string? _slayerStamp;
    private string? _progressStamp;
    private TaskProgress? _shownProgress;
    private bool _suppressEvents;
    private bool _placing;
    private bool? _skillIsInfinite;
    private string? _stopShown;
    private List<int> _deleteSelection = new();

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string StatusText
    {
        get => _launcherStatus;
        set
        {
            _launcherStatus = value;
            ShowStatusLine();
        }
    }

    internal QueueForm(GameLocation location)
    {
        _location = location;
        _book = LoadBook();
        Font = UiFont;
        BackColor = Ink;
        ForeColor = InkText;

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = true;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.AllowUserToResizeColumns = true;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "序号", Width = 48, MinimumWidth = 36, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, DefaultCellStyle = new DataGridViewCellStyle { Font = MonoFont } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "技能+子层级", Width = 240, MinimumWidth = 80, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, DefaultCellStyle = new DataGridViewCellStyle { Font = UiFont } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "停止条件", Width = 160, MinimumWidth = 72, AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "状态", Width = 72, MinimumWidth = 48, AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
        _grid.Columns.Add(ArrowColumn(36));
        _grid.Columns.Add(ArrowColumn(36));
        _grid.Columns.Add(ArrowColumn(40));
        PaintGrid();
        _meterText.Font = MonoFont;
        _meterText.ForeColor = InkText;
        _meterText.BackColor = CurrentGreen;
        _grid.Controls.Add(_meter);
        _grid.Controls.Add(_meterText);
        _grid.Scroll += (_, _) => PlaceMeter();
        _grid.Resize += (_, _) => OnGridResize();
        _grid.ColumnWidthChanged += (_, _) => PlaceMeter();
        _bottom.Controls.Add(_statusLine);
        _bottom.Controls.Add(_dot);

        _editor = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = MaxLevels, AutoSize = true };
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < MaxLevels; i++)
        {
            _levelLabels[i] = new Label { TextAlign = ContentAlignment.MiddleLeft };
            _levels[i] = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Name = i == 0 ? "ManualSkill" : "" };
            AddRow(_editor, i, i == 0 ? "技能" : "子级" + i, _levelLabels[i], _levels[i]);
        }

        var endLabel = new Label { TextAlign = ContentAlignment.MiddleLeft, Text = "结束条件", Dock = DockStyle.Fill };

        _infiniteGroup = BuildOptionColumn((_levelRadio, _levelInput), (_countRadio, _countInput), (_foreverRadio, null));
        _materialGroup = BuildOptionColumn((_consumeRadio, _consumeInput), (_reachRadio, _reachInput), (_exhaustRadio, null));
        _builtinGroup = BuildOptionColumn((_totalRadio, _totalInput), (_gradeRadio, _gradeInput), (_openRadio, null));
        _builtinGroup.Visible = false;
        _combatGroup = BuildOptionColumn((_combatRadio, null));
        _combatGroup.Visible = false;
        _thievingGroup = BuildOptionColumn((_thiefLevelRadio, _thiefLevelInput), (_thiefCountRadio, _thiefCountInput), (_thiefExhaustRadio, null));
        _thievingGroup.Visible = false;

        _endBox = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, AutoSize = true };
        _endBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _endBox.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _endBox.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _endBox.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _endBox.Controls.Add(endLabel, 0, 0);
        _infiniteGroup.Dock = DockStyle.Fill;
        _materialGroup.Dock = DockStyle.Fill;
        _builtinGroup.Dock = DockStyle.Fill;
        _combatGroup.Dock = DockStyle.Fill;
        _thievingGroup.Dock = DockStyle.Fill;
        _endBox.Controls.Add(_infiniteGroup, 0, 1);
        _endBox.Controls.Add(_materialGroup, 0, 1);
        _endBox.Controls.Add(_builtinGroup, 0, 1);
        _endBox.Controls.Add(_combatGroup, 0, 1);
        _endBox.Controls.Add(_thievingGroup, 0, 1);
        var addBox = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
        addBox.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        addBox.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _addFront.Dock = DockStyle.Fill;
        _addBack.Dock = DockStyle.Fill;
        _addFront.Margin = new Padding(0, 0, 0, 4);
        _addBack.Margin = new Padding(0);
        addBox.Controls.Add(_addFront, 0, 0);
        addBox.Controls.Add(_addBack, 0, 1);
        _endBox.Controls.Add(addBox, 0, 2);

        var topBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(6, 6, 6, 0),
        };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topBar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var leftBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        _start.Margin = new Padding(0, 0, 6, 0);
        _clear.Margin = new Padding(0, 0, 6, 0);
        _clearFinished.Margin = new Padding(0, 0, 6, 0);
        _saveBlueprint.Margin = new Padding(0, 0, 6, 0);
        _loadBlueprint.Margin = new Padding(0, 0, 6, 0);
        _about.Margin = new Padding(0);
        leftBar.Controls.Add(_start);
        leftBar.Controls.Add(_clear);
        leftBar.Controls.Add(_clearFinished);
        leftBar.Controls.Add(_saveBlueprint);
        var rightBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Ink,
        };
        rightBar.Controls.Add(_loadBlueprint);
        rightBar.Controls.Add(_about);
        topBar.Controls.Add(leftBar, 0, 0);
        topBar.Controls.Add(rightBar, 1, 0);

        var modeBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 4),
        };
        _builtinToggle.Margin = new Padding(0);
        modeBar.Controls.Add(_builtinToggle);
        var rail = new Panel { Dock = DockStyle.Right, Width = RailWidth, BackColor = Ink, AutoScroll = true };
        _config.Dock = DockStyle.Top;
        _config.Margin = new Padding(0, 0, 0, 6);
        _config.Click += (_, _) => OpenConfig?.Invoke();
        _fightNote.Dock = DockStyle.Top;
        _fightNote.ForeColor = InkText;
        _fightNote.BackColor = Ink;
        _configBox.Dock = DockStyle.Top;
        _configBox.AutoSize = true;
        _configBox.FlowDirection = FlowDirection.TopDown;
        _configBox.WrapContents = false;
        _configBox.Visible = false;
        _configBox.BackColor = Ink;
        _configBox.Margin = new Padding(0);
        _configBox.Padding = new Padding(0, 4, 0, 0);
        _configBox.Controls.Add(_config);
        _configBox.Controls.Add(_fightNote);
        rail.Controls.Add(_endBox);
        rail.Controls.Add(_configBox);
        rail.Controls.Add(_editor);
        rail.Controls.Add(modeBar);
        PaintChrome(topBar, leftBar, rail, endLabel);

        Controls.Add(_grid);
        Controls.Add(rail);
        Controls.Add(_bottom);
        Controls.Add(topBar);

        for (var i = 0; i < MaxLevels; i++)
        {
            var level = i;
            _levels[i].SelectedIndexChanged += (_, _) => OnLevelChanged(level);
        }

        foreach (var radio in new[] { _levelRadio, _countRadio, _foreverRadio, _consumeRadio, _reachRadio, _exhaustRadio, _thiefLevelRadio, _thiefCountRadio, _thiefExhaustRadio, _combatRadio, _totalRadio, _gradeRadio, _openRadio })
            radio.CheckedChanged += (_, _) =>
            {
                UpdateInputs();
                ApplyEnabled();
            };

        foreach (var input in new[] { _levelInput, _countInput, _consumeInput, _reachInput, _thiefLevelInput, _thiefCountInput, _totalInput, _gradeInput })
            input.TextChanged += (_, _) => ApplyEnabled();

        _builtinToggle.CheckedChanged += (_, _) =>
        {
            if (_suppressEvents)
                return;
            SetMode(_builtinToggle.Checked);
        };
        _addFront.Click += (_, _) => AddSelected(true);
        _addBack.Click += (_, _) => AddSelected(false);
        _start.Click += (_, _) => StartQueue();
        _clear.Click += (_, _) => ClearQueue();
        _clearFinished.Click += (_, _) => ClearFinished();
        _saveBlueprint.Click += (_, _) => SaveBlueprint();
        _loadBlueprint.Click += (_, _) => LoadBlueprint();
        _about.Click += (_, _) => ShowAbout();
        _grid.SelectionChanged += (_, _) => ApplySaveEnabled();
        _grid.CellContentClick += OnGridCellClick;
        _grid.MouseDown += OnGridMouseDown;
        _refresh.Tick += (_, _) =>
        {
            Reload(false);
            ApplyStartEnabled();
            ShowPluginStatus();
        };
        _refresh.Start();
        UpdateEndBox();
        Reload(true);
        ApplyStartEnabled();
        _ready = true;
        FitToFont();
    }

    private bool _ready;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        FitToFont();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        FitToFont();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (_ready)
            FitToFont();
    }

    private void FitToFont()
    {
        if (!_ready)
            return;
        var line = Math.Max(_statusLine.Font.Height, _dot.Font.Height);
        _bottom.Height = line + 8;
        ApplyCascade();
        FitOptionRows(_infiniteGroup);
        FitOptionRows(_materialGroup);
        FitOptionRows(_builtinGroup);
        var endLabel = _endBox.GetControlFromPosition(0, 0);
        _endBox.RowStyles[0] = new RowStyle(SizeType.Absolute, Math.Max(1, endLabel?.PreferredSize.Height ?? line));
        var group = _builtinGroup.Visible ? _builtinGroup : _combatGroup.Visible ? _combatGroup : _infiniteGroup.Visible ? _infiniteGroup : _materialGroup;
        var options = 0;
        for (var i = 0; i < group.RowStyles.Count; i++)
            options += (int)Math.Ceiling(group.RowStyles[i].Height);
        _endBox.RowStyles[1] = new RowStyle(SizeType.Absolute, Math.Max(1, options));
        var addHeight = _addFront.PreferredSize.Height + _addFront.Margin.Vertical + _addBack.PreferredSize.Height + _addBack.Margin.Vertical;
        _endBox.RowStyles[2] = new RowStyle(SizeType.Absolute, Math.Max(1, addHeight));
    }

    private static void FitOptionRows(TableLayoutPanel column)
    {
        for (var i = 0; i < column.RowCount; i++)
        {
            var radio = column.GetControlFromPosition(0, i);
            var input = column.GetControlFromPosition(1, i);
            var height = radio == null ? 0 : radio.PreferredSize.Height + radio.Margin.Vertical;
            if (input != null)
                height = Math.Max(height, input.PreferredSize.Height + input.Margin.Vertical);
            column.RowStyles[i] = new RowStyle(SizeType.Absolute, Math.Max(1, height));
        }
    }

    private static Color SelectedTone(Color back) => Color.FromArgb(
        (back.R + 64) / 2,
        (back.G + 112) / 2,
        (back.B + 184) / 2);

    private static Font OpenMono()
    {
        var font = new Font("Cascadia Mono", 10F);
        if (font.Name.StartsWith("Cascadia", StringComparison.Ordinal))
            return font;
        font.Dispose();
        return new Font("Consolas", 10F);
    }

    private void PaintGrid()
    {
        _grid.BackgroundColor = Ink;
        _grid.GridColor = Line;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Paper;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = InkText;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Paper;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = InkText;
        _grid.ColumnHeadersDefaultCellStyle.Font = UiFont;
        _grid.DefaultCellStyle.BackColor = Paper;
        _grid.DefaultCellStyle.ForeColor = InkText;
        _grid.DefaultCellStyle.SelectionBackColor = SelectedTone(Paper);
        _grid.DefaultCellStyle.SelectionForeColor = InkText;
        _grid.DefaultCellStyle.Font = UiFont;
    }

    private void PaintChrome(Control topBar, Control leftBar, Control rail, Label endLabel)
    {
        topBar.BackColor = Ink;
        leftBar.BackColor = Ink;
        rail.BackColor = Ink;
        _bottom.BackColor = Ink;
        _statusLine.BackColor = Ink;
        _statusLine.ForeColor = InkText;
        _dot.BackColor = Ink;
        _editor.BackColor = Ink;
        _endBox.BackColor = Ink;
        endLabel.ForeColor = InkText;
        endLabel.BackColor = Ink;
        _infiniteGroup.BackColor = Ink;
        _materialGroup.BackColor = Ink;
        _builtinGroup.BackColor = Ink;
        _combatGroup.BackColor = Ink;
        _builtinToggle.BackColor = Ink;
        _builtinToggle.ForeColor = InkText;
        foreach (var button in new[] { _start, _clear, _clearFinished, _saveBlueprint, _loadBlueprint, _about, _addFront, _addBack, _config })
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Paper;
            button.ForeColor = InkText;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Line;
            button.Font = UiFont;
        }

        _addFront.BackColor = InkText;
        _addFront.ForeColor = Ink;
        _addFront.FlatAppearance.BorderColor = InkText;
        _addBack.BackColor = InkText;
        _addBack.ForeColor = Ink;
        _addBack.FlatAppearance.BorderColor = InkText;

    }

    private void SetMode(bool builtin)
    {
        if (_builtinMode == builtin)
            return;
        _builtinMode = builtin;
        _suppressEvents = true;
        try
        {
            UncheckAllRadios();
            _skillIsInfinite = null;
            _stopShown = null;
            FillSkillList();
        }
        finally
        {
            _suppressEvents = false;
        }

        ApplyCascade();
    }

    private void FillSkillList()
    {
        for (var i = 0; i < MaxLevels; i++)
            ClearItems(_levels[i]);
        var inGame = _gameRunning?.Invoke() == true;
        var masters = SlayerFiles.Read(Path.Combine(_location.ModDirectory ?? "", "slayer-masters.json"));
        var now = SlayerFiles.ReadNow(Path.Combine(_location.ModDirectory ?? "", "slayer-now.json"));
        if (_catalog == null)
        {
            if (!_builtinMode)
                AddItem(_levels[0], QueueSlayer.Skill(masters, now, inGame));
            return;
        }

        var skills = _builtinMode
            ? BuiltinTree.Filter(_catalog, _book.Select(recipe => recipe.ActionId), _book.Where(recipe => recipe.Plot).Select(recipe => recipe.ActionId))
            : CatalogSort.ByLevel(_catalog).ToList();
        var combat = CombatFiles.Read(Path.Combine(_location.ModDirectory ?? "", "combat-catalog.json"));
        foreach (var skill in QueueSkills.Append(skills, QueueCombat.Skill(combat), QueueSlayer.Skill(masters, now, inGame)))
            AddItem(_levels[0], skill);
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent != null)
            Parent.BackColor = Ink;
    }

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Label label, Control editor)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        label.Text = labelText;
        label.Dock = DockStyle.Fill;
        label.ForeColor = InkText;
        label.BackColor = Ink;
        table.Controls.Add(label, 0, row);
        editor.Dock = DockStyle.Fill;
        table.Controls.Add(editor, 1, row);
    }

    private static TableLayoutPanel BuildOptionColumn(params (RadioButton Radio, TextBox? Input)[] options)
    {
        // 同一父控件里的 RadioButton 才会互斥。拆到每行自己的面板里，三个都能同时选中。
        var column = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = options.Length,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        column.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        column.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < options.Length; i++)
        {
            var (radio, input) = options[i];
            column.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            radio.AutoSize = true;
            radio.Anchor = AnchorStyles.Left;
            radio.Margin = new Padding(0, 2, 4, 0);
            radio.ForeColor = InkText;
            radio.BackColor = Ink;
            column.Controls.Add(radio, 0, i);
            if (input == null)
                continue;
            input.Width = 52;
            input.Anchor = AnchorStyles.Left;
            input.Margin = new Padding(0, 1, 0, 0);
            column.Controls.Add(input, 1, i);
        }

        return column;
    }

    private string FightNote()
    {
        if (_location.ModDirectory == null)
            return "";
        var catalog = CombatFiles.Read(Path.Combine(_location.ModDirectory, "combat-catalog.json"));
        var board = CombatFiles.ReadStyles(Path.Combine(_location.ModDirectory, "combat-styles.json"));
        if (SelectedNode(0)?.Id == QueueSkills.Slayer)
        {
            var masters = SlayerFiles.Read(Path.Combine(_location.ModDirectory, "slayer-masters.json"));
            var now = SlayerFiles.ReadNow(Path.Combine(_location.ModDirectory, "slayer-now.json"));
            var master = masters?.Masters.FirstOrDefault(item => item.Id == SelectedNode(1)?.Id);
            return master == null ? "" : QueueSlayer.Note(catalog, board, master, now);
        }

        var area = SelectedNode(2);
        if (area == null)
            return "";
        var monsterId = area.IsLeaf ? null : SelectedNode(3)?.Id;
        return CombatPageEditor.Note(catalog, board, area.Id, monsterId);
    }

    private bool IsSkillSelected() => SelectedNode(0) != null;

    private bool IsInfiniteSkillSelected()
    {
        var skillId = SelectedNode(0)?.Id ?? "";
        return InfiniteSkills.Contains(skillId);
    }

    private void UpdateEndBox()
    {
        var skillSelectedNow = IsSkillSelected();
        var infiniteNow = skillSelectedNow && IsInfiniteSkillSelected();
        if (!skillSelectedNow)
        {
            if (_endBox.Visible)
                _endBox.Visible = false;
            if (_skillIsInfinite != null || _stopShown != null)
                UncheckAllRadios();
            _skillIsInfinite = null;
            _stopShown = null;
        }
        else if (_builtinMode)
        {
            if (!_endBox.Visible)
                _endBox.Visible = true;
            _infiniteGroup.Visible = false;
            _materialGroup.Visible = false;
            _combatGroup.Visible = false;
            _builtinGroup.Visible = true;
            if (_stopShown != "builtin")
            {
                _stopShown = "builtin";
                _skillIsInfinite = null;
                UncheckAllRadios();
                _totalRadio.Checked = true;
            }
        }
        else
        {
            if (!_endBox.Visible)
                _endBox.Visible = true;
            var combatNow = CombatEditor.ExhaustOnly(SelectedNode(0)?.Id);
            var thievingNow = SkillStops.Group(SelectedNode(0)?.Id) == SkillStops.StopGroup.Thieving;
            _builtinGroup.Visible = false;
            _combatGroup.Visible = combatNow;
            _thievingGroup.Visible = !combatNow && thievingNow;
            _infiniteGroup.Visible = !combatNow && !thievingNow && infiniteNow;
            _materialGroup.Visible = !combatNow && !thievingNow && !infiniteNow;
            var shown = combatNow ? "combat" : thievingNow ? "thieving" : infiniteNow ? "infinite" : "material";
            if (_stopShown != shown)
            {
                _stopShown = shown;
                _skillIsInfinite = combatNow || thievingNow ? null : infiniteNow;
                UncheckAllRadios();
                if (combatNow)
                    _combatRadio.Checked = true;
                else if (thievingNow)
                    _thiefLevelRadio.Checked = true;
                else if (infiniteNow)
                    _levelRadio.Checked = true;
                else
                    _consumeRadio.Checked = true;
            }
        }

        var fight = QueueSkills.IsFight(SelectedNode(0)?.Id);
        _configBox.Visible = fight;
        _config.Visible = fight;
        _fightNote.Visible = fight;
        _fightNote.Text = fight ? FightNote() : "";
        UpdateInputs();
        ApplyEnabled();
    }

    private void UncheckAllRadios()
    {
        foreach (var radio in new[] { _levelRadio, _countRadio, _foreverRadio, _consumeRadio, _reachRadio, _exhaustRadio, _thiefLevelRadio, _thiefCountRadio, _thiefExhaustRadio, _combatRadio, _totalRadio, _gradeRadio, _openRadio })
            radio.Checked = false;
    }

    private void UpdateInputs()
    {
        if (_skillIsInfinite == true)
            SetInputEnabled(_levelInput, _levelRadio.Checked);
        else
            SetInputEnabled(_levelInput, false);
        if (_skillIsInfinite == true)
            SetInputEnabled(_countInput, _countRadio.Checked);
        else
            SetInputEnabled(_countInput, false);
        if (_skillIsInfinite == false)
            SetInputEnabled(_consumeInput, _consumeRadio.Checked);
        else
            SetInputEnabled(_consumeInput, false);
        if (_skillIsInfinite == false)
            SetInputEnabled(_reachInput, _reachRadio.Checked);
        else
            SetInputEnabled(_reachInput, false);
        var thieving = SkillStops.Group(SelectedNode(0)?.Id) == SkillStops.StopGroup.Thieving;
        SetInputEnabled(_thiefLevelInput, thieving && _thiefLevelRadio.Checked);
        SetInputEnabled(_thiefCountInput, thieving && _thiefCountRadio.Checked);
        SetInputEnabled(_totalInput, _builtinMode && _totalRadio.Checked);
        SetInputEnabled(_gradeInput, _builtinMode && _gradeRadio.Checked);
    }

    private static void SetInputEnabled(TextBox input, bool enabled) => input.Enabled = enabled;

    private void Reload(bool force)
    {
        if (!_location.IsUnique || _location.ModDirectory == null)
        {
            if (_catalog != null)
            {
                try
                {
                    _suppressEvents = true;
                    for (var i = 0; i < MaxLevels; i++)
                        ClearItems(_levels[i]);
                }
                finally
                {
                    _suppressEvents = false;
                }
            }

            _catalog = null;
            ApplyEnabled();
            return;
        }

        var catalogPath = Path.Combine(_location.ModDirectory, "catalog.json");
        var planPath = Path.Combine(_location.ModDirectory, "plans.json");
        var catalogStamp = Stamp(catalogPath);
        var planStamp = Stamp(planPath);
        var slayerStamp = (_gameRunning?.Invoke() == true ? "1" : "0") + Stamp(Path.Combine(_location.ModDirectory, "slayer-masters.json")) + Stamp(Path.Combine(_location.ModDirectory, "slayer-now.json"));
        if (!force && catalogStamp == _catalogStamp && planStamp == _planStamp && slayerStamp == _slayerStamp)
        {
            RefreshProgress(false);
            return;
        }
        var selectedIds = CaptureSelection();
        _catalogStamp = catalogStamp;
        _planStamp = planStamp;
        _slayerStamp = slayerStamp;
        _catalog = CatalogStore.Read(catalogPath);

        try
        {
            _suppressEvents = true;
            for (var i = 0; i < MaxLevels; i++)
                ClearItems(_levels[i]);
            if (_catalog != null || !_builtinMode)
            {
                FillSkillList();
                RestoreSelection(selectedIds);
            }
        }
        finally
        {
            _suppressEvents = false;
        }

        ApplyCascade();
        ShowPlan(PlanStore.Read(planPath));
        RefreshProgress(true);
        ApplyEnabled();
    }

    private string[] CaptureSelection()
    {
        var ids = new string[MaxLevels];
        for (var i = 0; i < MaxLevels; i++)
            ids[i] = SelectedNode(i)?.Id ?? "";
        return ids;
    }

    private void RestoreSelection(string[] ids)
    {
        for (var i = 0; i < MaxLevels; i++)
        {
            if (ids[i].Length == 0)
                break;
            var index = FindItemIndex(_levels[i], ids[i]);
            if (index < 0)
                break;
            _levels[i].SelectedIndex = index;
            if (i + 1 < MaxLevels && SelectedNode(i) is { IsLeaf: false })
                PopulateNext(i);
        }
    }

    private static int FindItemIndex(ComboBox box, string id)
    {
        for (var i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is ComboOption option && option.Node.Id == id)
                return i;
        }

        return -1;
    }

    private void OnLevelChanged(int level)
    {
        if (_suppressEvents)
            return;
        for (var i = level + 1; i < MaxLevels; i++)
            ClearItems(_levels[i]);
        if (SelectedNode(level) is { IsLeaf: false } && level + 1 < MaxLevels)
            PopulateNext(level);
        ApplyCascade();
    }

    private void PopulateNext(int level)
    {
        var node = SelectedNode(level);
        if (node == null || node.IsLeaf || level + 1 >= MaxLevels)
            return;
        var children = CatalogSort.ByLevel(node.Children);
        foreach (var child in children)
            AddItem(_levels[level + 1], child);
    }

    private static void AddItem(ComboBox box, CatalogNode node)
    {
        box.Items.Add(new ComboOption(node));
    }

    private sealed record ComboOption(CatalogNode Node)
    {
        public override string ToString() =>
            Node.Level is int level ? Node.Name + " (Lv " + level + ")" : Node.Name;
    }

    private static void ClearItems(ComboBox box) => box.Items.Clear();

    private bool HasSelection(int level)
        => _levels[level].SelectedIndex >= 0 && _levels[level].SelectedIndex < _levels[level].Items.Count;

    private CatalogNode? SelectedNode(int level) => OptionAt(_levels[level])?.Node;

    private static ComboOption? OptionAt(ComboBox box)
    {
        var index = box.SelectedIndex;
        if (index < 0 || index >= box.Items.Count)
            return null;
        return box.Items[index] as ComboOption;
    }

    private CatalogNode? SelectedLeaf()
    {
        for (var i = MaxLevels - 1; i >= 0; i--)
        {
            if (!HasSelection(i))
                continue;
            var node = SelectedNode(i);
            return node is { IsLeaf: true } ? node : null;
        }

        return null;
    }

    private void ApplyCascade()
    {
        var selections = new CatalogNode?[MaxLevels];
        for (var i = 0; i < MaxLevels; i++)
            selections[i] = OptionAt(_levels[i])?.Node;
        var labels = CombatEditor.LevelLabels(selections[0]?.Id);
        for (var i = 0; i < MaxLevels; i++)
            _levelLabels[i].Text = labels[i];
        var state = CascadeState.Compute(_catalog, selections);
        for (var i = 0; i < MaxLevels; i++)
        {
            var visible = state.LevelVisible[i];
            _levelLabels[i].Visible = visible;
            _levels[i].Visible = visible;
            // 跟字体走。写死 24 像素时，缩放一大，下一个下拉会被压成一条。
            var rowHeight = Math.Max(_levels[i].PreferredHeight, _levelLabels[i].PreferredSize.Height);
            _editor.RowStyles[i] = new RowStyle(SizeType.Absolute, visible ? rowHeight : 0);
            if (visible)
                _levels[i].Height = rowHeight;

            if (!visible && _levels[i].Items.Count > 0)
                ClearItems(_levels[i]);
        }

        UpdateEndBox();
    }

    private void ShowPlan(QueuePlan? plan)
    {
        var selectedIndices = SelectedIndices();
        _grid.Rows.Clear();
        if (plan == null)
        {
            SetDetail("计划文件读不了");
            return;
        }

        for (var i = 0; i < plan.Items.Count; i++)
        {
            var painted = QueueMarks.For(plan, i);
            var mark = painted.Status;
            var item = plan.Items[i];
            var combat = CombatFiles.Read(Path.Combine(_location.ModDirectory ?? "", "combat-catalog.json"));
            var masters = SlayerFiles.Read(Path.Combine(_location.ModDirectory ?? "", "slayer-masters.json"));
            var now = SlayerFiles.ReadNow(Path.Combine(_location.ModDirectory ?? "", "slayer-now.json"));
            var path = QueueSlayer.Describe(masters, now, item.MasterId) ?? CombatPageEditor.Describe(combat, item.AreaId, item.ActionId) ?? CombatPath.Find(_catalog, item) ?? CatalogPath.Find(_catalog, item.ActionId) ?? item.ActionId;
            var rowIndex = _grid.Rows.Add((i + 1).ToString(), path, BuiltinPicker.StopText(_book, item.Stop), mark);
            var row = _grid.Rows[rowIndex];
            row.Cells[UpColumn].Value = i > 0 ? "↑" : "";
            row.Cells[DownColumn].Value = i < plan.Items.Count - 1 ? "↓" : "";
            row.Cells[DeleteColumn].Value = "✕";
            var back = Color.FromArgb(painted.Back.R, painted.Back.G, painted.Back.B);
            var fore = Color.FromArgb(painted.Fore.R, painted.Fore.G, painted.Fore.B);
            row.DefaultCellStyle.BackColor = back;
            row.DefaultCellStyle.ForeColor = fore;
            row.DefaultCellStyle.SelectionBackColor = SelectedTone(back);
            row.DefaultCellStyle.SelectionForeColor = fore;
            row.Cells[DeleteColumn].Style.ForeColor = Color.FromArgb(196, 92, 92);
            row.Cells[DeleteColumn].Style.SelectionForeColor = Color.FromArgb(196, 92, 92);
        }

        if (IsHandleCreated)
            BeginInvoke(() => RestoreGridSelection(selectedIndices));
        else
            RestoreGridSelection(selectedIndices);
    }

    private void RefreshProgress(bool force)
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "progress.json");
        var stamp = Stamp(path);
        if (!force && stamp == _progressStamp)
            return;
        _progressStamp = stamp;
        var progress = ProgressStore.Read(path);
        var label = ProgressMath.PercentLabel(progress);
        if (progress == null || label == null || !CurrentStopShowsPercent())
        {
            _shownProgress = null;
            _meterText.Text = "";
            HideMeter();
            return;
        }

        _shownProgress = progress;
        PlaceMeter();
    }

    private bool CurrentStopShowsPercent()
    {
        var plan = ReadPlan();
        if (plan == null || plan.Index < 0 || plan.Index >= plan.Items.Count)
            return false;
        var kind = plan.Items[plan.Index].Stop.Kind;
        return kind is not (StopKind.Forever or StopKind.BankFull);
    }

    private void HideMeter()
    {
        _meter.Visible = false;
        _meterText.Visible = false;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        PlaceMeter();
    }

    private void PlaceMeter()
    {
        if (_placing || _shownProgress == null || !CurrentStopShowsPercent())
        {
            if (!_placing)
                HideMeter();
            return;
        }

        var plan = ReadPlan();
        if (plan == null || plan.Index < 0 || plan.Index >= _grid.Rows.Count)
        {
            HideMeter();
            return;
        }

        var row = _grid.GetRowDisplayRectangle(plan.Index, true);
        if (row.Height <= 0 || row.Width <= 0 || row.Bottom <= 0 || row.Top >= _grid.ClientSize.Height)
        {
            HideMeter();
            return;
        }

        var percent = ProgressMath.Percent(_shownProgress) ?? 0;
        var label = ProgressMath.PercentLabel(_shownProgress);
        var text = _shownProgress.Done + "/" + _shownProgress.Target + "  " + label;
        var measured = TextRenderer.MeasureText(text, MonoFont, Size.Empty, TextFormatFlags.NoPadding);
        var delete = _grid.Columns.Count > UpColumn ? _grid.GetColumnDisplayRectangle(UpColumn, true) : Rectangle.Empty;
        var right = delete.Width > 0 ? Math.Min(row.Right, delete.Left) : row.Right;
        right = Math.Min(right, _grid.ClientSize.Width);
        var textWidth = measured.Width + 8;
        var left = Math.Max(row.Left, right - textWidth);
        var width = Math.Max(1, right - left);
        var span = Math.Max(0, right - row.Left);
        _placing = true;
        try
        {
            _meter.BackColor = Color.FromArgb(62, 207, 142);
            _meterText.BackColor = CurrentGreen;
            _meterText.TextAlign = ContentAlignment.MiddleLeft;
            _meter.SetBounds(row.Left, Math.Max(row.Top, row.Bottom - 3), Math.Max(0, span * percent / 100), 3);
            _meterText.Text = text;
            _meterText.SetBounds(left, row.Top + 1, width, Math.Max(1, row.Height - 4));
            _meter.Visible = true;
            _meterText.Visible = true;
            _meter.BringToFront();
            _meterText.BringToFront();
        }
        finally
        {
            _placing = false;
        }
    }

    private List<int> SelectedIndices()
    {
        var indices = new List<int>();
        foreach (DataGridViewRow row in _grid.SelectedRows)
            indices.Add(row.Index);
        indices.Sort();
        return indices;
    }

    private void RestoreGridSelection(IReadOnlyList<int> indices)
    {
        for (var i = 0; i < indices.Count; i++)
        {
            var index = indices[i];
            if (index < 0 || index >= _grid.Rows.Count)
                continue;
            if (i == 0)
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
            else
                _grid.Rows[index].Selected = true;
        }

        ApplySaveEnabled();
    }

    private void ApplySaveEnabled() => _saveBlueprint.Enabled = SelectedIndices().Count > 0;

    private void SetDetail(string text)
    {
        _detail = text;
        ShowStatusLine();
    }

    private int _columnViewport = -1;
    private bool _fittingColumns;

    private void OnGridResize()
    {
        FitPathColumn();
        PlaceMeter();
    }

    private void FitPathColumn()
    {
        if (_fittingColumns || _grid.Columns.Count <= PathColumn)
            return;
        var viewport = _grid.ClientSize.Width;
        if (viewport <= 0 || viewport == _columnViewport)
            return;
        _fittingColumns = true;
        try
        {
            var others = 0;
            for (var i = 0; i < _grid.Columns.Count; i++)
            {
                if (i != PathColumn)
                    others += _grid.Columns[i].Width;
            }

            var scroll = 0;
            foreach (Control control in _grid.Controls)
            {
                if (control is VScrollBar { Visible: true } bar)
                    scroll = bar.Width;
            }

            var path = _grid.Columns[PathColumn];
            path.Width = Math.Max(path.MinimumWidth, viewport - scroll - others);
            _columnViewport = viewport;
        }
        finally
        {
            _fittingColumns = false;
        }
    }

    private string? _loggedStatus;

    private void ShowStatusLine()
    {
        var text = string.IsNullOrEmpty(_detail) ? _launcherStatus : _detail;
        _statusLine.Text = text;
        if (text == _loggedStatus || string.IsNullOrEmpty(text))
            return;
        _loggedStatus = text;
        RunLog.Line("界面 " + text);
    }

    private void ApplyRunningMark()
    {
        var running = GameRunningProvider?.Invoke() == true;
        _dot.ForeColor = running ? Color.FromArgb(62, 207, 142) : Ash;
    }

    private void ApplyEnabled()
    {
        var gameDir = _location.ExePath == null ? null : Path.GetDirectoryName(_location.ExePath);
        var loaderReady = gameDir != null && LoaderInstall.IsReady(gameDir);
        var leaf = SelectedLeaf();
        var addReady = leaf?.Id != QueueSlayer.WaitingId && leaf != null && EndConditionFilled();
        var state = QueueUiState.Create(_location, _catalog != null, addReady, false, loaderReady);
        _addFront.Enabled = state.AddEnabled;
        _addBack.Enabled = state.AddEnabled;
        _loadBlueprint.Enabled = _catalog != null && loaderReady;
        if (!string.IsNullOrEmpty(state.Reason))
            SetDetail(state.Reason);
        else if (_detail is "找不到 Melvor2.exe" or "找到多份 Melvor2.exe" or "游戏还没报出动作" or LoaderInstall.MissingReason)
            SetDetail("");
    }

    private void ApplyStartEnabled()
    {
        var gameRunning = GameRunningProvider?.Invoke() == true;
        _start.Enabled = gameRunning;
        var plan = ReadPlan();
        _clear.Enabled = QueueUiState.CanClear(plan, gameRunning);
        _clearFinished.Enabled = QueueUiState.CanClearFinished(plan);
        ApplyRunningMark();
    }

    private void ShowPluginStatus()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "status.txt");
        if (!File.Exists(path))
            return;
        var text = File.ReadAllText(path).Trim();
        if (text.Length > 0)
            SetDetail(text);
    }

    private bool EndConditionFilled()
    {
        if (CombatEditor.ExhaustOnly(SelectedNode(0)?.Id))
            return _combatRadio.Checked;
        if (SkillStops.Group(SelectedNode(0)?.Id) == SkillStops.StopGroup.Thieving)
            return SkillStops.TryBuild(SelectedNode(0)?.Id, ThiefChoice(), ThiefDigits()) != null;
        if (_builtinMode)
            return BuiltinChoice() is BuiltinStopChoice choice && BuiltinStop.TryBuild(choice, BuiltinNumber(), SelectedNode(0)?.Id) != null;
        if (_skillIsInfinite == true)
        {
            if (_levelRadio.Checked)
                return int.TryParse(_levelInput.Text.Trim(), out _);
            if (_countRadio.Checked)
                return int.TryParse(_countInput.Text.Trim(), out _);
            if (_foreverRadio.Checked)
                return true;
            return false;
        }

        if (_skillIsInfinite == false)
        {
            if (_consumeRadio.Checked)
                return int.TryParse(_consumeInput.Text.Trim(), out _);
            if (_reachRadio.Checked)
                return int.TryParse(_reachInput.Text.Trim(), out _);
            if (_exhaustRadio.Checked)
                return true;
            return false;
        }

        return false;
    }

    private static List<RecipeDef> LoadBook()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "RecipeBook.json");
        if (!File.Exists(path))
            return new List<RecipeDef>();
        try
        {
            return RecipeBook.Read(path).Recipes;
        }
        catch (Exception)
        {
            return new List<RecipeDef>();
        }
    }

    private void AddSelected(bool atFront)
    {
        if (_location.ModDirectory == null)
            return;
        var leaf = SelectedLeaf();
        if (_catalog == null || leaf == null)
            return;
        var directory = _location.ModDirectory;
        var held = atFront ? ProgressStore.Read(Path.Combine(directory, "progress.json")) : null;
        var skillId = SelectedNode(0)?.Id;
        var combatFile = CombatFiles.Read(Path.Combine(directory, "combat-catalog.json"));
        var board = CombatFiles.ReadStyles(Path.Combine(directory, "combat-styles.json"));
        var masters = SlayerFiles.Read(Path.Combine(directory, "slayer-masters.json"));
        string? error = null;
        IReadOnlyList<BringItem>? bring = null;
        var updated = PlanStore.TryUpdate(Path.Combine(directory, "plans.json"), disk =>
        {
            EditResult edited;
            if (skillId == QueueSkills.Combat || skillId == QueueSkills.Slayer)
            {
                if (skillId == QueueSkills.Slayer)
                    edited = QueueSlayer.TryAdd(disk, masters, combatFile, board, leaf.Id, atFront, held);
                else
                {
                    var area = SelectedNode(2);
                    var monster = SelectedNode(3);
                    var areaId = area?.Id;
                    var monsterId = monster?.Id;
                    if (area is { IsLeaf: true })
                    {
                        areaId = area.Id;
                        monsterId = null;
                    }

                    edited = CombatPageEditor.TryAdd(disk, combatFile, board, areaId, monsterId, atFront, held);
                }
            }
            else if (_builtinMode)
            {
                if (BuiltinChoice() is not BuiltinStopChoice choice)
                {
                    error = "停止条件没填完整";
                    return null;
                }

                var listed = BuiltinApply.ListedAction(_book, SelectedNode(0)?.Id, leaf.Id);
                edited = BuiltinApply.TryAddExpanded(disk, _catalog, _book, listed, choice, BuiltinNumber(), out var needed, atFront, held);
                bring = needed;
            }
            else
            {
                var stop = BuildStop();
                if (stop == null)
                {
                    error = "停止条件没填完整";
                    return null;
                }

                var combat = CombatEditor.ExhaustOnly(SelectedNode(0)?.Id);
                edited = PlanEditor.TryAdd(
                    disk,
                    _catalog,
                    leaf.Id,
                    stop,
                    combat ? SelectedNode(1)?.Id : null,
                    combat ? SelectedNode(3)?.Id ?? leaf.Id : null,
                    atFront,
                    held);
            }

            if (!edited.Ok || edited.Plan == null)
            {
                error = edited.Error ?? "不能添加";
                return null;
            }

            return edited.Plan;
        });
        if (updated.Unreadable)
        {
            SetDetail("计划文件读不了，没有改队列");
            return;
        }

        if (!updated.Written)
        {
            SetDetail(error ?? "没有写入，免得冲掉已有任务");
            return;
        }

        if (bring != null)
            SetDetail(bring.Count == 0 ? "" : string.Join("，", bring.Select(item => "自备 " + item.Name + " " + item.Quantity)));
        Reload(true);
    }

    private void StartQueue()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "plans.json");
        if (!PlanStore.TryBegin(path))
        {
            SetDetail("计划文件读不了，没有改队列");
            return;
        }

        Reload(true);
    }

    private void ClearQueue()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "plans.json");
        var gameRunning = GameRunningProvider?.Invoke() == true;
        var updated = PlanStore.TryUpdate(path, disk => QueueUiState.CanClear(disk, gameRunning) ? PlanEditor.Clear(disk) : null, allowFewer: true);
        if (!updated.Written)
            return;
        Reload(true);
        ApplyStartEnabled();
    }

    private void ClearFinished()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "plans.json");
        var updated = PlanStore.TryUpdate(path, disk => QueueUiState.CanClearFinished(disk) ? PlanEditor.ClearFinished(disk) : null, allowFewer: true);
        if (!updated.Written)
            return;
        Reload(true);
        ApplyStartEnabled();
    }

    internal static string AboutText(string version)
        => "作者：Honooyama\n版本号：" + version + "\n源码地址：https://github.com/cnCloven/melvor2actionqueue";

    internal static string CurrentVersion()
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(version))
            version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "";
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus >= 0 ? version[..plus] : version;
    }

    private void ShowAbout()
        => MessageBox.Show(FindForm(), AboutText(CurrentVersion()), "关于", MessageBoxButtons.OK);

    private static string BlueprintDirectory()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "blueprints");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private void SaveBlueprint()
    {
        if (_location.ModDirectory == null)
            return;
        var planPath = Path.Combine(_location.ModDirectory, "plans.json");
        var plan = PlanStore.Read(planPath);
        if (plan == null)
        {
            SetDetail("计划文件读不了");
            return;
        }

        var taken = BlueprintEditor.TryTake(plan, SelectedIndices());
        if (!taken.Ok || taken.Blueprint == null)
        {
            SetDetail(taken.Error ?? "选中的任务已经不在队列里");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = BlueprintFilter,
            InitialDirectory = BlueprintDirectory(),
            FileName = "蓝图.json",
            OverwritePrompt = true,
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var rejected = BlueprintEditor.RejectPlanPath(dialog.FileName, planPath);
        if (rejected != null)
        {
            SetDetail(rejected);
            return;
        }

        BlueprintStore.Write(dialog.FileName, taken.Blueprint);
    }

    private void LoadBlueprint()
    {
        if (_location.ModDirectory == null)
            return;
        using var dialog = new OpenFileDialog
        {
            Filter = BlueprintFilter,
            InitialDirectory = BlueprintDirectory(),
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var planPath = Path.Combine(_location.ModDirectory, "plans.json");
        var blueprint = BlueprintStore.Read(dialog.FileName);
        string? error = null;
        var updated = PlanStore.TryUpdate(planPath, disk =>
        {
            var edited = BlueprintEditor.TryAppend(disk, _catalog, blueprint);
            if (!edited.Ok || edited.Plan == null)
            {
                error = edited.Error ?? "这个蓝图打不开";
                return null;
            }

            return edited.Plan;
        });
        if (updated.Unreadable)
        {
            SetDetail("计划文件读不了");
            return;
        }

        if (!updated.Written)
        {
            SetDetail(error ?? "没有写入，免得冲掉已有任务");
            return;
        }

        Reload(true);
    }

    private static DataGridViewButtonColumn ArrowColumn(int width) => new()
    {
        HeaderText = "",
        Width = width,
        MinimumWidth = 28,
        AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
        FlatStyle = FlatStyle.Flat,
        DefaultCellStyle = new DataGridViewCellStyle { BackColor = Paper, ForeColor = InkText, SelectionBackColor = Paper, SelectionForeColor = InkText, Alignment = DataGridViewContentAlignment.MiddleCenter },
    };

    private void NudgeRow(int index, int delta)
    {
        var mark = _grid.Rows[index].Cells[delta < 0 ? UpColumn : DownColumn].Value as string;
        if (mark is not ("↑" or "↓"))
            return;
        if (!_location.IsUnique || _location.ModDirectory == null)
            return;
        string? error = null;
        var updated = PlanStore.TryUpdate(Path.Combine(_location.ModDirectory, "plans.json"), disk =>
        {
            var edited = PlanEditor.TryNudge(disk, index, delta);
            if (!edited.Ok || edited.Plan == null)
            {
                error = edited.Error ?? "不能移动";
                return null;
            }

            return edited.Plan;
        });
        if (updated.Unreadable)
        {
            SetDetail("计划文件读不了，没有改队列");
            return;
        }

        if (!updated.Written)
        {
            SetDetail(error ?? "没有写入，免得冲掉已有任务");
            return;
        }

        Reload(true);
    }

    private void OnGridMouseDown(object? sender, MouseEventArgs e)
    {
        var hit = _grid.HitTest(e.X, e.Y);
        if (hit.Type == DataGridViewHitTestType.Cell && hit.ColumnIndex == DeleteColumn)
            _deleteSelection = SelectedIndices();
    }

    private void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;
        if (e.ColumnIndex == UpColumn || e.ColumnIndex == DownColumn)
        {
            NudgeRow(e.RowIndex, e.ColumnIndex == UpColumn ? -1 : 1);
            return;
        }
        if (e.ColumnIndex != DeleteColumn)
            return;
        if (!string.Equals(_grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value as string, "✕", StringComparison.Ordinal))
            return;
        if (!_location.IsUnique || _location.ModDirectory == null)
            return;
        var targets = _deleteSelection.Contains(e.RowIndex) && _deleteSelection.Count > 1
            ? _deleteSelection
            : new List<int> { e.RowIndex };
        string? error = null;
        var updated = PlanStore.TryUpdate(Path.Combine(_location.ModDirectory, "plans.json"), disk =>
        {
            var edited = PlanEditor.TryRemove(disk, targets);
            if (!edited.Ok || edited.Plan == null)
            {
                error = edited.Error ?? "不能删除";
                return null;
            }

            return edited.Plan;
        }, allowFewer: true);
        if (updated.Unreadable)
        {
            SetDetail("计划文件读不了，没有改队列");
            return;
        }

        if (!updated.Written)
        {
            SetDetail(error ?? "没有写入，免得冲掉已有任务");
            return;
        }

        Reload(true);
    }

    private BuiltinStopChoice? BuiltinChoice()
    {
        if (_openRadio.Checked)
            return BuiltinStopChoice.Forever;
        if (_gradeRadio.Checked)
            return BuiltinStopChoice.TotalLevel;
        if (_totalRadio.Checked)
            return BuiltinStopChoice.TotalCount;
        return null;
    }

    private string BuiltinNumber() => _gradeRadio.Checked ? _gradeInput.Text : _totalInput.Text;

    private string ThiefChoice()
    {
        if (_thiefExhaustRadio.Checked)
            return "耗尽";
        if (_thiefCountRadio.Checked)
            return "次数";
        if (_thiefLevelRadio.Checked)
            return "等级";
        return "";
    }

    private string ThiefDigits() => _thiefCountRadio.Checked ? _thiefCountInput.Text : _thiefLevelInput.Text;

    private StopSpec? BuildStop()
    {
        var skillId = SelectedNode(0)?.Id ?? "";
        if (CombatEditor.ExhaustOnly(skillId))
            return _combatRadio.Checked ? new StopSpec { Kind = StopKind.Exhaust } : null;
        if (SkillStops.Group(skillId) == SkillStops.StopGroup.Thieving)
            return SkillStops.TryBuild(skillId, ThiefChoice(), ThiefDigits());
        if (_builtinMode)
            return BuiltinChoice() is BuiltinStopChoice choice ? BuiltinStop.TryBuild(choice, BuiltinNumber(), skillId) : null;
        if (_skillIsInfinite == true)
        {
            if (_levelRadio.Checked)
            {
                if (!int.TryParse(_levelInput.Text.Trim(), out var level))
                    return null;
                return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = level };
            }

            if (_countRadio.Checked)
            {
                if (!int.TryParse(_countInput.Text.Trim(), out var count))
                    return null;
                return new StopSpec { Kind = StopKind.CraftCount, Count = count };
            }

            if (_foreverRadio.Checked)
                return new StopSpec { Kind = StopKind.Forever };

            return null;
        }

        if (_skillIsInfinite == false)
        {
            if (_consumeRadio.Checked)
            {
                if (!int.TryParse(_consumeInput.Text.Trim(), out var count))
                    return null;
                return new StopSpec { Kind = StopKind.CraftCount, Count = count };
            }

            if (_reachRadio.Checked)
            {
                if (!int.TryParse(_reachInput.Text.Trim(), out var level))
                    return null;
                return new StopSpec { Kind = StopKind.Level, SkillId = skillId, Level = level };
            }

            if (_exhaustRadio.Checked)
                return new StopSpec { Kind = StopKind.Exhaust };
            return null;
        }

        return null;
    }

    private QueuePlan? ReadPlan()
    {
        if (_location.ModDirectory == null)
            return null;
        return PlanStore.Read(Path.Combine(_location.ModDirectory, "plans.json"));
    }

    private static string Stamp(string path)
    {
        try
        {
            return File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks.ToString() : "";
        }
        catch (Exception)
        {
            return "";
        }
    }
}

internal sealed class GatherSwitch : CheckBox
{
    private static readonly Color TrackOff = Color.FromArgb(58, 63, 74);
    private static readonly Color TrackOn = Color.FromArgb(29, 92, 64);
    private static readonly Color KnobOff = Color.FromArgb(139, 145, 157);
    private static readonly Color KnobOn = Color.FromArgb(62, 207, 142);

    internal GatherSwitch()
    {
        Text = "自动采集原料";
        AutoSize = false;
        Size = new Size(168, 22);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? BackColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var track = new Rectangle(0, 3, 28, 16);
        using (var brush = new SolidBrush(Checked ? TrackOn : TrackOff))
        {
            g.FillEllipse(brush, track.X, track.Y, 16, 16);
            g.FillEllipse(brush, track.Right - 16, track.Y, 16, 16);
            g.FillRectangle(brush, track.X + 8, track.Y, 12, 16);
        }

        using var knob = new SolidBrush(Checked ? KnobOn : KnobOff);
        g.FillEllipse(knob, Checked ? track.Right - 14 : track.X + 2, track.Y + 2, 12, 12);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(36, 0, Width - 36, Height), ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}
