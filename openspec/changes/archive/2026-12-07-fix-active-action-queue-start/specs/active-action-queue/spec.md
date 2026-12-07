# Spec Delta

## Purpose

队列 mod 通过核对过的游戏成员开始主动作并设置停止条件：开始成员在 ActionComponent（及子类）上核对 TryStart()，停止条件经 IStopOption/SetStopFromOption 交给游戏，使队列能按游戏自己的停止条件接下一件。

## ADDED Requirements

### Requirement: 开始成员在 ActionComponent 上核对

用来开始主动作的成员 SHALL 从 `GamesByMalcs.Melvor2.dll` 的元数据里，在 `ActionComponent`（及子类）上确认恰好一个公开、无参、返回 bool 的 `TryStart()`，才允许调用。确认结果是零个或不止一个时，插件 SHALL 写明这个结果并停止驱动，SHALL NOT 挑选一个去调用，也 SHALL NOT 开始下一件。

#### Scenario: 元数据里恰好一个 TryStart

- **WHEN** 存档已加载，对 `ActionComponent`（及子类）上 `TryStart()` 的元数据确认结果是恰好一个
- **THEN** 队列允许用这个成员开始主动作

#### Scenario: TryStart 不是恰好一个

- **WHEN** 存档已加载，但 `ActionComponent`（及子类）上 `TryStart()` 的元数据确认结果不是恰好一个
- **THEN** 日志写明这个结果，队列停止驱动，且没有主动作被这个队列开始

### Requirement: 经实体组件调用开始

开始下一件时，插件 SHALL 从目录文件里的 actionId 出发，经 `Entities.GetAllObjects()` → entity.Components → `ActionComponent`（按 Id、Entity.Id、CurrentDescription.Id 匹配）找到组件并调用其 `TryStart()`。匹配不到组件时，插件 SHALL 写日志并停止驱动，SHALL NOT 开始下一件。

#### Scenario: 第一件结束第二件开始

- **WHEN** 队列里有两件主动作，第一件因游戏自己的停止条件结束，且第二件的 actionId 能在实体组件里匹配到 `ActionComponent`
- **THEN** 第二件经该组件的 `TryStart()` 开始

#### Scenario: actionId 匹配不到组件

- **WHEN** 当前件结束、还有下一件，但下一件的 actionId 在实体组件里匹配不到 `ActionComponent`
- **THEN** 日志写明匹配不到，队列停止驱动，且没有主动作被这个队列开始

### Requirement: 停止条件经 IStopOption/SetStopFromOption 设置

停止条件 SHALL 用 `IStopOption` 的公开实现构造，并经 `SetStopFromOption` 交给游戏已有的停止条件。只接受物品或货币数量、等级、制作次数、银行满四种。构造或设置对不上时，插件 SHALL 写日志并停止驱动，SHALL NOT 开始下一件。

#### Scenario: 四种条件都能设进

- **WHEN** 计划里的停止条件是数量、等级、制作次数或银行满之一，且对应的 `IStopOption`/`SetStopFromOption` 能对上
- **THEN** 该条件被设进游戏已有的停止条件

#### Scenario: IStopOption/SetStopFromOption 对不上

- **WHEN** `IStopOption`/`SetStopFromOption` 对不上计划里的停止条件
- **THEN** 日志写明失败，队列停止驱动，且下一件不开始
