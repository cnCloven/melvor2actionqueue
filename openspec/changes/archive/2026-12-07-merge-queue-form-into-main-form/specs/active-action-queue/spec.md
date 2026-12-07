# Spec Delta

## ADDED Requirements

### Requirement: 启动器只显示一个窗口

启动器 SHALL 只显示一个窗口：队列编辑器 SHALL 嵌入这个窗口，状态文字 SHALL 显示在同一窗口里。启动时 SHALL NOT 弹出第二个窗口。

#### Scenario: 启动后只有一个窗口

- **WHEN** 人启动 `MelvorQueueLauncher.exe`
- **THEN** 屏幕上只有一个启动器窗口，队列编辑器可见，没有第二个"主动作队列"窗口

#### Scenario: 状态文字在同一窗口

- **WHEN** 游戏被打开或退出，状态文字需要更新
- **THEN** 状态文字出现在同一个启动器窗口里（例如顶部或底部的状态条）

## MODIFIED Requirements

### Requirement: 没有目录文件时不能添加

添加用的名单 SHALL 来自插件写出的目录文件。目录文件还不存在时，添加 SHALL 不可用。

#### Scenario: 目录文件还没有

- **WHEN** 插件还没有写出目录文件，人看到启动器里的主动作队列
- **THEN** 添加不可用，人不能往队列里加一件

#### Scenario: 目录文件已经写出

- **WHEN** 插件已经写出目录文件
- **THEN** 人只能从这份名单里添加主动作
