# Design

## Context

现状（见 proposal.md - Why）：插件 `LiveWorld.ListActions`/`Collect` 从游戏实体里抓扁平的 `{id, name}` 列表（实测 1126 条），`CatalogStore` 写成 `{actions: [...]}`，启动器 `QueueForm` 用一个下拉框全列出来。

游戏结构（从 DLL 元数据确认）：
- 技能是实体：`Entities.Woodcutting`、`Entities.Fishing`、`Entities.Firemaking` 等，每个技能实体带 `ActionComponent`
- 组件上有 `ActiveCategories`（分类字典）、`ActiveRecipes`（配方字典）、`SelectedCategory`/`SelectCategory(cat)`；配方对象带 `Category` 属性
- 钓鱼多一层：`FishingLocation`（位置）+ `SetLocationActive`/`SetCategoryActive`/`SetRecipeActive`，UI 有 `LocationSelect`/`FishingSpotSelect`
- 层级深度按技能不同：伐木是"技能 → 树"，钓鱼是"技能 → 位置 → 钓点"

## Goals / Non-Goals

**Goals:**
- 插件抓出层级目录：技能 → 子级 → 叶子动作，写进 `catalog.json`
- 启动器用级联下拉框逐级选择，叶子动作可添加
- 队列驱动逻辑（`QueueLoop`、`TryStart`、停止条件）不动

**Non-Goals:**
- 战斗/被动/非战斗三大类分组（用户明确先不做）
- 改动计划文件格式（仍是 `actionId + stop`）
- 改动启动器其他部分（打开游戏、监视进程、安装 mod）

## Decisions

### 1. 目录格式：统一递归树

```json
{
  "skills": [
    {
      "id": "MelvorBase:Woodcutting",
      "name": "伐木",
      "children": [
        { "id": "MelvorBase:NormalTree", "name": "普通树", "children": [] }
      ]
    },
    {
      "id": "MelvorBase:Fishing",
      "name": "钓鱼",
      "children": [
        {
          "id": "...Shallows",
          "name": "浅滩",
          "children": [
            { "id": "MelvorBase:ShallowPools", "name": "浅水潭", "children": [] }
          ]
        }
      ]
    }
  ]
}
```

- 每个节点 `{id, name, children}`；**叶子 = `children` 为空**，叶子的 id 就是计划文件里的 actionId
- 层级深度不固定，UI 按选中节点的实际深度显示对应数量的下拉框
- 备选：按技能固定字段（skill → location → category → recipe）。否决：深度因技能而异，固定字段会为伐木留空层，递归树更直接

### 2. 抓取方式：先实测后实现

确切属性路径（哪些属性暴露位置/分类/配方）尚未在运行时验证。分两步：

1. **spike**：给插件加一段结构转储日志，跑一次游戏，对伐木/钓鱼/生火各打印：技能实体名、组件上的分类属性、每个分类下的配方、钓鱼的位置与钓点关系
2. **walker**：按实测结果实现层级抓取，替换 `LiveWorld.Collect`

抓取规则（预期，以 spike 结果为准）：
- 遍历实体，有 `ActionComponent`（或含配方列表）的实体作为一个技能节点，显示名取实体/组件的显示名
- 组件有分类时按分类分组；配方带 `Category` 时按配方自己的分类归组
- 钓鱼按位置分组（位置 → 钓点）
- 抓不到子级的技能退化为"技能 → 叶子动作"直接列出

### 3. UI：固定一排级联下拉框

- `QueueForm` 里放一排下拉框（如最多 4 个：技能、子级1、子级2、动作），按选中节点的实际深度显示/隐藏
- 选第 N 级后填充第 N+1 级；上一级未选时下一级清空且禁用
- 叶子选中才启用"添加"
- 备选：TreeView。否决：用户已选级联下拉框；TreeView 在选项多时同样难找

### 4. 兼容性：两侧同步改

- `catalog.json` 格式变更，插件与启动器同仓库同版本发布，旧扁平格式不再读写
- `plans.json`、队列驱动、停止条件完全不动

## Risks / Trade-offs

- [层级属性路径未经运行时验证] → spike 任务先跑一次游戏转储结构，walker 按实测实现；spike 结果若与预期不符，只改 walker，不改 spec
- [某些技能结构特殊（如战斗、农耕）] → walker 对抓不到子级的技能退化为直接列动作；抓不到的实体跳过并记日志
- [目录变大后启动器刷新变慢] → catalog.json 只在存档加载后写一次（现有逻辑），启动器每秒按时间戳检查，量级不变

## Migration Plan

无外部部署：插件与启动器一起发布到本地 `release\`，旧目录文件会被新格式覆盖。

## Open Questions

无阻塞项。spike 的实测结果可能调整 walker 的具体属性路径，但不改变 spec、整体方案或任务划分。
