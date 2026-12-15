namespace MelvorLauncher;

using ActiveActionQueue;

internal sealed class CombatPage : UserControl
{
    private static readonly Color Ink = Color.FromArgb(22, 24, 29);
    private static readonly Color Paper = Color.FromArgb(30, 33, 40);
    private static readonly Color InkText = Color.FromArgb(230, 232, 238);
    private static readonly Color Ash = Color.FromArgb(139, 145, 157);
    private static readonly Font UiFont = new("Microsoft YaHei UI", 10F);

    private readonly GameLocation _location;
    private readonly FlowLayoutPanel _rows = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Color.FromArgb(22, 24, 29),
        Padding = new Padding(12, 4, 12, 12),
    };
    private readonly Label _note = new() { AutoSize = true, MaximumSize = new Size(700, 0) };
    private readonly ComboBox _melee = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _ranged = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _magic = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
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
        _rows.Controls.Add(Row(CombatConfig.Slots[0], _melee));
        _rows.Controls.Add(Row(CombatConfig.Slots[1], _ranged));
        _rows.Controls.Add(Row(CombatConfig.Slots[2], _magic));
        _rows.Controls.Add(_note);
        Controls.Add(_rows);
        StretchRows();
        foreach (var box in new[] { _melee, _ranged, _magic })
        {
            box.FlatStyle = FlatStyle.Flat;
            box.BackColor = Ink;
            box.ForeColor = InkText;
        }

        _rows.SizeChanged += (_, _) => StretchRows();
        var lead = new Label
        {
            Text = "三套打法。队列打到对应的怪时，用这里选的那一套。",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Ash,
            BackColor = Ink,
            Padding = new Padding(12, 8, 12, 0),
        };
        Controls.Add(lead);
        _melee.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Melee, _melee);
        _ranged.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Ranged, _ranged);
        _magic.SelectedIndexChanged += (_, _) => SlotChanged(CombatSlot.Magic, _magic);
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

        _note.Text = "";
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
    }

    private void StretchRows()
    {
        var width = Math.Max(280, _rows.ClientSize.Width - _rows.Padding.Horizontal);
        foreach (Control child in _rows.Controls)
        {
            if (child is FlowLayoutPanel row)
                row.Width = width;
        }
    }

    private static Control Row(string label, Control box)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = false,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Paper,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0, 0, 0, 8),
        };
        row.Controls.Add(new Label { Text = label, AutoSize = false, Size = new Size(88, 23), ForeColor = InkText, BackColor = Paper, Margin = new Padding(0, 4, 8, 0) });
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
