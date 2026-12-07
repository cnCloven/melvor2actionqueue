# Design

## Context

队列 mod（`loader/ActiveActionQueue/`）目前 driving=false：`StartMemberScanner` 在 `ActiveActionManager` 上扫描 `Start*` 成员得到「零个」，`StartMemberGate.Decide` 判定 MayCall=false，`QueueSession` 以 `stop.Ok && start.MayCall` 作为驱动开关，于是队列永不开始下一件。停止条件目前用反射构造内部类型（`ItemOwnedCondition`/`CurrencyOwnedCondition`/`LevelCondition`）并调 `SetStopCondition`/`SetStopGoal`。见 proposal.md - Why。

## Goals / Non-Goals

**Goals:**
- 开始成员改在 `ActionComponent`（及子类）上核对公开、无参、返回 bool 的 `TryStart()`，恰好一个才允许调用。
- `LiveStop.TryStart` 从 catalog actionId 经实体组件定位 `ActionComponent` 并调用 `TryStart()`。
- 停止条件改用 `IStopOption` 公开实现 + `SetStopFromOption`，保留四种条件。
- 实机验证：加载器 + mod 装进游戏目录，Steam 启动、加载存档，两件短动作第一件结束后第二件开始。

**Non-Goals:**
- 不改启动器窗口、`MainForm`/`OpenGame`/`WatchGame`。
- 不做农耕、畜牧自动开始。
- 不改游戏文件、存档；不引入新依赖。

## Decisions

### D1：扫描目标从 ActiveActionManager 改为 ActionComponent.TryStart()

现状是 ActiveActionManager 上没有任何公开的开始成员（扫描结果「零个」），而 `ActionComponent`（及子类）有公开的 `TryStart()`（无参、返回 bool）。扫描改为遍历类型定义中 `ActionComponent` 及其子类，收集公开、无参、返回 bool、名为 `TryStart()` 的方法；判定规则不变（恰好一个才 MayCall）。替代方案：继续在 ActiveActionManager 上找其它名字——已证实零个；直接调用内部方法——违反「只调用核对过的成员」约束。

### D2：TryStart 经实体组件定位，不从 ActiveActions 找

开始下一件时动作尚未进入 `ActionManager.ActiveActions`（那里只有已开始的），所以定位必须走实体：catalog actionId → `Entities.GetAllObjects()` → entity.Components → `ActionComponent`，按 Id / Entity.Id / CurrentDescription.Id 三种匹配（catalog id 来自 ListActions 收集的 Recipes/Config/Components，运行中组件的 id 可能落在 Entity.Id 或 CurrentDescription.Id）。匹配不到或 `TryStart()` 返回 false：写日志并停止驱动（与现有「失败即停止」路径一致），不重试、不开始下一件。

### D3：停止条件经 IStopOption/SetStopFromOption

现有反射构造内部条件类型并调 `SetStopCondition`/`SetStopGoal`，依赖内部类型签名，脆弱。改为用 `IStopOption` 的公开实现构造条件对象，经反射或 UnsafeAccessor 调 `SetStopFromOption`。四种条件映射不变：数量/等级 → IStopOption；制作次数 → goal；银行满 → `StopActionOnBankFull`。对不上就写日志并停止驱动。

### D4：实机验证作为验收的一部分

把加载器 + ActiveActionQueue mod 装进游戏目录 `mods\ActiveActionQueue\`，Steam 启动游戏、加载存档，核对 catalog.json / plans.json / ActiveActionQueue.log，确认两件短动作第一件按停止条件结束后第二件经 TryStart() 开始。验证前后核对 `Melvor2.exe`、`GamesByMalcs.Melvor2.dll` 哈希不变。

## Risks / Trade-offs

- [TryStart() 语义未知] → TryStart() 返回 bool；返回 false 视为开始失败，写日志并停止驱动，不猜测原因。
- [ActionComponent 子类众多，扫描可能命中多个 TryStart] → 「不止一个」按现有规则停止驱动；实机验证会暴露真实数量。
- [IStopOption/SetStopFromOption 签名对不上] → 元数据核对先行；对不上写日志并停止驱动，不另造判断。
- [实机验证依赖 Steam + 存档，耗时长] → tasks 里把实机验证拆成独立任务，先做静态核对再做实机。

## Migration Plan

本地 mod，无部署概念。回滚 = git checkout `loader/ActiveActionQueue/` + 清理游戏目录 `mods\ActiveActionQueue\`；游戏文件哈希不变保证可逆。
