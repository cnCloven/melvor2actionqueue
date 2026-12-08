# Design

## Context

插件在存档加载后自动驱动队列：`QueueSession.Step` 每帧读 `plans.json`，`QueueLoop.Tick` 只要存档已加载、未暂停、未离线就 Arm 当前件（`QueueLoop.cs`）。计划文件 `plans.json` 有 `Paused`/`Index`/`Items`，由启动器和插件双方原子写入。启动器目前没有开始控件；MainForm 已有游戏进程监视（500ms 定时器 + `FindRunningGame`）。

## Goals / Non-Goals

**Goals:**
- 队列由启动器的"开始"按钮显式启动，不再存档加载即自动驱动
- 游戏进程不在时开始按钮禁用
- 暂停/继续、手动停止行为不变

**Non-Goals:**
- 不做"停止"按钮（手动停止仍走游戏内停止 → 队列暂停的现有路径）
- 不改目录抓取、不改停止条件机制

## Decisions

1. **开始信号放 plans.json：新增 `started` bool（默认 false）**
   plans.json 已是启动器与插件共享的唯一通道，且写入是原子的（`JsonPlan.WriteAtomic`）。备选：独立命令文件——拒绝，多一个文件要同步清理，且插件每帧已读 plans.json。
2. **插件侧：未 started 不驱动**
   `QueueLoop.Tick` 在存档已加载检查之后、Arm 之前加条件：`plan.Started == false` 时直接返回（目录抓取仍照常，因为启动器需要目录）。这样未开始时 SHALL NOT 开始或停止主动作。
3. **开始按钮放底部按钮行（上移/下移旁）**
   点击写 `started=true`。启用状态由 MainForm 的游戏进程状态驱动：MainForm 在监视定时器里更新一个属性，QueueForm 的 1s 刷新定时器读取并刷新按钮。
4. **started 持久化，不随游戏退出重置**
   点过一次后计划保持已开始；下次进游戏存档加载即按计划驱动。备选：游戏退出时重置——需要额外状态机且与"暂停"语义纠缠，先不做。若用户要"每次进游戏都要点开始"，后续可加重置逻辑。

## Risks / Trade-offs

- [旧 plans.json 没有 started → 反序列化为 false → 升级后队列不再自动跑] → 这正是新语义；用户点一次开始即可
- [插件回写 Index/Paused 时丢 started] → `QueuePlan.Copy()`、插件回写路径必须带上 `Started`
- [started=true 后游戏退出再进，队列自动继续] → 与现有"暂停"语义一致（暂停状态同样持久），文档说明即可
