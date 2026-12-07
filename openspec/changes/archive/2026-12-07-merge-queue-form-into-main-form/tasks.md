# Tasks

## 1. QueueForm 改为 UserControl

- [x] 1.1 把 `QueueForm` 基类从 `Form` 改为 `UserControl`，删除 Form 专属设置（`StartPosition`、`FormBorderStyle`、`MaximizeBox`、`Text`），保留全部队列编辑逻辑（Reload、AddSelected、MoveSelected、SetPaused、BuildStop、ShowPlan、定时器）；验证 `dotnet build MelvorQueueLauncher` 编译通过
- [x] 1.2 确认 QueueForm 内没有依赖 `Form.Show`/`Activate`/`ShowDialog` 的调用（编译通过即验证，这些 API 只在 MainForm 用过）

## 2. MainForm 合并队列编辑器

- [x] 2.1 MainForm 加顶部状态条：`_status` 改为 `Dock = DockStyle.Top`、高约 36px，队列控件 `Dock = DockStyle.Fill`；验证布局代码编译通过
- [x] 2.2 MainForm 构造里定位游戏目录（`GameInstalls.Locate(AppContext.BaseDirectory, SteamLibraries.FindMelvorExecutables())`），创建 `QueueForm` UserControl 并加入 Controls；窗口 `ClientSize` 改为约 560x560，标题保持 "Melvor 任务队列"；验证编译通过
- [x] 2.3 删除 "主动作队列" 按钮、`_queue` 字段和 `ShowQueue()`；`OnShown` 只保留 `BeginInvoke(PrepareAndOpenGame)`；验证编译通过

## 3. 构建与验证

- [x] 3.1 `dotnet build ActiveActionQueue -c Release`，再 `dotnet build MelvorQueueLauncher -c Release`，两者都成功（启动器内嵌的 ActiveActionQueue.dll 来自 Release 产物）
- [x] 3.2 `dotnet test ActiveActionQueue.Tests` 全部通过，确认队列读写逻辑无回归
- [x] 3.3 `dotnet publish MelvorQueueLauncher -c Release -r win-x64 --self-contained true -o release\MelvorQueueLauncher`，启动 `release\MelvorQueueLauncher\MelvorQueueLauncher.exe`：只弹一个窗口，队列编辑器可见，状态文字在同一窗口更新（游戏打开/退出时），没有第二个"主动作队列"窗口

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied.
