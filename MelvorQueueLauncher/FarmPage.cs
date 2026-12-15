namespace MelvorLauncher;

using ActiveActionQueue;

internal static class FarmPageCheck
{
    internal static int Run()
    {
        var root = Directory.CreateTempSubdirectory("melvor-farm-page");
        try
        {
            var exe = Path.Combine(root.FullName, "Melvor2.exe");
            File.WriteAllBytes(exe, Array.Empty<byte>());
            var location = new GameLocation(exe, null);
            var form = new Form();
            var page = new FarmPage(location) { Dock = DockStyle.Fill };
            form.Controls.Add(page);
            var catalog = new FarmCatalogFile
            {
                Plots = { new FarmPlot { Id = "MelvorBase:Allotment1", Name = "菜地 1", Crops = { new FarmCrop { Id = "MelvorBase:Potato", Name = "土豆" } } } },
            };
            FarmFiles.WriteCatalog(Path.Combine(location.ModDirectory!, "farm-catalog.json"), catalog);
            page.Blocked("关掉游戏再从启动器打开，队列模组才能换上");
            if (!page.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Label>().Single().Text.Contains("关掉游戏"))
                return 6;
            page.Blocked(null);
            page.RefreshPlots();
            var box = page.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<ComboBox>().Single();
            box.SelectedIndex = 1;
            var chosen = FarmFiles.ReadChoices(Path.Combine(location.ModDirectory!, "farm-choices.json"));
            if (chosen.Plots.Single().CropId != "MelvorBase:Potato")
                return 1;
            if (form.Controls.Count != 1 || page.FindForm() != form)
                return 2;
            var main = new MainForm();
            var farm = main.Controls.OfType<FarmPage>().Single();
            var queue = main.Controls.OfType<QueueForm>().Single();
            if (farm.FindForm() != main || queue.FindForm() != main)
                return 3;
            var combat = main.Controls.OfType<CombatPage>().Single();
            main.ShowPage(ShellPage.Farm);
            if (main.Controls.GetChildIndex(farm) > main.Controls.GetChildIndex(queue))
                return 4;
            main.ShowPage(ShellPage.Queue);
            if (main.Controls.GetChildIndex(queue) > main.Controls.GetChildIndex(farm))
                return 5;
            main.ShowPage(ShellPage.Combat);
            if (main.Controls.GetChildIndex(combat) > main.Controls.GetChildIndex(queue) || main.Controls.GetChildIndex(combat) > main.Controls.GetChildIndex(farm))
                return 7;
            main.ShowPage(ShellPage.Queue);
            if (main.Controls.GetChildIndex(queue) > main.Controls.GetChildIndex(combat))
                return 8;
            main.Dispose();
            form.Dispose();
            return 0;
        }
        finally
        {
            root.Delete(true);
        }
    }
}

internal sealed class FarmPage : UserControl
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
        Padding = new Padding(12, 4, 12, 12),
    };
    private readonly Label _note = new() { AutoSize = true, Text = "游戏还没报出田地" };
    private string? _stamp;
    private bool _placing;
    private string? _blocked;

    internal FarmPage(GameLocation location)
    {
        _location = location;
        Font = UiFont;
        BackColor = Ink;
        ForeColor = InkText;
        _note.ForeColor = InkText;
        _rows.BackColor = Ink;
        _rows.Controls.Add(_note);
        _rows.SizeChanged += (_, _) => StretchRows();
        var lead = new Label
        {
            Text = "每块田选一种作物。空着表示这块不种。",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Ash,
            BackColor = Ink,
            Padding = new Padding(12, 8, 12, 0),
        };
        Controls.Add(_rows);
        Controls.Add(lead);
    }

    internal void Blocked(string? reason)
    {
        _blocked = reason;
        _stamp = null;
        RefreshPlots();
    }

    internal void RefreshPlots()
    {
        if (_blocked != null)
        {
            _note.Text = _blocked;
            if (!_rows.Controls.Contains(_note))
            {
                _rows.Controls.Clear();
                _rows.Controls.Add(_note);
            }
            return;
        }

        var path = CatalogPath();
        var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks.ToString() : "";
        if (stamp == _stamp)
            return;
        _stamp = stamp;
        var catalog = FarmFiles.ReadCatalog(path);
        var choices = FarmFiles.ReadChoices(ChoicesPath());
        _placing = true;
        try
        {
            _rows.Controls.Clear();
            if (catalog == null || catalog.Plots.Count == 0)
            {
                _rows.Controls.Add(_note);
                return;
            }
            foreach (var plot in catalog.Plots)
                _rows.Controls.Add(RowFor(plot, choices));
            StretchRows();
        }
        finally
        {
            _placing = false;
        }
    }

    private Control RowFor(FarmPlot plot, FarmChoicesFile choices)
    {
        var row = CardRow();
        row.Controls.Add(new Label { Text = plot.Name, AutoSize = false, Size = new Size(88, 23), ForeColor = InkText, BackColor = Paper, Margin = new Padding(0, 4, 8, 0) });
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, FlatStyle = FlatStyle.Flat, BackColor = Ink, ForeColor = InkText };
        box.Items.Add(new CropItem("", "（空着）"));
        foreach (var crop in plot.Crops)
            box.Items.Add(new CropItem(crop.Id, crop.Name));
        var chosen = choices.Plots.FirstOrDefault(choice => choice.PlotId == plot.Id)?.CropId ?? "";
        box.SelectedIndex = Math.Max(0, IndexOf(box, chosen));
        box.SelectedIndexChanged += (_, _) =>
        {
            if (_placing)
                return;
            var picked = box.SelectedItem as CropItem;
            var next = FarmFiles.Choose(FarmFiles.ReadCatalog(CatalogPath()), FarmFiles.ReadChoices(ChoicesPath()), plot.Id, picked?.Id);
            FarmFiles.WriteChoices(ChoicesPath(), next);
        };
        row.Controls.Add(box);
        return row;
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

    private static FlowLayoutPanel CardRow() => new()
    {
        AutoSize = false,
        Height = 44,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Paper,
        Padding = new Padding(12, 8, 12, 8),
        Margin = new Padding(0, 0, 0, 8),
    };

    private static int IndexOf(ComboBox box, string cropId)
    {
        for (var i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is CropItem item && item.Id == cropId)
                return i;
        }
        return 0;
    }

    private string CatalogPath() => Path.Combine(_location.ModDirectory ?? "", "farm-catalog.json");

    private string ChoicesPath() => Path.Combine(_location.ModDirectory ?? "", "farm-choices.json");

    private sealed record CropItem(string Id, string Name)
    {
        public override string ToString() => Name;
    }
}
