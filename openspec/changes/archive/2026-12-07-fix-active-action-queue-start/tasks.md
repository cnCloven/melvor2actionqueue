# Tasks

## 1. 核对 ActionComponent.TryStart

- [x] 1.1 只读打开本机 `GamesByMalcs.Melvor2.dll`，在 `ActionComponent`（及子类）上列出公开、无参、返回 bool、名为 `TryStart()` 的成员，记下每个的声明类型和签名。不调用任何成员，不改 dll。验收：日志或核对记录里有这份名单；零个就写「零个」；dll 哈希与打开前相同。
- [x] 1.2 `StartMemberScanner` 改为扫描 `ActionComponent`（及子类）的 `TryStart()`，不再扫描 `ActiveActionManager`。判定规则不变：恰好一个才允许调用；零个或不止一个写日志并停止驱动，不从候选里挑一个。验收：用一份只有一个候选的元数据能写出签名；用零个和两个候选的输入都停住且不调用。

## 2. 经实体组件开始下一件

- [x] 2.1 `LiveStop.TryStart` 改为从 catalog actionId → `Entities.GetAllObjects()` → entity.Components → `ActionComponent`（按 Id、Entity.Id、CurrentDescription.Id 匹配）→ 调用 `TryStart()`。验收：匹配逻辑覆盖三种 id 来源；匹配不到组件时返回失败。
- [x] 2.2 `TryStart()` 返回 false，或匹配不到组件：写日志并停止驱动，不重试、不开始下一件。验收：构造失败路径后日志有失败行，队列停止驱动。

## 3. 停止条件经 IStopOption/SetStopFromOption

- [x] 3.1 只读核对 `IStopOption` 的公开实现和 `SetStopFromOption` 的所在类型与签名，记下数量、等级、制作次数、银行满四种条件各自的构造方式。验收：核对记录里每个点名名字都有「找到了，签名是什么」或「没找到」；dll 哈希与打开前相同。
- [x] 3.2 `LiveStop.TryHand` 改为用 `IStopOption` 公开实现构造条件并经 `SetStopFromOption`（反射或 UnsafeAccessor）设置；对不上写日志并停止驱动。验收：四种条件都能设进游戏已有的停止条件；缺任一成员时日志有失败且不开始下一件。

## 4. 实机验证

- [x] 4.1 `dotnet build loader/ActiveActionQueue.csproj -c Release`，把加载器 + ActiveActionQueue mod 装进游戏目录 `mods\ActiveActionQueue\`。验收：构建成功；`git status` 不出现 `bin\`、`obj\`、`release\`、加载器产物和第三方 dll。
- [x] 4.2 Steam 启动游戏、加载存档，在启动器里排两件短动作，第一件按游戏自己的停止条件结束后第二件开始。验收：`ActiveActionQueue.log` 有开始第二件的记录且走的是核对过的 `TryStart()`；catalog.json / plans.json / index / paused 正确；`Melvor2.exe`、`GamesByMalcs.Melvor2.dll` 哈希与放入前相同。
- [x] 4.3 边界核对：只排一件时结束后不再开新的主动作；游戏里手动停止当前件时下一件不开始且队列暂停。验收：日志与 plans.json（index、paused）符合这两种情况。

## Workflow follow-up

- Archive the change after review; verify the archived result.
