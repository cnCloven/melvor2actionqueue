# Tasks

## 1. 无限

- [x] 1.1 `StopKind` 增加 `Forever`（JSON `forever`），`Summary()` 为「无限」，`PlanEditor.TryAdd` 接受它。验证：`QueueTests` 覆盖添加成功、摘要是「无限」、序列化往返是 `forever`，`dotnet test` 通过
- [x] 1.2 开始无限件时不调用游戏的设停止条件，也不记「设停止条件失败」；该件在跑时不把后面的件开起来。验证：`QueueTests` 断言三个设停止委托都没被调用，且当前件仍在跑、后面有件时 `Index` 不变、不 `Start` 下一件
- [x] 1.3 无限没有进度目标。验证：`LiveProgress.Measure` 对 `Forever` 返回空，进度条不显示百分比的现有断言方式能盖住它

## 2. 清除后马上停止

- [x] 2.1 `QueueLoop.Tick` 在 `!plan.Started` 早退之前：若 `_armedId` 还有值，则 `StopCurrent` 且不再 `Start`，并清掉武装。从没武装过则不 `StopCurrent`。`started` 仍为 true、只是把当前件删光时，也不 `StopCurrent`。验证：`QueueTests` 这三则都过
- [x] 2.2 插件收到 `StopCurrent` 时先置 `_ignoreOwnStop`，卸掉进度，再 `ForceStopCurrent`，不把计划写成暂停。验证：这条分支有测试或沿现有可驱动的停止路径断言计划的 `Paused` 仍为 false
- [x] 2.3 清除把计划写成 `started=false`、`paused=false`、`index=0`、`items` 空。验证：对应纯函数测试通过；清空后只添加、不点开始，队列不 `Start`

## 3. 窗口

- [x] 3.1 去掉「上移」「下移」。窗口第一行从左是「开始」「清除队列」，MainForm 的状态文字写在这一行，不再单独占顶上一条。游戏进程不在时「开始」仍禁用。验证：启动 `MelvorQueueLauncher` 能看到这一行，且没有上移、下移
- [x] 3.2 技能行高改为 24，隐藏的子级行高度为 0。结束条件同一行：无限技能是等级、次数、无限（无限无输入框）；耗材技能是消耗次数、到达等级、耗尽。默认仍先选中等级。「添加」在下一行。`RequestedHeight` 含顶栏、不含原底部按钮行。验证：选伐木时三个选项在同一行；用 UI Automation 确认「添加」完全落在窗口客户区内
- [x] 3.3 「清除队列」在队列空且没有本队列正在做的动作时禁用；有任务时点击写上空计划，不弹确认。验证：启用条件有纯函数测试；对一份临时 `plans.json` 点击后文件为未开始的空队列
