# Spec Delta

## MODIFIED Requirements

### Requirement: 只在存档已加载之后驱动

插件 SHALL 只在存档已加载且计划已开始之后驱动队列。存档还没加载或计划还没开始时，插件 SHALL NOT 开始或停止主动作。

#### Scenario: 还停在主菜单

- **WHEN** 人从 Steam 进入主菜单，但还没有加载存档
- **THEN** 队列不开始主动作，也不停止主动作

#### Scenario: 存档已加载但计划还没开始

- **WHEN** 存档已加载，但人还没有在启动器里点开始
- **THEN** 队列不开始主动作，也不停止主动作

## ADDED Requirements

### Requirement: 启动器用开始按钮启动队列

启动器 SHALL 提供"开始"按钮，用于在游戏中开始设定的任务队列。游戏进程不在时，该按钮 SHALL 禁用。点击后 SHALL 写开始信号到计划文件。

#### Scenario: 游戏没开时禁用

- **WHEN** 游戏进程不在运行
- **THEN** 开始按钮禁用，人不能点击

#### Scenario: 游戏在跑时点击开始

- **WHEN** 游戏进程在运行，人点击开始按钮
- **THEN** 计划文件带上开始信号，插件随后按计划驱动队列
