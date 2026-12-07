# Design

## Context

现状：`MainForm.OpenGame`（`MelvorQueueLauncher/MainForm.cs:111-130`）用 `Process.Start` + `UseShellExecute=false` 直接拉起 `Melvor2.exe`。非 Steam 启动时游戏读 `steam_appid.txt`（内容是无效的 `3794500`），`SteamAPI_Init()` 失败，游戏卡在 "Steam connection failed" 弹窗。见 proposal.md - Why。

已有的可复用件：`SteamLibraries.AppIdForExecutable(exePath)`（从 exe 路径反推 library + installdir，读 `appmanifest_*.acf` 的 appid）、`SteamLibraries.SteamExecutable()`（定位 steam.exe）、`WatchGame`（已有进程收养逻辑，`_adoptedSteamProcess`）。specs/active-action-queue/spec.md - 「经 Steam 打开游戏」。

## Goals / Non-Goals

**Goals:**
- `OpenGame` 改经 Steam 打开游戏，不再直接启动 exe。
- appid 从该 exe 对应的 `appmanifest_*.acf` 读出；读不出就不启动并写明原因。
- `WatchGame`、mod、游戏文件、加载器都不动。

**Non-Goals:**
- 不改 `steam_appid.txt`、不改游戏目录任何文件。
- 不做 Steam API/DRM 相关处理，不修 Steam 客户端本身。
- 不改队列 mod、加载器、`MelvorQueueInstall`。

## Decisions

### D1：经 `steam://rungameid/<appid>` 打开

用 `Process.Start(new ProcessStartInfo { FileName = "steam://rungameid/" + appId, UseShellExecute = true })`。备选是 `steam.exe -applaunch <appid>`（需先经 `SteamExecutable()` 定位 steam.exe）。选 URL 协议的理由：不依赖 steam.exe 路径解析；Steam 官方支持；游戏未运行时启动、已运行时聚焦到窗口，行为由 Steam 保证。代价是 `UseShellExecute` 必须为 true（URL scheme 需要 shell），与现代码的 false 不同——只影响这一处启动调用。

### D2：appid 复用 `SteamLibraries.AppIdForExecutable`

该方法已实现「exe → library + installdir → appmanifest_*.acf → appid」的完整链路（`SteamLibraries.cs:31-62,242-314`），直接调用即可。返回 null（多份 manifest、installdir 不匹配、文件不可读）时按 spec「读不出 appid」分支处理：不启动，状态文字写明。

### D3：进程名仍从定位结果取，WatchGame 不动

`PrepareAndOpenGame` 已定位 `executables[0]`；`OpenGame` 改为接收该 exe（用于取进程名）和 appid。经 Steam 启动后启动器自己没拉起进程，`_game=null`；`WatchGame.FindRunningGame`（MainForm.cs:162-188）会按进程名找到 Steam 拉起的 `Melvor2`，走已有的收养分支（`_adoptedSteamProcess=true`），退出检测照常工作。不改 `WatchGame`。

### D4：游戏已在运行时保持现状

`PrepareAndOpenGame`（MainForm.cs:76-80）在 `Melvor2` 已在跑时跳过安装并 return，不打开窗口。保持不动；不额外调 rungameid。

## Risks / Trade-offs

- [Steam 未运行] → `steam://rungameid` URL 会先拉起 Steam；若 Steam 无法启动则无反应，状态文字停留在「正在打开游戏…」。可接受，不额外探测。
- [AppIdForExecutable 返回 null] → spec「读不出 appid」分支：不启动、写明原因。不会退回直接启动。
- [UseShellExecute=true] → URL scheme 由系统 shell/Steam handler 处理；本机已验证 Steam handler 存在（SteamPath/SteamExe 注册表齐全）。
- [现有测试受影响] → `ActiveActionQueue.Tests/QueueTests.cs:512` 有覆盖 WatchGame/SteamHandoffGrace 的测试；实现时先跑测试确认 OpenGame 改动不破坏它们。

## Migration Plan

本地工具。回滚 = `git checkout MelvorQueueLauncher/MainForm.cs` + `dotnet publish MelvorQueueLauncher.csproj -c Release -r win-x64 --self-contained true -o release\MelvorQueueLauncher`。游戏目录无改动，无需清理。
