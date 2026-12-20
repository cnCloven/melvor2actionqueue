# Tasks

## 1. 只去掉已结束的行

- [x] 1.1 在 `PlanEditor` 增加按行状态去掉「已结束」的编辑：用 `QueueMarks.For` 收集状态为「已结束」的行号，按 `TryRemove` 的方式删，`Index` 减去被删且排在原 `Index` 前面的行数，`Started`、`Paused`、`PauseReason` 不动，不调用 `Clear`。验证：`QueueTests` 覆盖混有已结束、未开始、当前的队列只少已结束行且当前件还是原来那一件；材料不够和暂停的当前件留下且仍暂停；当前件后面的已结束行也去掉且 `Index` 仍指着原来那一件；`dotnet test` 通过
- [x] 1.2 「清除已完成」的可点条件单独算：至少一行是「已结束」才可点。队列空、或只有未开始、当前、暂停、材料不够时不可点。不改 `QueueUiState.CanClear`。验证：`QueueTests` 断言没有已结束时不可点、有已结束时可点，且只有未开始任务时 `CanClear` 仍为 true

## 2. 顶栏按钮

- [x] 2.1 `QueueForm` 在「清除队列」和「保存蓝图」之间加「清除已完成」。点击时用 1.1 的编辑写回 `plans.json` 并刷新，不弹确认；可点状态跟 1.2。`LayoutCheck` 改为：清除已完成在清除队列右侧，保存蓝图在清除已完成右侧。验证：`LayoutCheck` 这几条位置断言通过，且空队列时「清除已完成」不可点
- [x] 2.2 插件读到去掉前面已结束行之后的计划时，不把正在做的那一件当成换件。验证：`QueueTests` 里队列已武装当前件、前面有已结束行，套用 1.1 的结果后再 `Tick`，不 `StopCurrent`，也不 `Start` 另一件

## 3. 关于

- [x] 3.1 第一行最右端加「关于」，紧挨在「载入蓝图」右边。点开弹出作者 Honooyama、启动器当前版本号、源码地址 `https://github.com/cnCloven/melvor2actionqueue`，不打开浏览器，版本号不写死。验证：`LayoutCheck` 确认「关于」在「载入蓝图」右侧且可点，三行文字对得上给定版本号
