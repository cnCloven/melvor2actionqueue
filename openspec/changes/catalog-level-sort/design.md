# Design

## Context

目录文件 `catalog.json` 现在只有 `Id`/`Name`/`Children`（`PlanFile.cs` 的 `CatalogNode`），插件在游戏进程里用反射遍历实体组件构建（`QueueMod.cs` 的 `BuildSkill`/`FillRecipeChildren`）。启动器级联下拉框按目录顺序显示 "名称  Id"（`QueueForm.cs` 的 `AddItem`）。REA 反编译确认：配方（如 `FishingRecipe`）的需求等级不在直接属性上，而在 `Requirements`（`ConditionGroup`）条件组里的 `ExperienceCondition`（TypeId="Experience"，属性 `Experience` = 最低经验值），等级换算用 `StandardExperienceTable.Default.GetLevelFromXp(xp)`。

## Goals / Non-Goals

**Goals:**
- 插件把每个叶子动作的需求等级写进 `catalog.json`
- 启动器下拉框显示等级并按等级升序排序，无等级排最后
- 旧目录文件（无 `Level` 字段）不报错、按无等级处理

**Non-Goals:**
- 不改插件驱动逻辑、不改 plans.json
- 不做等级过滤（只看等级挑动作）——那是后续功能

## Decisions

1. **等级来源：配方 Requirements 里的 ExperienceCondition**
   反射路径：`recipe.Requirements.Conditions` → 找类型名含 `ExperienceCondition` 的条件 → 读 `Experience`（int）→ `StandardExperienceTable.Default.GetLevelFromXp(xp)`。
   备选：在启动器里用公式复制一份 XP→等级换算——拒绝，会与游戏数据漂移；插件在游戏进程内可直接调用游戏自己的换算表。
2. **换算在插件侧做**
   插件运行在游戏进程里，能直接反射调用 `StandardExperienceTable.Default.GetLevelFromXp`；启动器只消费目录里现成的等级数字。
3. **`CatalogNode.Level` 用 `int?`，null 不序列化**
   `JsonPlan.Options` 已设 `DefaultIgnoreCondition = WhenWritingNull`，无等级的动作不写字段，旧文件反序列化时字段缺失即 null，天然向后兼容。
4. **排序在启动器做，稳定排序**
   同级选项按 `Level` 升序，null 排最后；用稳定排序保持同等级选项的原有目录顺序。显示格式 "名称 (Lv N)"，无等级只显示名称。

## Risks / Trade-offs

- [配方 `Requirements` 是懒加载属性（IsLazy=true），反射读取时可能为 null] → 读不到就按无等级处理；实现时用真实存档跑一次目录抓取验证
- [狩猎/敏捷有专用经验表，等级换算可能与默认表不同] → 当前目录里的技能用默认表即可；若后续纳入特殊表技能，再按配方所属技能选表
- [目录文件变大（每个叶子多一个字段）] → 可忽略，目录规模有限
