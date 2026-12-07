# Proposal

## Why

队列 mod 目前不会开始下一件：开始成员扫描在 `ActiveActionManager` 上找不到公开的开始成员（结果是「零个」），队列按规则停止驱动（driving=false），排好的主动作永远不会自动接下一件。修复：开始成员改在 `ActionComponent`（及子类）上找 `TryStart()`，停止条件改用 `IStopOption` 公开实现 + `SetStopFromOption`，让队列真正能按游戏自己的停止条件接下一件。

## What Changes

- **开始成员扫描**：`StartMemberScanner` 改为在 `ActionComponent`（及子类）上找 `TryStart()`（公开、无参、返回 bool），不再扫描 `ActiveActionManager` 的 `Start*` 成员。判定规则不变：恰好一个才允许调用；零个或不止一个就写日志并停止驱动。
- **开始调用**：`LiveStop.TryStart` 改为从 catalog actionId → `Entities.GetAllObjects()` → entity.Components → `ActionComponent`（按 Id / Entity.Id / CurrentDescription.Id 匹配）→ 调用 `TryStart()`。
- **停止条件**：用 `IStopOption` 的公开实现构造条件，经反射/UnsafeAccessor 调 `SetStopFromOption`。保留四种已有停止条件：物品或货币数量、等级、制作次数、银行满。
- **实机验证**：把加载器 + ActiveActionQueue mod 装进游戏目录，Steam 启动游戏、加载存档，核对 catalog.json / plans.json / ActiveActionQueue.log；两件短动作第一件按停止条件结束后第二件开始。

## Capabilities

### New Capabilities
- `active-action-queue`: 队列 mod 通过核对过的游戏成员开始主动作并设置停止条件。本变更把开始路径从 `ActiveActionManager` 改为 `ActionComponent.TryStart()`，停止条件改为 `IStopOption`/`SetStopFromOption`，使队列能真正按游戏自己的停止条件接下一件。与在途变更 active-action-queue 使用同一能力路径，归档后合并为一份 spec。

### Modified Capabilities
<!-- active-action-queue 尚未进入 openspec/specs/（在途变更未归档），故作为新能力声明，不在此列出。 -->

## Impact

- `loader/ActiveActionQueue/`：`StartMembers.cs`（扫描目标与判定）、`QueueMod.cs` / `QueueLoop.cs`（驱动开关）、`LiveStop`（TryStart 与停止条件构造）。
- 游戏目录 `mods\ActiveActionQueue\`：catalog.json、plans.json、ActiveActionQueue.log。
- 不改 `Melvor2.exe`、`GamesByMalcs.Melvor2.dll`、存档；不改启动器 `MainForm` / `OpenGame` / `WatchGame`；不把第三方 dll 拷进仓库。
