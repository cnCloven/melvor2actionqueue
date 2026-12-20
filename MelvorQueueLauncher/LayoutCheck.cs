namespace MelvorLauncher;

using ActiveActionQueue;

internal static class LayoutCheck
{
    internal static int Run()
    {
        var root = Directory.CreateTempSubdirectory("melvor-layout");
        var bookPath = Path.Combine(AppContext.BaseDirectory, "RecipeBook.json");
        var previousBook = File.Exists(bookPath) ? File.ReadAllText(bookPath) : null;
        File.WriteAllText(bookPath, """
            {"build":"layout","recipes":[{"id":"MelvorBase:ArrowShaft","actionId":"MelvorBase:ArrowShaft","skillId":"MelvorBase:Fletching","skillName":"弓匠","name":"箭杆","fixed":true,"batch":20},{"id":"missing","actionId":"missing-action","name":"不在目录"}]}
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
            if (All(form).Any(control => control.Text == "添加"))
                return Fail("单独的添加还在");
            var addFront = All(form).First(control => control.Text == "添加到队首");
            var addBack = All(form).First(control => control.Text == "添加到队尾");
            if (start.Enabled)
                return Fail("游戏没开时开始仍可点");

            var client = form.RectangleToScreen(form.ClientRectangle);
            var startBounds = ScreenBounds(start);
            var clearBounds = ScreenBounds(clear);
            if (clearBounds.Left < startBounds.Right - 2 || Math.Abs(startBounds.Top - clearBounds.Top) > 8)
                return Fail("清除队列不在开始右侧");
            if (startBounds.Top > client.Top + 16)
                return Fail("开始不在窗口第一行");

            var clearFinished = All(form).First(control => control.Text == "清除已完成");
            var save = All(form).First(control => control.Text == "保存蓝图");
            var load = All(form).First(control => control.Text == "载入蓝图");
            var clearFinishedBounds = ScreenBounds(clearFinished);
            var saveBounds = ScreenBounds(save);
            var loadBounds = ScreenBounds(load);
            if (save.Enabled)
                return Fail("空表时保存蓝图仍可点");
            if (clearFinished.Enabled)
                return Fail("空表时清除已完成仍可点");
            if (clearFinishedBounds.Left < clearBounds.Right - 2 || Math.Abs(clearFinishedBounds.Top - clearBounds.Top) > 8)
                return Fail("清除已完成不在清除队列右侧");
            if (saveBounds.Left < clearFinishedBounds.Right - 2 || Math.Abs(saveBounds.Top - clearFinishedBounds.Top) > 8)
                return Fail("保存蓝图不在清除已完成右侧");
            if (loadBounds.Top > client.Top + 16 || loadBounds.Left < saveBounds.Right - 2)
                return Fail("载入蓝图不在第一行保存蓝图右侧");
            if (!load.Enabled)
                return Fail("有目录时载入蓝图不可点");
            var about = All(form).First(control => control.Text == "关于");
            var aboutBounds = ScreenBounds(about);
            if (aboutBounds.Top > client.Top + 16 || aboutBounds.Left < loadBounds.Right - 2)
                return Fail("关于不在第一行载入蓝图右侧");
            if (!about.Enabled)
                return Fail("关于不可点");
            if (QueueForm.AboutText("1.2.3") != "作者：Honooyama\n版本号：1.2.3\n源码地址：https://github.com/cnCloven/melvor2actionqueue")
                return Fail("关于文字不对");
            var shown = QueueForm.CurrentVersion();
            if (string.IsNullOrEmpty(shown) || shown.EndsWith(".0", StringComparison.Ordinal))
                return Fail("版本号不对 " + shown);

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
                var bareFront = All(bareForm).First(control => control.Text == "添加到队首");
                var bareBack = All(bareForm).First(control => control.Text == "添加到队尾");
                if (bareFront.Enabled || bareBack.Enabled)
                    return Fail("没有目录时添加仍可点");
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

            var frontBounds = ScreenBounds(addFront);
            var backBounds = ScreenBounds(addBack);
            if (!client.Contains(frontBounds) || !client.Contains(backBounds))
                return Fail("添加超出窗口 " + frontBounds + " " + backBounds + " client " + client);
            var grid = All(form).OfType<DataGridView>().First();
            var gridBounds = ScreenBounds(grid);
            if (frontBounds.Left < gridBounds.Right - 2 || backBounds.Left < gridBounds.Right - 2 || frontBounds.Top >= gridBounds.Bottom || backBounds.Top >= gridBounds.Bottom)
                return Fail("添加不在表格右侧 " + frontBounds + " " + backBounds + " grid " + gridBounds);
            if (backBounds.Top < frontBounds.Bottom - 2)
                return Fail("队尾不在队首下面");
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
            if (addFront.Height + 1 < addFront.PreferredSize.Height || addBack.Height + 1 < addBack.PreferredSize.Height)
                return Fail("添加被压扁 " + addFront.Height + " " + addBack.Height);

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

            var builtin = (CheckBox)All(form).First(control => control.Text == "自动采集原料");
            if (builtin.Checked)
                return Fail("自动采集原料一开始就勾着");
            builtin.Checked = true;
            Application.DoEvents();
            if (!builtin.Checked)
                return Fail("点了自动采集原料却没勾上");
            if (skill.Items.Cast<object>().Any(item => item.ToString()?.Contains("伐木", StringComparison.Ordinal) == true))
                return Fail("自动采集原料仍列出伐木 " + string.Join(" | ", skill.Items.Cast<object>().Select(item => item.ToString())));
            if (skill.Items.Cast<object>().Any(item => item.ToString()?.Contains("不在目录", StringComparison.Ordinal) == true))
                return Fail("目录里没有的配方仍列出");
            if (skill.Items.Count == 0 || skill.Items[0]?.ToString()?.Contains("弓匠", StringComparison.Ordinal) != true)
                return Fail("自动采集原料没有弓匠");
            skill.SelectedIndex = 0;
            Application.DoEvents();
            if (addFront.Enabled || addBack.Enabled)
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
            if (addFront.Enabled || addBack.Enabled)
                return Fail("总数量空着时添加仍可点");
            var totalBox = All(form).OfType<TextBox>().First(box => box.Visible && Beside(totalBounds, ScreenBounds(box)));
            totalBox.Text = "0";
            Application.DoEvents();
            if (addFront.Enabled || addBack.Enabled)
                return Fail("总数量为 0 时添加仍可点");
            if (FailIfNotExclusive(grade, total, grade, open) is int builtinExclusive && builtinExclusive != 0)
                return builtinExclusive;
            ((RadioButton)open).PerformClick();
            Application.DoEvents();
            if (!addFront.Enabled || !addBack.Enabled)
                return Fail("无限不能添加");
            ((Button)addBack).PerformClick();
            Application.DoEvents();
            var written = PlanStore.Read(Path.Combine(mod, "plans.json"));
            if (written == null || written.Items.Count != 1 || written.Items[0].ActionId != "MelvorBase:ArrowShaft" || written.Items[0].Stop.Kind != StopKind.Forever)
                return Fail("自动采集原料没有只添加一件无限");

            builtin.Checked = false;
            Application.DoEvents();
            if (builtin.Checked)
                return Fail("再点一次自动采集原料仍勾着");
            if (All(form).OfType<CheckBox>().Any(box => box.Text == "围栏"))
                return Fail("围栏勾选框还在");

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
