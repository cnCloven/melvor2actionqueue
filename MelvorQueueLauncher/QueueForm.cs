namespace MelvorLauncher;

using System.ComponentModel;
using ActiveActionQueue;

internal sealed class QueueForm : UserControl
{
    private const int MaxLevels = 4;
    private const int RowHeight = 24;
    private const int MinListArea = 282;
    private const int ReasonStrip = 48;
    private const int ProgressStrip = 36;
    private const int TopBar = 40;
    private const int DeleteColumn = 4;
    private const string BlueprintFilter = "任务蓝图 (*.json)|*.json";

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
    private readonly Button _start = new() { Text = "开始", AutoSize = true };
    private readonly Button _clear = new() { Text = "清除队列", AutoSize = true };
    private readonly Button _saveBlueprint = new() { Text = "保存蓝图", AutoSize = true, Enabled = false };
    private readonly Button _loadBlueprint = new() { Text = "载入蓝图", AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(12, 8, 0, 0) };
    private readonly ProgressBar _bar = new() { Minimum = 0, Maximum = 100, Dock = DockStyle.Fill, Style = ProgressBarStyle.Continuous };
    private readonly Label _barText = new() { Width = 120, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Right };
    private readonly Panel _progressPanel = new() { Height = ProgressStrip, Dock = DockStyle.Top, Padding = new Padding(6, 6, 6, 2) };
    private readonly Label _reason = new() { AutoSize = false, Height = ReasonStrip };
    private readonly TableLayoutPanel _editor;
    private readonly TableLayoutPanel _endBox;
    private readonly FlowLayoutPanel _infiniteGroup;
    private readonly FlowLayoutPanel _materialGroup;
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 1000 };
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<bool>? GameRunningProvider { get; set; }
    private IReadOnlyList<CatalogNode>? _catalog;
    private string? _catalogStamp;
    private string? _planStamp;
    private string? _progressStamp;
    private bool _suppressEvents;
    private bool? _skillIsInfinite;
    private List<int> _deleteSelection = new();

    internal event Action<int>? HeightChanged;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string StatusText
    {
        get => _status.Text;
        set => _status.Text = value;
    }

    internal QueueForm(GameLocation location)
    {
        _location = location;
        Font = new Font("Microsoft YaHei UI", 10F);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = true;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "序号", Width = 44 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "技能+子层级", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "停止条件", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "状态", Width = 56 });
        _grid.Columns.Add(new DataGridViewButtonColumn { HeaderText = "", Width = 36 });
        _progressPanel.Controls.Add(_bar);
        _progressPanel.Controls.Add(_barText);
        _reason.Dock = DockStyle.Top;
        _reason.TextAlign = ContentAlignment.MiddleLeft;

        _editor = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 2, RowCount = MaxLevels, AutoSize = true };
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < MaxLevels; i++)
        {
            _levelLabels[i] = new Label { TextAlign = ContentAlignment.MiddleLeft };
            _levels[i] = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            AddRow(_editor, i, i == 0 ? "技能" : "子级" + i, _levelLabels[i], _levels[i]);
        }

        var endLabel = new Label { TextAlign = ContentAlignment.MiddleLeft, Text = "结束条件", Dock = DockStyle.Fill };

        _infiniteGroup = BuildOptionRow((_levelRadio, _levelInput), (_countRadio, _countInput), (_foreverRadio, null));
        _materialGroup = BuildOptionRow((_consumeRadio, _consumeInput), (_reachRadio, _reachInput), (_exhaustRadio, null));

        _endBox = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 2, RowCount = 2, AutoSize = true };
        _endBox.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        _endBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.Controls.Add(endLabel, 0, 0);
        _infiniteGroup.Dock = DockStyle.Fill;
        _materialGroup.Dock = DockStyle.Fill;
        _endBox.Controls.Add(_infiniteGroup, 1, 0);
        _endBox.Controls.Add(_materialGroup, 1, 0);
        _add.Dock = DockStyle.Fill;
        _add.Margin = new Padding(0);
        _endBox.Controls.Add(_add, 0, 1);
        _endBox.SetColumnSpan(_add, 2);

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
        leftBar.Controls.Add(_status);
        topBar.Controls.Add(leftBar, 0, 0);
        topBar.Controls.Add(_loadBlueprint, 1, 0);

        Controls.Add(_grid);
        Controls.Add(_editor);
        Controls.Add(_endBox);
        Controls.Add(_progressPanel);
        Controls.Add(_reason);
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

    internal int RequestedHeight => TopBar + ReasonStrip + ProgressStrip + EditorHeight + EndBoxHeight + MinListArea;

    private int EditorHeight
    {
        get
        {
            var height = 0;
            for (var i = 0; i < MaxLevels; i++)
            {
                if (_levelLabels[i].Visible)
                    height += RowHeight;
            }

            return height;
        }
    }

    private int EndBoxHeight
    {
        get
        {
            if (!_endBox.Visible)
                return 0;
            return RowHeight * 2;
        }
    }

    private static void AddRow(TableLayoutPanel table, int row, string labelText, Label label, Control editor)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        label.Text = labelText;
        label.Dock = DockStyle.Fill;
        table.Controls.Add(label, 0, row);
        editor.Dock = DockStyle.Fill;
        table.Controls.Add(editor, 1, row);
    }

    private static FlowLayoutPanel BuildOptionRow(params (RadioButton Radio, TextBox? Input)[] options)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        foreach (var (radio, input) in options)
        {
            radio.AutoSize = true;
            radio.Margin = new Padding(0, 2, 4, 0);
            row.Controls.Add(radio);
            if (input == null)
                continue;
            input.Width = 52;
            input.Margin = new Padding(0, 0, 8, 0);
            row.Controls.Add(input);
        }

        return row;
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
        var changed = _endBox.Visible != skillSelectedNow || (_skillIsInfinite ?? false) != infiniteNow;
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
        if (changed)
            HeightChanged?.Invoke(RequestedHeight);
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
        var heightChanged = false;
        for (var i = 0; i < MaxLevels; i++)
        {
            var visible = state.LevelVisible[i];
            if (_levelLabels[i].Visible != visible)
            {
                _levelLabels[i].Visible = visible;
                heightChanged = true;
            }

            if (_levels[i].Visible != visible)
            {
                _levels[i].Visible = visible;
                heightChanged = true;
            }

            _editor.RowStyles[i] = new RowStyle(SizeType.Absolute, visible ? RowHeight : 0);

            if (!visible && _levels[i].Items.Count > 0)
                ClearItems(_levels[i]);
        }

        UpdateEndBox();
        if (heightChanged)
            HeightChanged?.Invoke(RequestedHeight);
    }

    private void ShowPlan(QueuePlan? plan)
    {
        var selectedIndices = SelectedIndices();
        _grid.Rows.Clear();
        if (plan == null)
        {
            _reason.Text = "计划文件读不了";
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
            row.DefaultCellStyle.BackColor = mark switch
            {
                "当前" => Color.FromArgb(229, 243, 255),
                "暂停" => Color.FromArgb(255, 236, 179),
                "已结束" => Color.FromArgb(240, 240, 240),
                _ => Color.Empty,
            };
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
        if (progress == null || label == null)
        {
            _bar.Value = 0;
            _barText.Text = "";
            return;
        }

        _bar.Value = Math.Clamp(ProgressMath.Percent(progress) ?? 0, _bar.Minimum, _bar.Maximum);
        _barText.Text = progress.Done + "/" + progress.Target + "  " + label;
    }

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

    private void ApplyEnabled()
    {
        var state = QueueUiState.Create(_location, _catalog != null, SelectedLeaf() != null && EndConditionFilled(), false);
        _add.Enabled = state.AddEnabled;
        _loadBlueprint.Enabled = _catalog != null;
        if (!string.IsNullOrEmpty(state.Reason))
            _reason.Text = state.Reason;
        else if (_reason.Text is "找不到 Melvor2.exe" or "找到多份 Melvor2.exe" or "游戏还没报出动作")
            _reason.Text = "";
    }

    private void ApplyStartEnabled()
    {
        var gameRunning = GameRunningProvider?.Invoke() == true;
        _start.Enabled = gameRunning;
        _clear.Enabled = QueueUiState.CanClear(ReadPlan(), gameRunning);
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
            _reason.Text = text;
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

    private void AddSelected()
    {
        var plan = ReadPlan();
        var leaf = SelectedLeaf();
        if (plan == null || _catalog == null || leaf == null || _location.ModDirectory == null)
            return;
        var stop = BuildStop();
        if (stop == null)
        {
            _reason.Text = "停止条件没填完整";
            return;
        }

        var edited = PlanEditor.TryAdd(plan, _catalog, leaf.Id, stop);
        if (!edited.Ok || edited.Plan == null)
        {
            _reason.Text = edited.Error ?? "不能添加";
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
            _reason.Text = "计划文件读不了";
            return;
        }

        var taken = BlueprintEditor.TryTake(plan, SelectedIndices());
        if (!taken.Ok || taken.Blueprint == null)
        {
            _reason.Text = taken.Error ?? "选中的任务已经不在队列里";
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
            _reason.Text = rejected;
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
            _reason.Text = "计划文件读不了";
            return;
        }

        var edited = BlueprintEditor.TryAppend(plan, _catalog, BlueprintStore.Read(dialog.FileName));
        if (!edited.Ok || edited.Plan == null)
        {
            _reason.Text = edited.Error ?? "这个蓝图打不开";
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
            _reason.Text = edited.Error ?? "不能删除";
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
