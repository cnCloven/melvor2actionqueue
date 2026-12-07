namespace MelvorLauncher;

using ActiveActionQueue;

internal sealed class QueueForm : Form
{
    private readonly GameLocation _location;
    private readonly ListBox _items = new();
    private readonly ComboBox _actions = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _kinds = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _itemId = new();
    private readonly TextBox _amount = new();
    private readonly TextBox _skillId = new();
    private readonly Button _add = new() { Text = "添加" };
    private readonly Button _up = new() { Text = "上移" };
    private readonly Button _down = new() { Text = "下移" };
    private readonly Button _pause = new() { Text = "暂停" };
    private readonly Button _continue = new() { Text = "继续" };
    private readonly Label _reason = new() { AutoSize = false, Height = 48 };
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 1000 };
    private IReadOnlyList<CatalogEntry>? _catalog;
    private string? _catalogStamp;
    private string? _planStamp;

    internal QueueForm(GameLocation location)
    {
        _location = location;
        Text = "主动作队列";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(560, 520);
        Font = new Font("Microsoft YaHei UI", 10F);

        _items.IntegralHeight = false;
        _items.Dock = DockStyle.Fill;
        _reason.Dock = DockStyle.Top;
        _reason.TextAlign = ContentAlignment.MiddleLeft;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.LeftToRight };
        buttons.Controls.AddRange(new Control[] { _add, _up, _down, _pause, _continue });

        var editor = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 150, ColumnCount = 2, RowCount = 5 };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _kinds.Items.AddRange(new object[] { "物品或货币数量", "等级", "制作次数", "银行满" });
        _kinds.SelectedIndex = 0;
        AddRow(editor, 0, "主动作", _actions);
        AddRow(editor, 1, "停止条件", _kinds);
        AddRow(editor, 2, "物品或货币", _itemId);
        AddRow(editor, 3, "数量或等级", _amount);
        AddRow(editor, 4, "技能 / 次数", _skillId);

        Controls.Add(_items);
        Controls.Add(editor);
        Controls.Add(buttons);
        Controls.Add(_reason);

        _add.Click += (_, _) => AddSelected();
        _up.Click += (_, _) => MoveSelected(-1);
        _down.Click += (_, _) => MoveSelected(1);
        _pause.Click += (_, _) => SetPaused(true);
        _continue.Click += (_, _) => SetPaused(false);
        _kinds.SelectedIndexChanged += (_, _) => ShowKindFields();
        _actions.SelectedIndexChanged += (_, _) => ApplyEnabled();
        _items.SelectedIndexChanged += (_, _) => ApplyEnabled();
        _refresh.Tick += (_, _) => Reload(false);
        _refresh.Start();
        ShowKindFields();
        Reload(true);
    }

    private static void AddRow(TableLayoutPanel table, int row, string label, Control editor)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        table.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
        editor.Dock = DockStyle.Fill;
        table.Controls.Add(editor, 1, row);
    }

    private void ShowKindFields()
    {
        var kind = SelectedKind();
        _itemId.Enabled = kind == StopKind.Quantity;
        _amount.Enabled = kind is StopKind.Quantity or StopKind.Level;
        _skillId.Enabled = kind is StopKind.Level or StopKind.CraftCount;
        if (kind == StopKind.Level)
            _amount.PlaceholderText = "等级";
        else if (kind == StopKind.Quantity)
            _amount.PlaceholderText = "数量";
        else
            _amount.PlaceholderText = "";
        if (kind == StopKind.CraftCount)
            _skillId.PlaceholderText = "次数";
        else if (kind == StopKind.Level)
            _skillId.PlaceholderText = "技能 id";
        else
            _skillId.PlaceholderText = "";
    }

    private StopKind SelectedKind() => _kinds.SelectedIndex switch
    {
        1 => StopKind.Level,
        2 => StopKind.CraftCount,
        3 => StopKind.BankFull,
        _ => StopKind.Quantity,
    };

    private void Reload(bool force)
    {
        if (!_location.IsUnique || _location.ModDirectory == null)
        {
            _catalog = null;
            ApplyEnabled();
            return;
        }

        var catalogPath = Path.Combine(_location.ModDirectory, "catalog.json");
        var planPath = Path.Combine(_location.ModDirectory, "plans.json");
        var catalogStamp = Stamp(catalogPath);
        var planStamp = Stamp(planPath);
        if (!force && catalogStamp == _catalogStamp && planStamp == _planStamp)
            return;
        _catalogStamp = catalogStamp;
        _planStamp = planStamp;
        _catalog = CatalogStore.Read(catalogPath);
        var selected = _actions.SelectedIndex;
        _actions.Items.Clear();
        if (_catalog != null)
        {
            foreach (var entry in _catalog)
                _actions.Items.Add(entry.Name + "  " + entry.Id);
            if (selected >= 0 && selected < _actions.Items.Count)
                _actions.SelectedIndex = selected;
        }

        ShowPlan(PlanStore.Read(planPath));
        ApplyEnabled();
    }

    private void ShowPlan(QueuePlan? plan)
    {
        var selected = _items.SelectedIndex;
        _items.Items.Clear();
        if (plan == null)
        {
            _reason.Text = "计划文件读不了";
            return;
        }

        for (var i = 0; i < plan.Items.Count; i++)
        {
            var mark = i < plan.Index ? "已结束" : i == plan.Index ? "当前" : "未开始";
            if (plan.Paused && i == plan.Index)
                mark = "暂停";
            var item = plan.Items[i];
            _items.Items.Add(mark + "  " + item.ActionId + "  " + item.Stop.Summary());
        }

        if (selected >= 0 && selected < _items.Items.Count)
            _items.SelectedIndex = selected;
    }

    private void ApplyEnabled()
    {
        var plan = ReadPlan();
        var canMove = false;
        if (plan != null && _items.SelectedIndex >= 0)
        {
            var index = _items.SelectedIndex;
            canMove = index > plan.Index && index < plan.Items.Count;
        }

        var state = QueueUiState.Create(_location, _catalog != null, _actions.SelectedIndex >= 0, canMove);
        _add.Enabled = state.AddEnabled;
        var current = plan?.Index ?? -1;
        var future = plan != null && _items.SelectedIndex > current;
        _up.Enabled = state.MoveEnabled && future && _items.SelectedIndex - 1 > current;
        _down.Enabled = state.MoveEnabled && future && plan != null && _items.SelectedIndex + 1 < plan.Items.Count;
        _pause.Enabled = state.PauseEnabled;
        _continue.Enabled = state.ContinueEnabled;
        if (!string.IsNullOrEmpty(state.Reason))
            _reason.Text = state.Reason;
        else if (_reason.Text is "找不到 Melvor2.exe" or "找到多份 Melvor2.exe" or "游戏还没报出动作")
            _reason.Text = "";
    }

    private void AddSelected()
    {
        var plan = ReadPlan();
        if (plan == null || _catalog == null || _actions.SelectedIndex < 0 || _location.ModDirectory == null)
            return;
        var entry = _catalog[_actions.SelectedIndex];
        var stop = BuildStop();
        if (stop == null)
        {
            _reason.Text = "停止条件没填完整";
            return;
        }

        var edited = PlanEditor.TryAdd(plan, _catalog, entry.Id, stop);
        if (!edited.Ok || edited.Plan == null)
        {
            _reason.Text = edited.Error ?? "不能添加";
            return;
        }

        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited.Plan);
        Reload(true);
    }

    private StopSpec? BuildStop()
    {
        var kind = SelectedKind();
        if (kind == StopKind.BankFull)
            return new StopSpec { Kind = StopKind.BankFull };
        if (kind == StopKind.Quantity)
        {
            if (!long.TryParse(_amount.Text.Trim(), out var amount) || string.IsNullOrWhiteSpace(_itemId.Text))
                return null;
            return new StopSpec { Kind = StopKind.Quantity, ItemOrCurrencyId = _itemId.Text.Trim(), Amount = amount };
        }

        if (kind == StopKind.Level)
        {
            if (!int.TryParse(_amount.Text.Trim(), out var level) || string.IsNullOrWhiteSpace(_skillId.Text))
                return null;
            return new StopSpec { Kind = StopKind.Level, SkillId = _skillId.Text.Trim(), Level = level };
        }

        if (!int.TryParse(_skillId.Text.Trim(), out var count))
            return null;
        return new StopSpec { Kind = StopKind.CraftCount, Count = count };
    }

    private void MoveSelected(int delta)
    {
        var plan = ReadPlan();
        if (plan == null || _location.ModDirectory == null)
            return;
        var edited = PlanEditor.TryMove(plan, _items.SelectedIndex, delta);
        if (!edited.Ok || edited.Plan == null)
        {
            _reason.Text = edited.Error ?? "不能调整";
            return;
        }

        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited.Plan);
        Reload(true);
    }

    private void SetPaused(bool paused)
    {
        var plan = ReadPlan();
        if (plan == null || _location.ModDirectory == null)
            return;
        var edited = paused ? PlanEditor.Pause(plan) : PlanEditor.Continue(plan);
        PlanStore.Write(Path.Combine(_location.ModDirectory, "plans.json"), edited);
        Reload(true);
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
