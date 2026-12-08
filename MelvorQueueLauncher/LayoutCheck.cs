namespace MelvorLauncher;

using ActiveActionQueue;

internal static class LayoutCheck
{
    internal static int Run()
    {
        var root = Directory.CreateTempSubdirectory("melvor-layout");
        try
        {
            var exe = Path.Combine(root.FullName, "Melvor2.exe");
            File.WriteAllBytes(exe, Array.Empty<byte>());
            var mod = Path.Combine(root.FullName, "mods", "ActiveActionQueue");
            Directory.CreateDirectory(mod);
            CatalogStore.Write(Path.Combine(mod, "catalog.json"), new[]
            {
                new CatalogNode
                {
                    Id = "MelvorBase:Woodcutting",
                    Name = "伐木",
                    Children = { CatalogNode.Leaf("oak", "普通树") },
                },
            });

            var queue = new QueueForm(new GameLocation(exe, null)) { Dock = DockStyle.Fill };
            queue.GameRunningProvider = () => false;
            using var form = new Form
            {
                Text = "layout-check",
                ClientSize = new Size(760, queue.RequestedHeight),
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2000, -2000),
            };
            form.Controls.Add(queue);
            form.Show();
            Application.DoEvents();

            var skill = All(form).OfType<ComboBox>().First();
            for (var i = 0; i < skill.Items.Count; i++)
            {
                if (skill.Items[i]?.ToString()?.Contains("伐木", StringComparison.Ordinal) == true)
                    skill.SelectedIndex = i;
            }

            Application.DoEvents();
            var names = All(form).Select(control => control.Text).ToList();
            if (names.Contains("上移") || names.Contains("下移"))
                return Fail("仍有上移或下移");

            var start = All(form).First(control => control.Text == "开始");
            var clear = All(form).First(control => control.Text == "清除队列");
            var level = All(form).First(control => control.Text == "等级");
            var count = All(form).First(control => control.Text == "次数");
            var forever = All(form).First(control => control.Text == "无限");
            var add = All(form).First(control => control.Text == "添加");
            if (start.Enabled)
                return Fail("游戏没开时开始仍可点");

            var client = form.RectangleToScreen(form.ClientRectangle);
            var startBounds = ScreenBounds(start);
            var clearBounds = ScreenBounds(clear);
            if (clearBounds.Left < startBounds.Right - 2 || Math.Abs(startBounds.Top - clearBounds.Top) > 8)
                return Fail("清除队列不在开始右侧");
            if (startBounds.Top > client.Top + 16)
                return Fail("开始不在窗口第一行");

            var save = All(form).First(control => control.Text == "保存蓝图");
            var load = All(form).First(control => control.Text == "载入蓝图");
            var saveBounds = ScreenBounds(save);
            var loadBounds = ScreenBounds(load);
            if (save.Enabled)
                return Fail("空表时保存蓝图仍可点");
            if (saveBounds.Left < clearBounds.Right - 2 || Math.Abs(saveBounds.Top - clearBounds.Top) > 8)
                return Fail("保存蓝图不在清除队列右侧");
            if (loadBounds.Top > client.Top + 16 || loadBounds.Left < saveBounds.Right - 2)
                return Fail("载入蓝图不在第一行保存蓝图右侧");
            if (!load.Enabled)
                return Fail("有目录时载入蓝图不可点");

            var bareRoot = Directory.CreateTempSubdirectory("melvor-layout-bare");
            try
            {
                var bareExe = Path.Combine(bareRoot.FullName, "Melvor2.exe");
                File.WriteAllBytes(bareExe, Array.Empty<byte>());
                var bareQueue = new QueueForm(new GameLocation(bareExe, null)) { Dock = DockStyle.Fill };
                using var bareForm = new Form
                {
                    ClientSize = new Size(760, bareQueue.RequestedHeight),
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-2400, -2000),
                };
                bareForm.Controls.Add(bareQueue);
                bareForm.Show();
                Application.DoEvents();
                var bareLoad = All(bareForm).First(control => control.Text == "载入蓝图");
                if (bareLoad.Enabled)
                    return Fail("没有目录时载入蓝图仍可点");
            }
            finally
            {
                bareRoot.Delete(true);
            }

            var levelBounds = ScreenBounds(level);
            var countBounds = ScreenBounds(count);
            var foreverBounds = ScreenBounds(forever);
            if (Math.Abs(levelBounds.Top - countBounds.Top) > 4 || Math.Abs(levelBounds.Top - foreverBounds.Top) > 4)
                return Fail("结束条件不在同一行");
            if (All(form).OfType<TextBox>().Any(box =>
                {
                    var bounds = ScreenBounds(box);
                    return bounds.Left >= foreverBounds.Right - 2 && Math.Abs(bounds.Top - foreverBounds.Top) < 8;
                }))
                return Fail("无限旁边不该有输入框");

            var addBounds = ScreenBounds(add);
            if (!client.Contains(addBounds))
                return Fail("添加超出窗口 " + addBounds + " client " + client);

            Console.WriteLine("layout-check ok");
            return 0;
        }
        finally
        {
            root.Delete(true);
        }
    }

    static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    static Rectangle ScreenBounds(Control control)
    {
        var origin = control.PointToScreen(Point.Empty);
        return new Rectangle(origin, control.Size);
    }

    static IEnumerable<Control> All(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in All(child))
                yield return nested;
        }
    }
}
