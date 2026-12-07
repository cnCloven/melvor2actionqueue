# Proposal

## Why

目录文件是扁平的：插件从游戏实体里抓出 1126 条主动作，启动器用一个下拉框全部列出，人根本选不到想要的主动作。游戏本身有层级（技能 → 位置/分类 → 动作），目录没有利用它。

## What Changes

- 插件抓取层级目录：按技能实体分组，每个技能下按游戏自己的子级（如钓鱼的位置、配方的分类）逐层列出动作，写进 `catalog.json`。
- `catalog.json` 从扁平的 `actions` 列表改为树形结构。**BREAKING**：启动器与插件两侧同步改，旧格式不再读写。
- 启动器把单个"主动作"下拉框换成级联下拉框：先选技能，再选下一级，逐级列出对应选项，直到叶子动作。
- 本变更不做战斗/被动/非战斗三大类分组，只要求能抓取全部技能作为第一级选项。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 目录文件从扁平改为层级树；启动器添加主动作从单个下拉框改为级联下拉框。

## Impact

- `ActiveActionQueue/QueueMod.cs`：`LiveWorld.ListActions`/`Collect` 改为按技能实体抓层级；`CatalogStore.Write` 写树形格式。
- `ActiveActionQueue/PlanFile.cs`：`CatalogEntry`/`CatalogStore` 的读写格式。
- `MelvorQueueLauncher/QueueForm.cs`：添加区从单个下拉框改为级联下拉框。
- `ActiveActionQueue.Tests/QueueTests.cs`：目录读写与 UI 状态相关测试随格式更新。
