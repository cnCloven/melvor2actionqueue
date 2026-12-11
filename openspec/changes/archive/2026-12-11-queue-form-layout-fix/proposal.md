# Proposal

## Why

窗口高度按 `RequestedHeight` 计算，但实际布局比它高约 40–50px：级联编辑器隐藏行仍占空间、结束条件框高度与可见内容不一致。结果底部"添加"按钮整个被裁出窗口、"耗尽"单选只剩上半截，人看不到也点不到。

## What Changes

- `RequestedHeight` 与实际布局对齐：级联编辑器按实际占用的行高计（隐藏行不占空间），结束条件框高度与可见内容一致
- 修复后所有状态下底部控件（结束条件单选组、"添加"按钮）完整可见、可点击
- 不改 plans.json、catalog.json 格式，不改插件驱动逻辑

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 队列编辑器的结束条件区与添加按钮 SHALL 完整显示在窗口内，不被裁剪

## Impact

- `MelvorQueueLauncher/QueueForm.cs`：高度计算与布局对齐
- `MelvorQueueLauncher/MainForm.cs`：窗口高度跟随修正后的 RequestedHeight
