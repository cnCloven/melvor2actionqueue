# Tasks

## 1. 目录路径反查

- [x] 1.1 在 `PlanFile.cs` 加目录路径反查助手：从目录树找 `actionId` 对应叶子，返回"技能 > 子级 > ... > 叶子"名字路径，找不到返回 null；验证 `QueueTests` 新增用例覆盖多层路径、找不到、空目录
- [x] 1.2 `QueueForm` 第二列用反查结果填充，找不到时显示原始 id；验证启动器窗口表格第二列显示路径文本

## 2. PlanEditor 删除与区间移动

- [x] 2.1 `PlanEditor.TryRemove`：索引降序去重后逐个移除，全部须大于 `plan.Index`，否则返回错误；验证 `QueueTests` 覆盖单删、批量删、越界拒绝
- [x] 2.2 `PlanEditor.TryMoveRange`：连续区间整体平移一位并保持相对顺序，索引与目标位置都须大于 `plan.Index`；验证 `QueueTests` 覆盖区间上移/下移、不连续拒绝、越界拒绝

## 3. QueueForm 表格 UI

- [x] 3.1 `ListBox` 换成 `DataGridView`：序号/技能+子层级/停止条件/状态四列加删除叉按钮列，`FullRowSelect` + `MultiSelect`；验证窗口显示表格且 Shift/Ctrl 多选生效
- [x] 3.2 状态列文字加行颜色：当前行高亮、已结束置灰、暂停警示色；验证三种状态的行颜色正确
- [x] 3.3 叉删除：单行删该行，多选时删整个选中集，当前件及之前的件不可删；验证删除后序号重新编号且 `plans.json` 更新
- [x] 3.4 上移/下移：单选或 Shift 连续多选可用，Ctrl 离散多选禁用；验证连续两行一起移动且相对顺序不变
- [x] 3.5 刷新保持选中集：每秒重建时保持选中索引集合；验证目录/计划文件变化后选中行不丢

## 4. 集成验证

- [x] 4.1 `dotnet build` + `dotnet test` 全绿；验证 `ActiveActionQueue.Tests` 全部通过
- [x] 4.2 手动跑启动器：添加几件、多选删除、连续多选移动、暂停/继续；验证窗口行为符合 spec

## Workflow follow-up

- Archive the change after the project's review requirements are satisfied.
