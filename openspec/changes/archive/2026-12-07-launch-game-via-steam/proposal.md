# Proposal

## Why

启动器 `MelvorQueueLauncher` 用 `Process.Start` 直接拉起 `Melvor2.exe`（`MainForm.OpenGame`）。非 Steam 启动时，游戏原生 Steam API（`steam_api64.dll`）读游戏目录下的 `steam_appid.txt` 识别 app；该文件内容是无效的 `3794500`（真实 appid 是 `3218350`，注册表与 appinfo 缓存里都没有 3794500），于是 `SteamAPI_Init()` 失败，游戏弹 "Steam connection failed. Updating Steam client may fix this issue."，永远进不了主菜单，队列 mod 也找不到游戏对象（日志一直 `game=False save=False`）。

## What Changes

- **打开游戏改经 Steam**：`MainForm.OpenGame` 不再直接 `Process.Start(Melvor2.exe)`，改为经 Steam 启动：优先 `steam://rungameid/<appid>`（或 `steam.exe -applaunch <appid>`）。appid 从该 exe 对应的 `appmanifest_*.acf` 读出（`SteamLibraries.AppIdForExecutable`），读不到就不启动并写明原因。
- **监视逻辑不变**：`WatchGame` 保持现有行为；Steam 拉起的 `Melvor2` 进程由已有的进程收养逻辑接住。
- **不改 mod、不改游戏文件**：`ActiveActionQueue` mod、加载器、游戏 exe/程序集都不动。
- **不修 steam_appid.txt**：方案 A 不依赖该文件；直接启动路径不再使用。

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `active-action-queue`: 「不改游戏文件，也不改启动器已有的打开和监视」这条需求把「不改 `OpenGame`」固化为能力约束，与本次「打开游戏改经 Steam」冲突，需要改写；同时新增一条「经 Steam 打开游戏」的需求描述新行为。

## Impact

- `MelvorQueueLauncher/MainForm.cs`：`OpenGame`（约第 111–130 行）改为经 Steam 启动；`PrepareAndOpenGame` 的调用不变。
- `MelvorQueueLauncher/SteamLibraries.cs`：已有 `AppIdForExecutable`、`SteamExecutable`，实现时按需使用或微调。
- `ActiveActionQueue.Tests/QueueTests.cs`：有覆盖 `WatchGame`/SteamHandoffGrace 的测试，需核对是否受影响。
- `release\MelvorQueueLauncher\`：发布产物需重新发布。
