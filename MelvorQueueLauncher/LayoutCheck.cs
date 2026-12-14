namespace MelvorLauncher;

using ActiveActionQueue;

internal static class LayoutCheck
{
    internal static int Run()
    {
        var root = Directory.CreateTempSubdirectory("melvor-layout");
        var bookPath = Path.Combine(AppContext.BaseDirectory, "RecipeBook.json");
        var previousBook = File.Exists(bookPath) ? File.ReadAllText(bookPath) : null;
        var enclosurePath = Path.Combine(AppContext.BaseDirectory, "Enclosures.json");
        var previousEnclosures = File.Exists(enclosurePath) ? File.ReadAllText(enclosurePath) : null;
        File.WriteAllText(bookPath, """
            {"build":"layout","recipes":[{"id":"MelvorBase:ArrowShaft","actionId":"MelvorBase:ArrowShaft","skillId":"MelvorBase:Fletching","skillName":"弓匠","name":"箭杆","fixed":true,"batch":20},{"id":"missing","actionId":"missing-action","name":"不在目录"},{"id":"MelvorBase:OakTree","actionId":"MelvorBase:Woodcutting>MelvorBase:OakTree","skillId":"MelvorBase:Woodcutting","name":"橡树","fixed":true,"productId":"MelvorBase:OakLog","batch":1,"plot":true},{"id":"MelvorBase:MapleTree","actionId":"MelvorBase:Woodcutting>MelvorBase:MapleTree","skillId":"MelvorBase:Woodcutting","name":"枫树","fixed":true,"productId":"MelvorBase:MapleLog","batch":1,"plot":true}]}
            """);
        File.WriteAllText(enclosurePath, """
            {"build":"layout","tiers":[{"id":"MelvorBase:ChickenCoopI","name":"鸡舍 I","level":5,"upgradesTo":"MelvorBase:ChickenCoopII","costs":[{"itemId":"MelvorBase:NormalLog","name":"普通原木","quantity":250}]},{"id":"MelvorBase:ChickenCoopII","name":"鸡舍 II","level":8,"upgradesTo":"MelvorBase:ChickenCoopIII","costs":[{"itemId":"MelvorBase:OakLog","name":"橡木","quantity":500}]},{"id":"MelvorBase:ChickenCoopIII","name":"鸡舍 III","level":15,"upgradesTo":"MelvorBase:ChickenCoopVI","costs":[{"itemId":"MelvorBase:OakLog","name":"橡木","quantity":500}]},{"id":"MelvorBase:PastureI","name":"牛羊牧场 I","level":1,"costs":[{"itemId":"MelvorBase:NormalLog","name":"普通原木","quantity":200}]},{"id":"MelvorBase:ChickenCoopVI","name":"鸡舍 VI","level":45,"costs":[{"itemId":"MelvorBase:MapleLog","name":"枫木","quantity":625},{"itemId":"MelvorBase:AdamantiteBar","name":"精金锭","quantity":40}]}]}
            """);
        try
        {
            var exe = Path.Combine(root.FullName, "Melvor2.exe");
            File.WriteAllBytes(exe, Array.Empty<byte>());
            PlaceLoader(root.FullName);
            var mod = Path.Combine(root.FullName, "mods", "ActiveActionQueue");
            Directory.CreateDirectory(mod);
            CatalogStore.Write(Path.Combine(mod, "catalog.json"), new[]
            {
                new CatalogNode
                {
                    Id = "MelvorBase:Woodcutting",
                    Name = "伐木",
                    Children = { CatalogNode.Leaf("MelvorBase:Woodcutting>MelvorBase:OakTree", "橡树"), CatalogNode.Leaf("MelvorBase:Woodcutting>MelvorBase:MapleTree", "枫树") },
                },
                new CatalogNode
                {
                    Id = "MelvorBase:Fletching",
                    Name = "弓匠",
                    Children = { new CatalogNode { Id = "MelvorBase:ArrowShaft", Name = "箭杆", Level = 5 } },
                },
                new CatalogNode
                {
                    Id = "MelvorBase:Cooking",
                    Name = "烹饪",
                    Children =
                    {
                        new CatalogNode
                        {
                            Id = "basic-food",
                            Name = "基础食物",
                            Children = { CatalogNode.Leaf("minnow", "月光米诺鱼") },
                        },
                    },
                },
            });

            var queue = new QueueForm(new GameLocation(exe, null)) { Dock = DockStyle.Fill };
            queue.GameRunningProvider = () => false;
            using var form = new Form
            {
                Text = "layout-check",
                ClientSize = new Size(760, 560),
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2000, -2000),
            };
            form.Controls.Add(queue);
            form.Show();
            queue.StatusText = "启动器已运行";
            Application.DoEvents();
            var heightBefore = form.ClientSize.Height;

            var skill = All(form).OfType<ComboBox>().First(box => box.Name == "ManualSkill");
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
                PlaceLoader(bareRoot.FullName);
                var bareQueue = new QueueForm(new GameLocation(bareExe, null)) { Dock = DockStyle.Fill };
                using var bareForm = new Form
                {
                    ClientSize = new Size(760, 560),
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-2400, -2000),
                };
                bareForm.Controls.Add(bareQueue);
                bareForm.Show();
                bareQueue.StatusText = "启动器已运行";
                Application.DoEvents();
                var bareLoad = All(bareForm).First(control => control.Text == "载入蓝图");
                if (bareLoad.Enabled)
                    return Fail("没有目录时载入蓝图仍可点");
                if (All(bareForm).Any(control => control.Text == "启动器已运行"))
                    return Fail("有原因时仍显示启动器状态");
                var bareClient = bareForm.RectangleToScreen(bareForm.ClientRectangle);
                var bareReason = All(bareForm).First(control => control.Text == "游戏还没报出动作");
                var bareReasonBounds = ScreenBounds(bareReason);
                if (bareReasonBounds.Top <= bareClient.Top + 16)
                    return Fail("原因仍在第一行");
                if (bareReasonBounds.Bottom < bareClient.Bottom - 4)
                    return Fail("原因没贴底 " + bareReasonBounds + " client " + bareClient);
            }
            finally
            {
                bareRoot.Delete(true);
            }

            var levelBounds = ScreenBounds(level);
            var countBounds = ScreenBounds(count);
            var foreverBounds = ScreenBounds(forever);
            if (countBounds.Top < levelBounds.Bottom - 2 || foreverBounds.Top < countBounds.Bottom - 2)
                return Fail("结束条件没有纵向排列 " + levelBounds + " " + countBounds + " " + foreverBounds);
            if (Math.Abs(levelBounds.Left - countBounds.Left) > 6 || Math.Abs(levelBounds.Left - foreverBounds.Left) > 6)
                return Fail("结束条件没有左对齐");
            var boxes = All(form).OfType<TextBox>().Select(ScreenBounds).ToList();
            if (!boxes.Any(box => Beside(levelBounds, box)) || !boxes.Any(box => Beside(countBounds, box)))
                return Fail("等级或次数右侧没有输入框");
            if (boxes.Any(box => Beside(foreverBounds, box)))
                return Fail("无限旁边不该有输入框");
            if (FailIfNotExclusive(count, level, count, forever) is int exclusive && exclusive != 0)
                return exclusive;

            var addBounds = ScreenBounds(add);
            if (!client.Contains(addBounds))
                return Fail("添加超出窗口 " + addBounds + " client " + client);
            var grid = All(form).OfType<DataGridView>().First();
            var gridBounds = ScreenBounds(grid);
            if (addBounds.Left < gridBounds.Right - 2 || addBounds.Top >= gridBounds.Bottom)
                return Fail("添加不在表格右侧 " + addBounds + " grid " + gridBounds);
            if (!client.Contains(foreverBounds))
                return Fail("无限超出窗口 " + foreverBounds + " client " + client);
            if (All(form).Any(control => control.Text == "套用"))
                return Fail("套用还在");
            if (form.ClientSize.Height != 560 || form.ClientSize.Height != heightBefore)
                return Fail("展开子级后窗口变高");
            var hiddenLevel = All(form).FirstOrDefault(control => control.Text == "子级2");
            if (hiddenLevel is { Visible: true, Height: > 0 })
                return Fail("没展开的子级仍占高度");
            foreach (var box in All(form).OfType<ComboBox>())
            {
                if (box.Visible && box.Height + 1 < box.PreferredHeight)
                    return Fail("下拉被压扁 " + box.Height + " < " + box.PreferredHeight);
            }

            var childBox = All(form).OfType<ComboBox>().FirstOrDefault(box => box.Visible && box.Name != "ManualSkill");
            if (childBox != null && ScreenBounds(level).Top - ScreenBounds(childBox).Bottom > 48)
                return Fail("藏起来的子级仍把结束条件顶下去");
            if (level.Height + 1 < level.PreferredSize.Height)
                return Fail("等级被压扁 " + level.Height + " < " + level.PreferredSize.Height);
            if (add.Height + 1 < add.PreferredSize.Height)
                return Fail("添加被压扁 " + add.Height + " < " + add.PreferredSize.Height);

            for (var i = 0; i < skill.Items.Count; i++)
            {
                if (skill.Items[i]?.ToString()?.Contains("烹饪", StringComparison.Ordinal) == true)
                    skill.SelectedIndex = i;
            }

            Application.DoEvents();
            var consume = All(form).First(control => control.Visible && control.Text == "消耗次数");
            var reach = All(form).First(control => control.Visible && control.Text == "到达等级");
            var exhaust = All(form).First(control => control.Visible && control.Text == "耗尽");
            var consumeBounds = ScreenBounds(consume);
            var reachBounds = ScreenBounds(reach);
            var exhaustBounds = ScreenBounds(exhaust);
            if (reachBounds.Top < consumeBounds.Bottom - 2 || exhaustBounds.Top < reachBounds.Bottom - 2)
                return Fail("耗材结束条件没有纵向排列 " + consumeBounds + " " + reachBounds + " " + exhaustBounds);
            if (!client.Contains(consumeBounds) || !client.Contains(reachBounds) || !client.Contains(exhaustBounds))
                return Fail("耗尽超出窗口 " + exhaustBounds + " client " + client);
            boxes = All(form).OfType<TextBox>().Where(box => box.Visible).Select(ScreenBounds).ToList();
            if (!boxes.Any(box => Beside(consumeBounds, box)) || !boxes.Any(box => Beside(reachBounds, box)))
                return Fail("消耗次数或到达等级右侧没有输入框");
            if (boxes.Any(box => Beside(exhaustBounds, box)))
                return Fail("耗尽旁边不该有输入框");
            if (FailIfNotExclusive(reach, consume, reach, exhaust) is int materialExclusive && materialExclusive != 0)
                return materialExclusive;

            var builtin = (CheckBox)All(form).First(control => control.Text == "内置配方");
            if (builtin.Checked)
                return Fail("内置配方一开始就勾着");
            builtin.Checked = true;
            Application.DoEvents();
            if (!builtin.Checked)
                return Fail("点了内置配方却没勾上");
            if (skill.Items.Cast<object>().Any(item => item.ToString()?.Contains("伐木", StringComparison.Ordinal) == true))
                return Fail("内置配方仍列出伐木 " + string.Join(" | ", skill.Items.Cast<object>().Select(item => item.ToString())));
            if (skill.Items.Cast<object>().Any(item => item.ToString()?.Contains("不在目录", StringComparison.Ordinal) == true))
                return Fail("目录里没有的配方仍列出");
            if (skill.Items.Count == 0 || skill.Items[0]?.ToString()?.Contains("弓匠", StringComparison.Ordinal) != true)
                return Fail("内置配方没有弓匠");
            skill.SelectedIndex = 0;
            Application.DoEvents();
            if (add.Enabled)
                return Fail("没选到叶子时添加仍可点");
            var shaft = All(form).OfType<ComboBox>().First(box => box.Visible && box.Name != "ManualSkill");
            var shaftIndex = -1;
            for (var i = 0; i < shaft.Items.Count; i++)
            {
                if (shaft.Items[i]?.ToString()?.Contains("箭杆 (Lv 5)", StringComparison.Ordinal) == true)
                    shaftIndex = i;
            }
            if (shaftIndex < 0)
                return Fail("箭杆没有按等级显示");
            shaft.SelectedIndex = shaftIndex;
            Application.DoEvents();
            var total = All(form).First(control => control.Visible && control.Text == "总数量");
            var grade = All(form).First(control => control.Visible && control.Text == "总等级");
            var open = All(form).First(control => control.Visible && control.Text == "无限" && control != forever);
            var totalBounds = ScreenBounds(total);
            var gradeBounds = ScreenBounds(grade);
            var openBounds = ScreenBounds(open);
            if (gradeBounds.Top < totalBounds.Bottom - 2 || openBounds.Top < gradeBounds.Bottom - 2)
                return Fail("内置结束条件没有纵向排列");
            if (!client.Contains(openBounds))
                return Fail("内置无限超出窗口");
            var visibleBoxes = All(form).OfType<TextBox>().Where(box => box.Visible).Select(ScreenBounds).ToList();
            if (!visibleBoxes.Any(box => Beside(totalBounds, box)) || !visibleBoxes.Any(box => Beside(gradeBounds, box)))
                return Fail("总数量或总等级右侧没有输入框");
            if (visibleBoxes.Any(box => Beside(openBounds, box)))
                return Fail("内置无限旁边不该有输入框");
            if (add.Enabled)
                return Fail("总数量空着时添加仍可点");
            var totalBox = All(form).OfType<TextBox>().First(box => box.Visible && Beside(totalBounds, ScreenBounds(box)));
            totalBox.Text = "0";
            Application.DoEvents();
            if (add.Enabled)
                return Fail("总数量为 0 时添加仍可点");
            if (FailIfNotExclusive(grade, total, grade, open) is int builtinExclusive && builtinExclusive != 0)
                return builtinExclusive;
            ((RadioButton)open).PerformClick();
            Application.DoEvents();
            if (!add.Enabled)
                return Fail("无限不能添加");
            ((Button)add).PerformClick();
            Application.DoEvents();
            var written = PlanStore.Read(Path.Combine(mod, "plans.json"));
            if (written == null || written.Items.Count != 1 || written.Items[0].ActionId != "MelvorBase:ArrowShaft" || written.Items[0].Stop.Kind != StopKind.Forever)
                return Fail("内置配方没有只添加一件无限");

            builtin.Checked = false;
            Application.DoEvents();
            if (builtin.Checked)
                return Fail("再点一次内置配方仍勾着");

            var enclosure = (CheckBox)All(form).First(control => control.Text == "围栏");
            if (enclosure.Checked)
                return Fail("围栏一开始就勾着");
            enclosure.Checked = true;
            Application.DoEvents();
            if (!enclosure.Checked || builtin.Checked)
                return Fail("勾上围栏后内置配方仍勾着");
            if (skill.Items.Count < 2 || skill.Items[0]?.ToString()?.Contains("牛羊牧场", StringComparison.Ordinal) != true)
                return Fail("牛羊牧场没有排在鸡舍前面 " + string.Join(" | ", skill.Items.Cast<object>().Select(item => item.ToString())));
            if (All(form).Any(control => control.Visible && (control.Text == "总数量" || control.Text == "总等级" || control.Text == "无限" || control.Text == "次数")))
                return Fail("围栏模式仍显示结束条件");
            if (All(form).OfType<TextBox>().Any(box => box.Visible))
                return Fail("围栏模式仍有次数输入框");
            skill.SelectedIndex = 1;
            Application.DoEvents();
            var tiers = All(form).OfType<ComboBox>().First(box => box.Visible && box.Name != "ManualSkill");
            var coopThree = -1;
            var coopTwo = -1;
            for (var i = 0; i < tiers.Items.Count; i++)
            {
                var text = tiers.Items[i]?.ToString() ?? "";
                if (text.Contains("鸡舍 III", StringComparison.Ordinal))
                    coopThree = i;
                if (text.Contains("鸡舍 II", StringComparison.Ordinal))
                    coopTwo = i;
            }
            if (coopTwo < 0 || coopThree < coopTwo)
                return Fail("鸡舍 III 没有排在 II 之后 " + string.Join(" | ", tiers.Items.Cast<object>().Select(item => item.ToString())));
            tiers.SelectedIndex = coopTwo;
            Application.DoEvents();
            var coopNote = string.Join(" ", All(form).OfType<Label>().Where(label => label.Visible).Select(label => label.Text));
            if (coopNote.Contains("自备", StringComparison.Ordinal))
                return Fail("鸡舍 III 不该有自备");
            if (!coopNote.Contains("橡树 500 次", StringComparison.Ordinal))
                return Fail("鸡舍 III 没写橡树 500 次");
            if (!add.Enabled)
                return Fail("鸡舍 III 不能添加");
            ((Button)add).PerformClick();
            Application.DoEvents();
            var afterCoop = PlanStore.Read(Path.Combine(mod, "plans.json"));
            if (afterCoop == null || afterCoop.Items.Count != 2 || afterCoop.Items[1].ActionId != "MelvorBase:Woodcutting>MelvorBase:OakTree" || afterCoop.Items[1].Stop.Count != 500)
                return Fail("鸡舍 III 没有追加橡树 500 次");
            skill.SelectedIndex = 1;
            Application.DoEvents();
            var six = All(form).OfType<ComboBox>().First(box => box.Visible && box.Name != "ManualSkill");
            var sixIndex = -1;
            for (var i = 0; i < six.Items.Count; i++)
            {
                if (six.Items[i]?.ToString()?.Contains("鸡舍 VI", StringComparison.Ordinal) == true)
                    sixIndex = i;
            }
            if (sixIndex < 0)
                return Fail("鸡舍链里没有鸡舍 VI");
            six.SelectedIndex = sixIndex;
            Application.DoEvents();
            var sixNote = string.Join(" ", All(form).OfType<Label>().Where(label => label.Visible).Select(label => label.Text));
            if (!sixNote.Contains("枫树 625 次", StringComparison.Ordinal) || !sixNote.Contains("自备 精金锭 40", StringComparison.Ordinal))
                return Fail("鸡舍 VI 没写枫树和精金锭 " + sixNote);
            enclosure.Checked = false;
            Application.DoEvents();
            if (enclosure.Checked)
                return Fail("取消围栏后仍勾着");
            for (var i = 0; i < skill.Items.Count; i++)
            {
                if (skill.Items[i]?.ToString()?.Contains("伐木", StringComparison.Ordinal) == true)
                    skill.SelectedIndex = i;
            }
            Application.DoEvents();
            if (!All(form).Any(control => control.Visible && control.Text == "等级"))
                return Fail("回到手选后没有等级");
            if (All(form).Any(control => control.Visible && control.Text == "总数量"))
                return Fail("回到手选后仍显示总数量");

            var status = All(form).FirstOrDefault(control => control.Text == "启动器已运行");
            if (status == null)
                return Fail("状态文字不见了");
            var statusBounds = ScreenBounds(status);
            if (statusBounds.Top <= client.Top + 16)
                return Fail("状态文字仍在第一行");
            if (statusBounds.Bottom < client.Bottom - 4)
                return Fail("状态文字没贴底 " + statusBounds + " client " + client);

            var idleDot = All(form).First(control => control.Text == "●").ForeColor;
            queue.GameRunningProvider = () => true;
            var runningDot = All(form).First(control => control.Text == "●").ForeColor;
            if (idleDot.ToArgb() == runningDot.ToArgb())
                return Fail("游戏在跑与否圆点颜色相同");
            if (All(form).OfType<ProgressBar>().Any())
                return Fail("表格上方还有进度条");

            var progressRoot = Directory.CreateTempSubdirectory("melvor-layout-progress");
            try
            {
                using var progressForm = OpenQueue(progressRoot, StopKind.CraftCount, new Point(-3200, -2000));
                var percentText = All(progressForm).FirstOrDefault(control => control.Visible && control.Text.Contains("25%", StringComparison.Ordinal));
                if (percentText == null)
                    return Fail("当前行没有百分比");
                if (!percentText.Text.Contains("5/20", StringComparison.Ordinal))
                    return Fail("当前行没有已做个数 " + percentText.Text);
                var progressGrid = All(progressForm).OfType<DataGridView>().First();
                var rowRect = progressGrid.GetRowDisplayRectangle(0, false);
                var rowScreen = new Rectangle(progressGrid.PointToScreen(rowRect.Location), rowRect.Size);
                if (!rowScreen.Contains(ScreenBounds(percentText)))
                    return Fail("百分比不在当前行内 " + ScreenBounds(percentText) + " row " + rowScreen);
                var meter = All(progressForm).FirstOrDefault(control => control is Panel && control.Height == 3 && control.Visible);
                if (meter == null || !rowScreen.Contains(ScreenBounds(meter)))
                    return Fail("进度色条不在当前行内");
                if (!IsDark(progressForm.BackColor))
                    return Fail("客户区不是深色 " + progressForm.BackColor);
                var current = progressGrid.Rows[0].DefaultCellStyle;
                if (!IsGreen(current.BackColor))
                    return Fail("当前行不是绿色 " + current.BackColor);
                if (!SelectionStandsOut(current))
                    return Fail("选中的当前行看不出来 " + current.SelectionBackColor + " / " + current.BackColor);
                var indexFont = progressGrid.Columns[0].DefaultCellStyle.Font;
                var pathFont = progressGrid.Columns[1].DefaultCellStyle.Font;
                if (indexFont == null || (indexFont.Name != "Cascadia Mono" && indexFont.Name != "Consolas"))
                    return Fail("序号列不是等宽 " + indexFont?.Name);
                if (pathFont == null || pathFont.Name != "Microsoft YaHei UI")
                    return Fail("路径列不是微软雅黑 " + pathFont?.Name);
                if (progressGrid.Columns[1].AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill)
                    return Fail("路径列仍是自动撑满，列宽拖不动");
                var stopColumn = progressGrid.Columns[2];
                var stopWidth = stopColumn.Width;
                stopColumn.Width = stopWidth + 40;
                Application.DoEvents();
                if (stopColumn.Width != stopWidth + 40)
                    return Fail("停止条件列宽没有保住 " + stopColumn.Width);
                var pathColumn = progressGrid.Columns[1];
                var pathWanted = Math.Max(pathColumn.MinimumWidth, pathColumn.Width - 36);
                pathColumn.Width = pathWanted;
                Application.DoEvents();
                if (pathColumn.Width != pathWanted)
                    return Fail("路径列宽被弹回去 " + pathColumn.Width + " 应是 " + pathWanted);
                if (stopColumn.Width != stopWidth + 40)
                    return Fail("拉开路径列时停止条件列宽被改掉 " + stopColumn.Width);
                var gridClient = progressGrid.RectangleToScreen(progressGrid.ClientRectangle);
                if (!gridClient.Contains(ScreenBounds(percentText)))
                    return Fail("进度数字不在看得见的表格里 " + ScreenBounds(percentText));
            }
            finally
            {
                progressRoot.Delete(true);
            }

            var foreverRoot = Directory.CreateTempSubdirectory("melvor-layout-forever");
            try
            {
                using var foreverForm = OpenQueue(foreverRoot, StopKind.Forever, new Point(-2800, -2000));
                if (All(foreverForm).Any(control => control.Visible && control.Text.Contains('%')))
                    return Fail("无限仍显示百分比");
                if (All(foreverForm).Any(control => control.Visible && control is Panel && control.Height == 3))
                    return Fail("无限仍画进度条");
            }
            finally
            {
                foreverRoot.Delete(true);
            }

            var colorRoot = Directory.CreateTempSubdirectory("melvor-layout-color");
            try
            {
                using var colorForm = OpenQueue(colorRoot, StopKind.CraftCount, new Point(-3600, -2000), pausedAt: 1, items: 3);
                var colorGrid = All(colorForm).OfType<DataGridView>().First();
                var done = colorGrid.Rows[0].DefaultCellStyle;
                var paused = colorGrid.Rows[1].DefaultCellStyle;
                if (!IsGray(done.ForeColor) || IsLight(done.BackColor))
                    return Fail("已结束行不是灰字或铺了浅底 " + done.ForeColor + " / " + done.BackColor);
                if (!IsAmber(paused.BackColor))
                    return Fail("暂停行不是琥珀色 " + paused.BackColor);
                if (!SelectionStandsOut(done) || !SelectionStandsOut(paused))
                    return Fail("选中行看不出来 " + done.SelectionBackColor + " / " + paused.SelectionBackColor);
            }
            finally
            {
                colorRoot.Delete(true);
            }

            using (var main = new MainForm())
            {
                if (main.FormBorderStyle != FormBorderStyle.Sizable || !main.MaximizeBox)
                    return Fail("窗口不能调整大小");
                _ = main.Handle;
                main.Size = new Size(400, 300);
                if (main.Size.Width + 2 < main.MinimumSize.Width || main.Size.Height + 2 < main.MinimumSize.Height)
                    return Fail("窗口能缩得比默认还小 " + main.Size + " min " + main.MinimumSize);
            }

            Console.WriteLine("layout-check ok");
            return 0;
        }
        finally
        {
            root.Delete(true);
            if (previousBook == null)
                File.Delete(bookPath);
            else
                File.WriteAllText(bookPath, previousBook);
            if (previousEnclosures == null)
                File.Delete(enclosurePath);
            else
                File.WriteAllText(enclosurePath, previousEnclosures);
        }
    }

    static bool SelectionStandsOut(DataGridViewCellStyle style)
    {
        var back = style.BackColor;
        var selected = style.SelectionBackColor;
        var delta = Math.Abs(selected.R - back.R) + Math.Abs(selected.G - back.G) + Math.Abs(selected.B - back.B);
        return selected.ToArgb() != back.ToArgb() && delta >= 48 && selected.B > selected.R;
    }

    static bool IsDark(Color color) => Luma(color) < 80;

    static bool IsLight(Color color) => Luma(color) > 180;

    static int Luma(Color color) => (color.R * 299 + color.G * 587 + color.B * 114) / 1000;

    static bool IsGreen(Color color) => color.G > color.R + 15 && color.G > color.B + 10;

    static bool IsAmber(Color color) => color.R > color.B + 20 && color.G > color.B + 10 && color.R + 15 >= color.G;

    static bool IsGray(Color color)
    {
        var max = Math.Max(color.R, Math.Max(color.G, color.B));
        var min = Math.Min(color.R, Math.Min(color.G, color.B));
        return max - min < 40 && max < 200;
    }

    static void PlaceLoader(string gameDir)
    {
        Directory.CreateDirectory(Path.Combine(gameDir, LoaderInstall.FolderName));
        File.WriteAllBytes(Path.Combine(gameDir, LoaderInstall.FolderName, LoaderInstall.DllName), Array.Empty<byte>());
        File.WriteAllText(Path.Combine(gameDir, LoaderInstall.OverrideName), "loader");
    }

    static Form OpenQueue(DirectoryInfo root, StopKind kind, Point location, int pausedAt = -1, int items = 1)
    {
        var exe = Path.Combine(root.FullName, "Melvor2.exe");
        File.WriteAllBytes(exe, Array.Empty<byte>());
        PlaceLoader(root.FullName);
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
        var plan = new QueuePlan { Started = true, Paused = pausedAt >= 0, Index = pausedAt >= 0 ? pausedAt : 0 };
        for (var i = 0; i < items; i++)
        {
            plan.Items.Add(new PlanItem
            {
                ActionId = "oak",
                Stop = new StopSpec { Kind = kind, Count = kind == StopKind.CraftCount ? 20 : null },
            });
        }

        PlanStore.Write(Path.Combine(mod, "plans.json"), plan);
        ProgressStore.Write(Path.Combine(mod, "progress.json"), new TaskProgress { Done = 5, Target = 20 });
        var queue = new QueueForm(new GameLocation(exe, null)) { Dock = DockStyle.Fill };
        var form = new Form
        {
            ClientSize = new Size(760, 560),
            StartPosition = FormStartPosition.Manual,
            Location = location,
        };
        form.Controls.Add(queue);
        form.Show();
        Application.DoEvents();
        return form;
    }

    static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    static int FailIfNotExclusive(Control chosen, params Control[] group)
    {
        ((RadioButton)chosen).PerformClick();
        Application.DoEvents();
        foreach (var control in group)
        {
            var radio = (RadioButton)control;
            var should = ReferenceEquals(radio, chosen);
            if (radio.Checked != should)
                return Fail(should ? "点了仍没选中 " + radio.Text : "结束条件可以多选，仍选中 " + radio.Text);
        }

        return 0;
    }

    static bool Beside(Rectangle label, Rectangle box) =>
        box.Left >= label.Right - 2 && Math.Abs(box.Top - label.Top) < 8;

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
