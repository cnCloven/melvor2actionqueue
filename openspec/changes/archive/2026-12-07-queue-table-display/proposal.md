# Proposal

## Why

队列窗口现在用 `ListBox` 逐行显示原始 `actionId` 文本（如 `MelvorBase:ShallowPools`），人看不出是哪件、停止条件是什么，也没有删除和多选操作。改成表格后，人一眼看到序号、技能路径、停止条件和状态，并能多选批量删除和移动。

## What Changes

- 队列显示从 `ListBox` 文本行改为 `DataGridView` 表格，四列：序号 | 技能+子层级 | 停止条件 | 状态，末尾加一列删除叉
- 第二列显示目录反查出的"技能 > 子级 > 叶子"路径（如"钓鱼 > 浅滩 > 浅水潭"），目录里找不到该 `actionId` 时退回显示原始 id
- 状态列文字（已结束/当前/暂停/未开始）加行颜色双保险：当前行高亮、已结束置灰、暂停用警示色
- 每行末尾叉删除该行；多选时点叉一次删除所有选中行；只允许删当前件之后的件（与上移/下移一致）
- 上移/下移支持单选或 Shift 连续选中的多行一起移动（保持相对顺序）；Ctrl 离散多选时上移/下移禁用
- `PlanEditor` 新增 `TryRemove`（删一个或多个索引）和 `TryMoveRange`（连续区间整体移动）
- **蓝图功能不在本次范围**：多选保存为蓝图、加载蓝图加入队列是后续变更，仅在此记录方向

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 队列编辑器从文本列表改为表格显示，新增删除与多选移动行为

## Impact

- `MelvorQueueLauncher/QueueForm.cs`：`ListBox` 换成 `DataGridView`，选择、移动、删除逻辑重写
- `ActiveActionQueue/PlanFile.cs`：`PlanEditor` 新增 `TryRemove`/`TryMoveRange`；新增目录路径反查（`actionId -> "技能 > 子级 > 叶子"`）
- `ActiveActionQueue.Tests/QueueTests.cs`：新增删除、区间移动、路径反查测试
- `plans.json` 格式不变；插件侧（目录抓取、队列驱动）不动
