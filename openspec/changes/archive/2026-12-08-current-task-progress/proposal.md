# Proposal

## Why

制作次数设成 20 次后，当前任务做到了也不结束，人看不到离结束还差多少。启动器需要一条会自己刷新的进度，并且进度到头时当前任务必须结束。

## What Changes

- 启动器为当前队列项显示进度条和百分比，约每秒刷新
- 百分比按该项的停止目标计算：制作次数是已做次数 / 目标次数，等级是当前等级 / 目标等级，耗尽是已消耗 / 起始存量
- 游戏没有对应停止组件时（如采矿的制作次数），插件自己计进度；到 100% 时结束当前项并按现有规则接下一件
- 没有可计算目标的停止条件（银行满）不显示百分比
- 不改 plans.json 里人设定的停止条件，不改目录文件格式

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 当前任务显示自动刷新的完成百分比；制作次数等可计算的停止目标达到后结束当前项

## Impact

- `ActiveActionQueue/QueueMod.cs`：读取或累计当前进度，达到目标时结束当前项
- `MelvorQueueLauncher/QueueForm.cs`：进度条与百分比，随现有刷新读进度
- `ActiveActionQueue.Tests/QueueTests.cs`：进度换算与到点结束
