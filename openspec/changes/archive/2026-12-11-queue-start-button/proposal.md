# Proposal

## Why

现在插件在存档加载后自动驱动队列，人无法控制队列何时开始。需要一个"开始"按钮，由人显式启动设定的任务队列。

## What Changes

- `plans.json` 新增 `started` 标志（默认 false）
- 启动器新增"开始"按钮：游戏进程不在时禁用；点击后写 `started=true`
- 插件改为：存档已加载且 `started=true` 才开始驱动队列；未开始时 SHALL NOT 开始或停止主动作
- 暂停/继续、手动停止的现有行为不变

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 队列由启动器的开始按钮显式启动，不再存档加载即自动驱动

## Impact

- `MelvorQueueLauncher/QueueForm.cs`：新增开始按钮与启用状态
- `MelvorQueueLauncher/MainForm.cs`：向 QueueForm 提供游戏进程状态
- `ActiveActionQueue/PlanFile.cs`：`QueuePlan` 新增 `Started`
- `ActiveActionQueue/QueueLoop.cs`、`QueueSession.cs`：等开始信号才驱动
- `ActiveActionQueue.Tests/QueueTests.cs`：开始信号测试
