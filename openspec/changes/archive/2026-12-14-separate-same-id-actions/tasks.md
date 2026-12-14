# Tasks

## 1. 地址

- [x] 1.1 做一个纯函数：用技能 id 和实体 id 拼出 `技能id>实体id`（一个 `>`，无空格）；含 `>` 的拆成技能 id 和实体 id；不含的技能 id 为空、实体 id 为整段。生成器和目录写出都调用它，只拿原始的技能 id 和实体 id 拼，不从已经拼过的动作地址再拼。测试断言制造蓝宝石是 `MelvorBase:Crafting>MelvorBase:Sapphire`、采矿蓝宝石是 `MelvorBase:Mining>MelvorBase:Sapphire`，并且对实体 id 再调用一次不会变成双前缀。跑 `dotnet test` 通过
- [x] 1.2 `RecipeBookGen` 写 `ActionId` 时用这个函数。已提交的 `RecipeBook.json` 每条 `ActionId` 改为该条 `SkillId` 加 `>` 加 `Id`；`Id`、`ProductId`、原料不动。用测试读这份配方册并断言：六种宝石的切割和矿脉地址与规格一致，煤炭的 `Id` 仍等于产物 id `MelvorBase:Coal`，伐木橡树和农务橡树的 `ActionId` 不同且 `Id` 仍是 `MelvorBase:OakTree`。跑 `dotnet test` 通过

## 2. 展开

- [x] 2.1 `RecipeExpand.Expand` 按 `ActionId` 查找。循环栈和任务合并键改用 `ActionId`。`TryAddExpanded` 传入这条配方的 `ActionId`。用测试断言：要 3 个蓝宝石弩箭时，先是矿脉、银行里未加工的蓝宝石目标 1，再制造 1 次，再弩箭 1 次，未加工蓝宝石不自备，无头弩箭自备 3，两条宝石地址不同；红宝石、绿宝石、钻石、黄宝石、翡翠的弩箭同样先矿脉再切割；生火先知熏香 1 次时先草药学 1 次，药瓶包自备；生火树人残骸 1 次时先伐木 1 次且是制作次数不是银行数量；需要橡木时两条都不入队且橡木自备；直接选中蓝宝石矿脉仍是「不能按个数排」。原有铁箭、煤炭、石头、两种固定做法的测试仍通过。跑 `dotnet test` 通过

## 3. 目录、显示和开打

- [x] 3.1 非战斗技能的目录叶子 id 用第 1 组的拼接。战斗叶子的 id 不改。`CatalogPath.Find` 和 `ContainsLeaf` 按解开后的结果对：无前缀且只有一条实体 id 对得上就用那条；有多条就用目录里先出现的那条，不改写计划里的地址；含 `>` 的只在该技能下找。用测试断言：制造蓝宝石的路径是制造不是采矿；无前缀的 `MelvorBase:IronOre` 显示采矿；无前缀的 `MelvorBase:Sapphire` 在采矿排在制造前面时显示采矿；这样的旧地址仍算在目录里，载入蓝图不会整份拒绝；战斗叶子 id 仍是 `MelvorBase:SapphireDragon`。跑 `dotnet test` 通过
- [x] 3.2 开打、判断当前是不是这一件、进度和停止都先解开再跟游戏比。含 `>` 的只进该技能的组件，再用实体 id 选配方；不含的仍按现在的顺序取第一个。用测试断言：制造前缀不会因实体 id 相同而匹配采矿组件；无前缀且有多条时仍取先找到的那条。跑 `dotnet test` 通过
