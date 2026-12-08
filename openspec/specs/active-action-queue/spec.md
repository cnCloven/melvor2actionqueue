# active-action-queue Specification

## Purpose

人在启动器里排主动作。存档加载后，当前一件因游戏自己的停止条件结束时，插件用游戏原来的开始路径接下一件。计划不进存档，人也不手改 JSON。

## Requirements

### Requirement: 在启动器里排主动作

人 SHALL 能在启动器 `MelvorLauncher` 里添加主动作。启动器 SHALL 把这份计划写成游戏 exe 旁、给 `mods\` 用的计划文件。该文件 SHALL NOT 位于 `saves\`。人 SHALL NOT 需要手改 JSON。

#### Scenario: 在窗口里排两件

- **WHEN** 人在启动器窗口里为主动作排上两件
- **THEN** 计划出现在游戏 exe 旁、给 `mods\` 用的计划文件里，不在 `saves\`，且人不需要打开或修改 JSON

### Requirement: 没有目录文件时不能添加

添加用的名单 SHALL 来自插件写出的目录文件。目录文件还不存在时，添加 SHALL 不可用。

#### Scenario: 目录文件还没有

- **WHEN** 插件还没有写出目录文件，人看到启动器里的主动作队列
- **THEN** 添加不可用，人不能往队列里加一件

#### Scenario: 目录文件已经写出

- **WHEN** 插件已经写出目录文件
- **THEN** 人只能从这份名单里添加主动作

### Requirement: 只在存档已加载之后驱动

插件 SHALL 只在存档已加载之后驱动队列。存档还没加载时，插件 SHALL NOT 开始或停止主动作。

#### Scenario: 还停在主菜单

- **WHEN** 人从 Steam 进入主菜单，但还没有加载存档
- **THEN** 队列不开始主动作，也不停止主动作

### Requirement: 存档已加载后能找到游戏对象并写出目录文件

插件 SHALL 在存档已加载后找到游戏对象并写出目录文件。从场景树根节点找不到时，插件 SHALL 再从当前场景找一次；两处都找不到时，插件 SHALL 写日志并停止驱动，SHALL NOT 开始或停止主动作。

#### Scenario: 根节点找不到但当前场景能找到

- **WHEN** 存档已加载，从场景树根节点遍历找不到游戏对象，但从当前场景能找到
- **THEN** 插件找到游戏对象并写出目录文件

#### Scenario: 两处都找不到

- **WHEN** 存档已加载，但从场景树根节点和当前场景都找不到游戏对象
- **THEN** 日志写明找不到，队列停止驱动，且没有主动作被开始或停止

### Requirement: 停止条件达成后接下一件

当前主动作因游戏自己的停止条件结束、队列未暂停、且还有下一件时，插件 SHALL 用游戏原来的开始路径开始下一件：从目录文件里的 actionId 出发，经实体组件匹配到 `ActionComponent` 并调用其 `TryStart()`。停止条件 SHALL 用 `IStopOption` 的公开实现构造，并经 `SetStopFromOption` 交给游戏已有的停止条件，只认物品或货币数量、等级、制作次数、银行满、耗尽五种。

#### Scenario: 第一件达到制作次数

- **WHEN** 队列里有两件主动作，第一件的停止条件是游戏自己的制作次数，并且该次数已经达到
- **THEN** 第二件经游戏原来的开始路径开始

#### Scenario: 数量、等级或银行满同样接下一件

- **WHEN** 当前主动作因物品或货币数量、等级、制作次数、银行满或耗尽这五种停止条件之一结束，且队列未暂停、还有下一件
- **THEN** 下一件经游戏原来的开始路径开始

#### Scenario: actionId 匹配不到组件

- **WHEN** 当前件结束、还有下一件，但下一件的 actionId 在实体组件里匹配不到 `ActionComponent`
- **THEN** 日志写明匹配不到，队列停止驱动，且没有主动作被这个队列开始

#### Scenario: 四种条件都能设进

- **WHEN** 计划里的停止条件是数量、等级、制作次数、银行满或耗尽之一，且对应的 `IStopOption`/`SetStopFromOption` 能对上
- **THEN** 该条件被设进游戏已有的停止条件

#### Scenario: IStopOption/SetStopFromOption 对不上

- **WHEN** `IStopOption`/`SetStopFromOption` 对不上计划里的停止条件
- **THEN** 日志写明失败，队列停止驱动，且下一件不开始

### Requirement: 最后一件结束不再开新的

队列里最后一件因停止条件结束时，插件 SHALL NOT 再开始新的主动作。

#### Scenario: 只排一件并结束

- **WHEN** 队列里只有一件主动作，并且它因停止条件结束
- **THEN** 没有新的主动作开始

### Requirement: 手动停止只暂停队列

人在游戏里手动停止当前主动作时，插件 SHALL 暂停这条队列，SHALL NOT 把这次停止当成做完，也 SHALL NOT 开始下一件。

#### Scenario: 游戏里手动停止

- **WHEN** 队列里还有下一件，人在游戏里手动停止当前主动作
- **THEN** 下一件不开始，且这条队列处于暂停

### Requirement: 分不清停止原因就暂停

插件分不清这次停止是不是停止条件达成时，SHALL 暂停这条队列，SHALL NOT 把这次停止当成做完，也 SHALL NOT 开始下一件。

#### Scenario: 停止原因不清楚

- **WHEN** 当前主动作停了，但插件分不清是停止条件达成还是别的原因
- **THEN** 队列暂停，且下一件不开始

### Requirement: 当前任务显示完成百分比

启动器 SHALL 为当前队列项显示进度条和百分比。百分比 SHALL 按该项的停止目标计算，并在人不重开窗口的情况下自行刷新。没有可计算目标的停止条件 SHALL NOT 显示百分比。

#### Scenario: 制作次数显示已做占比

- **WHEN** 当前项的停止条件是制作 20 次，并且已经做了 5 次
- **THEN** 进度条和百分比显示 25%，并且随后继续自行刷新

#### Scenario: 做到目标次数就结束当前项

- **WHEN** 当前项的停止条件是制作 20 次，并且已做次数达到 20
- **THEN** 当前项结束；还有下一件且队列未暂停时，下一件开始

#### Scenario: 银行满不显示百分比

- **WHEN** 当前项的停止条件是银行满
- **THEN** 不显示完成百分比

### Requirement: 暂停不跳到下一件

人在启动器里暂停时，插件 SHALL NOT 把当前主动作当成做完，也 SHALL NOT 开始下一件。人继续时，插件 SHALL 接着当前这一件，SHALL NOT 跳过它去开下一件。

#### Scenario: 暂停后再继续

- **WHEN** 当前件还没因停止条件结束，人在启动器里暂停，然后再继续
- **THEN** 下一件没有被当成当前件开始

### Requirement: 计划不进存档

计划 SHALL NOT 写入 `saves\`，也 SHALL NOT 从 `saves\` 读取。存档里 SHALL NOT 出现计划条目。

#### Scenario: 存档里搜不到计划

- **WHEN** 人已在启动器里排好主动作，并且游戏按该计划跑过
- **THEN** 在 `saves\` 里搜不到这些计划条目

### Requirement: 游戏没在跑时队列不往下走

游戏进程不在时，队列 SHALL NOT 往下走，也 SHALL NOT 把未开始的件标成已开始。

#### Scenario: 游戏已经退出

- **WHEN** 队列里还有未开始的件，游戏进程已经退出
- **THEN** 这些未开始的件仍是未开始

### Requirement: 开始成员不唯一就不调用

用来开始主动作的成员，SHALL 先从 `GamesByMalcs.Melvor2.dll` 的元数据里，在 `ActionComponent`（及子类）上确认恰好一个公开、无参、返回 bool 的 `TryStart()`，才允许调用。确认结果是零个或不止一个时，插件 SHALL 写明这个结果并停止驱动，SHALL NOT 挑选一个去调用，也 SHALL NOT 开始下一件。

#### Scenario: 元数据里恰好一个 TryStart

- **WHEN** 存档已加载，对 `ActionComponent`（及子类）上 `TryStart()` 的元数据确认结果是恰好一个
- **THEN** 队列允许用这个成员开始主动作

#### Scenario: 元数据里不是恰好一个

- **WHEN** 存档已加载，但对开始成员的元数据确认结果不是恰好一个
- **THEN** 日志写明这个结果，队列停止驱动，且没有主动作被这个队列开始

### Requirement: 主动作这段不碰农耕、畜牧和售卖

主动作这段 SHALL NOT 调用农耕或畜牧的开始、停止，也 SHALL NOT 调用 `SellItem`。

#### Scenario: 主动作队列正在往下接

- **WHEN** 主动作队列正在按停止条件接下一件
- **THEN** 这次调度没有调用农耕或畜牧的开始、停止，也没有调用 `SellItem`

### Requirement: 不改游戏文件，也不改启动器已有的打开和监视

本变更 SHALL NOT 修改 `Melvor2.exe`、`GamesByMalcs.Melvor2.dll` 和 `WatchGame`。进进程 SHALL 只用已经做好的自己的加载器，SHALL NOT 使用 `winmm` 注入。

#### Scenario: 队列 mod 已放进 mods

- **WHEN** 队列 mod 已由自己的加载器从 `mods\` 载入，人从 Steam 进过主菜单
- **THEN** `Melvor2.exe` 和 `GamesByMalcs.Melvor2.dll` 的哈希与放入前相同，且没有靠 `winmm` 注入

### Requirement: 经 Steam 打开游戏

启动器打开游戏 SHALL 经 Steam，SHALL NOT 直接启动游戏 exe。Steam appid SHALL 从该 exe 对应的 `appmanifest_*.acf` 读出；读不出 appid 时，启动器 SHALL NOT 启动游戏，并在状态文字里写明原因。

#### Scenario: appid 可读时经 Steam 打开

- **WHEN** 启动器定位到唯一一份 `Melvor2.exe`，且能从对应 `appmanifest_*.acf` 读出 appid
- **THEN** 启动器经 Steam 打开该游戏，不直接启动 `Melvor2.exe`

#### Scenario: appid 读不出时不启动

- **WHEN** 启动器定位到 `Melvor2.exe`，但对应 `appmanifest_*.acf` 读不出 appid
- **THEN** 启动器不启动游戏，状态文字写明读不出 appid

### Requirement: 启动器发布留在本地

启动器发布 SHALL 仍进入本地 `release\`。`release\`、加载器产物和 `reference` 里的第三方 dll SHALL NOT 被提交或推送。

#### Scenario: 启动器已经重新打包

- **WHEN** 带队列窗口的启动器已经在本机发布
- **THEN** 发布结果在本地 `release\`，且 `git status` 不出现 `release\`、加载器产物和 `reference` 里的第三方 dll

### Requirement: 启动器只显示一个窗口

启动器 SHALL 只显示一个窗口：队列编辑器 SHALL 嵌入这个窗口，状态文字 SHALL 显示在同一窗口里。启动时 SHALL NOT 弹出第二个窗口。

#### Scenario: 启动后只有一个窗口

- **WHEN** 人启动 `MelvorQueueLauncher.exe`
- **THEN** 屏幕上只有一个启动器窗口，队列编辑器可见，没有第二个"主动作队列"窗口

#### Scenario: 状态文字在同一窗口

- **WHEN** 游戏被打开或退出，状态文字需要更新
- **THEN** 状态文字出现在同一个启动器窗口里（例如顶部或底部的状态条）

### Requirement: 目录按技能分层列出动作

插件写出的目录文件 SHALL 按技能实体组织动作：第一级是技能，技能下按游戏自己的子级（如钓鱼的位置、配方的分类）逐层列出，直到叶子动作。每个层级 SHALL 带显示名。层级深度 SHALL NOT 要求所有技能一致。

#### Scenario: 钓鱼有两级子菜单

- **WHEN** 插件写出目录文件，游戏里有钓鱼技能，钓鱼下有位置（如浅滩）和位置下的钓点（如浅水潭）
- **THEN** 目录里钓鱼技能下先列出位置，选择位置后再列出该位置下的钓点

#### Scenario: 伐木只有一级子菜单

- **WHEN** 插件写出目录文件，游戏里伐木技能下直接是树（如普通树、亚麻丛）
- **THEN** 目录里伐木技能下直接列出这些树，不再有中间层

### Requirement: 启动器用级联选单添加主动作

启动器添加主动作 SHALL 用级联下拉框：先选技能，再逐级选下一级，直到叶子动作。上一级未选时，下一级 SHALL NOT 列出选项。叶子动作选中后 SHALL 能添加进队列。结束条件 SHALL 按技能类型给出单选组：无限技能给等级、次数两行；耗材技能给消耗次数、到达等级、耗尽三行；每行右侧一个输入框（耗尽除外）。

#### Scenario: 先选上一级才列出下一级

- **WHEN** 人在启动器里还没选技能
- **THEN** 下一级下拉框没有选项；选了技能后，下一级才列出该技能下的选项

#### Scenario: 逐级选到叶子并添加

- **WHEN** 人先选钓鱼，再选浅滩，再选浅水潭，然后点添加
- **THEN** 浅水潭作为一件主动作加进队列

#### Scenario: 没有子级的技能直接列动作

- **WHEN** 人选的技能没有中间层（如伐木直接是树）
- **THEN** 该技能的下一级直接列出树，选中树即可添加

### Requirement: 耗尽的停止条件是材料归零

停止种类为耗尽的任务，SHALL 在当前动作的配方必需材料数量归零时停止当前动作，并把这次停止当作完成；材料未归零时 SHALL NOT 停止。

#### Scenario: 材料用完就停并接下一件

- **WHEN** 队列里有一件烹饪任务且停止种类是耗尽，生鱼用完时当前动作停止
- **THEN** 这次停止被当作完成，队列进下一件

#### Scenario: 材料还有就不停

- **WHEN** 一件耗尽任务的配方必需材料还有剩余
- **THEN** 当前动作继续执行，不因耗尽而停止

#### Scenario: 无限技能显示等级和次数单选

- **WHEN** 人选中的技能是无限技能（如伐木）
- **THEN** 结束条件区显示两行单选：等级和次数，每行右侧各一个输入框

#### Scenario: 耗材技能显示三行单选

- **WHEN** 人选中的技能是耗材技能（如烹饪）
- **THEN** 结束条件区显示三行单选：消耗次数（带输入框）、到达等级（带输入框）、耗尽（无输入框）

#### Scenario: 填好结束条件点添加进队列

- **WHEN** 人选好叶子动作并填好结束条件（如伐木到等级 X），然后点添加
- **THEN** 该动作连同结束条件作为一件主动作加进队列上方的列表

### Requirement: 队列用表格显示

启动器里的队列 SHALL 用表格显示：第一列序号，第二列技能+子层级路径，第三列停止条件，第四列状态，末尾一列删除叉。第二列 SHALL 显示目录反查出的"技能 > 子级 > 叶子"路径；目录里找不到该动作时 SHALL 退回显示原始 id。状态 SHALL 用文字加行颜色表示：当前行高亮、已结束置灰、暂停用警示色。

#### Scenario: 表格显示路径和停止条件

- **WHEN** 队列里有一件"钓鱼 > 浅滩 > 浅水潭"、停止条件是等级达到某级
- **THEN** 表格第二列显示"钓鱼 > 浅滩 > 浅水潭"，第三列显示该停止条件

#### Scenario: 目录找不到退回原始 id

- **WHEN** 队列里一件的 actionId 在目录文件里找不到
- **THEN** 表格第二列显示该原始 actionId

#### Scenario: 状态用文字和颜色

- **WHEN** 队列当前件处于暂停
- **THEN** 该行状态列为"暂停"，且该行用警示色显示

### Requirement: 删除队列项

人 SHALL 能点行末的叉删除队列项，包括当前件和已结束的件。多选时点叉 SHALL 一次删除所有选中行。删除当前件后，下一件 SHALL 成为当前件；删到没有下一件时，队列 SHALL NOT 再有当前件。

#### Scenario: 单行删除

- **WHEN** 人点某行末尾的叉
- **THEN** 该行从队列移除，其余行的序号重新编号

#### Scenario: 多选批量删除

- **WHEN** 人选中多行后点其中一行的叉
- **THEN** 所有选中行一次从队列移除

#### Scenario: 删除当前件后下一件顶上

- **WHEN** 人删除当前件且后面还有未开始的件
- **THEN** 下一件成为当前件，序号重新编号

### Requirement: 多选移动

上移/下移 SHALL 支持单选或 Shift 连续选中的多行一起移动，保持相对顺序。Ctrl 离散多选时上移/下移 SHALL NOT 可用。

#### Scenario: Shift 连续多选一起上移

- **WHEN** 人 Shift 选中连续两行并点上移
- **THEN** 这两行一起上移一位，相对顺序不变

#### Scenario: Ctrl 离散多选禁用移动

- **WHEN** 人 Ctrl 选中不相邻的多行
- **THEN** 上移/下移不可用
