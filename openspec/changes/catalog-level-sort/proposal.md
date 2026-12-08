# Proposal

## Why

目录文件只带动作的 Id 和显示名，人看不出每个动作需要多少技能等级，也没法按等级挑选动作。把需求等级写进目录并在启动器里显示、排序后，人一眼就能按等级规划队列。

## What Changes

- `CatalogNode` 新增 `Level`（int?）：插件抓取目录时，从配方 `Requirements` 条件组里的 `ExperienceCondition` 读出最低经验值，经 `StandardExperienceTable.Default.GetLevelFromXp` 换算成等级写入 `catalog.json`
- 启动器级联下拉框显示 "名称 (Lv N)"；同级选项按等级升序排序，无等级的动作排最后且不显示等级
- `catalog.json` 向后兼容：旧目录文件没有 `Level` 字段时按无等级处理，不报错

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 目录动作带需求等级，启动器按等级显示并排序

## Impact

- `ActiveActionQueue/QueueMod.cs`：抓取配方时提取需求等级写入目录
- `ActiveActionQueue/PlanFile.cs`：`CatalogNode` 新增 `Level`
- `MelvorQueueLauncher/QueueForm.cs`：下拉框显示等级并按等级排序
- `ActiveActionQueue.Tests/QueueTests.cs`：等级提取、排序、无等级兜底测试
