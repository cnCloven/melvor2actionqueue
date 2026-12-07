# Proposal

## Why

自己的加载器已经能从 Steam 进主菜单，但主动作还是一件做完就停。人只能在游戏里亲手再开下一件。用 `winmm` 进进程走不通，那条路不再走。

## What Changes

- 做一个主动作任务队列 mod。人在启动器 `MelvorLauncher` 里添加、调整顺序、暂停、继续。
- 计划写成游戏 exe 旁、给 `mods\` 用的计划文件，不在 `saves\` 里。人只动窗口，不手改 JSON。
- 添加用的名单来自插件写出的目录文件。目录还没有时，添加不可用。
- 插件只在存档已加载之后驱动。当前主动作用游戏已有的停止条件结束时，用游戏原来的开始路径开下一件。停止条件只认物品或货币数量、等级、制作次数、银行满。
- 点名的成员在 `GamesByMalcs.Melvor2.dll` 里：`ActiveActionManager`、`SetStopCondition`、`StopConditionMetHandler`、`ActiveActions`。用来开始的那个成员必须从元数据确认恰好一个，才允许调用。规划里不猜方法名。
- 手动停止，或分不清是不是停止条件达成，就暂停队列，不开下一件。最后一件结束不再开新的。游戏没在跑时队列不往下走。
- 主动作这段不调用农耕或畜牧的开始、停止，不调用 `SellItem`。
- 不改 `Melvor2.exe`、`GamesByMalcs.Melvor2.dll`、`OpenGame`、`WatchGame`。进进程只用已经做好的自己的加载器，不继续 `winmm` 注入。
- 启动器发布仍进本地 `release\`。`release\` 不提交。加载器产物和 `reference` 里的第三方 dll 不进仓库。
- 不和批量售卖、变速、农耕、畜牧放在同一个变更里。

## Capabilities

### New Capabilities

- `active-action-queue`: 人在启动器里排主动作；存档加载后，插件在游戏自己的停止条件达成时用原来的开始路径接下一件。计划不进存档。

### Modified Capabilities

- （无。`openspec/specs/` 里没有已发布规格。`game-loader`、`steam-launch`、`game-discovery` 只在别的未归档变更里，本变更不改它们的要求。）

## Impact

- 启动器窗口增加主动作队列。`OpenGame` 和 `WatchGame` 的认进程、经 Steam 打开、盯退出保持原样。
- 新增一个由自己的加载器从 `mods\` 载入的队列 mod。不改 `queue-plugin` 里的 `winmm` 代理，也不把 `winmm.dll` 放回游戏目录。
- 计划文件和目录文件在游戏 exe 旁的 `mods\` 下，不在 `saves\`。不改游戏 exe 和游戏程序集，不改角色存档。
- 启动器打好的包仍进仓库根目录的 `release\`，该目录已被忽略，不提交、不推送。
- 本变更不实现加载器、批量售卖、变速、农耕或畜牧。
