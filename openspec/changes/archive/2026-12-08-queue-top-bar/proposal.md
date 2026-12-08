# Proposal

## Why

开始按钮夹在技能选单和结束条件中间，上移、下移占着一行却很少用。钓鱼、伐木这类不会自己耗尽的技能只能填等级或次数，不能一直做下去。清空队列也只改列表，游戏里正在做的那一件还在继续。

## What Changes

- 窗口第一行放「开始」和它右侧的「清除队列」；原来的状态文字留在这一行右侧
- **BREAKING** 去掉「上移」「下移」。队列顺序不能再改，只能删了再添加
- 技能、子级、结束条件收紧：结束条件的选项排在同一行
- 无限技能（伐木、采矿、钓鱼、偷窃、敏捷）的结束条件增加「无限」，没有输入框。选了它的那一件不会自己结束，排在后面的不会开始
- 点「清除队列」清空全部任务，并马上停止游戏里正在做的那一件。没有确认框。清空后要再点「开始」才会跑新加的任务
- 行末的叉删到队列空，不在这次范围内：那条路径不要求马上停止游戏里的动作

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 窗口第一行是开始和清除队列；去掉上移/下移；无限技能增加「无限」且不向游戏设置停止条件；清除队列清空计划并马上停止当前动作

## Impact

- `MelvorQueueLauncher/QueueForm.cs`：顶栏、去掉移动按钮、结束条件改成一行、无限选项
- `MelvorQueueLauncher/MainForm.cs`：状态文字挪到顶栏同一行，窗口高度跟着新的 `RequestedHeight`
- `ActiveActionQueue/StopMembers.cs`、`PlanFile.cs`：新的停止种类「无限」，添加时认这个种类，但不交给游戏的停止条件
- `ActiveActionQueue/QueueLoop.cs`、`QueueMod.cs`：计划从已开始变成未开始、且这一件是本队列开起来的时，马上 `ForceStopCurrent`，这次停止不当成手动暂停
- `ActiveActionQueue.Tests/QueueTests.cs`：无限不交接、清除后停止；上移/下移的界面要求删除。`PlanEditor.TryMove` / `TryMoveRange` 可留着，测试不必为了这次删掉
- 未归档的 `queue-start-button` 把「开始」放在上移/下移旁边，本变更把它挪到窗口第一行。未归档的 `queue-form-layout-fix` 仍写「两行单选」；以本变更为准，结束条件是同一行，添加按钮仍须完整可见
