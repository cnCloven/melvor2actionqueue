# Proposal

## Why

修完一个问题之后，人要自己关游戏、自己开新启动器才能看到结果。这次启动器发了 `steam://rungameid/3218350` 之后，Steam 停在检查着色器（`CheckShaderDepotManifest`），半分钟里没有 `Melvor2.exe`。启动器按 30 秒空窗写成「游戏已退出」。接着又发了一次同一个链接，并且直接运行了 `Melvor2.exe`，两次都没有把游戏留住，前后多等了十几分钟。

## What Changes

- 修完就打下一版 zip，不用问。然后结束正在跑的 `Melvor2.exe` 和 `MelvorQueueLauncher.exe`，再启动刚打出来的 `MelvorQueueLauncher.exe`，由它把游戏拉起来，并在这一局里核对刚修的问题。
- 拉起游戏仍然只走一次 `steam://rungameid/<appid>`。没有进程时先看 Steam 日志。停在 `CheckShaderDepotManifest` 就是卡住，不是游戏已经退出。这时关掉 Steam 再开一次，然后再发一次链接。不要在同一次卡住的启动上再发链接，也不要直接运行 `Melvor2.exe`。
- 启动器在从没出现过 `Melvor2.exe` 时，不再把空窗结束写成「游戏未在运行」或日志里的「游戏已退出」。改成说明 Steam 还没把游戏拉起来。进程出现过又没了，状态文字仍是「游戏未在运行」。启动器自己不重启 Steam，也不改去直接运行游戏 exe。

## Capabilities

### New Capabilities

- （无）

### Modified Capabilities

- `active-action-queue`：修完之后的打包和拉起测试；经 Steam 打开游戏时，着色器检查卡住的处理，以及「游戏已退出」这句状态不再用在「进程还没出现」上。

## Impact

- 发布仍在本地 `release\MelvorQueue-vX.Y.Z-win-x64\`，版本号仍在 `MelvorQueueLauncher.csproj`。
- `MelvorQueueLauncher/MainForm.cs` 的监视：30 秒后没有进程时的状态文字。`OpenGame` 仍只发一次 Steam 链接。
- 不改 `Melvor2.exe`，不改模组怎么进游戏。
- 卡住时重启 Steam 是测试时的做法，启动器里不加「重启 Steam」按钮。
