# Spec Delta

## MODIFIED Requirements

### Requirement: 不改游戏文件，也不改启动器已有的打开和监视

本变更 SHALL NOT 修改 `Melvor2.exe` 和 `GamesByMalcs.Melvor2.dll`。进进程 SHALL 只用已经做好的自己的加载器，SHALL NOT 使用 `winmm` 注入。监视里「30 秒还没有游戏进程」的状态文字可以改，其余监视行为保持不变。

#### Scenario: 队列 mod 已放进 mods

- **WHEN** 队列 mod 已由自己的加载器从 `mods\` 载入，人从 Steam 进过主菜单
- **THEN** `Melvor2.exe` 和 `GamesByMalcs.Melvor2.dll` 的哈希与放入前相同，且没有靠 `winmm` 注入

## ADDED Requirements

### Requirement: 修完就打包并用最新启动器拉起游戏来测

一个问题修完后 SHALL 打出下一版启动器 zip，不用先问。然后 SHALL 结束正在运行的 `Melvor2.exe` 和 `MelvorQueueLauncher.exe`，再启动这一版的 `MelvorQueueLauncher.exe`。游戏 SHALL 由这个新启动器拉起。核对就在这一局里做。

#### Scenario: 修完队列问题

- **WHEN** 队列或启动器的一处问题已经改完
- **THEN** 本地多了一版新的启动器 zip，旧的游戏进程和旧的启动器都已结束，屏幕上是新启动器，游戏是它拉起来的

### Requirement: 着色器检查卡住时先重启 Steam

经 Steam 打开后，若一直没有 `Melvor2.exe`，SHALL 先看 Steam 日志。日志停在 `CheckShaderDepotManifest` 时，这次启动是卡住，不是游戏已退出。SHALL 关掉 Steam 再打开，然后只再发一次 `steam://rungameid/<appid>`。卡住还没清掉时 SHALL NOT 再发一次链接，SHALL NOT 直接运行 `Melvor2.exe`。启动器自己 SHALL NOT 重启 Steam。

#### Scenario: 检查着色器一直不停

- **WHEN** 启动器已经经 Steam 打开游戏，三十秒后仍没有 `Melvor2.exe`，Steam 日志停在 `CheckShaderDepotManifest`
- **THEN** 不把这次当成游戏已退出，不直接运行 `Melvor2.exe`，也不在同一次卡住的启动上再发链接；先重启 Steam，再经 Steam 打开一次

#### Scenario: 直接运行游戏 exe

- **WHEN** Steam 还卡在 `CheckShaderDepotManifest`
- **THEN** 不启动 `Melvor2.exe`。直接启动会被 Steam 收成另一次打开，进程随即退出

### Requirement: 进程还没出现时不说游戏没了

启动器发出 Steam 打开之后，若从没有出现过 `Melvor2.exe`，过了 30 秒空窗时，状态文字和日志 SHALL NOT 写成「游戏已退出」或「游戏未在运行」。SHALL 写成 Steam 还没把游戏拉起来。`Melvor2.exe` 已经出现过、后来进程结束并过了空窗，状态文字 SHALL 仍是「游戏未在运行」。

#### Scenario: 三十秒还没有进程

- **WHEN** 启动器已经经 Steam 打开游戏，30 秒内从没有出现 `Melvor2.exe`
- **THEN** 状态文字和日志都写 Steam 还没把游戏拉起来，不写「游戏已退出」，也不写「游戏未在运行」

#### Scenario: 游戏进程后来没了

- **WHEN** `Melvor2.exe` 已经出现过，之后进程结束，并过了换进程的空窗
- **THEN** 状态文字仍是「游戏未在运行」
