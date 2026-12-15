namespace MelvorLauncher;

using ActiveActionQueue;

internal sealed class CombatPage : UserControl
{
    private static readonly Color Ink = Color.FromArgb(22, 24, 29);
    private static readonly Color InkText = Color.FromArgb(230, 232, 238);
    private static readonly Font UiFont = new("Microsoft YaHei UI", 10F);

    private readonly GameLocation _location;
    private readonly FlowLayoutPanel _rows = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.FromArgb(22, 24, 29) };
    private readonly Label _note = new() { AutoSize = true, MaximumSize = new Size(700, 0) };
    private readonly ComboBox _melee = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _ranged = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _magic = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _area = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _monster = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Control _targetRow;
    private readonly Button _add = new()
    {
        Text = "加入队列",
        AutoSize = true,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(230, 232, 238),
        ForeColor = Color.FromArgb(22, 24, 29),
        UseVisualStyleBackColor = false,
    };
    private string? _stamp;
    private bool _placing;
    private string? _blocked;
    private StyleBoard _board = StyleBoard.Untouched;

    internal CombatPage(GameLocation location)
    {
        _location = location;
        Font = UiFont;
        BackColor = Ink;
        ForeColor = InkText;
        _note.ForeColor = InkText;
        _rows.Controls.Add(Row("近战", _melee));
        _rows.Controls.Add(Row("远程", _ranged));
        _rows.Controls.Add(Row("魔法", _magic));
        _rows.Controls.Add(Row("区域", _category));
        _rows.Controls.Add(Row("地图", _area));
        _targetRow = Row("战斗目标", _monster);
        _rows.Controls.Add(_targetRow);
        _rows.Controls.Add(_note);
        _rows.Controls.Add(_add);
        Controls.Add(_rows);
        _melee.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Melee, _melee);
        _ranged.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Ranged, _ranged);
        _magic.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Magic, _magic);
        _category.SelectedIndexChanged += (_, _) => ShowMaps();
        _area.SelectedIndexChanged += (_, _) => ShowMonsters();
        _monster.SelectedIndexChanged += (_, _) => ShowNote();
        _add.Click += (_, _) => AddFight();
    }

    internal void Blocked(string? reason)
    {
        _blocked = reason;
        _stamp = null;
        RefreshFight();
    }

    internal void RefreshFight()
    {
        if (_blocked != null)
        {
            _note.Text = _blocked;
            _add.Enabled = false;
            return;
        }

        var path = CatalogPath();
        var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks.ToString() : "";
        var catalog = CombatFiles.Read(path);
        if (stamp != _stamp)
        {
            _stamp = stamp;
            _placing = true;
            try
            {
                FillSlots(catalog);
                FillPlaces(catalog);
            }
            finally
            {
                _placing = false;
            }
        }

        if (catalog != null)
        {
            _board = CombatPageEditor.Shown(catalog, CombatFiles.ReadStyles(StylesPath()));
            CombatFiles.WriteStyles(StylesPath(), _board);
            _placing = true;
            try
            {
                Select(_melee, _board.Melee.LoadoutId);
                Select(_ranged, _board.Ranged.LoadoutId);
                Select(_magic, _board.Magic.LoadoutId);
            }
            finally
            {
                _placing = false;
            }
        }

        ShowNote();
    }

    private void FillSlots(CombatCatalogFile? catalog)
    {
        foreach (var box in new[] { _melee, _ranged, _magic })
        {
            box.Items.Clear();
            box.Items.Add(new PageItem(null, "（空着）"));
            if (catalog == null)
                continue;
            foreach (var loadout in catalog.Loadouts)
                box.Items.Add(new PageItem(loadout.Id, loadout.Name));
        }
    }

    private void FillPlaces(CombatCatalogFile? catalog)
    {
        var category = (_category.SelectedItem as PageItem)?.Id;
        var areaId = (_area.SelectedItem as PageItem)?.Id;
        var monsterId = (_monster.SelectedItem as PageItem)?.Id;
        _category.Items.Clear();
        _category.Items.Add(new PageItem(null, "（没选）"));
        foreach (var name in CombatPageEditor.Categories(catalog))
            _category.Items.Add(new PageItem(name, name));
        Select(_category, category);
        FillMaps(catalog, areaId, monsterId);
    }

    private void ShowMaps()
    {
        if (_placing)
            return;
        _placing = true;
        try
        {
            FillMaps(CombatFiles.Read(CatalogPath()), null, null);
        }
        finally
        {
            _placing = false;
        }

        ShowNote();
    }

    private void FillMaps(CombatCatalogFile? catalog, string? areaId, string? monsterId)
    {
        var category = (_category.SelectedItem as PageItem)?.Id;
        _area.Items.Clear();
        _area.Items.Add(new PageItem(null, "（没选）"));
        foreach (var map in CombatPageEditor.Maps(catalog, category))
            _area.Items.Add(new PageItem(map.Id, map.Name));
        Select(_area, areaId);
        FillMonsters(catalog, monsterId);
    }

    private void SlotChanged(CombatSlot slot, ComboBox box)
    {
        if (_placing)
            return;
        var catalog = CombatFiles.Read(CatalogPath());
        var picked = (box.SelectedItem as PageItem)?.Id;
        _board = CombatPageEditor.Choose(catalog, _board, slot, picked);
        CombatFiles.WriteStyles(StylesPath(), _board);
        _placing = true;
        try
        {
            Select(_melee, _board.Melee.LoadoutId);
            Select(_ranged, _board.Ranged.LoadoutId);
            Select(_magic, _board.Magic.LoadoutId);
        }
        finally
        {
            _placing = false;
        }

        ShowNote();
    }

    private void ShowMonsters()
    {
        if (_placing)
            return;
        var catalog = CombatFiles.Read(CatalogPath());
        _placing = true;
        try
        {
            FillMonsters(catalog, null);
        }
        finally
        {
            _placing = false;
        }

        ShowNote();
    }

    private void FillMonsters(CombatCatalogFile? catalog, string? monsterId)
    {
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == (_area.SelectedItem as PageItem)?.Id);
        _monster.Items.Clear();
        _monster.Items.Add(new PageItem(null, "（没选）"));
        if (area != null && !area.Dungeon)
        {
            foreach (var monster in area.Monsters)
                _monster.Items.Add(new PageItem(monster.Id, monster.Name));
        }

        _targetRow.Visible = area is { Dungeon: false };
        Select(_monster, monsterId);
    }

    private void ShowNote()
    {
        var catalog = CombatFiles.Read(CatalogPath());
        var areaId = (_area.SelectedItem as PageItem)?.Id;
        var monsterId = (_monster.SelectedItem as PageItem)?.Id;
        _note.Text = CombatPageEditor.Note(catalog, _board, areaId, monsterId);
        var area = catalog?.Areas.FirstOrDefault(item => item.Id == areaId);
        var ready = area != null && (area.Dungeon || !string.IsNullOrEmpty(monsterId));
        _add.Enabled = ready && CombatPageEditor.TryAdd(new QueuePlan(), catalog, _board, areaId, monsterId).Ok;
    }

    private void AddFight()
    {
        if (_location.ModDirectory == null)
            return;
        var planPath = Path.Combine(_location.ModDirectory, "plans.json");
        var plan = PlanStore.Read(planPath) ?? new QueuePlan();
        var catalog = CombatFiles.Read(CatalogPath());
        var edited = CombatPageEditor.TryAdd(plan, catalog, _board, (_area.SelectedItem as PageItem)?.Id, (_monster.SelectedItem as PageItem)?.Id);
        if (!edited.Ok || edited.Plan == null)
        {
            _note.Text = edited.Error ?? "不能添加";
            return;
        }

        PlanStore.Write(planPath, edited.Plan);
        _note.Text = "已加入队列";
    }

    private static Control Row(string label, Control box)
    {
        var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.FromArgb(22, 24, 29) };
        row.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Color.FromArgb(230, 232, 238), Width = 72, Margin = new Padding(0, 6, 8, 0) });
        row.Controls.Add(box);
        return row;
    }

    private static void Select(ComboBox box, string? id)
    {
        for (var i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is PageItem item && item.Id == id)
            {
                box.SelectedIndex = i;
                return;
            }
        }

        if (box.Items.Count > 0)
            box.SelectedIndex = 0;
    }

    private string CatalogPath() => Path.Combine(_location.ModDirectory ?? "", "combat-catalog.json");

    private string StylesPath() => Path.Combine(_location.ModDirectory ?? "", "combat-styles.json");

    private sealed record PageItem(string? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
