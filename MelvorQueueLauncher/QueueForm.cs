namespace MelvorLauncher;

using System.ComponentModel;
using ActiveActionQueue;

internal sealed class QueueForm : UserControl
{
    private const int MaxLevels = 4;
    private const int RowHeight = 24;
    private const int RailWidth = 300;
    private const int BottomBar = 22;
    private const int TopBar = 40;
    private const int DeleteColumn = 4;
    private const string BlueprintFilter = "任务蓝图 (*.json)|*.json";
    private static readonly Color Ink = Color.FromArgb(22, 24, 29);
    private static readonly Color Paper = Color.FromArgb(30, 33, 40);
    private static readonly Color Line = Color.FromArgb(42, 46, 55);
    private static readonly Color InkText = Color.FromArgb(230, 232, 238);
    private static readonly Color Ash = Color.FromArgb(139, 145, 157);
    private static readonly Color CurrentGreen = Color.FromArgb(26, 61, 46);
    private static readonly Color PausedAmber = Color.FromArgb(61, 52, 32);
    private static readonly Font UiFont = new("Microsoft YaHei UI", 10F);
    private static readonly Font MonoFont = OpenMono();

    private static readonly HashSet<string> InfiniteSkills = new(StringComparer.Ordinal)
    {
        "MelvorBase:Woodcutting",
        "MelvorBase:Mining",
        "MelvorBase:Fishing",
        "MelvorBase:Thieving",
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
    private readonly RadioButton _foreverRadio = new() { Text = "无限" };
    private readonly Button _add = new() { Text = "添加" };
    private readonly ComboBox _builtinSkill = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _builtinRecipe = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _builtinCount = new();
    private readonly Label _builtinTitle = new() { Text = "内置配方", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly TextBox _builtinNote = new()
    {
        Name = "BuiltinNote",
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Height = 64,
        WordWrap = true,
    };
    private readonly Button _applyBuiltin = new() { Text = "套用" };
    private readonly List<RecipeDef> _book;
    private IReadOnlyList<RecipeDef> _builtinSkills = Array.Empty<RecipeDef>();
    private IReadOnlyList<RecipeDef> _builtinRecipes = Array.Empty<RecipeDef>();
    private readonly Button _start = new() { Text = "开始", AutoSize = true };
    private readonly Button _clear = new() { Text = "清除队列", AutoSize = true };
    private readonly Button _saveBlueprint = new() { Text = "保存蓝图", AutoSize = true, Enabled = false };
    private readonly Button _loadBlueprint = new() { Text = "载入蓝图", AutoSize = true };
    private readonly Label _dot = new() { Text = "●", AutoSize = false, Width = 22, Dock = DockStyle.Left, TextAlign = ContentAlignment.MiddleCenter };
    private readonly Label _statusLine = new() { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Panel _bottom = new() { Height = BottomBar, Dock = DockStyle.Bottom };
    private readonly Panel _meter = new() { Height = 3, Visible = false };
    private readonly Label _meterText = new() { AutoSize = false, Height = 16, Visible = false, TextAlign = ContentAlignment.MiddleRight };
    private string _launcherStatus = "";
    private string _detail = "";
    private readonly TableLayoutPanel _editor;
    private readonly TableLayoutPanel _endBox;
    private readonly TableLayoutPanel _infiniteGroup;
    private readonly TableLayoutPanel _materialGroup;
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
    private IReadOnlyList<CatalogNode>? _catalog;
    private string? _catalogStamp;
    private string? _planStamp;
    private string? _progressStamp;
    private TaskProgress? _shownProgress;
    private bool _suppressEvents;
    private bool _placing;
    private bool? _skillIsInfinite;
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "序号", Width = 44, DefaultCellStyle = new DataGridViewCellStyle { Font = MonoFont } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "技能+子层级", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, DefaultCellStyle = new DataGridViewCellStyle { Font = UiFont } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "停止条件", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "状态", Width = 56 });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = "",
            Width = 36,
            FlatStyle = FlatStyle.Flat,
            DefaultCellStyle = new DataGridViewCellStyle { BackColor = Paper, ForeColor = InkText, SelectionBackColor = Paper, SelectionForeColor = InkText },
        });
        PaintGrid();
        _meterText.Font = MonoFont;
        _meterText.ForeColor = InkText;
        _meterText.BackColor = CurrentGreen;
        _grid.Controls.Add(_meter);
        _grid.Controls.Add(_meterText);
        _grid.Scroll += (_, _) => PlaceMeter();
        _grid.Resize += (_, _) => PlaceMeter();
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

        _endBox = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, AutoSize = true };
        _endBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight * 3));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.Controls.Add(endLabel, 0, 0);
        _infiniteGroup.Dock = DockStyle.Fill;
        _materialGroup.Dock = DockStyle.Fill;
        _endBox.Controls.Add(_infiniteGroup, 0, 1);
        _endBox.Controls.Add(_materialGroup, 0, 1);
        _add.Dock = DockStyle.Fill;
        _add.Margin = new Padding(0);
        _endBox.Controls.Add(_add, 0, 2);

        var topBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = TopBar,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(6, 6, 6, 0),
        };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var leftBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        _start.Margin = new Padding(0, 0, 6, 0);
        _clear.Margin = new Padding(0, 0, 6, 0);
        _saveBlueprint.Margin = new Padding(0, 0, 6, 0);
        _loadBlueprint.Margin = new Padding(0);
        _loadBlueprint.Anchor = AnchorStyles.Right;
        leftBar.Controls.Add(_start);
        leftBar.Controls.Add(_clear);
        leftBar.Controls.Add(_saveBlueprint);
        topBar.Controls.Add(leftBar, 0, 0);
        topBar.Controls.Add(_loadBlueprint, 1, 0);

        var builtin = BuildBuiltinPanel();
        var rail = new Panel { Dock = DockStyle.Right, Width = RailWidth, BackColor = Ink };
        rail.Controls.Add(builtin);
        rail.Controls.Add(_endBox);
        rail.Controls.Add(_editor);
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

        foreach (var radio in new[] { _levelRadio, _countRadio, _foreverRadio, _consumeRadio, _reachRadio, _exhaustRadio })
            radio.CheckedChanged += (_, _) =>
            {
                UpdateInputs();
                ApplyEnabled();
            };

        foreach (var input in new[] { _levelInput, _countInput, _consumeInput, _reachInput })
            input.TextChanged += (_, _) => ApplyEnabled();

        FillBuiltinSkills();
        _builtinSkill.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressEvents)
                OnBuiltinSkill();
        };
        _builtinRecipe.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressEvents)
                ShowBuiltin();
        };
        _builtinCount.TextChanged += (_, _) => ShowBuiltin();
        _applyBuiltin.Click += (_, _) => ApplyBuiltinRecipe();
        _add.Click += (_, _) => AddSelected();
        _start.Click += (_, _) => StartQueue();
        _clear.Click += (_, _) => ClearQueue();
        _saveBlueprint.Click += (_, _) => SaveBlueprint();
        _loadBlueprint.Click += (_, _) => LoadBlueprint();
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
        _builtinNote.BackColor = Paper;
        _builtinNote.ForeColor = InkText;
        _builtinNote.BorderStyle = BorderStyle.FixedSingle;
        foreach (var button in new[] { _start, _clear, _saveBlueprint, _loadBlueprint, _add, _applyBuiltin })
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Paper;
            button.ForeColor = InkText;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Line;
            button.Font = UiFont;
        }
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent != null)
            Parent.BackColor = Ink;
    }

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Label label, Control editor)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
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
            column.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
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
            if (_skillIsInfinite != null)
                UncheckAllRadios();
            _skillIsInfinite = null;
        }
        else
        {
            if (!_endBox.Visible)
                _endBox.Visible = true;
            _infiniteGroup.Visible = infiniteNow;
            _materialGroup.Visible = !infiniteNow;
            if (_skillIsInfinite != infiniteNow)
            {
                _skillIsInfinite = infiniteNow;
                UncheckAllRadios();
                if (infiniteNow)
                    _levelRadio.Checked = true;
                else
                    _consumeRadio.Checked = true;
            }
        }

        UpdateInputs();
        ApplyEnabled();
    }

    private void UncheckAllRadios()
    {
        foreach (var radio in new[] { _levelRadio, _countRadio, _foreverRadio, _consumeRadio, _reachRadio, _exhaustRadio })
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
        if (!force && catalogStamp == _catalogStamp && planStamp == _planStamp)
        {
            RefreshProgress(false);
            return;
        }
        var selectedIds = CaptureSelection();
        _catalogStamp = catalogStamp;
        _planStamp = planStamp;
        _catalog = CatalogStore.Read(catalogPath);

        try
        {
            _suppressEvents = true;
            for (var i = 0; i < MaxLevels; i++)
                ClearItems(_levels[i]);
            if (_catalog != null)
            {
                foreach (var skill in CatalogSort.ByLevel(_catalog))
                    AddItem(_levels[0], skill);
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
        foreach (var child in CatalogSort.ByLevel(node.Children))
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
        var state = CascadeState.Compute(_catalog, selections);
        for (var i = 0; i < MaxLevels; i++)
        {
            var visible = state.LevelVisible[i];
            _levelLabels[i].Visible = visible;
            _levels[i].Visible = visible;
            _editor.RowStyles[i] = new RowStyle(SizeType.Absolute, visible ? RowHeight : 0);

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
            var mark = StatusMark(plan, i);
            var item = plan.Items[i];
            var path = CatalogPath.Find(_catalog, item.ActionId) ?? item.ActionId;
            var rowIndex = _grid.Rows.Add((i + 1).ToString(), path, item.Stop.Summary(), mark);
            var row = _grid.Rows[rowIndex];
            row.Cells[DeleteColumn].Value = "✕";
            var back = mark switch
            {
                "当前" => CurrentGreen,
                "暂停" => PausedAmber,
                _ => Paper,
            };
            var fore = mark == "已结束" ? Ash : InkText;
            row.DefaultCellStyle.BackColor = back;
            row.DefaultCellStyle.ForeColor = fore;
            row.DefaultCellStyle.SelectionBackColor = SelectedTone(back);
            row.DefaultCellStyle.SelectionForeColor = fore;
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

        var row = _grid.GetRowDisplayRectangle(plan.Index, false);
        if (row.Height <= 0 || row.Bottom <= 0 || row.Top >= _grid.ClientSize.Height)
        {
            HideMeter();
            return;
        }

        var percent = ProgressMath.Percent(_shownProgress) ?? 0;
        var label = ProgressMath.PercentLabel(_shownProgress);
        var span = Math.Max(0, row.Width - DeleteColumnWidth());
        _placing = true;
        try
        {
            _meter.BackColor = Color.FromArgb(62, 207, 142);
            _meterText.BackColor = CurrentGreen;
            _meter.SetBounds(row.Left, Math.Max(row.Top, row.Bottom - 3), Math.Max(0, span * percent / 100), 3);
            _meterText.Text = _shownProgress.Done + "/" + _shownProgress.Target + "  " + label;
            _meterText.SetBounds(row.Left + Math.Max(0, span - 140), row.Top + 1, Math.Min(140, span), Math.Max(1, row.Height - 4));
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

    private int DeleteColumnWidth()
        => _grid.Columns.Count > DeleteColumn ? _grid.Columns[DeleteColumn].Width : 36;

    private static string StatusMark(QueuePlan plan, int i)
    {
        if (plan.Paused && i == plan.Index)
            return "暂停";
        if (i < plan.Index)
            return "已结束";
        return i == plan.Index ? "当前" : "未开始";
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
        var state = QueueUiState.Create(_location, _catalog != null, SelectedLeaf() != null && EndConditionFilled(), false, loaderReady);
        _add.Enabled = state.AddEnabled;
        _loadBlueprint.Enabled = _catalog != null && loaderReady;
        ShowBuiltin();
        if (!string.IsNullOrEmpty(state.Reason))
            SetDetail(state.Reason);
        else if (_detail is "找不到 Melvor2.exe" or "找到多份 Melvor2.exe" or "游戏还没报出动作" or LoaderInstall.MissingReason)
            SetDetail("");
    }

    private void ApplyStartEnabled()
    {
        var gameRunning = GameRunningProvider?.Invoke() == true;
        _start.Enabled = gameRunning;
        _clear.Enabled = QueueUiState.CanClear(ReadPlan(), gameRunning);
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

    private Control BuildBuiltinPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 168,
            ColumnCount = 2,
            RowCount = 5,
            BackColor = Ink,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        _builtinTitle.Dock = DockStyle.Fill;
        _builtinTitle.ForeColor = InkText;
        _builtinTitle.BackColor = Ink;
        panel.Controls.Add(_builtinTitle, 0, 0);
        panel.SetColumnSpan(_builtinTitle, 2);
        AddBuiltinLabel(panel, 1, "技能", _builtinSkill);
        AddBuiltinLabel(panel, 2, "配方", _builtinRecipe);
        var countRow = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        _applyBuiltin.Dock = DockStyle.Right;
        _applyBuiltin.Width = 72;
        _builtinCount.Dock = DockStyle.Fill;
        countRow.Controls.Add(_builtinCount);
        countRow.Controls.Add(_applyBuiltin);
        AddBuiltinLabel(panel, 3, "个数", countRow);
        _builtinNote.Dock = DockStyle.Fill;
        _builtinNote.Height = 56;
        panel.Controls.Add(_builtinNote, 0, 4);
        panel.SetColumnSpan(_builtinNote, 2);
        return panel;
    }

    private static void AddBuiltinLabel(TableLayoutPanel panel, int row, string text, Control editor)
    {
        var label = new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(230, 232, 238),
            BackColor = Color.FromArgb(22, 24, 29),
        };
        editor.Dock = DockStyle.Fill;
        panel.Controls.Add(label, 0, row);
        panel.Controls.Add(editor, 1, row);
    }

    private void FillBuiltinSkills()
    {
        _suppressEvents = true;
        _builtinSkills = BuiltinPicker.Skills(_book);
        _builtinSkill.Items.Clear();
        foreach (var skill in _builtinSkills)
            _builtinSkill.Items.Add(skill.ShownSkill);
        _builtinRecipes = Array.Empty<RecipeDef>();
        _builtinRecipe.Items.Clear();
        _suppressEvents = false;
        ShowBuiltin();
    }

    private void OnBuiltinSkill()
    {
        _suppressEvents = true;
        var skill = SelectedBuiltinSkill();
        _builtinRecipes = skill == null ? Array.Empty<RecipeDef>() : BuiltinPicker.RecipesIn(_book, skill.SkillId);
        _builtinRecipe.Items.Clear();
        foreach (var recipe in _builtinRecipes)
            _builtinRecipe.Items.Add(recipe.ShownName);
        _suppressEvents = false;
        ShowBuiltin();
    }

    private RecipeDef? SelectedBuiltinSkill()
        => _builtinSkill.SelectedIndex >= 0 && _builtinSkill.SelectedIndex < _builtinSkills.Count
            ? _builtinSkills[_builtinSkill.SelectedIndex]
            : null;

    private RecipeDef? SelectedBuiltinRecipe()
        => _builtinRecipe.SelectedIndex >= 0 && _builtinRecipe.SelectedIndex < _builtinRecipes.Count
            ? _builtinRecipes[_builtinRecipe.SelectedIndex]
            : null;

    private void ShowBuiltin()
    {
        var gameDir = _location.ExePath == null ? null : Path.GetDirectoryName(_location.ExePath);
        var ready = gameDir != null && LoaderInstall.IsReady(gameDir) && _catalog != null;
        var view = BuiltinPicker.View(_book, SelectedBuiltinSkill()?.SkillId, SelectedBuiltinRecipe()?.Id, _builtinCount.Text, ready);
        _builtinCount.Enabled = view.CountEnabled;
        _applyBuiltin.Enabled = view.ApplyEnabled;
        _builtinNote.Text = view.Note;
        _builtinNote.Visible = view.NoteVisible;
        _builtinTitle.Text = string.IsNullOrEmpty(view.ProductLabel) ? "内置配方" : "内置配方 · " + view.ProductLabel;
    }

    private void ApplyBuiltinRecipe()
    {
        var plan = ReadPlan();
        var recipe = SelectedBuiltinRecipe();
        if (plan == null || recipe == null || _location.ModDirectory == null)
            return;
        if (!RecipeCounts.TryParse(_builtinCount.Text, out var count))
        {
            SetDetail("个数不合法");
            return;
        }
        var expanded = RecipeExpand.Expand(_book, recipe.Id, count);
        var edited = BuiltinApply.TryApply(plan, _catalog, _builtinCount.Text, expanded);
        if (!edited.Ok || edited.Plan == null)
        {
            SetDetail(edited.Error ?? "不能套用");
            return;
        }
        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited.Plan);
        Reload(true);
    }

    private void AddSelected()
    {
        var plan = ReadPlan();
        var leaf = SelectedLeaf();
        if (plan == null || _catalog == null || leaf == null || _location.ModDirectory == null)
            return;
        var stop = BuildStop();
        if (stop == null)
        {
            SetDetail("停止条件没填完整");
            return;
        }

        var edited = PlanEditor.TryAdd(plan, _catalog, leaf.Id, stop);
        if (!edited.Ok || edited.Plan == null)
        {
            SetDetail(edited.Error ?? "不能添加");
            return;
        }

        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited.Plan);
        Reload(true);
    }

    private void StartQueue()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "plans.json");
        var plan = PlanStore.Read(path) ?? new QueuePlan();
        plan.Started = true;
        plan.Paused = false;
        PlanStore.Write(path, plan);
        Reload(true);
    }

    private void ClearQueue()
    {
        if (_location.ModDirectory == null)
            return;
        var path = Path.Combine(_location.ModDirectory, "plans.json");
        var plan = PlanStore.Read(path) ?? new QueuePlan();
        if (!QueueUiState.CanClear(plan, GameRunningProvider?.Invoke() == true))
            return;
        PlanStore.Write(path, PlanEditor.Clear(plan));
        Reload(true);
        ApplyStartEnabled();
    }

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
        var plan = PlanStore.Read(planPath);
        if (plan == null)
        {
            SetDetail("计划文件读不了");
            return;
        }

        var edited = BlueprintEditor.TryAppend(plan, _catalog, BlueprintStore.Read(dialog.FileName));
        if (!edited.Ok || edited.Plan == null)
        {
            SetDetail(edited.Error ?? "这个蓝图打不开");
            return;
        }

        PlanStore.Write(planPath, edited.Plan);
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
        if (e.RowIndex < 0 || e.ColumnIndex != DeleteColumn)
            return;
        if (!string.Equals(_grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value as string, "✕", StringComparison.Ordinal))
            return;
        var plan = ReadPlan();
        if (plan == null || !_location.IsUnique || _location.ModDirectory == null)
            return;
        var targets = _deleteSelection.Contains(e.RowIndex) && _deleteSelection.Count > 1
            ? _deleteSelection
            : new List<int> { e.RowIndex };
        var edited = PlanEditor.TryRemove(plan, targets);
        if (!edited.Ok || edited.Plan == null)
        {
            SetDetail(edited.Error ?? "不能删除");
            return;
        }

        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited.Plan);
        Reload(true);
    }

    private StopSpec? BuildStop()
    {
        var skillId = SelectedNode(0)?.Id ?? "";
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
