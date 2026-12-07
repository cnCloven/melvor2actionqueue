# Spec Delta

## MODIFIED Requirements

### Requirement: 不改游戏文件，也不改启动器已有的打开和监视

本变更 SHALL NOT 修改 `Melvor2.exe`、`GamesByMalcs.Melvor2.dll` 和 `WatchGame`。进进程 SHALL 只用已经做好的自己的加载器，SHALL NOT 使用 `winmm` 注入。

#### Scenario: 队列 mod 已放进 mods

- **WHEN** 队列 mod 已由自己的加载器从 `mods\` 载入，人从 Steam 进过主菜单
- **THEN** `Melvor2.exe` 和 `GamesByMalcs.Melvor2.dll` 的哈希与放入前相同，且没有靠 `winmm` 注入

## ADDED Requirements

### Requirement: 经 Steam 打开游戏

启动器打开游戏 SHALL 经 Steam，SHALL NOT 直接启动游戏 exe。Steam appid SHALL 从该 exe 对应的 `appmanifest_*.acf` 读出；读不出 appid 时，启动器 SHALL NOT 启动游戏，并在状态文字里写明原因。

#### Scenario: appid 可读时经 Steam 打开

- **WHEN** 启动器定位到唯一一份 `Melvor2.exe`，且能从对应 `appmanifest_*.acf` 读出 appid
- **THEN** 启动器经 Steam 打开该游戏，不直接启动 `Melvor2.exe`

#### Scenario: appid 读不出时不启动

- **WHEN** 启动器定位到 `Melvor2.exe`，但对应 `appmanifest_*.acf` 读不出 appid
- **THEN** 启动器不启动游戏，状态文字写明读不出 appid
