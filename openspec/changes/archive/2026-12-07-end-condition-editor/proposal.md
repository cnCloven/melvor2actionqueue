# Proposal

## Why

现在的停止条件编辑器是通用四选一（物品或货币数量 / 等级 / 制作次数 / 银行满），不区分技能类型。伐木、钓鱼这类可无限进行的技能需要等级或次数停止条件；生火、烹饪这类耗材技能烧完材料自然停，但插件现在把自然停止当成"分不清原因"而暂停队列，不能自动进下一件。底部按钮行（上移/下移/暂停/继续）也要去掉，后续再重做。

## What Changes

- **BREAKING** 去掉底部按钮行 `[添加] [上移] [下移] [暂停] [继续]`；调整顺序和暂停功能暂时移除，后续重做。
- 添加按钮移入新的结束条件框。
- 结束条件编辑器改为按技能类型切换的单选组（RadioButton）：
  - 无限技能：两行单选 —— `等级`、`次数`，每行右侧一个输入框。
  - 耗材技能：三行单选 —— `消耗次数`、`到达等级`（各带输入框）、`耗尽`（无输入框）。
- 技能分类硬编码：无限（伐木、钓鱼等）与耗材（生火、烹饪等）按技能 ID 区分，关系固定不变。
- 新增停止种类 `Exhaust`（耗尽）：耗材归零时游戏停止当前动作，队列进下一件。
- **BREAKING** `物品或货币数量`、`银行满` 两行从任务编辑器去掉；模型和插件保留对旧种类（Quantity、BankFull）的支持，旧 plans.json 里的任务仍能跑。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `active-action-queue`: 停止条件编辑器从通用四选一改为按技能类型切换的单选组；新增 `Exhaust`（耗尽）停止种类；技能按无限/耗材硬编码分类。

## Impact

- `MelvorQueueLauncher/QueueForm.cs`：删除按钮行，重排结束条件区为单选组，按选中技能类型切换显示。
- `ActiveActionQueue/StopMembers.cs`：`StopKind` 增加 `Exhaust`；`StopSpec.Summary()` 支持新种类。
- `ActiveActionQueue/QueueMod.cs`：`LiveStop.TryHand` 处理 `Exhaust` —— 对配方必需输入物品构造数量归零的停止选项。
- `ActiveActionQueue/PlanFile.cs`：如需校验新种类则小改。
- `ActiveActionQueue.Tests/QueueTests.cs`：补充新种类相关测试。
- `openspec/specs/active-action-queue/spec.md`：同步主 spec。
