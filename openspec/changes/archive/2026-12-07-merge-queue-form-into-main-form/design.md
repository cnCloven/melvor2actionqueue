# Design

## Context

现状（见 proposal.md - Why）：`Program.cs` 只运行 `MainForm`（"Melvor 任务队列"，460x200 状态窗口），但 `MainForm.OnShown` 立即 `ShowQueue()` 弹出第二个窗口 `QueueForm`（"主动作队列"，560x520 队列编辑器）。两个窗口职责不同：MainForm 管状态、装 mod、拉起并监视游戏；QueueForm 管计划列表与编辑。队列读写、mod 安装、游戏拉起与监视逻辑本次不动。

## Goals / Non-Goals

**Goals:**
- 启动后只显示一个窗口，队列编辑器嵌入其中，状态文字在同一窗口可见。
- 队列编辑逻辑（Reload、AddSelected、MoveSelected、SetPaused、BuildStop、ShowPlan）尽量原样保留，降低回归风险。

**Non-Goals:**
- 不改队列读写格式（catalog.json / plans.json）、不改插件、不改游戏拉起与监视逻辑。
- 不做 UI 美化或布局重构，只做合并。

## Decisions

**1. QueueForm 改为 UserControl，嵌入 MainForm（推荐）**

把 `QueueForm : Form` 改成 `QueueForm : UserControl`（类名保留，减少 diff），MainForm 里 `Controls.Add(queueControl)` 并 `Dock = DockStyle.Fill`。

- 备选 A：把 QueueForm 全部字段和事件搬进 MainForm，删掉 QueueForm.cs。缺点：MainForm 膨胀到约 500 行，两类职责混在一个类里。
- 备选 B（选定）：UserControl 保留自己的字段、事件和定时器，MainForm 只负责宿主和状态条。队列编辑逻辑一行不改，只是基类从 Form 换成 UserControl。
- 备选 C：保留两个 Form，启动时隐藏 MainForm。缺点：状态文字（"游戏已退出，退出码 X"）不可见，违背合并目的。

**2. 状态文字放窗口顶部状态条**

MainForm 里加一个 `Dock = DockStyle.Top`、高约 36px 的 Label（沿用 Microsoft YaHei UI），队列控件 `Dock = DockStyle.Fill`。底部已被队列编辑器的按钮行和编辑区占用，顶部不与它们冲突。

**3. 窗口尺寸取队列编辑器尺寸并加高状态条**

`ClientSize` 从 QueueForm 的 560x520 改为约 560x560（520 + 状态条）。窗口标题用 "Melvor 任务队列"。

**4. ShowQueue()、按钮和单实例守卫删除**

删除 `_queue` 字段、`ShowQueue()`、"主动作队列"按钮及其 Click。`GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables())` 挪进 MainForm 初始化（构造或 OnShown），结果传给嵌入的队列控件。`OnShown` 里不再弹第二个窗口，只保留 `BeginInvoke(PrepareAndOpenGame)`。

**5. Program.cs 不动**

仍 `Application.Run(new MainForm())`。

## Risks / Trade-offs

- [WinForms Dock 顺序敏感] → Controls.Add 顺序决定停靠布局：先加状态条再加队列控件；合并后手动跑一次确认布局。
- [基类从 Form 换成 UserControl，个别 Form-only API（如 Show/Activate）失效] → QueueForm 里没有用到这些 API（Show/Activate 都在 MainForm），风险低；编译即发现。
- [发布产物过期] → release\MelvorQueueLauncher\MelvorQueueLauncher.exe 需重新打包；release\ 不入库，无版本回滚问题。
