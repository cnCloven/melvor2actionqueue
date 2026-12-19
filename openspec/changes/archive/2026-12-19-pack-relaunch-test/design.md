# Design

## Context

见 proposal.md。启动器 `OpenGame` 只发一次 `steam://rungameid/<appid>`（appid 3218350）。`WatchGame` 用 30 秒空窗（`SteamHandoffGrace`）区分「Steam 先丢掉一个很小的 Melvor2，稍后才出现真正进程」和「游戏已经没了」。空窗结束仍没有进程时，现在写成「游戏已退出」。

2026-12-19 22:12 的 Steam 日志：`LaunchApp changed task to CheckShaderDepotManifest` 之后没有 `Game process added`。22:16 再发 `steam://rungameid/3218350`，日志里没有新的 GameAction。22:23 直接运行 `Melvor2.exe --rendering-driver d3d12`，Steam 把它收成 `steam://run/3218350//--rendering-driver d3d12`，同一秒游戏日志写下 `Logging shutting down`。22:27 执行 `steam.exe -shutdown` 再打开 Steam，同一次 `steam://rungameid/3218350` 在大约一秒内过了着色器检查并创建进程。

## Goals / Non-Goals

**Goals:**

- 修完的核对走「打包 → 结束游戏和旧启动器 → 新启动器拉起游戏」。
- 卡住时只重启 Steam 一次，再发一次链接。

**Non-Goals:**

- 启动器不内置重启 Steam，也不加按钮。
- 不改回直接运行 `Melvor2.exe`。
- 不改 30 秒空窗的长度。正常换进程仍靠这 30 秒。

## Decisions

1. **卡住的判定用 Steam 日志，不用再等更久。** 正常一次打开，着色器检查大约一秒就过。停在 `CheckShaderDepotManifest` 且没有 `Game process added`，再等不会自己好。日志在 `E:\Program Files (x86)\Steam\logs\console_log.txt`。
2. **同一次卡住的 GameAction 还在时，不再发链接，也不运行 exe。** 第二次 `steam://rungameid` 不会新开 GameAction。直接运行 exe 会被 Steam 收成 `steam://run/3218350//--rendering-driver d3d12`，进程马上退出，卡住的那次仍在。
3. **恢复步骤是关掉整个 Steam 再开。** `steam.exe -shutdown`，再启动 `steam.exe`，然后只发一次 `steam://rungameid/3218350`。新启动器自己会发这一次，所以恢复之后启动新启动器即可，不要人手再发一次。
4. **状态文字按「有没有出现过进程」分。** 现在两种都差不多：空窗结束仍没有进程时，界面写「游戏未在运行」，日志写「游戏已退出 退出码」。从没出现过进程时，这两句都改成 Steam 还没把游戏拉起来。出现过又没了，界面仍写「游戏未在运行」。`OpenGameAndWatchGame_BodiesStay` 已经禁止 `StatusText = "游戏已退出"`，它不覆盖这次要改的「游戏未在运行」。
5. **新启动器要能换上模组 dll。** 游戏还开着时，写入 `mods\ActiveActionQueue\ActiveActionQueue.dll` 会因文件被占用失败，状态变成「关掉游戏再从启动器打开，队列模组才能换上」。所以先结束 `Melvor2.exe`，再启动新的 `MelvorQueueLauncher.exe`。

## Risks / Trade-offs

- [重启 Steam 会关掉用户正在用的 Steam 客户端] → 只在日志确认卡在 `CheckShaderDepotManifest` 时做一次，不作为启动器的自动动作。
- [30 秒空窗里正常的小进程替换被误说成卡住] → 空窗内不改口；只有空窗结束且从未出现进程，才用新状态文字。
- [Steam 日志路径不在默认的 `C:\Program Files (x86)\Steam`] → 这台机器是 `E:\Program Files (x86)\Steam`。实现时从正在跑的 `steam.exe` 路径找 `logs\console_log.txt`，不写死盘符。

## Migration Plan

行为只影响状态文字和修完之后的核对顺序。没有存档或计划文件格式变化。退回就是把状态文字改回「游戏已退出」。

## Open Questions

无。
