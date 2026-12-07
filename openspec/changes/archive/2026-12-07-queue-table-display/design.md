# Design

## Context

现状（见 proposal.md - Why）：`QueueForm` 用 `ListBox` 逐行显示 `mark + actionId + Stop.Summary()` 文本（`QueueForm.cs` 的 `ShowPlan`）。计划文件只存 `actionId + stop`，技能路径要从 `catalog.json` 的树反查。`PlanEditor` 现有 `TryAdd`/`TryMove`/`Pause`/`Continue`，移动只允许动当前件之后的件（`PlanFile.cs` 的 `TryMove`）。窗口每秒按时间戳检查目录和计划文件并重建列表。

## Goals / Non-Goals

**Goals:**
- 队列用表格显示：序号、技能+子层级、停止条件、状态、删除叉
- 删除（单行 + 多选批量），只允许删当前件之后的件
- 上移/下移支持单选或 Shift 连续多选；Ctrl 离散多选禁用移动
- 状态文字 + 行颜色

**Non-Goals:**
- 蓝图功能（多选保存/加载蓝图）——后续单独变更
- 改动 `plans.json` 格式、插件侧目录抓取与队列驱动
- 添加动作的级联下拉框不动

## Decisions

### 1. 控件：DataGridView

用 `DataGridView` 替换 `ListBox`：`SelectionMode = FullRowSelect`、`MultiSelect = true`，Shift 连续选、Ctrl 点选是原生行为，不需要手写选择逻辑。删除叉用 `DataGridViewButtonColumn`（文本"✕"，`UseColumnTextForButtonValue = true`），在 `CellContentClick` 里按列号识别。

- 备选 ListView Details：也支持多选，但行内按钮要 owner-draw，不如按钮列直接
- 备选手写 TableLayoutPanel：选择逻辑全要自己实现，否决

### 2. 第二列：目录路径反查

新增静态助手（放 `PlanFile.cs`，可单测）：从目录树里找 `actionId` 对应的叶子，收集"技能 > 子级 > ... > 叶子"的名字路径；找不到返回 null，UI 退回显示原始 id。目录为空或不存在时整列退回原始 id。

### 3. 删除：PlanEditor.TryRemove

新增 `TryRemove(QueuePlan disk, IReadOnlyList<int> indices)`：索引按降序去重后逐个移除，全部索引必须大于 `plan.Index`，否则返回错误（沿用现有 `EditResult.Fail("只能调整当前件之后的件")` 风格）。UI 上叉的点击语义：点击行在选中集里且选中多于一行 → 删整个选中集；否则只删点击行。删除后序号列重新编号。

### 4. 移动：单选或连续区间

新增 `TryMoveRange(QueuePlan disk, IReadOnlyList<int> indices, int delta)`：要求索引连续、全部大于 `plan.Index`、目标位置也大于 `plan.Index`，整体平移一位并保持相对顺序。UI 判断选中形状：1 行 → 单行移动；多行且索引连续 → 区间移动；多行且不连续（Ctrl）→ 禁用上移/下移。现有 `TryMove` 可被区间版覆盖（单行是长度为 1 的区间），保留或合并由实现时定。

### 5. 状态列 + 行颜色

状态文字沿用现有逻辑（已结束/当前/暂停/未开始）。行颜色：当前行浅蓝高亮、已结束置灰、暂停浅橙警示色、未开始默认。颜色只做视觉辅助，状态以文字列为准。

### 6. 刷新与选择保持

每秒重建改为只重建表格数据（时间戳不变就不动，现有逻辑保留）。重建时保持选中索引集合（原来只保持单个 `SelectedIndex`，改为保持选中集）；删除/移动后按新位置重算。

## Risks / Trade-offs

- [DataGridView 比 ListBox 重] → 队列规模是几十行量级，无性能问题；重建时用 `SuspendLayout`/`BeginEdit` 避免闪烁
- [按钮列点击同时选中该行] → WinForms 原生行为，与"点叉删该行"语义一致，可接受
- [目录缺失时第二列全是原始 id] → 与现状一致（现状本来就显示原始 id），不阻塞操作
- [多选删除误删] → 删除只作用于当前件之后的件，且点叉前选中行高亮可见

## Migration Plan

无外部部署：启动器与插件同仓库同版本发布到本地 `release\`。`plans.json` 格式不变，旧计划文件直接可用。

## Open Questions

无阻塞项。
