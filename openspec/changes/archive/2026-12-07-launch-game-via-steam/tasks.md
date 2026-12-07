# Tasks

## 1. OpenGame 改经 Steam 启动

- [x] 1.1 `MainForm.OpenGame` 改为接收游戏 exe 与 appid：appid 非空时经 `steam://rungameid/<appid>`（`UseShellExecute=true`）打开，不再直接 `Process.Start(Melvor2.exe)`；appid 为空时不启动并把状态文字设为「读不出 Steam appid，无法经 Steam 启动」。验证：`dotnet build MelvorQueueLauncher.csproj` 通过，代码中不再有直接启动游戏 exe 的调用。
- [x] 1.2 `PrepareAndOpenGame` 调用处用 `SteamLibraries.AppIdForExecutable(executables[0])` 取 appid 传给 `OpenGame`；进程名仍从 exe 取。验证：构建通过，`OpenGame` 的调用点传入 appid。
- [x] 1.3 跑 `ActiveActionQueue.Tests`，确认 WatchGame/SteamHandoffGrace 相关测试仍通过。验证：`dotnet test ActiveActionQueue.Tests` 全绿。

## 2. 发布与实机验证

- [x] 2.1 `dotnet publish MelvorQueueLauncher.csproj -c Release -r win-x64 --self-contained true -o release\MelvorQueueLauncher`，确认新 exe 生成。验证：`release\MelvorQueueLauncher\MelvorQueueLauncher.exe` 时间戳更新。
- [x] 2.2 实机验证：关闭当前卡在报错弹窗的 `Melvor2.exe`，用新启动器启动游戏，确认不再出现 "Steam connection failed"、游戏进入主菜单并加载存档。验证：`mods\ActiveActionQueue\ActiveActionQueue.log` 出现 `game=True save=True`，且无 Steam 报错弹窗。

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied.
- Verify the archived result.
