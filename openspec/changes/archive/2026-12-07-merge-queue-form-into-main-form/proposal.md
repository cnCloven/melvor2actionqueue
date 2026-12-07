# Proposal

## Why

启动 `MelvorQueueLauncher.exe` 会同时弹出两个窗口：`Melvor 任务队列`（启动器状态窗口）和 `主动作队列`（队列编辑器）。两个窗口职责重叠、体验割裂，用户希望启动后只看到一个窗口。

## What Changes

- 把 `QueueForm` 的全部内容并进 `MainForm`：计划列表、添加/上移/下移/暂停/继续按钮、主动作与停止条件编辑器，都嵌入启动器窗口。
- 启动器状态文字（"启动器已运行"、"正在打开游戏…"、"游戏已退出，退出码 X"）变成同一窗口里的状态条。
- 删除 `MainForm` 里的 "主动作队列" 按钮和 `ShowQueue()` 的单实例守卫（`_queue is { IsDisposed: false }` → `Activate()`）。
- 启动时只弹一个窗口；`QueueForm` 不再作为独立窗口存在。
- 定位游戏目录的逻辑（`GameInstalls.Locate`）从 `ShowQueue()` 挪进合并后的窗口初始化。
- 不改变队列读写、mod 安装、游戏拉起与监视逻辑。

## Capabilities

### New Capabilities

（无）

### Modified Capabilities

- `active-action-queue`: 新增需求「启动器只显示一个窗口」——队列编辑器嵌入启动器窗口，状态文字在同一窗口显示，启动时不再弹出第二个窗口；同步更新「没有目录文件时不能添加」里"打开主动作队列"的场景措辞，使其符合合并后的界面。

## Impact

- `MelvorQueueLauncher/MainForm.cs`：变大并嵌入队列编辑器控件，状态文字改为状态条。
- `MelvorQueueLauncher/QueueForm.cs`：内容并入 `MainForm` 后删除（或按 design 决定保留方式）。
- `MelvorQueueLauncher/Program.cs`：无需改动（仍只运行 `MainForm`）。
- `ActiveActionQueue.Tests/QueueTests.cs`：不涉及 UI，无需改动。
- 发布产物：重新打包后仍进入本地 `release\MelvorQueueLauncher\`。
