# Tasks

## 1. 计划文件与插件驱动

- [x] 1.1 `QueuePlan` 新增 `Started`（默认 false），`Copy()`、序列化带上该字段；验证：`QueueTests` 覆盖 Copy/序列化往返，`dotnet test` 通过
- [x] 1.2 `QueueLoop.Tick`：存档已加载但 `plan.Started == false` 时不 Arm、不开始/停止主动作，目录抓取照常；验证：`QueueTests` 新增"未开始不 Arm"用例通过
- [x] 1.3 `QueueSession`/插件回写 Index/Paused 的路径保留 `Started`；验证：回写后 `plans.json` 的 started 值不变

## 2. 启动器开始按钮

- [x] 2.1 `QueueForm` 底部按钮行新增"开始"按钮，点击写 `started=true`；验证：点击后 `plans.json` started=true
- [x] 2.2 MainForm 向 QueueForm 提供游戏进程状态，游戏进程不在时按钮禁用；验证：游戏未开时按钮灰不可点，游戏运行后可点

## 3. 集成验证

- [x] 3.1 端到端：启动器点开始 → 游戏内队列按计划驱动第一件；验证：游戏内第一件主动作开始执行，日志无"未开始仍驱动"
