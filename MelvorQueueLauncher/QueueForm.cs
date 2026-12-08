namespace MelvorLauncher;

using System.ComponentModel;
using ActiveActionQueue;

internal sealed class QueueForm : UserControl
{
    private const int MaxLevels = 4;
    private const int RowHeight = 30;
    private const int EndRowsInfinite = 4;
    private const int EndRowsMaterial = 5;
    private const int MinListArea = 282;
    private const int ReasonStrip = 48;
    private const int ProgressStrip = 36;
    private const int ButtonsHeight = 44;
    private const int DeleteColumn = 4;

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
    private readonly Button _add = new() { Text = "添加" };
    private readonly Button _start = new() { Text = "开始" };
    private readonly Button _up = new() { Text = "上移" };
    private readonly Button _down = new() { Text = "下移" };
    private readonly ProgressBar _bar = new() { Minimum = 0, Maximum = 100, Dock = DockStyle.Fill, Style = ProgressBarStyle.Continuous };
    private readonly Label _barText = new() { Width = 120, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Right };
    private readonly Panel _progressPanel = new() { Height = ProgressStrip, Dock = DockStyle.Top, Padding = new Padding(6, 6, 6, 2) };
    private readonly Label _reason = new() { AutoSize = false, Height = ReasonStrip };
    private readonly TableLayoutPanel _editor;
    private readonly TableLayoutPanel _endBox;
    private readonly TableLayoutPanel _infiniteGroup;
    private readonly TableLayoutPanel _materialGroup;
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

        var endLabel = new Label { TextAlign = ContentAlignment.MiddleLeft, Text = "结束条件" };
        endLabel.Dock = DockStyle.Fill;

        _infiniteGroup = BuildRadioGroup((_levelRadio, _levelInput), (_countRadio, _countInput));
        _materialGroup = BuildRadioGroup((_consumeRadio, _consumeInput), (_reachRadio, _reachInput), (_exhaustRadio, null));

        _endBox = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 1, AutoSize = true };
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight * 2));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight * 3));
        _endBox.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
        _endBox.Controls.Add(endLabel, 0, 0);
        _endBox.Controls.Add(_infiniteGroup, 0, 1);
        _endBox.Controls.Add(_materialGroup, 0, 2);
        _add.Dock |= DockStyle.Fill;
        _add.Margin = new Padding(0);
        _endBox.Controls.Add(_add, 0, 3);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = ButtonsHeight, FlowDirection = FlowDirection.LeftToRight };
        buttons.Controls.AddRange(new Control[] { _start, _up, _down });

        Controls.Add(_grid);
        Controls.Add(_editor);
        Controls.Add(buttons);
        Controls.Add(_endBox);
        Controls.Add(_progressPanel);
        Controls.Add(_reason);

        for (var i = 0; i < MaxLevels; i++)
        {
            var level = i;
            _levels[i].SelectedIndexChanged += (_, _) => OnLevelChanged(level);
        }

        foreach (var radio in new[] { _levelRadio, _countRadio, _consumeRadio, _reachRadio, _exhaustRadio })
            radio.CheckedChanged += (_, _) =>
            {
                UpdateInputs();
                ApplyEnabled();
            };

        foreach (var input in new[] { _levelInput, _countInput, _consumeInput, _reachInput })
            input.TextChanged += (_, _) => ApplyEnabled();

        _add.Click += (_, _) => AddSelected();
        _start.Click += (_, _) => StartQueue();
        _up.Click += (_, _) => MoveSelected(-1);
        _down.Click += (_, _) => MoveSelected(1);
        _grid.SelectionChanged += (_, _) => ApplyEnabled();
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

    internal int RequestedHeight => ReasonStrip + ProgressStrip + EditorHeight + EndBoxHeight + ButtonsHeight + MinListArea;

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
            return (_skillIsInfinite == true ? EndRowsInfinite : EndRowsMaterial) * RowHeight;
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

    private static TableLayoutPanel BuildRadioGroup(params (RadioButton Radio, TextBox? Input)[] rows)
    {
        var table = new TableLayoutPanel { ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < rows.Length; i++)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
            var radio = rows[i].Radio;
            radio.Dock |= DockStyle.Fill;
            radio.Margin = new Padding(0);
            table.Controls.Add(radio, 0, i);
            if (rows[i].Input != null)
            {
                var input = rows[i].Input!;
                input.Dock |= DockStyle.Fill;
                input.Margin = new Padding(0);
                table.Controls.Add(input, 1, i);
            }
            else
            {
                table.Controls.Add(new Label(), 1, i);
            }
        }

        return table;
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
            _endBox.RowStyles[1] = new RowStyle(SizeType.Absolute, infiniteNow ? RowHeight * 2 : 0);
            _endBox.RowStyles[2] = new RowStyle(SizeType.Absolute, infiniteNow ? 0 : RowHeight * 3);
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
        foreach (var radio in new[] { _levelRadio, _countRadio, _consumeRadio, _reachRadio, _exhaustRadio })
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
    }

    private static bool IsContiguous(IReadOnlyList<int> indices)
        => indices.Count > 0 && indices[^1] - indices[0] + 1 == indices.Count;

    private bool CanMove(int delta)
    {
        var plan = ReadPlan();
        if (plan == null || !_location.IsUnique || _location.ModDirectory == null)
            return false;
        var indices = SelectedIndices();
        if (indices.Count == 0 || !IsContiguous(indices))
            return false;
        var firstFuture = plan.Index + 1;
        return indices[0] >= firstFuture && indices[0] + delta >= firstFuture && indices[^1] + delta < plan.Items.Count;
    }

    private void ApplyEnabled()
    {
        var state = QueueUiState.Create(_location, _catalog != null, SelectedLeaf() != null && EndConditionFilled(), false);
        _add.Enabled = state.AddEnabled;
        _up.Enabled = CanMove(-1);
        _down.Enabled = CanMove(1);
        if (!string.IsNullOrEmpty(state.Reason))
            _reason.Text = state.Reason;
        else if (_reason.Text is "找不到 Melvor2.exe" or "找到多份 Melvor2.exe" or "游戏还没报出动作")
            _reason.Text = "";
    }

    private void ApplyStartEnabled()
    {
        _start.Enabled = GameRunningProvider?.Invoke() == true;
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

    private void MoveSelected(int delta)
    {
        var plan = ReadPlan();
        if (plan == null || !_location.IsUnique || _location.ModDirectory == null)
            return;
        var edited = PlanEditor.TryMoveRange(plan, SelectedIndices(), delta);
        if (!edited.Ok || edited.Plan == null)
        {
            _reason.Text = edited.Error ?? "不能调整";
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
