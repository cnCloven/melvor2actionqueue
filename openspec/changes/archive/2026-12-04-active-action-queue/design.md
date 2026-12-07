# Design

## Context

启动器窗口仍是一块状态文字。`MainForm.OpenGame` 认活着的 `Melvor2`，找不到就经 Steam `-applaunch` 打开；`WatchGame` 盯着进程退出。这两段本变更不改。见 proposal.md 的 Why。行为见 `specs/active-action-queue/spec.md`。

进进程靠已经做好的自己的加载器：`override.cfg` 让 Godot 先加载我们的程序集，再加载游戏原来的 dll，然后加载 `mods\` 下的 dll。`queue-active-actions` 的 `winmm` 和 `DOTNET_STARTUP_HOOKS` 已经停，本变更不改 `queue-plugin`，也不把 `winmm.dll` 放回游戏目录。

`reference` 里的 Modder's Kit 说明：加载器在 `mods\` 和它下一层目录里找实现了 `IMod` 的公开类，启动时调一次 `OnLoad`。主菜单上 `GameAccess.CurrentGame` 为空，存档加载后才有 `Game`，并要再看 `IsSaveLoaded`。每帧用 `Frame`；离线结算进行时加载器不发 `Frame`。这是说明里的约定，不是本变更对游戏程序集的元数据确认。

下面把已经从源码或说明里看到的，和还没对游戏程序集证实的，分开写。

### 已观察到的

- `MainForm.cs`：`OpenGame`、`WatchGame`、`LaunchThroughSteam` 已存在。窗口是 `FixedSingle`，客户区 460×160，只有一块居中状态文字。
- `MelvorLauncher.csproj`：`net10.0-windows`，Windows Forms，无额外 NuGet。
- `.gitignore` 已忽略 `release/`、`queue-plugin/build/`。启动器发布命令是 `dotnet publish MelvorLauncher.csproj -c Release -r win-x64 --self-contained true -o release`。
- 加载器变更 `own-game-loader` 规定：从 Steam 进主菜单，`mods\` 里的 mod 会被加载，游戏 exe 和 `GamesByMalcs.Melvor2.dll` 哈希不变。本变更把这一点当已经成立，不在这里再做加载器。
- 用户点名、并写在目标说明里的成员名：`ActiveActionManager`、`SetStopCondition`、`StopConditionMetHandler`、`ActiveActions`。停止条件种类也是用户点名的：物品或货币数量、等级、制作次数、银行满。售卖入口点名是 `SellItem`。这些是「实现时必须对上的名字」，不是本规划会话里打开 dll 数出来的。

### 尚未确认的假设

- **开始成员还没有证实。** 本规划会话没有打开本机的 `GamesByMalcs.Melvor2.dll` 做元数据确认，也不知道游戏安装目录。不许把 `Start`、`StartAction` 或任何猜出来的名字写成「已经找到的开始方法」。实现时先做一次有界确认，见 Decisions。
- `SetStopCondition`、`StopConditionMetHandler`、`ActiveActions` 的签名、所在类型、以及「手动停止时这个处理器会不会也响」，都还没在本机会话里从元数据读到。对不上就不驱动。
- Modder's Kit 写的是加载器 0.1.3 / 0.2.0 和更早的游戏版本。自己的加载器是否提供同名的 `IMod`、`CurrentGame`、`IsSaveLoaded`、`Frame`，要在实现时对加载器源码，不把这份说明当成自己的加载器已经实现了它们。

## Goals / Non-Goals

**Goals:**

- 启动器只编辑窗口，计划由窗口写入游戏 exe 旁的 `mods\`。
- 插件只在存档已加载之后，在游戏原来的开始路径上接下一件。
- 开始成员零个或不止一个时停住，不挑一个试试。

**Non-Goals:**

- 不改 `OpenGame`、`WatchGame`，不改游戏 exe 和游戏程序集。
- 不实现加载器、批量售卖、变速、农耕、畜牧。
- 不继续 `winmm` 注入，不把 `reference` 里的第三方 dll 拷进仓库。

## Decisions

### 队列 mod 放在 mods 下一层，由已有加载器载入

路径是 `<Melvor2.exe 所在目录>\mods\ActiveActionQueue\`。加载器按它已有的规则载入这里的 dll。启动器不拷贝、不删除这个目录，也不负责把 dll 塞进进程。

备选是继续用 `queue-plugin\` 和 `winmm.dll`。那条路已经停，本变更不改它。

### 计划文件和目录文件都在这个 mod 目录里

- 计划：`mods\ActiveActionQueue\plans.json`。不在 `saves\`。人只通过启动器窗口改它。
- 目录：`mods\ActiveActionQueue\catalog.json`。插件在存档已加载、且能列出可开始的主动作之后写出。启动器只读它来填充「添加」。文件还不存在时，添加按钮不可用，窗口写明游戏还没报出动作。

启动器要知道游戏 exe 在哪，才能找到这两份文件。它已经能由 `FindGame` 或 `SteamLibraries.FindMelvorExecutables` 得到唯一一份 `Melvor2.exe`。队列窗口用这一次定位结果的父目录，再进 `mods\ActiveActionQueue\`。定位结果不是恰好一份时，队列窗口写明找不到游戏或找到多份，添加、调整、暂停、继续都不可用。不在 `OpenGame` 里再找一次。

`plans.json` 的形状：

- `paused`：布尔。
- `items`：按顺序的件。每件是 `actionId` 加一种停止条件：`quantity`（物品或货币 id 和数量）、`level`（技能 id 和等级）、`craftCount`（次数）、`bankFull`（无额外字段）。
- `index`：当前件下标。它之前的件是已结束的。

两边都用临时文件替换来写，避免写到一半。启动器改名单或顺序时，先重读磁盘上的 `index` 和 `paused`，只改 `index` 之后的件。插件只在「停止条件达成，要往后移」或「要暂停」时写。

备选是启动器自己读游戏数据文件来列动作。数据格式不在本仓库里，而且插件已经在进程里。名单放在插件侧。

### 停止条件用游戏已有的四种，分不清就暂停

插件不自己数物品、货币、等级、制作次数，也不自己看银行满。它把计划里的一种条件交给游戏已有的停止条件（用户点名的入口是 `SetStopCondition`）。`StopConditionMetHandler` 触发，且能分清这次就是停止条件达成，才算做完：`index` 加一；未暂停且还有下一件，才走开始路径；没有下一件就不再开。

不是这个处理器的停止，或分不清是不是它：`paused` 设为真，`index` 不动，不开下一件。人手动停止走这一支。

继续：清掉 `paused`。若当前件此时没在跑，把这一件再开起来，不把 `index` 加一。暂停按钮只把 `paused` 设为真，不在游戏里把当前动作停掉。

游戏进程不在时插件不运行，队列自然不往下走。再次进入后 `index` 仍指向退出时那一件。

备选是插件轮询银行和等级。那是另一套停止条件，也会把手动停止误当成做完。

### 开始成员先做一次有界确认，确认完才调用

这是假设，不是已证实的事实。实现的第一步只读 `GamesByMalcs.Melvor2.dll` 的元数据，在 `ActiveActionManager` 上列出用来开始主动作的公开成员（名字、参数、返回类型）。

- 恰好一个：把这个成员的完整签名写进队列 mod 的日志，之后只调用这一个。
- 零个或不止一个：日志列出看到的全部候选（一个都没有就写「零个」），停止驱动。不从候选里挑，不调用，不改存档，也不改 `plans.json` 的 `index`。

确认范围只限 `ActiveActionManager` 上、语义是「开始一件主动作」的公开成员。`SetStopCondition` 不是开始成员。农耕、畜牧的开始成员即使出现在别的类型上，也不进入这次候选，更不调用。

`SetStopCondition`、`StopConditionMetHandler`、`ActiveActions` 同样先对元数据：所在类型和签名对得上才用。对不上就停止驱动并写日志，不另造一套停止判断。

驱动只在存档已加载之后、并且不在离线结算进行中时碰这些成员。主菜单上不开始、不停止。直接运行 exe 到不了存档已加载，所以不会有开始或停止记录；不另做「是不是 Steam 启动」的判断。

### 主动作这段不引用另外三类入口

队列 mod 的调度代码不出现农耕开始、农耕停止、畜牧开始、畜牧停止，也不出现 `SellItem`。窗口上也不做售卖、变速、地块或动物。

## Risks / Trade-offs

- [开始成员不是恰好一个] → 停止驱动并写日志。窗口仍可看计划，但插件不开下一件。不挑一个调用。
- [`StopConditionMetHandler` 在手动停止时也会响] → 实现时用一局短动作对一下。会误响就改成「处理器出现，且不是手动停止」；仍然分不清就按规格暂停，不开下一件。
- [自己的加载器没有说明里的 `IMod` / `CurrentGame` / `Frame`] → 以加载器源码为准接上它已经提供的加载和「存档已加载」信号。对不上就停，不把 Modder's Kit 的类型复制进仓库，也不改加载器。
- [启动器和插件同时写 `plans.json`] → 临时文件替换。插件只改 `index` 和 `paused`；启动器改名单前重读这两项。
- [游戏目录定位不是恰好一份] → 队列窗口不可用，不猜一份去写计划。

## Migration Plan

队列 mod 的构建产物放进已被忽略的构建目录，由人放到游戏 exe 旁的 `mods\ActiveActionQueue\`。启动器不代劳。启动器源码改完后按已有命令重新发布到本地 `release\`，该目录不提交、不推送。

退回：删掉 `mods\ActiveActionQueue\`。`plans.json` 不在 `saves\`，删掉这一个文件就清空计划。没有存档迁移。`OpenGame` 和 `WatchGame` 没有改动可退。

## Open Questions

无。开始成员的名字尚未证实，但不另留开放问题：确认范围、恰好一个才调用、否则停止驱动，已经写进上面的决定和任务。
