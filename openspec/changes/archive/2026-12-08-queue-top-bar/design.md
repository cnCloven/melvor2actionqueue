# Design

## Context

见 proposal.md。窗口现在是 MainForm 顶上一条状态文字，下面 QueueForm 里依次是插件状态、进度条、表格、技能级联、`开始`/`上移`/`下移`、结束条件。`QueueLoop.Tick` 在 `plan.Started == false` 时直接返回，不开始也不停止。`Replace` 只在当前件被换成另一件时清掉武装，不调用 `LiveWorld.ForceStopCurrent`。`ForceStopCurrent` 已会 `TryStop(true)`；自己引起的停止靠 `_ignoreOwnStop` 避免被当成手动暂停。

## Goals / Non-Goals

**Goals:**

- 开始和清除队列在窗口第一行，状态文字同一行
- 结束条件同一行，技能行更矮，添加按钮仍完整可见
- 无限能添加、能显示，开始时不向游戏设停止条件，也不交接
- 清除把计划写成未开始的空队列，并马上停掉本队列开着的动作

**Non-Goals:**

- 行末的叉删到空队列时，不要求停止游戏里的动作
- 不恢复拖拽排序；`PlanEditor.TryMove` / `TryMoveRange` 留着，这次只摘掉按钮
- 不为清除加确认框
- 不改五种既有停止条件交给游戏的方式

## Decisions

1. **顶栏放在 QueueForm，MainForm 不再单独占一条状态行**
   QueueForm 最上方一行：`开始`、`清除队列`、状态文字（MainForm 把「游戏已打开」这类文字写到这一行的标签上）。插件状态 `_reason` 和进度条仍在这行下面。备选：顶栏放在 MainForm——拒绝，按钮要点计划文件，逻辑已经在 QueueForm。
2. **行高 30 改为 24；结束条件合成一行**
   级联里隐藏行仍把行高置 0。结束条件不再每种占一行：左边「结束条件」标签，右边同一行排单选和输入框，下一行只留「添加」。`RequestedHeight` 去掉底部 `ButtonsHeight`，改成顶栏高度 + 插件状态 + 进度条 + 可见技能行 + 结束条件两行 + 表格最小高度。这样多了「无限」也不会比现在更高，添加按钮不会再被裁出窗口。
3. **新停止种类 `StopKind.Forever`，计划里写成 `forever`，表格显示「无限」**
   `PlanEditor.TryAdd` 接受它。`GameStopHand` 对它不调用 `SetStopCondition` / `SetStopGoal`。插件开始该件时跳过设停止条件，不打「设停止条件失败」。默认仍先选中「等级」，不是「无限」。进度没有目标，`LiveProgress.Measure` 对它返回空，进度条不显示百分比。人在游戏里手动停下，仍走现有的暂停，不交接。
4. **清除写成一份新的空计划：`started=false`，`paused=false`，`index=0`，`items` 空。不弹确认**
   队列里没有任务、且本队列没有正在做的动作时，按钮禁用。游戏没开时只要列表里有任务，仍允许清除。
5. **停止发生在「已开始 → 未开始」这一下，且只针对本队列武装过的动作**
   `Tick` 在 `!plan.Started` 的早退之前：若 `_armedId` 还有值，产出 `StopCurrent` 并清掉武装，然后才返回。插件收到 `StopCurrent` 时先置 `_ignoreOwnStop`，卸掉进度，再 `ForceStopCurrent`。这样这次 `TryStop` 不会把刚清空的计划又写成暂停。备选：清空后保持 `started=true` 靠 `Replace` 去停——拒绝，因为后面新加的任务会不点开始就跑起来。
6. **叉删到空不走这条停止**
   删光只改 `items`，`started` 仍为 true，不会产出 `StopCurrent`。

## Risks / Trade-offs

- [插件刚重启，`_armedId` 还是空，人就点了清除] → 这一下停不掉已经在跑的动作。接受：下一次是本进程武装过之后，清除才保证能停
- [未归档的 `queue-start-button` 写着「未开始时不停止」] → 停止是观察到从已开始变成未开始的那一帧发出的，不是空闲计划里去停别人的动作
- [未归档的 `queue-form-layout-fix` 仍写「两行单选」] → 以本变更为准；实现时用 UI Automation 确认添加按钮落在窗口内
- [无限排在队列中间，后面的件永远不开始] → 规格如此；表格上能看出停止条件是「无限」
