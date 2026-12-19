# Tasks

## 1. 进程还没出现时的状态

- [x] 1.1 在 `WatchGame` 里区分「从没有出现过 `Melvor2.exe`」和「出现过又没了」。前者的状态文字和日志写成 Steam 还没把游戏拉起来，不用「游戏未在运行」或「游戏已退出」。后者的状态文字仍是「游戏未在运行」。用 `ActiveActionQueue.Tests` 里对 `MainForm.cs` 的源码断言锁住这两句，并确认 `OpenGameAndWatchGame_BodiesStay` 仍通过。
- [x] 1.2 确认 `OpenGame` 仍只发一次 `steam://rungameid/`，源码里没有 `Process.Start` 指向 `Melvor2.exe`。沿用 `OpenGameAndWatchGame_BodiesStay` 对 `OpenGame` 的切片断言。

## 2. 修完之后的核对

- [x] 2.1 核对记忆 `release-playtest` 和 `steam-shader-depot-stuck`：修完就打包，结束 `Melvor2.exe` 和旧启动器，再开新启动器；卡在 `CheckShaderDepotManifest` 时先 `steam.exe -shutdown` 再开 Steam，只再发一次链接，不直接运行 exe。记忆文件里能读到这些句子即可，本变更不改启动器去重启 Steam。
