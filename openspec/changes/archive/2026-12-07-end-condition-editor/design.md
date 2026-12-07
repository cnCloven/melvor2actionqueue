# Design

## Context

现状（见 proposal.md - Why）：QueueForm 底部是通用四选一停止条件编辑器（数量/等级/次数/银行满）+ 按钮行（添加/上移/下移/暂停/继续）。插件侧停止条件全部走游戏原生 `IStopOption`（`LevelStopOption`、`RecipeCreationsStopOption`、`RecipeCooksStopOption`、`ItemCurrencyQuantityStopOption`、银行满设置），经 `SetStopFromOption` 交给游戏；`QueueLoop` 只在 `ActionStopped && ConditionMet` 时进下一件，否则暂停。

## Goals / Non-Goals

**Goals:**
- 去掉底部按钮行，添加按钮移入结束条件框。
- 结束条件按技能类型切换单选组：无限技能（等级/次数）、耗材技能（消耗次数/到达等级/耗尽）。
- 新增 `Exhaust`（耗尽）停止种类：材料归零即完成并进下一件。
- 技能分类硬编码，关系固定。

**Non-Goals:**
- 不做上移/下移/暂停/继续的替代交互（用户后续重做）。
- 不给耗材技能做"耗尽"之外的自动检测（如手动停止与自然停止的区分仍按现有规则：分不清就暂停）。
- 不恢复物品或货币数量、银行满的任务编辑器入口（模型与插件保留兼容）。

## Decisions

### D1: 技能分类硬编码在启动器，按技能实体 ID

启动器持有一个无限技能 ID 集合，选中技能后查该集合决定显示哪组单选；不在集合里的技能按耗材处理。目录文件格式不变。

- 备选：插件生成目录时把分类写进 catalog.json —— 需要改目录格式和插件构建逻辑，收益不大。

Spike（dump-members recipe 模式 + catalog.json）确认的技能 ID 与分类：

| 技能 | ID | 分类 | 证据 |
|---|---|---|---|
| 伐木 | `MelvorBase:Woodcutting` | 无限 | WoodcuttingRecipe 无 Ingredients |
| 采矿 | `MelvorBase:Mining` | 无限 | MiningRecipe 无 Ingredients |
| 钓鱼 | `MelvorBase:Fishing` | 无限 | FishingRecipe 无 Ingredients |
| 偷窃 | `MelvorBase:Thieving` | 无限 | ThievingRecipe 无 Ingredients |
| 敏捷 | `MelvorBase:Agility` | 无限 | 无消耗类配方 |
| 生火 | `MelvorBase:Firemaking` | 耗材 | FiremakingRecipe.Ingredients |
| 锻造 | `MelvorBase:Smithing` | 耗材 | ArtisanRecipe.Ingredients |
| 烹饪 | `MelvorBase:Cooking` | 耗材 | CookingRecipe（特殊，见 D2） |
| 制作 | `MelvorBase:Crafting` | 耗材 | ArtisanRecipe.Ingredients |
| 符文制作 | `MelvorBase:Runecrafting` | 耗材 | ArtisanRecipe.Ingredients |
| 箭术 | `MelvorBase:Fletching` | 耗材 | ArtisanRecipe.Ingredients |
| 农耕 | `MelvorBase:Farming` | 耗材 | FarmingRecipe/GrainMillRecipe.Ingredients |
| 狩猎 | `MelvorBase:Hunting` | 耗材 | HuntingBaitModifierTemplate（消耗诱饵） |
| 兽类制作 | `MelvorBase:Beastcrafting` | 耗材 | ArtisanRecipe.Ingredients |
| 草药学 | `MelvorBase:Herblore` | 耗材 | HerbloreRecipe.Ingredients |

### D2: `Exhaust` 用游戏原生 `IngredientsRemainingStopOption`

Spike（dump-members stopoption/recipe 模式）确认游戏原生有 `IngredientsRemainingStopOption`：基类 `ItemCurrencyQuantityStopOption`，构造 `(IInventoryWalletComponent, IEnumerable<Item>, IEnumerable<Currency>)`，实现 `IStopOption`。插件处理 `Exhaust`：从当前动作的配方读出必需输入物品，构造该选项（数量 = 0），经现有 `SetStopFromOption` 路径交给游戏。任一必需输入归零时游戏触发停止条件达成（`Met`），`QueueLoop` 现有推进逻辑一行不改。

配方输入读取（反射确认）：
- ArtisanRecipe / FiremakingRecipe / FarmingRecipe / GrainMillRecipe：属性 `Ingredients.Items : ReadOnlyCollection<ItemQuantity>`（Item + Quantity）、`Ingredients.Currencies : ReadOnlyCollection<CurrencyQuantity>`。
- CookingRecipe：不公开 Ingredients（仅 Difficulty）。回退：监视 actionId 物品本身——烹饪叶子动作 ID（如 `MelvorBase:Shrimp`）就是被消耗的食物。

- 备选 A：检测"自然停止"信号——反射上要区分手动停止与材料耗尽，风险高，且与"分不清停止原因就暂停"的既有规则冲突。
- 备选 B：开始前按库存算可做次数设 CraftCount —— 库存中途变化就失真。
- 多输入配方（如三明治需要面包+馅料）：全部输入都放进选项，任一归零即停，语义正确（缺料无法继续）。

### D3: `StopKind` 增加 `Exhaust`

`StopSpec.Kind` 增加枚举值；`Summary()` 输出"耗尽"。plans.json 里旧种类（Quantity/BankFull）照常读写，插件 `TryHand` 对旧种类路径不变。

### D4: UI 结构

```
+------------------------------------------+
|  队列列表                                 |
+------------------------------------------+
|  技能 [v]  子级1 [v] ...                  |   ← 级联选单保留
+------------------------------------------+
|  结束条件                                 |
|  无限： ( ) 等级 [____]                   |
|         ( ) 次数 [____]                   |
|  耗材： ( ) 消耗次数 [____]                |
|         ( ) 到达等级 [____]                |
|         ( ) 耗尽                          |
|        [添加]                             |
+------------------------------------------+
```

按选中技能的类别切换显示两组单选；未选技能时不显示结束条件区。删除 `_up/_down/_pause/_continue/_kinds/_itemId/_skillId` 等控件与对应事件。添加按钮校验所选单选 + 输入框后构造 `StopSpec`（等级→Level、次数/消耗次数→CraftCount、耗尽→Exhaust）写入 plans.json。

## Risks / Trade-offs

- [烹饪配方输入读不出] → 已确认 CookingRecipe 不公开 Ingredients；回退为监视 actionId 物品本身（烹饪叶子即被消耗食物），实机验证。
- [IngredientsRemainingStopOption 语义偏差] → 数量=0 的"剩余"语义需实机验证（材料归零时是否触发 Met）；若行为不符，退回按输入物品构造 `ItemCurrencyQuantityStopOption`（同一基类，构造相同）。
- [旧 plans.json 含数量/银行满任务] → 模型与插件保留支持，UI 不再新建；无迁移动作。
- [去掉暂停按钮后队列只能靠游戏内手动停止触发暂停] → 用户已知悉并后续重做交互。

## Migration Plan

无数据迁移。plans.json 格式向后兼容：新增 `exhaust` kind，旧文件照常读。

## Open Questions

无阻塞性问题。配方必需输入的反射读取方式、具体技能 ID 集合在实现 spike 中确认。
