# Tasks

## 1. Spike：配方必需输入与技能 ID

- [x] 1.1 用 dump-members 或运行时日志确认配方对象能反射读出必需输入物品（物品 ID + 数量），记录结论到本 change 的 design.md；读不出则记录备选路径
- [x] 1.2 从运行时日志/目录文件确认各技能实体 ID（如 `MelvorBase:Fishing`），整理无限技能集合，记录到 design.md

## 2. 模型与插件：Exhaust 停止种类

- [x] 2.1 `StopMembers.cs` 的 `StopKind` 增加 `Exhaust`，`StopSpec.Summary()` 输出"耗尽"，`PlanEditor.KnownKind` 接受 `Exhaust`；`dotnet test` 通过且新增用例覆盖 Summary 与 TryAdd
- [x] 2.2 `LiveStop.TryHand` 增加 `Exhaust` 路径：从配方读出必需输入物品，构造 `ItemCurrencyQuantityStopOption`（数量=0）并经 `SetStopFromOption` 交给游戏；运行时日志能看到 option 类型与物品列表
- [x] 2.3 `QueueLoop` 确认无需改动（耗尽走 ConditionMet 现有推进路径），在测试里补一条"ConditionMet + ActionStopped 进下一件"的回归用例；`dotnet test` 通过

## 3. 启动器 UI：结束条件单选组

- [x] 3.1 `QueueForm.cs` 删除按钮行（上移/下移/暂停/继续）与旧停止条件行（种类下拉、物品或货币、数量或等级、技能/次数）及对应事件处理；构建通过
- [x] 3.2 `QueueForm.cs` 增加硬编码无限技能 ID 集合，按选中技能类别切换结束条件单选组：无限显示等级/次数两行，耗材显示消耗次数/到达等级/耗尽三行，每行右侧输入框（耗尽除外）；未选技能时不显示结束条件区；构建通过
- [x] 3.3 `QueueForm.cs` 结束条件框内添加按钮：按所选单选与输入框构造 `StopSpec`（等级→Level、次数/消耗次数→CraftCount、耗尽→Exhaust）写入 plans.json，任务出现在上方列表；构建通过并手工验证添加流程
- [x] 3.4 `RequestedHeight`/`EditorHeight` 按新布局重算，窗口高度随单选组切换正确变化；构建通过

## 4. 端到端验证

- [x] 4.1 `dotnet test` 全绿，启动器与插件构建成功
- [ ] 4.2 实机运行：选伐木显示两行单选、选烹饪显示三行单选；添加耗尽任务后材料用完自动进下一件；旧 plans.json（含数量/银行满任务）仍能读取显示
